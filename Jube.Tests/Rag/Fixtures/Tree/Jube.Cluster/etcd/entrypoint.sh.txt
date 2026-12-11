#!/bin/bash
set -e

PATRONI_DCS_PREFIX="/service/postgres-cluster"
ETCD_ROOT_PASSWORD_FILE="/run/secrets/ETCD_ROOT_PASSWORD"
PATRONI_ETCD3_PASSWORD_FILE="/run/secrets/PATRONI_ETCD3_PASSWORD"
RESP_ORCHESTRATOR_PREFIX="/jube/resp-orchestrator/"
RESP_ORCHESTRATOR_ROLE="jube-resp-orchestrator-role"
RESP_ORCHESTRATOR_USER="jube-resp-orchestrator"
RESP_ORCHESTRATOR_ETCD_PASSWORD_FILE="/run/secrets/RESP_ORCHESTRATOR_ETCD_PASSWORD"
BOOTSTRAP_AUTH_MAX_WAIT_SECONDS=300

"$@" &
etcd_pid=$!

forward_signal() {
    kill -TERM "$etcd_pid" 2>/dev/null || true
}
trap forward_signal TERM INT

bootstrap_auth() {
    if [ ! -f "$ETCD_ROOT_PASSWORD_FILE" ] || [ ! -f "$PATRONI_ETCD3_PASSWORD_FILE" ]; then
        return 0
    fi

    export ETCDCTL_USER="root:$(cat "$ETCD_ROOT_PASSWORD_FILE")"

    waited=0
    until etcdctl endpoint health >/dev/null 2>&1; do
        if [ "$waited" -ge "$BOOTSTRAP_AUTH_MAX_WAIT_SECONDS" ]; then
            echo "etcd auth bootstrap: endpoint did not become healthy within" \
                 "${BOOTSTRAP_AUTH_MAX_WAIT_SECONDS}s - giving up rather than polling forever." >&2
            return 1
        fi
        sleep 3
        waited=$((waited + 3))
    done

    if ! auth_enabled; then
        bootstrap_patroni_auth
    fi

    ensure_resp_orchestrator_account
}

auth_enabled() {
    etcdctl auth status 2>/dev/null | grep -q "Authentication Status: true"
}

bootstrap_patroni_auth() {
    etcdctl user get root >/dev/null 2>&1 \
        || etcdctl user add root --interactive=false < "$ETCD_ROOT_PASSWORD_FILE" >/dev/null 2>&1
    etcdctl user grant-role root root >/dev/null 2>&1 || true

    etcdctl role get patroni-role >/dev/null 2>&1 \
        || etcdctl role add patroni-role >/dev/null 2>&1
    etcdctl role grant-permission patroni-role readwrite "$PATRONI_DCS_PREFIX" --prefix=true >/dev/null 2>&1 || true

    etcdctl user get patroni >/dev/null 2>&1 \
        || etcdctl user add patroni --interactive=false < "$PATRONI_ETCD3_PASSWORD_FILE" >/dev/null 2>&1
    etcdctl user grant-role patroni patroni-role >/dev/null 2>&1 || true

    etcdctl auth enable >/dev/null 2>&1 || true
}

ensure_resp_orchestrator_account() {
    if [ ! -f "$RESP_ORCHESTRATOR_ETCD_PASSWORD_FILE" ]; then
        return 0
    fi

    waited=0
    until create_resp_orchestrator_account; do
        if [ "$waited" -ge "$BOOTSTRAP_AUTH_MAX_WAIT_SECONDS" ]; then
            echo "etcd auth bootstrap: the $RESP_ORCHESTRATOR_USER account could not be created within" \
                 "${BOOTSTRAP_AUTH_MAX_WAIT_SECONDS}s." >&2
            return 1
        fi
        sleep 3
        waited=$((waited + 3))
    done
}

create_resp_orchestrator_account() {
    etcdctl role get "$RESP_ORCHESTRATOR_ROLE" >/dev/null 2>&1 \
        || etcdctl role add "$RESP_ORCHESTRATOR_ROLE" >/dev/null 2>&1 \
        || true
    etcdctl role grant-permission "$RESP_ORCHESTRATOR_ROLE" readwrite "$RESP_ORCHESTRATOR_PREFIX" \
        --prefix=true >/dev/null 2>&1 || return 1

    etcdctl user get "$RESP_ORCHESTRATOR_USER" >/dev/null 2>&1 \
        || etcdctl user add "$RESP_ORCHESTRATOR_USER" --interactive=false \
            < "$RESP_ORCHESTRATOR_ETCD_PASSWORD_FILE" >/dev/null 2>&1 \
        || true
    etcdctl user grant-role "$RESP_ORCHESTRATOR_USER" "$RESP_ORCHESTRATOR_ROLE" >/dev/null 2>&1 || return 1
}

bootstrap_auth &

wait "$etcd_pid"
