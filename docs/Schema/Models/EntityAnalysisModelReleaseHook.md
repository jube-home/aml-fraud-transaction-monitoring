---
layout: default
title: EntityAnalysisModelReleaseHook
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelReleaseHook

The web hook called to release, or refuse, a payment held on a transaction of the model, whether the decision is made on a case or on the held payments of the model. Which hook handles a held transaction is chosen by the SourceField and SourceValue of the hook against the payload of the transaction. A change takes effect only once approved. The credential is never stored: CredentialVariable names an environment variable.

The EntityAnalysisModelReleaseHook table is in the Models area of the database schema and has 32 columns.

Dynamic SQL may not read the EntityAnalysisModelReleaseHook table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelReleaseHook columns

EntityAnalysisModelReleaseHook: columns 1 to 16 of 32.

```sql
CREATE TABLE "EntityAnalysisModelReleaseHook" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
COMMENT ON TABLE "EntityAnalysisModelReleaseHook" IS 'The web hook called to release, or refuse, a payment held on a transaction of the model, whether the decision is made on a case or on the held payments of the model. Which hook handles a held transaction is chosen by the SourceField and SourceValue of the hook against the payload of the transaction. A change takes effect only once approved. The credential is never stored: CredentialVariable names an environment variable.';
```

EntityAnalysisModelReleaseHook: columns 17 to 32 of 32.

```sql
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "Deleted" smallint;
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "DeletedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "DeletedUser" text;
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "Version" integer;
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "InheritedId" integer;
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "ImportId" integer;
-- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this release hook is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "EnableNotification" smallint;
-- 1 when a message is sent after a payment this hook handles is released or refused.
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "NotificationTypeId" smallint;
-- The channel of that message: 1 Email, 2 SMS.
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "NotificationDestination" text;
-- Where the message is sent: addresses or a telephone number, each of which may be a token such as [@Payload.Email@] that resolves to exactly one.
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "ReleaseNotificationSubject" text;
-- Subject of the email sent after a release.
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "ReleaseNotificationBody" text;
-- Body of the message sent after a release; blank to send nothing on release. The tokens [@Payload.FieldName@], [@Hold.Name@], [@Hold.Elevation@], [@Hold.EntryGuid@] and [@Decision.Action@] may be used.
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "RefuseNotificationSubject" text;
-- Subject of the email sent after a refusal.
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD COLUMN "RefuseNotificationBody" text;
-- Body of the message sent after a refusal; blank to send nothing on refusal. The same tokens as the release body may be used.
```

EntityAnalysisModelReleaseHook: constraints.

```sql
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD CONSTRAINT "PK_EntityAnalysisModelReleaseHook" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD CONSTRAINT "FK_EntityAnalysisModelReleaseHook_EntityAnalysisModelId" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
ALTER TABLE "EntityAnalysisModelReleaseHook" ADD CONSTRAINT "FK_EntityAnalysisModelReleaseHook_ImportId" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## EntityAnalysisModelReleaseHook indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelReleaseHook_EntityAnalysisModelId_Deleted" ON "EntityAnalysisModelReleaseHook" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelReleaseHook_Guid" ON "EntityAnalysisModelReleaseHook" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelReleaseHook_ImportId" ON "EntityAnalysisModelReleaseHook" USING btree ("ImportId");
```

## EntityAnalysisModelReleaseHook relationships

The EntityAnalysisModelReleaseHook table joins to these tables:

```text
"EntityAnalysisModelReleaseHook"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one, "EntityAnalysisModelReleaseHook" not readable by dynamic SQL)
"EntityAnalysisModelReleaseHook"."ImportId" = "Import"."Id" (declared, many to zero or one, "EntityAnalysisModelReleaseHook" not readable by dynamic SQL)
```

These tables join to the EntityAnalysisModelReleaseHook table:

```text
"EntityAnalysisModelReleaseHookVersion"."EntityAnalysisModelReleaseHookId" = "EntityAnalysisModelReleaseHook"."Id" (by name, many to zero or one, "EntityAnalysisModelReleaseHookVersion" not readable by dynamic SQL, "EntityAnalysisModelReleaseHook" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelReleaseHook table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelReleaseHook["EntityAnalysisModelReleaseHook (not readable by dynamic SQL)"] {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId FK
    }
    EntityAnalysisModelReleaseHookVersion["EntityAnalysisModelReleaseHookVersion (not readable by dynamic SQL)"] {
        int EntityAnalysisModelReleaseHookId
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelReleaseHook }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared, not readable by dynamic SQL"
    EntityAnalysisModelReleaseHook }o--o| Import : "ImportId = Id, declared, not readable by dynamic SQL"
    EntityAnalysisModelReleaseHookVersion }o..o| EntityAnalysisModelReleaseHook : "EntityAnalysisModelReleaseHookId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelReleaseHook", "EntityAnalysisModelReleaseHookVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelReleaseHook code

The EntityAnalysisModelReleaseHook table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelReleaseHook` in `Jube.Data/Poco/EntityAnalysisModelReleaseHook.cs`.
