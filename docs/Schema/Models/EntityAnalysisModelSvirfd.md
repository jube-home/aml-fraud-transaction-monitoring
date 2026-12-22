---
layout: default
title: EntityAnalysisModelSvirfd
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelSvirfd

An IP address field of a model that is looked up for IP intelligence (svirfd.com) at invocation: geolocation with its evidence and confidence, ASN and routing with RPKI, VPN, Tor and relay lists, cloud and connection type. The whole record is read as a typed object under Svirfd.{Name}.{Member} in every rule type, returned in the response when ResponsePayload is 1 and archived for the case journal when ReportTable is 1. The HTTP Adaptation twin for IP intelligence.

The EntityAnalysisModelSvirfd table is in the Models area of the database schema and has 20 columns.

Dynamic SQL may not read the EntityAnalysisModelSvirfd table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelSvirfd columns

```sql
CREATE TABLE "EntityAnalysisModelSvirfd" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" integer NOT NULL,
    -- The model the Svirfd entry belongs to, matching EntityAnalysisModel.Id.
    "Name" text NOT NULL,
    -- The entry name used in rules as Svirfd.{Name}.{Member}; unique within the model, identifier-safe.
    "RequestXPathName" text NOT NULL,
    -- The model request XPath of data type IP (8) whose value is the address looked up.
    "ResponsePayload" smallint DEFAULT (0) NOT NULL,
    -- When 1 the whole IP intelligence record is returned in the response JSON under Svirfd.
    "ReportTable" smallint DEFAULT (1) NOT NULL,
    -- When 1 the record is written into the archive JSON under svirfd, which reporting, training and the case journal drift comparison read.
    "Active" smallint DEFAULT (0) NOT NULL,
    "Locked" smallint DEFAULT (0) NOT NULL,
    "Version" integer,
    "Guid" uuid DEFAULT (gen_random_uuid()) NOT NULL,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "ImportId" integer,
    -- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    "Narrative" smallint DEFAULT (1) NOT NULL,
    -- When 1 the plain-English narrative is rendered onto the record at invocation, so it is returned in the response and archived with it.
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Svirfd is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "EntityAnalysisModelSvirfd_pkey" PRIMARY KEY ("Id"),
    CONSTRAINT "EntityAnalysisModelSvirfd_EntityAnalysisModelId_fkey" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelSvirfd" IS 'An IP address field of a model that is looked up for IP intelligence (svirfd.com) at invocation: geolocation with its evidence and confidence, ASN and routing with RPKI, VPN, Tor and relay lists, cloud and connection type. The whole record is read as a typed object under Svirfd.{Name}.{Member} in every rule type, returned in the response when ResponsePayload is 1 and archived for the case journal when ReportTable is 1. The HTTP Adaptation twin for IP intelligence.';
```

## EntityAnalysisModelSvirfd indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelSvirfd_Model" ON "EntityAnalysisModelSvirfd" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE UNIQUE INDEX "IX_EntityAnalysisModelSvirfd_Name" ON "EntityAnalysisModelSvirfd" USING btree ("EntityAnalysisModelId", (lower("Name"))) WHERE COALESCE("Deleted", 0) = 0;
```

## EntityAnalysisModelSvirfd relationships

The EntityAnalysisModelSvirfd table joins to these tables:

```text
"EntityAnalysisModelSvirfd"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to one, "EntityAnalysisModelSvirfd" not readable by dynamic SQL)
"EntityAnalysisModelSvirfd"."ImportId" = "Import"."Id" (by name, many to zero or one, "EntityAnalysisModelSvirfd" not readable by dynamic SQL)
```

These tables join to the EntityAnalysisModelSvirfd table:

```text
"EntityAnalysisModelSvirfdVersion"."EntityAnalysisModelSvirfdId" = "EntityAnalysisModelSvirfd"."Id" (by name, many to one, "EntityAnalysisModelSvirfdVersion" not readable by dynamic SQL, "EntityAnalysisModelSvirfd" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelSvirfd table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelSvirfd["EntityAnalysisModelSvirfd (not readable by dynamic SQL)"] {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId
    }
    EntityAnalysisModelSvirfdVersion["EntityAnalysisModelSvirfdVersion (not readable by dynamic SQL)"] {
        int EntityAnalysisModelSvirfdId
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelSvirfd }o--|| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared, not readable by dynamic SQL"
    EntityAnalysisModelSvirfd }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    EntityAnalysisModelSvirfdVersion }o..|| EntityAnalysisModelSvirfd : "EntityAnalysisModelSvirfdId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelSvirfd", "EntityAnalysisModelSvirfdVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelSvirfd code

The EntityAnalysisModelSvirfd table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelSvirfd` in `Jube.Data/Poco/EntityAnalysisModelSvirfd.cs`.
