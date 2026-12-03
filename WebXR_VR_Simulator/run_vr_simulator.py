#!/usr/bin/env python3
"""
Standalone HTTPS + HTTP Launcher for The Dilution Meta Quest 3 WebXR VR Simulator.

- Zero third-party Python dependencies (uses Python 3 standard library only).
- Automatically generates a local self-signed TLS certificate in ./certs/ on first run
  so Meta Quest 3 Built-in Browser unlocks WebXR wirelessly over Wi-Fi.
- Serves the full ISO-5 Pharmaceutical Cleanroom & myCobot 280 Pi autonomous
  compounding dilution simulation at https://<YOUR_LAN_IP>:8443/vr.
"""

from __future__ import annotations

import argparse
import http.server
import mimetypes
import os
import shutil
import socket
import ssl
import subprocess
import sys
import threading
from pathlib import Path

BASE_DIR = Path(__file__).resolve().parent
STATIC_DIR = BASE_DIR / "static"
CERTS_DIR = BASE_DIR / "certs"
CERT_FILE = CERTS_DIR / "cert.pem"
KEY_FILE = CERTS_DIR / "key.pem"

# Ensure consistent MIME types on Windows/macOS/Linux
mimetypes.add_type("application/javascript", ".js")
mimetypes.add_type("application/javascript", ".mjs")
mimetypes.add_type("application/json", ".json")
mimetypes.add_type("application/octet-stream", ".bin")


def detect_lan_ip() -> str:
    """Detect the primary LAN IPv4 address for Meta Quest 3 Wi-Fi access."""
    try:
        with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as s:
            s.connect(("8.8.8.8", 80))
            return s.getsockname()[0]
    except OSError:
        return "127.0.0.1"


def find_openssl() -> str | None:
    """Locate an openssl binary on PATH or common Windows Git installations."""
    found = shutil.which("openssl")
    if found:
        return found
    candidates = [
        r"C:\Program Files\Git\usr\bin\openssl.exe",
        r"C:\Program Files\Git\mingw64\bin\openssl.exe",
        r"C:\Program Files (x86)\Git\usr\bin\openssl.exe",
    ]
    for path in candidates:
        if os.path.isfile(path):
            return path
    return None


def ensure_tls_cert(lan_ip: str) -> bool:
    """Generate a local self-signed certificate if certs/cert.pem or key.pem is missing."""
    if CERT_FILE.is_file() and KEY_FILE.is_file():
        return True

    openssl_bin = find_openssl()
    if not openssl_bin:
        print(
            "[WARN] OpenSSL was not found. HTTPS (:8443) cannot start without a TLS certificate.\n"
            "       Install Git for Windows (includes OpenSSL) or OpenSSL, then re-run this script.\n"
            "       Desktop preview will still run over HTTP."
        )
        return False

    CERTS_DIR.mkdir(parents=True, exist_ok=True)
    san = f"DNS:localhost,IP:127.0.0.1,IP:{lan_ip}"
    cmd = [
        openssl_bin,
        "req",
        "-x509",
        "-newkey",
        "rsa:2048",
        "-nodes",
        "-keyout",
        str(KEY_FILE),
        "-out",
        str(CERT_FILE),
        "-days",
        "365",
        "-subj",
        "/CN=TheDilution-VRSimulator",
        "-addext",
        f"subjectAltName={san}",
    ]
    print(f"[TLS] Generating local self-signed certificate for {lan_ip} ...")
    res = subprocess.run(cmd, capture_output=True, text=True)
    if res.returncode != 0:
        # Fallback without -addext for older OpenSSL versions
        cmd_fallback = cmd[:-2]
        res = subprocess.run(cmd_fallback, capture_output=True, text=True)
    if res.returncode != 0:
        print(f"[WARN] Could not generate TLS certificate: {res.stderr.strip()}")
        return False
    print(f"[TLS] Saved local certificate to {CERTS_DIR} (gitignored).")
    return True


class VRSimulatorHandler(http.server.SimpleHTTPRequestHandler):
    """Serves WebXR VR simulator assets and routes / and /vr to vr.html."""

    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=str(STATIC_DIR), **kwargs)

    def do_GET(self):
        clean_path = self.path.split("?", 1)[0]
        if clean_path in ("/", "/vr", "/vr/"):
            self.path = "/vr.html"
        elif clean_path == "/api/status":
            self.send_response(503)
            self.send_header("Content-Type", "application/json")
            self.end_headers()
            self.wfile.write(b'{"error":"Standalone VR mode (no Dashboard robot server connected)"}')
            return
        super().do_GET()

    def do_POST(self):
        clean_path = self.path.split("?", 1)[0]
        if clean_path == "/api/stop":
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.end_headers()
            self.wfile.write(b'{"status":"stopped_standalone"}')
            return
        self.send_error(404)

    def end_headers(self):
        self.send_header("Cache-Control", "no-cache")
        super().end_headers()

    def log_message(self, format, *args):
        # Concise server logs
        print(f"[{self.address_string()}] {format % args}")


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Launch The Dilution Meta Quest 3 WebXR VR Simulator."
    )
    parser.add_argument("--host", default="0.0.0.0", help="Bind address (default: 0.0.0.0)")
    parser.add_argument("--http-port", type=int, default=8000, help="HTTP port (default: 8000)")
    parser.add_argument("--https-port", type=int, default=8443, help="HTTPS WebXR port (default: 8443)")
    args = parser.parse_args()

    if not (STATIC_DIR / "vr.html").is_file():
        print(f"[ERROR] Missing {STATIC_DIR / 'vr.html'}. Run from WebXR_VR_Simulator/.")
        return 1

    lan_ip = detect_lan_ip()
    has_tls = ensure_tls_cert(lan_ip)

    http_server = http.server.ThreadingHTTPServer((args.host, args.http_port), VRSimulatorHandler)
    threads: list[threading.Thread] = []

    https_server = None
    if has_tls:
        https_server = http.server.ThreadingHTTPServer((args.host, args.https_port), VRSimulatorHandler)
        ctx = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
        ctx.load_cert_chain(certfile=str(CERT_FILE), keyfile=str(KEY_FILE))
        https_server.socket = ctx.wrap_socket(https_server.socket, server_side=True)
        t_https = threading.Thread(target=https_server.serve_forever, daemon=True)
        t_https.start()
        threads.append(t_https)

    t_http = threading.Thread(target=http_server.serve_forever, daemon=True)
    t_http.start()
    threads.append(t_http)

    print("=" * 68)
    print("  The Dilution - Meta Quest 3 WebXR Cleanroom VR Simulator")
    print("=" * 68)
    print(f"  Desktop Preview : http://localhost:{args.http_port}/vr")
    if has_tls:
        print(f"  Meta Quest 3 VR : https://{lan_ip}:{args.https_port}/vr")
        print("  (On Quest 3 Browser, tap Advanced -> Proceed once for local HTTPS)")
    print("  Press Ctrl+C to stop.")
    print("=" * 68)

    try:
        for t in threads:
            t.join()
    except KeyboardInterrupt:
        print("\nShutting down VR Simulator server...")
    finally:
        http_server.shutdown()
        if https_server:
            https_server.shutdown()
    return 0


if __name__ == "__main__":
    sys.exit(main())
