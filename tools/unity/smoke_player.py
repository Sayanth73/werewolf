#!/usr/bin/env python3
"""Launch the built macOS Player with rendering and collect one real frame."""

import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import time
import uuid

ROOT = Path(__file__).resolve().parents[2]
BUILDS = ROOT / "artifacts" / "builds"
SMOKE = ROOT / "artifacts" / "smoke"


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--target", choices=("macos",), required=True)
    parser.add_argument("--build-dir", type=Path, required=True)
    args = parser.parse_args()
    build_dir = args.build_dir.resolve()
    if BUILDS.resolve() not in build_dir.parents or build_dir.name != "macos":
        parser.error("--build-dir must name a macOS package under artifacts/builds")
    manifest = json.loads((build_dir / "manifest.json").read_text())
    if manifest.get("target") != "macos" or manifest.get("architecture") != "arm64":
        parser.error("Expected a validated macOS arm64 package")
    binary = build_dir / "WerewolfPhase01.app" / "Contents" / "MacOS" / "WerewolfPhase01"
    if not binary.is_file():
        parser.error("macOS Player binary is missing")

    run_dir = SMOKE / (time.strftime("%Y%m%dT%H%M%SZ", time.gmtime()) + "-" + uuid.uuid4().hex[:8])
    run_dir.mkdir(parents=True)
    log = run_dir / "player.log"
    build_id = build_dir.parent.name
    command = [str(binary), "-logFile", str(log), "-screen-width", "1280", "-screen-height", "720",
               "--qa-evidence", "--qa-build-id", build_id]
    process = subprocess.Popen(command, cwd=run_dir, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    evidence = None
    try:
        deadline = time.monotonic() + 120
        while time.monotonic() < deadline:
            if log.is_file():
                match = re.search(r"PHASE01_EVIDENCE_DIR=(.+)", log.read_text(errors="replace"))
                if match:
                    evidence = Path(match.group(1).strip())
                    report_path = evidence / "runtime.json"
                    image_path = evidence / "frame.png"
                    if report_path.is_file() and image_path.is_file() and image_path.stat().st_size > 10_000:
                        break
            if process.poll() is not None:
                raise RuntimeError(f"Player exited before producing frame; inspect {log}")
            time.sleep(0.5)
        else:
            raise RuntimeError(f"Timed out waiting for rendered frame; inspect {log}")
    finally:
        if process.poll() is None:
            process.terminate()
            try:
                process.wait(timeout=8)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait(timeout=5)

    report = json.loads((evidence / "runtime.json").read_text())
    screenshot = evidence / "frame.png"
    data = screenshot.read_bytes()
    if report.get("scene") != "Campfire" or not report.get("cameraActive") or report.get("buildId") != build_id:
        raise RuntimeError(f"Unexpected runtime report: {report}")
    if data[:8] != b"\x89PNG\r\n\x1a\n" or len(data) < 10_000:
        raise RuntimeError("No substantial PNG frame produced")
    content = log.read_text(errors="replace")
    for marker in ("NullReferenceException", "MissingReferenceException", "ArgumentException", "Shader is not supported"):
        if marker in content:
            raise RuntimeError(f"Runtime error {marker}; inspect {log}")
    print(f"Player launched: {binary}")
    print(f"Runtime report: {evidence / 'runtime.json'}")
    print(f"Rendered frame: {screenshot} ({len(data)} bytes)")
    print(f"Player log: {log}")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, RuntimeError, ValueError) as exc:
        print(str(exc), file=sys.stderr)
        raise SystemExit(1)
