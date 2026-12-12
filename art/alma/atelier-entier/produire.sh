#!/usr/bin/env bash
set -euo pipefail
mkdir -p brut essais export
python construire.py .37 1 jeu jeuvote
python verifier.py jeu jeuvote | tee essais/mesures.txt
for arg in jeu jeuvote; do
    blender -b -t 2 --python-exit-code 1 -P studio.py -- 744 18 "$arg" export-tout >"essais/$arg.log" 2>&1 || { tail -n 30 "essais/$arg.log";exit 1; }
done
node controles.cjs export/Debout.glb export/Assise.glb |tee essais/gltf.txt
