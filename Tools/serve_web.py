#!/usr/bin/env python3
"""Serves the web build on the local network, so phones on the same Wi-Fi can open it.

Unity's build files are already gzipped, and browsers only unpack them if the server says so.
Usage: python3 Tools/serve_web.py [port]
"""

import contextlib
import functools
import http.server
import pathlib
import socket
import sys

BUILD = pathlib.Path(__file__).resolve().parent.parent / "Builds/Web"


class WebBuildHandler(http.server.SimpleHTTPRequestHandler):
    def guess_type(self, path):
        name = str(path).removesuffix(".gz")
        return (
            "application/wasm" if name.endswith(".wasm") else super().guess_type(name)
        )

    def end_headers(self):
        if self.path.partition("?")[0].endswith(".gz"):
            self.send_header("Content-Encoding", "gzip")
        self.send_header("Cache-Control", "no-cache")
        super().end_headers()


def local_address():
    # Connecting a UDP socket sends nothing; it only picks the network card that would be used.
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as probe:
        probe.connect(("192.0.2.1", 9))
        return probe.getsockname()[0]


def main():
    port = int(sys.argv[1]) if len(sys.argv) > 1 else 8087
    if not (BUILD / "index.html").exists():
        sys.exit("No web build in Builds/Web. Run BuildScripts.BuildWeb first.")
    handler = functools.partial(WebBuildHandler, directory=str(BUILD))
    with http.server.ThreadingHTTPServer(("", port), handler) as server:
        print(f"On this computer: http://localhost:{port}")
        print(f"On a phone:       http://{local_address()}:{port}", flush=True)
        with contextlib.suppress(KeyboardInterrupt):
            server.serve_forever()


if __name__ == "__main__":
    main()
