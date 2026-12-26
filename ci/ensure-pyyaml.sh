#!/usr/bin/env bash
# Make sure python3 can import yaml, which ci/wiring.py needs to read the workflows, installing it when the runner image
# does not carry it: from apt where that is allowed, otherwise from pip past the externally managed marker.
#
#   ci/ensure-pyyaml.sh

set -euo pipefail

python3 -c 'import yaml' 2>/dev/null && exit 0

if command -v sudo >/dev/null 2>&1 && sudo -n true 2>/dev/null; then
  sudo apt-get install -y --no-install-recommends python3-yaml && python3 -c 'import yaml' 2>/dev/null && exit 0
fi

python3 -m pip install --user --break-system-packages pyyaml
python3 -c 'import yaml'
