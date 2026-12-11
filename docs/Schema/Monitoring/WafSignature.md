---
layout: default
title: WafSignature
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# WafSignature

One web application firewall signature: the pattern, what it scans, how long it may spend matching, and whether a match drops the request or merely records it.

The WafSignature table is in the Monitoring area of the database schema and has 13 columns.

Dynamic SQL may not read the WafSignature table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## WafSignature columns

```sql
CREATE TABLE "WafSignature" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "Category" text,
    "Description" text,
    "Pattern" text,
    "TargetScope" integer,
    "MatchTimeoutMilliseconds" integer,
    "Drop" smallint,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    CONSTRAINT "PK_WafSignature" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "WafSignature" IS 'One web application firewall signature: the pattern, what it scans, how long it may spend matching, and whether a match drops the request or merely records it.';
```

## WafSignature indexes

The WafSignature table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## WafSignature relationships

These tables join to the WafSignature table:

```text
"WafAttack"."WafSignatureId" = "WafSignature"."Id" (by name, many to zero or one, "WafAttack" not readable by dynamic SQL, "WafSignature" not readable by dynamic SQL)
"WafException"."WafSignatureId" = "WafSignature"."Id" (by name, many to zero or one, "WafException" not readable by dynamic SQL, "WafSignature" not readable by dynamic SQL)
```

The diagram of the WafSignature table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    WafAttack["WafAttack (not readable by dynamic SQL)"] {
        int WafSignatureId
    }
    WafException["WafException (not readable by dynamic SQL)"] {
        int WafSignatureId
    }
    WafSignature["WafSignature (not readable by dynamic SQL)"] {
        int Id PK
    }
    WafAttack }o..o| WafSignature : "WafSignatureId = Id, by name, not readable by dynamic SQL"
    WafException }o..o| WafSignature : "WafSignatureId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "WafAttack", "WafException", "WafSignature". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## WafSignature code

The WafSignature table is mapped by the class `Jube.Data.Poco.WafSignature` in `Jube.Data/Poco/WafSignature.cs`.
