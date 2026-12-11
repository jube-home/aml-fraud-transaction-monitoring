---
layout: default
title: CaseNote
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseNote

Notes added to a case by a user, optionally carrying the action taken and the priority set at the time. ActionId and PriorityId are references to the workflow's own configured rows, not fixed enumerations.

The CaseNote table is in the Cases area of the database schema and has 19 columns.

Dynamic SQL may read the CaseNote table.

## CaseNote columns

```sql
CREATE TABLE "CaseNote" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Note" text,
    "ActionId" integer,
    -- Foreign key to CaseWorkflowAction.Id, not an enumeration. Actions are rows each tenant configures against a case workflow, so the meaning of a given integer differs between workflows and between tenants. Join to CaseWorkflowAction for the name.
    "PriorityId" smallint,
    -- Foreign key to CaseWorkflowPriority.Id, not an enumeration. Priorities are rows each tenant configures against a case workflow, so the meaning of a given integer differs between workflows and between tenants. Join to CaseWorkflowPriority for the name.
    "CreatedDate" timestamp without time zone,
    "CaseKey" text,
    "CreatedUser" text,
    "CaseKeyValue" text,
    "CaseId" integer,
    "SourceId" integer DEFAULT (1) NOT NULL,
    -- Who wrote the note. 1 User (a person, through the Decide note or an upload), 2 System (written by Jube itself, for example the note created for each migrated document), 3 AskJooby (the hourly narrative or a research question). Only the server sets 2 and 3, never a caller.
    "KindId" integer DEFAULT (1) NOT NULL,
    -- What the note is. 1 Note (a person's note, which may carry files; the chat agent also writes these, flagged AskJooby), 2 Narrative (the AskJooby case narrative, one row per version), 4 Document (carries uploaded files). Research is its own record, CaseResearch.
    "IsFinding" boolean DEFAULT (false) NOT NULL,
    -- True when the author marked their own note as a finding, which later feeds report narratives as an analyst-verified fact.
    "Version" integer DEFAULT (1) NOT NULL,
    -- Revision number within a Case for a Narrative note, starting at 1. Always 1 for any other kind. Unique per Case among Narrative notes.
    "SupersedesNoteId" integer,
    -- The Id of the earlier Narrative note this revision replaces, forming the revision chain. Null for the first version and for every other kind.
    "FactsHash" character varying(64),
    -- SHA-256 of the case facts (activations, journal transactions, notes other than those written by AskJooby, and status) a Narrative note was written from. A new Narrative is written only when the current hash differs from this one.
    "AskJoobyConversationId" integer,
    -- The recorded AskJooby run a Narrative note was generated from, so the run can be audited and later linked from chat history. Null for every other note.
    "FixedUser" text,
    -- The person who approved and fixed this Narrative version. Null when the version is not fixed and for every other kind of note. A fixed Narrative is stepped over by the narrative job before any new version is considered, and is the Narrative the regulatory report uses.
    "FixedDate" timestamp without time zone,
    -- When this Narrative version was fixed, in UTC. Null when the version is not fixed. At most one version of a case is fixed at a time, enforced by a partial unique index on CaseId.
    "PromptAdditionsHash" character varying(16),
    -- For a case narrative written by Ask Jooby, the short fingerprint of the Narrative scoped prompt additions that were appended to its prompt. Null when there were none, and for every note that is not a generated narrative.
    CONSTRAINT "PK_CaseNote" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseNote_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id")
);
COMMENT ON TABLE "CaseNote" IS 'Notes added to a case by a user, optionally carrying the action taken and the priority set at the time. ActionId and PriorityId are references to the workflow''s own configured rows, not fixed enumerations.';
```

## CaseNote indexes

```sql
CREATE INDEX "IX_CaseNote_AskJoobyConversationId" ON "CaseNote" USING btree ("AskJoobyConversationId") WHERE "AskJoobyConversationId" IS NOT NULL;
CREATE UNIQUE INDEX "IX_CaseNote_CaseId_Fixed" ON "CaseNote" USING btree ("CaseId") WHERE "FixedDate" IS NOT NULL;
CREATE INDEX "IX_CaseNote_CaseId_Id" ON "CaseNote" USING btree ("CaseId", "Id");
CREATE INDEX "IX_CaseNote_CaseKey_CaseKeyValue" ON "CaseNote" USING btree ("CaseKey", "CaseKeyValue");
CREATE INDEX "IX_CaseNote_CaseKey_CaseKeyValue_KindId" ON "CaseNote" USING btree ("CaseKey", "CaseKeyValue", "KindId");
CREATE UNIQUE INDEX "UX_CaseNote_Narrative_CaseId_Version" ON "CaseNote" USING btree ("CaseId", "Version") WHERE "KindId" = 2;
```

## CaseNote relationships

The CaseNote table joins to these tables:

```text
"CaseNote"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one)
"CaseNote"."CaseId" = "Case"."Id" (declared, many to zero or one)
```

These tables join to the CaseNote table:

```text
"CaseFile"."CaseNoteId" = "CaseNote"."Id" (declared, many to zero or one)
```

The diagram of the CaseNote table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyConversation {
        int Id PK
    }
    Case {
        int Id PK
    }
    CaseFile {
        int CaseNoteId FK
    }
    CaseNote {
        int Id PK
        int CaseId FK
        int AskJoobyConversationId
    }
    CaseFile }o--o| CaseNote : "CaseNoteId = Id, declared"
    CaseNote }o..o| AskJoobyConversation : "AskJoobyConversationId = Id, by name"
    CaseNote }o--o| Case : "CaseId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseNote code

The CaseNote table is mapped by the class `Jube.Data.Poco.CaseNote` in `Jube.Data/Poco/CaseNote.cs`.
