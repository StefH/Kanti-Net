#!/bin/sh
# usage: build.sh <linux-x64|linux-arm64> <output folder|--check>
set -e
rid=$1
out=$2
case $rid in
	linux-x64) prefix=x86_64-linux-gnu; pattern='^x86_64.*-linux-gnu' ;;
	linux-arm64) prefix=aarch64-linux-gnu; pattern='^aarch64.*-linux-gnu' ;;
	*) echo "error : Unsupported Linux RID: $rid" >&2; exit 1 ;;
esac

compiler=
for candidate in gcc "$prefix-gcc"; do
	if command -v "$candidate" >/dev/null 2>&1 && "$candidate" -dumpmachine | grep -q "$pattern"; then
		compiler=$candidate
		break
	fi
done
if [ -z "$compiler" ]; then
	echo "error : No glibc GCC compiler found for $rid." >&2
	exit 1
fi
[ "$out" = --check ] && exit 0

# A Windows path, when started from Windows through WSL.
case $out in [A-Za-z]:*) out=$(wslpath -u "$out") ;; esac
src=$(CDPATH= cd -- "$(dirname -- "$0")/../native/engine" && pwd)
mkdir -p "$out"
"$compiler" -shared -fPIC -O3 -std=c99 -ffp-contract=off -w -I"$src" '-DKT_WEIGHTS="kt_weights.h"' \
	"$src/kt.c" "$src/g2p.c" "$src/../kanti_version.c" -o "$out/libkanti.so" -lm
