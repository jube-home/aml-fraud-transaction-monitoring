---
layout: default
title: CaseSimilarityComponentFrequency
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseSimilarityComponentFrequency

How many cases of a case workflow carry each similarity component, kept in step with CaseSimilarityComponent by the similarity sweep. A fact many cases share weighs little when cases are compared; a rare one weighs a lot.

The CaseSimilarityComponentFrequency table is in the Cases area of the database schema and has 5 columns.

Dynamic SQL may not read the CaseSimilarityComponentFrequency table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseSimilarityComponentFrequency columns

```sql
CREATE TABLE "CaseSimilarityComponentFrequency" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowGuid" uuid NOT NULL,
    -- The case workflow the count belongs to.
    "KindId" smallint NOT NULL,
    -- The kind of fact, as on CaseSimilarityComponent. Kind 0 with an empty component is the number of cases of the workflow that have a similarity vector.
    "Component" character varying(300) NOT NULL,
    -- The fact, as on CaseSimilarityComponent.
    "CaseCount" integer NOT NULL,
    -- The number of cases of the workflow carrying the fact.
    CONSTRAINT "PK_CaseSimilarityComponentFrequency" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseSimilarityComponentFrequency" IS 'How many cases of a case workflow carry each similarity component, kept in step with CaseSimilarityComponent by the similarity sweep. A fact many cases share weighs little when cases are compared; a rare one weighs a lot.';
```

## CaseSimilarityComponentFrequency indexes

```sql
CREATE UNIQUE INDEX "IX_CaseSimilarityComponentFrequency_Component" ON "CaseSimilarityComponentFrequency" USING btree ("CaseWorkflowGuid", "KindId", "Component");
```

## CaseSimilarityComponentFrequency relationships

The CaseSimilarityComponentFrequency table has no declared, mapped or by name relationships.

## CaseSimilarityComponentFrequency code

The CaseSimilarityComponentFrequency table is mapped by the class `Jube.Data.Poco.CaseSimilarityComponentFrequency` in `Jube.Data/Poco/CaseSimilarityComponentFrequency.cs`.
