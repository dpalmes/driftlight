#!/usr/bin/env bash
# Runs the edit-mode tests headlessly. Results: Logs/test-results.xml
set -euo pipefail
cd "$(dirname "$0")"
UNITY=${UNITY:-$(ls -d /Applications/Unity/Hub/Editor/*/Unity.app/Contents/MacOS/Unity 2>/dev/null | sort -V | tail -1)}
mkdir -p Logs
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults "$PWD/Logs/test-results.xml" -logFile Logs/test.log && status=0 || status=$?
if [[ -f Logs/test-results.xml ]]; then
  grep -o '<test-run [^>]*' Logs/test-results.xml | grep -oE '(total|passed|failed)="[0-9]+"' | tr '\n' ' '; echo
else
  echo "No results file. Last lines of Logs/test.log:" >&2; tail -30 Logs/test.log >&2
fi
exit $status
