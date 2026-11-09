"""Temporary QA-only CONNECT tunnel for one staging host via a chosen local interface.

Listens on PC loopback. Use ``adb reverse`` to expose it to an emulator; no
request headers, URLs, access tokens or response bodies are logged.
"""

import argparse
import ipaddress
import select
import socket
import socketserver

ALLOWED_AUTHORITY = b"api.novamind-it.ru:443"


class Handler(socketserver.BaseRequestHandler):
    def handle(self):
        request = self.request
        request.settimeout(12)
        header = bytearray()
        while not header.endswith(b"\r\n\r\n") and len(header) < 8192:
            part = request.recv(1)
            if not part:
                return
            header.extend(part)
        first = bytes(header).split(b"\r\n", 1)[0].split(b" ")
        if len(first) != 3 or first[0] != b"CONNECT" or first[1].lower() != ALLOWED_AUTHORITY:
            request.sendall(b"HTTP/1.1 403 Forbidden\r\nContent-Length: 0\r\n\r\n")
            return
        try:
            upstream = socket.create_connection(
                ("api.novamind-it.ru", 443), timeout=12,
                source_address=(self.server.source_ip, 0),
            )
        except OSError:
            request.sendall(b"HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\n\r\n")
            return
        with upstream:
            request.sendall(b"HTTP/1.1 200 Connection Established\r\n\r\n")
            request.settimeout(None)
            upstream.settimeout(None)
            sockets = (request, upstream)
            while True:
                readable, _, _ = select.select(sockets, (), (), 120)
                if not readable:
                    return
                for source in readable:
                    data = source.recv(65536)
                    if not data:
                        return
                    target = upstream if source is request else request
                    target.sendall(data)


class Server(socketserver.ThreadingTCPServer):
    allow_reuse_address = True
    daemon_threads = True


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--source-ip", required=True)
    parser.add_argument("--port", type=int, default=18888)
    args = parser.parse_args()
    ipaddress.IPv4Address(args.source_ip)
    if not 1024 <= args.port <= 65535:
        parser.error("port must be in 1024..65535")
    with Server(("127.0.0.1", args.port), Handler) as server:
        server.source_ip = args.source_ip
        print(f"QA CONNECT tunnel ready on 127.0.0.1:{args.port}", flush=True)
        server.serve_forever()


if __name__ == "__main__":
    main()
