#!/usr/bin/env bash
set -euo pipefail

new_password=""
for _ in $(seq 1 20); do
  candidate="Zap!$(openssl rand -hex 8)Aa9"
  if ! printf '%s' "$candidate" | grep -qE '(.)\1{2,}'; then
    new_password="$candidate"
    break
  fi
done
if [ -z "$new_password" ]; then
  echo "Could not generate a password satisfying the strength rules"
  exit 1
fi
echo "::add-mask::$new_password"

code=$(curl -sS -o login.json -w '%{http_code}' -c cookies.txt \
  -H 'Content-Type: application/json' \
  -X POST "$BaseUrl/api/Authentication/ByUserNamePassword" \
  -d "{\"UserName\":\"Administrator\",\"Password\":\"Administrator\",\"NewPassword\":\"$new_password\",\"RepeatNewPassword\":\"$new_password\"}")

if [ "$code" != "200" ]; then
  echo "Login returned HTTP $code"
  cat login.json
  exit 1
fi

jwt=$(awk '$6 == "authentication-jwt" { print $7 }' cookies.txt)
if [ -z "$jwt" ]; then
  echo "Login succeeded but no authentication-jwt cookie was issued"
  exit 1
fi
echo "::add-mask::$jwt"
