#!/bin/sh
# Builds libkanti.so (x64) with gcc.  usage: build.sh <output folder>
set -e
out=$1
# A Windows path, when started from Windows through WSL.
case $out in [A-Za-z]:*) out=$(wslpath -u "$out") ;; esac
src=$(CDPATH= cd -- "$(dirname -- "$0")/../native/engine" && pwd)

if [ "$(uname -m)" != x86_64 ]; then
	echo "error : Kanti.Native.Linux can only be built on x86_64." >&2
	exit 1
fi

mkdir -p "$out"
gcc -shared -fPIC -O3 -std=c99 -ffp-contract=off -w -I"$src" '-DKT_WEIGHTS="kt_weights.h"' \
	"$src/kt.c" "$src/g2p.c" "$src/../kanti_version.c" -o "$out/libkanti.so" -lm
