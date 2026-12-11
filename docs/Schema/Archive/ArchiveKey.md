---
layout: default
title: ArchiveKey
parent: Archive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ArchiveKey

One typed row per archived transaction and field flagged Archive Key, written by the engine beside the Archive row. It is the only index the Case and Cases pages use to find the transactions carrying a value in a field (journal, lanes, drill, suppression, holds, graph): a field that is not flagged Archive Key cannot be looked up. Every live row is unique on the transaction (EntityAnalysisModelInstanceEntryGuid), ProcessingTypeId and Key, so writing a key twice corrects it and never duplicates it. ArchiveKeyReindex records whether the history of each field has been written.

The ArchiveKey table is in the Archive area of the database schema and has 15 columns.

Dynamic SQL may read the ArchiveKey table.

## ArchiveKey columns

```sql
CREATE TABLE "ArchiveKey" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ProcessingTypeId" smallint,
    -- Enumeration (ArchiveKeyProcessingType), which stage of model invocation produced the archived key, written only for elements marked Archive Key: 1 request payload field, whether extracted by XPath or reflected off an inline script; 3 inline function; 5 abstraction rule; 6 abstraction calculation; 9 HTTP adaptation; 11 activation rule; 13 TTL counter (before the upgrade that introduced Archive Key history, a TTL counter was keyed under 5 with the abstraction rules). This is NOT the same enumeration as ExhaustiveSearchInstanceVariable.ProcessingTypeId, which numbers the same concepts differently.
    "Key" text,
    "KeyValueString" text,
    "KeyValueInteger" integer,
    "KeyValueFloat" double precision,
    "KeyValueBoolean" smallint,
    "KeyValueDate" timestamp without time zone,
    "EntityAnalysisModelInstanceEntryGuid" uuid NOT NULL,
    "KeyValueLong" bigint,
    "Version" integer,
    "EntityAnalysisModelsReprocessingRuleInstanceId" integer,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user or process that swept it.
    CONSTRAINT "PK_ArchiveKey" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ArchiveKey_EntityAnalysisModelInstanceEntryGuid_Archive_Enti" FOREIGN KEY ("EntityAnalysisModelInstanceEntryGuid") REFERENCES "Archive" ("EntityAnalysisModelInstanceEntryGuid")
);
COMMENT ON TABLE "ArchiveKey" IS 'One typed row per archived transaction and field flagged Archive Key, written by the engine beside the Archive row. It is the only index the Case and Cases pages use to find the transactions carrying a value in a field (journal, lanes, drill, suppression, holds, graph): a field that is not flagged Archive Key cannot be looked up. Every live row is unique on the transaction (EntityAnalysisModelInstanceEntryGuid), ProcessingTypeId and Key, so writing a key twice corrects it and never duplicates it. ArchiveKeyReindex records whether the history of each field has been written.';
```

## ArchiveKey indexes

```sql
CREATE INDEX "IX_ArchiveKey_EntryGuid" ON "ArchiveKey" USING btree ("EntityAnalysisModelInstanceEntryGuid") INCLUDE ("Key", "KeyValueString", "KeyValueInteger", "KeyValueFloat", "KeyValueLong", "Version");
CREATE INDEX "IX_ArchiveKey_EntryGuid_Fk" ON "ArchiveKey" USING btree ("EntityAnalysisModelInstanceEntryGuid");
COMMENT ON INDEX "IX_ArchiveKey_EntryGuid_Fk" IS 'Plain, narrow index on the Archive foreign key. The covering ArchiveKey indexes are partial on Deleted = 0, so they cannot answer the foreign key check made when an Archive row is physically deleted, nor the purge and erasure deletes, which carry no Deleted predicate.';
CREATE INDEX "IX_ArchiveKey_EntryGuid_Partial" ON "ArchiveKey" USING btree ("EntityAnalysisModelInstanceEntryGuid") INCLUDE ("Key", "KeyValueString", "KeyValueInteger", "KeyValueFloat", "KeyValueLong", "Version") WHERE "Deleted" = 0;
CREATE UNIQUE INDEX "IX_ArchiveKey_Entry_Kind_Key" ON "ArchiveKey" USING btree ("EntityAnalysisModelInstanceEntryGuid", "ProcessingTypeId", "Key") WHERE "Deleted" = 0;
CREATE INDEX "IX_ArchiveKey_Key_KeyValueBoolean" ON "ArchiveKey" USING btree ("Key", "KeyValueBoolean") INCLUDE ("EntityAnalysisModelInstanceEntryGuid");
CREATE INDEX "IX_ArchiveKey_Key_KeyValueBoolean_Partial" ON "ArchiveKey" USING btree ("Key", "KeyValueBoolean") INCLUDE ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0;
CREATE INDEX "IX_ArchiveKey_Key_KeyValueDate" ON "ArchiveKey" USING btree ("Key", "KeyValueDate") INCLUDE ("EntityAnalysisModelInstanceEntryGuid");
CREATE INDEX "IX_ArchiveKey_Key_KeyValueDate_Partial" ON "ArchiveKey" USING btree ("Key", "KeyValueDate") INCLUDE ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0;
CREATE INDEX "IX_ArchiveKey_Key_KeyValueFloat" ON "ArchiveKey" USING btree ("Key", "KeyValueFloat") INCLUDE ("EntityAnalysisModelInstanceEntryGuid");
CREATE INDEX "IX_ArchiveKey_Key_KeyValueFloat_Partial" ON "ArchiveKey" USING btree ("Key", "KeyValueFloat") INCLUDE ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0;
CREATE INDEX "IX_ArchiveKey_Key_KeyValueInteger" ON "ArchiveKey" USING btree ("Key", "KeyValueInteger") INCLUDE ("EntityAnalysisModelInstanceEntryGuid");
CREATE INDEX "IX_ArchiveKey_Key_KeyValueInteger_Partial" ON "ArchiveKey" USING btree ("Key", "KeyValueInteger") INCLUDE ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0;
CREATE INDEX "IX_ArchiveKey_Key_KeyValueString" ON "ArchiveKey" USING btree ("Key", "KeyValueString") INCLUDE ("EntityAnalysisModelInstanceEntryGuid");
CREATE INDEX "IX_ArchiveKey_Key_KeyValueString_Partial" ON "ArchiveKey" USING btree ("Key", "KeyValueString") INCLUDE ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0;
```

## ArchiveKey relationships

The ArchiveKey table joins to these tables:

```text
"ArchiveKey"."EntityAnalysisModelInstanceEntryGuid" = "Archive"."EntityAnalysisModelInstanceEntryGuid" (declared, many to one)
```

These tables join to the ArchiveKey table:

```text
"ArchiveKeyVersion"."ArchiveKeyId" = "ArchiveKey"."Id" (declared, many to zero or one)
```

The diagram of the ArchiveKey table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Archive {
        uuid EntityAnalysisModelInstanceEntryGuid UK
    }
    ArchiveKey {
        bigint Id PK
        uuid EntityAnalysisModelInstanceEntryGuid FK
    }
    ArchiveKeyVersion {
        bigint ArchiveKeyId FK
    }
    ArchiveKey }o--|| Archive : "EntityAnalysisModelInstanceEntryGuid = EntityAnalysisModelInstanceEntryGuid, declared"
    ArchiveKeyVersion }o--o| ArchiveKey : "ArchiveKeyId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ArchiveKey code

The ArchiveKey table is mapped by the class `Jube.Data.Poco.ArchiveKey` in `Jube.Data/Poco/ArchiveKey.cs`.
