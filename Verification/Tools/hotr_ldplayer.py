"""Locate the optional LDPlayer console without launching a device."""
import os
from pathlib import Path
import re
import shutil


def find_ldconsole() -> Path:
    name = "ldconsole.exe"
    configured = os.environ.get("HOTR_LDCONSOLE") or shutil.which(name)
    if configured:
        return Path(configured)
    if os.name == "nt":
        import winreg

        key = r"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\LDPlayer14"
        for hive in (winreg.HKEY_CURRENT_USER, winreg.HKEY_LOCAL_MACHINE):
            for view in (winreg.KEY_WOW64_32KEY, winreg.KEY_WOW64_64KEY):
                try:
                    with winreg.OpenKey(hive, key, 0, winreg.KEY_READ | view) as entry:
                        icon, _ = winreg.QueryValueEx(entry, "DisplayIcon")
                except OSError:
                    continue
                # DisplayIcon may quote the path and include a trailing icon index.
                icon = re.sub(r",\s*-?\d+\s*$", "", icon).strip().strip('"')
                candidate = Path(os.path.expandvars(icon)).parent / name
                if candidate.is_absolute() and candidate.is_file():
                    return candidate
    # AVD, physical-device and report commands also import these scripts.
    return Path(name)
