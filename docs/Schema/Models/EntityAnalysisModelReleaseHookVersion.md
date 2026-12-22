---
layout: default
title: EntityAnalysisModelReleaseHookVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelReleaseHookVersion

The earlier state of an EntityAnalysisModelReleaseHook recorded each time it is changed; the live row is in EntityAnalysisModelReleaseHook.

The EntityAnalysisModelReleaseHookVersion table is in the Models area of the database schema and has 33 columns.

Dynamic SQL may not read the EntityAnalysisModelReleaseHookVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelReleaseHookVersion columns

EntityAnalysisModelReleaseHookVersion: columns 1 to 17 of 33.

```sql
CREATE TABLE "EntityAnalysisModelReleaseHookVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelReleaseHookId" integer,
    -- The row this earlier state belongs to, matching EntityAnalysisModelReleaseHook.Id.
    "Guid" uuid,
    "EntityAnalysisModelId" integer,
    -- The model the release hook belongs to, matching EntityAnalysisModel.Id.
    "Name" text,
    "Active" smallint,
    "Locked" smallint,
    "SourceField" text,
    -- Optional name of a payload field of the held transaction. The hook handles a transaction when the field equals SourceValue, ignoring case; when blank the hook handles every transaction no more specific hook handles.
    "SourceValue" text,
    -- The value the payload field named by SourceField must equal for the hook to handle the transaction.
    "ReleaseUrl" text,
    -- The URL called to release the payment. The scheme, host and port are written out literally; tokens such as [@Payload.PaymentId@], [@Hold.Name@], [@Hold.Elevation@] and [@Hold.EntryGuid@] are allowed only in the path and query. A response of exactly 200 means released.
    "RefuseUrl" text,
    -- Optional URL called to refuse the payment, with the same rules as ReleaseUrl. When blank a refusal is recorded without calling anything.
    "HttpEndpointTypeId" smallint,
    -- The HTTP method used for the call: 1 POST, 2 GET.
    "HeaderName" text,
    -- Optional name of the request header that carries the credential. Set together with CredentialVariable.
    "CredentialVariable" text,
    -- Optional name of the environment variable, which must start with JUBE_HOOK_T followed by the number of the tenant and an underscore, whose value is sent in the header named by HeaderName. The credential itself is never stored in the database.
    "Body" text,
    -- Optional body template for a POST, in which the tokens of the URL and [@Decision.Action@], [@Decision.Reason@] and [@Decision.User@] may be used; each value is escaped for JSON. When blank a fixed JSON body is sent.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text
);
COMMENT ON TABLE "EntityAnalysisModelReleaseHookVersion" IS 'The earlier state of an EntityAnalysisModelReleaseHook recorded each time it is changed; the live row is in EntityAnalysisModelReleaseHook.';
```

EntityAnalysisModelReleaseHookVersion: columns 18 to 33 of 33.

```sql
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "Deleted" smallint;
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "DeletedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "DeletedUser" text;
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "Version" integer;
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "InheritedId" integer;
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "ImportId" integer;
-- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this release hook is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "EnableNotification" smallint;
-- 1 when a message is sent after a payment this hook handles is released or refused.
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "NotificationTypeId" smallint;
-- The channel of that message: 1 Email, 2 SMS.
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "NotificationDestination" text;
-- Where the message is sent: addresses or a telephone number, each of which may be a token such as [@Payload.Email@] that resolves to exactly one.
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "ReleaseNotificationSubject" text;
-- Subject of the email sent after a release.
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "ReleaseNotificationBody" text;
-- Body of the message sent after a release; blank to send nothing on release. The tokens [@Payload.FieldName@], [@Hold.Name@], [@Hold.Elevation@], [@Hold.EntryGuid@] and [@Decision.Action@] may be used.
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "RefuseNotificationSubject" text;
-- Subject of the email sent after a refusal.
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD COLUMN "RefuseNotificationBody" text;
-- Body of the message sent after a refusal; blank to send nothing on refusal. The same tokens as the release body may be used.
```

EntityAnalysisModelReleaseHookVersion: constraints.

```sql
ALTER TABLE "EntityAnalysisModelReleaseHookVersion" ADD CONSTRAINT "PK_EntityAnalysisModelReleaseHookVersion" PRIMARY KEY ("Id");
```

## EntityAnalysisModelReleaseHookVersion indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelReleaseHookVersion_ParentId" ON "EntityAnalysisModelReleaseHookVersion" USING btree ("EntityAnalysisModelReleaseHookId");
```

## EntityAnalysisModelReleaseHookVersion relationships

The EntityAnalysisModelReleaseHookVersion table joins to these tables:

```text
"EntityAnalysisModelReleaseHookVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "EntityAnalysisModelReleaseHookVersion" not readable by dynamic SQL)
"EntityAnalysisModelReleaseHookVersion"."EntityAnalysisModelReleaseHookId" = "EntityAnalysisModelReleaseHook"."Id" (by name, many to zero or one, "EntityAnalysisModelReleaseHookVersion" not readable by dynamic SQL, "EntityAnalysisModelReleaseHook" not readable by dynamic SQL)
"EntityAnalysisModelReleaseHookVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "EntityAnalysisModelReleaseHookVersion" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelReleaseHookVersion table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelReleaseHook["EntityAnalysisModelReleaseHook (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityAnalysisModelReleaseHookVersion["EntityAnalysisModelReleaseHookVersion (not readable by dynamic SQL)"] {
        int Id PK
        int EntityAnalysisModelReleaseHookId
        int EntityAnalysisModelId
        int ImportId
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelReleaseHookVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    EntityAnalysisModelReleaseHookVersion }o..o| EntityAnalysisModelReleaseHook : "EntityAnalysisModelReleaseHookId = Id, by name, not readable by dynamic SQL"
    EntityAnalysisModelReleaseHookVersion }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelReleaseHook", "EntityAnalysisModelReleaseHookVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelReleaseHookVersion code

The EntityAnalysisModelReleaseHookVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelReleaseHookVersion` in `Jube.Data/Poco/EntityAnalysisModelReleaseHookVersion.cs`.
