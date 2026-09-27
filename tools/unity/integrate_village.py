#!/usr/bin/env python3
"""Import the original village into the existing scene without rebuilding the game."""
import fcntl
import subprocess
from pathlib import Path
from build import EDITOR, ROOT, PROJECT


def main():
    log = ROOT / 'artifacts/art/village-unity-import.log'
    log.parent.mkdir(parents=True, exist_ok=True)
    lock = ROOT / 'artifacts/tests/.unity-project.lock'
    lock.parent.mkdir(parents=True, exist_ok=True)
    with lock.open('w') as handle:
        fcntl.flock(handle, fcntl.LOCK_EX)
        result = subprocess.run([str(EDITOR), '-batchmode', '-nographics', '-quit',
            '-projectPath', str(PROJECT), '-logFile', str(log),
            '-executeMethod', 'Werewolf.Phase01.Editor.Phase01VillageIntegration.Integrate'], timeout=300)
    text = log.read_text(errors='replace')
    if result.returncode or 'PHASE01_VILLAGE_INTEGRATED' not in text or 'error CS' in text:
        raise SystemExit('Village import failed: ' + str(log))
    print('Village imported: ' + str(log))


if __name__ == '__main__':
    main()
