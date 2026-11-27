"""Launching a game, waiting for its server, and stopping it.

``ensure`` gives the tests a running game with the mods they require. A game this run
launched is restarted when a test class requires other mods, and stopped at exit. A game
started elsewhere is never stopped or reinstalled.
"""

import atexit
import contextlib
import ctypes
import logging
import os
import shutil
import subprocess
import sys
import threading
import time

import krpc

from . import install, memory, windows

# Progress messages (installing, launching, the mod set in use) go to this logger at INFO.
# pytest shows them with log_cli; outside pytest, INFO is dropped by default.
log = logging.getLogger("krpctools.game")


def connect(game, use_cached=True):
    """A connection to the running game's server, cached on the game unless use_cached is
    False."""
    if game.connection is not None and use_cached:
        return game.connection
    connection = krpc.connect[game.connection_type()](
        name=game.client_name, address=game.address
    )
    if use_cached:
        game.connection = connection
    return connection


def _try_connect(game):
    """A connection to the running game's server, or None when none is reachable."""
    try:
        return connect(game)
    except Exception:
        return None


def loaded_mods(game, conn, required=()):
    """The ids of the game's mods the running game has loaded.

    Each mod is asked once whether it is loaded, through its first version. A loaded mod
    counts at the version whose files are installed, with the required versions tried first,
    or as "<name> (another version)" when no version's are. A required mod whose presence
    cannot be told counts as loaded.
    """
    versions = {}
    for mod in game.mods.values():
        versions.setdefault(mod.name, []).append(mod)
    loaded = set()
    for mods in versions.values():
        present = mods[0].present(game, conn)
        if present is None:
            loaded.update(mod.id for mod in mods if mod.id in required)
        elif present:
            ordered = sorted(mods, key=lambda mod: mod.id not in required)
            installed = next(
                (mod for mod in ordered if mod.installed(game) is not False), None
            )
            loaded.add(
                installed.id if installed else "%s (another version)" % mods[0].name
            )
    return loaded


def _matches(game, required, installed):
    """Whether the loaded mods are the required ones, plus any of the mods they require."""
    return required <= installed <= set(install.requirements(game, required))


# prctl's option that lets the kernel merge a process's identical pages with those of other
# processes, which its children and the programs it starts keep
_PR_SET_MEMORY_MERGE = 67


def _merge_memory():
    # Several games hold largely the same assets, so on Linux each one starts with its
    # memory open to kernel same-page merging (KSM). The test process opts in, and the game
    # it starts keeps the setting. This saves memory only while KSM runs, which
    # /sys/kernel/mm/ksm/run turns on. A kernel without the option fails the call, which is
    # ignored.
    if sys.platform.startswith("linux"):
        libc = ctypes.CDLL(None, use_errno=True)
        libc.prctl(_PR_SET_MEMORY_MERGE, 1, 0, 0, 0)


def _launch_command(game, args):
    command = game.launch_command(args)
    # On Linux, setpriv from util-linux sets the game to be killed when this process dies,
    # and becomes the game, keeping its process ID
    setpriv = shutil.which("setpriv") if sys.platform.startswith("linux") else None
    if game.stops_with_process and setpriv is not None:
        return [setpriv, "--pdeathsig", "KILL", "--", *command]
    return command


def launch(game, mods, args=None):
    """Install the mods, launch the game and wait for its server. The game is owned by this
    run, so it may be restarted or stopped."""
    start = time.monotonic()
    try:
        return _launch(game, mods, args)
    finally:
        game.launch_seconds += time.monotonic() - start


def _launch(game, mods, args):
    log.info("installing kRPC (mods: %s)", ", ".join(sorted(mods)) or "none")
    game.install(sorted(mods))
    if args is None:
        args = game.test_arguments()
    # The game claims the memory it needs while it loads, as its memory does not show as in
    # use until then
    claim = contextlib.nullcontext(lambda pid: None)
    if game.memory_claims is not None:
        claim = memory.claim(
            game.memory_claims, memory.need(game.memory_estimates, mods)
        )
    with claim as started:
        log.info("launching %s", game.title())
        _merge_memory()
        game.process = subprocess.Popen(
            _launch_command(game, args),
            cwd=game.game_dir(),
            stdout=subprocess.DEVNULL,
            stderr=subprocess.DEVNULL,
        )
        started(game.process.pid)
        if not game.stops_at_exit:
            atexit.register(stop, game)
            game.stops_at_exit = True
        pid = game.process.pid
        cell = game.window_cell
        if cell is not None:
            windows.place_in_background(pid, cell[0], cell[1], game.monitor)
        connection = wait_for_server(game)
    # The peak memory of a game counts once it has loaded, as one stopped while loading
    # used less than it needs
    game.running_mods = list(mods)
    if cell is not None:
        # Again, in case the game moved its window as it applied its settings
        windows.place(pid, cell[0], cell[1], game.monitor, timeout=10)
    return connection


def terminate(game, process):
    """Stop a game process, killing it when it does not exit, and every copy of the game by
    name when the handle does not reach it."""
    if process.poll() is not None:
        return
    try:
        process.terminate()
        process.wait(timeout=30)
    except Exception:
        try:
            process.kill()
            process.wait(timeout=10)
        except Exception:
            pass
    if process.poll() is None:
        game.kill_all()


def running_peak(game):
    """The peak memory of the game this run launched, in MiB, by its mod set key, or an
    empty dict when there is no such game or its memory cannot be told."""
    if game.process is None or game.running_mods is None:
        return {}
    value = memory.peak(game.process.pid)
    if value is None:
        return {}
    return {memory.mods_key(game.running_mods): value}


def stop(game):
    """Stop the game this run launched. A game started elsewhere is left running."""
    if game.process is None:
        return
    memory.merge(game.memory_peaks, running_peak(game))
    game.running_mods = None
    process = game.process
    game.process = None
    game.connection = None
    log.info("stopping %s", game.title())
    terminate(game, process)


def call(game, function, timeout, what):
    """Return the result of function, which calls the game's server. Raise TimeoutError
    when it has not returned after timeout seconds. A game this run launched is then
    stopped, so the next test class launches a new one. The connection to a game started
    elsewhere is closed."""
    outcome = {}

    def run():
        try:
            outcome["value"] = function()
        except BaseException as error:
            outcome["error"] = error

    # The call blocks on the connection, so it runs in a thread we can stop waiting for
    thread = threading.Thread(target=run, daemon=True)
    thread.start()
    thread.join(timeout)
    if thread.is_alive():
        if game.process is not None:
            stop(game)
            action = "stopped it"
        else:
            if game.connection is not None:
                game.connection.close()
                game.connection = None
            action = "closed the connection"
        raise TimeoutError(
            "Timed out after %gs %s in %s, and %s. Check the game's log."
            % (timeout, what, game.title(), action)
        )
    if "error" in outcome:
        raise outcome["error"]
    return outcome.get("value")


def wait_for_server(game, timeout=300, interval=3):
    """Poll until the server answers, and return the connection."""
    log.info("waiting for kRPC server...")
    deadline = time.time() + timeout
    while True:
        connection = _try_connect(game)
        if connection is not None:
            # Wait for the game to settle after loading
            time.sleep(3)
            log.info("kRPC server ready")
            return connection
        if game.process is not None and game.process.poll() is not None:
            raise RuntimeError(
                "%s exited before the kRPC server became available" % game.title()
            )
        if time.time() > deadline:
            raise RuntimeError(
                "Timed out after %gs waiting for the kRPC server" % timeout
            )
        time.sleep(interval)


def _unsatisfiable_message(game, required, installed=None):
    detail = ""
    if installed is not None:
        detail = " (the game reports these mods available: %s)" % (
            ", ".join(sorted(installed)) or "none"
        )
    return (
        "Installed and launched %s with mods %s, but the game does not report them "
        "available%s. The mod may have failed to load, e.g. an incompatible version or a "
        "missing dependency. Not retrying." % (game.title(), sorted(required), detail)
    )


def _mismatch_message(game, required, installed):
    parts = []
    missing = sorted(required - installed)
    extra = sorted(installed - set(install.requirements(game, required)))
    if missing:
        parts.append("missing required mod(s): " + ", ".join(missing))
    if extra:
        parts.append("unexpected mod(s) installed: " + ", ".join(extra))
    return (
        "The running %s has the wrong mods (%s). It was not started by the tests, so it "
        "will not be modified. Restart it with the correct mods, e.g. `%s`, or run the "
        "suite without --no-launch and let it manage the game."
        % (game.title(), "; ".join(parts), game.run_command(required))
    )


def _binding_problems(game, conn, required):
    """The problems of the required mods' integrations, or None when each bound in full."""
    names = {game.mod(request).name for request in required}
    problems = game.mod_problems(conn)
    found = [
        "%s: %s" % (name, problems[name]) for name in sorted(names & set(problems))
    ]
    if not found:
        return None
    return (
        "The required mods' integrations did not bind in full in %s (%s). A mod update may "
        "have renamed or removed a member kRPC uses." % (game.title(), "; ".join(found))
    )


def ensure(game, mods=()):
    """Ensure a server is running with exactly the required mods.

    - Server up with the required mods: return.
    - Server up with other mods: restart the game when this run launched it, and raise
      otherwise.
    - No server: launch the game with the required mods, unless auto-launch is off.

    Then raise when a required mod's integration failed to load or bound a stub.
    """
    required = {game.mod(request).id for request in mods}
    if frozenset(required) in game.unsatisfiable:
        raise RuntimeError(_unsatisfiable_message(game, required))
    conn = _try_connect(game)
    if conn is not None:
        installed = loaded_mods(game, conn, required)
        if _matches(game, required, installed):
            problems = _binding_problems(game, conn, required)
            if problems is not None:
                raise RuntimeError(problems)
            return
        if game.process is None:
            raise RuntimeError(_mismatch_message(game, required, installed))
        log.info(
            "required mods changed (%s -> %s), restarting %s",
            ", ".join(sorted(installed)) or "none",
            ", ".join(sorted(required)) or "none",
            game.title(),
        )
        stop(game)
    elif not game.auto_launch:
        raise RuntimeError(
            "No kRPC server is reachable and auto-launch is disabled (--no-launch). Start "
            "%s first, e.g. `%s`, and wait for it to load."
            % (game.title(), game.run_command(required))
        )
    # Launch, and check the required mods loaded before any test runs against the game
    conn = launch(game, required)
    installed = loaded_mods(game, conn, required)
    if not _matches(game, required, installed):
        game.unsatisfiable.add(frozenset(required))
        stop(game)
        raise RuntimeError(_unsatisfiable_message(game, required, installed))
    problems = _binding_problems(game, conn, required)
    if problems is not None:
        raise RuntimeError(problems)


def file_stat(path):
    """The stat of the file at path, or None if it does not exist."""
    try:
        return os.stat(path)
    except FileNotFoundError:
        return None


def _open(path):
    """The file at path opened for binary reading, or None if it does not exist."""
    try:
        return open(path, "rb")
    except FileNotFoundError:
        return None


def _identity(stat):
    return (stat.st_ino, stat.st_size, stat.st_mtime_ns)


def follow_log(path, keep, process, previous):
    """Print the lines appended to the log at path for which keep(line) is true, a small
    stand-in for `tail -F path | grep`. previous is the stat of the log before the game was
    launched, or None. Returns when the game exits."""

    def emit(data):
        # Windows builds end lines with CRLF
        line = data.rstrip(b"\r").decode("utf-8", errors="replace")
        if keep(line):
            sys.stdout.write(line + "\n")
            sys.stdout.flush()

    # Wait for the game to start the log of this run
    while True:
        stat = file_stat(path)
        if stat is not None and (
            previous is None or _identity(stat) != _identity(previous)
        ):
            break
        if process.poll() is not None:
            return
        time.sleep(0.5)

    log_file = _open(path)
    # An incomplete last line, held back until its newline is written
    pending = b""
    exited = False
    try:
        while True:
            data = log_file.read() if log_file is not None else b""
            if data:
                *lines, pending = (pending + data).split(b"\n")
                for line in lines:
                    emit(line)
                continue
            if exited:
                if pending:
                    emit(pending)
                return
            if process.poll() is not None:
                # Read once more, for lines written just before the game exited
                exited = True
                continue
            # Reopen the log if the game truncated or replaced it
            stat = file_stat(path)
            if stat is not None and (
                log_file is None
                or stat.st_ino != os.fstat(log_file.fileno()).st_ino
                or stat.st_size < log_file.tell()
            ):
                if log_file is not None:
                    log_file.close()
                log_file = _open(path)
                pending = b""
                continue
            time.sleep(0.1)
    finally:
        if log_file is not None:
            log_file.close()
