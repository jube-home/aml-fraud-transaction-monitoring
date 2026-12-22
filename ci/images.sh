#!/usr/bin/env bash
# Build the four images the ZAP stack runs, jube.app from the application ci/build.sh already published rather than
# compiling it again inside the image, and with -o write them to one compressed archive for the scan machines.
#
#   ci/images.sh [-o archive.tar.zst]

set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
cd "$root"
[[ -f .ci/publish/Jube.App.dll ]] || { echo "run ci/build.sh first: .ci/publish is empty" >&2; exit 1; }

docker buildx build --load -t jube.r Jube.R
docker buildx build --load -f Jube.Monitoring/Dockerfile -t jube.monitoring .
docker buildx build --load -f Jube.OpenTelemetryListener/Dockerfile -t jube.opentelemetrylistener .
docker buildx build --load -f Jube.App/Dockerfile --target prebuilt \
  --build-context published=.ci/publish --build-context corpus=Jube.App/Rag/Corpus -t jube.app .

if [[ "${1:-}" == -o ]]; then
  docker save jube.app jube.r jube.monitoring jube.opentelemetrylistener | zstd -T0 -3 -q -o "${2:?archive path}"
  ls -lh "$2"
fi
