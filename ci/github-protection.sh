#!/usr/bin/env bash
# Apply the branch rulesets: master takes changes only through a pull request whose "gate" check passed against an
# up to date branch, with no open high severity CodeQL alert, and nobody bypasses that, the owner included; develop
# only refuses force pushes and deletion. Idempotent: an existing ruleset of the same name is replaced.
#
#   ci/github-protection.sh [owner/repository]
#
# Needs gh, signed in with administration rights on the repository.

set -euo pipefail

repository=${1:-$(gh repo view --json nameWithOwner --jq .nameWithOwner)}

apply() {
  local name=$1 body=$2 id
  id=$(gh api "repos/$repository/rulesets" --jq ".[] | select(.name == \"$name\") | .id")
  if [[ -n "$id" ]]; then
    echo "$body" | gh api -X PUT "repos/$repository/rulesets/$id" --input - >/dev/null
    echo "replaced ruleset $name ($id)"
  else
    echo "$body" | gh api -X POST "repos/$repository/rulesets" --input - >/dev/null
    echo "created ruleset $name"
  fi
}

apply master '{
  "name": "master",
  "target": "branch",
  "enforcement": "active",
  "bypass_actors": [],
  "conditions": { "ref_name": { "include": ["refs/heads/master"], "exclude": [] } },
  "rules": [
    { "type": "deletion" },
    { "type": "non_fast_forward" },
    { "type": "pull_request", "parameters": {
        "required_approving_review_count": 0,
        "dismiss_stale_reviews_on_push": false,
        "require_code_owner_review": false,
        "require_last_push_approval": false,
        "required_review_thread_resolution": false } },
    { "type": "required_status_checks", "parameters": {
        "strict_required_status_checks_policy": true,
        "required_status_checks": [ { "context": "gate" } ] } },
    { "type": "code_scanning", "parameters": {
        "code_scanning_tools": [ { "tool": "CodeQL", "security_alerts_threshold": "high_or_higher", "alerts_threshold": "errors" } ] } }
  ]
}'

apply develop '{
  "name": "develop",
  "target": "branch",
  "enforcement": "active",
  "bypass_actors": [],
  "conditions": { "ref_name": { "include": ["refs/heads/develop"], "exclude": [] } },
  "rules": [ { "type": "deletion" }, { "type": "non_fast_forward" } ]
}'
