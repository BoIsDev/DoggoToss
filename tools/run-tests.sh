#!/usr/bin/env bash
set -euo pipefail
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.0.71f1/Unity.app/Contents/MacOS/Unity}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
mkdir -p "$ROOT/TestResults"
rm -f "$ROOT/TestResults/${PLATFORM:-EditMode}.xml"
ARGS=(-batchmode -projectPath "$ROOT" -runTests -testPlatform "${PLATFORM:-EditMode}"
      -testResults "$ROOT/TestResults/${PLATFORM:-EditMode}.xml" -logFile "$ROOT/TestResults/${PLATFORM:-EditMode}.log")
[[ $# -gt 0 ]] && ARGS+=(-testFilter "$1")
set +e; "$UNITY" "${ARGS[@]}"; CODE=$?; set -e
if [[ -f "$ROOT/TestResults/${PLATFORM:-EditMode}.xml" ]]; then
  grep -o '<test-run[^>]*>' "$ROOT/TestResults/${PLATFORM:-EditMode}.xml" | grep -oE '(total|passed|failed)="[0-9]+"' | tr '\n' ' '; echo
  grep -B1 -A4 'result="Failed"' "$ROOT/TestResults/${PLATFORM:-EditMode}.xml" | grep -E '<test-case|<message' | head -40 || true
else
  echo "NO RESULTS (compile error?)"; grep -E 'error CS|Scripts have compiler errors' "$ROOT/TestResults/${PLATFORM:-EditMode}.log" | sort -u | head -30
fi
exit $CODE
