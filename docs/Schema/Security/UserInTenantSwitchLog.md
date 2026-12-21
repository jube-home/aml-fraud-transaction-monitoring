---
layout: default
title: UserInTenantSwitchLog
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# UserInTenantSwitchLog

The history of a user switching between tenants, which is the audit trail behind UserInTenant holding only the current one.

The UserInTenantSwitchLog table is in the Security and Tenancy area of the database schema and has 5 columns.

Dynamic SQL may not read the UserInTenantSwitchLog table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## UserInTenantSwitchLog columns

```sql
CREATE TABLE "UserInTenantSwitchLog" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "UserInTenantId" integer,
    "TenantRegistryId" integer,
    "SwitchedUser" text,
    "SwitchedDate" timestamp without time zone,
    CONSTRAINT "PK_UserInTenantSwitchLog" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_UserInTenantSwitchLog_UserInTenantId_UserInTenant_Id" FOREIGN KEY ("UserInTenantId") REFERENCES "UserInTenant" ("Id")
);
COMMENT ON TABLE "UserInTenantSwitchLog" IS 'The history of a user switching between tenants, which is the audit trail behind UserInTenant holding only the current one.';
```

## UserInTenantSwitchLog indexes

```sql
CREATE INDEX "IX_UserInTenantSwitchLog_SwitchedDate" ON "UserInTenantSwitchLog" USING btree ("SwitchedDate");
```

## UserInTenantSwitchLog relationships

The UserInTenantSwitchLog table joins to these tables:

```text
"UserInTenantSwitchLog"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "UserInTenantSwitchLog" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"UserInTenantSwitchLog"."UserInTenantId" = "UserInTenant"."Id" (declared, many to zero or one, "UserInTenantSwitchLog" not readable by dynamic SQL, "UserInTenant" not readable by dynamic SQL)
```

The diagram of the UserInTenantSwitchLog table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    UserInTenant["UserInTenant (not readable by dynamic SQL)"] {
        int Id PK
    }
    UserInTenantSwitchLog["UserInTenantSwitchLog (not readable by dynamic SQL)"] {
        int Id PK
        int UserInTenantId FK
        int TenantRegistryId
    }
    UserInTenantSwitchLog }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
    UserInTenantSwitchLog }o--o| UserInTenant : "UserInTenantId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry", "UserInTenant", "UserInTenantSwitchLog". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## UserInTenantSwitchLog code

The UserInTenantSwitchLog table is mapped by the class `Jube.Data.Poco.UserInTenantSwitchLog` in `Jube.Data/Poco/UserInTenantSwitchLog.cs`.
