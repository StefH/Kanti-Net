#!/bin/sh
# Fetches the Kanti engine sources and licence files from GitHub.
# usage: update.sh [branch, tag or full commit hash]     default: the latest commit of the default branch
set -e
repo=https://github.com/kantiai/kanti-tts
ref=${1:-HEAD}
dest=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT

git init -q "$tmp"
git -C "$tmp" fetch -q --depth 1 "$repo" "$ref"
git -C "$tmp" checkout -q FETCH_HEAD

# Check everything first, so that a changed repository layout does not leave a half updated folder.
for f in engine/kt.c engine/kt.h engine/g2p.c engine/g2p.h LICENSE NOTICE CMUDICT-LICENSE; do
	if [ ! -f "$tmp/$f" ]; then
		echo "error : $f was not found in $repo" >&2
		exit 1
	fi
done

# Not needed for this Linux build: a table generator with its own main, and code for ESP32 chips.
rm -f "$tmp/engine/kt_tables.c" "$tmp/engine/kt_dual_freertos.c" "$tmp/engine/kt_p4.inc"

# Remove the old sources, so that files which were dropped upstream do not stay behind.
mkdir -p "$dest/engine"
rm -f "$dest"/engine/*.c "$dest"/engine/*.h "$dest"/engine/*.inc

cp "$tmp"/engine/*.c "$tmp"/engine/*.h "$tmp"/engine/*.inc "$dest/engine/"
cp "$tmp/LICENSE" "$tmp/NOTICE" "$tmp/CMUDICT-LICENSE" "$dest/"
git -C "$tmp" rev-parse HEAD > "$dest/COMMIT"

echo "Updated to $repo commit $(cat "$dest/COMMIT")"
