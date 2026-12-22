---
layout: default
title: ProcessTaskEmail
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessTaskEmail

One row for each email the process task notifier has sent, or tried to send, to one person about one process user task. A row is written before the email is sent, so a restart can never send the same email twice: a task is told about at most once per person per kind. Used only when the ProcessTaskEmail setting is True. Holds no email text and no address.

The ProcessTaskEmail table is in the Process area of the database schema and has 7 columns.

Dynamic SQL may not read the ProcessTaskEmail table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessTaskEmail columns

```sql
CREATE TABLE "ProcessTaskEmail" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant of the task.
    "EngineTaskId" character varying(100) NOT NULL,
    -- The process engine's identifier of the user task the email was about.
    "RecipientUser" character varying(255) NOT NULL,
    -- The Jube user name the email was sent to.
    "KindId" smallint NOT NULL,
    -- Why the email was sent: 1 the task was created for the person or their role, 2 the task became overdue.
    "StatusId" smallint NOT NULL,
    -- What happened: 1 sent, 2 the mail server refused or failed and the email is not retried.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- When the notifier claimed the email, in UTC.
    CONSTRAINT "PK_ProcessTaskEmail" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ProcessTaskEmail" IS 'One row for each email the process task notifier has sent, or tried to send, to one person about one process user task. A row is written before the email is sent, so a restart can never send the same email twice: a task is told about at most once per person per kind. Used only when the ProcessTaskEmail setting is True. Holds no email text and no address.';
```

## ProcessTaskEmail indexes

```sql
CREATE INDEX "IX_ProcessTaskEmail_CreatedDate" ON "ProcessTaskEmail" USING btree ("CreatedDate");
CREATE UNIQUE INDEX "UX_ProcessTaskEmail_Tenant_Task_Recipient_Kind" ON "ProcessTaskEmail" USING btree ("TenantRegistryId", "EngineTaskId", "RecipientUser", "KindId");
```

## ProcessTaskEmail relationships

The ProcessTaskEmail table joins to these tables:

```text
"ProcessTaskEmail"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessTaskEmail" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ProcessTaskEmail table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ProcessTaskEmail["ProcessTaskEmail (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessTaskEmail }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessTaskEmail", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessTaskEmail code

The ProcessTaskEmail table is mapped by the class `Jube.Data.Poco.ProcessTaskEmail` in `Jube.Data/Poco/ProcessTaskEmail.cs`.
