#!/usr/bin/env bash
# Prints the bin directory of a Node install of the given major, installing the newest release of that major from
# nodejs.org into ~/.cache/jube-ci/node when none is there. The download is checked against the published SHASUMS256.txt.
# It never touches the system Node. Usage: ci/node.sh <major>
set -euo pipefail
major=${1:?usage: ci/node.sh <major>}
home=${JUBE_CI_TOOLS:-$HOME/.cache/jube-ci}/node
mkdir -p "$home"
existing=$(find "$home" -maxdepth 1 -type d -name "node-v$major.*" | sort -V | tail -1)
if [[ -n $existing && -x $existing/bin/node ]]; then
  echo "$existing/bin"
  exit 0
fi
case $(uname -m) in
  x86_64) arch=x64 ;;
  aarch64 | arm64) arch=arm64 ;;
  *) echo "no Node build for $(uname -m)" >&2; exit 1 ;;
esac
base=https://nodejs.org/dist/latest-v$major.x
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
curl -fsSL "$base/SHASUMS256.txt" -o "$work/SHASUMS256.txt"
file=$(awk -v a="linux-$arch.tar.xz" '$2 ~ a"$" { print $2 }' "$work/SHASUMS256.txt")
[[ -n $file ]] || { echo "no linux-$arch archive listed for Node $major" >&2; exit 1; }
curl -fsSL "$base/$file" -o "$work/$file"
(cd "$work" && grep " $file\$" SHASUMS256.txt | sha256sum -c - >&2)
tar -xJf "$work/$file" -C "$home"
echo "$home/${file%.tar.xz}/bin"
