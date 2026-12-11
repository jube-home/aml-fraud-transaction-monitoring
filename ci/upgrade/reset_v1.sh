#!/bin/bash
# usage: reset_v1.sh <template-database> <database>  -- recreates <database> as a copy of <template-database>
set -euo pipefail
docker exec postgres-upgrade psql -U postgres -qc "DROP DATABASE IF EXISTS \"$2\" WITH (FORCE)" -c "CREATE DATABASE \"$2\" TEMPLATE \"$1\""
