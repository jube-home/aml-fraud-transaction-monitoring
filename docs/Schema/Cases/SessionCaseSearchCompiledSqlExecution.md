---
layout: default
title: SessionCaseSearchCompiledSqlExecution
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SessionCaseSearchCompiledSqlExecution

One execution of a compiled case search, with how long it took and how many records it returned. This is where a slow case page is attributed to a particular filter.

The SessionCaseSearchCompiledSqlExecution table is in the Cases area of the database schema and has 6 columns.

Dynamic SQL may not read the SessionCaseSearchCompiledSqlExecution table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## SessionCaseSearchCompiledSqlExecution columns

```sql
CREATE TABLE "SessionCaseSearchCompiledSqlExecution" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "SessionCaseSearchCompiledSqlId" integer,
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    "ResponseTime" integer NOT NULL,
    "Records" integer NOT NULL,
    CONSTRAINT "PK_SessionCaseSearchCompiledSqlExecution" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "SessionCaseSearchCompiledSqlExecution" IS 'One execution of a compiled case search, with how long it took and how many records it returned. This is where a slow case page is attributed to a particular filter.';
```

## SessionCaseSearchCompiledSqlExecution indexes

The SessionCaseSearchCompiledSqlExecution table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## SessionCaseSearchCompiledSqlExecution relationships

The SessionCaseSearchCompiledSqlExecution table joins to these tables:

```text
"SessionCaseSearchCompiledSqlExecution"."SessionCaseSearchCompiledSqlId" = "SessionCaseSearchCompiledSql"."Id" (by name, many to zero or one, "SessionCaseSearchCompiledSqlExecution" not readable by dynamic SQL, "SessionCaseSearchCompiledSql" not readable by dynamic SQL)
```

The diagram of the SessionCaseSearchCompiledSqlExecution table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    SessionCaseSearchCompiledSql["SessionCaseSearchCompiledSql (not readable by dynamic SQL)"] {
        int Id PK
    }
    SessionCaseSearchCompiledSqlExecution["SessionCaseSearchCompiledSqlExecution (not readable by dynamic SQL)"] {
        int Id PK
        int SessionCaseSearchCompiledSqlId
    }
    SessionCaseSearchCompiledSqlExecution }o..o| SessionCaseSearchCompiledSql : "SessionCaseSearchCompiledSqlId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "SessionCaseSearchCompiledSql", "SessionCaseSearchCompiledSqlExecution". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## SessionCaseSearchCompiledSqlExecution code

The SessionCaseSearchCompiledSqlExecution table is mapped by the class `Jube.Data.Poco.SessionCaseSearchCompiledSqlExecution` in `Jube.Data/Poco/SessionCaseSearchCompiledSqlExecution.cs`.
