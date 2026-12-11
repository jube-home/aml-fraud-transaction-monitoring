---
layout: default
title: CaseWorkflowFormEntryValue
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowFormEntryValue

One field of one completed form, broken out by name and value so it can be reported on without parsing the payload.

The CaseWorkflowFormEntryValue table is in the Case Workflows area of the database schema and has 4 columns.

Dynamic SQL may read the CaseWorkflowFormEntryValue table.

## CaseWorkflowFormEntryValue columns

```sql
CREATE TABLE "CaseWorkflowFormEntryValue" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "Value" text,
    "CaseWorkflowFormEntryId" integer,
    CONSTRAINT "PK_CaseWorkflowFormEntryValue" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseWorkflowFormEntryValue_CaseWorkflowFormEntryId_CaseWorkf" FOREIGN KEY ("CaseWorkflowFormEntryId") REFERENCES "CaseWorkflowFormEntry" ("Id")
);
COMMENT ON TABLE "CaseWorkflowFormEntryValue" IS 'One field of one completed form, broken out by name and value so it can be reported on without parsing the payload.';
```

## CaseWorkflowFormEntryValue indexes

```sql
CREATE INDEX "IX_CaseWorkflowFormEntryValue_CaseWorkflowFormEntryId" ON "CaseWorkflowFormEntryValue" USING btree ("CaseWorkflowFormEntryId" DESC);
```

## CaseWorkflowFormEntryValue relationships

The CaseWorkflowFormEntryValue table joins to these tables:

```text
"CaseWorkflowFormEntryValue"."CaseWorkflowFormEntryId" = "CaseWorkflowFormEntry"."Id" (declared, many to zero or one)
```

The diagram of the CaseWorkflowFormEntryValue table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowFormEntry {
        int Id PK
    }
    CaseWorkflowFormEntryValue {
        bigint Id PK
        int CaseWorkflowFormEntryId FK
    }
    CaseWorkflowFormEntryValue }o--o| CaseWorkflowFormEntry : "CaseWorkflowFormEntryId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowFormEntryValue code

The CaseWorkflowFormEntryValue table is mapped by the class `Jube.Data.Poco.CaseWorkflowFormEntryValue` in `Jube.Data/Poco/CaseWorkflowFormEntryValue.cs`.
