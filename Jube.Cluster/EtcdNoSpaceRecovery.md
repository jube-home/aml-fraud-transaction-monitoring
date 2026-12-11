# etcd NOSPACE Recovery

## First responder

- `EtcdAndPatroni.EtcdNoSpaceAlarm`: etcd is refusing writes.
- `EtcdAndPatroni.EtcdDatabaseBytes`: early warning, a member database has reached 1.5GiB.

A report is stored in Postgres, so it may not run while there is no primary.

## Compose change

In `docker-compose.yml`, add to `environment` for `etcd1` to `etcd5`:

```yaml
      - ETCD_QUOTA_BACKEND_BYTES=8589934592
      - ETCD_AUTO_COMPACTION_MODE=periodic
      - ETCD_AUTO_COMPACTION_RETENTION=1h
```

Do not run `docker stack deploy` during the outage: it restarts all etcd members at once.

## 1. Confirm (node hosting etcd1)

```bash
docker exec -it $(docker ps -qf "name=jube-cluster_etcd1") bash
export ETCDCTL_USER="root:$(cat /run/secrets/ETCD_ROOT_PASSWORD)"
etcdctl alarm list
etcdctl endpoint status --cluster --write-out=table
```

The `export` lasts only for that shell. Repeat it after every `docker exec`, including after a member restarts, as its new container closes the old shell. To run a single command without opening a shell:

```bash
docker exec $(docker ps -qf "name=jube-cluster_etcd1") bash -c \
  'ETCDCTL_USER="root:$(cat /run/secrets/ETCD_ROOT_PASSWORD)" etcdctl endpoint status --cluster --write-out=table'
```

## 2. Update one member at a time (manager node)

```bash
docker service update --detach=false \
  --env-add ETCD_QUOTA_BACKEND_BYTES=8589934592 \
  --env-add ETCD_AUTO_COMPACTION_MODE=periodic \
  --env-add ETCD_AUTO_COMPACTION_RETENTION=1h \
  jube-cluster_etcd1
```

Repeat for `etcd2` to `etcd5`. Before each next one, `endpoint status --cluster` must show all five members and a leader. `endpoint health` stays unhealthy until step 3.

## 3. Disarm and verify (etcd shell)

```bash
etcdctl alarm disarm
etcdctl alarm list
etcdctl endpoint health --cluster
etcdctl endpoint status --cluster --write-out=table
```

## 4. Check Patroni (node hosting patroni1)

```bash
docker exec -it $(docker ps -qf "name=jube-cluster_patroni1") patronictl list
```

Only if a member has not recovered, from a manager node, replicas first and one at a time:

```bash
docker service update --force jube-cluster_patroni2
```
