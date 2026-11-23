#!/usr/bin/env bash
set -euo pipefail
project_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mkdir -p "$project_root/Logs" "$project_root/Builds"
if [[ -z "${UNITY_EDITOR:-}" || ! -x "$UNITY_EDITOR" ]]; then
  echo 'BLOCKED: set UNITY_EDITOR to an installed Unity 6000.3.22f1 editor executable.' >&2
  exit 20
fi
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$project_root" \
  -buildTarget Android -executeMethod EnglishStrike.Editor.ProjectBuilder.BuildAndroid \
  -logFile "$project_root/Logs/build-android.log"
apk_path="${ES_APK_PATH:-$project_root/Builds/EnglishStrike-A.apk}"
if [[ ! -s "$apk_path" ]]; then echo 'FAILED: no APK was produced; inspect the real editor log.' >&2; exit 21; fi
python3 "$project_root/Tools/verify-apk.py" "$apk_path"
