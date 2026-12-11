---
layout: default
title: CaseWorkflowFormValidatorVersion
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowFormValidatorVersion

The earlier state of a CaseWorkflowFormValidator recorded each time it is updated; the live row is in CaseWorkflowFormValidator.

The CaseWorkflowFormValidatorVersion table is in the Case Workflows area of the database schema and has 22 columns.

Dynamic SQL may not read the CaseWorkflowFormValidatorVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseWorkflowFormValidatorVersion columns

```sql
CREATE TABLE "CaseWorkflowFormValidatorVersion" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowFormValidatorId" integer,
    -- The row this earlier state belongs to, matching CaseWorkflowFormValidator.Id.
    "Guid" uuid,
    "CaseWorkflowFormGuid" uuid,
    -- Guid of the Case Workflow Form whose submission the validator checks.
    "Name" text,
    "FieldName" text,
    -- The name attribute of the form element the rule validates, matched ignoring case. A rule whose field is no longer in the template is ignored when the form is submitted.
    "KindId" smallint,
    -- The kind of rule: 1 Required, the field must have a value; 2 Required When, the field must have a value when the field named in Argument1 equals Argument2; 3 Range, the value must be between the minimum in Argument1 and the maximum in Argument2 (numbers or ISO dates, either may be blank); 4 Length, the value must be between Argument1 and Argument2 characters (either may be blank); 5 Pattern, the value must match the regular expression in Argument1; 6 Compare, the value must stand in the relation in Argument1 (eq, ne, lt, le, gt, ge) to the field named in Argument2; 7 In List, the value must be in the model list named in Argument1; 8 In Dictionary, the value must be a key of the model dictionary named in Argument1; 9 SQL, the scalar in Sql must be boolean true.
    "Argument1" text,
    -- The first argument of the rule; its meaning depends on KindId.
    "Argument2" text,
    -- The second argument of the rule; its meaning depends on KindId.
    "Sql" text,
    -- For KindId 9, a single SELECT that returns one boolean. It may use the bound parameters @value, the value of the field, @CaseId, @CaseKeyValue and @ followed by the name of any other field of the form. It runs read only, against the tenant's own rows, with a short timeout; any failure counts as a failed validation.
    "Message" text,
    -- Optional text shown to the investigator when the rule fails, in place of the standard message for the kind.
    "Active" smallint,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    "DeletedUser" text,
    "DeletedDate" timestamp without time zone,
    "Version" integer,
    "ImportId" integer,
    -- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    "Description" character varying(500),
    -- The Description the Case Workflow Form Validator carried at the moment this superseded version was copied out of the live row in CaseWorkflowFormValidator.
    CONSTRAINT "PK_CaseWorkflowFormValidatorVersion" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowFormValidatorVersion" IS 'The earlier state of a CaseWorkflowFormValidator recorded each time it is updated; the live row is in CaseWorkflowFormValidator.';
```

## CaseWorkflowFormValidatorVersion indexes

```sql
CREATE INDEX "IX_CaseWorkflowFormValidatorVersion_CaseWorkflowFormValidatorId" ON "CaseWorkflowFormValidatorVersion" USING btree ("CaseWorkflowFormValidatorId");
```

## CaseWorkflowFormValidatorVersion relationships

The CaseWorkflowFormValidatorVersion table joins to these tables:

```text
"CaseWorkflowFormValidatorVersion"."CaseWorkflowFormValidatorId" = "CaseWorkflowFormValidator"."Id" (by name, many to zero or one, "CaseWorkflowFormValidatorVersion" not readable by dynamic SQL, "CaseWorkflowFormValidator" not readable by dynamic SQL)
"CaseWorkflowFormValidatorVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowFormValidatorVersion" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowFormValidatorVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowFormValidator["CaseWorkflowFormValidator (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CaseWorkflowFormValidatorVersion["CaseWorkflowFormValidatorVersion (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseWorkflowFormValidatorId
        int ImportId
    }
    Import {
        int Id PK
    }
    CaseWorkflowFormValidatorVersion }o..o| CaseWorkflowFormValidator : "CaseWorkflowFormValidatorId = Id, by name, not readable by dynamic SQL"
    CaseWorkflowFormValidatorVersion }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseWorkflowFormValidator", "CaseWorkflowFormValidatorVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowFormValidatorVersion code

The CaseWorkflowFormValidatorVersion table is mapped by the class `Jube.Data.Poco.CaseWorkflowFormValidatorVersion` in `Jube.Data/Poco/CaseWorkflowFormValidatorVersion.cs`.
