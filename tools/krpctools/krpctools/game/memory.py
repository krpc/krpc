"""Keeping the games of a run within the machine's memory.

A run with -n starts no more games than fit in the available memory, less a reserve. Each
game's need is the peak memory of a game with the same mods in an earlier run, or a default
before one is recorded. While the run goes on, a worker launches a game only when the memory
not claimed by the other games still loading covers the game's need.

The checks read /proc, so they apply on Linux only.
"""

import contextlib
import json
import logging
import os
import time

try:
    import fcntl
except ImportError:
    fcntl = None

log = logging.getLogger("krpctools.game")

# The memory a game needs when no run has recorded one, in MiB
DEFAULT_GAME_MEMORY = 4096

# The memory kept free for the rest of the machine and the test processes, in MiB
RESERVE = 4096

# How long a worker waits for memory to launch its game, in seconds
WAIT_TIMEOUT = 30 * 60


def mods_key(mods):
    """The key a mod set's memory is recorded under."""
    return ",".join(sorted(mods))


def _proc_field(path, field):
    # A field of a /proc file given in kB, in MiB
    try:
        with open(path, encoding="ascii") as f:
            for line in f:
                if line.startswith(field + ":"):
                    return int(line.split()[1]) // 1024
    except OSError:
        pass
    return None


def available():
    """The memory available to start new processes, in MiB, or None when it cannot be
    told."""
    return _proc_field("/proc/meminfo", "MemAvailable")


def peak(pid):
    """The peak resident memory of the process, in MiB, or None when it cannot be told."""
    return _proc_field("/proc/%d/status" % pid, "VmHWM")


def resident(pid):
    """The resident memory of the process, in MiB, or None when it cannot be told."""
    return _proc_field("/proc/%d/status" % pid, "VmRSS")


def merge(peaks, more):
    """Merge the peaks, in MiB by mod set key, of more into peaks, keeping the larger."""
    for key, value in more.items():
        peaks[key] = max(peaks.get(key, 0), value)


def need(estimates, mods=None):
    """The memory a game needs, in MiB: the recorded peak for its mod set, or for no mod set
    given, the largest one recorded."""
    if mods is not None:
        return estimates.get(mods_key(mods), DEFAULT_GAME_MEMORY)
    return max(estimates.values(), default=DEFAULT_GAME_MEMORY)


def fitting(count, estimates):
    """The number of games, at most count, that fit in the available memory, and the
    available memory in MiB. The count is unchanged when the memory cannot be told."""
    free = available()
    if free is None:
        return count, None
    return max(1, min(count, (free - RESERVE) // need(estimates))), free


@contextlib.contextmanager
def claim(path, amount):
    """Claim amount MiB of the available memory for a game while it loads. Waits until the
    memory not claimed by other workers covers it, and fails after WAIT_TIMEOUT. Yields a
    function to call with the game's process ID once it starts. Claims nothing where there
    is no fcntl, such as on Windows."""
    if fcntl is None:
        yield _ignore
        return
    key = str(os.getpid())
    deadline = time.time() + WAIT_TIMEOUT
    waiting = False
    while True:
        with _locked(path) as claims:
            others = sum(
                _outstanding(value) for worker, value in claims.items() if worker != key
            )
            free = available()
            if free is None or free - others - RESERVE >= amount:
                claims[key] = {"amount": amount, "game": None}
                break
        if not waiting:
            log.info(
                "waiting for memory: the game needs %d MiB, %d MiB is available and "
                "%d MiB is claimed by games loading",
                amount,
                free,
                others,
            )
            waiting = True
        if time.time() > deadline:
            raise RuntimeError(
                "Timed out after %gs waiting for %d MiB of memory to launch the game"
                % (WAIT_TIMEOUT, amount)
            )
        time.sleep(5)

    def started(pid):
        with _locked(path) as claims:
            if key in claims:
                claims[key]["game"] = pid

    try:
        yield started
    finally:
        with _locked(path) as claims:
            claims.pop(key, None)


def _ignore(pid):
    pass


def _outstanding(value):
    # The part of a claim its game has not taken yet, in MiB. The available memory already
    # leaves out the part it has taken.
    game = value["game"]
    taken = resident(game) if game is not None else None
    return max(0, value["amount"] - (taken or 0))


def _alive(pid):
    try:
        os.kill(pid, 0)
    except ProcessLookupError:
        return False
    except PermissionError:
        pass
    return True


@contextlib.contextmanager
def _locked(path):
    # The claims of every worker, read and written under an exclusive lock
    assert fcntl is not None
    with open(path + ".lock", "w", encoding="ascii") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        claims = {}
        if os.path.exists(path):
            with open(path, encoding="ascii") as f:
                claims = json.load(f)
        # A worker killed while its game loaded leaves its claim behind
        claims = {
            worker: value for worker, value in claims.items() if _alive(int(worker))
        }
        yield claims
        # Replaced whole, as a worker killed during the write would leave a part
        with open(path + ".new", "w", encoding="ascii") as f:
            json.dump(claims, f)
        os.replace(path + ".new", path)
