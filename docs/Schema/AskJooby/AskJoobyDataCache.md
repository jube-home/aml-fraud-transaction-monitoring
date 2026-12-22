---
layout: default
title: AskJoobyDataCache
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyDataCache

Tabular tool results held out of the model's context and addressed by PointerKey. A tool that would otherwise return thousands of rows stores them here and hands the model the pointer instead, which is then read back through the cached data tools. Expires at ExpiresAt.

The AskJoobyDataCache table is in the Ask Jooby area of the database schema and has 11 columns.

Dynamic SQL may read the AskJoobyDataCache table.

## AskJoobyDataCache columns

```sql
CREATE TABLE "AskJoobyDataCache" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "PointerKey" character varying(64) NOT NULL,
    "TenantRegistryId" integer,
    "AskJoobyConversationId" integer,
    "CreatedUser" character varying(255),
    "Label" character varying(255),
    "ColumnsJson" jsonb NOT NULL,
    "RowCount" integer NOT NULL,
    "DataJson" jsonb NOT NULL,
    "CreatedDate" timestamp without time zone,
    "ExpiresAt" timestamp without time zone,
    CONSTRAINT "PK_AskJoobyDataCache" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyDataCache_AskJoobyConversationId_AskJoobyConversatio" FOREIGN KEY ("AskJoobyConversationId") REFERENCES "AskJoobyConversation" ("Id"),
    CONSTRAINT "FK_AskJoobyDataCache_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AskJoobyDataCache" IS 'Tabular tool results held out of the model''s context and addressed by PointerKey. A tool that would otherwise return thousands of rows stores them here and hands the model the pointer instead, which is then read back through the cached data tools. Expires at ExpiresAt.';
```

## AskJoobyDataCache indexes

```sql
CREATE INDEX "IX_AskJoobyDataCache_AskJoobyConversationId" ON "AskJoobyDataCache" USING btree ("AskJoobyConversationId");
CREATE INDEX "IX_AskJoobyDataCache_ExpiresAt" ON "AskJoobyDataCache" USING btree ("ExpiresAt");
CREATE UNIQUE INDEX "IX_AskJoobyDataCache_PointerKey" ON "AskJoobyDataCache" USING btree ("PointerKey");
CREATE INDEX "IX_AskJoobyDataCache_TenantRegistryId" ON "AskJoobyDataCache" USING btree ("TenantRegistryId");
```

## AskJoobyDataCache relationships

The AskJoobyDataCache table joins to these tables:

```text
"AskJoobyDataCache"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyDataCache"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AskJoobyDataCache table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyConversation {
        int Id PK
    }
    AskJoobyDataCache {
        int Id PK
        int TenantRegistryId FK
        int AskJoobyConversationId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyDataCache }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyDataCache }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyDataCache code

The AskJoobyDataCache table is mapped by the class `Jube.Data.Poco.AskJoobyDataCache` in `Jube.Data/Poco/AskJoobyDataCache.cs`.
