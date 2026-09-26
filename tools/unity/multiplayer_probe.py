#!/usr/bin/env python3
"""Exercise two distinct Unity Mono Players with a private invitation file."""

import argparse
import base64
import hashlib
import json
import os
from pathlib import Path
import socket
import ssl
import struct
import subprocess
import tempfile
import time
import uuid

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "artifacts" / "multiplayer"


def validate_report(report, mode):
    allowed = {"mode", "state", "error", "backend", "build", "pid", "playerCount",
               "localPlayerId", "hostPlayerId", "orderedPlayerIds", "revision", "tls",
               "reopened", "hostClosedObserved", "staleInvitationRejected", "captureCount", "stage", "seatMapping",
               "seatPositions", "localSeatIndex", "localAnchor", "appliedYaw", "appliedPitch", "appliedRightYaw",
               "receivedYaw", "receivedSequence", "observedFrames", "observedTimeScale", "gazeActive",
               "visibleRenderers", "targetViewport", "rendererBounds", "rendererLayer"}
    if set(report) != allowed or report["mode"] != mode or report["state"] != "Joined":
        raise ValueError("Player report failed or has unexpected fields")
    if report["pid"] <= 0 or not report["tls"] or not report["backend"]:
        raise ValueError("Player TLS evidence incomplete")


def self_test():
    sample = {"mode": "tls-host", "state": "Joined", "error": "", "backend": "Mono",
              "build": "test", "pid": 2, "playerCount": 0, "localPlayerId": "",
              "hostPlayerId": "", "orderedPlayerIds": "", "revision": 0, "tls": True,
              "reopened": False, "hostClosedObserved": False, "staleInvitationRejected": False,
              "captureCount": 0, "stage": "",
              "seatMapping": "", "seatPositions": "", "localSeatIndex": 0,
              "localAnchor": "", "appliedYaw": 0.0, "appliedPitch": 0.0, "appliedRightYaw": 0.0,
              "receivedYaw": 0.0, "receivedSequence": 0, "observedFrames": 0,
              "observedTimeScale": 0.0, "gazeActive": False, "visibleRenderers": 0, "targetViewport": "",
              "rendererBounds": "", "rendererLayer": 0}
    validate_report(sample, "tls-host")
    try:
        validate_report({**sample, "secret": "bad"}, "tls-host")
        raise AssertionError("secret field accepted")
    except ValueError:
        pass
    with tempfile.TemporaryDirectory(prefix="ww-probe-test-") as directory:
        root = Path(directory)
        assert root.stat().st_mode & 0o777 == 0o700
        path = root / "invitation"
        fd = os.open(path, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600)
        os.close(fd)
        assert path.stat().st_mode & 0o777 == 0o600
    assert not root.exists()
    address = b"127.0.0.1"
    fields = len(address).to_bytes(2, "big") + address + (7777).to_bytes(2, "big") + bytes(80)
    for prefix, header, expected_protocol in (("WW1", bytes([1]), 1), ("WW2", bytes([2, 2]), 2)):
        body = header + fields + bytes(8)
        code = prefix + base64.urlsafe_b64encode(body).decode("ascii").rstrip("=")
        assert parse_invitation(code) == ("127.0.0.1", 7777, bytes(16), bytes(32), bytes(32), expected_protocol)
    print("Self-test passed: schema and private file cleanup")


def parse_invitation(code: str):
    if not code.startswith(("WW1", "WW2")):
        raise ValueError("Unsupported invitation format")
    raw = base64.urlsafe_b64decode(code[3:] + "=" * (-len(code[3:]) % 4))
    legacy = code.startswith("WW1")
    header = 3 if legacy else 4
    if raw[0] != (1 if legacy else 2):
        raise ValueError("Invalid invitation format")
    protocol = 1 if legacy else raw[1]
    length = raw[header - 2] * 256 + raw[header - 1]
    endpoint = raw[header:header + length].decode("utf-8")
    offset = header + length
    port = int.from_bytes(raw[offset:offset + 2], "big")
    offset += 2
    lobby_id = raw[offset:offset + 16]
    secret = raw[offset + 16:offset + 48]
    pin = raw[offset + 48:offset + 80]
    return endpoint, port, lobby_id, secret, pin, protocol


def read_frame(stream, protocol):
    def exact(count):
        data = b""
        while len(data) < count:
            chunk = stream.recv(count - len(data))
            if not chunk:
                raise EOFError("TLS frame closed")
            data += chunk
        return data
    length = int.from_bytes(exact(4), "big")
    if length < 6 or length > 32768:
        raise ValueError("Invalid frame length")
    frame = exact(length)
    if frame[0] != protocol:
        raise ValueError("Protocol version mismatch")
    return frame[1], frame[6:]


def qa_join(code: str, nickname: str):
    endpoint, port, lobby_id, secret, pin, protocol = parse_invitation(code)
    raw = socket.create_connection((endpoint, port), timeout=10)
    context = ssl.SSLContext(ssl.PROTOCOL_TLS_CLIENT)
    context.check_hostname = False
    context.verify_mode = ssl.CERT_NONE
    stream = context.wrap_socket(raw, server_hostname="localhost")
    stream.settimeout(10)
    if hashlib.sha256(stream.getpeercert(binary_form=True)).digest() != pin:
        stream.close()
        raise ValueError("QA peer certificate pin mismatch")
    name = nickname.encode("utf-8")
    payload = bytes([protocol]) + lobby_id + secret + bytes([len(name)]) + name
    stream.sendall(struct.pack(">I", 6 + len(payload)) + bytes([protocol, 1]) + struct.pack(">I", 1) + payload)
    kind, body = read_frame(stream, protocol)
    return stream, kind, body


def run_capacity(player: Path, manifest: dict, run_dir: Path, invitation: Path):
    host_report = run_dir / "host.json"
    with (run_dir / "host-player.log").open("w") as log:
        host = subprocess.Popen([str(player), "-batchmode", "-nographics", "--qa-multiplayer",
            "--qa-mode", "capacity-host", "--qa-invitation-file", str(invitation),
            "--qa-report", str(host_report)], stdout=log, stderr=subprocess.STDOUT)
        peers = []
        try:
            deadline = time.monotonic() + 60
            while invitation.stat().st_size == 0:
                if host.poll() is not None or time.monotonic() >= deadline:
                    raise RuntimeError("Capacity host did not create invitation")
                time.sleep(.1)
            code = invitation.read_text()
            for index in range(1, 12):
                peer, kind, _ = qa_join(code, f"QA{index}")
                if kind != 2:
                    raise ValueError(f"QA peer {index} not admitted")
                peers.append(peer)
                if index in (5, 11):
                    marker = invitation.with_name(invitation.name + (".six" if index == 5 else ".twelve"))
                    deadline = time.monotonic() + 20
                    while not marker.exists() and time.monotonic() < deadline:
                        time.sleep(.05)
                    if not marker.exists():
                        raise TimeoutError("Capacity milestone missing")
            rejected, kind, body = qa_join(code, "QA13")
            rejected.close()
            if kind != 4 or body != bytes([5]):
                raise ValueError("Thirteenth QA socket was not refused as Full")
            invitation.with_name(invitation.name + ".capacity-done").write_text("ok")
            host.wait(timeout=30)
            report = json.loads(host_report.read_text())
            validate_report(report, "capacity-host")
            if host.returncode or report["playerCount"] != 12 or report["revision"] < 12:
                raise ValueError("Capacity Player report incomplete")
            (run_dir / "result.json").write_text(json.dumps({"scenario": "capacity",
                "hostPid": report["pid"], "qaSockets": 12, "admitted": 12,
                "thirteenthRejected": True, "buildArchiveSha256": manifest["archiveSha256"],
                "passed": True}, indent=2) + "\n")
            print(f"capacity passed: one Player plus twelve QA TLS sockets, evidence {run_dir}")
        finally:
            for peer in peers:
                peer.close()
            if host.poll() is None:
                host.terminate()
                try: host.wait(timeout=5)
                except subprocess.TimeoutExpired:
                    host.kill(); host.wait()


def run(build_dir: Path, scenario: str):
    if scenario == "all":
        for item in ("tls", "menu", "scene", "capacity"):
            run(build_dir, item)
        return
    build_dir = build_dir.resolve()
    manifest = json.loads((build_dir / "manifest.json").read_text())
    if manifest["backend"] != "Mono" or manifest["target"] != "macos":
        raise ValueError("Expected macOS Mono build")
    player = build_dir / "WerewolfPhase01.app" / "Contents" / "MacOS" / "WerewolfPhase01"
    if not player.is_file():
        raise FileNotFoundError(player)
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    run_dir = EVIDENCE / (time.strftime("%Y%m%dT%H%M%SZ", time.gmtime()) + "-" + uuid.uuid4().hex[:8])
    run_dir.mkdir()
    host_report = run_dir / "host.json"
    client_report = run_dir / "client.json"
    with tempfile.TemporaryDirectory(prefix="ww-private-") as private:
        invitation = Path(private) / "invitation"
        fd = os.open(invitation, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600)
        os.close(fd)
        if scenario == "capacity":
            run_capacity(player, manifest, run_dir, invitation)
            code = invitation.read_text()
            if any(code.encode() in p.read_bytes() for p in run_dir.rglob("*") if p.is_file()):
                raise ValueError("Invitation capability leaked into QA artifacts")
            return
        def command(mode, report):
            arguments = [str(player)]
            if scenario in ("menu", "scene"):
                width, height = (1280, 720) if mode.endswith("host") else (640, 480)
                arguments += ["-screen-width", str(width), "-screen-height", str(height),
                              "--qa-capture-dir", str(run_dir / ("host-captures" if mode.endswith("host") else "client-captures"))]
            else:
                arguments += ["-batchmode", "-nographics"]
            return arguments + ["--qa-multiplayer", "--qa-mode", mode,
                                "--qa-invitation-file", str(invitation), "--qa-report", str(report)]
        mode_prefix = scenario
        host_log = (run_dir / "host-player.log").open("w")
        client_log = (run_dir / "client-player.log").open("w")
        host = subprocess.Popen(command(mode_prefix + "-host", host_report), stdout=host_log, stderr=subprocess.STDOUT)
        client = None
        try:
            deadline = time.monotonic() + 60
            while invitation.stat().st_size == 0:
                if host.poll() is not None or time.monotonic() >= deadline:
                    raise RuntimeError("Host did not create invitation")
                time.sleep(0.1)
            client = subprocess.Popen(command(mode_prefix + "-client", client_report), stdout=client_log, stderr=subprocess.STDOUT)
            client.wait(timeout=80)
            host.wait(timeout=80)
            reports = [json.loads(host_report.read_text()), json.loads(client_report.read_text())]
            validate_report(reports[0], mode_prefix + "-host")
            validate_report(reports[1], mode_prefix + "-client")
            if reports[0]["pid"] == reports[1]["pid"] or host.returncode or client.returncode:
                raise ValueError("Distinct Player process or exit evidence failed")
            if scenario in ("admission", "menu"):
                if any(r["playerCount"] != 2 for r in reports) or \
                   reports[0]["orderedPlayerIds"] != reports[1]["orderedPlayerIds"] or \
                   reports[0]["localPlayerId"] == reports[1]["localPlayerId"] or \
                   reports[0]["hostPlayerId"] != reports[0]["localPlayerId"]:
                    raise ValueError("Admission presence mismatch")
            if scenario == "menu":
                if not reports[0]["reopened"] or not reports[0]["staleInvitationRejected"] or \
                   not reports[1]["hostClosedObserved"] or \
                   reports[0]["captureCount"] < 5 or reports[1]["captureCount"] < 2:
                    raise ValueError("Menu lifecycle or screenshot evidence incomplete")
                for folder in (run_dir / "host-captures", run_dir / "client-captures"):
                    if not folder.is_dir() or not all(p.stat().st_size > 0 for p in folder.glob("*.png")):
                        raise ValueError("Player captures are missing or empty")
            if scenario == "scene":
                if not reports[0]["reopened"] or not reports[1]["hostClosedObserved"] or \
                   reports[0]["seatMapping"] != reports[1]["seatMapping"] or \
                   reports[0]["seatPositions"] != reports[1]["seatPositions"] or \
                   reports[1]["localSeatIndex"] == 0 or \
                   reports[0]["localSeatIndex"] == reports[1]["localSeatIndex"] or \
                   reports[1]["appliedYaw"] > -50 or reports[1]["appliedRightYaw"] < 50 or \
                   reports[1]["captureCount"] < 4 or \
                   reports[1]["visibleRenderers"] == 0:
                    raise ValueError("Scene mapping, angles or lifecycle mismatch")
                for name in ("scene-regard-gauche.png", "scene-regard-droite.png"):
                    if not (run_dir / "client-captures" / name).is_file():
                        raise ValueError("Settled gaze screenshot missing")
            code = invitation.read_text()
            if any(code.encode() in p.read_bytes() for p in run_dir.rglob("*") if p.is_file()):
                raise ValueError("Invitation capability leaked into QA artifacts")
            (run_dir / "result.json").write_text(json.dumps({"scenario": scenario,
                "hostPid": reports[0]["pid"], "clientPid": reports[1]["pid"],
                "backend": manifest["backend"], "certificate": reports[0]["backend"],
                "buildArchiveSha256": manifest["archiveSha256"], "passed": True}, indent=2) + "\n")
            print(f"{scenario} passed: two Players, TLS pinned, evidence {run_dir}")
        finally:
            for process in (client, host):
                if process and process.poll() is None:
                    process.terminate()
                    try:
                        process.wait(timeout=5)
                    except subprocess.TimeoutExpired:
                        process.kill()
                        process.wait()
            host_log.close()
            client_log.close()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--build-dir", type=Path)
    parser.add_argument("--scenario", choices=("tls", "admission", "menu", "scene", "capacity", "all"), default="tls")
    args = parser.parse_args()
    if args.self_test:
        self_test()
    elif args.build_dir:
        run(args.build_dir, args.scenario)
    else:
        parser.error("Provide --self-test or --build-dir")


if __name__ == "__main__":
    main()
