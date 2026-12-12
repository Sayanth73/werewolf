#!/usr/bin/env python3
"""Record the opt-in character art preview directly from a built Mac Player."""
import argparse
from pathlib import Path
import subprocess
import time

ROOT = Path(__file__).resolve().parents[2]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--build-dir', type=Path, required=True)
    parser.add_argument('--output-dir', type=Path, required=True)
    parser.add_argument('--speech-pcm', type=Path, required=True)
    parser.add_argument('--speech-audio', type=Path, required=True)
    parser.add_argument('--mouth', action='store_true')
    parser.add_argument('--wolf', action='store_true')
    args = parser.parse_args()
    if args.speech_pcm.stat().st_size < 32000:
        parser.error("Speech PCM must contain at least one second of 16 kHz mono audio")
    output = args.output_dir.resolve()
    if not output.is_relative_to(ROOT/'artifacts'):
        parser.error('Output must be under artifacts/')
    output.mkdir(parents=True, exist_ok=True)
    frames = output/'frames'
    if frames.exists(): parser.error('Use a fresh directory')
    frames.mkdir()
    player = args.build_dir.resolve()/'WerewolfPhase01.app/Contents/MacOS/WerewolfPhase01'
    log = output/'player.log'
    proc = subprocess.Popen([str(player), '-logFile', str(log), '-screen-fullscreen', '0',
        '-screen-width', '1280', '-screen-height', '720', '--qa-preview', '--qa-social',
        '--qa-motion-dir', str(frames), '--qa-speech-pcm', str(args.speech_pcm.resolve())] + (['--qa-mouth'] if args.mouth else []) + (['--qa-wolf'] if args.wolf else []), cwd=ROOT, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        deadline = time.monotonic()+240
        while time.monotonic() < deadline:
            text = log.read_text(errors='replace') if log.exists() else ''
            if 'SOCIAL_MOVIE_COMPLETE=' in text: break
            if 'Exception:' in text or proc.poll() is not None: raise RuntimeError('Player failed: '+str(log))
            time.sleep(.5)
        else: raise TimeoutError(str(log))
        subprocess.run(['/opt/homebrew/bin/ffmpeg', '-y', '-loglevel', 'error', '-framerate', '24',
            '-i', str(frames/'frame-%04d.png'), '-i', str(args.speech_audio.resolve()), '-filter_complex', ('[1:a]adelay=8000|8000,apad[a]' if args.mouth else '[1:a]adelay=1000|1000,apad[a]'), '-map', '0:v', '-map', '[a]', '-t', '24', '-c:a', 'aac', '-c:v', 'libx264', '-crf', '19', '-pix_fmt', 'yuv420p',
            '-movflags', '+faststart', str(output/'personnage-parole-gestes.mp4')], check=True, timeout=180)
        print(output/'personnage-parole-gestes.mp4')
    finally:
        proc.terminate()
        try: proc.wait(timeout=8)
        except subprocess.TimeoutExpired: proc.kill(); proc.wait()


if __name__ == '__main__': main()
