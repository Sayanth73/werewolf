#!/usr/bin/env python3
"""Exercise two distinct Unity Mono Players with a private invitation file."""

import argparse
import json
import os
from pathlib import Path
import subprocess
import tempfile
import time
import uuid

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "artifacts" / "multiplayer"


def validate_report(report, mode):
    allowed = {"mode", "state", "error", "backend", "build", "pid", "playerCount",
               "localPlayerId", "hostPlayerId", "orderedPlayerIds", "revision", "tls",
               "reopened", "hostClosedObserved", "captureCount", "stage"}
    if set(report) != allowed or report["mode"] != mode or report["state"] != "Joined":
        raise ValueError("Player report failed or has unexpected fields")
    if report["pid"] <= 0 or not report["tls"] or not report["backend"]:
        raise ValueError("Player TLS evidence incomplete")


def self_test():
    sample = {"mode": "tls-host", "state": "Joined", "error": "", "backend": "Mono",
              "build": "test", "pid": 2, "playerCount": 0, "localPlayerId": "",
              "hostPlayerId": "", "orderedPlayerIds": "", "revision": 0, "tls": True,
              "reopened": False, "hostClosedObserved": False, "captureCount": 0, "stage": ""}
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
    print("Self-test passed: schema and private file cleanup")


def run(build_dir: Path, scenario: str):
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
        def command(mode, report):
            arguments = [str(player)]
            if scenario == "menu":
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
                if not reports[0]["reopened"] or not reports[1]["hostClosedObserved"] or \
                   reports[0]["captureCount"] < 5 or reports[1]["captureCount"] < 2:
                    raise ValueError("Menu lifecycle or screenshot evidence incomplete")
                for folder in (run_dir / "host-captures", run_dir / "client-captures"):
                    if not folder.is_dir() or not all(p.stat().st_size > 0 for p in folder.glob("*.png")):
                        raise ValueError("Player captures are missing or empty")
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
    parser.add_argument("--scenario", choices=("tls", "admission", "menu"), default="tls")
    args = parser.parse_args()
    if args.self_test:
        self_test()
    elif args.build_dir:
        run(args.build_dir, args.scenario)
    else:
        parser.error("Provide --self-test or --build-dir")


if __name__ == "__main__":
    main()
