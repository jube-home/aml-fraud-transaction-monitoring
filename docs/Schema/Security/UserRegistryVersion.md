---
layout: default
title: UserRegistryVersion
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# UserRegistryVersion

Audit history for UserRegistry. On update the superseded UserRegistry row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. UserRegistryId points back at the live row. See UserRegistry for what the columns mean.

The UserRegistryVersion table is in the Security and Tenancy area of the database schema and has 21 columns.

Dynamic SQL may not read the UserRegistryVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## UserRegistryVersion columns

```sql
CREATE TABLE "UserRegistryVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "UserRegistryId" integer,
    "Guid" uuid,
    "Name" text,
    "Email" text,
    "Password" text,
    "PasswordExpiryDate" timestamp without time zone,
    "PasswordCreatedDate" timestamp without time zone,
    "FailedPasswordCount" integer,
    "LastLoginDate" timestamp without time zone,
    "PasswordLocked" smallint,
    "PasswordLockedDate" timestamp without time zone,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "InheritedId" integer,
    "RoleRegistryGuid" uuid,
    CONSTRAINT "PK_UserRegistryVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_UserRegistryVersion_UserRegistryId_UserRegistry_Id" FOREIGN KEY ("UserRegistryId") REFERENCES "UserRegistry" ("Id")
);
COMMENT ON TABLE "UserRegistryVersion" IS 'Audit history for UserRegistry. On update the superseded UserRegistry row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. UserRegistryId points back at the live row. See UserRegistry for what the columns mean.';
```

## UserRegistryVersion indexes

The UserRegistryVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## UserRegistryVersion relationships

The UserRegistryVersion table joins to these tables:

```text
"UserRegistryVersion"."UserRegistryId" = "UserRegistry"."Id" (declared, many to zero or one, "UserRegistryVersion" not readable by dynamic SQL, "UserRegistry" not readable by dynamic SQL)
```

The diagram of the UserRegistryVersion table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    UserRegistry["UserRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    UserRegistryVersion["UserRegistryVersion (not readable by dynamic SQL)"] {
        int Id PK
        int UserRegistryId FK
    }
    UserRegistryVersion }o--o| UserRegistry : "UserRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "UserRegistry", "UserRegistryVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## UserRegistryVersion code

The UserRegistryVersion table is mapped by the class `Jube.Data.Poco.UserRegistryVersion` in `Jube.Data/Poco/UserRegistryVersion.cs`.
