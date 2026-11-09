"""Capture the dedicated LDPlayer window without taking desktop focus."""

import ctypes
from ctypes import wintypes
from pathlib import Path
import sys

from PIL import Image


class BitmapHeader(ctypes.Structure):
    _fields_ = [
        ("size", wintypes.DWORD), ("width", wintypes.LONG),
        ("height", wintypes.LONG), ("planes", wintypes.WORD),
        ("bits", wintypes.WORD), ("compression", wintypes.DWORD),
        ("image_size", wintypes.DWORD), ("xppm", wintypes.LONG),
        ("yppm", wintypes.LONG), ("used", wintypes.DWORD),
        ("important", wintypes.DWORD),
    ]


class BitmapInfo(ctypes.Structure):
    _fields_ = [("header", BitmapHeader), ("colors", wintypes.DWORD * 1)]


def capture(hwnd: int, output: Path) -> None:
    user = ctypes.windll.user32
    gdi = ctypes.windll.gdi32
    rect = wintypes.RECT()
    if not user.GetWindowRect(hwnd, ctypes.byref(rect)):
        raise RuntimeError("LDPlayer window was not found")
    width, height = rect.right - rect.left, rect.bottom - rect.top
    source = user.GetWindowDC(hwnd)
    memory = gdi.CreateCompatibleDC(source)
    bitmap = gdi.CreateCompatibleBitmap(source, width, height)
    old = gdi.SelectObject(memory, bitmap)
    try:
        if not user.PrintWindow(hwnd, memory, 2):
            raise RuntimeError("PrintWindow failed")
        info = BitmapInfo()
        info.header.size = ctypes.sizeof(BitmapHeader)
        info.header.width = width
        info.header.height = -height
        info.header.planes = 1
        info.header.bits = 32
        pixels = ctypes.create_string_buffer(width * height * 4)
        if gdi.GetDIBits(memory, bitmap, 0, height, pixels, ctypes.byref(info), 0) != height:
            raise RuntimeError("GetDIBits failed")
        image = Image.frombuffer("RGBA", (width, height), pixels, "raw", "BGRA", 0, 1)
        output.parent.mkdir(parents=True, exist_ok=True)
        image.save(output)
    finally:
        gdi.SelectObject(memory, old)
        gdi.DeleteObject(bitmap)
        gdi.DeleteDC(memory)
        user.ReleaseDC(hwnd, source)


if __name__ == "__main__":
    capture(int(sys.argv[1]), Path(sys.argv[2]))
