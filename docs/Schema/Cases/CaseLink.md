---
layout: default
title: CaseLink
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseLink

An analyst-made link saying two cases are related, for example two accounts of one scam. Symmetrical: stored once with the lower case id first.

The CaseLink table is in the Cases area of the database schema and has 9 columns.

Dynamic SQL may not read the CaseLink table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseLink columns

```sql
CREATE TABLE "CaseLink" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseIdLow" integer NOT NULL,
    -- The lower of the two linked case ids.
    "CaseIdHigh" integer NOT NULL,
    -- The higher of the two linked case ids.
    "Reason" character varying(500),
    -- Optional free text on why the cases are linked.
    "CreatedUser" text NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user or process that swept it.
    CONSTRAINT "PK_CaseLink" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseLink" IS 'An analyst-made link saying two cases are related, for example two accounts of one scam. Symmetrical: stored once with the lower case id first.';
```

## CaseLink indexes

```sql
CREATE INDEX "IX_CaseLink_High" ON "CaseLink" USING btree ("CaseIdHigh");
CREATE UNIQUE INDEX "IX_CaseLink_Pair" ON "CaseLink" USING btree ("CaseIdLow", "CaseIdHigh") WHERE "Deleted" = 0;
```

## CaseLink relationships

The CaseLink table has no declared, mapped or by name relationships.

## CaseLink code

The CaseLink table is mapped by the class `Jube.Data.Poco.CaseLink` in `Jube.Data/Poco/CaseLink.cs`.
