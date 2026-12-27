#!/usr/bin/env bash
# Build the four images the ZAP stack runs, jube.app from the application ci/build.sh already published rather than
# compiling it again inside the image, and with -o write them to one compressed archive for the scan machines.
#
#   ci/images.sh [-o archive.tar.zst]
#
# With CI_IMAGE_CACHE=gha each build reads and writes the Actions cache (BuildKit type=gha, one scope per image), which the
# workflow's images job switches on; unset, as on a workstation, no cache flags are passed.

set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
cd "$root"
[[ -f .ci/publish/Jube.App.dll ]] || { echo "run ci/build.sh first: .ci/publish is empty" >&2; exit 1; }

chmod -R a+rX .ci/publish Jube.App/Rag/Corpus

cache() {
  if [[ "${CI_IMAGE_CACHE:-}" == gha ]]; then
    echo "--cache-from type=gha,scope=jube-$1 --cache-to type=gha,mode=max,scope=jube-$1"
  fi
}

docker buildx build --load $(cache jube.r) -t jube.r Jube.R
docker buildx build --load $(cache jube.monitoring) -f Jube.Monitoring/Dockerfile -t jube.monitoring .
docker buildx build --load $(cache jube.opentelemetrylistener) -f Jube.OpenTelemetryListener/Dockerfile -t jube.opentelemetrylistener .
docker buildx build --load $(cache jube.app) -f Jube.App/Dockerfile --target prebuilt \
  --build-context published=.ci/publish --build-context corpus=Jube.App/Rag/Corpus -t jube.app .

if [[ "${1:-}" == -o ]]; then
  docker save jube.app jube.r jube.monitoring jube.opentelemetrylistener | zstd -T0 -3 -q -o "${2:?archive path}"
  ls -lh "$2"
fi
