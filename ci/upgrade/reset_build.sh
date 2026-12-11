#!/bin/bash
W=/home/richard/.cache/jube-upgrade-v1v2; R=/home/richard/RiderProjects/aml-fraud-transaction-monitoring
kill $(cat $W/v1.pid) 2>/dev/null; sleep 3
$R/ci/upgrade/reset_v1.sh v1fresh v1client
docker exec resp-upgrade redis-cli FLUSHALL >/dev/null
cp $W/manifest-clean.json $R/Jube.Tests/Migrations/UpgradeStates/client-manifest.json
PID=$($R/ci/upgrade/boot.sh $W/app-v1 v1client 5631 $W/boot-v1.log True True); echo $PID > $W/v1.pid
for i in $(seq 1 100); do if ss -ltn | grep -q "127.0.0.1:5631 "; then echo listening; break; fi; sleep 3; done
