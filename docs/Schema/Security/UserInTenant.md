---
layout: default
title: UserInTenant
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# UserInTenant

Which tenant a user is currently working in. This single row per user is what every tenant scoped query in the system resolves the caller's tenancy through, so a user with no row here sees nothing at all.

The UserInTenant table is in the Security and Tenancy area of the database schema and has 5 columns.

Dynamic SQL may not read the UserInTenant table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## UserInTenant columns

```sql
CREATE TABLE "UserInTenant" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "User" text,
    "TenantRegistryId" integer,
    "SwitchedUser" text,
    "SwitchedDate" timestamp without time zone,
    CONSTRAINT "PK_UserInTenant" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_UserInTenant_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "UserInTenant" IS 'Which tenant a user is currently working in. This single row per user is what every tenant scoped query in the system resolves the caller''s tenancy through, so a user with no row here sees nothing at all.';
```

## UserInTenant indexes

```sql
CREATE INDEX "IX_UserInTenant_User" ON "UserInTenant" USING btree ("User");
```

## UserInTenant relationships

The UserInTenant table joins to these tables:

```text
"UserInTenant"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "UserInTenant" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the UserInTenant table:

```text
"UserInTenantSwitchLog"."UserInTenantId" = "UserInTenant"."Id" (declared, many to zero or one, "UserInTenantSwitchLog" not readable by dynamic SQL, "UserInTenant" not readable by dynamic SQL)
```

The diagram of the UserInTenant table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    UserInTenant["UserInTenant (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId FK
    }
    UserInTenantSwitchLog["UserInTenantSwitchLog (not readable by dynamic SQL)"] {
        int UserInTenantId FK
    }
    UserInTenant }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    UserInTenantSwitchLog }o--o| UserInTenant : "UserInTenantId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry", "UserInTenant", "UserInTenantSwitchLog". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## UserInTenant code

The UserInTenant table is mapped by the class `Jube.Data.Poco.UserInTenant` in `Jube.Data/Poco/UserInTenant.cs`.
