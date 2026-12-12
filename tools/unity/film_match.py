#!/usr/bin/env python3
"""Record an opt-in automated full match from a real Mac Player, then encode it."""
import argparse
import csv
import json
from pathlib import Path
import subprocess
import time

ROOT = Path(__file__).resolve().parents[2]


def encode(folder):
    rows = list(csv.DictReader((folder / 'frames.csv').open()))
    if len(rows) < 30:
        raise RuntimeError('Too few captured frames')
    timeline = []
    times = [float(row['time']) for row in rows]
    for i, row in enumerate(rows):
        image = folder / 'frames' / f"frame-{int(row['frame']):06d}.jpg"
        if not image.is_file():
            raise RuntimeError(f'Missing frame {image}')
        # Relative generated paths contain no user input or quotes.
        timeline.append(f"file 'frames/{image.name}'")
        delta = times[i + 1] - times[i] if i + 1 < len(times) else 1 / 15
        if delta <= 0 or delta > 5:
            raise RuntimeError(f'Invalid capture interval {delta}')
        timeline.append(f'duration {delta:.6f}')
    timeline.append(timeline[-2])
    (folder / 'frames.ffconcat').write_text('ffconcat version 1.0\n' + '\n'.join(timeline) + '\n')
    video = folder / 'partie-complete.mp4'
    subprocess.run(['/opt/homebrew/bin/ffmpeg', '-y', '-hide_banner', '-loglevel', 'error',
                    '-safe', '0', '-f', 'concat', '-i', str(folder / 'frames.ffconcat'),
                    '-vf', 'fps=15', '-c:v', 'libx264', '-crf', '20', '-pix_fmt', 'yuv420p',
                    '-movflags', '+faststart', str(video)], check=True)
    summary = {'frames': len(rows), 'durationSeconds': times[-1] - times[0],
               'maxFrameGapSeconds': max(b-a for a,b in zip(times,times[1:])),
               'source': 'Actual Unity Player framebuffer; automated TLS participants; accelerated QA phase clock',
               'audio': 'No audio recorded', 'video': str(video)}
    (folder / 'video.json').write_text(json.dumps(summary, indent=2) + '\n')
    print(json.dumps(summary, indent=2), flush=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--build-dir', type=Path)
    parser.add_argument('--output-dir', type=Path, required=True)
    parser.add_argument('--role', choices=('seer', 'wolf', 'witch'), default='seer')
    parser.add_argument('--encode-only', action='store_true')
    args = parser.parse_args()
    folder = args.output_dir.resolve()
    if not folder.is_relative_to(ROOT / 'artifacts'):
        parser.error('Output must be under repository artifacts/')
    folder.mkdir(parents=True, exist_ok=True)
    if not args.encode_only:
        if not args.build_dir:
            parser.error('--build-dir required')
        player = args.build_dir.resolve() / 'WerewolfPhase01.app/Contents/MacOS/WerewolfPhase01'
        if not player.is_file():
            parser.error('Mac Player missing')
        if (folder / 'frames.csv').exists():
            parser.error('Use a fresh output directory for each recording')
        command = [str(player), '-logFile', str(folder / 'player.log'), '-screen-fullscreen', '0',
                   '-screen-width', '1280', '-screen-height', '720', '--qa-game',
                   '--qa-match-movie', '--qa-movie-dir', str(folder), '--qa-movie-role', args.role]
        process = subprocess.Popen(command, cwd=ROOT, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        try:
            started = time.monotonic()
            while process.poll() is None:
                if time.monotonic() - started > 300:
                    raise TimeoutError('Match movie exceeded 300 seconds')
                time.sleep(.5)
            report = json.loads((folder / 'result.json').read_text())
            if process.returncode != 0 or report.get('state') != 'Passed':
                raise RuntimeError(f'Match did not complete: {report}')
            (folder / 'build.json').write_text(json.dumps({'buildDirectory': str(args.build_dir.resolve()),
                'manifest': json.loads((args.build_dir.resolve() / 'manifest.json').read_text())}, indent=2))
        finally:
            if process.poll() is None:
                process.terminate()
                try:
                    process.wait(timeout=8)
                except subprocess.TimeoutExpired:
                    process.kill()
                    process.wait()
    encode(folder)


if __name__ == '__main__':
    main()
