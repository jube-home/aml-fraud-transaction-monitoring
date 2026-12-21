---
layout: default
title: CaseWorkflowDispatch
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowDispatch

The audit of every email, SMS and HTTP call a case workflow Form, Macro, Action or Status fired for a case: what was rendered and sent, to whom, what came back, and the SQL rows it was drawn from. Written whether the call was sent, failed or was refused before it left. Joins Case by CaseId and by CaseKey and CaseKeyValue.

The CaseWorkflowDispatch table is in the Case Workflows area of the database schema and has 20 columns.

Dynamic SQL may not read the CaseWorkflowDispatch table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseWorkflowDispatch columns

```sql
CREATE TABLE "CaseWorkflowDispatch" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "CaseId" integer,
    -- The case the call was fired for, matching Case.Id.
    "CaseKey" text,
    -- The key name of the case the call was fired for, as on Case.
    "CaseKeyValue" text,
    -- The key value of the case the call was fired for, as on Case.
    "SourceKindId" smallint,
    -- What fired the call: 1 Form, a form entry was completed; 2 Macro, a macro was run; 3 Action, a note was added with the action; 4 Status, the case moved to the status; 5 Release hook, a held payment was released or refused.
    "SourceId" integer,
    -- The id of the Form, Macro, Action or Status named by SourceKindId.
    "SourceName" text,
    -- Name of the Form, Macro, Action or Status that fired the call, as it was at the time.
    "ChannelId" smallint,
    -- How it was sent: 1 Email, 2 SMS, 3 HTTP POST, 4 HTTP GET.
    "ModeId" smallint,
    -- How it was drawn: 1 Payload, the earlier substitution from the case's stored payload; 2 SQL, rendered from the rows of the record's SQL.
    "Destination" text,
    -- The rendered recipients or, for HTTP, the rendered URL.
    "Subject" text,
    -- The rendered subject, for an email.
    "Body" text,
    -- The rendered message, or for an HTTP POST the JSON body sent.
    "OutcomeId" smallint,
    -- What happened: 1 Sent, the provider accepted it; 2 Failed, it was sent but failed, see Detail; 3 Refused, it was not sent because the rendered destination or endpoint was not allowed or the SQL failed, see Detail.
    "Detail" text,
    -- Why the call failed or was refused. Null when it was sent.
    "ResponseStatus" integer,
    -- The HTTP status the provider or endpoint answered with. Null when it did not answer.
    "CorrelationId" uuid,
    -- The correlation id sent with an HTTP call, so the call can be found at the other end.
    "Rows" jsonb,
    -- The rows the SQL returned at the moment of the call, as a JSON array of objects keyed by column name; null when it was drawn from the stored payload.
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    CONSTRAINT "PK_CaseWorkflowDispatch" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseWorkflowDispatch" IS 'The audit of every email, SMS and HTTP call a case workflow Form, Macro, Action or Status fired for a case: what was rendered and sent, to whom, what came back, and the SQL rows it was drawn from. Written whether the call was sent, failed or was refused before it left. Joins Case by CaseId and by CaseKey and CaseKeyValue.';
```

## CaseWorkflowDispatch indexes

```sql
CREATE INDEX "IX_CaseWorkflowDispatch_CaseId" ON "CaseWorkflowDispatch" USING btree ("CaseId");
CREATE INDEX "IX_CaseWorkflowDispatch_CaseKey_CaseKeyValue_CreatedDate" ON "CaseWorkflowDispatch" USING btree ("CaseKey", "CaseKeyValue", "CreatedDate" DESC);
CREATE INDEX "IX_CaseWorkflowDispatch_Key_Value_Id" ON "CaseWorkflowDispatch" USING btree ("CaseKey", "CaseKeyValue", "Id" DESC);
```

## CaseWorkflowDispatch relationships

The CaseWorkflowDispatch table joins to these tables:

```text
"CaseWorkflowDispatch"."CaseId" = "Case"."Id" (by name, many to zero or one, "CaseWorkflowDispatch" not readable by dynamic SQL)
```

The diagram of the CaseWorkflowDispatch table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseWorkflowDispatch["CaseWorkflowDispatch (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId
    }
    CaseWorkflowDispatch }o..o| Case : "CaseId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseWorkflowDispatch". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowDispatch code

The CaseWorkflowDispatch table is mapped by the class `Jube.Data.Poco.CaseWorkflowDispatch` in `Jube.Data/Poco/CaseWorkflowDispatch.cs`.
