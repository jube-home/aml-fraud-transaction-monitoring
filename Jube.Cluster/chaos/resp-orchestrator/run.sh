#!/usr/bin/env bash
#
# Chaos check of the RESP orchestrator against real Redis or Garnet nodes and a real etcd.
# Usage: run.sh [redis|garnet] [scenario ...]
# redis is the default and the supported backend; the platform deploys Redis with Sentinel, not the orchestrator.
# garnet is kept as an optional harness for watching upstream, because Garnet's storage log cannot yet reclaim
# disk and the platform does not deploy it.
# Redis primary and replica is observe only because its frozen primary scenario missed the limit. The other
# scenarios (formation, formation_early_writes, kill, freeze, leader_kill, degraded, alone, etcd, wiped, switch,
# restart_cooldown) can be named for redis once the detector is set to act on it again.
# ENDPOINT_FORMS, ENDPOINT_TOKENS and ENDPOINT_FAULTS narrow the endpoints scenario.
# CLI_DIR may name an already published Jube.CLI. CHAOS_RESULTS may name the directory the logs are kept in.
# Only the containers, network and image of the compose project below are created and removed.

set -u -o pipefail

STORE=redis
if [[ "${1:-}" == "garnet" || "${1:-}" == "redis" ]]; then
    STORE="$1"
    shift
fi

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$HERE/../../.." && pwd)"
PROJECT="jube-wp9"
PASSWORD="chaos-resp"
RESULTS="${CHAOS_RESULTS:-$(mktemp -d)}"
mkdir -p "$RESULTS"
FAILED=0

export CHAOS_ETCD_ROOT_PASSWORD="chaos-root"
export CHAOS_PATRONI_ETCD_PASSWORD="chaos-patroni"
export CHAOS_ORCHESTRATOR_ETCD_PASSWORD="chaos-orchestrator"

if [[ -z "${CLI_DIR:-}" ]]; then
    CLI_DIR="$RESULTS/cli"
    dotnet publish "$ROOT/Jube.CLI/Jube.CLI.csproj" -c Release -p:RagCorpus=false -nodeReuse:false \
        -o "$CLI_DIR" >"$RESULTS/publish.log" 2>&1 || { echo "publish failed, see $RESULTS/publish.log" >&2; exit 2; }
fi
export CLI_DIR

HOSTNAMES="node1:6379,node2:6379,node3:6379"
ADDRESSES="172.29.77.11:6379,172.29.77.12:6379,172.29.77.13:6379"
OPTIONS="password=$PASSWORD,abortConnect=false,syncTimeout=8000,connectTimeout=10000,keepAlive=60"

dc() { docker compose -p "$PROJECT" -f "$HERE/docker-compose.$STORE.yml" --profile probe --profile sentinel "$@"; }
now() { date +%s%3N; }
pause_for() { timeout "$1" tail -f /dev/null || true; }
logs() { docker logs "jube-wp9-$1" 2>&1; }
since() { logs "$1" | awk -v t="$2" '$1 >= t'; }
running() { [[ "$(docker inspect -f '{{.State.Running}}' "jube-wp9-$1" 2>/dev/null)" == "true" ]]; }
field() { sed -n "s/.* $1=\([^ ]*\).*/\1/p" <<<"$2"; }
quorum() { logs "$1" | grep ' QUORUM ' | tail -1; }
cli() { docker compose -p "$PROJECT" -f "$HERE/docker-compose.$STORE.yml" --profile tool run --rm -T tool "$@" 2>/dev/null; }

result() {
    local verdict="$1" scenario="$2"
    shift 2
    [[ "$verdict" == "FAIL" ]] && FAILED=1
    printf 'RESULT %-6s %-22s %-4s %s\n' "$STORE" "$scenario" "$verdict" "$*" | tee -a "$RESULTS/results-$STORE.txt"
}

save_and_down() {
    local scenario="$1" name
    scenario="$scenario-$(date +%H%M%S)"
    mkdir -p "$RESULTS/$STORE/$scenario"
    for name in $(docker ps -a --filter "label=com.docker.compose.project=$PROJECT" --format '{{.Names}}'); do
        docker unpause "$name" >/dev/null 2>&1
        docker logs "$name" >"$RESULTS/$STORE/$scenario/$name.log" 2>&1
    done
    dc down -v --remove-orphans >/dev/null 2>&1
}

RUNNERS=()

up() {
    local connection="$1" count="$2" index
    dc down -v --remove-orphans >/dev/null 2>&1
    RUNNERS=()
    for index in $(seq 1 "$count"); do RUNNERS+=("runner$index"); done
    STARTED=$(now)
    RESP_CONNECTION="$connection" dc up -d etcd node1 node2 node3 "${RUNNERS[@]}" >/dev/null 2>&1
}

any_runner() {
    local runner
    for runner in "${RUNNERS[@]}"; do
        running "$runner" && { echo "$runner"; return 0; }
    done
    return 1
}

healthy() {
    local attached="${1:-2}" timeout_seconds="${2:-60}" deadline runner line all
    deadline=$(($(now) + timeout_seconds * 1000))
    any_runner >/dev/null || return 1
    while (($(now) < deadline)); do
        all=1
        for runner in "${RUNNERS[@]}"; do
            running "$runner" || continue
            line="$(quorum "$runner")"
            [[ "$(field attached "$line")" == "$attached" && -n "$(field leader "$line")" ]] || all=0
            [[ "$attached" == "2" && "$(field redundancy "$line")" != "Full" ]] && all=0
        done
        ((all)) && return 0
        pause_for 0.3
    done
    return 1
}

address() { echo "172.29.77.1${1#node}"; }

node_of() {
    local endpoint="${1%:*}"
    case "$endpoint" in
    172.29.77.11) echo node1 ;;
    172.29.77.12) echo node2 ;;
    172.29.77.13) echo node3 ;;
    *) echo "$endpoint" ;;
    esac
}

primary() { node_of "$(field primary "$(quorum "$(any_runner)")")"; }
leader() { field leader "$(quorum "$(any_runner)")"; }

probe_start() { dc up -d probe >/dev/null 2>&1; pause_for 3; }

probe_report() {
    docker kill -s HUP jube-wp9-probe >/dev/null 2>&1
    pause_for 1
    logs probe | grep ' OVERLAPS ' | tail -1 | sed 's/^[0-9]* OVERLAPS //'
}

canaries_after() {
    local node="$1" from="$2"
    docker kill -s HUP jube-wp9-probe >/dev/null 2>&1
    pause_for 1
    logs probe | awk -v n="$(address "$node"):6379" -v t="$from" '$2 == "ACCEPTED" && $3 == n { split($5, a, "="); if (a[2] >= t) { split($4, b, "="); printf "%dms ", a[2] - b[2]; found = 1 } } END { if (!found) printf "none" }'
}

verify() {
    local runner acked=0 lost=0 unread=0 line waited first="" last="" value
    for runner in "${RUNNERS[@]}"; do
        running "$runner" && docker kill -s HUP "jube-wp9-$runner" >/dev/null 2>&1
    done
    for runner in "${RUNNERS[@]}"; do
        running "$runner" || continue
        for waited in $(seq 1 120); do
            line="$(since "$runner" "$1" | grep ' VERIFY ' | tail -1)"
            [[ -n "$line" ]] && break
            pause_for 0.5
        done
        if [[ -z "$line" ]]; then
            unread=$((unread + 1))
            continue
        fi
        acked=$((acked + $(field acked "$line")))
        lost=$((lost + $(field lost "$line")))
        unread=$((unread + $(field unread "$line")))
        value="$(field firstLost "$line")"
        [[ -n "$value" ]] && { [[ -z "$first" ]] || ((value < first)); } && first=$value
        value="$(field lastLost "$line")"
        [[ -n "$value" ]] && { [[ -z "$last" ]] || ((value > last)); } && last=$value
    done
    echo "acked=$acked lost=$lost unread=$unread${first:+ lostAckedFrom=$((first - $1))ms lostAckedTo=$((last - $1))ms}"
}

# Milliseconds from the fault to the first write that succeeded after the last interruption; "none" if a runner
# saw no interruption end although it saw writes fail or stopped writing.
outages() {
    local from="$1" runner value out="" worst=0
    for runner in "${RUNNERS[@]}"; do
        running "$runner" || continue
        value="$(since "$runner" "$from" | awk -v t="$from" '
            $2 == "GAP" { split($4, to, "="); recovered = to[2] - t }
            END { if (recovered) print recovered; else print "none" }')"
        out+="$runner=$value "
        if [[ "$value" == "none" ]]; then worst=999999; elif ((value > worst)); then worst=$value; fi
    done
    [[ -n "$out" ]] || worst=999999
    OUTAGE_WORST=$worst
    OUTAGE_TEXT="${out% }"
}

first_at() {
    local from="$1" pattern="$2" runner value best=""
    for runner in "${RUNNERS[@]}"; do
        value="$(since "$runner" "$from" | grep -E -m1 "$pattern" | awk '{print $1}')"
        [[ -n "$value" ]] && { [[ -z "$best" ]] || ((value < best)); } && best=$value
    done
    [[ -n "$best" ]] && echo "$((best - from))" || echo "-"
}

stages() {
    local from="$1" old="$2" accepted
    accepted="$(logs probe | awk -v t="$from" -v o="$(address "$old"):6379" '$1 >= t && $2 == "NODE" && $4 == "accept" && $3 != o { print $1 - t; exit }')"
    echo "stages ms: connfail=$(first_at "$from" ' CONNFAIL ') failoverStarted=$(first_at "$from" ' EVENT type=FailoverStarted') newPrimaryAccepts=${accepted:--} failoverCompleted=$(first_at "$from" ' EVENT type=FailoverCompleted') reconfigured=$(first_at "$from" ' RECONFIGURE end')"
}

event_flag() {
    local from="$1" type="$2" name="$3" runner line
    for runner in "${RUNNERS[@]}"; do
        line="$(since "$runner" "$from" | grep -m1 " EVENT type=$type ")"
        [[ -n "$line" ]] && { field "$name" "$line"; return 0; }
    done
    echo "-"
}

# fault <scenario> <kill|pause> <limit ms> <containers...>
fault() {
    local scenario="$1" how="$2" limit="$3" old containers=() name verdict written overlap
    shift 3
    old="$(primary)"
    for name in "$@"; do containers+=("jube-wp9-$name"); done
    FAULT=$(now)
    docker "$how" "${containers[@]}" >/dev/null
    if [[ "$how" == "pause" ]]; then pause_for 30; else pause_for 15; fi
    outages "$FAULT"
    written="$(verify "$FAULT")"
    overlap="$(probe_report)"
    verdict=PASS
    ((OUTAGE_WORST <= limit)) || verdict=FAIL
    [[ "$overlap" == "count=0 "* ]] || verdict=FAIL
    result "$verdict" "$scenario" "outage ms (limit $limit) $OUTAGE_TEXT; $(stages "$FAULT" "$old"); evidence=$(event_flag "$FAULT" FailoverStarted evidence) degraded=$(event_flag "$FAULT" FailoverStarted degraded); $written; two-primaries $overlap"
}

prepare() {
    local scenario="$1" connection="${2:-$HOSTNAMES,$OPTIONS}" count="${3:-3}"
    up "$connection" "$count"
    if ! healthy 2 60; then
        result FAIL "$scenario" "the topology did not become healthy: $(quorum runner1)"
        save_and_down "$scenario"
        return 1
    fi
    probe_start
}

scenario_formation() {
    up "$HOSTNAMES,$OPTIONS" 3
    if healthy 2 60; then
        result PASS formation "healthy after $(($(now) - STARTED))ms; formed at $(first_at "$STARTED" ' EVENT type=TopologyFormed')ms"
    else
        result FAIL formation "$(quorum runner1)"
    fi
    save_and_down formation
}

scenario_formation_early_writes() {
    WRITE_BEFORE_FORMATION=True up "$HOSTNAMES,$OPTIONS" 3
    if healthy 2 40; then
        result INFO formation-early-writes "formed although applications wrote from the start"
    else
        result INFO formation-early-writes "NOT formed with applications writing from the start: $(logs runner1 | grep -E 'PrimaryRoleLost' | head -1 | cut -c1-160)"
    fi
    save_and_down formation-early-writes
}

scenario_kill() {
    prepare kill || return
    local old returned elapsed
    old="$(primary)"
    fault kill kill 3000 "$old"
    returned=$(now)
    docker start "jube-wp9-$old" >/dev/null
    if healthy 2 30; then
        elapsed=$(($(now) - returned))
        pause_for 3
        local accepted overlap verdict=PASS
        accepted="$(canaries_after "$old" "$returned")"
        overlap="$(probe_report)"
        ((elapsed <= 5000)) && [[ "$accepted" == "none" ]] || verdict=FAIL
        result "$verdict" old-primary-returns "replica again after ${elapsed}ms (limit 5000); writes accepted by it afterwards: $accepted; $(verify "$returned"); two-primaries $overlap"
    else
        result FAIL old-primary-returns "not a replica within 30s: $(quorum runner1)"
    fi
    save_and_down kill
}

scenario_freeze() {
    prepare freeze || return
    local old resumed
    old="$(primary)"
    fault freeze pause 7000 "$old"
    resumed=$(now)
    docker unpause "jube-wp9-$old" >/dev/null
    healthy 2 30
    local elapsed=$(($(now) - resumed))
    pause_for 5
    result INFO freeze-resume "healthy ${elapsed}ms after resume; writes accepted by the resumed old primary: $(canaries_after "$old" "$resumed"); $(verify "$resumed"); two-primaries $(probe_report)"
    save_and_down freeze
}

scenario_leader_kill() {
    prepare leader-kill || return
    local old lead
    old="$(primary)"
    lead="$(leader)"
    fault leader-kill kill 3000 "$lead" "$old"
    save_and_down leader-kill
}

scenario_degraded() {
    prepare degraded "$HOSTNAMES,$OPTIONS" 4 || return
    docker kill jube-wp9-runner3 jube-wp9-runner4 >/dev/null
    pause_for 9
    local old
    old="$(primary)"
    fault degraded kill 3000 "$old"
    [[ "$(event_flag "$FAULT" FailoverStarted degraded)" == "True" ]] \
        && result PASS degraded-flagged "the failover was flagged degraded" \
        || result FAIL degraded-flagged "no degraded flag on the failover"
    save_and_down degraded
}

scenario_alone() {
    prepare alone || return
    docker kill jube-wp9-runner2 jube-wp9-runner3 >/dev/null
    pause_for 9
    local old at started
    old="$(primary)"
    at=$(now)
    docker kill "jube-wp9-$old" >/dev/null
    pause_for 75
    started="$(first_at "$at" ' EVENT type=FailoverStarted')"
    local line lost
    line="$(quorum runner1)"
    lost="$(since runner1 "$at" | grep ' EVENT type=QuorumLost ' | grep -c 'party=Observers')"
    local reported
    reported="$(logs runner1 | grep -E -c 'EVENT type=QuorumLost .*party=Observers')"
    if [[ "$started" == "-" && "$(field observerQuorum "$line")" == "False" ]] && ((reported > 0)); then
        result PASS alone "no promotion in 75s (past roster retention); QuorumLost events for observers: $reported; $line"
    else
        result FAIL alone "failoverStarted=$started reported=$reported $line"
    fi
    save_and_down alone
}

scenario_etcd() {
    prepare etcd || return
    local at back runner warns="" commands interrupted
    at=$(now)
    docker stop jube-wp9-etcd >/dev/null
    pause_for 30
    back=$(now)
    for runner in "${RUNNERS[@]}"; do
        warns+="$runner=$(since "$runner" "$at" | grep -c ' LOG WARN ') "
    done
    docker start jube-wp9-etcd >/dev/null
    pause_for 45
    commands=0
    interrupted=0
    for runner in "${RUNNERS[@]}"; do
        commands=$((commands + $(since "$runner" "$at" | grep -E -c 'EVENT type=(FailoverStarted|PrimaryAdopted|TopologyFormed|NodeMet|NodeForgotten|ReplicaAttached|StalePrimaryDemoted|OwnershipRestored)')))
        interrupted=$((interrupted + $(since "$runner" "$at" | grep -E -c ' (GAP|WRITEFAIL) ')))
    done
    echo "--- WARN lines during and after the etcd outage (runner1)"
    since runner1 "$at" | grep ' LOG WARN ' | awk -v t="$at" '{ $1 = ($1 - t) "ms"; print }' | cut -c1-200
    local spurious=0
    for runner in "${RUNNERS[@]}"; do
        spurious=$((spurious + $(since "$runner" "$((back + 15000))" | grep -c ' EVENT type=Quorum\(Lost\|Degraded\)')))
    done
    local verdict=PASS
    ((commands == 0 && interrupted == 0 && spurious == 0)) && healthy 2 10 || verdict=FAIL
    result "$verdict" etcd-outage "WARN lines in 30s: $warns; commands issued: $commands; write interruptions: $interrupted; quorum warnings more than 15s after restore: $spurious"
    save_and_down etcd
}

scenario_wiped() {
    prepare wiped || return
    local old node victim="" at
    old="$(primary)"
    for node in node1 node2 node3; do [[ "$node" != "$old" ]] && victim="$node"; done
    dc rm -sfv "$victim" >/dev/null 2>&1
    pause_for 3
    at=$(now)
    RESP_CONNECTION="$HOSTNAMES,$OPTIONS" dc up -d --no-deps "$victim" >/dev/null 2>&1
    pause_for 2
    if healthy 2 60; then
        local elapsed=$(($(now) - at))
        pause_for 3
        if healthy 2 5; then
            result PASS wiped-replica "Full after at most ${elapsed}ms; forgot=$(first_at "$at" ' EVENT type=NodeForgotten')ms met=$(first_at "$at" ' EVENT type=NodeMet')ms attached=$(first_at "$at" ' EVENT type=ReplicaAttached')ms"
        else
            result FAIL wiped-replica "did not stay Full: $(quorum runner1)"
        fi
    else
        result FAIL wiped-replica "not Full within 60s: $(quorum runner1)"
    fi
    save_and_down wiped
}

scenario_generation_zero() {
    dc down -v --remove-orphans >/dev/null 2>&1
    dc up -d etcd node1 node2 node3 >/dev/null 2>&1
    pause_for 3
    # Slots only: MEET would resolve the epoch collision and leave no node at epoch 0.
    cli -h node1 cluster addslotsrange 0 16383 >/dev/null
    pause_for 3
    echo "--- hand formed cluster"
    cli -h node1 cluster nodes
    local before after
    before="$(cli -h node1 cluster nodes | awk '/myself/ { print $7 }')"
    RUNNERS=(runner1 runner2 runner3)
    local at
    at=$(now)
    dc up -d --no-deps "${RUNNERS[@]}" >/dev/null 2>&1
    pause_for 15
    after="$(cli -h node1 cluster nodes | awk '/myself/ { print $7 }')"
    local verdict=PASS hardened
    hardened="$(first_at "$at" ' EVENT type=GenerationHardened')"
    local met
    met="$(first_at "$at" ' EVENT type=NodeMet')"
    healthy 2 20 || verdict=FAIL
    if [[ "$before" == "0" ]]; then
        [[ "$hardened" != "-" && "$after" != "0" ]] && { [[ "$met" == "-" ]] || ((hardened <= met)); } || verdict=FAIL
    else
        verdict=FAIL
    fi
    result "$verdict" generation-zero "epoch before=$before after=$after; adopted=$(first_at "$at" ' EVENT type=PrimaryAdopted')ms hardened=${hardened}ms firstMeet=${met}ms"
    save_and_down generation-zero
}

# Redis ships observe only, so its topology is formed by hand for the scenarios that remain in the default list.
replication_by_hand() {
    dc down -v --remove-orphans >/dev/null 2>&1
    dc up -d etcd node1 node2 node3 >/dev/null 2>&1
    pause_for 3
    local node
    for node in node2 node3; do cli -h "$node" replicaof node1 6379 >/dev/null; done
    RUNNERS=(runner1 runner2 runner3)
    dc up -d --no-deps "${RUNNERS[@]}" >/dev/null 2>&1
    pause_for 15
}

scenario_observe_only() {
    replication_by_hand
    local line at verdict=PASS commands=0 runner
    line="$(quorum runner1)"
    [[ "$(field mode "$line")" == "ObserveOnly" ]] || verdict=FAIL
    at=$(now)
    docker kill jube-wp9-node1 >/dev/null
    pause_for 20
    for runner in "${RUNNERS[@]}"; do
        commands=$((commands + $(logs "$runner" | grep -E -c 'EVENT type=(FailoverStarted|PrimaryAdopted|TopologyFormed|ReplicaAttached|StalePrimaryDemoted)')))
    done
    ((commands == 0)) || verdict=FAIL
    result "$verdict" observe-only "mode=$(field mode "$line") redundancy before the kill=$(field redundancy "$line"); actions after the kill: $commands; $(quorum runner1 | sed 's/.*redundancy=/redundancy=/')"
    save_and_down observe-only
}

scenario_sentinel() {
    replication_by_hand
    local at refused="" runner worst=0 value
    local current=node1
    at=$(now)
    SENTINEL_PRIMARY="$current" dc up -d --no-deps sentinel >/dev/null 2>&1
    pause_for 15
    for runner in "${RUNNERS[@]}"; do
        value="$(since "$runner" "$at" | grep -m1 ' QUORUM .*mode=Refused' | awk -v t="$at" '{ print $1 - t }')"
        refused+="$runner=${value:-never} "
        [[ -z "$value" ]] && value=999999
        ((value > worst)) && worst=$value
    done
    local verdict=PASS
    ((worst <= 11000)) || verdict=FAIL
    result "$verdict" sentinel-refused "mode Refused after ms: $refused(limit 10000, plus container start)"
    save_and_down sentinel
}

scenario_switch() {
    prepare switch || return
    local old at on runner
    for runner in "${RUNNERS[@]}"; do docker exec "jube-wp9-$runner" touch /tmp/resp-orchestrator-off; done
    pause_for 8
    old="$(primary_before_off)"
    at=$(now)
    docker kill "jube-wp9-$old" >/dev/null
    pause_for 15
    local acted
    acted="$(first_at "$at" ' EVENT type=FailoverStarted')"
    on=$(now)
    for runner in "${RUNNERS[@]}"; do docker exec "jube-wp9-$runner" rm /tmp/resp-orchestrator-off; done
    pause_for 15
    outages "$at"
    local after=$((OUTAGE_WORST - (on - at))) verdict=PASS
    [[ "$acted" == "-" ]] && ((OUTAGE_WORST < 999999)) || verdict=FAIL
    result "$verdict" switch-off-on "while off failoverStarted=$acted; after switching on writes resumed within ${after}ms ($OUTAGE_TEXT, from the kill; on at $((on - at))); $(verify "$on")"
    save_and_down switch
}

primary_before_off() {
    local line
    line="$(logs runner1 | grep ' QUORUM .*enabled=True' | tail -1)"
    node_of "$(field primary "$line")"
}

scenario_publish() {
    prepare publish || return
    local old at id node runner listed="" forgotten=""
    old="$(primary)"
    id=""
    for node in node1 node2 node3; do
        [[ "$node" == "$old" ]] && id="$(cli -h "$node" cluster myid | tail -1 | tr -d '\r')"
    done
    at=$(now)
    docker kill "jube-wp9-$old" >/dev/null
    pause_for 40
    for runner in "${RUNNERS[@]}"; do docker kill -s HUP "jube-wp9-$runner" >/dev/null; done
    pause_for 2
    for runner in "${RUNNERS[@]}"; do
        listed+="$runner:$(since "$runner" "$at" | grep ' PUBSUB ' | tail -1 | sed 's/.* PUBSUB //'), stalls=$(since "$runner" "$at" | grep -c ' PUBSTALL '); "
    done
    for node in node1 node2 node3; do
        [[ "$node" != "$old" ]] && cli -h "$node" cluster forget "$id"
    done
    pause_for 2
    for runner in "${RUNNERS[@]}"; do docker kill -s HUP "jube-wp9-$runner" >/dev/null; done
    at=$(now)
    pause_for 40
    for runner in "${RUNNERS[@]}"; do docker kill -s HUP "jube-wp9-$runner" >/dev/null; done
    pause_for 2
    for runner in "${RUNNERS[@]}"; do
        forgotten+="$runner:$(since "$runner" "$at" | grep ' PUBSUB ' | tail -1 | sed 's/.* PUBSUB //'), stalls=$(since "$runner" "$at" | grep -c ' PUBSTALL '); "
    done
    result INFO publish-dead-listed "$listed"
    result INFO publish-forgotten "$forgotten"
    save_and_down publish
}

subscriber_check() {
    local runner at node out=""
    for runner in "${RUNNERS[@]}"; do docker kill -s HUP "jube-wp9-$runner" >/dev/null; done
    pause_for 5
    at=$(now)
    for runner in "${RUNNERS[@]}"; do docker kill -s HUP "jube-wp9-$runner" >/dev/null; done
    pause_for 1
    for runner in "${RUNNERS[@]}"; do
        out+="$runner before:dup=$(field duplicated "$(since "$runner" "$at" | grep ' PUBSUB ' | tail -1)"),max=$(field maxDeliveries "$(since "$runner" "$at" | grep ' PUBSUB ' | tail -1)") "
    done
    local killed=""
    for node in node1 node2 node3; do killed+="$(cli -h "$node" client kill type pubsub | tail -1 | tr -d '\r') "; done
    pause_for 8
    for runner in "${RUNNERS[@]}"; do docker kill -s HUP "jube-wp9-$runner" >/dev/null; done
    pause_for 6
    at=$(now)
    for runner in "${RUNNERS[@]}"; do docker kill -s HUP "jube-wp9-$runner" >/dev/null; done
    pause_for 1
    for runner in "${RUNNERS[@]}"; do
        local line
        line="$(since "$runner" "$at" | grep ' PUBSUB ' | tail -1)"
        out+="$runner after:dup=$(field duplicated "$line"),max=$(field maxDeliveries "$line"),received=$(field received "$line") "
    done
    echo "killed per node: $killed; $out"
}

# endpoint form x command map x fault, reported and not asserted against a limit
scenario_endpoints() {
    local form token how name endpoints connection old
    for form in ${ENDPOINT_FORMS:-hostname ip}; do
        for token in ${ENDPOINT_TOKENS:-without with}; do
            for how in ${ENDPOINT_FAULTS:-kill pause}; do
                name="ep-$form-$token-cluster-$how"
                endpoints="$HOSTNAMES"
                [[ "$form" == "ip" ]] && endpoints="$ADDRESSES"
                connection="$endpoints,$OPTIONS"
                [[ "$token" == "with" ]] && connection+=',$CLUSTER='
                prepare "$name" "$connection" || continue
                if [[ "$how" == "kill" ]]; then
                    result INFO "$name-pubsub" "$(subscriber_check)"
                fi
                old="$(primary)"
                local kept=$FAILED
                fault "$name" "$how" 7000 "$old"
                FAILED=$kept
                save_and_down "$name"
            done
        done
    done
}

scenario_restart_cooldown() {
    prepare restart-cooldown || return
    local old
    old="$(primary)"
    local first
    first=$(now)
    docker kill "jube-wp9-$old" >/dev/null
    for _ in $(seq 1 60); do
        [[ "$(first_at "$first" ' EVENT type=FailoverCompleted')" != "-" ]] && break
        pause_for 0.5
    done
    docker start "jube-wp9-$old" >/dev/null
    healthy 2 30 || { result FAIL restart-cooldown "not healthy after the first failover"; save_and_down restart-cooldown; return; }
    pause_for 35
    docker restart jube-wp9-runner1 jube-wp9-runner2 jube-wp9-runner3 >/dev/null
    local restarted
    restarted=$(now)
    pause_for 3
    healthy 2 30
    old="$(primary)"
    local at since_restart
    at=$(now)
    since_restart=$((at - restarted))
    docker kill "jube-wp9-$old" >/dev/null
    pause_for 45
    outages "$at"
    local verdict=PASS
    ((OUTAGE_WORST <= 32000)) || verdict=FAIL
    result "$verdict" restart-cooldown "primary killed ${since_restart}ms after all runners restarted, last failover over 35s earlier: outage $OUTAGE_TEXT (expected hold up to 30s); failoverStarted=$(first_at "$at" ' EVENT type=FailoverStarted')ms withheld=$(first_at "$at" ' EVENT type=FailoverWithheld')ms; $(verify "$at")"
    save_and_down restart-cooldown
}

cleanup() {
    dc down -v --remove-orphans >/dev/null 2>&1
    docker image rm jube-wp9-etcd:local >/dev/null 2>&1
}
if [[ -n "$(docker ps -aq --filter "label=com.docker.compose.project=$PROJECT")" ]]; then
    echo "containers of the compose project $PROJECT already exist; another run is active or left them behind" >&2
    exit 2
fi
trap cleanup EXIT

if (($# > 0)); then
    SCENARIOS=("$@")
elif [[ "$STORE" == "garnet" ]]; then
    SCENARIOS=(formation kill freeze leader_kill degraded alone etcd wiped generation_zero switch publish endpoints restart_cooldown)
else
    SCENARIOS=(observe_only sentinel)
fi

echo "logs in $RESULTS"
for scenario in "${SCENARIOS[@]}"; do
    "scenario_$scenario"
done

exit "$FAILED"
