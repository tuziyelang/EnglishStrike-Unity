#!/usr/bin/env bash
set -euo pipefail
: "${ES_UNITY_EDITOR:?Configure the already Hub-activated native Unity Editor}"
ES_CI_PROJECT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ES_CI_PROJECT"
mkdir -p raw-artifacts
# Use the actual licensed desktop user's OS account and display. No -serial,
# -manualLicenseFile, Docker license copying or machine identity manipulation.
# Do not add -quit: the Test Framework owns Editor shutdown after the run.
"$ES_UNITY_EDITOR" -batchmode -projectPath "$ES_CI_PROJECT" -runTests \
  -testPlatform EditMode -assemblyNames EnglishStrike.Wuhan.EditTests \
  -esWuhanSceneValidation -testResults "$ES_CI_PROJECT/raw-artifacts/editmode-results.xml" \
  -logFile "$ES_CI_PROJECT/raw-artifacts/editmode.log"
