---
layout: default
title: HashCacheAssemblyInstance
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# HashCacheAssemblyInstance

The compiled assembly cache held by one engine instance, with how many entries it holds and how many bytes they occupy.

The HashCacheAssemblyInstance table is in the Cache area of the database schema and has 7 columns.

Dynamic SQL may not read the HashCacheAssemblyInstance table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## HashCacheAssemblyInstance columns

```sql
CREATE TABLE "HashCacheAssemblyInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Instance" text,
    "Guid" uuid,
    "CreatedDate" timestamp without time zone,
    "Count" bigint,
    "Bytes" bigint,
    "UpdatedDate" timestamp without time zone,
    CONSTRAINT "PK_HashCacheAssemblyInstance" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "HashCacheAssemblyInstance" IS 'The compiled assembly cache held by one engine instance, with how many entries it holds and how many bytes they occupy.';
```

## HashCacheAssemblyInstance indexes

The HashCacheAssemblyInstance table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## HashCacheAssemblyInstance relationships

These tables join to the HashCacheAssemblyInstance table:

```text
"HashCacheAssemblyInstanceEntry"."HashCacheAssemblyInstanceId" = "HashCacheAssemblyInstance"."Id" (declared, many to zero or one, "HashCacheAssemblyInstanceEntry" not readable by dynamic SQL, "HashCacheAssemblyInstance" not readable by dynamic SQL)
"HashCacheAssemblyInstanceJournal"."HashCacheAssemblyInstanceId" = "HashCacheAssemblyInstance"."Id" (declared, many to zero or one, "HashCacheAssemblyInstanceJournal" not readable by dynamic SQL, "HashCacheAssemblyInstance" not readable by dynamic SQL)
```

The diagram of the HashCacheAssemblyInstance table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    HashCacheAssemblyInstance["HashCacheAssemblyInstance (not readable by dynamic SQL)"] {
        int Id PK
    }
    HashCacheAssemblyInstanceEntry["HashCacheAssemblyInstanceEntry (not readable by dynamic SQL)"] {
        int HashCacheAssemblyInstanceId FK
    }
    HashCacheAssemblyInstanceJournal["HashCacheAssemblyInstanceJournal (not readable by dynamic SQL)"] {
        int HashCacheAssemblyInstanceId FK
    }
    HashCacheAssemblyInstanceEntry }o--o| HashCacheAssemblyInstance : "HashCacheAssemblyInstanceId = Id, declared, not readable by dynamic SQL"
    HashCacheAssemblyInstanceJournal }o--o| HashCacheAssemblyInstance : "HashCacheAssemblyInstanceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "HashCacheAssemblyInstance", "HashCacheAssemblyInstanceEntry", "HashCacheAssemblyInstanceJournal". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## HashCacheAssemblyInstance code

The HashCacheAssemblyInstance table is mapped by the class `Jube.Data.Poco.HashCacheAssemblyInstance` in `Jube.Data/Poco/HashCacheAssemblyInstance.cs`.
