#!/usr/bin/env bash
set -euo pipefail
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.0.71f1/Unity.app/Contents/MacOS/Unity}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
mkdir -p "$ROOT/TestResults"
rm -f "$ROOT/TestResults/editmode.xml"
ARGS=(-batchmode -projectPath "$ROOT" -runTests -testPlatform EditMode
      -testResults "$ROOT/TestResults/editmode.xml" -logFile "$ROOT/TestResults/editmode.log")
[[ $# -gt 0 ]] && ARGS+=(-testFilter "$1")
set +e; "$UNITY" "${ARGS[@]}"; CODE=$?; set -e
if [[ -f "$ROOT/TestResults/editmode.xml" ]]; then
  grep -o '<test-run[^>]*>' "$ROOT/TestResults/editmode.xml" | grep -oE '(total|passed|failed)="[0-9]+"' | tr '\n' ' '; echo
  grep -B1 -A4 'result="Failed"' "$ROOT/TestResults/editmode.xml" | grep -E '<test-case|<message' | head -40 || true
else
  echo "NO RESULTS (compile error?)"; grep -E 'error CS|Scripts have compiler errors' "$ROOT/TestResults/editmode.log" | sort -u | head -30
fi
exit $CODE
