---
layout: default
title: RespOrchestratorEvent
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RespOrchestratorEvent

What the RESP orchestrator decided and did: leadership, formation, failovers with the estimated loss, attachment of replicas and the loss and return of quorum. Appended by the instance that raised the event.

The RespOrchestratorEvent table is in the Monitoring area of the database schema and has 18 columns.

Dynamic SQL may not read the RespOrchestratorEvent table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RespOrchestratorEvent columns

```sql
CREATE TABLE "RespOrchestratorEvent" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server assigned identifier of the row.
    "OccurredDate" timestamp without time zone,
    -- UTC. When the event happened.
    "Instance" character varying(255),
    -- Host name of the instance that raised the event.
    "ClusterName" character varying(64),
    -- The orchestrator cluster name that scopes the keys in etcd.
    "Term" bigint,
    -- The leadership term at the time. Empty when the instance saw no leader.
    "EventTypeId" integer,
    -- Enumeration (RespOrchestratorEventType): 1 Leadership acquired, 2 Leadership lost, 3 Primary adopted, 4 Topology formed, 5 Failover withheld, 6 Failover started, 7 Failover completed, 8 Failover timed out, 9 Ownership restored, 10 Generation hardened, 11 Node met, 12 Node forgotten, 13 Replica attached, 14 Replica lagging, 15 Stale primary demoted, 16 Split ownership, 17 State foreign, 18 Quorum degraded, 19 Quorum lost, 20 Quorum restored, 21 Roster shrunk, 22 External manager detected, 23 Action not converging, 24 Disabled on instance, 25 Primary role lost. What happened.
    "NodeEndpoint" character varying(255),
    -- Host and port of the store node the event is about. Empty when it is about no node.
    "NodeKey" character varying(255),
    -- The identity of that node.
    "PreviousValue" character varying(255),
    -- The value before the change, such as the previous primary.
    "NewValue" character varying(255),
    -- The value after the change, such as the new primary.
    "ReasonId" integer,
    -- Enumeration (RespOrchestratorWithheldReason): 1 Observer quorum not met, 2 Observers disagree, 3 Confirm window not elapsed, 4 Cooldown, 5 No candidate, 6 Etcd unavailable, 7 Strict quorum, 8 Candidate not synchronised, 9 Abandoned target unsettled. Why a failover was withheld. Empty for other events.
    "PartyId" integer,
    -- Enumeration (RespOrchestratorQuorumParty): 1 Etcd, 2 Observers, 3 Store witnesses, 4 Redundancy, 5 Leader. The quorum party the event is about. Empty for other events.
    "EvidenceId" integer,
    -- Enumeration (RespOrchestratorEvidence): 1 Hard (the links of every reachable replica to the primary are down), 2 Silent (the primary does not answer). The kind of evidence that the primary was dead. Empty for other events.
    "DegradedQuorum" boolean,
    -- True when the decision was taken on a degraded observer quorum.
    "CandidateOffset" bigint,
    -- The replication offset of the replica chosen for promotion.
    "LastPrimaryOffset" bigint,
    -- The last replication offset seen on the primary that failed.
    "EstimatedLossBytes" bigint,
    -- The estimated writes lost by the failover, last primary offset less candidate offset.
    "Detail" character varying(2048),
    -- Further text about the event.
    CONSTRAINT "PK_RespOrchestratorEvent" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "RespOrchestratorEvent" IS 'What the RESP orchestrator decided and did: leadership, formation, failovers with the estimated loss, attachment of replicas and the loss and return of quorum. Appended by the instance that raised the event.';
```

## RespOrchestratorEvent indexes

```sql
CREATE INDEX "IX_RespOrchestratorEvent_ClusterName_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("ClusterName")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorEvent_Detail_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("Detail")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorEvent_EventTypeId" ON "RespOrchestratorEvent" USING btree ("EventTypeId");
CREATE INDEX "IX_RespOrchestratorEvent_EvidenceId" ON "RespOrchestratorEvent" USING btree ("EvidenceId");
CREATE INDEX "IX_RespOrchestratorEvent_Instance" ON "RespOrchestratorEvent" USING btree ("Instance");
CREATE INDEX "IX_RespOrchestratorEvent_Instance_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("Instance")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorEvent_NewValue_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("NewValue")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorEvent_NodeEndpoint_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("NodeEndpoint")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorEvent_NodeKey_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("NodeKey")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorEvent_OccurredDate" ON "RespOrchestratorEvent" USING btree ("OccurredDate");
CREATE INDEX "IX_RespOrchestratorEvent_PartyId" ON "RespOrchestratorEvent" USING btree ("PartyId");
CREATE INDEX "IX_RespOrchestratorEvent_PreviousValue_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("PreviousValue")) gin_trgm_ops);
CREATE INDEX "IX_RespOrchestratorEvent_ReasonId" ON "RespOrchestratorEvent" USING btree ("ReasonId");
```

## RespOrchestratorEvent relationships

The RespOrchestratorEvent table has no declared, mapped or by name relationships.

## RespOrchestratorEvent code

The RespOrchestratorEvent table is mapped by the class `Jube.Data.Poco.RespOrchestratorEvent` in `Jube.Data/Poco/RespOrchestratorEvent.cs`.
