---
layout: default
title: EntityAnalysisInlineScript
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisInlineScript

A reusable inline script, written in Visual Basic .NET or C# and compiled by Roslyn, that models may attach. The compiled flag and any compilation error are recorded here; the attachment to a model is EntityAnalysisModelInlineScript.

The EntityAnalysisInlineScript table is in the Models area of the database schema and has 8 columns.

Dynamic SQL may read the EntityAnalysisInlineScript table.

## EntityAnalysisInlineScript columns

```sql
CREATE TABLE "EntityAnalysisInlineScript" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Code" text,
    "Dependency" text,
    "Name" text,
    "CreatedDate" timestamp without time zone,
    "LanguageId" smallint,
    -- Language the script in Code is compiled as by Roslyn. 1=Visual Basic .NET, 2=C#. Only 2 selects C#, so any other value, NULL included, is compiled as Visual Basic .NET.
    "Compiled" smallint,
    "CompileError" text,
    CONSTRAINT "PK_EntityAnalysisInlineScript" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisInlineScript" IS 'A reusable inline script, written in Visual Basic .NET or C# and compiled by Roslyn, that models may attach. The compiled flag and any compilation error are recorded here; the attachment to a model is EntityAnalysisModelInlineScript.';
```

## EntityAnalysisInlineScript indexes

The EntityAnalysisInlineScript table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisInlineScript relationships

The EntityAnalysisInlineScript table joins to these tables:

```text
"EntityAnalysisInlineScript"."LanguageId" = "Language"."Id" (by name, many to zero or one)
```

These tables join to the EntityAnalysisInlineScript table:

```text
"EntityAnalysisModelInlineScript"."EntityAnalysisInlineScriptId" = "EntityAnalysisInlineScript"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineScriptVersion"."EntityAnalysisInlineScriptId" = "EntityAnalysisInlineScript"."Id" (by name, many to zero or one)
```

The diagram of the EntityAnalysisInlineScript table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisInlineScript {
        int Id PK
        smallint LanguageId
    }
    EntityAnalysisModelInlineScript {
        int EntityAnalysisInlineScriptId FK
    }
    EntityAnalysisModelInlineScriptVersion {
        int EntityAnalysisInlineScriptId
    }
    Language {
        int Id PK
    }
    EntityAnalysisInlineScript }o..o| Language : "LanguageId = Id, by name"
    EntityAnalysisModelInlineScript }o--o| EntityAnalysisInlineScript : "EntityAnalysisInlineScriptId = Id, declared"
    EntityAnalysisModelInlineScriptVersion }o..o| EntityAnalysisInlineScript : "EntityAnalysisInlineScriptId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisInlineScript code

The EntityAnalysisInlineScript table is mapped by the class `Jube.Data.Poco.EntityAnalysisInlineScript` in `Jube.Data/Poco/EntityAnalysisInlineScript.cs`.
