---
layout: default
title: CacheSetHash
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CacheSetHash

Postgres backed hash and set storage standing in for Redis, partitioned across the CacheSetHash\_0 to CacheSetHash\_3 tables by key. Values are held in whichever of the typed columns matches, and the meaning of a key belongs to whatever wrote it rather than to this table.

The CacheSetHash table is in the Cache area of the database schema and has 6 columns, partitioned by HASH ("Key").

Dynamic SQL may not read the CacheSetHash table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CacheSetHash columns

```sql
CREATE TABLE "CacheSetHash" (
    "Key" text NOT NULL,
    "Field" text NOT NULL,
    "ByteValue" bytea,
    "IntValue" bigint,
    "FloatValue" double precision,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the field is in use, 1 once it has been logically deleted, which empties its values. The application database role has no DELETE grant, so a hash field is never removed physically by the application: setting the field again revives the row, and every read filters on Deleted = 0. The retention purge removes the rows with Deleted = 1 physically under the purge role, using the partial index IX_CacheSetHash_Deleted to find them.
    CONSTRAINT "PK_CacheSetHash" PRIMARY KEY ("Key", "Field")
) PARTITION BY HASH ("Key");
COMMENT ON TABLE "CacheSetHash" IS 'Postgres backed hash and set storage standing in for Redis, partitioned across the CacheSetHash_0 to CacheSetHash_3 tables by key. Values are held in whichever of the typed columns matches, and the meaning of a key belongs to whatever wrote it rather than to this table.';
```

## CacheSetHash partitions

```sql
CREATE TABLE "CacheSetHash_0" PARTITION OF "CacheSetHash" FOR VALUES WITH (MODULUS 4, REMAINDER 0) WITH (fillfactor=70, autovacuum_vacuum_scale_factor=0.005, autovacuum_vacuum_threshold=50, autovacuum_vacuum_cost_delay=0, autovacuum_vacuum_cost_limit=400, autovacuum_analyze_scale_factor=0.005, parallel_workers=4);
COMMENT ON TABLE "CacheSetHash_0" IS 'One partition of CacheSetHash, selected by a hash of the key. See CacheSetHash.';
CREATE INDEX "CacheSetHash_0_Key_Field_idx" ON "CacheSetHash_0" USING btree ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue");
CREATE INDEX "CacheSetHash_0_Key_Field_idx1" ON "CacheSetHash_0" USING btree ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted");
```

```sql
CREATE TABLE "CacheSetHash_1" PARTITION OF "CacheSetHash" FOR VALUES WITH (MODULUS 4, REMAINDER 1) WITH (fillfactor=70, autovacuum_vacuum_scale_factor=0.005, autovacuum_vacuum_threshold=50, autovacuum_vacuum_cost_delay=0, autovacuum_vacuum_cost_limit=400, autovacuum_analyze_scale_factor=0.005, parallel_workers=4);
COMMENT ON TABLE "CacheSetHash_1" IS 'One partition of CacheSetHash, selected by a hash of the key. See CacheSetHash.';
CREATE INDEX "CacheSetHash_1_Key_Field_idx" ON "CacheSetHash_1" USING btree ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue");
CREATE INDEX "CacheSetHash_1_Key_Field_idx1" ON "CacheSetHash_1" USING btree ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted");
```

```sql
CREATE TABLE "CacheSetHash_2" PARTITION OF "CacheSetHash" FOR VALUES WITH (MODULUS 4, REMAINDER 2) WITH (fillfactor=70, autovacuum_vacuum_scale_factor=0.005, autovacuum_vacuum_threshold=50, autovacuum_vacuum_cost_delay=0, autovacuum_vacuum_cost_limit=400, autovacuum_analyze_scale_factor=0.005, parallel_workers=4);
COMMENT ON TABLE "CacheSetHash_2" IS 'One partition of CacheSetHash, selected by a hash of the key. See CacheSetHash.';
CREATE INDEX "CacheSetHash_2_Key_Field_idx" ON "CacheSetHash_2" USING btree ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue");
CREATE INDEX "CacheSetHash_2_Key_Field_idx1" ON "CacheSetHash_2" USING btree ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted");
```

```sql
CREATE TABLE "CacheSetHash_3" PARTITION OF "CacheSetHash" FOR VALUES WITH (MODULUS 4, REMAINDER 3) WITH (fillfactor=70, autovacuum_vacuum_scale_factor=0.005, autovacuum_vacuum_threshold=50, autovacuum_vacuum_cost_delay=0, autovacuum_vacuum_cost_limit=400, autovacuum_analyze_scale_factor=0.005, parallel_workers=4);
COMMENT ON TABLE "CacheSetHash_3" IS 'One partition of CacheSetHash, selected by a hash of the key. See CacheSetHash.';
CREATE INDEX "CacheSetHash_3_Key_Field_idx" ON "CacheSetHash_3" USING btree ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue");
CREATE INDEX "CacheSetHash_3_Key_Field_idx1" ON "CacheSetHash_3" USING btree ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted");
```

## CacheSetHash indexes

```sql
CREATE INDEX "IX_CacheSetHash_Deleted" ON "CacheSetHash" USING btree ("Key", "Field") WHERE "Deleted" = 1;
```

## CacheSetHash relationships

The CacheSetHash table has no declared, mapped or by name relationships.

## CacheSetHash code

The CacheSetHash table is mapped by the class `Jube.Data.Poco.CacheSetHash` in `Jube.Data/Poco/CacheSetHash.cs`.
