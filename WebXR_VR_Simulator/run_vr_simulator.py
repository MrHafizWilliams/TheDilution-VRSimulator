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
import datetime
import hashlib
import hmac
import http.server
import json
import mimetypes
import os
import re
import secrets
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
USERS_FILE = BASE_DIR / "users.json"

_AUTH_LOCK = threading.Lock()
_SESSIONS: dict[str, dict] = {}
_VALID_ROLES = {"Pharmacist", "Doctor", "Nurse", "Lab Technician"}
_JOB_ID_RE = re.compile(r"^[A-Z0-9][A-Z0-9_-]{2,23}$")


def _hash_pin(pin: str, salt_hex: str) -> str:
    dk = hashlib.pbkdf2_hmac("sha256", pin.encode("utf-8"), bytes.fromhex(salt_hex), 100_000)
    return dk.hex()


def _load_users() -> dict[str, dict]:
    """Load registered VR staff Job IDs from users.json (seeds default demo account on first run)."""
    if USERS_FILE.is_file():
        try:
            data = json.loads(USERS_FILE.read_text(encoding="utf-8"))
            if isinstance(data, dict) and data:
                return data
        except Exception:
            pass

    # Seed default clinical demo user so evaluators can sign in immediately or register new Job IDs
    salt = secrets.token_hex(16)
    seeded = {
        "PHARM-001": {
            "job_id": "PHARM-001",
            "full_name": "Dr. Sarah Lin",
            "role": "Pharmacist",
            "salt": salt,
            "pin_hash": _hash_pin("1234", salt),
            "created_at": datetime.datetime.now(datetime.timezone.utc).isoformat(),
            "last_login": None,
        }
    }
    _save_users(seeded)
    return seeded


def _save_users(users: dict[str, dict]) -> None:
    USERS_FILE.write_text(json.dumps(users, indent=2), encoding="utf-8")


def _public_user(rec: dict) -> dict:
    return {
        "job_id": rec["job_id"],
        "full_name": rec["full_name"],
        "role": rec["role"],
        "last_login": rec.get("last_login"),
    }


def _issue_session(rec: dict) -> tuple[str, dict]:
    token = secrets.token_urlsafe(32)
    pub = _public_user(rec)
    _SESSIONS[token] = pub
    return token, pub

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
    """Serves WebXR VR simulator assets, routes / and /vr to vr.html, and provides Job ID auth APIs."""

    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=str(STATIC_DIR), **kwargs)

    def _send_json(self, payload: dict, status: int = 200) -> None:
        raw = json.dumps(payload).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(raw)))
        self.end_headers()
        self.wfile.write(raw)

    def _read_json_body(self) -> dict:
        try:
            length = int(self.headers.get("Content-Length", "0"))
        except ValueError:
            length = 0
        if length <= 0 or length > 65536:
            return {}
        try:
            raw = self.rfile.read(length)
            data = json.loads(raw.decode("utf-8"))
            return data if isinstance(data, dict) else {}
        except Exception:
            return {}

    def _extract_token(self) -> str:
        auth = self.headers.get("Authorization", "")
        if auth.lower().startswith("bearer "):
            return auth[7:].strip()
        return ""

    def do_GET(self):
        clean_path = self.path.split("?", 1)[0]
        if clean_path in ("/", "/vr", "/vr/"):
            self.path = "/vr.html"
        elif clean_path == "/api/auth/me":
            token = self._extract_token()
            with _AUTH_LOCK:
                user = _SESSIONS.get(token)
            if user:
                self._send_json({"authenticated": True, "user": user})
            else:
                self._send_json({"authenticated": False, "user": None})
            return
        elif clean_path == "/api/status":
            self._send_json({"error": "Standalone VR mode (no Dashboard robot server connected)"}, 503)
            return
        super().do_GET()

    def do_POST(self):
        clean_path = self.path.split("?", 1)[0]
        if clean_path == "/api/stop":
            self._send_json({"status": "stopped_standalone"})
            return

        if clean_path == "/api/auth/register":
            body = self._read_json_body()
            job_id = str(body.get("job_id", "")).strip().upper()
            full_name = str(body.get("full_name", "")).strip()
            role = str(body.get("role", "Pharmacist")).strip()
            pin = str(body.get("pin", "")).strip()

            if not _JOB_ID_RE.match(job_id):
                self._send_json({"success": False, "error": "Job ID must be 3-24 characters (letters, numbers, - or _)."}, 400)
                return
            if len(full_name) < 2 or len(full_name) > 60:
                self._send_json({"success": False, "error": "Please enter your full name (2-60 characters)."}, 400)
                return
            if role not in _VALID_ROLES:
                role = "Pharmacist"
            if len(pin) < 4 or len(pin) > 32:
                self._send_json({"success": False, "error": "Access PIN / Password must be 4-32 characters."}, 400)
                return

            with _AUTH_LOCK:
                users = _load_users()
                if job_id in users:
                    self._send_json({"success": False, "error": f"Job ID '{job_id}' is already registered. Please sign in."}, 409)
                    return

                salt = secrets.token_hex(16)
                now_iso = datetime.datetime.now(datetime.timezone.utc).isoformat()
                rec = {
                    "job_id": job_id,
                    "full_name": full_name,
                    "role": role,
                    "salt": salt,
                    "pin_hash": _hash_pin(pin, salt),
                    "created_at": now_iso,
                    "last_login": now_iso,
                }
                users[job_id] = rec
                _save_users(users)
                token, pub = _issue_session(rec)

            print(f"[AUTH] Registered new VR staff Job ID: {job_id} ({full_name} - {role})")
            self._send_json({"success": True, "token": token, "user": pub}, 201)
            return

        if clean_path == "/api/auth/login":
            body = self._read_json_body()
            job_id = str(body.get("job_id", "")).strip().upper()
            pin = str(body.get("pin", "")).strip()
            if not job_id or not pin:
                self._send_json({"success": False, "error": "Enter both Job ID and Access PIN."}, 400)
                return

            with _AUTH_LOCK:
                users = _load_users()
                rec = users.get(job_id)
                if not rec:
                    self._send_json({"success": False, "error": f"Job ID '{job_id}' not found. Register first or check your ID."}, 401)
                    return
                candidate = _hash_pin(pin, rec["salt"])
                if not hmac.compare_digest(candidate, rec["pin_hash"]):
                    self._send_json({"success": False, "error": "Incorrect Access PIN / Password."}, 401)
                    return

                rec["last_login"] = datetime.datetime.now(datetime.timezone.utc).isoformat()
                _save_users(users)
                token, pub = _issue_session(rec)

            print(f"[AUTH] Staff login approved: {job_id} ({pub['full_name']} - {pub['role']})")
            self._send_json({"success": True, "token": token, "user": pub}, 200)
            return

        if clean_path == "/api/auth/logout":
            token = self._extract_token()
            with _AUTH_LOCK:
                _SESSIONS.pop(token, None)
            self._send_json({"success": True})
            return

        self.send_error(404)

    def end_headers(self):
        self.send_header("Cache-Control", "no-cache")
        super().end_headers()

    def log_message(self, format, *args):
        # Concise server logs
        print(f"[{self.address_string()}] {format % args}")


def bind_server_with_fallback(host: str, preferred_port: int, handler_cls) -> tuple[http.server.ThreadingHTTPServer, int]:
    """Bind ThreadingHTTPServer, falling back to the next free port if preferred_port is busy or reserved."""
    last_err: OSError | None = None
    for offset in range(25):
        candidate = preferred_port + offset
        try:
            srv = http.server.ThreadingHTTPServer((host, candidate), handler_cls)
            if offset > 0:
                print(f"[INFO] Port {preferred_port} was busy; switched automatically to port {candidate}.")
            return srv, candidate
        except OSError as err:
            last_err = err
    raise last_err if last_err else OSError(f"Could not bind any port near {preferred_port}")


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Launch The Dilution Meta Quest 3 WebXR VR Simulator."
    )
    parser.add_argument("--host", default="0.0.0.0", help="Bind address (default: 0.0.0.0)")
    parser.add_argument("--http-port", type=int, default=8090, help="HTTP port (default: 8090, avoids Dashboard :8000)")
    parser.add_argument("--https-port", type=int, default=8444, help="HTTPS WebXR port (default: 8444, avoids Dashboard :8443)")
    args = parser.parse_args()

    if not (STATIC_DIR / "vr.html").is_file():
        print(f"[ERROR] Missing {STATIC_DIR / 'vr.html'}. Run from WebXR_VR_Simulator/.")
        return 1

    lan_ip = detect_lan_ip()
    has_tls = ensure_tls_cert(lan_ip)

    http_server, actual_http_port = bind_server_with_fallback(args.host, args.http_port, VRSimulatorHandler)
    threads: list[threading.Thread] = []

    https_server = None
    actual_https_port = args.https_port
    if has_tls:
        https_server, actual_https_port = bind_server_with_fallback(args.host, args.https_port, VRSimulatorHandler)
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
    print(f"  Desktop Preview : http://localhost:{actual_http_port}/vr")
    if has_tls:
        print(f"  Meta Quest 3 VR : https://{lan_ip}:{actual_https_port}/vr")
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
