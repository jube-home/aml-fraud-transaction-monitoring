---
layout: default
title: CaseWorkflowFormEntry
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowFormEntry

One completed form against one case, with the submitted payload. The individual field values are broken out into CaseWorkflowFormEntryValue.

The CaseWorkflowFormEntry table is in the Case Workflows area of the database schema and has 11 columns.

Dynamic SQL may read the CaseWorkflowFormEntry table.

## CaseWorkflowFormEntry columns

```sql
CREATE TABLE "CaseWorkflowFormEntry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Payload" text,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "CaseKey" text,
    "CaseId" integer,
    "CaseWorkflowFormId" integer,
    "CaseKeyValue" text,
    "Sql" text,
    -- The SQL of the form as it was when the entry was completed, or null for an entry completed before forms were drawn from SQL.
    "Template" text,
    -- The template text of the form as it was when the entry was completed, so the entry can be drawn exactly as it was completed.
    "Rows" jsonb,
    -- The rows the form's SQL returned for the case at the moment the entry was completed, as a JSON array of objects keyed by column name. The submitted values are in CaseWorkflowFormEntryValue.
    CONSTRAINT "PK_CaseWorkflowFormEntry" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseWorkflowFormEntry_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id")
);
COMMENT ON TABLE "CaseWorkflowFormEntry" IS 'One completed form against one case, with the submitted payload. The individual field values are broken out into CaseWorkflowFormEntryValue.';
```

## CaseWorkflowFormEntry indexes

```sql
CREATE INDEX "IX_CaseWorkflowFormEntry_CaseId" ON "CaseWorkflowFormEntry" USING btree ("CaseId");
CREATE INDEX "IX_CaseWorkflowFormEntry_CaseKey_CaseKeyValue" ON "CaseWorkflowFormEntry" USING btree ("CaseKey", "CaseKeyValue");
```

## CaseWorkflowFormEntry relationships

The CaseWorkflowFormEntry table joins to these tables:

```text
"CaseWorkflowFormEntry"."CaseId" = "Case"."Id" (declared, many to zero or one)
"CaseWorkflowFormEntry"."CaseWorkflowFormId" = "CaseWorkflowForm"."Id" (by name, many to zero or one)
```

These tables join to the CaseWorkflowFormEntry table:

```text
"CaseWorkflowFormEntryValue"."CaseWorkflowFormEntryId" = "CaseWorkflowFormEntry"."Id" (declared, many to zero or one)
```

The diagram of the CaseWorkflowFormEntry table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseWorkflowForm {
        bigint Id PK
    }
    CaseWorkflowFormEntry {
        int Id PK
        int CaseId FK
        int CaseWorkflowFormId
    }
    CaseWorkflowFormEntryValue {
        int CaseWorkflowFormEntryId FK
    }
    CaseWorkflowFormEntry }o--o| Case : "CaseId = Id, declared"
    CaseWorkflowFormEntry }o..o| CaseWorkflowForm : "CaseWorkflowFormId = Id, by name"
    CaseWorkflowFormEntryValue }o--o| CaseWorkflowFormEntry : "CaseWorkflowFormEntryId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowFormEntry code

The CaseWorkflowFormEntry table is mapped by the class `Jube.Data.Poco.CaseWorkflowFormEntry` in `Jube.Data/Poco/CaseWorkflowFormEntry.cs`.
