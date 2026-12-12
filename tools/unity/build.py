#!/usr/bin/env python3
"""Build and hash reproducible Phase 01 desktop Players."""

import argparse
import fcntl
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import tarfile
import tempfile
import time
import uuid
import zipfile

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "Unity"
EDITOR = Path(os.environ.get("UNITY_EDITOR", "/Applications/Unity/Hub/Editor/6000.3.17f1/Unity.app/Contents/MacOS/Unity"))
BUILDS = ROOT / "artifacts" / "builds"


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for block in iter(lambda: handle.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def contained(path: Path, parent: Path) -> bool:
    return path.resolve() == parent.resolve() or parent.resolve() in path.resolve().parents


def source_digest() -> str:
    paths = subprocess.run(["git", "ls-files", "-z", "--", "Unity", "tools/unity"],
                           cwd=ROOT, capture_output=True, check=True).stdout.split(b"\0")
    digest = hashlib.sha256()
    for name in sorted(item for item in paths if item):
        path = ROOT / os.fsdecode(name)
        if not path.is_file():
            raise ValueError(f"Tracked build source missing: {path}")
        digest.update(name + b"\0")
        digest.update(bytes.fromhex(sha256(path)))
    return digest.hexdigest()


def self_test() -> None:
    # A successful BuildReport and executable must not hide a Mac-only bundle
    # in the Windows package. This is deliberately a malformed fixture.
    with tempfile.TemporaryDirectory() as directory:
        folder = Path(directory)
        (folder / "build-report.json").write_text(
            '{"target":"windows","result":"Succeeded","totalErrors":0}')
        (folder / "WerewolfPhase01.exe").write_bytes(b"exe")
        (folder / "UnityPlayer.dll").write_bytes(b"dll")
        (folder / "WerewolfPhase01_Data").mkdir()
        (folder / "WerewolfPhase01_Data" / "WerewolfVoicePermission.bundle").mkdir()
        try:
            verify_package(folder, "windows")
        except ValueError:
            pass
        else:
            raise AssertionError("Windows package accepted a Mac microphone bridge")


def verify_package(folder: Path, target: str) -> dict:
    report_path = folder / "build-report.json"
    if not report_path.is_file():
        raise ValueError(f"Missing BuildReport: {report_path}")
    report = json.loads(report_path.read_text())
    if report.get("result") != "Succeeded" or report.get("totalErrors") != 0 or report.get("target") != target:
        raise ValueError(f"BuildReport is not successful: {report_path}")
    if target == "macos":
        app = folder / "WerewolfPhase01.app"
        if not (app / "Contents" / "MacOS" / "WerewolfPhase01").is_file() or not (app / "Contents" / "Resources" / "Data").is_dir():
            raise ValueError("Incomplete macOS .app")
        verified = subprocess.run(["codesign", "--verify", "--deep", "--strict", "--verbose=2", str(app)],
                                  text=True, capture_output=True, check=False)
        if verified.returncode:
            raise ValueError(f"Invalid macOS Player signature: {verified.stderr}")
        native = subprocess.run([sys.executable, str(ROOT / "tools" / "unity" /
                                "build_voice_permission.py"), "--verify-player", str(folder)],
                                text=True, capture_output=True, check=False)
        if native.returncode:
            raise ValueError(f"Invalid Mac consent bridge or usage description: {native.stderr}")
    else:
        if not (folder / "WerewolfPhase01.exe").is_file() or not (folder / "WerewolfPhase01_Data").is_dir() or not (folder / "UnityPlayer.dll").is_file():
            raise ValueError("Incomplete Windows Player")
        if list(folder.rglob("WerewolfVoicePermission.bundle")) or list(folder.rglob("VoiceMicrophonePermission.mm")):
            raise ValueError("Mac-only microphone bridge leaked into Windows Player")
    return report


def resign_mac_after_plist_change(app: Path) -> None:
    """Unity signs before Phase01Build edits Info.plist; seal the final bytes."""
    original = subprocess.run(["codesign", "-d", "--entitlements", ":-", str(app)],
                              capture_output=True, check=False)
    entitlements = original.stdout.strip()
    if original.returncode and entitlements:
        raise RuntimeError(f"Could not read existing Mac entitlements: {original.stderr.decode(errors='replace')}")
    with tempfile.TemporaryDirectory(prefix="werewolf-codesign-") as folder:
        command = ["codesign", "--force", "--deep", "--sign", "-"]
        if entitlements:
            entitlement_file = Path(folder) / "entitlements.plist"
            entitlement_file.write_bytes(entitlements)
            command.extend(("--entitlements", str(entitlement_file)))
        command.append(str(app))
        signed = subprocess.run(command, text=True, capture_output=True, check=False)
        if signed.returncode:
            raise RuntimeError(f"Could not re-sign Mac Player: {signed.stderr}")


def archive_package(folder: Path, target: str, source_hash: str) -> dict:
    package = folder / ("WerewolfPhase01.tar.gz" if target == "macos" else "WerewolfPhase01.zip")
    if target == "macos":
        with tarfile.open(package, "w:gz") as archive:
            archive.add(folder / "WerewolfPhase01.app", arcname="WerewolfPhase01.app", recursive=True)
    else:
        with zipfile.ZipFile(package, "w", compression=zipfile.ZIP_DEFLATED) as archive:
            for path in sorted(folder.rglob("*")):
                if path.is_file() and path not in (package, folder / "build-report.json"):
                    archive.write(path, path.relative_to(folder))
    files = []
    for path in sorted(folder.rglob("*")):
        if path.is_file() and path not in (package, folder / "manifest.json"):
            files.append({"path": str(path.relative_to(folder)), "size": path.stat().st_size, "sha256": sha256(path)})
    manifest = {"target": target, "architecture": "arm64" if target == "macos" else "x64",
                "backend": "Mono", "unityVersion": "6000.3.17f1", "archive": package.name,
                "archiveSha256": sha256(package), "sourceSha256": source_hash, "files": files}
    (folder / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")
    return manifest


def build_target(target: str, run_folder: Path, source_hash: str, seated_demo: bool = False, standing_demo: bool = False, social_demo: bool = False, social_playable: bool = False, bot_demo: bool = False) -> Path:
    folder = run_folder / target
    folder.mkdir(parents=True)
    log = folder / "editor.log"
    method = "BuildMac" if target == "macos" else "BuildWindows"
    profile = "MacOS" if target == "macos" else "Windows"
    command = [str(EDITOR), "-batchmode", "-nographics", "-quit", "-projectPath", str(PROJECT),
               "-activeBuildProfile", f"Assets/Settings/BuildProfiles/{profile}.asset",
               "-executeMethod", f"Werewolf.Phase01.Editor.Phase01Build.{method}",
               "-logFile", str(log), "--phase01-output", str(folder)]
    if seated_demo:
        command.append("--seated-demo")
    if standing_demo:
        command.append("--standing-demo")
    if social_demo:
        command.append("--social-demo")
    if social_playable:
        command.append("--social-playable")
    if bot_demo:
        command.append("--bot-demo")
    lock_path = ROOT / "artifacts" / "tests" / ".unity-project.lock"
    lock_path.parent.mkdir(parents=True, exist_ok=True)
    with lock_path.open("w") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        try:
            result = subprocess.run(command, timeout=2400, check=False)
        except subprocess.TimeoutExpired as exc:
            raise RuntimeError(f"Unity {target} build timed out; inspect {log}") from exc
    if result.returncode:
        raise RuntimeError(f"Unity {target} exited {result.returncode}; inspect {log}")
    if source_digest() != source_hash:
        raise RuntimeError("Tracked Player source changed during build")
    if target == "macos":
        resign_mac_after_plist_change(folder / "WerewolfPhase01.app")
    report = verify_package(folder, target)
    if target == "macos":
        native = subprocess.run([sys.executable, str(ROOT / "tools" / "unity" / "build_voice_permission.py"),
                                 "--verify-player", str(folder)], text=True, capture_output=True, check=False)
        if native.returncode:
            raise RuntimeError(f"Mac consent package verification failed: {native.stderr}")
    manifest = archive_package(folder, target, source_hash)
    if seated_demo or standing_demo or social_demo or social_playable or bot_demo:
        manifest["mode"] = "bot-demo" if bot_demo else "social-playable" if social_playable else "social-demo" if social_demo else "standing-demo" if standing_demo else "seated-demo"
        (folder / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")
    print(f"{target}: {report['result']}, {manifest['architecture']}, archive SHA-256 {manifest['archiveSha256']}")
    print(f"Build directory: {folder}")
    return folder


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--seated-demo", action="store_true", help="Open directly in the offline seated village")
    parser.add_argument("--standing-demo", action="store_true", help="Open the offline standing prototype")
    parser.add_argument("--social-demo", action="store_true", help="Offline autonomous crowd with synthetic speech")
    parser.add_argument("--social-playable", action="store_true", help="First-person offline playground with five speaking bots")
    parser.add_argument("--bot-demo", action="store_true", help="Playable local bot matches: mayor, wolf, witch")
    group = parser.add_mutually_exclusive_group(required=True)
    group.add_argument("--target", choices=("macos", "windows", "all"))
    group.add_argument("--verify-artifacts", type=Path)
    group.add_argument("--self-test", action="store_true")
    args = parser.parse_args()
    if args.self_test:
        self_test()
        print("Build verifier self-test passed")
        return 0
    if args.verify_artifacts:
        root = args.verify_artifacts.resolve()
        if not contained(root, ROOT / "artifacts"):
            parser.error("Release verification is limited to repo artifacts")
        source_hashes = set()
        for target in ("macos", "windows"):
            folder = root / target
            verify_package(folder, target)
            manifest = json.loads((folder / "manifest.json").read_text())
            if len(manifest.get("sourceSha256", "")) != 64:
                raise ValueError(f"Missing source provenance: {folder}")
            source_hashes.add(manifest["sourceSha256"])
            archive = folder / manifest["archive"]
            if sha256(archive) != manifest["archiveSha256"]:
                raise ValueError(f"Archive hash mismatch: {archive}")
            for entry in manifest["files"]:
                path = folder / entry["path"]
                if not contained(path, folder) or not path.is_file() or path.stat().st_size != entry["size"] or sha256(path) != entry["sha256"]:
                    raise ValueError(f"File missing or changed: {path}")
        if len(source_hashes) != 1:
            raise ValueError("Mac and Windows packages were built from different sources")
        print(f"Both packages verified: {root}")
        return 0
    if not EDITOR.is_file():
        parser.error(f"Unity editor does not exist: {EDITOR}")
    BUILDS.mkdir(parents=True, exist_ok=True)
    run_id = time.strftime("%Y%m%dT%H%M%SZ", time.gmtime()) + "-" + uuid.uuid4().hex[:8]
    run_folder = BUILDS / run_id
    source_hash = source_digest()
    for target in (("macos", "windows") if args.target == "all" else (args.target,)):
        build_target(target, run_folder, source_hash, args.seated_demo, args.standing_demo, args.social_demo, args.social_playable, args.bot_demo)
    print(f"Run directory: {run_folder}")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, RuntimeError, ValueError) as exc:
        print(str(exc), file=sys.stderr)
        raise SystemExit(1)
