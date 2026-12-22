"""Read fixed Android metadata from the existing private, loopback ADB server."""
import re
import socket
import struct
import time


def command(args):
    args = tuple(map(str, args))
    if args in (("get-state",), ("shell", "cat", "/proc/sys/kernel/random/boot_id"),
                ("shell", "dumpsys", "window"), ("shell", "wm", "size"), ("shell", "pidof", "screenrecord")):
        return " ".join(args[1:]) if args[0] == "shell" else args[0]
    if len(args) == 3 and args[:2] == ("shell", "cat") and re.fullmatch(r"/proc/[1-9][0-9]*/cmdline", args[2]):
        return "cat " + args[2]
    return None


def read(name, timeout, check=True):
    # This route serves only the separately installed research emulator.
    if name != "get-state" and command(("shell", *name.split())) != name:
        raise ValueError("Unrecognized research metadata command")
    deadline = time.monotonic() + timeout
    with socket.create_connection(("127.0.0.1", 5047), timeout) as client:
        def exact(count):
            data = bytearray()
            while len(data) < count:
                left = deadline - time.monotonic()
                if left <= 0:
                    raise TimeoutError("Research ADB metadata timed out")
                client.settimeout(left)
                chunk = client.recv(count - len(data))
                if not chunk:
                    raise OSError("Incomplete research ADB metadata")
                data.extend(chunk)
            return bytes(data)

        def request(service):
            encoded = service.encode("ascii")
            client.sendall(f"{len(encoded):04x}".encode("ascii") + encoded)
            if exact(4) != b"OKAY":
                raise OSError("Research ADB server rejected the metadata request")

        if name == "get-state":
            request("host-serial:127.0.0.1:6610:get-state")
            count = int(exact(4), 16)
            if count > 64:
                raise OSError("Unexpected ADB transport state")
            return exact(count)
        request("host:transport:127.0.0.1:6610")
        request("shell,v2,raw:" + name)
        output = bytearray()
        while True:
            stream, count = struct.unpack("<BI", exact(5))
            if count > 1024 * 1024 or len(output) + count > 4 * 1024 * 1024:
                raise OSError("Research ADB metadata exceeds its bound")
            data = exact(count)
            if stream == 1:
                output.extend(data)
            elif stream == 3:
                if len(data) != 1 or (data[0] != 0 and check):
                    raise OSError("Android metadata command failed")
                return bytes(output)
            elif stream != 2:
                raise OSError("Unexpected Android metadata stream")
