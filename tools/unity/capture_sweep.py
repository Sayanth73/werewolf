#!/usr/bin/env python3
"""Record deterministic frames from the real Mac Player and encode a local QA sweep."""
import argparse
from pathlib import Path
import re
import shutil
import subprocess
import time
import uuid

ROOT = Path(__file__).resolve().parents[2]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--build-dir', type=Path, required=True)
    parser.add_argument('--count', type=int, default=6)
    parser.add_argument('--output-dir', type=Path, required=True)
    args = parser.parse_args()
    if args.count not in range(6, 13):
        parser.error('count must be 6..12')
    player = args.build_dir.resolve() / 'WerewolfPhase01.app/Contents/MacOS/WerewolfPhase01'
    if not player.is_file():
        parser.error('Mac Player missing')
    dest = args.output_dir.resolve()
    dest.mkdir(parents=True, exist_ok=True)
    log = dest / ('player-' + uuid.uuid4().hex[:8] + '.log')
    command = [str(player), '-logFile', str(log), '-screen-width', '1280', '-screen-height', '720',
               '--qa-evidence', '--qa-count', str(args.count), '--qa-sweep']
    proc = subprocess.Popen(command, cwd=ROOT, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        deadline = time.monotonic() + 120
        source = None
        while time.monotonic() < deadline:
            if log.is_file():
                content = log.read_text(errors='replace')
                match = re.search(r'PHASE01_SWEEP_COMPLETE=(.+)', content)
                if match:
                    source = Path(match.group(1).strip())
                    break
            if proc.poll() is not None:
                raise RuntimeError('Player exited early; inspect ' + str(log))
            time.sleep(.5)
        if source is None:
            raise RuntimeError('Timed out; inspect ' + str(log))
        for prefix, count in (('yaw', 37), ('pitch', 17), ('low', 37)):
            for index in range(count):
                frame = source / f'{prefix}-{index:03d}.png'
                deadline = time.monotonic() + 10
                while (not frame.is_file() or frame.stat().st_size < 10000) and time.monotonic() < deadline:
                    time.sleep(.2)
                if not frame.is_file() or frame.stat().st_size < 10000:
                    raise RuntimeError('Missing Player frame ' + str(frame))
                shutil.copy2(frame, dest / frame.name)
        for prefix in ('yaw', 'pitch', 'low'):
            title = {'yaw': 'camera-360', 'pitch': 'camera-vertical', 'low': 'camera-low-360'}[prefix]
            output = dest / (title + '.mp4')
            subprocess.run(['/opt/homebrew/bin/ffmpeg', '-y', '-loglevel', 'error', '-framerate', '12',
                            '-i', str(dest / (prefix + '-%03d.png')), '-c:v', 'libx264', '-pix_fmt', 'yuv420p',
                            str(output)], check=True)
            print(output)
    finally:
        if proc.poll() is None:
            proc.terminate()
            try:
                proc.wait(timeout=8)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()


if __name__ == '__main__':
    main()
