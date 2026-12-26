#!/usr/bin/env bash
# Print what this machine is and how this job sees it, one line each, so a local run and a runner's run can be compared:
# the processors the job may use and the machine has, the processor model, the memory, the disk, the time zone and
# locale, the versions of Node, .NET and Docker, the user, umask and modes a checked-out file has, and which of the tools
# the scripts assume are on the path.
#
#   ci/describe.sh

set -uo pipefail

echo "describe: processors usable $(nproc), on the machine $(nproc --all) ($(getconf _NPROCESSORS_ONLN) online)"
echo "describe: model $(lscpu 2>/dev/null | sed -n 's/^Model name: *//p' | head -1), $(lscpu 2>/dev/null | sed -n 's/^CPU max MHz: *//p' | head -1) MHz maximum"
echo "describe: memory $(free -g | awk '/^Mem:/ { print $2 " GB, " $7 " GB available" }'), swap $(free -g | awk '/^Swap:/ { print $2 " GB" }')"
echo "describe: disk $(df -h . | awk 'NR == 2 { print $2 " total, " $4 " free on " $6 }')"
echo "describe: time zone $(date +%Z), TZ=${TZ:-unset}, LANG=${LANG:-unset}, LC_ALL=${LC_ALL:-unset}"
echo "describe: node $(node --version 2>/dev/null || echo none), dotnet $(dotnet --version 2>/dev/null || echo none), docker $(docker --version 2>/dev/null | sed 's/Docker version //; s/,.*//' || echo none)"
echo "describe: os $(sed -n 's/^PRETTY_NAME=//p' /etc/os-release | tr -d '"'), kernel $(uname -r)"
echo "describe: user $(id -un) uid $(id -u) gid $(id -g), umask $(umask), home ${HOME:-unset}"
echo "describe: mode of ci/describe.sh $(stat -c '%A %U' "$(dirname "${BASH_SOURCE[0]}")/describe.sh"), of the working directory $(stat -c '%A %U' .)"
tools=""
for tool in git gh jq zstd ss python3 npm sudo curl unzip; do
  command -v "$tool" >/dev/null 2>&1 && tools="$tools $tool" || tools="$tools !$tool"
done
echo "describe: tools (! means missing)$tools"
echo "describe: python yaml $(python3 -c 'import yaml; print(yaml.__version__)' 2>/dev/null || echo none)"
echo "describe: docker $(docker info --format 'server {{.ServerVersion}}, {{.NCPU}} CPUs, {{.MemTotal}} bytes, root {{.DockerRootDir}}, options {{.SecurityOptions}}' 2>/dev/null || echo unreachable)"
