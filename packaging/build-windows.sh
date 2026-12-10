#!/bin/sh
# Builds the Windows release files into OUTDIR (default dist):
#   thermalpeek-VERSION-windows-x64.zip, thermalpeek-VERSION-windows-arm64.zip
# each with a self-contained single-file ThermalPeek.exe (no .NET runtime needed) and its README.
#   sh packaging/build-windows.sh VERSION [OUTDIR]
# Run it on Windows (Git Bash): only there does the SDK put the manifest and version info into the exe.
# The exe's version comes from metadata.json; VERSION only names the files. Warnings are errors.
set -eu
VERSION=${1:?version}
OUT=${2:-dist}
cd "$(dirname "$0")/.."
mkdir -p "$OUT"
OUT=$(cd "$OUT" && pwd)

for rid in win-x64 win-arm64; do
  stage=build/windows/$rid
  rm -rf "$stage"
  dotnet publish windows/ThermalPeek -c Release -r "$rid" --self-contained \
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
    -p:EnableCompressionInSingleFile=true -p:DebugType=none \
    -p:TreatWarningsAsErrors=true -o "$stage"
  cp windows/README.md "$stage/README.md"
  zipfile="$OUT/thermalpeek-$VERSION-windows-${rid#win-}.zip"
  rm -f "$zipfile"
  # zip on Linux, 7-Zip on the GitHub Windows runners (Git Bash has no zip)
  if command -v zip >/dev/null 2>&1; then
    (cd "$stage" && zip -q -X "$zipfile" ThermalPeek.exe README.md)
  else
    (cd "$stage" && 7z a -tzip -bd "$zipfile" ThermalPeek.exe README.md >/dev/null)
  fi
done
ls -l "$OUT"
