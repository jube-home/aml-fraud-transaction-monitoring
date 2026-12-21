---
layout: default
title: UserNotification
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# UserNotification

An in-app notification for one user. Persisted by the platform (for example when a case breaches a service level) and read by the notification bell. A user only ever reads their own rows.

The UserNotification table is in the Security and Tenancy area of the database schema and has 14 columns.

Dynamic SQL may not read the UserNotification table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## UserNotification columns

```sql
CREATE TABLE "UserNotification" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The identifier the client uses; the database id never leaves the server.
    "TenantRegistryId" integer NOT NULL,
    "RecipientUser" text NOT NULL,
    -- The user name the notification is for, matching UserRegistry.Name and Case.LockedUser.
    "KindId" smallint NOT NULL,
    -- Enumeration (NotificationKind) of what happened: 1 Case service level breached, 2 Sanction rescreen hits, 3 Case digest, 4 Model drift, 5 Entity risk review due, 6 Case report awaiting approval, 7 Case report decided, 8 Case report feedback, 9 Process task waiting, 10 Decision settled, 11 Process task overdue, 12 Case taken over, 13 Sanction exemption awaiting approval, 14 Model governance reviews overdue.
    "PriorityId" smallint NOT NULL,
    -- Enumeration (NotificationPriority): 1 Low, 2 Normal, 3 High.
    "CaseId" integer,
    -- The case the notification is about, when it is about one. Rows for a case the recipient can no longer see are not returned.
    "ArgumentsJson" jsonb,
    -- Structured facts the client renders into text, for example the service level dimension. The server stores no prose.
    "ActorUser" text,
    -- The user who caused the notification, null when the platform did.
    "DedupeKey" text NOT NULL,
    -- Makes publishing idempotent: only one unresolved, undismissed row per recipient and key exists.
    "CreatedDate" timestamp without time zone NOT NULL,
    "ReadDate" timestamp without time zone,
    -- When the recipient opened the notification. Null while unread.
    "ResolvedDate" timestamp without time zone,
    -- When the notification stopped being relevant. Resolved rows drop out of the active list.
    "DismissedDate" timestamp without time zone,
    -- When the recipient cleared the notification.
    CONSTRAINT "PK_UserNotification" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "UserNotification" IS 'An in-app notification for one user. Persisted by the platform (for example when a case breaches a service level) and read by the notification bell. A user only ever reads their own rows.';
```

## UserNotification indexes

```sql
CREATE INDEX "IX_UserNotification_CreatedDate" ON "UserNotification" USING btree ("CreatedDate") WHERE "ResolvedDate" IS NOT NULL OR "DismissedDate" IS NOT NULL;
CREATE UNIQUE INDEX "IX_UserNotification_Dedupe" ON "UserNotification" USING btree ("TenantRegistryId", "RecipientUser", "DedupeKey") WHERE "ResolvedDate" IS NULL AND "DismissedDate" IS NULL;
CREATE UNIQUE INDEX "IX_UserNotification_Guid" ON "UserNotification" USING btree ("Guid");
CREATE INDEX "IX_UserNotification_Recipient" ON "UserNotification" USING btree ("TenantRegistryId", "RecipientUser", "ResolvedDate", "DismissedDate");
```

## UserNotification relationships

The UserNotification table joins to these tables:

```text
"UserNotification"."CaseId" = "Case"."Id" (by name, many to zero or one, "UserNotification" not readable by dynamic SQL)
"UserNotification"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "UserNotification" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the UserNotification table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    UserNotification["UserNotification (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        int CaseId
    }
    UserNotification }o..o| Case : "CaseId = Id, by name, not readable by dynamic SQL"
    UserNotification }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry", "UserNotification". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## UserNotification code

The UserNotification table is mapped by the class `Jube.Data.Poco.UserNotification` in `Jube.Data/Poco/UserNotification.cs`.
