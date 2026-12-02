#!/bin/sh
# Builds the release files into OUTDIR (default dist):
#   thermalpeek-VERSION.plasmoid    for "Install from file" / kpackagetool6
#   .deb, .rpm and Arch package     (nfpm, packaging/nfpm.yaml)
#   sh packaging/build-packages.sh VERSION [OUTDIR]
# OUTDIR is relative to the repo root (the Docker nfpm sees only the repo).
# Runs nfpm if installed, otherwise its Docker image.
set -eu
VERSION=${1:?version}
OUT=${2:-dist}
cd "$(dirname "$0")/.."

rm -rf build/pkgroot
mkdir -p build/pkgroot/plasmoid "$OUT"
cp metadata.json build/pkgroot/plasmoid/
cp -r contents build/pkgroot/plasmoid/
cp docs/logo.svg build/pkgroot/org.kde.thermalpeek.svg

plasmoid="$PWD/$OUT/thermalpeek-$VERSION.plasmoid"
rm -f "$plasmoid"
(cd build/pkgroot/plasmoid && zip -qr -X "$plasmoid" metadata.json contents)

export VERSION
for p in deb rpm archlinux; do
  if command -v nfpm >/dev/null 2>&1; then
    nfpm package -f packaging/nfpm.yaml -p "$p" -t "$OUT"
  else
    docker run --rm -u "$(id -u):$(id -g)" -e VERSION -v "$PWD:/w" -w /w \
      goreleaser/nfpm:v2.41.0 package -f packaging/nfpm.yaml -p "$p" -t "$OUT"
  fi
done
ls -l "$OUT"
