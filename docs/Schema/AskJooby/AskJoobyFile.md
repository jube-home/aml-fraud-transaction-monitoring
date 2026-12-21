---
layout: default
title: AskJoobyFile
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyFile

Files attached to a conversation or produced by it, with the bytes in Object.

The AskJoobyFile table is in the Ask Jooby area of the database schema and has 15 columns.

Dynamic SQL may read the AskJoobyFile table.

## AskJoobyFile columns

```sql
CREATE TABLE "AskJoobyFile" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyConversationId" integer,
    "Object" bytea,
    "Name" character varying(255),
    "ContentType" character varying(255),
    "Extension" character varying(32),
    "Size" bigint,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    "DeletedDate" timestamp without time zone,
    "DeletedUser" character varying(255),
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "AskJoobyMessageId" integer,
    "KindId" smallint,
    -- What the file is: 1 uploaded by a person, 2 text extracted from an uploaded PDF, 3 an image lifted from an uploaded PDF, 4 produced by Jooby for download. Null on a row with no recorded kind, which is an uploaded text file or a produced file.
    "ParentAskJoobyFileId" integer,
    -- For text or an image lifted from an uploaded PDF, the Id of that PDF in this table. Null for every file a person uploaded or Jooby produced. A file with a parent is never listed or downloaded on its own and is deleted with its parent.
    CONSTRAINT "PK_AskJoobyFile" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyFile_AskJoobyConversationId_AskJoobyConversation_Id" FOREIGN KEY ("AskJoobyConversationId") REFERENCES "AskJoobyConversation" ("Id")
);
COMMENT ON TABLE "AskJoobyFile" IS 'Files attached to a conversation or produced by it, with the bytes in Object.';
```

## AskJoobyFile indexes

```sql
CREATE INDEX "IX_AskJoobyFile_AskJoobyConversationId" ON "AskJoobyFile" USING btree ("AskJoobyConversationId");
CREATE INDEX "IX_AskJoobyFile_AskJoobyMessageId" ON "AskJoobyFile" USING btree ("AskJoobyMessageId");
CREATE INDEX "IX_AskJoobyFile_ParentAskJoobyFileId" ON "AskJoobyFile" USING btree ("ParentAskJoobyFileId");
```

## AskJoobyFile relationships

The AskJoobyFile table joins to these tables:

```text
"AskJoobyFile"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyFile"."AskJoobyMessageId" = "AskJoobyMessage"."Id" (by name, many to zero or one)
```

The diagram of the AskJoobyFile table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyConversation {
        int Id PK
    }
    AskJoobyFile {
        int Id PK
        int AskJoobyConversationId FK
        int AskJoobyMessageId
    }
    AskJoobyMessage {
        int Id PK
    }
    AskJoobyFile }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyFile }o..o| AskJoobyMessage : "AskJoobyMessageId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## AskJoobyFile code

The AskJoobyFile table is mapped by the class `Jube.Data.Poco.AskJoobyFile` in `Jube.Data/Poco/AskJoobyFile.cs`.
