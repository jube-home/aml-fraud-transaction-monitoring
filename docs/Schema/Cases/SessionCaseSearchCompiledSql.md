---
layout: default
title: SessionCaseSearchCompiledSql
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SessionCaseSearchCompiledSql

A case search compiled from the builder's JSON into the SQL actually executed, split into its select, where and order clauses and cached against the filter it came from. Rebuild marks one that must be compiled again.

The SessionCaseSearchCompiledSql table is in the Cases area of the database schema and has 18 columns.

Dynamic SQL may not read the SessionCaseSearchCompiledSql table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## SessionCaseSearchCompiledSql columns

```sql
CREATE TABLE "SessionCaseSearchCompiledSql" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "FilterJson" jsonb,
    "FilterTokens" jsonb,
    "SelectJson" jsonb,
    "FilterSql" text,
    "Prepared" smallint,
    "Error" text,
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    "SelectSqlSearch" text,
    "SelectSqlDisplay" text,
    "WhereSql" text,
    "OrderSql" text,
    "CaseWorkflowFilterGuid" uuid,
    "Rebuild" smallint,
    "RebuildDate" timestamp without time zone,
    "CaseWorkflowGuid" uuid,
    CONSTRAINT "PK_SessionCaseSearchCompiledSql" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "SessionCaseSearchCompiledSql" IS 'A case search compiled from the builder''s JSON into the SQL actually executed, split into its select, where and order clauses and cached against the filter it came from. Rebuild marks one that must be compiled again.';
```

## SessionCaseSearchCompiledSql indexes

```sql
CREATE INDEX "IX_SessionCaseSearchCompiledSql_CaseWorkflowGuid" ON "SessionCaseSearchCompiledSql" USING btree ("CaseWorkflowGuid");
CREATE UNIQUE INDEX "IX_SessionCaseSearchCompiledSql_Guid" ON "SessionCaseSearchCompiledSql" USING btree ("Guid");
```

## SessionCaseSearchCompiledSql relationships

These tables join to the SessionCaseSearchCompiledSql table:

```text
"SessionCaseSearchCompiledSqlExecution"."SessionCaseSearchCompiledSqlId" = "SessionCaseSearchCompiledSql"."Id" (by name, many to zero or one, "SessionCaseSearchCompiledSqlExecution" not readable by dynamic SQL, "SessionCaseSearchCompiledSql" not readable by dynamic SQL)
```

The diagram of the SessionCaseSearchCompiledSql table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    SessionCaseSearchCompiledSql["SessionCaseSearchCompiledSql (not readable by dynamic SQL)"] {
        int Id PK
    }
    SessionCaseSearchCompiledSqlExecution["SessionCaseSearchCompiledSqlExecution (not readable by dynamic SQL)"] {
        int SessionCaseSearchCompiledSqlId
    }
    SessionCaseSearchCompiledSqlExecution }o..o| SessionCaseSearchCompiledSql : "SessionCaseSearchCompiledSqlId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "SessionCaseSearchCompiledSql", "SessionCaseSearchCompiledSqlExecution". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## SessionCaseSearchCompiledSql code

The SessionCaseSearchCompiledSql table is mapped by the class `Jube.Data.Poco.SessionCaseSearchCompiledSql` in `Jube.Data/Poco/SessionCaseSearchCompiledSql.cs`.
