"""pytest plugin for tests against a live game.

Opt-in: load it with ``pytest -p krpctools.game.pytest_plugin``. It adds the options that choose
the game and override what it sets, and orders the collected tests by their required mods,
so the game restarts at most once per mod set.

The game comes from ``--game``, or from a suite's ``conftest.py``, which builds the game
object and passes it to :func:`krpctools.game.game.register`. The test classes are
``krpctools.game.testcase.TestCase`` subclasses, which launch the game from ``setUpClass``.

With pytest-xdist, ``-n N`` runs the tests on N games at once, as :mod:`.parallel` describes.
"""

import sys

import pytest

from . import game, memory, scheduling

# The pytest cache key of the tests' recorded durations, by node ID
DURATIONS = "krpctools/game/durations"

# The pytest cache key of the games' recorded peak memory in MiB, by mod set
MEMORY = "krpctools/game/memory"


def _mod_source(name, source):
    if "==" in name:
        raise ValueError(
            "--mod takes a mod name, and replaces its latest pinned version, got %r"
            % name
        )
    return name, source


def add_options(group, launching=True):
    """Add the options that choose a game and override what it sets. launching adds those
    for a run that launches the game itself."""
    group.addoption(
        "--game",
        metavar="GAME",
        help="the game to test against: %s, or module:object for a game defined in "
        "Python code" % ", ".join(sorted(game.GAMES)),
    )
    group.addoption(
        "--game-dir",
        metavar="DIR",
        help="the game's install directory, in place of its environment variable",
    )
    group.addoption(
        "--krpc",
        metavar="SOURCE",
        help="the kRPC archive to install, as a path or a URL, in place of the game's "
        "(for ksp, the release this package was built with)",
    )
    group.addoption(
        "--mod",
        action="append",
        nargs=2,
        default=[],
        metavar=("NAME", "SOURCE"),
        help="install the named mod from a path or a URL, in place of its latest pinned "
        "archive",
    )
    group.addoption(
        "--skip-install-check",
        action="store_true",
        default=False,
        help="skip the check that the install holds only the game, kRPC and the requested "
        "mods, to launch with an unmanaged mod installed",
    )
    group.addoption(
        "--keep-game-settings",
        action="store_true",
        default=False,
        help="leave the game's own settings, such as its graphics and window size, in "
        "place of installing those the tests run with",
    )
    group.addoption(
        "--skip-mod-install",
        action="store_true",
        default=False,
        help="leave the installed mods as they are, to launch with a locally built mod",
    )
    if not launching:
        return
    group.addoption(
        "--no-launch",
        action="store_true",
        default=False,
        help="require an already-running game, in place of launching one",
    )
    group.addoption(
        "--address",
        metavar="ADDRESS",
        help="the address of the game's server (default: 127.0.0.1)",
    )
    group.addoption(
        "--game-monitor",
        metavar="NAME",
        help="with -n, the monitor the game windows are arranged on, such as DP-2 "
        "(default: the primary monitor)",
    )
    group.addoption(
        "--game-copies",
        metavar="DIR",
        help="with -n, the directory of the copies of the install the games after the "
        "first run from, made as needed (default: the install directory with -copies "
        "appended)",
    )


def options(get):
    """The game options from the command line, given get(name) for each option."""
    return {
        "game": get("game"),
        "directory": get("game_dir"),
        "krpc": get("krpc"),
        "mod_sources": dict(_mod_source(*value) for value in get("mod") or []),
        "auto_launch": False if get("no_launch") else None,
        "check_install": False if get("skip_install_check") else None,
        "install_mods": False if get("skip_mod_install") else None,
        "game_settings": False if get("keep_game_settings") else None,
        "address": get("address"),
        "copies": get("game_copies"),
        "monitor": get("game_monitor"),
    }


def _workers(config):
    """The number of games the run tests on at once: xdist's worker count, or 0 without
    xdist."""
    if not config.pluginmanager.hasplugin("xdist"):
        return 0
    return config.getoption("numprocesses", None) or 0


def pytest_addoption(parser):
    add_options(parser.getgroup("krpctools.game", "tests against a live game"))


def pytest_configure(config):
    settings = options(config.getoption)
    workerinput = getattr(config, "workerinput", None)
    plugin = None
    if workerinput is not None:
        # An xdist worker drives the game of its index, gw<index>. A worker past the count
        # replaces one that crashed, and the scheduler gives it no tests. A worker that only
        # collects needs no copy of the install.
        index = int(workerinput["workerid"][2:])
        if index < workerinput["workercount"] and not config.option.collectonly:
            settings["instance"] = index
            settings["instances"] = workerinput["workercount"]
            from . import parallel

            settings["memory_estimates"] = workerinput.get(parallel.MEMORY_ESTIMATES)
            settings["memory_claims"] = workerinput.get(parallel.MEMORY_CLAIMS)
    elif _workers(config):
        if not sys.platform.startswith("linux"):
            raise pytest.UsageError("-n runs the games on Linux only")
        if settings["auto_launch"] is False:
            raise pytest.UsageError(
                "-n launches its games, so --no-launch does not apply"
            )
        if settings["address"] is not None:
            raise pytest.UsageError(
                "-n gives each game its own address, so --address does not apply"
            )
        from . import parallel

        estimates = _cached(config, MEMORY)
        _fit_to_memory(config, estimates)
        plugin = parallel.Plugin(_cached(config, DURATIONS), estimates, peaks)
        config.pluginmanager.register(plugin, "krpctools-game-parallel")
    try:
        game.configure(**settings)
    except ValueError as ex:
        raise pytest.UsageError(str(ex)) from ex
    if plugin is not None:
        plugin.prepared = _prepare(config, settings["game"])


def _prepare(config, spec):
    # The controller prepares what the games install before the workers start, which they
    # find in its environment. A game registered from a conftest.py is known only to the
    # workers, as the controller collects no tests, so each worker prepares its own.
    if config.option.collectonly or (spec is None and game.registered() is None):
        return False
    try:
        the_game = game.current()
    except (ValueError, RuntimeError, ImportError, AttributeError) as ex:
        raise pytest.UsageError(str(ex)) from ex
    the_game.prepare()
    return True


# Why the run starts fewer games than -n asks for, reported in the header
_capped = []


def _fit_to_memory(config, estimates):
    # Start no more games than fit in memory. xdist starts one worker per entry of --tx,
    # which -n sets.
    count = _workers(config)
    fit, free = memory.fitting(count, estimates)
    if fit >= count or config.option.tx != ["popen"] * count:
        return
    config.option.numprocesses = fit
    config.option.tx = ["popen"] * fit
    _capped.append(
        "krpctools.game: starting %d games in place of %d, as %d MiB is available and "
        "each game needs %d MiB, with %d MiB kept free"
        % (fit, count, free, memory.need(estimates), memory.RESERVE)
    )


def pytest_report_header():
    return list(_capped)


@pytest.hookimpl(tryfirst=True)
def pytest_collection_finish(session):
    # An xdist worker writes the tests it collected for the scheduler, before xdist sends
    # their node IDs
    workerinput = getattr(session.config, "workerinput", None)
    if workerinput is not None:
        _write_tests(workerinput, session.items)
    # Every conftest.py has registered its game by now. Resolving the game here reports a bad
    # option once, in place of an error in each test class.
    if not any(_needs_game(item) for item in session.items):
        return
    try:
        the_game = game.current()
    except (ValueError, RuntimeError, ImportError, AttributeError, OSError) as ex:
        raise pytest.UsageError(str(ex)) from ex
    if _prepares(session.config):
        the_game.prepare()


def _prepares(config):
    # Whether this is a worker whose controller did not prepare the game
    from . import parallel

    workerinput = getattr(config, "workerinput", None)
    return (
        workerinput is not None
        and not workerinput.get(parallel.PREPARED, True)
        and not config.option.collectonly
    )


def _write_tests(workerinput, items):
    from . import parallel

    directory = workerinput.get(parallel.TESTS_DIRECTORY)
    if directory is None:
        return
    tests = [
        scheduling.Test(
            item.nodeid,
            tuple(_mods(item)),
            item.get_closest_marker("slow") is not None,
            getattr(getattr(item, "cls", None), "independent_tests", False),
        )
        for item in items
    ]
    parallel.write_tests(directory, workerinput["workerid"], tests)


def _needs_game(item):
    return getattr(getattr(item, "cls", None), "game_required", False)


def _mods(item):
    cls = getattr(item, "cls", None)
    return sorted(getattr(cls, "mods", []) or [])


def pytest_collection_modifyitems(items):
    # Stock tests first, then each distinct mod set. The sort is stable, so tests move only
    # as much as needed to keep each mod set together.
    items.sort(key=lambda item: (bool(_mods(item)), _mods(item)))


# The duration of each test this run, by node ID
_durations = {}

# The time spent launching the game that earlier reports already carry, in seconds
_launch_reported = 0.0


@pytest.hookimpl(wrapper=True)
def pytest_runtest_makereport(item, call):
    # A report carries the time its phase spent launching the game. xdist sends the
    # attribute to the controller with the rest of the report.
    global _launch_reported  # noqa: PLW0603
    report = yield
    the_game = game.registered()
    if the_game is not None and the_game.launch_seconds > _launch_reported:
        report.krpctools_game_launch = the_game.launch_seconds - _launch_reported
        _launch_reported = the_game.launch_seconds
    return report


def pytest_runtest_logreport(report):
    # The controller records how long each test took, setup and teardown included, for the
    # scheduler of a later run with -n. A game launch is left out, as it falls on whichever
    # test runs first on a game.
    duration = report.duration - getattr(report, "krpctools_game_launch", 0.0)
    _durations[report.nodeid] = _durations.get(report.nodeid, 0.0) + max(0.0, duration)


# The peak memory of the games this run, in MiB, by mod set
peaks = {}


def pytest_sessionfinish(session):
    config = session.config
    # The peak memory of the game still running, which an xdist worker sends to the
    # controller with its results
    the_game = game.registered()
    if the_game is not None:
        from . import launch

        memory.merge(peaks, the_game.memory_peaks)
        memory.merge(peaks, launch.running_peak(the_game))
    workeroutput = getattr(config, "workeroutput", None)
    if workeroutput is not None:
        from . import parallel

        workeroutput[parallel.MEMORY_PEAKS] = dict(peaks)
        # The worker has no more tests, though xdist keeps its process until the whole run
        # ends, so its game stops now
        if the_game is not None:
            the_game.stop()
        return
    cache = _cache(config)
    if cache is None:
        return
    if _durations:
        _update_cache(cache, DURATIONS, _durations)
        _durations.clear()
    if peaks:
        _update_cache(cache, MEMORY, peaks)


def _cache(config):
    # The cache is missing with -p no:cacheprovider
    return getattr(config, "cache", None)


def _cached(config, key):
    cache = _cache(config)
    return cache.get(key, {}) if cache is not None else {}


def _update_cache(cache, key, values):
    cached = cache.get(key, {})
    cached.update(values)
    cache.set(key, cached)


def pytest_report_collectionfinish(items):
    # After "collected N items", each mod set in run order with its test count. Each set is
    # one game load.
    counts = {}
    for item in items:
        label = ", ".join(_mods(item)) or "(no mods)"
        counts[label] = counts.get(label, 0) + 1
    if not counts:
        return None
    summary = ", ".join("%s: %d" % (label, count) for label, count in counts.items())
    return "krpctools.game: test plan - " + summary
