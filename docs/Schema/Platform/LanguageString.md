---
layout: default
title: LanguageString
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# LanguageString

One translated interface string, keyed by LanguageStringKey within a language.

The LanguageString table is in the Platform area of the database schema and has 4 columns.

Dynamic SQL may read the LanguageString table.

## LanguageString columns

```sql
CREATE TABLE "LanguageString" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "LanguageStringKey" text,
    "LanguageString" text,
    "LanguageId" integer,
    -- Foreign key to Language.Id, not an enumeration. Join to Language for the name.
    CONSTRAINT "PK_LanguageString" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_LanguageString_LanguageId_Language_Id" FOREIGN KEY ("LanguageId") REFERENCES "Language" ("Id")
);
COMMENT ON TABLE "LanguageString" IS 'One translated interface string, keyed by LanguageStringKey within a language.';
```

## LanguageString indexes

```sql
CREATE INDEX "IX_LanguageString_LanguageId" ON "LanguageString" USING btree ("LanguageId");
```

## LanguageString relationships

The LanguageString table joins to these tables:

```text
"LanguageString"."LanguageId" = "Language"."Id" (declared, many to zero or one)
```

The diagram of the LanguageString table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Language {
        int Id PK
    }
    LanguageString {
        int Id PK
        int LanguageId FK
    }
    LanguageString }o--o| Language : "LanguageId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## LanguageString code

The LanguageString table is mapped by the class `Jube.Data.Poco.LanguageString` in `Jube.Data/Poco/LanguageString.cs`.
