#!/usr/bin/env bash
# Refuse a runner larger than the cap. Blacksmith bills by the vCPU, and nothing in the pipeline has been shown to use
# more than the cap, so the repository variables that choose a runner (CI_RUNNER_*) may not name a larger one.
#
#   ci/runner-cap.sh            reads CI_RUNNER_SMALL, CI_RUNNER_MEDIUM, CI_RUNNER_LARGE, CI_RUNNER_SOAK, CI_RUNNER_ZAP,
#                               CI_RUNNER_FLEX, CI_RUNNER_UNITS
#
# A value with no "<n>vcpu" in it, such as a GitHub hosted label, is not a Blacksmith size and passes.

set -uo pipefail

cap=${RUNNER_VCPU_CAP:-16}
status=0

for name in CI_RUNNER_SMALL CI_RUNNER_MEDIUM CI_RUNNER_LARGE CI_RUNNER_SOAK CI_RUNNER_ZAP CI_RUNNER_FLEX CI_RUNNER_UNITS; do
  value=${!name:-}
  [[ -n "$value" ]] || continue
  if [[ "$value" =~ ([0-9]+)vcpu ]] && (( BASH_REMATCH[1] > cap )); then
    echo "::error title=Runner too large::$name is $value, which is ${BASH_REMATCH[1]} vCPU; the cap is $cap. Set the repository variable to a runner of $cap vCPU or fewer." >&2
    status=1
  fi
done

exit $status
