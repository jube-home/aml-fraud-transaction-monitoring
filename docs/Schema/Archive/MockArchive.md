---
layout: default
title: MockArchive
parent: Archive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# MockArchive

Archive shaped rows served by the mock endpoints for demonstration and testing. Not real traffic, and the mock endpoints are switched off in any environment being scanned or measured.

The MockArchive table is in the Archive area of the database schema and has 10 columns.

Dynamic SQL may read the MockArchive table.

## MockArchive columns

```sql
CREATE TABLE "MockArchive" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Json" jsonb,
    "EntityAnalysisModelInstanceEntryGuid" uuid,
    "EntryKeyValue" text,
    "ResponseElevation" double precision,
    "EntityAnalysisModelActivationRuleId" integer,
    "EntityAnalysisModelId" integer,
    "ActivationRuleCount" integer,
    "CreatedDate" timestamp without time zone,
    "ReferenceDate" timestamp without time zone,
    CONSTRAINT "PK_MockArchive" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_MockArchive_EntityAnalysisModelId_EntityAnalysisModel_Id" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id")
);
COMMENT ON TABLE "MockArchive" IS 'Archive shaped rows served by the mock endpoints for demonstration and testing. Not real traffic, and the mock endpoints are switched off in any environment being scanned or measured.';
```

## MockArchive indexes

```sql
CREATE INDEX "IX_MockArchive_CreatedDate" ON "MockArchive" USING btree ("CreatedDate" DESC);
CREATE INDEX "IX_MockArchive_EntityAnalysisModelId_EntityAnalysisModelActivat" ON "MockArchive" USING btree ("EntityAnalysisModelId", "EntityAnalysisModelActivationRuleId", "ActivationRuleCount");
CREATE INDEX "IX_MockArchive_EntityAnalysisModelId_EntryKeyValue" ON "MockArchive" USING btree ("EntityAnalysisModelId", "EntryKeyValue");
CREATE INDEX "IX_MockArchive_EntityAnalysisModelId_ReferenceDate" ON "MockArchive" USING btree ("EntityAnalysisModelId", "ReferenceDate" DESC);
CREATE UNIQUE INDEX "IX_MockArchive_EntityAnalysisModelInstanceEntryGuid" ON "MockArchive" USING btree ("EntityAnalysisModelInstanceEntryGuid");
CREATE INDEX "IX_MockArchive_EntryKeyValue_EntityAnalysisModelId" ON "MockArchive" USING btree ("EntryKeyValue", "EntityAnalysisModelId" DESC);
CREATE INDEX "IX_MockArchive_Json" ON "MockArchive" USING gin ("Json");
CREATE INDEX "IX_MockArchive_ReferenceDate" ON "MockArchive" USING btree ("ReferenceDate" DESC);
```

## MockArchive relationships

The MockArchive table joins to these tables:

```text
"MockArchive"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"MockArchive"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
```

The diagram of the MockArchive table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelActivationRule {
        int Id PK
    }
    MockArchive {
        bigint Id PK
        int EntityAnalysisModelActivationRuleId
        int EntityAnalysisModelId FK
    }
    MockArchive }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    MockArchive }o..o| EntityAnalysisModelActivationRule : "EntityAnalysisModelActivationRuleId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## MockArchive code

The MockArchive table is mapped by the class `Jube.Data.Poco.MockArchive` in `Jube.Data/Poco/MockArchive.cs`.
