---
layout: default
title: HttpResponseHeader
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# HttpResponseHeader

Response headers the application adds to every HTTP response. Configuration, not observability.

The HttpResponseHeader table is in the Monitoring area of the database schema and has 3 columns.

Dynamic SQL may not read the HttpResponseHeader table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## HttpResponseHeader columns

```sql
CREATE TABLE "HttpResponseHeader" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Header" text NOT NULL,
    "Value" text NOT NULL,
    CONSTRAINT "PK_HttpResponseHeader" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "HttpResponseHeader" IS 'Response headers the application adds to every HTTP response. Configuration, not observability.';
```

## HttpResponseHeader indexes

The HttpResponseHeader table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## HttpResponseHeader relationships

The HttpResponseHeader table has no declared, mapped or by name relationships.

## HttpResponseHeader code

The HttpResponseHeader table is mapped by the class `Jube.Data.Poco.HttpResponseHeader` in `Jube.Data/Poco/HttpResponseHeader.cs`.
