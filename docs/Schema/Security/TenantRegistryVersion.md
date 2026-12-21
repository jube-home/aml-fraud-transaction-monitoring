---
layout: default
title: TenantRegistryVersion
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# TenantRegistryVersion

Audit history for TenantRegistry. On update the superseded TenantRegistry row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. TenantRegistryId points back at the live row. See TenantRegistry for what the columns mean.

The TenantRegistryVersion table is in the Security and Tenancy area of the database schema and has 21 columns.

Dynamic SQL may not read the TenantRegistryVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## TenantRegistryVersion columns

```sql
CREATE TABLE "TenantRegistryVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    "Name" text,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "Landlord" smallint,
    "Version" integer NOT NULL,
    "HttpAdaptationUrl" character varying(2048),
    -- Landlord-set base URL that this Tenant's HTTP Adaptation endpoints are appended to. Null falls back to the HttpAdaptationUrl environment setting. Must be https, public, and carry no credentials, query or fragment.
    "HttpAdaptationTimeoutMilliseconds" integer,
    -- Landlord-set timeout in milliseconds for this Tenant's HTTP Adaptation calls. Null falls back to the HttpAdaptationTimeout environment setting.
    "HttpAdaptationValidateSsl" smallint,
    -- When 1 or null the TLS certificate of this Tenant's HTTP Adaptation endpoint is validated. 0 disables validation. Only applies when HttpAdaptationUrl is set on the Tenant.
    "SvirfdRemoteLookupsEnabled" smallint DEFAULT (1),
    -- Landlord-set data-protection switch. When 1 or null the engine may send IP addresses from this Tenant's transactions to the remote Svirfd service. 0 means no remote Svirfd lookup is made for this Tenant (local and directory lookups are unaffected).
    "ProcessTaskEmailModeId" smallint DEFAULT (0),
    -- Landlord-set. Enumeration (ProcessTaskEmailMode): 0 or null use the installation setting (the ProcessTaskEmail Environment Variable), 1 email people in this Tenant about process tasks waiting for them or overdue, 2 never email them.
    "ProcessTaskEmailLanguageId" smallint DEFAULT (0),
    -- Landlord-set. Enumeration (ProcessTaskEmailLanguage): the language of the process task emails sent to people in this Tenant. 0 or null use the installation setting (the ProcessTaskEmailLanguage Environment Variable), 1 English, 2 Polish, 3 Arabic, 4 Georgian, 5 Indonesian, 6 Swedish, 7 Urdu, 8 Hindi, 9 French, 10 Spanish.
    "Description" character varying(500),
    -- The Description the Tenant Registry carried at the moment this superseded version was copied out of the live row in TenantRegistry.
    CONSTRAINT "PK_TenantRegistryVersion" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "TenantRegistryVersion" IS 'Audit history for TenantRegistry. On update the superseded TenantRegistry row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. TenantRegistryId points back at the live row. See TenantRegistry for what the columns mean.';
```

## TenantRegistryVersion indexes

```sql
CREATE INDEX "IX_TenantRegistryVersion_TenantRegistryId" ON "TenantRegistryVersion" USING btree ("TenantRegistryId");
```

## TenantRegistryVersion relationships

The TenantRegistryVersion table joins to these tables:

```text
"TenantRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistryVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the TenantRegistryVersion table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    TenantRegistryVersion["TenantRegistryVersion (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
    }
    TenantRegistryVersion }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry", "TenantRegistryVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## TenantRegistryVersion code

The TenantRegistryVersion table is mapped by the class `Jube.Data.Poco.TenantRegistryVersion` in `Jube.Data/Poco/TenantRegistryVersion.cs`.
