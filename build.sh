#!/usr/bin/env bash
# Builds Driftlight for WebGL and copies it into the portfolio.
#   ./build.sh            build with the newest Unity installed by Unity Hub
#   UNITY=/path/to/Unity ./build.sh
set -euo pipefail
cd "$(dirname "$0")"

if [[ -z "${UNITY:-}" ]]; then
  UNITY=$(ls -d /Applications/Unity/Hub/Editor/*/Unity.app/Contents/MacOS/Unity 2>/dev/null | sort -V | tail -1 || true)
fi
if [[ -z "$UNITY" || ! -x "$UNITY" ]]; then
  echo "Unity not found. Install Unity 6 with 'Web Build Support' from Unity Hub, or set UNITY=/path/to/Unity." >&2
  exit 1
fi
if [[ ! -d "$(dirname "$UNITY")/../../../PlaybackEngines/WebGLSupport" ]]; then
  echo "This Unity ($UNITY) has no Web Build Support. Add the module in Unity Hub → Installs → ⚙ → Add modules." >&2
  exit 1
fi

mkdir -p Logs
echo "Building with $UNITY (log: Logs/build.log). The first run imports the project and takes several minutes."
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget WebGL \
  -executeMethod Driftlight.EditorTools.DriftlightBuild.BuildWebGL -logFile Logs/build.log \
  || { echo "Build failed. Last lines of Logs/build.log:" >&2; tail -40 Logs/build.log >&2; exit 1; }

DEST=../gamedev-portfolio/public/builds/driftlight
rm -rf "$DEST" && mkdir -p "$DEST" && cp -R Builds/WebGL/. "$DEST/"
echo "Done: $(du -sh "$DEST" | cut -f1) copied to $DEST"
