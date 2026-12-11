---
layout: default
title: HashCacheAssemblyInstanceJournal
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# HashCacheAssemblyInstanceJournal

Periodic samples of an assembly cache's size and count, which is how its growth is seen.

The HashCacheAssemblyInstanceJournal table is in the Cache area of the database schema and has 5 columns.

Dynamic SQL may not read the HashCacheAssemblyInstanceJournal table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## HashCacheAssemblyInstanceJournal columns

```sql
CREATE TABLE "HashCacheAssemblyInstanceJournal" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "HashCacheAssemblyInstanceId" integer,
    "CreatedDate" timestamp without time zone,
    "Count" bigint,
    "Bytes" bigint,
    CONSTRAINT "PK_HashCacheAssemblyInstanceJournal" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_HashCacheAssemblyInstanceJournal_HashCacheAssemblyInstanceId" FOREIGN KEY ("HashCacheAssemblyInstanceId") REFERENCES "HashCacheAssemblyInstance" ("Id")
);
COMMENT ON TABLE "HashCacheAssemblyInstanceJournal" IS 'Periodic samples of an assembly cache''s size and count, which is how its growth is seen.';
```

## HashCacheAssemblyInstanceJournal indexes

```sql
CREATE INDEX "IX_HashCacheAssemblyInstanceJournal_CreatedDate" ON "HashCacheAssemblyInstanceJournal" USING btree ("CreatedDate");
CREATE INDEX "IX_HashCacheAssemblyInstanceJournal_HashCacheAssemblyInstanceId" ON "HashCacheAssemblyInstanceJournal" USING btree ("HashCacheAssemblyInstanceId");
```

## HashCacheAssemblyInstanceJournal relationships

The HashCacheAssemblyInstanceJournal table joins to these tables:

```text
"HashCacheAssemblyInstanceJournal"."HashCacheAssemblyInstanceId" = "HashCacheAssemblyInstance"."Id" (declared, many to zero or one, "HashCacheAssemblyInstanceJournal" not readable by dynamic SQL, "HashCacheAssemblyInstance" not readable by dynamic SQL)
```

The diagram of the HashCacheAssemblyInstanceJournal table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    HashCacheAssemblyInstance["HashCacheAssemblyInstance (not readable by dynamic SQL)"] {
        int Id PK
    }
    HashCacheAssemblyInstanceJournal["HashCacheAssemblyInstanceJournal (not readable by dynamic SQL)"] {
        int Id PK
        int HashCacheAssemblyInstanceId FK
    }
    HashCacheAssemblyInstanceJournal }o--o| HashCacheAssemblyInstance : "HashCacheAssemblyInstanceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "HashCacheAssemblyInstance", "HashCacheAssemblyInstanceJournal". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## HashCacheAssemblyInstanceJournal code

The HashCacheAssemblyInstanceJournal table is mapped by the class `Jube.Data.Poco.HashCacheAssemblyInstanceJournal` in `Jube.Data/Poco/HashCacheAssemblyInstanceJournal.cs`.
