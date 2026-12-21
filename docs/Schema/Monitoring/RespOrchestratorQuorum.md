---
layout: default
title: RespOrchestratorQuorum
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespOrchestratorQuorum

What one instance could see of every party to a RESP failover at one moment: etcd, the observers, the replicas of the primary and the redundancy of the store. One row per instance per sample interval and one at once when a quorum state of that instance changes, written by every instance whether or not it is the leader.

The RespOrchestratorQuorum table is in the Monitoring area of the database schema and has 30 columns.

Dynamic SQL may not read the RespOrchestratorQuorum table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespOrchestratorQuorum columns

RespOrchestratorQuorum: columns 1 to 15 of 30.

```sql
CREATE TABLE "RespOrchestratorQuorum" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server assigned identifier of the row.
    "CreatedDate" timestamp without time zone,
    -- UTC. When the instance evaluated what this row records.
    "Instance" character varying(255),
    -- Host name of the instance that took the sample.
    "ClusterName" character varying(64),
    -- The orchestrator cluster name that scopes the keys in etcd.
    "Enabled" boolean,
    -- True when the orchestrator is switched on for the instance.
    "TopologyKindId" integer,
    -- Enumeration (RespOrchestratorTopologyKind): 0 Unknown, 1 Single node, 2 Garnet cluster, 3 Garnet standalone, 4 RESP replication, 5 Sentinel managed, 6 Redis Cluster. What the instance detected the store to be.
    "ModeId" integer,
    -- Enumeration (RespOrchestratorMode): 1 Act, 2 Observe only, 3 Idle, 4 Refused. What the orchestrator does with that store.
    "IsLeader" boolean,
    -- True when this instance holds the leader key.
    "LeaderInstance" character varying(255),
    -- Host name of the instance this one sees as leader. Empty when it sees none.
    "Term" bigint,
    -- The leadership term, the etcd create revision of the leader key. Empty when there is no leader.
    "EtcdReachable" boolean,
    -- True when this instance completed a keepalive or a transaction with etcd recently enough.
    "EtcdMembersConfigured" integer,
    -- How many etcd members this instance resolved.
    "EtcdMembersHealthy" integer,
    -- How many of those members answered their health check as healthy.
    "EtcdQuorumMet" boolean,
    -- True when more than half of the etcd members are healthy and this instance reached etcd.
    "ObserverRoster" integer
    -- How many instances are in the roster, the denominator of the observer quorum.
);
COMMENT ON TABLE "RespOrchestratorQuorum" IS 'What one instance could see of every party to a RESP failover at one moment: etcd, the observers, the replicas of the primary and the redundancy of the store. One row per instance per sample interval and one at once when a quorum state of that instance changes, written by every instance whether or not it is the leader.';
```

RespOrchestratorQuorum: columns 16 to 30 of 30.

```sql
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "ObserversLive" integer;
-- How many instances in the roster have a present observation.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "ObserverQuorumRequired" integer;
-- How many observers must report the primary unreachable before a failover.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "ObserverQuorumBasisId" integer;
-- Enumeration (RespOrchestratorQuorumBasis): 1 Roster (a majority of the roster), 2 Degraded (unanimity of the instances still live). How the required number was reached.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "ObserverQuorumMet" boolean;
-- True when enough observers are live to decide that the primary is unreachable.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "ObserversReportingPrimaryUnreachable" integer;
-- How many observers report the primary as unreachable.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "PrimaryEndpoint" character varying(255);
-- Host and port of the primary recorded in the orchestrator state.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "PrimaryReachable" boolean;
-- True when this instance reached the primary and it answered with the recorded identity.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "EvidenceId" integer;
-- Enumeration (RespOrchestratorEvidence): 1 Hard (the links of every reachable replica to the primary are down), 2 Silent (the primary does not answer). The kind of evidence held that the primary is dead. Empty while the primary is reachable.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "NodesConfigured" integer;
-- How many store nodes the connection string names.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "NodesReachable" integer;
-- How many of those nodes this instance reached.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "ReplicasAttached" integer;
-- How many replicas are attached to the primary with their link up.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "RedundancyId" integer;
-- Enumeration (RespOrchestratorRedundancy): 1 Full, 2 Degraded, 3 None, 4 No primary. How much redundancy the store has.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "MaximumReplicaLagBytes" bigint;
-- The largest lag of a replica behind the primary, primary offset less replica offset. Empty when there is no replica to measure.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "CandidateEndpoint" character varying(255);
-- Host and port of the replica that would be promoted if the primary died now. Empty when there is no candidate.
ALTER TABLE "RespOrchestratorQuorum" ADD COLUMN "QuorumStateId" integer;
-- Enumeration (RespOrchestratorQuorumState): 1 Healthy, 2 Degraded, 3 Lost. The worst state of any party.
```

RespOrchestratorQuorum: constraints.

```sql
ALTER TABLE "RespOrchestratorQuorum" ADD CONSTRAINT "PK_RespOrchestratorQuorum" PRIMARY KEY ("Id");
```

## RespOrchestratorQuorum indexes

```sql
CREATE INDEX "IX_RespOrchestratorQuorum_ClusterName_Trgm" ON "RespOrchestratorQuorum" USING gin ((lower("ClusterName")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorQuorum_CreatedDate" ON "RespOrchestratorQuorum" USING btree ("CreatedDate");
CREATE INDEX "IX_RespOrchestratorQuorum_EvidenceId" ON "RespOrchestratorQuorum" USING btree ("EvidenceId");
CREATE INDEX "IX_RespOrchestratorQuorum_Instance" ON "RespOrchestratorQuorum" USING btree ("Instance");
CREATE INDEX "IX_RespOrchestratorQuorum_Instance_Trgm" ON "RespOrchestratorQuorum" USING gin ((lower("Instance")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorQuorum_LeaderInstance_Trgm" ON "RespOrchestratorQuorum" USING gin ((lower("LeaderInstance")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorQuorum_ModeId" ON "RespOrchestratorQuorum" USING btree ("ModeId");
CREATE INDEX "IX_RespOrchestratorQuorum_ObserverQuorumBasisId" ON "RespOrchestratorQuorum" USING btree ("ObserverQuorumBasisId");
CREATE INDEX "IX_RespOrchestratorQuorum_PrimaryEndpoint_Trgm" ON "RespOrchestratorQuorum" USING gin ((lower("PrimaryEndpoint")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorQuorum_QuorumStateId" ON "RespOrchestratorQuorum" USING btree ("QuorumStateId");
CREATE INDEX "IX_RespOrchestratorQuorum_RedundancyId" ON "RespOrchestratorQuorum" USING btree ("RedundancyId");
CREATE INDEX "IX_RespOrchestratorQuorum_TopologyKindId" ON "RespOrchestratorQuorum" USING btree ("TopologyKindId");
```

## RespOrchestratorQuorum relationships

The RespOrchestratorQuorum table has no declared, mapped or by name relationships.

## RespOrchestratorQuorum code

The RespOrchestratorQuorum table is mapped by the class `Jube.Data.Poco.RespOrchestratorQuorum` in `Jube.Data/Poco/RespOrchestratorQuorum.cs`.
