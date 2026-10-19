#!/usr/bin/env bash
set -euo pipefail
# Run only in an isolated complete Git checkout. Existing PlayMode fixtures generate
# their CombatLab test assets. This script never calls an APK/Cloud build method.
if [[ $# -ne 1 ]]; then
  echo 'Usage: bash Tools/WuhanAudit/run-unity-validation.sh /absolute/path/to/Unity' >&2
  exit 2
fi
ES_UNITY_EDITOR="$1"
ES_AUDIT_REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ES_AUDIT_REPO_ROOT"
mkdir -p Logs
"$ES_UNITY_EDITOR" -batchmode -quit -projectPath "$ES_AUDIT_REPO_ROOT" \
  -executeMethod EnglishStrike.WuhanMap.Editor.WuhanValidation.CompileGate \
  -logFile "$ES_AUDIT_REPO_ROOT/Logs/wuhan-compile.log"
"$ES_UNITY_EDITOR" -batchmode -projectPath "$ES_AUDIT_REPO_ROOT" -runTests -testPlatform EditMode \
  -testResults "$ES_AUDIT_REPO_ROOT/Logs/wuhan-editmode.xml" -logFile "$ES_AUDIT_REPO_ROOT/Logs/wuhan-editmode.log"
"$ES_UNITY_EDITOR" -batchmode -projectPath "$ES_AUDIT_REPO_ROOT" -runTests -testPlatform PlayMode \
  -testResults "$ES_AUDIT_REPO_ROOT/Logs/wuhan-playmode.xml" -logFile "$ES_AUDIT_REPO_ROOT/Logs/wuhan-playmode.log"
"$ES_UNITY_EDITOR" -batchmode -quit -projectPath "$ES_AUDIT_REPO_ROOT" \
  -executeMethod EnglishStrike.WuhanMap.Editor.WuhanValidation.RunBatch \
  -logFile "$ES_AUDIT_REPO_ROOT/Logs/wuhan-scene.log"
echo 'Editor commands exited successfully. Review NUnit XML, Console logs and Logs/WuhanValidation.json; capture real Editor views separately.'
