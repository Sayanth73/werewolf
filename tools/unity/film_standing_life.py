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
    args = parser.parse_args()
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
        '-screen-width', '1280', '-screen-height', '720', '--qa-preview', '--qa-standing-life',
        '--qa-motion-dir', str(frames)], cwd=ROOT, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        deadline = time.monotonic()+240
        while time.monotonic() < deadline:
            text = log.read_text(errors='replace') if log.exists() else ''
            if 'STANDING_LIFE_MOVIE_COMPLETE=' in text: break
            if 'Exception:' in text or proc.poll() is not None: raise RuntimeError('Player failed: '+str(log))
            time.sleep(.5)
        else: raise TimeoutError(str(log))
        subprocess.run(['/opt/homebrew/bin/ffmpeg', '-y', '-loglevel', 'error', '-framerate', '24',
            '-i', str(frames/'frame-%04d.png'), '-c:v', 'libx264', '-crf', '19', '-pix_fmt', 'yuv420p',
            '-movflags', '+faststart', str(output/'personnage-debout.mp4')], check=True)
        print(output/'personnage-debout.mp4')
    finally:
        proc.terminate()
        try: proc.wait(timeout=8)
        except subprocess.TimeoutExpired: proc.kill(); proc.wait()


if __name__ == '__main__': main()
