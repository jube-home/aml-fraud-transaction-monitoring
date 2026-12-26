#!/usr/bin/env bash
# Make every file of the checkout readable by any user, because a runner may check out with modes only its own user can read,
# and the containers that mount files of the repository (the compose files, the Fluxnova configuration, the workflow lint)
# run as other users.
#
#   ci/open-checkout.sh

set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."
chmod -R a+rX .
