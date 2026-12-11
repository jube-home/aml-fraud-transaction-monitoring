---
layout: default
title: Deployment Runbook
nav_order: 1
parent: Deploying with Jube Cluster
grand_parent: Getting Started
---

# Deploying with Jube Cluster

[Deploying with Docker](../../DeployingWithDocker/index.html) covers a single-node deployment, which is the right starting point for evaluation, proof of concept, and smaller production workloads. This page covers a load-balanced, highly available, clustered deployment on Docker Swarm - multiple Postgres nodes under Patroni, a Redis master with replicas under Sentinel, and multiple Jube application instances, with Postgres and Jube fronted by HAProxy - suitable for production workloads that need to keep running through the loss of a node.

This is a real, working runbook, not a conceptual overview - the commands here are what an operator actually runs, in order, to stand up and operate the cluster. Placeholders like `<node1-ip>`, `<hostname1>` and `<deploy-user>` stand in for values specific to your environment.

The cache of the cluster is Redis, one master and three replicas under five Sentinels, as defined in `Jube.Cluster/docker-compose.yml`. Redis is the only supported cache, and its memory is sized for the longest outage (see [Garnet](../../../Concepts/Architecture/index.html#garnet) for why nothing spills to disk). The RESP orchestrator, which forms and fails over a Garnet cluster, is part of the product and is off in the compose files (`EnableRespOrchestrator=False`); it is for Garnet clusters only, which are not supported.

The cluster does not deploy the Fluxnova process engine behind [Processes](../../../Configuration/Models/Processes/index.html). `EnableProcess` is left at its default of False on every service, so Processes are off in a cluster as installed.

## Architecture Overview

Five-node Docker Swarm (four plus a tiebreaker) cluster, quorum-based throughout so the cluster keeps making progress after losing any single node.

| Layer         | Components                                                               |
|---------------|--------------------------------------------------------------------------|
| Consensus     | etcd1, etcd2, etcd3, etcd4, etcd5                                        |
| Database      | patroni1, patroni2, patroni3, patroni4 (PostgreSQL, under Patroni)       |
| WAL Archive   | pgBackRest, writing to a NAS-backed named Docker volume                  |
| Cache         | redis-master (master), redis-replica1/2/3 (replicas), sentinel1 to sentinel5 |
| Load Balancer | haproxy                                                                  |
| Application   | jube-jobs (singleton), jube-api (scaled), jube-ui (scaled), jube-r (two) |
| Observability | jube-monitoring (one per host), jube-otel-listener                       |

**Postgres traffic flows through HAProxy only** - application containers connect to `haproxy:5432` (read/write) or `haproxy:5433` (read-only, routed to a replica), never directly to a `patroniN` node. HAProxy makes that primary/replica routing decision by polling each Patroni node's own REST API (`GET /primary` / `GET /replica` on port 8008) rather than guessing from a raw TCP check - this is Patroni's own recommended integration pattern, since only Patroni itself reliably knows which node currently holds the lease.

**Cache traffic bypasses HAProxy entirely.** Jube's `RespConnectionString` points directly at the five Sentinels (`sentinel1:26379,...,serviceName=redis-master,...`), using StackExchange.Redis's native Sentinel-aware connection mode, where the client asks the Sentinel quorum who the current master is, connects there, and re-asks automatically on a failover. This is arguably a better fit than routing the cache through a TCP load balancer would be, since the client library's own failover detection is faster and more precise than a proxy re-running a periodic health check. See [Data Layer Configuration](#data-layer-configuration) below.

The etcd count (5) is deliberately odd - it is a quorum/majority-vote system, and an odd node count avoids the tied vote a same-sized even count can produce during a partition. The same reasoning gives the Redis alternative its five Sentinels. Patroni's replica count (4) has no such constraint, since Postgres replication itself isn't a voting system - Patroni's leader election is delegated entirely to etcd. The Redis node count (4) has no such constraint either, as the election of a master is decided by the five Sentinels.

## Data Layer Configuration

The Patroni, pgBackRest and cache configuration in this cluster isn't left at defaults - most of it is a deliberate tradeoff worth understanding rather than copying blind.

### Postgres / Patroni

`synchronous_mode: true` with `synchronous_mode_strict: false`, alongside Postgres's own `synchronous_commit: off`, is a specific and intentional combination, not a contradiction. `synchronous_mode` controls **failover safety**: Patroni always designates a synchronous standby, and will only promote a standby that Patroni knows had fully received what the old primary had committed - so automatic failover cannot silently lose a transaction. It does not, by itself, mean every commit *waits* for that standby. That's controlled separately by `synchronous_commit: off`, which lets a client's `COMMIT` return as soon as the local WAL write completes, without waiting for the standby's acknowledgement over the network. Together: failover promotion is safe, but everyday commit latency doesn't pay a synchronous-replication network round trip. The `strict: false` half of that first setting means the primary keeps accepting writes even if the synchronous standby is temporarily unreachable, rather than the whole cluster refusing writes because one designated standby is briefly down.

`use_pg_rewind: true` lets a demoted former primary rejoin the cluster as a standby by rewinding just the diverged WAL, rather than requiring a full new basebackup - faster recovery after a failover. `use_slots: true` with `max_slot_wal_keep_size: 4GB` uses replication slots so a standby that briefly disconnects (a restart, a network blip) doesn't need a full resync - the primary retains the WAL it needs - while the cap stops a *permanently* dead standby's slot from filling the disk indefinitely. `maximum_lag_on_failover: 33554432` (32MB) excludes a standby that's fallen too far behind from being an automatic-failover candidate at all, favouring "wait" or "pick a better candidate" over promoting something meaningfully behind.

`archive_mode`/`archive_command` continuously ship WAL to pgBackRest for point-in-time recovery, bounded by `archive_timeout: 60s` - the maximum window of committed-but-not-yet-archived data if archiving somehow stalled. `checkpoint_timeout: 15min` and `checkpoint_completion_target: 0.9` spread checkpoint I/O smoothly across most of that interval rather than bursting it; `wal_compression: lz4` trades a small amount of CPU for meaningfully less WAL volume to write and ship. `commit_delay: 1000` (microseconds) with `commit_siblings: 10` briefly batches concurrent commits so their WAL flushes can be amortised together under load - a classic high-throughput OLTP tuning, appropriate for a continuous stream of transaction-monitoring writes rather than occasional writes. Autovacuum is tuned meaningfully more aggressive than Postgres's defaults (`autovacuum_vacuum_scale_factor: 0.01`, `autovacuum_analyze_scale_factor: 0.005`, versus defaults an order of magnitude larger) for the same reason - a high-insert-rate workload accumulates dead tuples and stale statistics faster than the defaults assume, and letting either lag invites both bloat and poor query plans.

`pg_hba` scopes replication, superuser-over-network, and application traffic all to the `10.0.1.0/24` overlay subnet specifically, rather than a broader range - defence in depth underneath "all traffic must flow through HAProxy," so even a misconfiguration elsewhere can't accept a Postgres connection from outside the cluster's own network. The one exception, `local all all trust`, only ever applies to the Unix socket inside a given container - unreachable without already having exec access to that specific container - which is exactly what makes the [Total Postgres Password Wipeout Recovery](#total-postgres-password-wipeout-recovery) procedure below both possible and safe: the trust boundary it relies on is equivalent to already having host/container access, not a network-open door.

During a failover, or any other time Postgres cannot be reached, the instances that are running go on answering the invocation endpoints for callers who authenticate by API Key, because each instance holds the state of the user in memory and does not read Postgres on a request. Hold on to three consequences when operating through one. A caller whose state is not held on that instance, which is a user not yet seen since the instance started, is refused with 401, so do not restart instances during an outage. A caller who authenticates by token, which is the Jube application and not an integration, is refused until Postgres returns. A block, lockout or permission change made on another instance cannot be made while Postgres is down, so there is nothing for an instance to miss. See [During a Database Outage](../../../Concepts/Architecture/index.html#during-a-database-outage) and [Authentication](../../../Concepts/Authentication/index.html#invoke-endpoints-while-postgresql-is-unreachable).

### pgBackRest and why the backup repository is on NAS

`repo1-path` (the pgBackRest backup repository - WAL archive plus periodic full backups) is mounted from NAS (`/mnt/pgbackrest`), not host-local disk. The reason is durability independence: if backups lived on the same host's disk as the Patroni node producing them, losing that host would take out the live database *and* its own backup history in the same event. NAS decouples the two, and also means any node - not just the one that produced a given backup - can read the repository for a restore.

Within that, `archive-async=y` plus `spool-path` (mounted as `tmpfs` in the compose file, so it's RAM-backed and non-persistent) decouples Postgres's `archive_command` from actual NAS write latency: Postgres hands a completed WAL segment to a fast local spool and moves on immediately, while a background pgBackRest process drains that spool to the NAS repository asynchronously. A slow or momentarily congested NAS write can never stall the primary's own WAL archiving as a result - the spool being non-durable is fine precisely because the durable copy of record is whatever has already landed in the NAS repository, not whatever's transiently sitting in the spool. `repo1-retention-full=2` (keep the last two full backups, with WAL retained to cover both) is a deliberate rollback safety margin - if the newest full backup turns out to be bad, there's still a second, older one to fall back to rather than only ever having exactly one.

### Redis and Sentinel

`appendonly yes` with `appendfsync everysec` accepts the same kind of throughput/durability tradeoff as Postgres's `synchronous_commit off` above: an fsync once per second, rather than per write, bounds the worst-case data loss on a hard crash to roughly one second of writes, in exchange for not paying an fsync's latency on every single command. `no-appendfsync-on-rewrite yes` avoids a further fsync stall while the AOF file is being compacted in the background. `io-threads 4` with `io-threads-do-reads yes` parallelises Redis's normally single-threaded network I/O across threads, worthwhile on the multi-core hosts this cluster runs on under concurrent load. `protected-mode no` is safe specifically *because* `requirepass`/`masterauth` are always set (via the wrapper command, from the `RESP_PASSWORD` secret) and the network is already confined to the private overlay - protected mode exists to stop an accidentally-unauthenticated instance being reachable from anywhere, which doesn't apply here since both of the conditions it guards against are independently already covered.

**Every node defers to Sentinel on startup, rather than any one node hardcoding itself as master.** Each of `redis-master`, `redis-replica1`, `redis-replica2` and `redis-replica3` runs the same shape of startup logic: query each Sentinel in turn for who it currently considers the master (`SENTINEL get-master-addr-by-name redis-master`), and if one answers with a master that isn't itself, start as `--replicaof` that node - only falling back to the historical static topology (`redis-master` seeds as a plain master; the others target `redis-master` directly) if no Sentinel can be reached or none has an opinion yet, which is only ever true on a genuinely fresh cluster.

This matters because Sentinel's failover promotion happens at the Redis protocol level, live, without restarting any container - but a container restart (a crash, a redeploy, `docker service update --force`) always re-runs whatever is written in the compose file. A static, unconditional `redis-master` command with no `--replicaof` at all would mean: after Sentinel has genuinely promoted a different node to master following a real failure, the *original* `redis-master` service could later restart and declare itself master all over again with its own old data - a second, independent master directly contradicting whatever Sentinel and the rest of the cluster now agree is authoritative. Querying Sentinel first closes that specific gap - every node's actual role after any restart reflects what the cluster currently believes, not what the compose file assumed when it was first written.

**`redis-master`'s volume is NAS-backed (`/mnt/redis`) while the three replicas use local, Swarm-managed volumes** (`redis-replicaN-data`) - and this is purely a backup decision, not a role/failover one, as startup role resolution is Sentinel-driven for all four. Moving that one node's AOF file off the host and onto NAS gives a further, independent layer of backup for the data beyond in-cluster replica redundancy itself - the same durability-independence reasoning as pgBackRest's repository above, applied to Redis. The three replicas deliberately don't need this: their entire purpose is live redundancy, and any one of them can always fully re-sync from whichever node Sentinel currently considers master, so paying NAS latency for volumes that exist to be disposable and rebuildable would be pure overhead with no corresponding benefit.

**Memory and disk.** `--maxmemory` is set on every node by `RESP_MEMORY` in `.env`, 8g unless set, with `maxmemory-policy noeviction`: the queue lists and the cache payload are never evicted, and at the limit a write is refused with an error instead. Size the memory of each node, and so `RESP_MEMORY`, for the whole of the longest outage the [message queues](../../../Concepts/Architecture/index.html#message-queues) are to ride out, as Redis holds every key in memory: about 14 KB of memory for each transaction held while the database is down, which is about 440 GB for three days at 120 transactions a second, on every node, as each replica holds the same. The append only file is rewritten in the background (`auto-aof-rewrite-percentage 200`, `auto-aof-rewrite-min-size 256mb`), so size its volume at a small multiple of the memory in use. Invocations continue while the database is unavailable, as set out in [During a Database Outage](../../../Concepts/Architecture/index.html#during-a-database-outage), but an application instance cannot start, so do not restart instances during a database outage. Watch free memory, `used_memory` against `maxmemory`, and the free space and growth of the volume.

**Garnet.** Garnet is not supported and the compose files do not deploy it; see [Garnet](../../../Concepts/Architecture/index.html#garnet). The RESP orchestrator is the part of the product that forms and fails over a Garnet cluster, in place of Sentinel, and is for Garnet clusters only: it is off by default, set off in the compose files and unsupported.

## Why background processing runs on one instance

`jube-jobs` is the only service with `EnableMigration`, `EnableReprocessing`, `EnableSanctionLoader`, `CachePruneServer`, `EnableTtlCounter`, `EnableSearchKeyCache` and `EnableCasesAutomation` all set to `True`; `jube-api` and `jube-ui` have every one of those `False`. This isn't an oversight - several of these are documented as safe to run on only one instance at a time (see [Environment Variables](../../../Concepts/EnvironmentVariables/index.html)), and letting every scaled `jube-api`/`jube-ui` replica also run background processing would mean N copies of the same job racing each other. `jube-jobs` is deployed as a singleton for exactly this reason; `jube-api`/`jube-ui` are the stateless, horizontally-scaled request handlers. `EnableNotification` is not in that list: it stays `True` on every service, so `jube-api` and `jube-ui` also consume the RabbitMQ notification queue alongside `jube-jobs`, and the consumers share the queue safely. Set it to `False` on a service that must not consume notifications.

## Building and Distributing Images

`Jube.Cluster/build-images.sh` automates the six builds below, tagging each image with the current git HEAD's short SHA automatically (rather than you filling in `<sha>` by hand) and writing the tags straight into `Jube.Cluster/.env` (if it already exists). Run it from anywhere - it locates the repo root itself:

```bash
Jube.Cluster/build-images.sh
```

Each of the six images is also saved with `docker save` straight after building, collected under `Jube.Cluster/Images/` (gitignored - the tarballs are too large to push to git) as `<image>:<sha>.tar`, matching the tags just written to `.env`. Pass `--no-save` to build without saving, or `--no-env` to leave `.env` alone:

```bash
Jube.Cluster/build-images.sh --no-save
```

`jube-otel-listener` is one of the six despite being only a throwaway local OTLP receiver for manual testing, because `docker-compose.yml` deploys it unconditionally (`replicas: 1`, not gated behind any `EnableOpenTelemetry` flag) - without its image, that service has nothing to run and sits failing in `docker service ls`.

> If you don't need OpenTelemetry testing, the simpler fix is commenting out the `jube-otel-listener` service in `docker-compose.yml` entirely rather than building and distributing an image you'll never point anything at - and then dropping it from the manual commands below.

`jube.etcd` wraps the stock `quay.io/coreos/etcd` binaries with an entrypoint that bootstraps etcd's own username/password auth once, idempotently, on every node's own startup - see [Software Inventory](../SoftwareInventory/index.html#consensus--coordination). Its build context is `Jube.Cluster/etcd`, not the repo root, since it doesn't need to `COPY` any Jube project files.

`jube.patroni` must be built from a Dockerfile pinning Patroni 4.0.11/4.1.1 or newer. Older Patroni cannot talk to an auth-enabled etcd at all, for the reason set out under [Database & backup](../SoftwareInventory/index.html#database--backup).

`jube.r` is the sandboxed R server in which R scripts are executed, reached by Jube over `RServerUrl`. Like `jube.etcd`, its build context is its own directory, `Jube.R`, not the repo root.

To build manually instead, from the root of the repository (`Jube.Cluster/patroni/Dockerfile` has no `-f`-implied default, so it needs one just like the others):

```bash
docker build --no-cache -f Jube.Cluster/etcd/Dockerfile -t jube.etcd:<sha> Jube.Cluster/etcd
docker build --no-cache -f Jube.Cluster/patroni/Dockerfile -t jube.patroni:<sha> .
docker build --no-cache -f Jube.App/Dockerfile -t jube.app:<sha> .
docker build --no-cache -f Jube.Monitoring/Dockerfile -t jube.monitoring:<sha> .
docker build --no-cache -f Jube.OpenTelemetryListener/Dockerfile -t jube.opentelemetrylistener:<sha> .
docker build --no-cache -f Jube.R/Dockerfile -t jube.r:<sha> Jube.R
```

`jube.app` is built from the repository root with the committed RAG corpus in the context: the Dockerfile copies `Jube.App/Rag/Corpus` into its own layer at `/app/Rag/Corpus` and runs the ordinary corpus step, which never embeds and makes no network call. For a release add `--build-arg RagStrictCurrent=true --build-arg RagStrictVectors=true`, so the build fails with `JUBERAG002` when the corpus is not current for the sources and with `JUBERAG001` while any vector is pending; the release workflow does this and sets `SOURCE_DATE_EPOCH` and `rewrite-timestamp=true` so the corpus layer has the same digest each time. See [the RAG corpus](../../../AskJooby/RagCorpus/Operating/index.html#the-container-image).

Save each image to a tar file, collected under `Jube.Cluster/Images/` (the same directory `build-images.sh` uses, and gitignored for the same reason - the tarballs are too large to push to git):

```bash
docker save -o Jube.Cluster/Images/jube.etcd:<sha>.tar jube.etcd:<sha>
docker save -o Jube.Cluster/Images/jube.patroni:<sha>.tar jube.patroni:<sha>
docker save -o Jube.Cluster/Images/jube.app:<sha>.tar jube.app:<sha>
docker save -o Jube.Cluster/Images/jube.monitoring:<sha>.tar jube.monitoring:<sha>
docker save -o Jube.Cluster/Images/jube.opentelemetrylistener:<sha>.tar jube.opentelemetrylistener:<sha>
docker save -o Jube.Cluster/Images/jube.r:<sha>.tar jube.r:<sha>
docker save -o Jube.Cluster/Images/redis.tar redis:7-alpine
docker save -o Jube.Cluster/Images/haproxy.tar haproxy:2.8
```



Zip the whole `Jube.Cluster/Images/` directory (after resetting permissions - see [File System](#file-system) below, and removing any `.git`/IDE directories) with a date, name or version in the archive name, and distribute it to every node.

This tar-file distribution, rather than pushing to a private registry, is the standard approach where the cluster's network cannot reach an external registry (an air-gapped or tightly firewalled deployment, which is common for on-premises AML/fraud infrastructure at a regulated institution). The operational cost is real and worth understanding before choosing it: every image update is a manual build-save-copy-load cycle across every node, rather than a single `docker service update --image registry/jube.app:tag`, so version drift between nodes is a risk this process has to actively guard against (see the `docker images` verification step below). Where the network allows it, a private registry (Harbor, a cloud provider's container registry, or similar) removes this manual step entirely and should be preferred.

## First Time Setup

### NAS Permissions

The mount needs to be accessible to containers under SELinux enforcing, which means the share needs `container_file_t` context. For example:

| Share            | Mount path                 | Owner (uid:gid) | Mode   |
|------------------|----------------------------|-----------------|--------|
| pgBackRest repo  | `/var/lib/pgbackrest/repo` | `70:70`         | `0750` |
| pgBackRest spool | `/var/spool/pgbackrest`    | `70:70`         | `0750` |
| Redis data       | `/data`                    | `999:999`       | `0750` |

```
# pgBackRest
<share_path>  (rw,all_squash,anonuid=70,anongid=70)

# Redis
<share_path>  (rw,all_squash,anonuid=999,anongid=999)
```

The Patroni entrypoint handles initialisation of its own directories automatically:

```
container starts as root
  └─ /var/lib/pgbackrest/repo/.initialized absent?
       └─ mkdir -p, chown postgres:postgres, chmod 750, touch .initialized
  └─ /var/spool/pgbackrest/.initialized absent?
       └─ mkdir -p, chown postgres:postgres, chmod 750, touch .initialized
  └─ su-exec postgres patroni ...
```

Redis writes its own `/data` directory internally; no init script is required for it. `redis-master` mounts `/mnt/redis`, which is why that directory must exist and be owned by uid 999.

The bind-mounted directory still needs to be owned/writable by the right user before the first container start - pre-create it on each host:

```bash
sudo mkdir -p /mnt/pgbackrest
sudo chown 70:70 /mnt/pgbackrest
sudo chcon -Rt container_file_t /mnt/pgbackrest

# Redis
sudo mkdir -p /mnt/redis
sudo chown 999:999 /mnt/redis
sudo chcon -Rt container_file_t /mnt/redis
```


### TLS offloading

HAProxy's intended place in a deployment is the edge: receiving the traffic of clients and integrating systems, offloading TLS and balancing the requests across the Jube instances. As shipped, `Jube.Cluster/haproxy/haproxy.cfg` binds plain HTTP on 5001 (`jube_ui`) and 5002 (`jube_api`), holds no certificate, and sets `X-Forwarded-Proto: https` on what it forwards, hence it assumes that TLS is terminated in front of it or that you add it. To terminate TLS in HAProxy, have a certificate issued by your organisation's certificate authority, mount it into the `haproxy` service, and add `ssl crt <path to the PEM file>` to the `bind` line of each frontend:

```text
frontend jube_ui
bind *:5001 ssl crt /usr/local/etc/haproxy/ssl/jube-ui.pem
```

Treat the HAProxy configuration as production configuration under version control alongside the rest of this deployment, rather than something edited by hand on a host.

Inside the Swarm network the cluster also uses HAProxy for one other job: application containers reach Postgres through it, on `haproxy:5432` (read and write) and `haproxy:5433` (read only), so that it follows the current primary. The cache does not go through it.

### Creating Secrets

Every credential the cluster needs - Postgres passwords, the cache password (`RESP_PASSWORD`), `JWTKey`, `PasswordHashingKey`, `ApiHmacKey`, `ElementSymmetricEncryptionKey`, `CaseSimilarityHashingKey`, the RSA keypair for `PasswordAsymmetricEncryption`, etcd's own `ETCD_ROOT_PASSWORD`/`PATRONI_ETCD3_PASSWORD`, and `RESP_ORCHESTRATOR_ETCD_PASSWORD` - is generated locally and loaded into Docker Swarm's own secret store (`docker secret create`), never written into `docker-compose.yml` or an Environment Variable directly. For the Jube application services, Jube's own `[@Key@]` tokenisation (see [Environment Variables](../../../Concepts/EnvironmentVariables/index.html)) resolves each Environment Variable's `[@SECRET_NAME@]` placeholder against the mounted secret file at container start, so the secret value itself is never visible in `docker service inspect`, container environment listings, or this compose file. This list is just what this particular cluster deployment happens to need, not a fixed or hardcoded set - Jube's tokenisation is entirely free-form (see [Environment Variables](../../../Concepts/EnvironmentVariables/index.html)), so wiring in an additional secret for a new Environment Variable is just adding it to the `secrets:` block below, mounting it on the relevant service, and referencing `[@ITS_NAME@]` from that variable's value - no code change involved.

`haproxy.cfg` itself needs no secret at all - `jube_ui` and `jube_api` are both plain load-balanced backends with no session affinity, since the Watcher live feed (Server-Sent Events, fanned out to every node via the publish and subscribe of the cache) no longer needs a client pinned to one node the way its old SignalR hub connection did, so there is no `dynamic-cookie-key` or equivalent left to template a secret into.

`ETCD_ROOT_PASSWORD` and `PATRONI_ETCD3_PASSWORD` are a second pattern again, since neither etcd nor Patroni is a Jube .NET process and so neither can use `[@Key@]` tokenisation either. Both the `jube.etcd` and `jube.patroni` images bake in their own small bash `load_secret` function in their Dockerfile-generated entrypoint scripts, which reads `/run/secrets/<NAME>` directly and `export`s it as a plain environment variable before handing off to the real process - Patroni auto-maps `PATRONI_ETCD3_PASSWORD` onto its own `etcd3.password` config the same way it already does for `PATRONI_ETCD3_HOSTS`, and etcd's entrypoint reads `ETCD_ROOT_PASSWORD`/`PATRONI_ETCD3_PASSWORD` directly to bootstrap its own auth (see [Software Inventory](../SoftwareInventory/index.html#consensus--coordination)). The Redis and Sentinel services are of this second pattern too, each reading `/run/secrets/RESP_PASSWORD` in its own entrypoint.

That `export` only ever reaches the process the entrypoint hands off to, which is not where an operator works. `docker exec` gives a shell the container's *configured* environment - `PATRONI_ETCD3_USERNAME=patroni` from the compose file below - and nothing the entrypoint exported at runtime, so a bare `patronictl` binary run from such a shell has a username and no password: python-etcd warns `Username provided without password, both are required for authentication` and Patroni then fails every one of the five endpoints, which an auth-enabled etcd reports as `etcdserver: user name is empty`. The `jube.patroni` image therefore ships `/usr/local/bin/patronictl`, a wrapper ahead of the real `/opt/patroni/bin/patronictl` on `PATH` that sources the image's single `load_secret` definition (`/usr/local/lib/patroni-secrets.sh`, shared with the entrypoint) and then hands off. Nothing you type changes - `patronictl` in a `docker exec` shell simply authenticates, and so does every `patronictl` command in this runbook. Patroni patches its `PATRONI_*` environment variables over whatever the configuration file says, so the credential applies whether or not `-c /etc/patroni.yml` is passed; the image also sets `PATRONICTL_CONFIG_FILE=/etc/patroni.yml`, because `patronictl` reads that variable rather than the `PATRONI_CONFIG_FILE` the daemon is given, and without it a bare `patronictl list` looks for a `~/.config/patroni/patronictl.yaml` that no container has. `Jube.Tests/Cluster/ClusterPatroniImageTests.cs` asserts that contract against the Dockerfile: the wrapper ahead of the real binary on `PATH`, both entry paths loading their secrets from one definition, and the `patronictl` default configuration file matching the one the container is actually given.

`RESP_ORCHESTRATOR_ETCD_PASSWORD` belongs to the etcd user `jube-resp-orchestrator`, which has `readwrite` on the prefix `/jube/resp-orchestrator/` through the role `jube-resp-orchestrator-role` and nothing else. The etcd entrypoint creates both when the secret is mounted, whether or not authentication is already on. Only a Garnet cluster with `EnableRespOrchestrator=True` uses it, and the shipped compose files do not mount it on the application services. Such a service uses it as `RespOrchestratorEtcdUsername` and `RespOrchestratorEtcdPassword=[@RESP_ORCHESTRATOR_ETCD_PASSWORD@]`.

`PATRONI_ETCD3_PASSWORD` is the one secret that spans both patterns, because Patroni is not the only etcd client here. Every Jube service running the engine (`EnableEngine=True` - `jube-api` and `jube-jobs`) polls etcd for member and health status and reads Patroni's DCS history key, for the Infrastructure Health Metrics pages. Those services therefore mount the same secret and reach it the ordinary `[@Key@]` way, through `EtcdClientUsername=patroni` and `EtcdClientPassword=[@PATRONI_ETCD3_PASSWORD@]`. Reusing Patroni's own scoped credential rather than issuing a second one keeps the etcd role list to what Patroni already needs; the samplers only read. Leave either variable off a service that runs the engine and its etcd samplers fall back to unauthenticated calls, which an auth-enabled etcd rejects - the pages then stay empty with nothing logged, which is why `Jube.Tests/Cluster/ClusterComposeSecretTests.cs` asserts the pairing directly against this compose file.

Any secret created outside this process - for example, a client-provided key received over email or another channel that isn't end-to-end secure - should still be rotated into `docker secret create` rather than left as a plain Environment Variable, for the same reason: once it's a Swarm secret, it's no longer readable from the running service's inspected configuration.

### On All Nodes

From the cluster directory (`Jube.Cluster/`, where the distributed archive's `Images/` folder lands), load images **on every host**:

```bash
docker load -i Images/jube.etcd:<sha>.tar
docker load -i Images/jube.patroni:<sha>.tar
docker load -i Images/jube.app:<sha>.tar
docker load -i Images/jube.monitoring:<sha>.tar
docker load -i Images/jube.opentelemetrylistener:<sha>.tar
docker load -i Images/jube.r:<sha>.tar
docker load -i Images/redis.tar
docker load -i Images/haproxy.tar
docker load -i Images/redis.tar
```

Verify the images are present, and that no stale images/volumes remain from a previous version:

```bash
docker images
docker volume ls
docker volume rm <image>  # if a stale one exists
```

Open the firewall ports Swarm needs **on every host**, including its overlay-network encryption protocols:

```bash
sudo firewall-cmd --permanent --add-port=2377/tcp
sudo firewall-cmd --permanent --add-port=7946/tcp
sudo firewall-cmd --permanent --add-port=7946/udp
sudo firewall-cmd --permanent --add-port=4789/udp
sudo firewall-cmd --permanent --add-port=500/udp
sudo firewall-cmd --permanent --add-port=4500/udp
sudo firewall-cmd --reload
sudo systemctl restart docker
```

Run the permissions script **on every host**:

```bash
sudo chmod +x permissions-init.sh
./permissions-init.sh
```

### On Node 1 Only

Initialise the swarm:

```bash
docker swarm init --advertise-addr <node1-ip>
```

Get the manager join token:

```bash
docker swarm join-token manager
```

### On Nodes 2 and 3

Join as managers using the token from node 1:

```bash
docker swarm join --token <manager-join-token> <node1-ip>:2377
```

### Back on Node 1

Verify all nodes have joined:

```bash
docker node ls
```

Add zone labels - these are what the placement constraints below pin each Patroni/etcd/Redis instance to a distinct host:

```bash
docker node update --label-add zone=host1 <hostname1>
docker node update --label-add zone=host2 <hostname2>
docker node update --label-add zone=host3 <hostname3>
```

Validate the labels landed correctly:

{% raw %}

```bash
docker node ls -q | xargs docker node inspect -f '{{ .ID }} [{{ .Description.Hostname }}]: {{ range $k, $v := .Spec.Labels }}{{ $k }}={{ $v }} {{end}}'
```

{% endraw %}

> If running on a single host for evaluation, comment out the placement constraints in the compose file's Jube services first - otherwise Swarm has nowhere to schedule the tiebreaker role and scaling will simply fail to find an eligible host.

```yaml
      # placement:
      # constraints:
      # - node.labels.zone != $CRITICAL_HOST_TIEBREAKER
```

Create the `.env` file the compose file reads image tags and zone assignments from:

```bash
cat <<EOF > .env
ETCD_IMAGE=jube.etcd:<sha>
JUBE_IMAGE=jube.app:<sha>
PATRONI_IMAGE=jube.patroni:<sha>
JUBE_MONITORING_IMAGE=jube.monitoring:<sha>
JUBE_OTEL_LISTENER_IMAGE=jube.opentelemetrylistener:<sha>
JUBE_R_IMAGE=jube.r:<sha>
CRITICAL_HOST_1=host1
CRITICAL_HOST_2=host1
CRITICAL_HOST_3=host1
CRITICAL_HOST_4=host1
CRITICAL_HOST_TIEBREAKER=host1
EOF
```

Generate and load all secrets:

```bash
sudo chmod +x secrets-init.sh
./secrets-init.sh
```

`secrets-init.sh` is destructive by design - it prompts for confirmation, then recreates every secret from scratch (random passwords, a random `ENCRYPTION_KEY` for `ElementSymmetricEncryptionKey`, plus a fresh 4096-bit RSA keypair for `PasswordAsymmetricEncryptionPrivateKey`/`PasswordAsymmetricEncryptionPublicKey`) and loads them into Docker Swarm. Nothing it generates is written to disk in plaintext - every credential goes straight into a Docker secret, and `database.sh` (below) reads back the handful it needs from a running container's `/run/secrets/` mount rather than from a bootstrap record on disk. Because a Docker secret can never be read back out of the Swarm store once created, `secrets-init.sh` prints every generated value to the console in one labelled block at the end of the run - this is the only opportunity to capture them into a password manager or vault, so do that now, then clear the terminal's scrollback so the values don't linger in shell history either.

The public half of the RSA keypair is printed in that same block (it is not itself sensitive - only the private key needs to stay secret, and that travels through Swarm secrets/tokenisation automatically) and needs to be copied into the `PasswordAsymmetricEncryptionPublicKey` Environment Variable for `jube-api`/`jube-ui` in `docker-compose.yml` (the `CHANGE-ME-paste-public-key-printed-by-secrets-init.sh` placeholder) before the first deploy - this is the one manual step. Without it, `PasswordAsymmetricEncryption=True` (set by default in the compose file for `jube-api`/`jube-ui`) will fail to start, since [Jube refuses to start with RSA password encryption enabled and either key missing](../../../Concepts/EnvironmentVariables/index.html). The sign-in page of the user interface does not encrypt the password with that key, as [Authentication](../../../Concepts/Authentication/index.html#password-transport-hardening) describes, so with the setting True as the compose file ships it a sign-in through the user interface is refused as bad credentials, and `PasswordAsymmetricEncryption` is set to `False` on `jube-api` and `jube-ui` for the user interface to be used. `ENCRYPTION_KEY` and `PASSWORD_ASYMMETRIC_ENCRYPTION_PRIVATE_KEY` require no such manual step - both flow into `jube-api`/`jube-jobs`/`jube-ui` automatically via the `[@Key@]` Docker Secrets tokenisation pattern (see [Environment Variables](../../../Concepts/EnvironmentVariables/index.html)), the same as the passwords and `JWT_KEY`/`API_HMAC_KEY` above.

`secrets-init.sh` also prompts for the one credential it cannot generate, your inference provider's API key, and stores it as the `ASK_JOOBY_API_KEY` secret (set `AskJoobyApiKey` in the shell beforehand to skip the prompt; the answer is not echoed and is not printed in the closing block). A blank answer stores the placeholder `not-needed`, because Docker refuses empty secrets and that is what Jube sends to a keyless endpoint anyway. The secret reaches `jube-ui`, `jube-api` and `jube-jobs` as `AskJoobyApiKey=[@ASK_JOOBY_API_KEY@]`. Ask Jooby itself stays off until `EnableAskJooby` is exported as `True` before the stack deploy (`EnableAskJooby=${EnableAskJooby}` in the compose file). The embedding, reranker, validation and AI analysis keys all inherit this one key when unset, so they are overrides for a role served by a different provider and need no entry here.

## Every Deploy (Fresh or After Full Reset)

Remove any existing stack first:

```bash
sudo chmod +x remove.sh
./remove.sh
```

Deploy the stack:

```bash
sudo chmod +x deploy.sh
./deploy.sh
```

`deploy.sh` deploys `docker-compose.yml`, which is the Redis and Sentinel topology, having loaded `.env` into the shell.
Check stability:

```bash
docker service ls
```

Watch Patroni especially - wait until all four nodes show, a leader is elected, and lag is 0:

```bash
docker exec -it $(docker ps -q -f name=patroni1) patronictl -c /etc/patroni.yml list
```

Check logs if anything looks wrong:

```bash
docker service logs --follow --since 1m jube-cluster_patroni1
```

If a node doesn't come up on its own - common on a brand new cluster - force it:

```bash
docker service update --force jube-cluster_patroni1
```

Then create the pgBackRest stanza (once, on a fresh cluster) and verify it:

```bash
docker exec -u postgres $(docker ps -q -f name=patroni1) \
    pgbackrest --config=/etc/pgbackrest/pgbackrest.conf \
               --lock-path=/var/lib/postgresql/tmp/pgbackrest-lock \
               --stanza=postgres-cluster \
               stanza-create

docker exec -u postgres $(docker ps -q -f name=patroni1) \
    pgbackrest --config=/etc/pgbackrest/pgbackrest.conf \
               --stanza=postgres-cluster \
               check
```

If a Patroni node shows shutdown purely due to startup timing, force it individually - **never force two Patroni nodes at once, or you risk losing quorum**:

```bash
docker service update --force jube-cluster_patroni2
```

Verify HAProxy shows exactly **one** green server in `postgres_primary` at `http://<host-ip>:7000`.

### Getting patroni1 into the leader role

The deployment expects `patroni1` specifically to hold the leader role. Check who currently holds it, and who the current Sync Standby is - you can only promote the current Sync Standby, so getting `patroni1` into the lead sometimes takes two switchovers rather than one:

```bash
docker exec -it $(docker ps -q -f name=patroni1) patronictl -c /etc/patroni.yml list
```

If `patroni1` is not the current Sync Standby, switch leadership to whichever node is (this rotates `patroni1` into the Sync Standby slot):

```bash
docker exec -it $(docker ps -q -f name=patroni1) \
  patronictl -c /etc/patroni.yml switchover postgres-cluster \
  --leader <current-leader> --candidate <current-sync-standby> --force
```

Once `patroni1` shows as the Sync Standby, perform the final switchover to make it leader:

```bash
docker exec -it $(docker ps -q -f name=patroni1) \
  patronictl -c /etc/patroni.yml switchover postgres-cluster \
  --leader <current-leader> --candidate patroni1 --force
```

### Creating the database users

Run the least-privilege database user setup **before** scaling Jube up - `jube-api`/`jube-jobs`/`jube-ui` connect as `jube_app`/`jube_reporting`/`jube_migration`/`jube_purge` from the moment they start, and those users don't exist until this script creates them (mirroring the same `service`/`reporting` least-privilege split as the single-node [`CreateUsers.sql`](../../CreateUsers.sql) referenced from [Deploying with Docker](../../DeployingWithDocker/index.html) - `jube_migration` gets DDL rights and the `pg_read_all_settings` role, which a migration needs to read `shared_preload_libraries`, `jube_app` gets DML only (no `DELETE` on any table, because the application deletes logically everywhere), `jube_reporting` gets read-only, and `jube_purge` gets `SELECT`/`DELETE` on only the fixed list of tables `InfrastructureHealthMetricsPurgeStarter` chunk-deletes from, for `jube-jobs`'s `PurgeConnectionString`):

```bash
sudo chmod +x database.sh
./database.sh
```

`database.sh` grants on the schema that holds the application: `public` where `public."VersionInfo"` exists, and otherwise `jube`, which it creates, with the extensions in `public`. The connection strings of the stack carry `Search Path=jube,public`, which serves both. It can be run again at any time.

It also creates the account of the process engine, `fluxnova`, from the secret `FLUXNOVA_DB_PASSWORD`, and the schema `fluxnova` that the account owns. The stack does not run the engine. An engine deployed beside the cluster connects as `fluxnova` with `SPRING_DATASOURCE_URL=jdbc:postgresql://haproxy:5432/postgres?currentSchema=fluxnova`, and creates and owns its tables. The two sides are walled off: `fluxnova` holds no right on the tables of Jube, and none of the `jube_*` accounts holds a right on the schema `fluxnova`.

Scale up `jube-jobs` first, since it runs the database migration on startup:

```bash
docker service scale jube-cluster_jube-jobs=1
```

Watch its logs until migration completes - a welcome message with no .NET exceptions:

```bash
docker service logs -f jube-cluster_jube-jobs
```

Only then scale up the application tier:

```bash
docker service scale jube-cluster_jube-api=4 jube-cluster_jube-ui=4
```

Watch both come up cleanly the same way:

```bash
docker service logs -f jube-cluster_jube-api
docker service logs -f jube-cluster_jube-ui
```

Navigate to `http://<host-ip>:5001`.

> `jube-jobs`, `jube-api` and `jube-ui` are all defined with `replicas: 0` in the compose file, and the application tier is scaled up manually only after migration succeeds - deliberately, so a fresh deployment can never race the application tier against an unmigrated schema.

Run a full backup to validate the NAS mount is actually working end to end, not just mounted:

```bash
# Find the primary
docker ps | grep patroni1

# Full backup, skipping WAL verification (busy cluster, WAL is archived separately anyway)
docker exec -it <container-id> pgbackrest --stanza=postgres-cluster --archive-check=n --archive-timeout=60 --type=full backup

# Watch progress
docker exec -it <container-id> ps aux | grep pgbackrest
```

Browse the NAS separately to confirm that the append only file of `redis-master` are landing there too, under `/mnt/redis`.

Nothing further to clean up here - `secrets-init.sh` never wrote credentials to disk, so there is no bootstrap record to shred.

## Long upgrade migrations

One migration can take a long time on a large installation: the Archive Key upgrade walks the whole of the `Archive` table once. The application does not start until it has finished, it writes its progress to the application log as it goes, and if it is interrupted it resumes where it stopped when the application is started again, so roll out a version that carries it one node at a time and allow for the migration role's session to run for as long as it needs. Stop every other node that writes to the database first. What it does, and what drives how long it takes, is described in [Upgrading](../../Upgrading/index.html#archive-key-history).

## Adding RESP high availability to an existing cluster

This section is for a Garnet cluster only, which is not supported, as the RESP orchestrator is off by default and the compose files set `EnableRespOrchestrator=False`. A Garnet cluster that is already running needs one new secret and one new etcd user before the application instances can take over the management of Garnet. Follow these steps in order, from a manager node.

1. Create the one new secret. Do not run `secrets-init.sh` again, as it recreates every secret. Keep the value in your password manager.

    ```bash
    RESP_ORCHESTRATOR_ETCD_PASSWORD=$(openssl rand -hex 24)
    printf '%s' "$RESP_ORCHESTRATOR_ETCD_PASSWORD" | docker secret create RESP_ORCHESTRATOR_ETCD_PASSWORD -
    ```

2. Rebuild the etcd and Jube images with `build-images.sh`, load them on every node and update `ETCD_IMAGE` and `JUBE_IMAGE` in `.env`.

3. Update etcd one member at a time, before any stack deploy. A plain `docker stack deploy` can restart all five at once and lose quorum.

    ```bash
    docker service update --detach=false \
      --image <new etcd image> \
      --secret-add RESP_ORCHESTRATOR_ETCD_PASSWORD \
      jube-cluster_etcd1
    ```

    Check health before moving on to `etcd2`, and so on to `etcd5`. In a shell on an etcd container, with `ETCDCTL_USER` set as in [etcd Storage Quota and NOSPACE Recovery](#etcd-storage-quota-and-nospace-recovery):

    ```bash
    etcdctl endpoint health --cluster
    etcdctl endpoint status --cluster --write-out=table
    ```

4. Remove the `garnet-cluster-manager` service from the running stack, which a deploy does not do by itself, so that only the orchestrator acts on the cache:

    ```bash
    docker service rm jube-cluster_garnet-cluster-manager
    ```

5. Deploy the stack with the new compose file. The orchestrator adopts the existing primary. Until at least two application instances are running it, a lost primary is not replaced.

A deployment with Helm brings its own etcd. Set `env.common.EtcdEndpoints` to its client endpoints, create there the role and user with `readwrite` on the prefix `/jube/resp-orchestrator/`, put the password in the Secret as `RESP_ORCHESTRATOR_ETCD_PASSWORD`, and set `respOrchestrator.enabled` to `true`.

## Forcing a Compose Change to Apply

Swarm diffs the running service spec against the new compose file and only updates what changed - occasionally it decides nothing has changed when something has, and silently skips the update.

Check what the running service actually has:

```bash
docker service inspect jube-cluster_<service> --pretty
```

Force Swarm to re-evaluate the whole compose spec:

```bash
docker stack deploy --with-registry-auth -c docker-compose.yml jube-cluster
```

Force a specific service, optionally busting the image cache:

```bash
docker service update --force jube-cluster_<service>
docker service update --force --image <image>:latest jube-cluster_<service>
```

## Changing a Postgres Parameter on an Already-Bootstrapped Cluster

Editing `bootstrap.dcs.postgresql.parameters` in `patroni/patroni{1,2,3,4}.yml` and redeploying the image does **nothing** on a cluster that already exists. Patroni's container entrypoint just execs `patroni /etc/patroni.yml` - there is no reconciliation step anywhere in this repo that pushes file changes into the DCS. Patroni only ever reads `bootstrap:` once, the very first time it initialises a brand-new cluster in etcd; every later container start reads the config already stored in etcd instead and ignores the file's `bootstrap` section entirely. Editing these files is still correct and worth keeping in sync - it is what a future from-scratch bootstrap (disaster recovery, a new environment) will use - it just isn't how you change a parameter on the cluster you're already running.

For that, push the change into the DCS directly with `patronictl edit-config`, from any running Patroni container:

```bash
# -p is shorthand for postgresql.parameters.<key>=<value>; repeat it per parameter.
# --force skips the interactive confirmation prompt.
docker exec -it $(docker ps -q -f name=patroni1) \
    patronictl -c /etc/patroni.yml edit-config \
    -p shared_preload_libraries=pg_stat_statements \
    -p pg_stat_statements.track=all \
    -p pg_stat_statements.max=10000 \
    --force postgres-cluster
```

Confirm it landed and see which members now need a restart to actually pick it up:

```bash
docker exec -it $(docker ps -q -f name=patroni1) patronictl -c /etc/patroni.yml list postgres-cluster
```

`shared_preload_libraries` is postmaster-context - Patroni marks every member "pending restart" but keeps serving traffic on the old value until each is actually restarted. Restart replicas first, one at a time, and the current leader last and deliberately - restarting the leader forces a failover:

```bash
docker exec -it $(docker ps -q -f name=patroni1) patronictl -c /etc/patroni.yml restart postgres-cluster <replica-member>
# ...repeat for every replica, then finally:
docker exec -it $(docker ps -q -f name=patroni1) patronictl -c /etc/patroni.yml restart postgres-cluster <leader-member>
```

Verify the live value once every member is back:

```bash
docker exec -it $(docker ps -q -f name=patroni1) su-exec postgres psql -U postgres -c "SHOW shared_preload_libraries;"
```

Ordering trap: `CREATE EXTENSION IF NOT EXISTS pg_stat_statements;` alone would **not** catch a missed restart - it succeeds either way, since it only registers catalog objects; the underlying shared-memory hook it actually needs is only wired up at postmaster start via `shared_preload_libraries`, so without it you'd get a silently dead extension and a confusing failure later, the first time something queries the view. The migration (`AddImplicitAsyncRecallAndTimeoutFeatures`) guards against exactly this: its very first statement checks `current_setting('shared_preload_libraries')` and raises an explicit error if `pg_stat_statements` isn't in it, before anything else in that migration runs. So if `jube-jobs` reaches this migration before the rolling restart above has happened, the whole migration fails loudly and cleanly instead - do the `edit-config` + rolling restart first, and only then (re)deploy or let `jube-jobs` pick up the pending migration.

## etcd Storage Quota and NOSPACE Recovery

Every etcd service in both compose files runs with an 8GB backend quota (`ETCD_QUOTA_BACKEND_BYTES`) and periodic auto-compaction keeping one hour of history (`ETCD_AUTO_COMPACTION_MODE`, `ETCD_AUTO_COMPACTION_RETENTION`).

When a member's database reaches the quota, etcd raises a `NOSPACE` alarm and the whole cluster refuses writes. Patroni then cannot hold its leader lock or fail over. The alarm stays until it is disarmed, even after space has been made available.

The [First responder](../../../Configuration/Administration/FirstResponder/) report names this as `EtcdAndPatroni.EtcdNoSpaceAlarm`, and warns beforehand with `EtcdAndPatroni.EtcdDatabaseBytes` once a member database reaches 1.5GiB. A report is stored in Postgres, so it may not be possible to run one while the cluster has no primary; the early warning is the one to act on.

All commands run on a Swarm node. `docker exec` only reaches containers on the node it is run on, so open the shell on the node hosting the member named.

Open a shell in an etcd container and authenticate:

```bash
docker exec -it $(docker ps -qf "name=jube-cluster_etcd1") bash
export ETCDCTL_USER="root:$(cat /run/secrets/ETCD_ROOT_PASSWORD)"
```

Confirm the alarm and the database sizes:

```bash
etcdctl alarm list
etcdctl endpoint status --cluster --write-out=table
```

Check that each etcd host has free disk space and memory for a database of up to 8GB.

Apply the settings from a manager node, one member at a time. A `docker stack deploy` is not used here, because it updates all five etcd services at once and loses quorum.

```bash
docker service update --detach=false \
  --env-add ETCD_QUOTA_BACKEND_BYTES=8589934592 \
  --env-add ETCD_AUTO_COMPACTION_MODE=periodic \
  --env-add ETCD_AUTO_COMPACTION_RETENTION=1h \
  jube-cluster_etcd1
```

Before moving on to `etcd2`, and so on to `etcd5`, check that `etcdctl endpoint status --cluster --write-out=table` lists all five members with a leader. `etcdctl endpoint health` reports every member unhealthy while the alarm is raised, so it is not the test at this stage.

With all five members updated, disarm the alarm and verify:

```bash
etcdctl alarm disarm
etcdctl alarm list
etcdctl endpoint health --cluster
etcdctl endpoint status --cluster --write-out=table
```

Then check that Patroni has a leader:

```bash
docker exec -it $(docker ps -qf "name=jube-cluster_patroni1") patronictl list
```

Patroni normally recovers without intervention. If a member does not, restart it from a manager node, replicas first and one at a time:

```bash
docker service update --force jube-cluster_patroni2
```

Compaction frees space inside the database for reuse, but does not shrink the file. To shrink it, defragment outside the incident, one member at a time, as a member does not serve requests while it is being defragmented:

```bash
etcdctl --endpoints=http://etcd1:2379 defrag
```

## Full Reset of Corrupted Swarm State

```bash
docker stack rm jube-cluster
sleep 15
docker swarm leave --force
docker network prune -f
sudo rm -rf /var/lib/docker/swarm
sudo systemctl restart docker
docker swarm init --advertise-addr <node1-ip>
docker stack deploy -c docker-compose.yml jube-cluster
```

## Port Map

### Host-Exposed Ports

| Port   | Service        | Reachable via            | Exposed?    | Reason                               |
|--------|----------------|--------------------------|-------------|--------------------------------------|
| `7000` | HAProxy Stats  | haproxy                  | ✅ Always   | Ops monitoring dashboard             |
| `5001` | Jube UI        | jube-ui                  | ✅ Always   | Web interface                        |
| `5002` | Jube API       | jube-api                 | ✅ Always   | Public API (maps to 5001 internally) |

HAProxy listens on `5432` (PostgreSQL read-write, routed to the Patroni leader) and `5433` (read-only, routed to the replicas), yet the compose file publishes neither to the host: application services on the Swarm network reach Postgres via `haproxy:5432` and `haproxy:5433`, and an operator reaches it with `docker exec` into a Patroni container, as in the sections above.

Unlike Postgres, the cache has no host-published port and no HAProxy entry at all in this topology - clients (including Jube itself) enter through the Sentinel port, from inside the overlay network, matching the connection pattern described in [Architecture Overview](#architecture-overview).

Port `7000` (HAProxy stats) is an ops/diagnostic dashboard with no authentication layer of its own. This deployment assumes it is reachable only from a private management network or VPN, never from the open internet. If that doesn't hold for your network, put a reverse proxy with authentication in front of HAProxy stats, or firewall it to known management IPs, before exposing the cluster more broadly.

### Production hardening: mock endpoints

The compose files in `Jube.Cluster` set `EnableMockEndpoints=False` on jube-ui, jube-api and jube-jobs, so the anonymous HTTP Adaptation test doubles under `/api/MockHttpAdaptation/*` are not mapped. The mock RSA MFA verifier at `/api/Mfa` additionally needs `EnableMockMfaEndpoint=True`, which defaults to False and must stay False in production. The demonstration example model's adaptation targets a mock endpoint, so on a cluster either repoint or disable it. See [Environment Variables](../../../Concepts/EnvironmentVariables/index.html).

### Internal-Only Ports

| Port    | Service           | Reason                                                                                                                         |
|---------|-------------------|--------------------------------------------------------------------------------------------------------------------------------|
| `2379`  | etcd client API   | Cluster consensus - no external access needed; client auth is mandatory regardless (see above)                                 |
| `2380`  | etcd peer traffic | etcd-to-etcd peering only                                                                                                      |
| `5432`  | Patroni direct    | Application traffic must flow through HAProxy                                                                                  |
| `8008`  | Patroni REST API  | HAProxy health checks only                                                                                                     |
| `6379`  | Redis             | Redis direct, not used by clients, which enter through Sentinel                                                                |
| `26379` | Redis Sentinel    | Sentinel-to-Sentinel coordination, and the entry point Jube's Sentinel-aware Redis client connects to                          |

## Health Checks

**PostgreSQL (Patroni)** - HAProxy polls port 8008 every 3s:

- `GET /primary` → 200 OK → eligible for the `postgres_primary` backend.
- `GET /replica` → 200 OK → eligible for the `postgres_replicas` backend.
- Anything else → marked down after 3 consecutive failures; existing sessions on that server are terminated immediately on mark-down, rather than left to drain, since a demoted primary must stop taking writes at once.
- 2 consecutive successes → marked back up.

**Patroni container health** (Docker Swarm's own healthcheck) - polls `/health` on port 8008 every 10s with a 5s timeout, failing after 3 retries (the `HEALTHCHECK` of `Jube.Cluster/patroni/Dockerfile`). `/health` returns 200 as long as the Patroni process is running, regardless of replication state - it answers "is this container worth restarting", not "is this node the primary".

**Redis** - Sentinel probes the master and promotes a replica when a quorum of the five Sentinels agree that it is down. Ask a Sentinel which node is the master with `SENTINEL get-master-addr-by-name redis-master` on port `26379`.

**Redis** - Sentinel monitors `redis-master` directly: `sentinel monitor redis-master redis-master 6379 3` (quorum of 3), `down-after-milliseconds 5000`, `failover-timeout 60000`.

## Diagnostics: General

```bash
# All services and replica counts
docker service ls

# Why a service won't start
docker service ps --no-trunc jube-cluster_<service>

# Live logs for a service, or by task ID
docker service logs -f jube-cluster_<service>
docker service logs <task-id>

# Patroni cluster state
docker exec -it $(docker ps -q -f name=patroni1) patronictl -c /etc/patroni.yml list

# HAProxy stats
http://localhost:7000

# Shell into a container as root
docker exec -it -u root <container-id> /bin/sh

# Network tools on Alpine-based containers
apk add --no-cache busybox-extras
```

## Diagnostics: SELinux

```bash
# Recent denials, optionally filtered to a service
sudo ausearch -m AVC -ts recent
sudo ausearch -m AVC -ts recent | grep sentinel

# Check a file's SELinux label
ls -laZ <cluster-directory>/redis/sentinel1/sentinel.conf

# Temporarily disable, to confirm SELinux is the cause - then re-enable
sudo setenforce 0
sudo setenforce 1
```

The two commands naming Sentinel are examples for Redis.

> Always re-enable SELinux after testing. If disabling it fixes the issue, run the permissions script to apply the correct labels rather than leaving SELinux disabled - the permissions script exists specifically so this is never a live tradeoff.

## Diagnostics: Volumes

```bash
docker volume ls
docker volume ls -f dangling=true
docker volume inspect jube-cluster_etcd1_data
docker volume rm jube-cluster_etcd1_data
docker volume rm $(docker volume ls -f name=jube-cluster -q)
docker volume prune
```

## Diagnostics: Network

{% raw %}

```bash
# Overlay networks
docker network ls --filter driver=overlay
docker network inspect jube-cluster_jube-cluster
docker network prune -f

# DNS resolution from inside a container
docker exec -it $(docker ps -q -f name=patroni1) nslookup etcd1
docker exec -it $(docker ps -q -f name=patroni1) cat /etc/resolv.conf

# Docker daemon errors, including network allocation failures
journalctl -u docker -n 50 --no-pager

# Firewall and host networking
sudo firewall-cmd --list-ports
ip addr show

# A container's internal overlay IP
docker inspect -f '{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}' <container-id>
```

{% endraw %}

> Containers are reachable via the published host IP and port. Internal `10.x.x.x` overlay addresses are not routable from the host - always use the published host port, not the overlay IP, when connecting from outside a container.

## Diagnostics: Swarm Cluster Membership

```bash
docker node ls
docker node inspect <hostname> --pretty
docker swarm join-token manager
docker swarm join-token worker
docker node update --availability drain <hostname>   # before maintenance
docker node update --availability active <hostname>  # after maintenance
docker node promote <hostname>
```

## Diagnostics: Failover Testing

```bash
docker ps | grep patroni

# Simulate a hard failure
docker kill <container-id>

# Simulate a slow/unresponsive node, and recover from it
docker pause <container-id>
docker unpause <container-id>

# Manually trigger a Patroni failover
docker exec -it $(docker ps -q -f name=patroni1) \
    patronictl -c /etc/patroni.yml failover postgres-cluster

# Reinitialise a single bad node without cluster downtime
docker exec -it $(docker ps -q -f name=patroni1) \
    patronictl -c /etc/patroni.yml reinit postgres-cluster <member>
```

## File System

Reset the deployment directory back to sane, predictable permissions after a `chmod`/`chown` mishap:

```bash
sudo chown -R <deploy-user>:<deploy-user> <cluster-directory>
sudo find <cluster-directory> -type d -exec chmod 755 {} \;
sudo find <cluster-directory> -type f -exec chmod 644 {} \;
sudo find <cluster-directory> -name "*.sh" -exec chmod 755 {} \;
```

## Total Postgres Password Wipeout Recovery

If every Postgres credential is genuinely lost (not merely rotated), the local Unix socket accepts `trust` authentication from the container's own `postgres` user - this is a last-resort local-access-only recovery path, not a routine operation:

```bash
docker exec -it $(docker ps -q -f name=patroni1) su-exec postgres psql -U postgres
```

## Notes

- Never pre-create Docker networks manually - always let the stack manage them, since Swarm's own network lifecycle handling assumes it owns creation and teardown.
- Patroni, etcd and Redis should be pinned to specific hosts via placement constraints - unpinned, Swarm is free to reschedule a stateful service onto whichever host has capacity, which defeats the zone-per-node design this cluster relies on for fault isolation.
- Mount Postgres data to remote/redundant disks in production, not host-local storage.
- Remember the pgBackRest stanza step on a fresh cluster - nothing else prompts for it, and backups silently have nowhere to go without it.
- `patronictl` inside a Patroni container is the image's wrapper, not Patroni's own binary - it loads `/run/secrets` before handing off, which is what makes it work at all under etcd client authentication. It lives in the image, so changing it means rebuilding (`build-images.sh`), reloading on every host, and rolling the containers one at a time, standbys before the primary.
- The Patroni entrypoint fixes pgBackRest volume ownership automatically on every container start - seeing the volume start with the wrong ownership (Fedora maps UID 999 to `avahi`) is expected and self-corrects.
- Sentinel conf files are rewritten by Redis Sentinel at runtime - reset them manually if they become corrupted.
- `jube-api` is mapped `5002:5001` externally - the application always listens on `5001` internally; `5002` is only the host-published port.
- `EnableMigration=True` is set only on `jube-jobs` - explicitly `False` on `jube-api` and `jube-ui`, so migration can never run from more than one place.
- On Fedora with SELinux, MCS category mismatches (`c###,c###` labels) are resolved with `chcon -Rl s0`, which strips the categories so any container can access the files.
- The `/run/docker.sock` SELinux label resets on every Docker restart - the permissions script re-applies it, so this is expected rather than a regression each time.
- `jube-api`'s `ReportConnectionString` points at the read replica pool (`haproxy:5433`), matching `jube-ui` and `jube-jobs` - all three route reporting queries away from the primary.
