#!/usr/bin/env bash
# Copy the web repo's handoff/ package into Assets/SurfRun/Handoff and verify it.
# Same behaviour as tools/sync-handoff.mjs, for machines without Node.
#
#   tools/sync-handoff.sh [SRC]           copy SRC (default ../surf.run.web/handoff), then verify
#   tools/sync-handoff.sh --check [DIR]   verify DIR (default Assets/SurfRun/Handoff) without copying
#   --dest DIR                            copy into / check DIR instead of Assets/SurfRun/Handoff
#
# Verification: every file in MANIFEST.json must exist with a matching hash (first 16 hex chars
# of SHA-256 over the file bytes); files not in the manifest (except MANIFEST.json and Unity
# .meta files) are an error. Exit 0 = OK, 1 = verification failed, 2 = usage / IO error.
# Needs: bash, find, sed, sha256sum or shasum.
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
default_dest="$repo_root/Assets/SurfRun/Handoff"
default_src="$repo_root/../surf.run.web/handoff"

usage() {
  [ -n "${1:-}" ] && echo "sync-handoff: $1" >&2
  echo "usage: tools/sync-handoff.sh [--check] [--dest DIR] [SRC|DIR]" >&2
  exit 2
}

check=0
dest=""
positional=()
while [ $# -gt 0 ]; do
  case "$1" in
    --check) check=1 ;;
    --dest) [ $# -ge 2 ] || usage "--dest needs a directory"; dest="$2"; shift ;;
    -h|--help) usage ;;
    -*) usage "unknown option $1" ;;
    *) positional+=("$1") ;;
  esac
  shift
done
[ ${#positional[@]} -le 1 ] || usage "too many arguments"

if command -v sha256sum >/dev/null 2>&1; then
  sha16() { sha256sum "$1" | cut -c1-16; }
elif command -v shasum >/dev/null 2>&1; then
  sha16() { shasum -a 256 "$1" | cut -c1-16; }
else
  echo "sync-handoff: need sha256sum or shasum" >&2; exit 2
fi

# Print "path<TAB>hash" for each entry of the "files" object in MANIFEST.json.
# The generator writes one "path": "hash" pair per line (JSON.stringify with indent).
manifest_entries() {
  sed -n '/"files"[[:space:]]*:/,/}/p' "$1" \
    | sed -n 's/^[[:space:]]*"\([^"]*\)"[[:space:]]*:[[:space:]]*"\([0-9a-f]\{16\}\)".*$/\1\t\2/p'
}

# verify DIR LABEL -> prints result, returns 0 if OK, 1 otherwise.
verify() {
  local dir="$1" label="$2" problems=() rel want got n=0
  if [ ! -d "$dir" ]; then echo "$label: $dir is not a directory" >&2; return 1; fi
  if [ ! -f "$dir/MANIFEST.json" ]; then echo "$label: $dir/MANIFEST.json missing" >&2; return 1; fi
  local entries
  entries="$(manifest_entries "$dir/MANIFEST.json")"
  if [ -z "$entries" ]; then echo "$label: no file entries in $dir/MANIFEST.json" >&2; return 1; fi
  declare -A listed=()
  while IFS=$'\t' read -r rel want; do
    listed["$rel"]=1
    n=$((n + 1))
    if [ ! -f "$dir/$rel" ]; then problems+=("missing   $rel"); continue; fi
    got="$(sha16 "$dir/$rel")"
    [ "$got" = "$want" ] || problems+=("mismatch  $rel  manifest $want  file $got")
  done <<< "$entries"
  while IFS= read -r rel; do
    rel="${rel#./}"
    case "$rel" in MANIFEST.json|*.meta) continue ;; esac
    [ -n "${listed[$rel]:-}" ] || problems+=("unlisted  $rel")
  done < <(cd "$dir" && find . -type f | LC_ALL=C sort)
  if [ ${#problems[@]} -eq 0 ]; then
    echo "$label: OK, $n files match MANIFEST.json"
    return 0
  fi
  echo "$label: FAILED, ${#problems[@]} problem(s)" >&2
  printf '  %s\n' "${problems[@]}" >&2
  return 1
}

abspath() { (cd "$1" 2>/dev/null && pwd) || { echo "sync-handoff: no such directory: $1" >&2; exit 2; }; }

if [ $check -eq 1 ]; then
  dir="$(abspath "${dest:-${positional[0]:-$default_dest}}")"
  verify "$dir" "check $dir" || exit 1
  exit 0
fi

src="$(abspath "${positional[0]:-$default_src}")"
out="${dest:-$default_dest}"
mkdir -p "$out"
out="$(abspath "$out")"
[ "$src" != "$out" ] || usage "source and destination are the same folder"
verify "$src" "source $src" || exit 1

removed=0
# Remove stale files; keep Unity .meta files so asset GUIDs stay stable.
while IFS= read -r rel; do
  rel="${rel#./}"
  case "$rel" in *.meta) continue ;; esac
  [ -f "$src/$rel" ] || { rm -f "$out/$rel"; removed=$((removed + 1)); }
done < <(cd "$out" && find . -type f)
copied=0
while IFS= read -r rel; do
  rel="${rel#./}"
  case "$rel" in *.meta) continue ;; esac
  mkdir -p "$out/$(dirname "$rel")"
  cp "$src/$rel" "$out/$rel"
  copied=$((copied + 1))
done < <(cd "$src" && find . -type f)
drop_orphan_meta() {
  while IFS= read -r rel; do
    rel="${rel#./}"
    [ -e "$out/${rel%.meta}" ] || { rm -f "$out/$rel"; removed=$((removed + 1)); }
  done < <(cd "$out" && find . -type f -name '*.meta')
}
drop_orphan_meta
find "$out" -mindepth 1 -type d -empty -delete
drop_orphan_meta  # .meta of folders pruned just above
echo "copied $copied file(s) from $src to $out, removed $removed stale file(s)"

verify "$out" "dest $out" || exit 1
