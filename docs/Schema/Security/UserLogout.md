---
layout: default
title: UserLogout
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# UserLogout

One session ending, with how it ended, whether it was cut by another user, and how long the session had been open.

The UserLogout table is in the Security and Tenancy area of the database schema and has 12 columns.

Dynamic SQL may not read the UserLogout table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## UserLogout columns

```sql
CREATE TABLE "UserLogout" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedUser" text,
    "TenantRegistryId" integer,
    "CreatedDate" timestamp without time zone,
    "ReasonId" integer,
    "OutcomeId" integer,
    "RemoteIp" text,
    "LocalIp" text,
    "UserAgent" text,
    "SessionStartDate" timestamp without time zone,
    "CutByUser" text,
    "Message" character varying(512),
    CONSTRAINT "PK_UserLogout" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "UserLogout" IS 'One session ending, with how it ended, whether it was cut by another user, and how long the session had been open.';
```

## UserLogout indexes

```sql
CREATE INDEX "IX_UserLogout_CreatedDate" ON "UserLogout" USING btree ("CreatedDate");
CREATE INDEX "IX_UserLogout_CreatedUser_CreatedDate" ON "UserLogout" USING btree ("CreatedUser", "CreatedDate");
```

## UserLogout relationships

The UserLogout table joins to these tables:

```text
"UserLogout"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "UserLogout" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the UserLogout table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    UserLogout["UserLogout (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
    }
    UserLogout }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry", "UserLogout". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## UserLogout code

The UserLogout table is mapped by the class `Jube.Data.Poco.UserLogout` in `Jube.Data/Poco/UserLogout.cs`.
