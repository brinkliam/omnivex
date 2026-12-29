#!/bin/bash
# Waits until no Unity Editor runs on this machine, then opens the photo session (LookCheck).
# Starts Unity.exe directly: "unity run" adds -quit, which closed the session as soon as it was ready.
cd /c/Users/brink/Documents/Games/omnivex || exit 1
LOG=${1:-look3}
# one light process that sleeps between looks (starting a new shell every few seconds costs a small computer a lot)
powershell.exe -NoProfile -Command "while (Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { \$_.Path -like '*Editor\\Unity.exe' }) { Start-Sleep -Seconds 10 }"
echo "free at $(date +%T)"
rm -f Temp/UnityLockfile Logs/look/ready.txt
"/c/Program Files/Unity/Hub/Editor/6000.6.9f1/Editor/Unity.exe" -batchmode -projectPath "$(pwd -W)" -logFile "Logs/$LOG.log" --burst-disable-compilation -executeMethod OMX.EditorTools.LookCheck.Serve
