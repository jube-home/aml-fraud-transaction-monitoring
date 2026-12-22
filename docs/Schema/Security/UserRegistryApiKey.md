---
layout: default
title: UserRegistryApiKey
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# UserRegistryApiKey

An API key issued to a user, with the hashed key and a display fragment. The key itself is only ever shown once, at creation.

The UserRegistryApiKey table is in the Security and Tenancy area of the database schema and has 13 columns.

Dynamic SQL may not read the UserRegistryApiKey table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## UserRegistryApiKey columns

```sql
CREATE TABLE "UserRegistryApiKey" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "UserRegistryId" integer,
    "Name" text,
    "Description" text,
    "ApiKeyVersionId" integer,
    "ApiKey" text,
    "ApiKeyDisplay" text,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    CONSTRAINT "PK_UserRegistryApiKey" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_UserRegistryApiKey_UserRegistryId_UserRegistry_Id" FOREIGN KEY ("UserRegistryId") REFERENCES "UserRegistry" ("Id")
);
COMMENT ON TABLE "UserRegistryApiKey" IS 'An API key issued to a user, with the hashed key and a display fragment. The key itself is only ever shown once, at creation.';
```

## UserRegistryApiKey indexes

```sql
CREATE INDEX "IX_UserRegistryApiKey_UserRegistryId" ON "UserRegistryApiKey" USING btree ("UserRegistryId");
```

## UserRegistryApiKey relationships

The UserRegistryApiKey table joins to these tables:

```text
"UserRegistryApiKey"."UserRegistryId" = "UserRegistry"."Id" (declared, many to zero or one, "UserRegistryApiKey" not readable by dynamic SQL, "UserRegistry" not readable by dynamic SQL)
```

The diagram of the UserRegistryApiKey table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    UserRegistry["UserRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    UserRegistryApiKey["UserRegistryApiKey (not readable by dynamic SQL)"] {
        bigint Id PK
        int UserRegistryId FK
    }
    UserRegistryApiKey }o--o| UserRegistry : "UserRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "UserRegistry", "UserRegistryApiKey". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## UserRegistryApiKey code

The UserRegistryApiKey table is mapped by the class `Jube.Data.Poco.UserRegistryApiKey` in `Jube.Data/Poco/UserRegistryApiKey.cs`.
