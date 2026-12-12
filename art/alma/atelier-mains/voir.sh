#!/bin/bash
set -euo pipefail
mkdir -p sources
blender -b -t 2 --python-exit-code 1 -P studio.py -- "$@" >"/tmp/rendu-$3.log" 2>&1 || { tail -n 12 "/tmp/rendu-$3.log";exit 1; }
shift 2
root=$(mktemp -d)
trap 'rm -rf "$root"' EXIT
for arg in "$@"; do
 for f in renders/"$arg"-*-raw.png;do
  magick "$f" -alpha off -endian LSB -depth 32 "$root/in.pfm"
  "${OIDN:-/tmp/oidn-2.3.3.x86_64.linux/bin/oidnDenoise}" -d cpu --threads 2 --ldr "$root/in.pfm" --srgb -o "$root/out.pfm" >/dev/null
  magick "$root/out.pfm" -unsharp 0x1+.45+.02 -strip -depth 8 -quality 94 "${f%-raw.png}.jpg"
 done
done
