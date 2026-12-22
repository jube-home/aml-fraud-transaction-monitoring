---
layout: default
title: CaseWorkflowFormValidator
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowFormValidator

One server-side validation rule for one field of a CaseWorkflowForm, paired to the HTML element by FieldName. The rules run, in order of Id, when a form entry is submitted and only for fields the template shows for the submitted values. Joins CaseWorkflowForm by CaseWorkflowFormGuid on Guid rather than on Id so that a configuration export carries the rule with the form. A KindId of 9 holds SQL in Sql that must return exactly one row and one column that is boolean true to pass.

The CaseWorkflowFormValidator table is in the Case Workflows area of the database schema and has 21 columns.

Dynamic SQL may not read the CaseWorkflowFormValidator table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseWorkflowFormValidator columns

```sql
CREATE TABLE "CaseWorkflowFormValidator" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    -- Optional free text the user enters to describe what this Case Workflow Form Validator is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "PK_CaseWorkflowFormValidator" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowFormValidator" IS 'One server-side validation rule for one field of a CaseWorkflowForm, paired to the HTML element by FieldName. The rules run, in order of Id, when a form entry is submitted and only for fields the template shows for the submitted values. Joins CaseWorkflowForm by CaseWorkflowFormGuid on Guid rather than on Id so that a configuration export carries the rule with the form. A KindId of 9 holds SQL in Sql that must return exactly one row and one column that is boolean true to pass.';
```

## CaseWorkflowFormValidator indexes

```sql
CREATE INDEX "IX_CaseWorkflowFormValidator_CaseWorkflowFormGuid_Deleted" ON "CaseWorkflowFormValidator" USING btree ("CaseWorkflowFormGuid", "Deleted");
```

## CaseWorkflowFormValidator relationships

The CaseWorkflowFormValidator table joins to these tables:

```text
"CaseWorkflowFormValidator"."ImportId" = "Import"."Id" (by name, many to zero or one, "CaseWorkflowFormValidator" not readable by dynamic SQL)
```

These tables join to the CaseWorkflowFormValidator table:

```text
"CaseWorkflowFormValidatorVersion"."CaseWorkflowFormValidatorId" = "CaseWorkflowFormValidator"."Id" (by name, many to zero or one, "CaseWorkflowFormValidatorVersion" not readable by dynamic SQL, "CaseWorkflowFormValidator" not readable by dynamic SQL)
```

The CaseWorkflowFormValidator table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowFormValidator"."CaseWorkflowFormGuid" = "CaseWorkflowForm"."Guid" (mapped in code, no cardinality stated, direction unknown, "CaseWorkflowFormValidator" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowFormValidator table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowForm {
        uuid Guid
    }
    CaseWorkflowFormValidator["CaseWorkflowFormValidator (not readable by dynamic SQL)"] {
        bigint Id PK
        uuid CaseWorkflowFormGuid
        int ImportId
    }
    CaseWorkflowFormValidatorVersion["CaseWorkflowFormValidatorVersion (not readable by dynamic SQL)"] {
        int CaseWorkflowFormValidatorId
    }
    Import {
        int Id PK
    }
    CaseWorkflowFormValidator }o..o{ CaseWorkflowForm : "CaseWorkflowFormGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowFormValidator }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    CaseWorkflowFormValidatorVersion }o..o| CaseWorkflowFormValidator : "CaseWorkflowFormValidatorId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseWorkflowFormValidator", "CaseWorkflowFormValidatorVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowFormValidator code

The CaseWorkflowFormValidator table is mapped by the class `Jube.Data.Poco.CaseWorkflowFormValidator` in `Jube.Data/Poco/CaseWorkflowFormValidator.cs`.
