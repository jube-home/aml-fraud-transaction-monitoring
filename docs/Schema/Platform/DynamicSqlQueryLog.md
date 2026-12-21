---
layout: default
title: DynamicSqlQueryLog
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DynamicSqlQueryLog

The audit of every dynamic SQL statement Ask Jooby has run or had rejected, recording the statement as it was actually rendered after table substitution rather than as the model wrote it, who ran it, whether it succeeded, how long it took and how many rows it returned.

The DynamicSqlQueryLog table is in the Platform area of the database schema and has 9 columns.

Dynamic SQL may read the DynamicSqlQueryLog table.

## DynamicSqlQueryLog columns

```sql
CREATE TABLE "DynamicSqlQueryLog" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyConversationId" integer,
    "CreatedUser" character varying(255),
    "Sql" text,
    "Succeeded" boolean NOT NULL,
    "RowCount" integer,
    "DurationMs" bigint NOT NULL,
    "ErrorMessage" text,
    "CreatedDate" timestamp without time zone,
    CONSTRAINT "PK_DynamicSqlQueryLog" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_DynamicSqlQueryLog_AskJoobyConversationId_AskJoobyConversati" FOREIGN KEY ("AskJoobyConversationId") REFERENCES "AskJoobyConversation" ("Id")
);
COMMENT ON TABLE "DynamicSqlQueryLog" IS 'The audit of every dynamic SQL statement Ask Jooby has run or had rejected, recording the statement as it was actually rendered after table substitution rather than as the model wrote it, who ran it, whether it succeeded, how long it took and how many rows it returned.';
```

## DynamicSqlQueryLog indexes

```sql
CREATE INDEX "IX_DynamicSqlQueryLog_AskJoobyConversationId" ON "DynamicSqlQueryLog" USING btree ("AskJoobyConversationId");
CREATE INDEX "IX_DynamicSqlQueryLog_CreatedDate" ON "DynamicSqlQueryLog" USING btree ("CreatedDate");
CREATE INDEX "IX_DynamicSqlQueryLog_CreatedUser" ON "DynamicSqlQueryLog" USING btree ("CreatedUser");
CREATE INDEX "IX_DynamicSqlQueryLog_CreatedUser_Trgm" ON "DynamicSqlQueryLog" USING gin ((lower("CreatedUser")) gin_trgm_ops);
```

## DynamicSqlQueryLog relationships

The DynamicSqlQueryLog table joins to these tables:

```text
"DynamicSqlQueryLog"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
```

The diagram of the DynamicSqlQueryLog table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyConversation {
        int Id PK
    }
    DynamicSqlQueryLog {
        int Id PK
        int AskJoobyConversationId FK
    }
    DynamicSqlQueryLog }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## DynamicSqlQueryLog code

The DynamicSqlQueryLog table is mapped by the class `Jube.Data.Poco.DynamicSqlQueryLog` in `Jube.Data/Poco/DynamicSqlQueryLog.cs`.
