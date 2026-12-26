#!/usr/bin/env bash
# Refuse a runner larger than the cap. Sengi's largest class is 8 vCPU and the account's concurrency limit is counted in
# vCPU, so the CI_RUNNER_* variables that choose a runner may not name a larger one.
#
#   ci/runner-cap.sh            reads CI_RUNNER_SMALL, CI_RUNNER_MEDIUM, CI_RUNNER_LARGE, CI_RUNNER_SOAK, CI_RUNNER_ZAP,
#                               CI_RUNNER_UNITS
#
# A value with no size in it, such as a GitHub hosted label, passes. The size is the number of "sengi-<tier>-<n>-ubuntu-<version>"
# or the "<n>vcpu" of a label that carries its size that way.

set -uo pipefail

cap=${RUNNER_VCPU_CAP:-8}
status=0

for name in CI_RUNNER_SMALL CI_RUNNER_MEDIUM CI_RUNNER_LARGE CI_RUNNER_SOAK CI_RUNNER_ZAP CI_RUNNER_UNITS; do
  value=${!name:-}
  [[ -n "$value" ]] || continue
  size=
  if [[ "$value" =~ ^sengi-[a-z]+-([0-9]+)- ]]; then
    size=${BASH_REMATCH[1]}
  elif [[ "$value" =~ ([0-9]+)vcpu ]]; then
    size=${BASH_REMATCH[1]}
  fi
  if [[ -n "$size" ]] && (( size > cap )); then
    echo "::error title=Runner too large::$name is $value, which is $size vCPU; the cap is $cap. Set the repository variable to a runner of $cap vCPU or fewer." >&2
    status=1
  fi
done

exit $status
