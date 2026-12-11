---
layout: default
title: RespOrchestratorStatus
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespOrchestratorStatus

A sample of one store node as the leader saw it: its role, whether it answered, its generation, replication offset, lag behind the primary and primary link. Written by the leader only, one row per node per sample interval.

The RespOrchestratorStatus table is in the Monitoring area of the database schema and has 13 columns.

Dynamic SQL may not read the RespOrchestratorStatus table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespOrchestratorStatus columns

```sql
CREATE TABLE "RespOrchestratorStatus" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server assigned identifier of the row.
    "CreatedDate" timestamp without time zone,
    -- UTC. When the node was sampled.
    "Instance" character varying(255),
    -- Host name of the leader instance that took the sample.
    "ClusterName" character varying(64),
    -- The orchestrator cluster name that scopes the keys in etcd.
    "Term" bigint,
    -- The leadership term of the instance that took the sample.
    "NodeEndpoint" character varying(255),
    -- Host and port of the store node.
    "NodeKey" character varying(255),
    -- The identity of the node: its cluster node id on a Garnet cluster, otherwise its endpoint.
    "RoleId" integer,
    -- Enumeration (RespOrchestratorNodeRole): 1 Primary, 2 Replica, 3 Unassigned, 4 Unreachable. The role of the node.
    "Reachable" boolean,
    -- True when the node answered.
    "Generation" bigint,
    -- The configuration epoch of the node on a Garnet cluster. Empty where the store has none.
    "ReplicationOffset" bigint,
    -- The replication offset of the node.
    "LagBytes" bigint,
    -- How far the node is behind the primary, primary offset less its own. Empty for the primary and for a node that cannot be measured.
    "PrimaryLinkUp" boolean,
    -- For a replica, true when it reports its link to the primary as up. Empty for a node that is not a replica.
    CONSTRAINT "PK_RespOrchestratorStatus" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "RespOrchestratorStatus" IS 'A sample of one store node as the leader saw it: its role, whether it answered, its generation, replication offset, lag behind the primary and primary link. Written by the leader only, one row per node per sample interval.';
```

## RespOrchestratorStatus indexes

```sql
CREATE INDEX "IX_RespOrchestratorStatus_ClusterName_Trgm" ON "RespOrchestratorStatus" USING gin ((lower("ClusterName")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorStatus_CreatedDate" ON "RespOrchestratorStatus" USING btree ("CreatedDate");
CREATE INDEX "IX_RespOrchestratorStatus_Instance" ON "RespOrchestratorStatus" USING btree ("Instance");
CREATE INDEX "IX_RespOrchestratorStatus_Instance_Trgm" ON "RespOrchestratorStatus" USING gin ((lower("Instance")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorStatus_NodeEndpoint_Trgm" ON "RespOrchestratorStatus" USING gin ((lower("NodeEndpoint")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorStatus_NodeKey_Trgm" ON "RespOrchestratorStatus" USING gin ((lower("NodeKey")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorStatus_RoleId" ON "RespOrchestratorStatus" USING btree ("RoleId");
```

## RespOrchestratorStatus relationships

The RespOrchestratorStatus table has no declared, mapped or by name relationships.

## RespOrchestratorStatus code

The RespOrchestratorStatus table is mapped by the class `Jube.Data.Poco.RespOrchestratorStatus` in `Jube.Data/Poco/RespOrchestratorStatus.cs`.
