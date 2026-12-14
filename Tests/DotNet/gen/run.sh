#!/usr/bin/env bash
# Regenerates Tests/DotNet/Fixtures from the web reference implementation.
# Expects the web repo checked out next to this one (../surf.run.web) with its
# node_modules installed. Usage: Tests/DotNet/gen/run.sh [script.ts] [args...]
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
web="${SURF_WEB:-$here/../../../../surf.run.web}"
script="${1:-fixtures.ts}"; shift || true
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
"$web/node_modules/.bin/rolldown" "$here/$script" --format esm --platform node -o "$tmp/out.mjs" >/dev/null
if [ "$script" = "fixtures.ts" ] && [ $# -eq 0 ]; then set -- "$here/../Fixtures"; fi
node "$tmp/out.mjs" "$@"
