#!/bin/sh
# Builds gremlin-attack.d64 from the .fs sources.
# Needs petcat and c1541, which come with the VICE emulator.
set -e
cd "$(dirname "$0")"
DISK=gremlin-attack.d64
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT

set -- gremlin ga-hw ga-gfx ga-game "$@"
c1541 -format "gremlin attack,ga" d64 "$DISK" >/dev/null
for name in "$@"; do
  # petcat converts ASCII text to PETSCII. The two "aa" bytes stand in
  # for the load address that durexForth skips when it reads the file.
  printf aa | cat - "$name.fs" | petcat -text -w2 -o "$TMP/$name" -
  c1541 -attach "$DISK" -write "$TMP/$name" "$name" >/dev/null
done
c1541 -attach "$DISK" -list
