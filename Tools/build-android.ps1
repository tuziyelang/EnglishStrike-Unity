$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
New-Item -ItemType Directory -Force "$projectRoot/Logs", "$projectRoot/Builds" | Out-Null
if (-not $env:UNITY_EDITOR -or -not (Test-Path $env:UNITY_EDITOR)) { throw 'Set UNITY_EDITOR to the Unity 6000.3.22f1 executable.' }
& $env:UNITY_EDITOR -batchmode -nographics -quit -projectPath $projectRoot -buildTarget Android -executeMethod EnglishStrike.Editor.ProjectBuilder.BuildAndroid -logFile "$projectRoot/Logs/build-android.log"
if ($LASTEXITCODE -ne 0) { throw "Unity failed with exit code $LASTEXITCODE; inspect Logs/build-android.log" }
$apkPath = if ($env:ES_APK_PATH) { $env:ES_APK_PATH } else { "$projectRoot/Builds/EnglishStrike-A.apk" }
if (-not (Test-Path $apkPath)) { throw 'No APK was produced.' }
Write-Output "APK produced: $apkPath. Validate signature and test on hardware before acceptance."
