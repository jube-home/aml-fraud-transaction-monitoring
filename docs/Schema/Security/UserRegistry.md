---
layout: default
title: UserRegistry
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# UserRegistry

A user account, with the hashed password and everything governing its expiry and lockout, and the role it holds. TokensValidFrom invalidates every token issued before it, which is how a session is revoked.

The UserRegistry table is in the Security and Tenancy area of the database schema and has 30 columns.

Dynamic SQL may not read the UserRegistry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## UserRegistry columns

UserRegistry: columns 1 to 15 of 30.

```sql
CREATE TABLE "UserRegistry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "DeletedDate" timestamp without time zone
);
COMMENT ON TABLE "UserRegistry" IS 'A user account, with the hashed password and everything governing its expiry and lockout, and the role it holds. TokensValidFrom invalidates every token issued before it, which is how a session is revoked.';
```

UserRegistry: columns 16 to 30 of 30.

```sql
ALTER TABLE "UserRegistry" ADD COLUMN "DeletedUser" text;
ALTER TABLE "UserRegistry" ADD COLUMN "Version" integer;
ALTER TABLE "UserRegistry" ADD COLUMN "InheritedId" integer;
ALTER TABLE "UserRegistry" ADD COLUMN "Guid" uuid;
ALTER TABLE "UserRegistry" ADD COLUMN "ImportId" integer;
ALTER TABLE "UserRegistry" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "UserRegistry" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "UserRegistry" ADD COLUMN "RoleRegistryGuid" uuid;
ALTER TABLE "UserRegistry" ADD COLUMN "WirePasswordHash" smallint;
ALTER TABLE "UserRegistry" ADD COLUMN "TokensValidFrom" timestamp without time zone;
ALTER TABLE "UserRegistry" ADD COLUMN "TotpSecret" text;
-- The authenticator app secret for time based one time passwords (TOTP, RFC 6238), encrypted with AES-GCM under a key derived from MfaSecretEncryptionKey. Never returned by any API. Null when no authenticator has been set up. Present with a null TotpEnrolledDate while set up is pending the first valid code.
ALTER TABLE "UserRegistry" ADD COLUMN "TotpEnrolledDate" timestamp without time zone;
-- When the user proved their authenticator by entering a valid code (UTC). Null while set up is pending or no authenticator exists.
ALTER TABLE "UserRegistry" ADD COLUMN "TotpLastAcceptedStep" bigint;
-- The 30 second time step of the last accepted code, so that a code can never be used twice.
ALTER TABLE "UserRegistry" ADD COLUMN "TotpEnrolmentCodeHash" text;
-- SHA-256 of the single use enrolment code an administrator issued so that this user can set up an authenticator app. Kept while the set up is pending, so that a user who did not finish can start again with the same code, and cleared in the statement that confirms the authenticator. Null when no code is outstanding, in which case set up is refused.
ALTER TABLE "UserRegistry" ADD COLUMN "TotpEnrolmentCodeIssuedDate" timestamp without time zone;
-- When the single use enrolment code was issued. The code, and with it a pending authenticator secret, stops working once MfaTotpEnrolmentCodeLifetimeHours have passed. Cleared when the authenticator is confirmed. Null when no code is outstanding.
```

UserRegistry: constraints.

```sql
ALTER TABLE "UserRegistry" ADD CONSTRAINT "PK_UserRegistry" PRIMARY KEY ("Id");
ALTER TABLE "UserRegistry" ADD CONSTRAINT "FK_UserRegistry_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## UserRegistry indexes

```sql
CREATE INDEX "IX_UserRegistry_Guid" ON "UserRegistry" USING btree ("Guid");
CREATE INDEX "IX_UserRegistry_ImportId" ON "UserRegistry" USING btree ("ImportId");
CREATE INDEX "IX_UserRegistry_Name" ON "UserRegistry" USING btree ("Name");
CREATE INDEX "IX_UserRegistry_Name_Active" ON "UserRegistry" USING btree ("Name", "Active");
CREATE INDEX "IX_UserRegistry_RoleRegistryGuid" ON "UserRegistry" USING btree ("RoleRegistryGuid");
CREATE UNIQUE INDEX "UX_UserRegistry_Name" ON "UserRegistry" USING btree ((lower("Name"))) WHERE COALESCE("Deleted", 0) = 0;
```

## UserRegistry relationships

The UserRegistry table joins to these tables:

```text
"UserRegistry"."ImportId" = "Import"."Id" (declared, many to zero or one, "UserRegistry" not readable by dynamic SQL)
```

These tables join to the UserRegistry table:

```text
"UserRegistryApiKey"."UserRegistryId" = "UserRegistry"."Id" (declared, many to zero or one, "UserRegistryApiKey" not readable by dynamic SQL, "UserRegistry" not readable by dynamic SQL)
"UserRegistryVersion"."UserRegistryId" = "UserRegistry"."Id" (declared, many to zero or one, "UserRegistryVersion" not readable by dynamic SQL, "UserRegistry" not readable by dynamic SQL)
```

The UserRegistry table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"RoleRegistry"."Guid" = "UserRegistry"."RoleRegistryGuid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL, "UserRegistry" not readable by dynamic SQL)
```

The diagram of the UserRegistry table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"] {
        uuid Guid
    }
    UserRegistry["UserRegistry (not readable by dynamic SQL)"] {
        int Id PK
        int ImportId FK
        uuid RoleRegistryGuid
    }
    UserRegistryApiKey["UserRegistryApiKey (not readable by dynamic SQL)"] {
        int UserRegistryId FK
    }
    UserRegistryVersion["UserRegistryVersion (not readable by dynamic SQL)"] {
        int UserRegistryId FK
    }
    RoleRegistry }o..o{ UserRegistry : "Guid = RoleRegistryGuid, mapped in code, direction unknown, not readable by dynamic SQL"
    UserRegistry }o--o| Import : "ImportId = Id, declared, not readable by dynamic SQL"
    UserRegistryApiKey }o--o| UserRegistry : "UserRegistryId = Id, declared, not readable by dynamic SQL"
    UserRegistryVersion }o--o| UserRegistry : "UserRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry", "UserRegistry", "UserRegistryApiKey", "UserRegistryVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## UserRegistry code

The UserRegistry table is mapped by the class `Jube.Data.Poco.UserRegistry` in `Jube.Data/Poco/UserRegistry.cs`.
