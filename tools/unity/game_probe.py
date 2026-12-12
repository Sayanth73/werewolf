#!/usr/bin/env python3
"""Run two graphical Mac Players and local TLS QA sessions for a game proof."""

import argparse
import hashlib
import json
import math
import os
import statistics
import struct
from pathlib import Path
import subprocess
import tempfile
import time
import uuid
import zlib

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "artifacts" / "game"
SCENARIOS = ("six", "twelve", "permissions", "ui", "host-loss",
             "vote-scene-six", "vote-scene-twelve", "seer-host", "seer-guest",
             "witch-host", "witch-guest", "murmurs-guest",
             "five-roles-six", "five-roles-twelve",
             "voice-six", "voice-twelve", "voice-ui")
CANARIES = (b"QA_WOLF_ONLY_9a84b7c3", b"QA_WOLF_AFTER_DEATH_b52f13d7")
ALMA_SCENARIOS = ("vote-scene-six", "vote-scene-twelve")
ALMA_MEASURES = ("frameMs", "mainThreadMs", "gpuMs", "drawCalls")
FIELDS = {"scenario", "process", "state", "stage", "error", "clock", "gameIdSha256",
          "publicStateSha256",
          "outcome", "pid", "participants", "qaTlsSessions", "refused", "captureCount", "revision",
          "turnId", "tls", "gameFinished", "returnedToLobby", "distinctGameId",
          "hostClosedObserved", "privateBytesCorrect", "privateBytesAbsent",
          "deadBytesAbsent", "successionObserved", "chatReadOnlyObserved",
          "scenePresses", "sceneReleases", "sceneResolvedTargets",
          "sceneAimMissBounds", "sceneAimMissOccluded", "sceneAimMissNeighbor",
          "sceneAimMissOther",
          "sceneFirstLabel", "sceneMovedLabel", "sceneCancelledLabel",
          "sceneAuthoritativeVotes", "sceneRemoteConverged", "sceneSleepPrivate",
          "sceneGuestIsWolf", "sceneGuestCanVote", "sceneGuestCanObserveVote",
          "keyboardAccess", "deadUiAudience", "livingUiAudience",
          "seerConsulted", "seerPrivate", "seerResultPersisted", "seerPanelStable",
          "seerKeyboardAction", "seerChronologyVisible",
          "witchMenu", "witchChoiceNoSend", "witchEscapeFree", "witchHeldNoSend",
          "witchFirstClick", "witchAuthoritative", "witchPrivate", "witchWolfStable",
          "witchDawnPublic", "murmurGuestRole", "murmurGuestSleeping",
          "murmurEmptyUi", "murmurReadOnlyUi", "murmurReceivedUi",
          "murmurAliasStable", "murmurNoWolfVotes", "murmurHostAbsent",
          "murmurRevoked", "murmurKeyboard", "murmurSmallViewport",
          "fiveComposition", "fiveSeer", "fiveWitch", "fiveMurmurs",
          "fivePermissions", "fiveDawn", "fiveVote", "fiveConverged", "fiveReset",
          "buildArchiveSha256", "voiceUnexercised", "voiceSyntheticStarts",
          "voiceCallbacks", "voiceNonzeroSamples", "voiceLastSequence",
          "voiceReceiveCount", "voicePeakQueue", "voicePeakSources",
          "voiceAuthorizedFrames", "voiceForbiddenFrames", "voiceDeadPeerFrames",
          "voiceDeadToLivingFrames", "voiceSyntheticStops", "voiceSilentSendRejected",
          "voiceForbiddenIntentRejected",
          "voiceResetEpochAdvanced", "voiceResetQueuesClear",
          "voiceResetMutePreserved", "voiceResetOldPlaybackPurged",
          "voiceRematchEpochAdvanced",
          "voiceNoPhysicalCapture", "voiceNightOpen", "voiceNightSilent",
          "voiceNightResumed", "voiceDay", "voiceDead", "voiceResult",
          "voiceReset", "voiceHostClosed", "voiceNoForbiddenBytes"}
TEXT_FIELDS = {"scenario", "process", "state", "stage", "error", "clock",
               "gameIdSha256", "publicStateSha256", "outcome",
               "buildArchiveSha256", "voiceUnexercised"}
INT_FIELDS = {"pid", "participants", "qaTlsSessions", "refused", "captureCount",
              "revision", "turnId", "scenePresses", "sceneReleases",
              "sceneResolvedTargets", "sceneAimMissBounds", "sceneAimMissOccluded",
              "sceneAimMissNeighbor", "sceneAimMissOther", "sceneFirstLabel",
              "sceneMovedLabel", "sceneCancelledLabel", "voiceSyntheticStarts",
              "voiceCallbacks", "voiceNonzeroSamples", "voiceLastSequence",
              "voiceReceiveCount", "voicePeakQueue", "voicePeakSources",
              "voiceAuthorizedFrames", "voiceForbiddenFrames", "voiceDeadPeerFrames",
              "voiceDeadToLivingFrames", "voiceSyntheticStops"}
BOOL_FIELDS = FIELDS - TEXT_FIELDS - INT_FIELDS


def validate_report(report, scenario, process):
    if set(report) != FIELDS or report["scenario"] != scenario or report["process"] != process:
        raise ValueError("Unexpected Player evidence schema")
    if any(type(report[key]) is not str or len(report[key]) > 160 for key in TEXT_FIELDS) or \
       any(type(report[key]) is not int or report[key] < 0 or report[key] > 1_000_000_000
           for key in INT_FIELDS) or \
       any(type(report[key]) is not bool for key in BOOL_FIELDS):
        raise ValueError("Unexpected Player evidence type or size")
    if report["participants"] not in (0, 6, 12) or report["qaTlsSessions"] > 10 or \
       report["captureCount"] > 100 or report["refused"] > 1:
        raise ValueError("Player evidence count exceeded QA bounds")
    if report["state"] != "Passed" or report["error"] or report["pid"] <= 0:
        raise ValueError(f"Player did not pass at stage {report.get('stage')}")
    if not report["tls"]:
        raise ValueError("Player TLS proof missing")
    if scenario.startswith("voice-"):
        expected = 12 if scenario.endswith("twelve") else 6
        if (report["participants"] != expected or
                len(report["buildArchiveSha256"]) != 64 or
                report["voiceUnexercised"] !=
                "physical-microphone;windows-runtime;internet;human-listening" or
                report["voiceSyntheticStarts"] < 1 or
                report["voiceCallbacks"] < 1 or
                report["voiceNonzeroSamples"] < 1 or
                report["voiceLastSequence"] < 1 or
                report["voiceReceiveCount"] < 3 or
                report["voiceAuthorizedFrames"] < 3 or
                report["voiceForbiddenFrames"] != 0 or
                report["voicePeakQueue"] > 48 or
                report["voicePeakSources"] > 11 or
                not report["voiceNoPhysicalCapture"] or
                not report["voiceNoForbiddenBytes"] or
                not report["voiceResult"] or
                not report["voiceReset"] or
                not all(report[key] for key in ("voiceResetEpochAdvanced",
                    "voiceResetQueuesClear", "voiceResetMutePreserved",
                    "voiceResetOldPlaybackPurged", "voiceRematchEpochAdvanced")) or
                not report["keyboardAccess"] or
                not report["gameFinished"] or report["outcome"] != "Village"):
            raise ValueError("Voice callback, capture, caps or completed game proof missing")
        if scenario == "voice-ui" and not (report["voiceNightSilent"] and
                                            report["voiceSilentSendRejected"] and
                                            report["voiceNightResumed"] and
                                            report["voiceDay"] and report["voiceDead"]):
            raise ValueError("Voice UI night, day or dead-state proof missing")
        if scenario == "voice-ui" and process == "host" and report["voiceDeadPeerFrames"] < 1:
            raise ValueError("Dead-to-dead voice frame was not delivered")
        if scenario == "voice-ui" and process == "host" and not report["voiceForbiddenIntentRejected"]:
            raise ValueError("Forbidden TLS voice intent was not rejected")
        if scenario == "voice-ui" and process == "guest" and report["voiceDeadToLivingFrames"] != 0:
            raise ValueError("Dead voice frame reached living guest")
        if scenario != "voice-ui" and not (report["voiceNightOpen"] and report["voiceDay"]):
            raise ValueError("Voice normal night/day proof missing")
        if process == "host" and not report["returnedToLobby"]:
            raise ValueError("Voice host missed reset")
        if process == "guest" and not (report["hostClosedObserved"] and
                                        report["voiceHostClosed"] and
                                        report["voiceSyntheticStops"] > 0):
            raise ValueError("Voice guest missed post-result host closure")
    elif scenario.startswith("five-roles-"):
        required = ("fiveComposition", "fiveSeer", "fiveWitch", "fiveMurmurs",
                    "fivePermissions", "fiveDawn", "fiveVote", "fiveConverged", "fiveReset")
        expected = 12 if scenario.endswith("twelve") else 6
        if report["participants"] != expected or \
                (process == "host" and report["qaTlsSessions"] != expected - 2) or \
                not all(report[key] for key in required) or not report["gameFinished"] or \
                report["outcome"] != "Village" or report["captureCount"] < 3 or \
                len(report["publicStateSha256"]) != 64:
            raise ValueError("Five-role complete Player game or permissions missing")
        if process == "host" and (not report["returnedToLobby"] or
                                  not report["distinctGameId"]):
            raise ValueError("Five-role rematch reset missing")
        if process == "guest" and not report["hostClosedObserved"]:
            raise ValueError("Five-role guest missed host closure")
    elif scenario == "murmurs-guest":
        if report["outcome"] or report["gameFinished"]:
            raise ValueError("Murmurs turn invented a game verdict")
        if not all(report[key] for key in ("murmurHostAbsent", "murmurRevoked")):
            raise ValueError("Murmurs audience isolation or revocation missing")
        if process == "guest":
            required = ("murmurGuestRole", "murmurGuestSleeping", "murmurEmptyUi",
                        "murmurReadOnlyUi", "murmurReceivedUi", "murmurAliasStable",
                        "murmurNoWolfVotes", "murmurKeyboard")
            if not all(report[key] for key in required) or report["captureCount"] < 6:
                raise ValueError("Guest Murmurs Player proof or captures missing")
        elif report["murmurGuestRole"] or report["murmurReceivedUi"]:
            raise ValueError("Host was incorrectly treated as the Petite Fille")
    elif scenario.startswith("witch-"):
        acting = scenario.removeprefix("witch-") == process
        if not report["witchPrivate"] or not report["witchDawnPublic"]:
            raise ValueError("Witch private projection or shared dawn proof missing")
        if process == "host" and not report["witchWolfStable"]:
            raise ValueError("Wolf result changed through Witch turn")
        if acting and not all(report[key] for key in (
                "witchMenu", "witchChoiceNoSend", "witchEscapeFree", "witchHeldNoSend",
                "witchFirstClick", "witchAuthoritative")):
            raise ValueError("Witch graphical choice, direct click or authority proof missing")
        if acting and (report["scenePresses"] != 1 or report["sceneReleases"] != 1 or
                       report["sceneResolvedTargets"] < 1 or report["captureCount"] < 6):
            raise ValueError("Witch one-click scene input or 100/150% captures missing")
        if report["outcome"] or report["gameFinished"]:
            raise ValueError("Witch turn invented a game verdict")
    elif scenario.startswith("seer-"):
        acting = scenario.removeprefix("seer-") == process
        if not all(report[key] for key in ("seerPrivate", "seerResultPersisted", "seerPanelStable")):
            raise ValueError("Seer privacy, persistence or panel proof missing")
        if acting and not all(report[key] for key in ("seerConsulted", "seerKeyboardAction",
                                                 "seerChronologyVisible")):
            raise ValueError("Seer scene keyboard or chronology proof missing")
        if report["outcome"] or report["gameFinished"]:
            raise ValueError("Seer turn invented a game verdict")
    elif scenario.startswith("vote-scene-"):
        if (report["scenePresses"] < 3 or report["sceneReleases"] < 3 or
                report["sceneResolvedTargets"] < 3 or not report["sceneAuthoritativeVotes"] or
                not report["sceneRemoteConverged"] or not report["sceneSleepPrivate"] or
                report["sceneFirstLabel"] != 1 or report["sceneMovedLabel"] != 2 or
                report["sceneCancelledLabel"] != 0):
            raise ValueError("Scene input, authoritative ballot or rendered counter proof missing")
        if process == "guest" and not (report["sceneGuestIsWolf"] and
                report["sceneGuestCanVote"] and report["sceneGuestCanObserveVote"]):
            raise ValueError("QA guest was not projected as an awake wolf")
    elif scenario == "host-loss":
        if report["gameFinished"] or report["outcome"]:
            raise ValueError("Interrupted game invented a verdict")
    elif not report["gameFinished"] or report["outcome"] != "Village":
        raise ValueError("Player did not observe a completed TLS Village game")
    if len(report["gameIdSha256"]) != 64 or report["captureCount"] < 2:
        raise ValueError("Player game identity or captures missing")


def validate_pair(host, guest):
    if host["pid"] == guest["pid"] or host["gameIdSha256"] != guest["gameIdSha256"] or \
       host["outcome"] != guest["outcome"]:
        raise ValueError("Two distinct Players did not share the same result")
    if host["scenario"].startswith("voice-") and (
            host["buildArchiveSha256"] != guest["buildArchiveSha256"] or
            host["publicStateSha256"] != guest["publicStateSha256"] or
            host["turnId"] != guest["turnId"]):
        raise ValueError("Voice Players used different build or public game projection")
    if host["scenario"] == "murmurs-guest" and (host["turnId"] != guest["turnId"] or
                                                   host["turnId"] <= 0 or
                                                   host["participants"] != guest["participants"] or
                                                   not host["murmurRevoked"] or
                                                   not guest["murmurRevoked"]):
        raise ValueError("Murmurs Players did not converge after revocation")
    if host["scenario"].startswith("five-roles-") and (host["turnId"] != guest["turnId"] or
            host["participants"] != guest["participants"] or not host["fiveConverged"] or
            not guest["fiveConverged"] or
            host["publicStateSha256"] != guest["publicStateSha256"]):
        raise ValueError("Five-role Players did not converge on final turn")


def scan_sensitive(paths, needles):
    for path in paths:
        if not path.is_file():
            continue
        data = path.read_bytes()
        if any(needle in data for needle in needles):
            raise ValueError("Private QA value leaked into artifact or Player log")


def sha256_file(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def verify_manifest(build_dir, manifest):
    if manifest.get("target") != "macos" or manifest.get("backend") != "Mono":
        raise ValueError("Expected final macOS Mono package")
    archive = (build_dir / manifest["archive"]).resolve()
    if build_dir not in archive.parents or not archive.is_file() or \
       sha256_file(archive) != manifest["archiveSha256"]:
        raise ValueError("Build archive does not match manifest")
    executable = Path("WerewolfPhase01.app/Contents/MacOS/WerewolfPhase01")
    seen = set()
    for item in manifest["files"]:
        relative = Path(item["path"])
        file = (build_dir / relative).resolve()
        if build_dir not in file.parents or not file.is_file() or \
           file.stat().st_size != item["size"] or sha256_file(file) != item["sha256"]:
            raise ValueError("Build file does not match manifest")
        seen.add(relative)
    if executable not in seen:
        raise ValueError("Executed Player is absent from manifest")


def verify_capture_dimensions(path, width, height):
    with path.open("rb") as handle:
        header = handle.read(24)
    if len(header) != 24 or header[:8] != b"\x89PNG\r\n\x1a\n" or header[12:16] != b"IHDR":
        raise ValueError("Player capture has no PNG dimension header")
    if struct.unpack(">II", header[16:24]) != (width, height):
        raise ValueError("Player capture dimensions differ from the requested viewport")


def verify_alma_png(path):
    data = path.read_bytes()
    if not data.startswith(b"\x89PNG\r\n\x1a\n"):
        raise ValueError("Alma capture is not PNG")
    offset = 8
    chunks = []
    saw_idat = saw_iend = False
    idat_ended = False
    while offset + 12 <= len(data):
        length = struct.unpack_from(">I", data, offset)[0]
        end = offset + 12 + length
        if end > len(data):
            raise ValueError("Truncated Alma PNG chunk")
        kind = data[offset + 4:offset + 8]
        payload = data[offset + 8:offset + 8 + length]
        crc = struct.unpack_from(">I", data, offset + 8 + length)[0]
        if zlib.crc32(kind + payload) & 0xffffffff != crc:
            raise ValueError("Alma PNG chunk CRC mismatch")
        if offset == 8 and (kind != b"IHDR" or length != 13):
            raise ValueError("Alma PNG IHDR missing")
        if kind == b"IHDR":
            if offset != 8:
                raise ValueError("Duplicate Alma PNG header")
            w, h, depth, color, compression, filtering, interlace = struct.unpack(">IIBBBBB", payload)
            # ScreenCapture writes non-interlaced 8-bit RGB(A) scanlines.
            if not w or not h or depth != 8 or color not in (2, 6) or compression or filtering or interlace:
                raise ValueError("Unexpected Player PNG layout")
            stride = 1 + w * (3 if color == 2 else 4)
            expected = stride * h
        if kind == b"IDAT":
            if idat_ended:
                raise ValueError("Nonconsecutive Alma PNG IDAT chunks")
            saw_idat = True
            chunks.append(payload)
        elif saw_idat:
            idat_ended = True
        offset = end
        if kind == b"IEND":
            if length != 0 or offset != len(data):
                raise ValueError("Invalid Alma PNG ending")
            saw_iend = True
            break
    if not saw_idat or not saw_iend:
        raise ValueError("Alma PNG IDAT or IEND missing")
    try:
        inflater = zlib.decompressobj()
        pixels = inflater.decompress(b"".join(chunks), expected + 1)
    except zlib.error as exc:
        raise ValueError("Alma PNG IDAT data invalid") from exc
    if len(pixels) != expected or not inflater.eof or inflater.unused_data or any(f > 4 for f in pixels[::stride]):
        raise ValueError("Alma PNG IDAT stream incomplete")


def validate_alma_samples(samples):
    if type(samples) is not dict or set(samples) != set(ALMA_MEASURES):
        raise ValueError("Unexpected Alma audit schema")
    for measure in ALMA_MEASURES:
        values = samples[measure]
        if type(values) is not list or len(values) > 30 or \
           (measure == "frameMs" and len(values) == 0):
            raise ValueError("Alma audit sample count invalid")
        for value in values:
            if measure == "drawCalls":
                valid = type(value) is int and value > 0
            else:
                valid = (type(value) is int and value > 0) or \
                        (type(value) is float and math.isfinite(value) and value > 0)
            if not valid:
                raise ValueError("Alma audit sample type or value invalid")
    return samples


def alma_statistics(samples):
    result = {}
    for measure in ALMA_MEASURES:
        values = sorted(samples[measure])
        result[measure] = {"count": len(values),
                           "median": statistics.median(values) if values else None,
                           "p95": values[math.ceil(.95 * len(values)) - 1] if values else None}
    return result


def read_alma_audit(captures, width, height):
    result = {}
    for period in ("night", "day"):
        capture = captures / f"alma-{period}.png"
        report = captures / f"alma-{period}.json"
        if not capture.is_file() or not report.is_file():
            raise ValueError(f"Alma {period} capture or metrics missing")
        verify_capture_dimensions(capture, width, height)
        verify_alma_png(capture)
        if report.stat().st_size > 65536:
            raise ValueError("Alma audit metrics too large")
        def unique_object(pairs):
            if len(dict(pairs)) != len(pairs):
                raise ValueError("Duplicate Alma audit field")
            return dict(pairs)
        def invalid_constant(value):
            raise ValueError(f"Non-finite Alma audit constant: {value}")
        samples = json.loads(report.read_text(), object_pairs_hook=unique_object,
                             parse_constant=invalid_constant)
        result[period] = alma_statistics(validate_alma_samples(samples))
    return result


def self_test():
    with tempfile.TemporaryDirectory() as folder:
        captures = Path(folder)
        def chunk(kind, payload):
            return (struct.pack(">I", len(payload)) + kind + payload +
                    struct.pack(">I", zlib.crc32(kind + payload) & 0xffffffff))
        png = (b"\x89PNG\r\n\x1a\n" +
               chunk(b"IHDR", struct.pack(">IIBBBBB", 1, 1, 8, 2, 0, 0, 0)) +
               chunk(b"IDAT", zlib.compress(b"\x00\x00\x00\x00")) +
               chunk(b"IEND", b""))
        valid = {"frameMs": [10.0, 20, 30], "mainThreadMs": [],
                 "gpuMs": [4.5], "drawCalls": [100, 200]}
        for period in ("night", "day"):
            (captures / f"alma-{period}.png").write_bytes(png)
            (captures / f"alma-{period}.json").write_text(json.dumps(valid))
        audit = read_alma_audit(captures, 1, 1)
        assert audit["night"]["frameMs"] == {"count": 3, "median": 20, "p95": 30}
        assert audit["day"]["mainThreadMs"] == {"count": 0, "median": None, "p95": None}
        assert audit["night"]["drawCalls"] == {"count": 2, "median": 150.0, "p95": 200}
        night = captures / "alma-night.json"
        malformed = [
            {**valid, "frameMs": []}, {**valid, "frameMs": [1] * 31},
            {**valid, "gpuMs": [1] * 31}, {**valid, "frameMs": [0]},
            {**valid, "gpuMs": [-1]}, {**valid, "frameMs": [True]},
            {**valid, "frameMs": ["10"]}, {**valid, "drawCalls": [1.5]},
            {**valid, "drawCalls": [False]}, {**valid, "extra": []},
            {key: value for key, value in valid.items() if key != "gpuMs"},
            {**valid, "gpuMs": {}},
        ]
        for candidate in malformed:
            night.write_text(json.dumps(candidate))
            try:
                read_alma_audit(captures, 1, 1)
            except ValueError:
                pass
            else:
                raise AssertionError(f"Invalid Alma audit accepted: {candidate}")
        for raw in ('{"frameMs":[NaN],"mainThreadMs":[],"gpuMs":[],"drawCalls":[]}',
                    '{"frameMs":[1],"frameMs":[2],"mainThreadMs":[],"gpuMs":[],"drawCalls":[]}'):
            night.write_text(raw)
            try:
                read_alma_audit(captures, 1, 1)
            except ValueError:
                pass
            else:
                raise AssertionError("Non-finite or duplicate Alma audit field accepted")
        night.write_text(json.dumps(valid))
        (captures / "alma-day.png").write_bytes(png[:-1] + b"\x01")
        try:
            read_alma_audit(captures, 1, 1)
        except ValueError:
            pass
        else:
            raise AssertionError("Corrupt Alma capture accepted")
        (captures / "alma-day.png").write_bytes(png[:-5])
        try:
            read_alma_audit(captures, 1, 1)
        except ValueError:
            pass
        else:
            raise AssertionError("Truncated Alma capture accepted")
        bad_idat = (b"\x89PNG\r\n\x1a\n" +
                    chunk(b"IHDR", struct.pack(">IIBBBBB", 1, 1, 8, 2, 0, 0, 0)) +
                    chunk(b"IDAT", b"bad") + chunk(b"IEND", b""))
        for invalid in (bad_idat, png[:33] + chunk(b"IDAT", zlib.compress(bytes(3))) + png[-12:]):
            (captures / "alma-day.png").write_bytes(invalid)
            try:
                read_alma_audit(captures, 1, 1)
            except ValueError:
                pass
            else:
                raise AssertionError("Invalid Alma image data accepted")
        (captures / "alma-day.png").write_bytes(png)
        try:
            read_alma_audit(captures, 2, 2)
        except ValueError:
            pass
        else:
            raise AssertionError("Wrong-size Alma capture accepted")
        (captures / "alma-day.png").unlink()
        try:
            read_alma_audit(captures, 1, 1)
        except ValueError:
            pass
        else:
            raise AssertionError("Missing Alma capture accepted")
    # RED gate: a voice report must carry proof from the real Player callback.
    # validate_report must reject this before voice scenarios can pass.
    false_voice = dict(scenario="voice-six", process="host", state="Passed", stage="result",
                       error="", pid=101, participants=6, qaTlsSessions=4, refused=0,
                       captureCount=3, tls=True, gameFinished=True, outcome="Village",
                       gameIdSha256="a" * 64)
    try:
        validate_report(false_voice, "voice-six", "host")
    except ValueError:
        pass
    else:
        raise AssertionError("Voice validator accepted missing callback and capture proof")
    with tempfile.TemporaryDirectory() as folder:
        capture = Path(folder) / "dimensions.png"
        capture.write_bytes(b"\x89PNG\r\n\x1a\n" + struct.pack(">I", 13) + b"IHDR" +
                            struct.pack(">II", 960, 540))
        verify_capture_dimensions(capture, 960, 540)
        try:
            verify_capture_dimensions(capture, 1280, 720)
        except ValueError:
            pass
        else:
            raise AssertionError("A differently sized capture must not validate a small viewport")
    sample = dict(scenario="six", process="host", state="Passed", stage="result",
                  error="", clock="injected-monotonic-offset", gameIdSha256="a" * 64,
                  publicStateSha256="",
                  outcome="Village", pid=101, participants=6, qaTlsSessions=4, refused=0,
                  captureCount=5, revision=12, turnId=4, tls=True, gameFinished=True,
                  returnedToLobby=True, distinctGameId=True, hostClosedObserved=False,
                  privateBytesCorrect=False, privateBytesAbsent=False,
                  deadBytesAbsent=False,
                  successionObserved=False, chatReadOnlyObserved=False,
                  scenePresses=0, sceneReleases=0, sceneResolvedTargets=0,
                  sceneAimMissBounds=0, sceneAimMissOccluded=0,
                  sceneAimMissNeighbor=0, sceneAimMissOther=0,
                  sceneFirstLabel=0, sceneMovedLabel=0, sceneCancelledLabel=0,
                  sceneAuthoritativeVotes=False, sceneRemoteConverged=False,
                  sceneSleepPrivate=False, sceneGuestIsWolf=False,
                  sceneGuestCanVote=False, sceneGuestCanObserveVote=False,
                  keyboardAccess=False, deadUiAudience=False, livingUiAudience=False,
                  seerConsulted=False, seerPrivate=False, seerResultPersisted=False,
                  seerPanelStable=False, seerKeyboardAction=False, seerChronologyVisible=False,
                  witchMenu=False, witchChoiceNoSend=False, witchEscapeFree=False,
                  witchHeldNoSend=False, witchFirstClick=False, witchAuthoritative=False,
                  witchPrivate=False, witchWolfStable=False, witchDawnPublic=False,
                  murmurGuestRole=False, murmurGuestSleeping=False,
                  murmurEmptyUi=False, murmurReadOnlyUi=False,
                  murmurReceivedUi=False, murmurAliasStable=False,
                  murmurNoWolfVotes=False, murmurHostAbsent=False,
                  murmurRevoked=False, murmurKeyboard=False,
                  murmurSmallViewport=False,
                  fiveComposition=False, fiveSeer=False, fiveWitch=False,
                  fiveMurmurs=False, fivePermissions=False, fiveDawn=False,
                  fiveVote=False, fiveConverged=False, fiveReset=False,
                  buildArchiveSha256="", voiceUnexercised="", voiceSyntheticStarts=0,
                  voiceCallbacks=0, voiceNonzeroSamples=0, voiceLastSequence=0,
                  voiceReceiveCount=0, voicePeakQueue=0, voicePeakSources=0,
                  voiceAuthorizedFrames=0, voiceForbiddenFrames=0,
                  voiceDeadPeerFrames=0, voiceDeadToLivingFrames=0,
                  voiceSyntheticStops=0, voiceSilentSendRejected=False,
                  voiceForbiddenIntentRejected=False,
                  voiceResetEpochAdvanced=False, voiceResetQueuesClear=False,
                  voiceResetMutePreserved=False, voiceResetOldPlaybackPurged=False,
                  voiceRematchEpochAdvanced=False,
                  voiceNoPhysicalCapture=False, voiceNightOpen=False,
                  voiceNightSilent=False, voiceNightResumed=False, voiceDay=False,
                  voiceDead=False, voiceResult=False, voiceReset=False,
                  voiceHostClosed=False, voiceNoForbiddenBytes=False)
    validate_report(sample, "six", "host")
    fake_voice = {**sample, "scenario": "voice-six"}
    try:
        validate_report(fake_voice, "voice-six", "host")
    except ValueError:
        pass
    else:
        raise AssertionError("Voice validator accepted a normal report with no audio callback")
    voice = {**sample, "scenario": "voice-six", "buildArchiveSha256": "c" * 64,
             "voiceUnexercised": "physical-microphone;windows-runtime;internet;human-listening",
             "publicStateSha256": "b" * 64, "voiceSyntheticStarts": 1,
             "voiceCallbacks": 4, "voiceNonzeroSamples": 300,
             "voiceLastSequence": 3, "voiceReceiveCount": 3,
             "voicePeakQueue": 4, "voicePeakSources": 1,
             "voiceAuthorizedFrames": 5, "voiceForbiddenFrames": 0,
             "voiceSyntheticStops": 1,
             "voiceNoPhysicalCapture": True, "voiceNoForbiddenBytes": True,
             "keyboardAccess": True, "voiceResetEpochAdvanced": True,
             "voiceResetQueuesClear": True, "voiceResetMutePreserved": True,
             "voiceResetOldPlaybackPurged": True, "voiceRematchEpochAdvanced": True,
             "voiceNightOpen": True, "voiceDay": True, "voiceResult": True,
             "voiceReset": True}
    validate_report(voice, "voice-six", "host")
    guest_voice = {**voice, "process": "guest", "pid": 102,
                   "voiceHostClosed": True, "hostClosedObserved": True}
    validate_report(guest_voice, "voice-six", "guest")
    validate_pair(voice, guest_voice)
    for key, replacement in (("voiceCallbacks", 0), ("voiceNonzeroSamples", 0),
                             ("voiceAuthorizedFrames", 0), ("voiceForbiddenFrames", 1),
                             ("voiceNoPhysicalCapture", False),
                             ("voicePeakQueue", 49),
                             ("voiceNoForbiddenBytes", False),
                             ("voiceResetOldPlaybackPurged", False),
                             ("keyboardAccess", False),
                             ("buildArchiveSha256", "")):
        try:
            validate_report({**voice, key: replacement}, "voice-six", "host")
        except ValueError:
            pass
        else:
            raise AssertionError(f"Voice validator accepted invalid {key}")
    try:
        validate_pair(voice, {**guest_voice, "buildArchiveSha256": "d" * 64})
    except ValueError:
        pass
    else:
        raise AssertionError("Voice pair accepted divergent build")
    scene = {**sample, "scenario": "vote-scene-six", "outcome": "", "gameFinished": False,
             "scenePresses": 4, "sceneReleases": 4, "sceneResolvedTargets": 4,
             "sceneFirstLabel": 1, "sceneMovedLabel": 2, "sceneCancelledLabel": 0,
             "sceneAuthoritativeVotes": True, "sceneRemoteConverged": True,
             "sceneSleepPrivate": True}
    validate_report(scene, "vote-scene-six", "host")
    validate_report({**scene, "process": "guest", "sceneGuestIsWolf": True,
                     "sceneGuestCanVote": True, "sceneGuestCanObserveVote": True},
                    "vote-scene-six", "guest")
    witch = {**sample, "scenario": "witch-host", "outcome": "", "gameFinished": False,
             "witchMenu": True, "witchChoiceNoSend": True, "witchEscapeFree": True,
             "witchHeldNoSend": True, "witchFirstClick": True, "witchAuthoritative": True,
             "witchPrivate": True, "witchWolfStable": True, "witchDawnPublic": True,
             "scenePresses": 1, "sceneReleases": 1, "sceneResolvedTargets": 1,
             "captureCount": 6}
    validate_report(witch, "witch-host", "host")
    validate_report({**witch, "process": "guest", "scenePresses": 0,
                     "sceneReleases": 0, "sceneResolvedTargets": 0,
                     "witchMenu": False, "witchChoiceNoSend": False,
                     "witchEscapeFree": False, "witchHeldNoSend": False,
                     "witchFirstClick": False, "witchAuthoritative": False},
                    "witch-host", "guest")
    validate_report({**witch, "scenario": "witch-guest", "process": "guest"},
                    "witch-guest", "guest")
    murmurs_host = {**sample, "scenario": "murmurs-guest", "outcome": "",
                    "gameFinished": False, "murmurHostAbsent": True,
                    "murmurRevoked": True}
    murmurs_guest = {**murmurs_host, "process": "guest", "pid": 102,
                     "murmurGuestRole": True, "murmurGuestSleeping": True,
                     "murmurEmptyUi": True, "murmurReadOnlyUi": True,
                     "murmurReceivedUi": True, "murmurAliasStable": True,
                     "murmurNoWolfVotes": True, "murmurKeyboard": True,
                     "captureCount": 6}
    validate_report(murmurs_host, "murmurs-guest", "host")
    validate_report(murmurs_guest, "murmurs-guest", "guest")
    validate_pair(murmurs_host, murmurs_guest)
    five = {**sample, "scenario": "five-roles-six", "captureCount": 4,
            "publicStateSha256": "b" * 64,
            "fiveComposition": True, "fiveSeer": True, "fiveWitch": True,
            "fiveMurmurs": True, "fivePermissions": True, "fiveDawn": True,
            "fiveVote": True, "fiveConverged": True, "fiveReset": True}
    validate_report(five, "five-roles-six", "host")
    validate_report({**five, "process": "guest", "pid": 102,
                     "hostClosedObserved": True}, "five-roles-six", "guest")
    validate_pair(five, {**five, "process": "guest", "pid": 102,
                         "hostClosedObserved": True})
    twelve = {**five, "scenario": "five-roles-twelve", "participants": 12,
              "qaTlsSessions": 10, "refused": 1}
    validate_report(twelve, "five-roles-twelve", "host")
    try:
        validate_report({**twelve, "qaTlsSessions": 4}, "five-roles-twelve", "host")
    except ValueError:
        pass
    else:
        raise AssertionError("Twelve-seat proof accepted four QA TLS sessions")
    for key in ("fiveComposition", "fiveSeer", "fiveWitch", "fiveMurmurs",
                "fivePermissions", "fiveDawn", "fiveVote", "fiveConverged", "fiveReset"):
        try:
            validate_report({**five, key: False}, "five-roles-six", "host")
        except ValueError:
            pass
        else:
            raise AssertionError(f"Five-role validator accepted missing {key}")
    try:
        validate_pair(five, {**five, "process": "guest", "pid": 102,
                             "hostClosedObserved": True, "publicStateSha256": "c" * 64})
    except ValueError:
        pass
    else:
        raise AssertionError("Five-role pair accepted different public deaths")
    for invalid in ({**murmurs_guest, "murmurKeyboard": 1},
                    {**murmurs_guest, "captureCount": 101},
                    {**murmurs_guest, "turnId": 5}):
        try:
            validate_report(invalid, "murmurs-guest", "guest")
            validate_pair(murmurs_host, invalid)
        except ValueError:
            pass
        else:
            raise AssertionError("Murmurs validator accepted type, size or pair divergence")
    for role, source in (("host", murmurs_host), ("guest", murmurs_guest)):
        for key in (("murmurHostAbsent", "murmurRevoked") if role == "host" else
                    ("murmurGuestRole", "murmurGuestSleeping", "murmurEmptyUi",
                     "murmurReadOnlyUi", "murmurReceivedUi", "murmurAliasStable",
                     "murmurNoWolfVotes", "murmurRevoked", "murmurKeyboard")):
            try:
                validate_report({**source, key: False}, "murmurs-guest", role)
            except ValueError:
                pass
            else:
                raise AssertionError(f"Murmurs validator accepted missing {role} {key}")
    for key in ("witchHeldNoSend", "witchEscapeFree", "witchFirstClick",
                "witchAuthoritative", "witchDawnPublic"):
        try:
            validate_report({**witch, key: False}, "witch-host", "host")
        except ValueError:
            pass
        else:
            raise AssertionError(f"Witch validator accepted missing {key}")
    for invalid in ({**scene, "scenePresses": 0}, {**scene, "sceneMovedLabel": 0},
                    {**scene, "sceneRemoteConverged": False}):
        try:
            validate_report(invalid, "vote-scene-six", "host")
        except ValueError:
            pass
        else:
            raise AssertionError("Scene validator accepted missing input or rendered counter proof")
    for altered in ({**sample, "secret": "no"}, {**sample, "pid": 0}):
        try:
            validate_report(altered, "six", "host")
        except ValueError:
            pass
        else:
            raise AssertionError("Report validator accepted missing/extra proof")
    with tempfile.TemporaryDirectory(prefix="ww-game-private-") as directory:
        assert Path(directory).stat().st_mode & 0o777 == 0o700
        invitation = Path(directory) / "invitation"
        descriptor = os.open(invitation, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600)
        os.close(descriptor)
        assert invitation.stat().st_mode & 0o777 == 0o600
        leaked = Path(directory) / "leak.txt"
        leaked.write_bytes(CANARIES[0])
        try:
            scan_sensitive((leaked,), CANARIES)
        except ValueError:
            pass
        else:
            raise AssertionError("Private canary leak was accepted")
        package = Path(directory) / "package"
        executable = package / "WerewolfPhase01.app/Contents/MacOS/WerewolfPhase01"
        executable.parent.mkdir(parents=True)
        executable.write_bytes(b"player")
        archive = package / "WerewolfPhase01.tar.gz"
        archive.write_bytes(b"archive")
        manifest = {"target": "macos", "backend": "Mono", "archive": archive.name,
                    "archiveSha256": sha256_file(archive), "files": [{
                        "path": str(executable.relative_to(package)), "size": executable.stat().st_size,
                        "sha256": sha256_file(executable)}]}
        verify_manifest(package.resolve(), manifest)
        executable.write_bytes(b"tampered")
        try:
            verify_manifest(package.resolve(), manifest)
        except ValueError:
            pass
        else:
            raise AssertionError("Modified Player accepted as final build")
    assert not Path(directory).exists()
    validate_pair(sample, {**sample, "process": "guest", "pid": 102})
    try:
        validate_pair(sample, {**sample, "process": "guest"})
    except ValueError:
        pass
    else:
        raise AssertionError("Same PID accepted as two Players")
    print("Self-test passed: allowlist, two distinct PIDs and private cleanup")


def run_scenario(player, manifest, run_dir, scenario, width=1280, height=720,
                 presentation_audit=False, alma_audit=False):
    if alma_audit and scenario not in ALMA_SCENARIOS:
        raise ValueError("Alma audit is limited to vote-scene Players")
    folder = run_dir / (scenario + ("-960x540" if scenario == "murmurs-guest" and
                                   (width, height) == (960, 540) else ""))
    folder.mkdir()
    with tempfile.TemporaryDirectory(prefix="ww-game-private-") as directory:
        private = Path(directory)
        invitation = private / "invitation"
        descriptor = os.open(invitation, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600)
        os.close(descriptor)
        reports = {role: folder / f"{role}.json" for role in ("host", "guest")}
        logs = {role: private / f"{role}.log" for role in reports}
        def command(role):
            return [str(player), "-screen-width", str(width), "-screen-height", str(height),
                    "-screen-fullscreen", "0", "-logFile", str(logs[role]),
                    "--qa-game", "--qa-process", role, "--qa-scenario", scenario,
                    "--qa-invitation-file", str(invitation), "--qa-report", str(reports[role]),
                    "--qa-capture-dir", str(folder / f"{role}-captures"),
                    "--qa-build-sha", manifest["archiveSha256"]] + (
                        ["--qa-presentation-audit"] if presentation_audit else []) + (
                        ["--qa-alma-audit"] if alma_audit else [])
        host = subprocess.Popen(command("host"), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        guest = None
        try:
            deadline = time.monotonic() + 30
            while invitation.stat().st_size == 0 and time.monotonic() < deadline:
                if host.poll() is not None:
                    raise RuntimeError("Host Player ended before invitation")
                time.sleep(.05)
            if invitation.stat().st_size == 0:
                raise TimeoutError("Host Player invitation deadline")
            guest = subprocess.Popen(command("guest"), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            guest.wait(timeout=140)
            host.wait(timeout=140)
            if host.returncode or guest.returncode:
                stages = {role: json.loads(path.read_text()).get("stage") if path.exists() else "missing"
                          for role, path in reports.items()}
                raise RuntimeError(f"Player failure by stage: {stages}")
            data = {role: json.loads(path.read_text()) for role, path in reports.items()}
            for role in reports:
                validate_report(data[role], scenario, role)
                if scenario.startswith("voice-") and data[role]["buildArchiveSha256"] != manifest["archiveSha256"]:
                    raise ValueError("Voice Player did not report this archive source")
            validate_pair(data["host"], data["guest"])
            expected = 12 if scenario.endswith("twelve") else 6
            if data["host"]["participants"] != expected or data["host"]["qaTlsSessions"] != expected - 2:
                raise ValueError("TLS QA session count wrong")
            if data["host"]["refused"] != (1 if expected == 12 else 0):
                raise ValueError("Capacity refusal proof missing")
            if scenario.startswith("vote-scene-"):
                if not all(data[role]["sceneRemoteConverged"] for role in reports):
                    raise ValueError("Both Players did not converge on rendered counters")
                if width <= 960 and not data["host"]["keyboardAccess"]:
                    raise ValueError("960×540 keyboard and scroll access proof missing")
            elif scenario == "murmurs-guest":
                if not data["host"]["murmurHostAbsent"] or not data["guest"]["murmurHostAbsent"]:
                    raise ValueError("Two Players did not observe private Murmurs isolation")
                if width <= 960 and not data["guest"]["murmurSmallViewport"]:
                    raise ValueError("960×540 Murmurs Player viewport proof missing")
            elif scenario.startswith(("seer-", "witch-")):
                pass
            elif scenario.startswith("voice-"):
                if not data["host"]["returnedToLobby"] or not data["guest"]["hostClosedObserved"]:
                    raise ValueError("Voice finale, reset or closure missing")
            elif scenario == "host-loss":
                if not data["guest"]["hostClosedObserved"]:
                    raise ValueError("Early host loss was not observed")
            elif not scenario.startswith("vote-scene-"):
                if not data["host"]["returnedToLobby"] or not data["guest"]["hostClosedObserved"]:
                    raise ValueError("Return or post-verdict host closure missing")
                if not data["host"]["distinctGameId"]:
                    raise ValueError("Rematch identity missing")
                if scenario == "ui" and not (data["host"]["deadUiAudience"] and
                                         data["guest"]["livingUiAudience"]):
                    raise ValueError("Distinct living/dead rendered audiences unproven")
            if scenario == "permissions" and not (data["host"]["privateBytesCorrect"] and
                                                   data["host"]["deadBytesAbsent"] and
                                                   data["guest"]["privateBytesAbsent"]):
                raise ValueError("Private audience byte proof missing")
            if scenario == "ui" and not (data["host"]["successionObserved"] and
                                          data["host"]["chatReadOnlyObserved"]):
                raise ValueError("UI succession/read-only proof missing")
            alma_results = {} if alma_audit else None
            for role in reports:
                captures = folder / f"{role}-captures"
                if not captures.is_dir() or not list(captures.glob("*.png")) or \
                   any(path.stat().st_size == 0 for path in captures.glob("*.png")):
                    raise ValueError("Real Player captures missing")
                for capture in captures.glob("*.png"):
                    verify_capture_dimensions(capture, width, height)
                if alma_audit:
                    alma_results[role] = read_alma_audit(captures, width, height)
                if presentation_audit:
                    bases = ["carte-masquee" if role == "host" else "invite-carte-masquee"]
                    if role == "host":
                        bases.append("salon")
                    if scenario == f"witch-{role}":
                        bases.append("witch-choice")
                    if scenario == f"seer-{role}":
                        bases.append("seer-result")
                    if scenario == "murmurs-guest" and role == "guest":
                        bases.append("murmurs-received")
                    if scenario.startswith("five-roles-"):
                        bases.append("five-dawn" if role == "host" else "five-sleeper")
                        if role == "host":
                            bases.append("five-composition")
                    if scenario.startswith("voice-"):
                        bases.append("voice-night")
                    if any(not (captures / f"{base}-{scale}.png").is_file()
                           for base in bases for scale in ("100", "125", "125-contrast")):
                        raise ValueError("Intermediate scale presentation captures missing")
            capability = invitation.read_bytes()
            if not capability:
                raise ValueError("Empty private invitation")
            scan_sensitive((path for path in folder.rglob("*") if path.is_file()), (capability,) + CANARIES)
            scan_sensitive(logs.values(), (capability,) + CANARIES)
            result = {"scenario": scenario, "passed": True, "buildArchiveSha256": manifest["archiveSha256"],
                      "hostPid": data["host"]["pid"], "guestPid": data["guest"]["pid"],
                      "participants": expected, "qaTlsSessions": expected - 2,
                      "refused": data["host"]["refused"],
                      "gameIdSha256": data["host"]["gameIdSha256"], "outcome": data["host"]["outcome"],
                      "publicStateSha256": data["host"]["publicStateSha256"],
                      "clock": data["host"]["clock"], "tls": True,
                      "privateBytesCorrect": data["host"]["privateBytesCorrect"],
                      "privateBytesAbsent": data["guest"]["privateBytesAbsent"],
                      "deadBytesAbsent": data["host"]["deadBytesAbsent"],
                      "successionObserved": data["host"]["successionObserved"],
                      "chatReadOnlyObserved": data["host"]["chatReadOnlyObserved"],
                      "scenePresses": {role: data[role]["scenePresses"] for role in reports},
                      "sceneFirstLabel": {role: data[role]["sceneFirstLabel"] for role in reports},
                      "sceneMovedLabel": {role: data[role]["sceneMovedLabel"] for role in reports},
                      "sceneCancelledLabel": {role: data[role]["sceneCancelledLabel"] for role in reports},
                      "sceneRemoteConverged": all(data[role]["sceneRemoteConverged"] for role in reports),
                      "witchPrivate": {role: data[role]["witchPrivate"] for role in reports},
                      "witchDawnPublic": all(data[role]["witchDawnPublic"] for role in reports),
                      "witchWolfStable": data["host"]["witchWolfStable"],
                      "witchAuthoritative": {role: data[role]["witchAuthoritative"] for role in reports},
                      "murmurGuestSleeping": data["guest"]["murmurGuestSleeping"],
                      "murmurReadOnlyUi": data["guest"]["murmurReadOnlyUi"],
                      "murmurReceivedUi": data["guest"]["murmurReceivedUi"],
                      "murmurAliasStable": data["guest"]["murmurAliasStable"],
                      "murmurNoWolfVotes": data["guest"]["murmurNoWolfVotes"],
                      "murmurHostAbsent": all(data[role]["murmurHostAbsent"] for role in reports),
                      "murmurRevoked": all(data[role]["murmurRevoked"] for role in reports),
                      "murmurKeyboard": data["guest"]["murmurKeyboard"],
                      "murmurSmallViewport": data["guest"]["murmurSmallViewport"],
                      "fiveRoles": {key: {role: data[role][key] for role in reports}
                                    for key in ("fiveComposition", "fiveSeer", "fiveWitch",
                                                "fiveMurmurs", "fivePermissions", "fiveDawn",
                                                "fiveVote", "fiveConverged", "fiveReset")},
                      "voice": {key: {role: data[role][key] for role in reports}
                                for key in ("voiceSyntheticStarts", "voiceCallbacks",
                                            "voiceNonzeroSamples", "voiceLastSequence",
                                            "voiceReceiveCount", "voicePeakQueue", "voicePeakSources",
                                            "voiceAuthorizedFrames", "voiceForbiddenFrames",
                                            "voiceDeadPeerFrames", "voiceDeadToLivingFrames",
                                            "voiceSyntheticStops", "voiceSilentSendRejected",
                                            "voiceForbiddenIntentRejected",
                                            "voiceResetEpochAdvanced", "voiceResetQueuesClear",
                                            "voiceResetMutePreserved", "voiceResetOldPlaybackPurged",
                                            "voiceRematchEpochAdvanced", "keyboardAccess",
                                            "voiceNightOpen", "voiceNightSilent", "voiceDay",
                                            "voiceDead", "voiceResult", "voiceReset",
                                            "voiceNoPhysicalCapture", "voiceNoForbiddenBytes",
                                            "voiceUnexercised")}
                               if scenario.startswith("voice-") else None,
                      "presentationAudit": presentation_audit,
                      "captures": sum(data[role]["captureCount"] for role in reports)}
            if alma_audit:
                result["almaAudit"] = alma_results
                result["almaArtisticAssessment"] = None
                result["almaPerformanceAssessment"] = None
            (folder / "result.json").write_text(json.dumps(result, indent=2) + "\n")
            print(f"{scenario} passed: {expected} TLS participants, two Mac Players, {folder}")
        finally:
            for process in (guest, host):
                if process is not None and process.poll() is None:
                    process.terminate()
                    try:
                        process.wait(timeout=5)
                    except subprocess.TimeoutExpired:
                        process.kill()
                        process.wait(timeout=5)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--build-dir", type=Path)
    parser.add_argument("--scenario", choices=SCENARIOS + ("all",), default="all")
    parser.add_argument("--width", type=int, default=1280)
    parser.add_argument("--height", type=int, default=720)
    parser.add_argument("--presentation-audit", action="store_true",
                        help="Capture actual 125%% text and contrast/reduced-motion panels")
    parser.add_argument("--alma-audit", action="store_true",
                        help="Require Alma night/day captures and metrics in vote-scene Players")
    args = parser.parse_args()
    if args.width < 640 or args.height < 480:
        parser.error("QA Player viewport must be at least 640×480")
    if args.self_test:
        self_test()
        return
    if args.alma_audit and args.scenario not in ALMA_SCENARIOS + ("all",):
        parser.error("--alma-audit is limited to vote-scene-six and vote-scene-twelve")
    if args.build_dir is None:
        parser.error("--build-dir is required")
    build_dir = args.build_dir.resolve()
    manifest = json.loads((build_dir / "manifest.json").read_text())
    verify_manifest(build_dir, manifest)
    player = build_dir / "WerewolfPhase01.app" / "Contents" / "MacOS" / "WerewolfPhase01"
    if not player.is_file():
        raise FileNotFoundError(player)
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    run_dir = EVIDENCE / (time.strftime("%Y%m%dT%H%M%SZ", time.gmtime()) + "-" + uuid.uuid4().hex[:8])
    run_dir.mkdir()
    scenarios = SCENARIOS if args.scenario == "all" else (args.scenario,)
    for scenario in scenarios:
        run_scenario(player, manifest, run_dir, scenario, args.width, args.height,
                     args.presentation_audit, args.alma_audit and scenario in ALMA_SCENARIOS)
        if scenario == "murmurs-guest" and (args.width, args.height) != (960, 540):
            run_scenario(player, manifest, run_dir, scenario, 960, 540,
                         args.presentation_audit)
    print(f"Game evidence run: {run_dir}")


if __name__ == "__main__":
    main()
