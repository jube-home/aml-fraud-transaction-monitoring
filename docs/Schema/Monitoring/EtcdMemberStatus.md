---
layout: default
title: EtcdMemberStatus
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EtcdMemberStatus

A sample of one etcd member: its health, its raft state and indexes, proposal counts, fsync and commit latency, and any alarms raised.

The EtcdMemberStatus table is in the Monitoring area of the database schema and has 33 columns.

Dynamic SQL may not read the EtcdMemberStatus table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EtcdMemberStatus columns

EtcdMemberStatus: columns 1 to 17 of 33.

```sql
CREATE TABLE "EtcdMemberStatus" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "Endpoint" character varying(255),
    "MemberId" character varying(32),
    "Name" character varying(255),
    "PeerUrls" character varying(1024),
    "ClientUrls" character varying(1024),
    "IsLearner" boolean,
    "Version" character varying(32),
    "ClusterVersion" character varying(32),
    "HealthOk" boolean,
    "HealthReason" character varying(255),
    "LeaderId" character varying(32),
    "IsLeader" boolean,
    "HasLeader" boolean,
    "LeaderChangesTotal" bigint,
    "DbSizeBytes" bigint
);
COMMENT ON TABLE "EtcdMemberStatus" IS 'A sample of one etcd member: its health, its raft state and indexes, proposal counts, fsync and commit latency, and any alarms raised.';
```

EtcdMemberStatus: columns 18 to 33 of 33.

```sql
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "DbSizeInUseBytes" bigint;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "RaftIndex" bigint;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "RaftTerm" bigint;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "RaftAppliedIndex" bigint;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "ProposalsCommittedTotal" bigint;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "ProposalsAppliedTotal" bigint;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "ProposalsPendingCount" bigint;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "ProposalsFailedTotal" bigint;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "WalFsyncAvgMicroseconds" double precision;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "BackendCommitAvgMicroseconds" double precision;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "SlowApplyTotal" bigint;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "SlowReadIndexesTotal" bigint;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "AlarmCount" integer;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "Alarms" character varying(255);
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "CreatedDate" timestamp without time zone;
ALTER TABLE "EtcdMemberStatus" ADD COLUMN "Instance" character varying(255);
```

EtcdMemberStatus: constraints.

```sql
ALTER TABLE "EtcdMemberStatus" ADD CONSTRAINT "PK_EtcdMemberStatus" PRIMARY KEY ("Id");
```

## EtcdMemberStatus indexes

```sql
CREATE INDEX "IX_EtcdMemberStatus_Alarms_Trgm" ON "EtcdMemberStatus" USING gin ((lower("Alarms")) gin_trgm_ops);
CREATE INDEX "IX_EtcdMemberStatus_CreatedDate" ON "EtcdMemberStatus" USING btree ("CreatedDate");
CREATE INDEX "IX_EtcdMemberStatus_Endpoint_Trgm" ON "EtcdMemberStatus" USING gin ((lower("Endpoint")) gin_trgm_ops);
CREATE INDEX "IX_EtcdMemberStatus_HealthReason_Trgm" ON "EtcdMemberStatus" USING gin ((lower("HealthReason")) gin_trgm_ops);
CREATE INDEX "IX_EtcdMemberStatus_Name_Trgm" ON "EtcdMemberStatus" USING gin ((lower("Name")) gin_trgm_ops);
CREATE INDEX "IX_EtcdMemberStatus_OccurredDate" ON "EtcdMemberStatus" USING btree ("OccurredDate");
```

## EtcdMemberStatus relationships

The EtcdMemberStatus table has no declared, mapped or by name relationships.

## EtcdMemberStatus code

The EtcdMemberStatus table is mapped by the class `Jube.Data.Poco.EtcdMemberStatus` in `Jube.Data/Poco/EtcdMemberStatus.cs`.
