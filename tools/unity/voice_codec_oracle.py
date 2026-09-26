#!/usr/bin/env python3
"""Generate small, deterministic FFmpeg IMA-WAV decoder fixtures in this repo."""

import hashlib
import argparse
import json
import math
import shutil
import struct
import subprocess
from pathlib import Path


REPO_ROOT = Path(__file__).resolve().parents[2]
ROOT = REPO_ROOT / "artifacts" / "voice-preflight" / "codec-oracle-vectors"
RATE = 16_000
SAMPLES_PER_BLOCK = 505
BLOCK_SIZE = 256
BLOCK_COUNT = 2
COUNT = SAMPLES_PER_BLOCK * BLOCK_COUNT


def run(*args):
    subprocess.run(args, check=True, cwd=ROOT, stdout=subprocess.DEVNULL)


def sha256(data):
    return hashlib.sha256(data).hexdigest()


def prepare_output_dir():
    # Fixed in-repository output only. Do not follow a symlink in the output
    # chain or overwrite an existing symlink/special file via FFmpeg's -y.
    current = REPO_ROOT
    for component in ROOT.relative_to(REPO_ROOT).parts:
        current = current / component
        if current.is_symlink():
            raise SystemExit(f"Refusing symlinked output directory: {current}")
        if current.exists() and not current.is_dir():
            raise SystemExit(f"Output path is not a directory: {current}")
        current.mkdir(exist_ok=True)
    for path in ROOT.iterdir():
        if path.is_symlink():
            raise SystemExit(f"Refusing symlinked output file: {path}")
        if path.name in output_names() and not path.is_file():
            raise SystemExit(f"Output path is not a regular file: {path}")


def output_names():
    names = {"manifest.json"}
    for name, _ in signals():
        names.update({f"{name}.source.s16le", f"{name}.ima.wav", f"{name}.decoded.s16le"})
        names.update(f"{name}.block{index}.bin" for index in range(BLOCK_COUNT))
    return names


def chunks(wav):
    if wav[:4] != b"RIFF" or wav[8:12] != b"WAVE":
        raise ValueError("Expected RIFF/WAVE")
    pos = 12
    found = {}
    while pos + 8 <= len(wav):
        tag, size = struct.unpack_from("<4sI", wav, pos)
        start = pos + 8
        found[tag.decode("ascii")] = wav[start : start + size]
        pos = start + size + (size & 1)
    return found


def signals():
    yield "silence", [0] * COUNT

    # Boundary stresses: extrema, single impulses, and opposite signs near
    # the end/start of adjacent blocks. Exact values are deliberately simple.
    stress = [0] * COUNT
    stress[0:12] = [32767, -32768] * 6
    stress[250:258] = [-32768, 32767] * 4
    stress[500:510] = [32767, -32768] * 5
    stress[750:758] = [32767, -32768] * 4
    stress[-10:] = [-32768, 32767] * 5
    yield "limits", stress

    # Two speech-band tones with a modest envelope, entirely synthetic.
    tone = []
    for n in range(COUNT):
        envelope = 0.7 + 0.3 * math.sin(2 * math.pi * 7 * n / RATE)
        value = envelope * (
            12_000 * math.sin(2 * math.pi * 440 * n / RATE)
            + 4_000 * math.sin(2 * math.pi * 1_200 * n / RATE)
        )
        tone.append(round(value))
    yield "voice_band_tones", tone


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--verify-encoded", type=Path)
    args = parser.parse_args()
    if args.verify_encoded:
        verify_encoded(args.verify_encoded)
        return
    ffmpeg = shutil.which("ffmpeg")
    ffprobe = shutil.which("ffprobe")
    if not ffmpeg or not ffprobe:
        raise SystemExit("ffmpeg and ffprobe are required")
    encoders = subprocess.check_output([ffmpeg, "-hide_banner", "-encoders"], text=True)
    decoders = subprocess.check_output([ffmpeg, "-hide_banner", "-decoders"], text=True)
    if "adpcm_ima_wav" not in encoders or "adpcm_ima_wav" not in decoders:
        raise SystemExit("FFmpeg must support adpcm_ima_wav encoding and decoding")
    prepare_output_dir()
    version = subprocess.check_output([ffmpeg, "-version"], text=True).splitlines()[0]
    probe_version = subprocess.check_output([ffprobe, "-version"], text=True).splitlines()[0]
    manifest = {
        "generator": "tools/unity/voice_codec_oracle.py",
        "ffmpeg": version,
        "ffprobe": probe_version,
        "format": {
            "sample_rate_hz": RATE,
            "channels": 1,
            "pcm_endian": "little",
            "pcm_sample_format": "signed 16-bit",
            "codec": "WAVE_FORMAT_DVI_ADPCM / IMA-WAV (0x0011)",
            "block_align_bytes": BLOCK_SIZE,
            "samples_per_block": SAMPLES_PER_BLOCK,
            "blocks_per_fixture": BLOCK_COUNT,
        },
        "vectors": {},
    }
    for name, samples in signals():
        assert len(samples) == COUNT and all(-32768 <= s <= 32767 for s in samples)
        source = struct.pack("<" + "h" * COUNT, *samples)
        source_path = ROOT / f"{name}.source.s16le"
        wav_path = ROOT / f"{name}.ima.wav"
        decoded_path = ROOT / f"{name}.decoded.s16le"
        source_path.write_bytes(source)
        run(
            ffmpeg, "-y", "-hide_banner", "-loglevel", "error",
            "-f", "s16le", "-ar", str(RATE), "-ac", "1",
            "-i", source_path.name, "-map_metadata", "-1",
            "-c:a", "adpcm_ima_wav", "-block_size", str(BLOCK_SIZE),
            wav_path.name,
        )
        wav = wav_path.read_bytes()
        parts = chunks(wav)
        fmt = parts["fmt "]
        codec, channels, rate, byte_rate, align, bits = struct.unpack_from("<HHIIHH", fmt)
        fact_count = struct.unpack_from("<I", parts["fact"])[0]
        samples_per_block = struct.unpack_from("<H", fmt, 18)[0]
        if (codec, channels, rate, align, bits, samples_per_block) != (
            0x11, 1, RATE, BLOCK_SIZE, 4, SAMPLES_PER_BLOCK
        ):
            raise ValueError(f"Unexpected WAV fmt for {name}")
        data = parts["data"]
        if len(data) != BLOCK_SIZE * BLOCK_COUNT or fact_count != COUNT:
            raise ValueError(f"Unexpected WAV data/fact length for {name}")
        run(
            ffmpeg, "-y", "-hide_banner", "-loglevel", "error",
            "-i", wav_path.name, "-f", "s16le", "-acodec", "pcm_s16le",
            "-ar", str(RATE), "-ac", "1", decoded_path.name,
        )
        decoded = decoded_path.read_bytes()
        if len(decoded) != COUNT * 2:
            raise ValueError(f"Unexpected decoded sample count for {name}")
        blocks = []
        for index in range(BLOCK_COUNT):
            block = data[index * BLOCK_SIZE : (index + 1) * BLOCK_SIZE]
            block_path = ROOT / f"{name}.block{index}.bin"
            block_path.write_bytes(block)
            predictor, step_index, reserved = struct.unpack_from("<hBB", block)
            if step_index > 88 or reserved != 0:
                raise ValueError(f"Invalid IMA block header for {name}:{index}")
            blocks.append({
                "file": block_path.name,
                "bytes": len(block),
                "sha256": sha256(block),
                "header_predictor_s16": predictor,
                "header_step_index_u8": step_index,
                "header_reserved_u8": reserved,
            })
        manifest["vectors"][name] = {
            "source": {"file": source_path.name, "bytes": len(source), "samples": COUNT, "sha256": sha256(source)},
            "wav": {"file": wav_path.name, "bytes": len(wav), "sha256": sha256(wav), "fact_samples": fact_count, "byte_rate": byte_rate},
            "decoded": {"file": decoded_path.name, "bytes": len(decoded), "samples": len(decoded) // 2, "sha256": sha256(decoded)},
            "blocks": blocks,
        }
    (ROOT / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")


def verify_encoded(directory):
    directory = directory.resolve()
    allowed = (REPO_ROOT / "artifacts" / "voice-preflight").resolve()
    if directory != allowed and allowed not in directory.parents:
        raise SystemExit("Encoded output must stay under artifacts/voice-preflight")
    if not directory.is_dir() or any(path.is_symlink() for path in directory.iterdir()):
        raise SystemExit("Missing directory or symlinked artifact")
    blocks = (directory / "tone.blocks.bin").read_bytes()
    source = (directory / "tone.source.s16le").read_bytes()
    csharp = (directory / "tone.csharp.s16le").read_bytes()
    if not blocks or len(blocks) % 164:
        raise SystemExit("Expected nonempty 164-byte blocks")
    count = len(blocks) // 164 * 321
    if len(source) != count * 2 or len(csharp) != len(source):
        raise SystemExit("PCM count mismatch")
    for offset in range(0, len(blocks), 164):
        block = blocks[offset:offset + 164]
        if block[2] > 88 or block[3]:
            raise SystemExit("Invalid C# IMA header")
    fmt = struct.pack("<HHIIHHHH", 0x11, 1, RATE, RATE * 164 // 321, 164, 4, 2, 321)
    fact = struct.pack("<I", count)
    body = b"fmt " + struct.pack("<I", len(fmt)) + fmt
    body += b"fact" + struct.pack("<I", len(fact)) + fact
    body += b"data" + struct.pack("<I", len(blocks)) + blocks
    wav = b"RIFF" + struct.pack("<I", 4 + len(body)) + b"WAVE" + body
    (directory / "tone.ima.wav").write_bytes(wav)
    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        raise SystemExit("ffmpeg required")
    output = directory / "tone.ffmpeg.s16le"
    subprocess.run([ffmpeg, "-y", "-hide_banner", "-loglevel", "error", "-i",
                    str(directory / "tone.ima.wav"), "-f", "s16le", "-acodec", "pcm_s16le",
                    "-ar", str(RATE), "-ac", "1", str(output)], check=True)
    ffmpeg_pcm = output.read_bytes()
    if ffmpeg_pcm != csharp:
        raise SystemExit(f"FFmpeg/C# PCM differs: {sha256(ffmpeg_pcm)} != {sha256(csharp)}")
    actual = struct.unpack("<" + "h" * count, ffmpeg_pcm)
    expected = struct.unpack("<" + "h" * count, source)
    mse = sum((a - b) ** 2 for a, b in zip(actual, expected)) / count
    reference_power = sum(x * x for x in expected) / count
    nrmse = math.sqrt(mse / reference_power)
    tail = slice(321, None)
    actual_rms = math.sqrt(sum(x*x for x in actual[tail]) / (count - 321))
    expected_rms = math.sqrt(sum(x*x for x in expected[tail]) / (count - 321))
    ratio = actual_rms / expected_rms
    result = {"blocks": count // 321, "samples": count, "ffmpeg_pcm_sha256": sha256(ffmpeg_pcm),
              "csharp_pcm_sha256": sha256(csharp), "nrmse": nrmse, "rms_ratio_after_first_block": ratio}
    (directory / "result.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(result, indent=2))
    if nrmse > 0.08 or not 0.8 <= ratio <= 1.2:
        raise SystemExit("Codec tone quality outside plan threshold")


if __name__ == "__main__":
    main()
