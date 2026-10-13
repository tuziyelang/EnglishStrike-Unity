#!/usr/bin/env bash
set -euo pipefail
project_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
: "${UNITY_EDITOR:?Set UNITY_EDITOR to Unity 6000.3.22f1}"
mkdir -p "$project_root/Logs"
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$project_root" \
  -executeMethod EnglishStrike.Editor.ProjectBuilder.Generate -logFile "$project_root/Logs/generate.log"
for mode in EditMode PlayMode; do
  # Unity Test Framework controls shutdown; do not pass -quit here.
  "$UNITY_EDITOR" -batchmode -nographics -projectPath "$project_root" -runTests \
    -testPlatform "$mode" -testResults "$project_root/Logs/$mode-results.xml" \
    -logFile "$project_root/Logs/$mode-tests.log"
  python3 "$project_root/Tools/verify-test-results.py" "$project_root/Logs/$mode-results.xml"
done
