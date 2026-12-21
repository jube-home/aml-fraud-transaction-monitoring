---
layout: default
title: ExampleCustomerCaseManagement
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExampleCustomerCaseManagement

Example data behind a shipped demonstration visualisation. Not operational data.

The ExampleCustomerCaseManagement table is in the Platform area of the database schema and has 5 columns.

Dynamic SQL may read the ExampleCustomerCaseManagement table.

## ExampleCustomerCaseManagement columns

```sql
CREATE TABLE "ExampleCustomerCaseManagement" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "MCC" text,
    "AccountId" text,
    "Frequency" integer,
    "Sum" double precision,
    CONSTRAINT "PK_ExampleCustomerCaseManagement" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ExampleCustomerCaseManagement" IS 'Example data behind a shipped demonstration visualisation. Not operational data.';
```

## ExampleCustomerCaseManagement indexes

The ExampleCustomerCaseManagement table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## ExampleCustomerCaseManagement relationships

The ExampleCustomerCaseManagement table has no declared, mapped or by name relationships.

## ExampleCustomerCaseManagement code

The ExampleCustomerCaseManagement table is mapped by the class `Jube.Data.Poco.ExampleCustomerCaseManagement` in `Jube.Data/Poco/ExampleCustomerCaseManagement.cs`.
