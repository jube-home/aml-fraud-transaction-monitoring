---
layout: default
title: RESP High Availability
nav_order: 11
parent: Administration
grand_parent: Configuration
---

# RESP High Availability

RESP high availability is an orchestrator that runs inside the Jube application instances themselves. The instances
watch every node of the RESP cache, agree through etcd whether the primary is dead, and promote a replica when it is.
There is no separate manager service to deploy or to lose.

It is for Garnet clusters only, which are not supported
(see [Garnet](../../../Concepts/Architecture/index.html#garnet)), and it is not used with Redis, the supported server,
which fails over under Sentinel. It is switched on per instance with `EnableRespOrchestrator`, and it is **off by
default** and off in the shipped compose files. A deployment with one application instance must leave it off: with one
instance no failover is possible, and a start onto a dead primary waits, warning every 10 seconds, until the primary
accepts writes.

Where a Garnet cluster is run regardless, turn it on for every application instance of a deployment that has several,
and give them all the same settings, `jube-ui`, `jube-api` and `jube-jobs` in the cluster compose file. Each instance is
identified by its host name, which must be unique.

## What it needs

| Need      | Detail                                                                                                                                                                                                                                                                                                                                                                                                  |
|-----------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Instances | At least two with the switch on (`RespOrchestratorMinimumObservers`). Three or more let one be lost without losing the ability to fail over.                                                                                                                                                                                                                                                            |
| etcd      | The orchestrator keeps its leader and its decisions under the prefix `/jube/resp-orchestrator/`. The endpoints are `EtcdEndpoints`, or are found by name as for the [infrastructure health metrics](../../../Concepts/API/InfrastructureHealthMetrics/index.html#discovery). With etcd authentication on, the user of `RespOrchestratorEtcdUsername` needs `readwrite` on that prefix and nothing else. |
| Nodes     | `RespConnectionString` lists every node of the cache. The configured nodes are the ones watched and counted.                                                                                                                                                                                                                                                                                            |

## Supported stores

| Store                                                                       | What the orchestrator does                                                                                                                                                                                                         |
|-----------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Garnet cluster of one shard                                                 | Managed. It forms an unformed cluster, promotes a replica when the primary dies, re-attaches replicas and a returning former primary, restores slot ownership and raises a configuration epoch of zero.                            |
| Redis primary and replicas, no Sentinel                                     | Observed only. Quorum and node status are recorded and warned on. No command that changes the store is issued, so a dead primary is not replaced.                                                                                  |
| Redis Cluster                                                               | Observed only. Redis Cluster elects its own primaries.                                                                                                                                                                             |
| Redis or Garnet with Sentinel                                               | Refused. A Sentinel service name in the connection string, or a Sentinel seen watching a node, means another manager is in charge. The orchestrator warns, records the refusal and does nothing. It checks again every 10 seconds. |
| A single node, or Garnet outside cluster mode                               | Idle. Garnet outside cluster mode has no replication, and with more than one node listed the orchestrator warns that the nodes cannot replicate.                                                                                   |
| A Garnet cluster with more than one shard, or a mixture of Garnet and Redis | Idle, with a warning.                                                                                                                                                                                                              |

`RespOrchestratorTopology` is `Auto`, which detects the store, or `GarnetCluster` or `RedisReplication`. The check for
Sentinel is made whatever the setting.

## Start-up

With the switch on, every instance holds its start-up, before the database migrations and the cache, until the primary
accepts a write. It logs a warning at once and then every 10 seconds while it waits, and says when it carries on. The
waiting warning says that it waits because the switch is on, and that a single-instance deployment should set
`EnableRespOrchestrator` to `False`. The orchestrator itself is already running during the wait, so a cluster that has
never been formed is formed while the instances wait, and one whose primary is dead is repaired, given enough of them to
make a quorum.

With the switch off there is no wait and nothing else of this page happens, other than a periodic warning and a quorum
row where the store is one that could be managed.

## Formation

A fresh Garnet cluster is formed by the leader when every configured node is reachable (or
`RespOrchestratorBootstrapMinimumNodes` of them, when that is above zero), no node holds data or a role, and this has
stayed so for 3 seconds. The first node of the connection string becomes the primary, takes all of the slots, and the
others become its replicas. A cluster that already has a primary is adopted as it stands. A cluster is never formed
again while etcd records that one exists.

## How a primary is declared dead

Every instance probes every node about four times a second and publishes what it sees. A failover is started only when
all of the following hold:

1. A quorum of the instances cannot reach the primary, and has not been able to for the confirmation window. The window
   is `RespOrchestratorHardConfirmMilliseconds` (0.5 seconds) when every reachable replica also reports its link to the
   primary down, which is what a killed process or container looks like, and `RespOrchestratorSilentConfirmMilliseconds`
   (3 seconds) when there is only silence, which is what a frozen or cut off host looks like.
2. etcd accepts the decision.
3. A replica is eligible. The one with the highest replication offset is chosen, and a replica that has received nothing
   from a primary that held data is never chosen.
4. At least `RespOrchestratorFailoverCooldownSeconds` (30) has passed since the last failover, as seen by the instance
   deciding.

The leader acts first. If the leader was lost together with the primary, any instance may act after a further
`RespOrchestratorEmergencyGraceMilliseconds` (0.5 seconds); a compare and set in etcd lets only one of them win. A
promotion that has not completed within `RespOrchestratorFailoverTimeoutSeconds` (10) is abandoned. After a promotion
every instance is told at once and reconfigures its cache connection.

A single instance that cannot reach a primary the others can reach causes nothing but its own warning.

## Quorum

| Party      | Met when                                                                                                                                 | While it is lost                                                                                                                                                             |
|------------|------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| etcd       | The instance can complete its work with etcd and more than half of the configured members are healthy.                                   | Nobody can lead or record a decision, so nothing is orchestrated. The store and the applications carry on. A primary that dies in this period stays dead until etcd returns. |
| Observers  | More than half of the roster of instances agree, and at least `RespOrchestratorMinimumObservers`.                                        | No failover.                                                                                                                                                                 |
| Replicas   | Used as evidence: when every reachable replica reports its link down, the shorter window applies. It never prevents a failover.          | The longer window applies.                                                                                                                                                   |
| Redundancy | Every configured replica is attached. The states are Full, Degraded (at least one attached), None (the primary is alone) and No primary. | With None, there is nothing to promote.                                                                                                                                      |

The **roster** is the set of instances that have taken part. An instance that stops cleanly or is switched off leaves it
at once. One that vanishes stays in it for `RespOrchestratorRosterRetentionSeconds` (60), and the leader warns that the
roster shrank without notice.

**Degraded quorum.** When half of the roster or more has vanished at once, as when a zone is lost together with the
primary, the survivors may still fail over if they all agree and are at least the minimum. The failover is flagged as
degraded in the log, the events and the quorum rows. Set `RespOrchestratorStrictObserverQuorum=True` to refuse a
failover in that case.

## Warnings

Every line the orchestrator writes to the application log begins `Cache RESP orchestrator:`. A condition is warned when
it begins, again every `RespOrchestratorQuorumWarnRepeatSeconds` (300) while it lasts, and noted once at information
level when it ends. Quorum conditions also write a row to the events page.

| Said by       | Condition                                                                                                                                                                               |
|---------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Each instance | etcd cannot be reached, or has no quorum from where it stands.                                                                                                                          |
| Each instance | No leader has existed for two lease periods.                                                                                                                                            |
| Each instance | It cannot reach the primary while other instances can.                                                                                                                                  |
| Each instance | The switch is off on it and the store is one that could be managed.                                                                                                                     |
| Each instance | An external manager is present.                                                                                                                                                         |
| Leader        | etcd is degraded; observer quorum is degraded or lost; the roster shrank.                                                                                                               |
| Leader        | Redundancy is degraded or none; a replica has lagged by more than `RespOrchestratorReplicaLagWarnBytes` for 10 seconds; there is no failover candidate; no node holds the primary role. |

An observer shortfall in which no instance has vanished, as while the instances of a deployment are starting, is warned
once it has lasted 10 seconds.

Failovers are logged at warning level when they start, complete and are abandoned, with the estimated loss, as are
formation, adoption of a primary and a command that failed. A failover that is being held back is reported with its
reason.

The [First responder](../FirstResponder/index.html) report alerts when no instance has the switch on, there is no
leader, etcd or observer quorum is not met, there is no redundancy, a replica is lagging, the cache failed over, a
failover lost writes or a failover was withheld.

## Recovery times

These were measured on a test rig. They show what to expect and are not a guarantee; measure on your own hardware.

| Fault                                                 | Time until the cache accepts writes again                                                                                                                                                              |
|-------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| The primary process or container is killed (Garnet)   | About 0.6 to 0.8 seconds.                                                                                                                                                                              |
| The primary is frozen                                 | Usually 4 to 5 seconds. With host names as endpoints some callers took about 13 seconds, because a command already in flight to the frozen node runs until the `syncTimeout` of the connection string. |
| The leader and the primary are lost together          | About 1.5 seconds.                                                                                                                                                                                     |
| A failover shortly after every instance was restarted | Can be held for about 30 seconds by the cooldown.                                                                                                                                                      |

## What is lost on a failover

Replication is asynchronous, so a write the old primary acknowledged and had not yet sent to the chosen replica is lost.
In testing this was between none and two writes per fault. A primary that is frozen or cut off, rather than dead, can
also accept writes from callers that still reach it until it learns of the new primary, and those are discarded. The
failover events carry the estimated loss in bytes.

A primary that is frozen for longer than the 3 second window, for example by a stalled disk or a saturated host, is
replaced. Raise `RespOrchestratorSilentConfirmMilliseconds` if pauses that long are normal on your hosts.

## Known limitation: duplicate publish and subscribe messages

With host names as the endpoints of a Garnet cluster, an instance can receive some published messages twice after its
subscription connections drop and reconnect, for example on a failover or a network interruption. It continues until the
instance is restarted. It has not been seen with IP addresses as endpoints or with a single node.

The effect is repeated information: events on a live stream can arrive twice, pages can refresh twice and subscription
counts in monitoring can be higher than expected. A late copy of a callback can also be held again until its timeout
removes it. No case or notification is created from a duplicate.

The cause appears to be how the StackExchange.Redis client handles host names, listing each node once by name and once
by address, and it is expected to be resolved in that client. Setting `resolveDns=true` in the connection string is not
a remedy: it stops the duplicates, but the client does not recover after the addresses of the nodes change.

## Settings

Each is described in [Environment Variables](../../../Concepts/EnvironmentVariables/index.html). All but the etcd
credential have defaults that suit most deployments.

| Setting                                                        | Default                     |
|----------------------------------------------------------------|-----------------------------|
| `EnableRespOrchestrator`                                       | `False`                     |
| `RespOrchestratorClusterName`                                  | `default`                   |
| `RespOrchestratorTopology`                                     | `Auto`                      |
| `RespOrchestratorEtcdUsername`, `RespOrchestratorEtcdPassword` | none                        |
| `RespOrchestratorProbeIntervalMilliseconds`                    | `250`                       |
| `RespOrchestratorProbeTimeoutMilliseconds`                     | `500`                       |
| `RespOrchestratorCommandTimeoutMilliseconds`                   | `1000`                      |
| `RespOrchestratorLeaseSeconds`                                 | `6`                         |
| `RespOrchestratorHardConfirmMilliseconds`                      | `500`                       |
| `RespOrchestratorSilentConfirmMilliseconds`                    | `3000`                      |
| `RespOrchestratorEmergencyGraceMilliseconds`                   | `500`                       |
| `RespOrchestratorFailoverTimeoutSeconds`                       | `10`                        |
| `RespOrchestratorFailoverCooldownSeconds`                      | `30`                        |
| `RespOrchestratorBootstrapMinimumNodes`                        | `0` (every configured node) |
| `RespOrchestratorMinimumObservers`                             | `2`                         |
| `RespOrchestratorStrictObserverQuorum`                         | `False`                     |
| `RespOrchestratorRosterRetentionSeconds`                       | `60`                        |
| `RespOrchestratorQuorumSampleSeconds`                          | `15`                        |
| `RespOrchestratorQuorumWarnRepeatSeconds`                      | `300`                       |
| `RespOrchestratorReplicaLagWarnBytes`                          | `1048576`                   |
| `RespOrchestratorStatusSampleSeconds`                          | `30`                        |

## Pausing for maintenance

A planned restart of the primary looks like a death. Before maintenance on the cache, set `EnableRespOrchestrator` to
`False` for every instance on the [Environment Settings](../EnvironmentSettings/index.html) page, using the option that
applies to every instance, and set it back afterwards. The change applies without a restart. While it is off nothing
forms or repairs the store, each instance warns and the First responder report alerts.

An instance that is restarted while its environment has the switch on still waits at start-up for a writable primary.

The [Platform Hold](../PlatformHold/index.html) does not stop the orchestrator, so a primary that dies during a hold is
still replaced. It does stop the writing of the three pages' rows until it is released.

## Moving to another cluster

Follow the cache move in [Platform Hold](../PlatformHold/index.html). The orchestrator reads `RespConnectionString` as
it runs and detects the new store. When the new cluster is a different one, change `RespOrchestratorClusterName` in the
same edit, so that what etcd records about the old cluster is not applied to the new one. Without that, the orchestrator
reports that its recorded state is foreign to the store and waits.

## An etcd outage

Nothing is done to the store while etcd is unavailable, and the applications keep serving from the primary they have.
Each instance warns for itself and keeps writing its quorum row, which does not depend on etcd. Restore etcd and the
orchestrator resumes by itself. If the primary also died, it is replaced once etcd is back. An instance started during
both outages waits at start-up.

## The three pages

The pages are in the RESP family of the Performance hub of Administration, available to the landlord only. Rows are
purged with the
other [infrastructure health metrics](../../../Concepts/API/InfrastructureHealthMetrics/index.html#purging).

| Page                          | What to read                                                                                                                                                                                                                                                                                                                                                                                                                      |
|-------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| RESP orchestrator quorum      | One row per instance per sample, and one at once on a change. The overall quorum state is the worst of the parties. Read the mode first (act, observe only, idle or refused), then which instance leads, whether etcd and observer quorum are met, whether the primary is reachable, the redundancy and the largest replica lag. Compare instances: a row that differs from the others shows what that instance alone cannot see. |
| RESP orchestrator node status | One row per node per sample, written by the leader: the role, whether it is reachable, the generation, the replication offset, the lag in bytes and whether its link to the primary is up.                                                                                                                                                                                                                                        |
| RESP orchestrator events      | What happened and why: leadership, formation, failovers with their evidence, offsets and estimated loss, failovers withheld with their reason, replicas attached, and quorum lost and restored.                                                                                                                                                                                                                                   |

The same three are available to Ask Jooby as read operations. The tables are described in
the [database schema](../../../Schema/Monitoring/index.html).
