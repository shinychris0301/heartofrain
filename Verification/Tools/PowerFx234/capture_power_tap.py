"""Tap the dedicated LDPlayer render window and capture the effect without ADB."""

import ctypes
import sys
import time
from pathlib import Path

from capture_ldplayer_window import capture


root = int(sys.argv[1])
render = int(sys.argv[2])
x = int(sys.argv[3])
y = int(sys.argv[4])
out = Path(sys.argv[5])
out.mkdir(parents=True, exist_ok=True)
user = ctypes.windll.user32
position = (y << 16) | x
start = time.perf_counter()
capture(root, out / "000.png")
user.PostMessageW(render, 0x0201, 1, position)
time.sleep(0.06)
user.PostMessageW(render, 0x0202, 0, position)
for index in range(1, 25):
    capture(root, out / f"{index:03d}.png")
    target = start + index * 0.06
    if target > time.perf_counter():
        time.sleep(target - time.perf_counter())
