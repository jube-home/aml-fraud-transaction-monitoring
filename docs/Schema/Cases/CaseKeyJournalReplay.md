---
layout: default
title: CaseKeyJournalReplay
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseKeyJournalReplay

A saved view of the case journal on a case: the window, the extra keys, the filter on the Archive, the lens and the map options. Only these settings are stored, never the transactions, and the view is read from the Archive again whenever it is opened. Named replay because the map was the first view that was saved.

The CaseKeyJournalReplay table is in the Cases area of the database schema and has 17 columns.

Dynamic SQL may not read the CaseKeyJournalReplay table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseKeyJournalReplay columns

```sql
CREATE TABLE "CaseKeyJournalReplay" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the saved replay.
    "Guid" uuid NOT NULL,
    -- Stable identifier of the saved replay used by the API and agents.
    "CaseId" integer NOT NULL,
    -- The Case the replay was saved on; replays are removed with the case.
    "Name" text NOT NULL,
    -- The name the analyst gave the replay, such as "Card used in two countries".
    "Days" integer NOT NULL,
    -- How many days back from now the replay looks: 7, 30, 90 or 365.
    "MergeJson" text,
    -- The other keys drawn as trails of their own, as a JSON array of objects with a key and a value. Null when there are none.
    "FilterJson" text,
    -- The filter on the Archive saved with the replay, as a JSON object of an AND or OR condition and rules, each rule a field of the model, an operator and a value, or a nested group. Null when the replay has no filter.
    "CreatedUser" text NOT NULL,
    -- The user who saved the replay.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- When the replay was saved (UTC).
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 1 once the replay has been deleted and is no longer offered.
    "DeletedUser" text,
    -- The user who deleted the replay.
    "DeletedDate" timestamp without time zone,
    -- When the replay was deleted (UTC).
    "LimitKmh" double precision,
    -- The speed in kilometres an hour above which a leg between two consecutive transactions is counted as impossible. Null means the default of 900.
    "MinimumKilometres" double precision,
    -- The shortest leg in kilometres that can be counted as impossible, so that a short hop is never flagged however fast. Null means the default of 50.
    "ImpossibleOnly" smallint DEFAULT (0) NOT NULL,
    -- 1 when the replay shows only the legs that could not have been travelled, with the transactions at either end of them, so that the movement worth a look is not lost among ordinary journeys. 0 shows every transaction.
    "ShowAll" smallint DEFAULT (0) NOT NULL,
    -- 1 when the map draws every transaction of the view with the ones the filter matches picked out, 0 when it draws only the matching ones.
    "Lens" text,
    -- The journal lens the view was on, payload, rules, features, models or sanctions. Null means payload.
    CONSTRAINT "PK_CaseKeyJournalReplay" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseKeyJournalReplay_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id") ON DELETE CASCADE
);
COMMENT ON TABLE "CaseKeyJournalReplay" IS 'A saved view of the case journal on a case: the window, the extra keys, the filter on the Archive, the lens and the map options. Only these settings are stored, never the transactions, and the view is read from the Archive again whenever it is opened. Named replay because the map was the first view that was saved.';
```

## CaseKeyJournalReplay indexes

```sql
CREATE INDEX "IX_CaseKeyJournalReplay_CaseId" ON "CaseKeyJournalReplay" USING btree ("CaseId");
CREATE UNIQUE INDEX "IX_CaseKeyJournalReplay_Guid" ON "CaseKeyJournalReplay" USING btree ("Guid");
```

## CaseKeyJournalReplay relationships

The CaseKeyJournalReplay table joins to these tables:

```text
"CaseKeyJournalReplay"."CaseId" = "Case"."Id" (declared, many to one, "CaseKeyJournalReplay" not readable by dynamic SQL)
```

The diagram of the CaseKeyJournalReplay table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseKeyJournalReplay["CaseKeyJournalReplay (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId FK
    }
    CaseKeyJournalReplay }o--|| Case : "CaseId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseKeyJournalReplay". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseKeyJournalReplay code

The CaseKeyJournalReplay table is mapped by the class `Jube.Data.Poco.CaseKeyJournalReplay` in `Jube.Data/Poco/CaseKeyJournalReplay.cs`.
