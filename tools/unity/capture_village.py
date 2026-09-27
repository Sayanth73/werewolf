#!/usr/bin/env python3
"""Capture the actual rendered village (6/12 seats, four moments, four axes + ground)."""
import argparse
import json
from pathlib import Path
import re
import shutil
import subprocess
import time

ROOT = Path(__file__).resolve().parents[2]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--build-dir', type=Path, required=True)
    parser.add_argument('--output-dir', type=Path, required=True)
    parser.add_argument('--cloud-motion', action='store_true')
    parser.add_argument('--fire-motion', action='store_true')
    args = parser.parse_args()
    folder = args.build_dir.resolve()
    player = folder / 'WerewolfPhase01.app/Contents/MacOS/WerewolfPhase01'
    if not player.is_file():
        parser.error('Missing Mac Player')
    dest = args.output_dir.resolve()
    if not dest.is_relative_to(ROOT / 'artifacts'):
        parser.error('Evidence output must be under artifacts/')
    dest.mkdir(parents=True, exist_ok=True)
    log = dest / 'player.log'
    proc = subprocess.Popen([str(player), '-logFile', str(log), '-screen-fullscreen', '0',
                             '-screen-width', '1280', '-screen-height', '720',
                             '--qa-preview', '--qa-evidence', '--qa-village',
                             '--qa-build-id', folder.parent.name] + (['--qa-cloud-motion'] if args.cloud_motion else []) + (['--qa-fire-motion'] if args.fire_motion else []),
                            cwd=ROOT, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        source = None
        deadline = time.monotonic() + 180
        while time.monotonic() < deadline:
            if log.is_file():
                content = log.read_text(errors='replace')
                if any(marker in content for marker in ('NullReferenceException', 'InvalidOperationException', 'Shader error')):
                    raise RuntimeError('Player error: ' + str(log))
                match = re.search(r'PHASE01_VILLAGE_COMPLETE=(.+)', content)
                if match:
                    source = Path(match.group(1).strip())
                    break
            if proc.poll() is not None:
                raise RuntimeError('Player exited early: ' + str(log))
            time.sleep(.3)
        if source is None:
            raise RuntimeError('Timed out: ' + str(log))
        for count in (6, 12):
            for moment in ('jour', 'coucher-milieu', 'nuit', 'aube-milieu'):
                for axis in ('feu', 'oppose', 'ruelle', 'auberge', 'forge', 'sol'):
                    name = f'macos-{count}-{moment}-{axis}.png'
                    path = source / name
                    if not path.is_file() or path.stat().st_size < 10000:
                        raise RuntimeError('Missing actual render: ' + str(path))
                    shutil.copy2(path, dest / name)
            for transition in ('dawn', 'dusk'):
                for index in range(61):
                    path = source / f'{transition}-{count}-{index:03d}.png'
                    if not path.is_file() or path.stat().st_size < 10000:
                        raise RuntimeError('Missing transition frame: ' + str(path))
                subprocess.run(['/opt/homebrew/bin/ffmpeg', '-y', '-loglevel', 'error',
                                '-framerate', '12', '-i', str(source / f'{transition}-{count}-%03d.png'),
                                '-c:v', 'libx264', '-pix_fmt', 'yuv420p',
                                str(dest / f'{transition}-{count}.mp4')], check=True)
        if args.cloud_motion or args.fire_motion:
            prefix = 'fire' if args.fire_motion else 'cloud'
            last = 200 if args.fire_motion else 120
            for moment in ('Day', 'Night'):
                shutil.copy2(source / f'{prefix}-{moment}-times.csv', dest / f'{prefix}-{moment}-times.csv')
                for index in (0, last // 2, last):
                    shutil.copy2(source / f'{prefix}-{moment}-{index:03d}.png', dest / f'{prefix}-{moment}-{index:03d}.png')
                subprocess.run(['/opt/homebrew/bin/ffmpeg', '-y', '-loglevel', 'error',
                                '-framerate', '10', '-i', str(source / f'{prefix}-{moment}-%03d.png'),
                                '-c:v', 'libx264', '-pix_fmt', 'yuv420p',
                                str(dest / f'{prefix}-{moment}.mp4')], check=True)
        if args.fire_motion:
            for side in range(4):
                shutil.copy2(source / f'fire-side-{side}.png', dest / f'fire-side-{side}.png')
        shutil.copy2(source / 'runtime.json', dest / 'runtime.json')
        for name in ('settings-100.png', 'settings-150.png', 'village-overview.png'):
            shutil.copy2(source / name, dest / name)
        (dest / 'evidence.json').write_text(json.dumps({'sourceFrames': str(source),
            'build': str(folder), 'stills': 48, 'overview': 1, 'transitionVideos': 4,
            'method': 'Actual Mac Player; deterministic public lighting Tick; no image synthesis'}, indent=2))
        print(dest)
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
