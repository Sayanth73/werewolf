#!/usr/bin/env python3
"""Build and inspect the original macOS AVFoundation consent bridge."""

import argparse
import plistlib
from pathlib import Path
import subprocess


ROOT = Path(__file__).resolve().parents[2]
PLUGINS = ROOT / "Unity" / "Assets" / "Plugins" / "macOS"
SOURCE = PLUGINS / "VoiceMicrophonePermission.mm"
BUNDLE = PLUGINS / "WerewolfVoicePermission.bundle"
EXECUTABLE = "WerewolfVoicePermission"
SYMBOLS = ("_ww_voice_authorization_status", "_ww_voice_request", "_ww_voice_poll", "_ww_voice_cancel")


def run(*args):
    result = subprocess.run(args, text=True, capture_output=True, check=False)
    if result.returncode:
        raise RuntimeError(f"{' '.join(map(str, args))}: {result.stderr or result.stdout}")
    return result.stdout.strip()


def make_bundle():
    sdk = run("xcrun", "--show-sdk-path")
    clang = run("xcrun", "--find", "clang")
    binary = BUNDLE / "Contents" / "MacOS" / EXECUTABLE
    binary.parent.mkdir(parents=True, exist_ok=True)
    info = {
        "CFBundleDevelopmentRegion": "en",
        "CFBundleExecutable": EXECUTABLE,
        "CFBundleIdentifier": "game.werewolf.voicepermission",
        "CFBundleInfoDictionaryVersion": "6.0",
        "CFBundleName": EXECUTABLE,
        "CFBundlePackageType": "BNDL",
        "CFBundleShortVersionString": "1.0",
        "CFBundleVersion": "1",
    }
    with (BUNDLE / "Contents" / "Info.plist").open("wb") as handle:
        plistlib.dump(info, handle)
    run(clang, "-x", "objective-c++", "-std=c++17", "-fblocks", "-bundle",
        "-arch", "arm64", "-isysroot", sdk, "-mmacosx-version-min=10.14",
        "-framework", "AVFoundation", "-framework", "Foundation", "-lc++",
        str(SOURCE), "-o", str(binary))
    return BUNDLE


def verify_binary(bundle):
    info_path = bundle / "Contents" / "Info.plist"
    if not info_path.is_file():
        raise ValueError(f"Missing bundle Info.plist: {info_path}")
    with info_path.open("rb") as handle:
        info = plistlib.load(handle)
    if info.get("CFBundlePackageType") != "BNDL" or info.get("CFBundleExecutable") != EXECUTABLE:
        raise ValueError("Invalid native bundle metadata")
    binary = bundle / "Contents" / "MacOS" / EXECUTABLE
    if not binary.is_file():
        raise ValueError(f"Missing native binary: {binary}")
    file_info = run("file", str(binary))
    arch = run("lipo", "-archs", str(binary)).split()
    if "Mach-O" not in file_info or arch != ["arm64"]:
        raise ValueError(f"Expected arm64 Mach-O bundle: {file_info}; architectures={arch}")
    symbols = run("nm", "-gU", str(binary))
    for symbol in SYMBOLS:
        if not any(line.split()[-1] == symbol for line in symbols.splitlines()):
            raise ValueError(f"Missing C ABI symbol: {symbol}")
    linked = run("otool", "-L", str(binary))
    if "AVFoundation.framework" not in linked or "Foundation.framework" not in linked:
        raise ValueError("Native bundle is not linked to AVFoundation and Foundation")
    print(f"Verified arm64 consent bundle: {binary}")
    return binary


def verify_player(directory):
    app = directory if directory.suffix == ".app" else directory / "WerewolfPhase01.app"
    info = app / "Contents" / "Info.plist"
    if not info.is_file():
        raise ValueError(f"Missing Player Info.plist: {info}")
    run("plutil", "-lint", str(info))
    run("codesign", "--verify", "--deep", "--strict", "--verbose=2", str(app))
    with info.open("rb") as handle:
        plist = plistlib.load(handle)
    if not str(plist.get("NSMicrophoneUsageDescription", "")).strip():
        raise ValueError("Player NSMicrophoneUsageDescription is absent or empty")
    candidates = list(app.rglob("WerewolfVoicePermission.bundle"))
    if len(candidates) != 1:
        raise ValueError(f"Expected one native consent bundle in Player; found {len(candidates)}")
    verify_binary(candidates[0])
    print(f"Verified Player usage description and consent bridge: {app}")


def main():
    parser = argparse.ArgumentParser()
    group = parser.add_mutually_exclusive_group(required=True)
    group.add_argument("--verify", action="store_true")
    group.add_argument("--verify-player", type=Path)
    args = parser.parse_args()
    if args.verify:
        binary = BUNDLE / "Contents" / "MacOS" / EXECUTABLE
        if not binary.is_file() or SOURCE.stat().st_mtime > binary.stat().st_mtime:
            make_bundle()
        verify_binary(BUNDLE)
    else:
        verify_player(args.verify_player.resolve())


if __name__ == "__main__":
    try:
        main()
    except (OSError, RuntimeError, ValueError) as exc:
        parser_message = str(exc)
        raise SystemExit(parser_message)
