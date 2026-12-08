#!/usr/bin/env bash
# Runs Unity tests in batch mode on macOS or Windows (Git Bash). Close the Unity Editor first.
#   tools/run-tests.sh [filter]            EditMode
#   PLATFORM=PlayMode tools/run-tests.sh   PlayMode (also StandaloneOSX / StandaloneWindows64 for the player GC gate)
#   UNITY=/path/to/Unity tools/run-tests.sh  override the editor (default: the project's version under Unity Hub)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="$(sed -n 's/^m_EditorVersion: *//p' "$ROOT/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"

case "$(uname -s)" in
  MINGW*|MSYS*|CYGWIN*)
    ROOT="$(cd "$ROOT" && pwd -W)" # D:/... — Unity.exe does not understand /d/...
    DEFAULT_UNITY="C:/Program Files/Unity/Hub/Editor/$VERSION/Editor/Unity.exe" ;;
  Darwin*)
    DEFAULT_UNITY="/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity" ;;
  *)
    DEFAULT_UNITY="$HOME/Unity/Hub/Editor/$VERSION/Editor/Unity" ;;
esac
UNITY="${UNITY:-$DEFAULT_UNITY}"
if [[ ! -x "$UNITY" ]]; then
  echo "Unity $VERSION not found at: $UNITY" >&2
  echo "Install it with Unity Hub, or set UNITY=/path/to/Unity." >&2
  exit 2
fi

PLATFORM="${PLATFORM:-EditMode}"
mkdir -p "$ROOT/TestResults"
RESULTS="$ROOT/TestResults/$PLATFORM.xml"
LOG="$ROOT/TestResults/$PLATFORM.log"
rm -f "$RESULTS"
ARGS=(-batchmode -projectPath "$ROOT" -runTests -testPlatform "$PLATFORM" -testResults "$RESULTS" -logFile "$LOG")
[[ $# -gt 0 ]] && ARGS+=(-testFilter "$1")
set +e; "$UNITY" "${ARGS[@]}"; CODE=$?; set -e
if [[ -f "$RESULTS" ]]; then
  grep -o '<test-run[^>]*>' "$RESULTS" | grep -oE '(total|passed|failed)="[0-9]+"' | tr '\n' ' '; echo
  grep -B1 -A4 'result="Failed"' "$RESULTS" | grep -E '<test-case|<message' | head -40 || true
else
  echo "NO RESULTS (compile error?) — log: $LOG"
  [[ -f "$LOG" ]] && { grep -E 'error CS|Scripts have compiler errors' "$LOG" | sort -u | head -30 || true; }
fi
exit $CODE
