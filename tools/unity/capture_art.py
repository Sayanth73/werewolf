#!/usr/bin/env python3
"""Capture a real Mac Player frame from the close art-review viewpoint."""
import argparse
from pathlib import Path
import re
import subprocess
import time
import uuid

ROOT = Path(__file__).resolve().parents[2]


def main():
    p = argparse.ArgumentParser()
    p.add_argument('--build-dir', type=Path, required=True)
    p.add_argument('--view', choices=('seat', 'front', 'quarter', 'roundtrip', 'profile'), required=True)
    p.add_argument('--output', type=Path, required=True)
    p.add_argument('--count', type=int)
    p.add_argument('--yaw', type=float)
    p.add_argument('--pitch', type=float)
    a = p.parse_args()
    app = a.build_dir.resolve() / 'WerewolfPhase01.app/Contents/MacOS/WerewolfPhase01'
    if not app.is_file():
        p.error('Mac Player missing')
    a.output.parent.mkdir(parents=True, exist_ok=True)
    log = a.output.resolve().with_name(a.output.stem + '-' + uuid.uuid4().hex[:8] + '.log')
    command = [str(app), '-logFile', str(log), '-screen-width', '1280',
        '-screen-height', '720', '--qa-evidence', '--qa-build-id', a.build_dir.parent.name,
        ]
    if a.view != 'seat':
        command.append('--qa-art-' + a.view)
    for flag, value in (('--qa-count', a.count), ('--qa-yaw', a.yaw), ('--qa-pitch', a.pitch)):
        if value is not None:
            command.extend((flag, str(value)))
    proc = subprocess.Popen(command, cwd=ROOT, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        deadline = time.monotonic() + 90
        while time.monotonic() < deadline:
            if log.is_file():
                match = re.search(r'PHASE01_EVIDENCE_DIR=(.+)', log.read_text(errors='replace'))
                if match:
                    frame = Path(match.group(1).strip()) / 'frame.png'
                    if frame.is_file() and frame.stat().st_size > 10000:
                        a.output.write_bytes(frame.read_bytes())
                        print(a.output)
                        return
            if proc.poll() is not None:
                raise RuntimeError('Player ended before evidence; see ' + str(log))
            time.sleep(.5)
        raise RuntimeError('Timed out; see ' + str(log))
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
