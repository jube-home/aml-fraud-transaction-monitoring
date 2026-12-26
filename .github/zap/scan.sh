#!/usr/bin/env bash
# Run one ZAP pass against the stack at $BaseUrl, from the working directory prepare.sh left its files in
# (scan-identity.json and the zap-openapi-*.json pass documents), and leave in .ci/zap:
#
#   report-<pass>.json|html|md   what ZAP found, every alert with its requests and responses
#   coverage-<pass>.json         what ZAP did: operations attacked, rules run, requests by status and identity
#   zap-<pass>.log               ZAP's own output
#
#   .github/zap/scan.sh <pass>
#
#   application-<n>          shard n of the application's API, attacked with the API key          plans/api.yaml
#   invoke                   /api/Invoke: real JSON and XML transactions, the callback, sanctions,
#                            tags and recalls, sent as a caller sends them and then attacked     plans/invoke.yaml
#   administration           the operations that can remove the scanning identity, API key        plans/api.yaml
#   authentication-key       /api/Authentication, API key                                         plans/api.yaml
#   authentication-session   /api/Authentication as a signed-in browser session, headers and
#                            cookies attacked as well                                             plans/session.yaml
#   ui                       the Vue application: spider, AJAX spider, attack, DOM XSS            plans/ui.yaml
#   access                   every operation asked for anonymously and as a user without
#                            permissions in another tenant; anything answered is a finding        plans/access.yaml
#
# Each pass is a ZAP Automation Framework plan run by the stock image, with policy.yaml inserted as its scan
# policy. The exit status says whether ZAP did everything it was asked to: an error in the plan, a missing report
# or a coverage shortfall (a rule skipped, an operation not attacked, the session lost) fails here. Whether the
# findings fail the build is gate.py's decision.

set -euo pipefail

pass=${1:?pass, see the head of this file}
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
zap=$root/.github/zap
out=$root/.ci/zap
work=$out/$pass
image=${ZAP_IMAGE:-ghcr.io/zaproxy/zaproxy:stable}

case "$pass" in
  application-*)          plan=api;     policy=jube-deep;        document=zap-openapi-$pass.json ;;
  invoke)                 plan=invoke;  policy=jube-deep;        document=zap-openapi-invoke.json ;;
  administration)         plan=api;     policy=jube-deep;        document=zap-openapi-administration.json ;;
  authentication-key)     plan=api;     policy=jube-credentials; document=zap-openapi-authentication.json ;;
  authentication-session) plan=session; policy=jube-credentials; document=zap-openapi-authentication.json ;;
  ui)                     plan=ui;      policy=jube-deep;        document=zap-openapi-all.json ;;
  access)                 plan=access;  policy=jube-deep;        document=zap-openapi-all.json ;;
  *) echo "unknown pass $pass" >&2; exit 2 ;;
esac
[[ -s $document ]] || { echo "ZAP pass $pass: $document is missing; did prepare.sh run with enough ZAP_APPLICATION_SHARDS?" >&2; exit 1; }
[[ -s scan-identity.json ]] || { echo "ZAP pass $pass: scan-identity.json is missing; prepare.sh did not provision the identities" >&2; exit 1; }

# The budget. A rule that runs out of time is recorded as skipped and fails the pass, so these are ceilings that
# say "this pass no longer fits its machine", never a way to finish early. Threads default to twice the cores.
rule_minutes=${ZAP_RULE_MINUTES:-30}
scan_minutes=${ZAP_SCAN_MINUTES:-100}
threads=${ZAP_THREADS:-$(( $(nproc) * 2 ))}

rm -rf "$work"
mkdir -p "$work/scripts"
cp "$zap"/scripts/*.js "$work/scripts/"
cp "$document" "$work/openapi.json"
python3 "$zap/coverage.py" operations "$document" > "$work/operations.tsv"
# ZAP substitutes ${...} in some fields of a plan and silently not in others (the replacer's header value, any
# number), so every value is written into the plan here. The rendered plan holds the scan identity's secrets: it
# lives in the work directory, is removed after the run and is never uploaded.
python3 - "$zap/plans/$plan.yaml" "$zap/policy.yaml" "$work/plan.yaml" <<PY
import json, re, sys
plan, policy, target = sys.argv[1:]
identity = json.load(open("scan-identity.json"))
models = json.load(open("zap-models.json"))
values = {
    "ZAP_TARGET": "$BaseUrl", "ZAP_RULE_MINUTES": "$rule_minutes", "ZAP_SCAN_MINUTES": "$scan_minutes",
    "ZAP_THREADS": "$threads", "ZAP_POLICY": "$policy",
    "ZAP_JSON_MODEL": models["json"], "ZAP_XML_MODEL": models["xml"], "ZAP_API_KEY": identity["scan"]["apiKey"],
    "ZAP_USER": identity["scan"]["userName"], "ZAP_PASSWORD": identity["scan"]["password"],
    "ZAP_RESTRICTED_USER": identity["restricted"]["userName"],
    "ZAP_RESTRICTED_PASSWORD": identity["restricted"]["password"],
    "ZAP_RESTRICTED_API_KEY": identity["restricted"]["apiKey"],
}
text = open(plan).read()
marker = "  # policy.yaml\n"
if text.count(marker) != 1:
    sys.exit(f"{plan} must say where policy.yaml goes exactly once")
text = text.replace(marker, open(policy).read())
text = re.sub(r"\\\$\{(\w+)\}", lambda match: values[match.group(1)], text)
open(target, "w").write(text)
PY
chmod -R a+rwX "$work"

# The proxy port is taken from 8765 upward, below the ephemeral range, because ZAP's add-on downloads otherwise race a
# random port, and the first free one is used because a workstation can have something of its own on 8765. Not 8090,
# which the process engine of the stack publishes. A bind that still loses the race is tried again on the next port.
# zap.sh sizes its heap at a quarter of /proc/meminfo, which is the runner's memory on a runner and the whole
# machine's inside a pinned container, so the heap is stated from the pin and the pass gets what a runner gives it.
echo "ZAP pass $pass: plan $plan, policy $policy, $(wc -l < "$work/operations.tsv" 2>/dev/null || echo 0) operations, $threads threads, rule ceiling ${rule_minutes}m, scan ceiling ${scan_minutes}m"
status=0
pin=()
heap=()
[[ -z ${CI_MEMORY:-} ]] || pin=(--memory "$CI_MEMORY" --memory-swap "$CI_MEMORY")
[[ -z ${CI_MEMORY:-} ]] || heap=("-Xmx$(( ${CI_MEMORY%G} * 1024 / 4 ))m")
[[ -z ${CI_CPUSET:-} ]] || pin+=(--label "jube.ci.job=${CI_JOB:-}")
port=8765
for attempt in 1 2 3 4; do
  while (exec 3<> "/dev/tcp/127.0.0.1/$port") 2>/dev/null; do port=$(( port + 1 )); done
  docker rm -f "jube-zap-scan-$pass" >/dev/null 2>&1 || true
  status=0
  docker run --rm ${CI_CPUSET:+--cpuset-cpus "$CI_CPUSET"} ${pin[@]+"${pin[@]}"} --name "jube-zap-scan-$pass" --network=host -v "$work":/zap/wrk:rw "$image" bash -c '
  port=$1; shift
  zap.sh "$@" -cmd -port "$port" \
    -addoninstall ascanrulesAlpha -addoninstall ascanrulesBeta -addoninstall pscanrulesAlpha -addoninstall pscanrulesBeta \
    -autorun /zap/wrk/plan.yaml; status=$?
  cp /home/zap/.ZAP/zap.log /zap/wrk/zap-internal.log 2>/dev/null
  exit $status' _ "$port" ${heap[@]+"${heap[@]}"} < /dev/null > "$work/zap.log" 2>&1 || status=$?
  grep -aq "Failed to start the main proxy" "$work/zap.log" || break
  echo "ZAP pass $pass: port $port was taken, trying the next"
  port=$(( port + 1 ))
done
# The log as kept: ZAP's output and the warnings and errors of its own log, without the lines that echo each plan
# value back (the scan identity's secrets among them). "Shutting down ZAP due to High Level Insight" is ZAP giving
# up by itself, which it does when sign-in keeps failing or the application stops answering.
{
  grep -avE '^(Job [a-zA-Z-]+ set |Add-on |Downloading add-on)' "$work/zap.log" || true
  echo "--- warnings and errors from ZAP's own log (the last 300) ---"
  grep -aE ' (WARN|ERROR) |Shutting down ZAP' "$work/zap-internal.log" 2>/dev/null | grep -av ' set ' | cut -c1-600 | tail -n 300 || true
} > "$out/zap-$pass.log"
[[ -n ${ZAP_KEEP:-} ]] || rm -f "$work/plan.yaml" "$work/zap.log" "$work/zap-internal.log"

sed -n '/^--- warnings and errors/q;p' "$out/zap-$pass.log" | cut -c1-400 | tail -n 120
grep -a "Shutting down ZAP" "$out/zap-$pass.log" || true

curl -s -o /dev/null -m 30 -w '%{http_code}' -H "X-API-KEY: $(python3 -c 'import json; print(json.load(open("scan-identity.json"))["scan"]["apiKey"])')" \
  "$BaseUrl/api/Me" > "$work/identity-after.txt" || true

# A held platform turns every request away with 503, so a pass that leaves it held has spoiled itself and, on a
# stack the passes share, every pass after it. coverage.py fails the pass on what is written here; the hold is
# released so the passes that follow still test something.
key=$(python3 -c 'import json; print(json.load(open("scan-identity.json"))["scan"]["apiKey"])')
held=$(curl -s -m 30 "$BaseUrl/api/PlatformHold/Status" | python3 -c 'import json, sys; print(str(json.load(sys.stdin)["held"]).lower())' 2>/dev/null || echo "not answered")
echo "$held" > "$work/hold-after.txt"
if [[ $held == true ]]; then
  curl -s -o /dev/null -m 30 -X PUT -H "X-API-KEY: $key" -H 'Content-Type: application/json' \
    -d '{"held": false, "reason": "Released after a ZAP pass"}' "$BaseUrl/api/PlatformHold" || true
fi

for kind in json html md; do
  [[ -s $work/report.$kind ]] && cp "$work/report.$kind" "$out/report-$pass.$kind"
done

python3 "$zap/coverage.py" check "$pass" "$plan" "$policy" "$work" "$zap" "$status" > "$out/coverage-$pass.json"
python3 "$zap/coverage.py" show "$out/coverage-$pass.json"
