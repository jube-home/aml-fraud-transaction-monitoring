#!/bin/bash
set -e

read -rp "This will recreate all Docker secrets.  THIS IS DESTRUCTIVE. Are you sure? [y/N] " confirm
[[ "$confirm" =~ ^[Yy]$ ]] || { echo "Aborted."; exit 1; }

genkey() {
    local length="${1:-32}"
    local charset="${2:-A-Za-z0-9_-}"

    if ! [[ "$length" =~ ^[0-9]+$ ]] || (( length < 1 )); then
        echo "Usage: genkey [length] [charset]" >&2
        return 1
    fi

    LC_ALL=C tr -dc "$charset" </dev/urandom | head -c "$length"
    echo
}

create_secret() {
    local name="$1" value="$2"
    docker secret rm "$name" &>/dev/null || true
    printf "%s" "$value" | docker secret create "$name" - > /dev/null
}

# Generate RSA key pair for asymmetric password encryption
echo "Generating RSA 4096-bit key pair..."
TMPKEY=$(mktemp)
trap "rm -f $TMPKEY" EXIT

openssl genrsa 4096 2>/dev/null > "$TMPKEY"
PRIVATE_KEY_B64=$(base64 -w 0 < "$TMPKEY")
PUBLIC_KEY_B64=$(openssl rsa -pubout -in "$TMPKEY" 2>/dev/null | base64 -w 0)

# Verify keys
openssl rsa -check -in "$TMPKEY" -noout 2>/dev/null && echo "Private key: OK"
echo "$PUBLIC_KEY_B64" | base64 -d | openssl rsa -pubin -noout 2>/dev/null && echo "Public key: OK"

rm -f "$TMPKEY"
trap - EXIT

PATRONI_SUPERUSER_PASSWORD=$(genkey 16)
PATRONI_REPLICATION_PASSWORD=$(genkey 16)
PATRONI_ADMIN_PASSWORD=$(genkey 16)
ETCD_ROOT_PASSWORD=$(genkey 24)
PATRONI_ETCD3_PASSWORD=$(genkey 24)
RESP_ORCHESTRATOR_ETCD_PASSWORD=$(genkey 24)
JUBE_APP_PASSWORD=$(genkey 16)
JUBE_REPORTING_PASSWORD=$(genkey 16)
JUBE_MIGRATION_PASSWORD=$(genkey 16)
JUBE_PURGE_PASSWORD=$(genkey 16)
FLUXNOVA_DB_PASSWORD=$(genkey 16)
RESP_PASSWORD=$(genkey 16)
API_HMAC_KEY=$(genkey 32)
JWT_KEY=$(genkey 32)
PASSWORD_HASHING_KEY=$(genkey 32)
ENCRYPTION_KEY=$(genkey 32)
CASE_SIMILARITY_HASHING_KEY=$(genkey 32)

ASK_JOOBY_API_KEY="${AskJoobyApiKey:-}"
if [[ -z "$ASK_JOOBY_API_KEY" ]]; then
    read -rsp "Ask Jooby inference API key (leave blank to skip; Ask Jooby stays off unless EnableAskJooby=True): " ASK_JOOBY_API_KEY
    echo
fi
ASK_JOOBY_API_KEY="${ASK_JOOBY_API_KEY:-not-needed}"

create_secret PATRONI_SUPERUSER_PASSWORD                 "$PATRONI_SUPERUSER_PASSWORD"
create_secret PATRONI_REPLICATION_PASSWORD               "$PATRONI_REPLICATION_PASSWORD"
create_secret PATRONI_ADMIN_PASSWORD                     "$PATRONI_ADMIN_PASSWORD"
create_secret ETCD_ROOT_PASSWORD                         "$ETCD_ROOT_PASSWORD"
create_secret PATRONI_ETCD3_PASSWORD                     "$PATRONI_ETCD3_PASSWORD"
create_secret RESP_ORCHESTRATOR_ETCD_PASSWORD            "$RESP_ORCHESTRATOR_ETCD_PASSWORD"
create_secret JUBE_APP_PASSWORD                          "$JUBE_APP_PASSWORD"
create_secret JUBE_REPORTING_PASSWORD                    "$JUBE_REPORTING_PASSWORD"
create_secret JUBE_MIGRATION_PASSWORD                    "$JUBE_MIGRATION_PASSWORD"
create_secret JUBE_PURGE_PASSWORD                        "$JUBE_PURGE_PASSWORD"
create_secret FLUXNOVA_DB_PASSWORD                       "$FLUXNOVA_DB_PASSWORD"
create_secret RESP_PASSWORD                             "$RESP_PASSWORD"
create_secret API_HMAC_KEY                               "$API_HMAC_KEY"
create_secret JWT_KEY                                    "$JWT_KEY"
create_secret PASSWORD_HASHING_KEY                       "$PASSWORD_HASHING_KEY"
create_secret PASSWORD_ASYMMETRIC_ENCRYPTION_PRIVATE_KEY "$PRIVATE_KEY_B64"
create_secret ENCRYPTION_KEY "$ENCRYPTION_KEY"
create_secret CASE_SIMILARITY_HASHING_KEY "$CASE_SIMILARITY_HASHING_KEY"
create_secret ASK_JOOBY_API_KEY "$ASK_JOOBY_API_KEY"

cat <<EOF

All secrets are now created in Docker Swarm's own secret store, which cannot be read back once created - this
terminal is your only chance to capture the values below into your password manager or vault. Nothing is written
to disk by this script; database.sh reads the handful it needs back out of a running container's /run/secrets/
mount instead of from a file.

PATRONI_SUPERUSER_PASSWORD=$PATRONI_SUPERUSER_PASSWORD
PATRONI_REPLICATION_PASSWORD=$PATRONI_REPLICATION_PASSWORD
PATRONI_ADMIN_PASSWORD=$PATRONI_ADMIN_PASSWORD
ETCD_ROOT_PASSWORD=$ETCD_ROOT_PASSWORD
PATRONI_ETCD3_PASSWORD=$PATRONI_ETCD3_PASSWORD
RESP_ORCHESTRATOR_ETCD_PASSWORD=$RESP_ORCHESTRATOR_ETCD_PASSWORD
JUBE_APP_PASSWORD=$JUBE_APP_PASSWORD
JUBE_REPORTING_PASSWORD=$JUBE_REPORTING_PASSWORD
JUBE_MIGRATION_PASSWORD=$JUBE_MIGRATION_PASSWORD
JUBE_PURGE_PASSWORD=$JUBE_PURGE_PASSWORD
FLUXNOVA_DB_PASSWORD=$FLUXNOVA_DB_PASSWORD
RESP_PASSWORD=$RESP_PASSWORD
API_HMAC_KEY=$API_HMAC_KEY
JWT_KEY=$JWT_KEY
PASSWORD_HASHING_KEY=$PASSWORD_HASHING_KEY
PASSWORD_ASYMMETRIC_ENCRYPTION_PRIVATE_KEY=$PRIVATE_KEY_B64
PASSWORD_ASYMMETRIC_ENCRYPTION_PUBLIC_KEY=$PUBLIC_KEY_B64
ENCRYPTION_KEY=$ENCRYPTION_KEY
CASE_SIMILARITY_HASHING_KEY=$CASE_SIMILARITY_HASHING_KEY

Store the block above securely now, then clear your scrollback (most terminals: Ctrl+L then the "clear scrollback"
shortcut, or just close this window/tab) so it doesn't linger in terminal history either. If you redirect this
script's output to a file yourself (e.g. "./secrets-init.sh | tee somewhere"), that file is your responsibility to
encrypt or delete - the script itself will never create one.
EOF