#!/bin/bash
set -euo pipefail
mkdir -p essais export
blender -b -t 2 --python-exit-code 1 -P studio.py -- "$@" >"/tmp/rendu-$3.log" 2>&1 || { tail -n 12 "/tmp/rendu-$3.log";exit 1; }
nom="$3";shift 3
root=$(mktemp -d)
trap 'rm -rf "$root"' EXIT
for arg in "$@"; do
 for f in essais/"$nom-$arg"-raw.png;do
  magick "$f" -alpha off -endian LSB -depth 32 "$root/in.pfm"
  "${OIDN:-oidnDenoise}" -d cpu --threads 2 --ldr "$root/in.pfm" --srgb -o "$root/out.pfm" >/dev/null
  magick "$root/out.pfm" -unsharp 0x1+.45+.02 -strip -depth 8 -quality 94 "${f%-raw.png}.jpg"
 done
done
