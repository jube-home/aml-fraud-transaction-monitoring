---
layout: default
title: UserLogin
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# UserLogin

One login attempt, successful or not, with the addresses and user agent it came from and why it failed.

The UserLogin table is in the Security and Tenancy area of the database schema and has 10 columns.

Dynamic SQL may not read the UserLogin table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## UserLogin columns

```sql
CREATE TABLE "UserLogin" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedUser" text,
    "FailureTypeId" integer,
    "RemoteIp" text,
    "LocalIp" text,
    "UserAgent" text,
    "CreatedDate" timestamp without time zone,
    "Failed" smallint,
    "AuthenticationTypeId" integer,
    "FailureMessage" character varying(2048),
    CONSTRAINT "PK_UserLogin" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "UserLogin" IS 'One login attempt, successful or not, with the addresses and user agent it came from and why it failed.';
```

## UserLogin indexes

```sql
CREATE INDEX "IX_UserLogin_CreatedDate" ON "UserLogin" USING btree ("CreatedDate");
CREATE INDEX "IX_UserLogin_CreatedUser" ON "UserLogin" USING btree ("CreatedUser");
CREATE INDEX "IX_UserLogin_CreatedUser_Trgm" ON "UserLogin" USING gin ((lower("CreatedUser")) gin_trgm_ops);
CREATE INDEX "IX_UserLogin_FailureMessage_Trgm" ON "UserLogin" USING gin ((lower("FailureMessage")) gin_trgm_ops);
CREATE INDEX "IX_UserLogin_RemoteIp_Trgm" ON "UserLogin" USING gin ((lower("RemoteIp")) gin_trgm_ops);
CREATE INDEX "IX_UserLogin_UserAgent_Trgm" ON "UserLogin" USING gin ((lower("UserAgent")) gin_trgm_ops);
```

## UserLogin relationships

The UserLogin table has no declared, mapped or by name relationships.

## UserLogin code

The UserLogin table is mapped by the class `Jube.Data.Poco.UserLogin` in `Jube.Data/Poco/UserLogin.cs`.
