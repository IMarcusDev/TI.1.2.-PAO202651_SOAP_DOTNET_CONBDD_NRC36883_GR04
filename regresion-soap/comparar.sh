#!/usr/bin/env bash
# Compares a capture against the reference responses in base/.
# Usage: ./comparar.sh <capture dir>   (exit code 0 = identical)
set -uo pipefail

AQUI="$(cd "$(dirname "$0")" && pwd)"
ACTUAL="${1:?capture directory, for example actual}"

if diff -r "$AQUI/base" "$ACTUAL" > /dev/null; then
  echo "OK: $(ls "$AQUI/base"/*.xml | wc -l) respuestas idénticas a base/"
  exit 0
fi

echo "DIFERENCIAS:"
diff -r "$AQUI/base" "$ACTUAL"
exit 1
