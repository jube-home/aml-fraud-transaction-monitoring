---
layout: default
title: Language
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# Language

The languages available for interface strings. Referenced by LanguageString.

The Language table is in the Platform area of the database schema and has 2 columns.

Dynamic SQL may read the Language table.

## Language columns

```sql
CREATE TABLE "Language" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    CONSTRAINT "PK_Language" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "Language" IS 'The languages available for interface strings. Referenced by LanguageString.';
```

## Language indexes

The Language table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## Language relationships

These tables join to the Language table:

```text
"EntityAnalysisInlineScript"."LanguageId" = "Language"."Id" (by name, many to zero or one)
"LanguageString"."LanguageId" = "Language"."Id" (declared, many to zero or one)
```

The diagram of the Language table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisInlineScript {
        smallint LanguageId
    }
    Language {
        int Id PK
    }
    LanguageString {
        int LanguageId FK
    }
    EntityAnalysisInlineScript }o..o| Language : "LanguageId = Id, by name"
    LanguageString }o--o| Language : "LanguageId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## Language code

The Language table is mapped by the class `Jube.Data.Poco.Language` in `Jube.Data/Poco/Language.cs`.
