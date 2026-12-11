---
layout: default
title: WafException
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# WafException

An exemption from a web application firewall signature for a particular route or field, which is how a legitimate pattern is allowed through without disabling the signature.

The WafException table is in the Monitoring area of the database schema and has 11 columns.

Dynamic SQL may not read the WafException table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## WafException columns

```sql
CREATE TABLE "WafException" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "RouteRegex" text,
    "FieldRegex" text,
    "WafSignatureId" integer,
    "Note" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    CONSTRAINT "PK_WafException" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "WafException" IS 'An exemption from a web application firewall signature for a particular route or field, which is how a legitimate pattern is allowed through without disabling the signature.';
```

## WafException indexes

```sql
CREATE INDEX "IX_WafException_Active" ON "WafException" USING btree ("Active");
```

## WafException relationships

The WafException table joins to these tables:

```text
"WafException"."WafSignatureId" = "WafSignature"."Id" (by name, many to zero or one, "WafException" not readable by dynamic SQL, "WafSignature" not readable by dynamic SQL)
```

The diagram of the WafException table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    WafException["WafException (not readable by dynamic SQL)"] {
        int Id PK
        int WafSignatureId
    }
    WafSignature["WafSignature (not readable by dynamic SQL)"] {
        int Id PK
    }
    WafException }o..o| WafSignature : "WafSignatureId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "WafException", "WafSignature". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## WafException code

The WafException table is mapped by the class `Jube.Data.Poco.WafException` in `Jube.Data/Poco/WafException.cs`.
