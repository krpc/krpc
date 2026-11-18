"""Arranging the windows of several games in a grid on a monitor, the primary one unless
another is named, so each one can be watched. The windows keep their size. On a monitor too
small for the grid they overlap, evenly spaced.

The grid is for runs with -n, which are Linux only. Moving windows needs pywinctl and X11.
Without them, or without a monitor to place them on, the windows stay where they open.
"""

import logging
import math
import threading
import time

log = logging.getLogger("krpctools.game")


def positions(count, size, area):
    """The top-left corners of count windows of size (width, height) in a grid on the area
    (x, y, width, height). The grid has the shape that leaves the most room for each window.
    A grid larger than the area overlaps its windows evenly, and keeps them inside it."""
    width, height = size
    left, top, area_width, area_height = area

    def room(columns):
        rows = math.ceil(count / columns)
        return min(area_width / (columns * width), area_height / (rows * height))

    columns = max(range(1, count + 1), key=room)
    rows = math.ceil(count / columns)

    def step(cells, length, total):
        if cells == 1:
            return 0
        return max(0, min(length, (total - length) / (cells - 1)))

    step_x = step(columns, width, area_width)
    step_y = step(rows, height, area_height)
    return [
        (left + int(i % columns * step_x), top + int(i // columns * step_y))
        for i in range(count)
    ]


def monitors():
    """The names of the monitors, primary first."""
    import pymonctl

    return [
        monitor.name
        for monitor in sorted(
            pymonctl.getAllMonitors(), key=lambda monitor: not monitor.isPrimary
        )
    ]


def _monitor_area(name):
    """The work area of the named monitor, or the primary one, as (x, y, width, height), or
    None when there is no such monitor."""
    import pymonctl

    if name is None:
        monitor = next(
            (monitor for monitor in pymonctl.getAllMonitors() if monitor.isPrimary),
            None,
        )
    else:
        monitor = pymonctl.findMonitorWithName(name)
    if monitor is None or monitor.box is None:
        return None
    box = monitor.box
    left, top = box.left, box.top
    right, bottom = left + box.width, top + box.height
    # The work area leaves out panels. On X11 it spans every monitor, so it is clipped to
    # the monitor's own box.
    area = monitor.workarea
    if area is not None:
        left, top = max(left, area.left), max(top, area.top)
        right, bottom = min(right, area.right), min(bottom, area.bottom)
    return left, top, right - left, bottom - top


def _window(pid):
    import pywinctl

    for window in pywinctl.getAllWindows():
        if window.getPID() == pid:
            return window
    return None


def place(pid, index, count, monitor=None, timeout=120):
    """Move the window of the game with process ID pid to cell index of a grid of count
    windows on the named monitor, or the primary one, once the window exists. Returns
    whether the window was moved."""
    try:
        area = _monitor_area(monitor)
        if area is None:
            log.info(
                "not arranging the game windows: no monitor %s (monitors: %s)",
                "named %s" % monitor if monitor else "marked primary",
                ", ".join(monitors()) or "none",
            )
            return False
        deadline = time.time() + timeout
        while (window := _window(pid)) is None:
            if time.time() > deadline:
                return False
            time.sleep(1)
        size = window.size
        x, y = positions(count, (size.width, size.height), area)[index]
        window.moveTo(x, y)
    except Exception as ex:
        log.info("not arranging the game windows: %s", ex)
        return False
    return True


def place_in_background(pid, index, count, monitor=None):
    """Place the game's window from a thread, as the window opens a while after the game
    starts."""
    threading.Thread(
        target=place, args=(pid, index, count, monitor), daemon=True
    ).start()
