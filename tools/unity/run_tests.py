#!/usr/bin/env python3
"""Run fresh Unity Test Framework suites and reject empty or stale results."""

import argparse
import fcntl
import os
from pathlib import Path
import subprocess
import sys
import time
import uuid
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "Unity"
EDITOR = Path(os.environ.get("UNITY_EDITOR", "/Applications/Unity/Hub/Editor/6000.3.17f1/Unity.app/Contents/MacOS/Unity"))
ARTIFACTS = ROOT / "artifacts" / "tests"


def run() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--platform", choices=("EditMode", "PlayMode"), required=True)
    parser.add_argument("--filter")
    parser.add_argument("--expect-failure", action="store_true")
    args = parser.parse_args()
    if args.expect_failure and (args.platform != "PlayMode" or args.filter != "CampfireSmokeTests"):
        parser.error("--expect-failure is reserved for the CampfireSmokeTests RED gate")
    if not EDITOR.is_file():
        parser.error(f"Unity editor does not exist: {EDITOR}")

    ARTIFACTS.mkdir(parents=True, exist_ok=True)
    run_dir = ARTIFACTS / f"{time.strftime('%Y%m%dT%H%M%SZ', time.gmtime())}-{uuid.uuid4().hex[:8]}"
    run_dir.mkdir()
    result = run_dir / "results.xml"
    log = run_dir / "editor.log"
    command = [str(EDITOR), "-batchmode", "-projectPath", str(PROJECT),
               "-runTests", "-testPlatform", args.platform, "-testResults", str(result),
               "-logFile", str(log)]
    if args.platform == "EditMode":
        command.append("-nographics")
    if args.filter:
        command.extend(("-testFilter", args.filter))

    lock = ARTIFACTS / ".unity-project.lock"
    with lock.open("w") as handle:
        fcntl.flock(handle, fcntl.LOCK_EX)
        try:
            completed = subprocess.run(command, timeout=900, check=False)
        except subprocess.TimeoutExpired:
            print(f"Unity test timeout; diagnostics: {log}", file=sys.stderr)
            return 1

    if not result.is_file() or result.stat().st_size == 0:
        print(f"Missing or empty Unity XML (exit {completed.returncode}): {log}", file=sys.stderr)
        return 1
    try:
        tree = ET.parse(result)
    except ET.ParseError as exc:
        print(f"Invalid Unity XML: {exc}; {log}", file=sys.stderr)
        return 1
    root = tree.getroot()
    cases = root.findall(".//test-case")
    matching = [case for case in cases if not args.filter or args.filter in case.get("fullname", case.get("name", ""))]
    executed = [case for case in matching if case.get("result") != "Skipped"]
    failed = [case for case in executed if case.get("result") == "Failed"]
    print(f"Unity {args.platform}: exit={completed.returncode}, total={len(cases)}, "
          f"matching={len(matching)}, executed={len(executed)}, failed={len(failed)}")
    print(f"Results: {result}\nLog: {log}")
    if not cases or not matching or not executed:
        print("No matching executed tests", file=sys.stderr)
        return 1
    log_text = log.read_text(errors="replace")
    # URP emits "Shader warning ... Compilation failed" for unsupported ray tracing
    # shaders on this Mac; those warnings do not indicate a C# compilation failure.
    if "error CS" in log_text or "Scripts have compiler errors" in log_text:
        print("Unity compilation failed", file=sys.stderr)
        return 1
    if args.expect_failure:
        messages = [" ".join(node.itertext()) for case in failed for node in case.findall("./failure/message")]
        if completed.returncode != 2 or len(failed) != 1 or not any("Campfire scene missing from Player build settings" in m for m in messages):
            print("RED was not the expected scene assertion", file=sys.stderr)
            return 1
        print("RED gate confirmed: expected missing-scene assertion")
        return 0
    if completed.returncode or failed:
        print("GREEN gate failed", file=sys.stderr)
        return 1
    print("GREEN gate confirmed")
    return 0


if __name__ == "__main__":
    raise SystemExit(run())
