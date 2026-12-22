---
layout: default
title: HashCacheAssemblyInstanceEntry
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# HashCacheAssemblyInstanceEntry

One compiled assembly in the cache, keyed by the hash of the script that produced it, holding both the source and the compiled binary so a restart need not recompile.

The HashCacheAssemblyInstanceEntry table is in the Cache area of the database schema and has 8 columns.

Dynamic SQL may not read the HashCacheAssemblyInstanceEntry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## HashCacheAssemblyInstanceEntry columns

```sql
CREATE TABLE "HashCacheAssemblyInstanceEntry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "HashCacheAssemblyInstanceId" integer,
    "ScriptHash" text,
    "Bytes" bigint,
    "Code" text,
    "Binary" bytea,
    "CreatedDate" timestamp without time zone,
    "LastSeenDate" timestamp without time zone,
    CONSTRAINT "PK_HashCacheAssemblyInstanceEntry" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_HashCacheAssemblyInstanceEntry_HashCacheAssemblyInstanceId_H" FOREIGN KEY ("HashCacheAssemblyInstanceId") REFERENCES "HashCacheAssemblyInstance" ("Id")
);
COMMENT ON TABLE "HashCacheAssemblyInstanceEntry" IS 'One compiled assembly in the cache, keyed by the hash of the script that produced it, holding both the source and the compiled binary so a restart need not recompile.';
```

## HashCacheAssemblyInstanceEntry indexes

```sql
CREATE INDEX "IX_HashCacheAssemblyInstanceEntry_HashCacheAssemblyInstanceId" ON "HashCacheAssemblyInstanceEntry" USING btree ("HashCacheAssemblyInstanceId");
CREATE UNIQUE INDEX "IX_HashCacheAssemblyInstanceEntry_ScriptHash" ON "HashCacheAssemblyInstanceEntry" USING btree ("ScriptHash");
```

## HashCacheAssemblyInstanceEntry relationships

The HashCacheAssemblyInstanceEntry table joins to these tables:

```text
"HashCacheAssemblyInstanceEntry"."HashCacheAssemblyInstanceId" = "HashCacheAssemblyInstance"."Id" (declared, many to zero or one, "HashCacheAssemblyInstanceEntry" not readable by dynamic SQL, "HashCacheAssemblyInstance" not readable by dynamic SQL)
```

The diagram of the HashCacheAssemblyInstanceEntry table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    HashCacheAssemblyInstance["HashCacheAssemblyInstance (not readable by dynamic SQL)"] {
        int Id PK
    }
    HashCacheAssemblyInstanceEntry["HashCacheAssemblyInstanceEntry (not readable by dynamic SQL)"] {
        int Id PK
        int HashCacheAssemblyInstanceId FK
    }
    HashCacheAssemblyInstanceEntry }o--o| HashCacheAssemblyInstance : "HashCacheAssemblyInstanceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "HashCacheAssemblyInstance", "HashCacheAssemblyInstanceEntry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## HashCacheAssemblyInstanceEntry code

The HashCacheAssemblyInstanceEntry table is mapped by the class `Jube.Data.Poco.HashCacheAssemblyInstanceEntry` in `Jube.Data/Poco/HashCacheAssemblyInstanceEntry.cs`.
