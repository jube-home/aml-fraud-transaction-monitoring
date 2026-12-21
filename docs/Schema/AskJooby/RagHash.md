---
layout: default
title: RagHash
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RagHash

One row for each run of the RAG corpus sync job, which compares the corpus directory shipped with the application against AskJoobyRagChunk when a node with EnableRagCorpusSync switched on starts. A run that finds the directory digest already applied writes no row. A run that has work to do writes a row as it starts, updates its counters as it goes and finishes it as Applied or Failed, so the table is both the history of every sync and the record of which corpus the database holds: the corpus held is the latest Applied row. It has no connection to any tenant.

The RagHash table is in the Ask Jooby area of the database schema and has 23 columns.

Dynamic SQL may not read the RagHash table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## RagHash columns

```sql
CREATE TABLE "RagHash" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the run.
    "Guid" uuid NOT NULL,
    -- The public identity of the run.
    "HostName" character varying(450) NOT NULL,
    -- The name of the machine that ran the sync, as the operating system reports it.
    "Sha256" character varying(64) NOT NULL,
    -- The digest of the corpus directory the run applied or tried to apply, as 64 lower case hexadecimal characters. It is the SHA-256 of every corpus file in the directory taken in path order, each preceded by its path and length. A corpus file holds every chunk of one source file with its parent, lines, route, routing domain, source hash, text and vector, so the digest changes when a source changes, a chunk is added, removed or moved, or a chunk is newly embedded.
    "StatusId" smallint NOT NULL,
    -- Enumeration (RagCorpusSyncStatus): 1 Running, 2 Applied, the corpus with this digest is now what AskJoobyRagChunk holds, 3 Failed.
    "FailureId" smallint,
    -- Enumeration (RagCorpusSyncFailure), null unless the run failed or was cancelled: 1 Corpus missing, 2 A corpus file could not be read or does not match its path, 3 A corpus file went missing while the run read it, 4 A chunk in a corpus file is invalid or does not match its hash, 6 A chunk is in two corpus files, 7 The corpus is implausibly small against the table, 8 A different corpus was applied after this one so this node holds an older corpus, 9 The database refused a statement, 10 The run was cancelled or abandoned. Never database error text.
    "StartedDate" timestamp without time zone NOT NULL,
    -- UTC. When the run started.
    "UpdatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the run last wrote its progress counters.
    "CompletedDate" timestamp without time zone,
    -- UTC. When the run finished as Applied or Failed. Null while it is running or if it was abandoned.
    "FileCount" integer DEFAULT (0) NOT NULL,
    -- How many corpus files the corpus holds, one for each source file, which is how many the run has to read.
    "FilesRead" integer DEFAULT (0) NOT NULL,
    -- How many of those corpus files the run has read so far.
    "ChunkCount" integer DEFAULT (0) NOT NULL,
    -- How many chunks the corpus holds in all its corpus files.
    "PendingCount" integer DEFAULT (0) NOT NULL,
    -- How many chunks of the corpus are match targets that do not have a vector yet, which search finds by text only until a later corpus carries their vectors.
    "InsertPlannedCount" integer DEFAULT (0) NOT NULL,
    -- How many chunks the run found that AskJoobyRagChunk lacked, held only as logically deleted, or held without the vector the corpus now has, and so has to insert or revive.
    "UpdatePlannedCount" integer DEFAULT (0) NOT NULL,
    -- How many chunks the run found that the table holds with a different parent, source file, lines, route, routing domain or source hash, and so has to update.
    "RemovePlannedCount" integer DEFAULT (0) NOT NULL,
    -- How many live chunks of the table are in no corpus file, and so have to be logically deleted.
    "InsertedCount" integer DEFAULT (0) NOT NULL,
    -- How many chunks the run has inserted, revived or given the vector the corpus now has so far.
    "UpdatedCount" integer DEFAULT (0) NOT NULL,
    -- How many chunks the run has given new metadata so far.
    "RemovedCount" integer DEFAULT (0) NOT NULL,
    -- How many chunks the run has logically deleted so far, clearing their vectors.
    "UnchangedCount" integer DEFAULT (0) NOT NULL,
    -- How many chunks of the corpus the table already held exactly, which the run did not write.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so a run is never removed physically by the application.
    "DeletedDate" timestamp without time zone,
    -- UTC. When the row was logically deleted.
    "DeletedUser" character varying(255),
    -- The user or process that logically deleted the row.
    CONSTRAINT "PK_RagHash" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "RagHash" IS 'One row for each run of the RAG corpus sync job, which compares the corpus directory shipped with the application against AskJoobyRagChunk when a node with EnableRagCorpusSync switched on starts. A run that finds the directory digest already applied writes no row. A run that has work to do writes a row as it starts, updates its counters as it goes and finishes it as Applied or Failed, so the table is both the history of every sync and the record of which corpus the database holds: the corpus held is the latest Applied row. It has no connection to any tenant.';
```

## RagHash indexes

```sql
CREATE UNIQUE INDEX "IX_RagHash_Guid" ON "RagHash" USING btree ("Guid");
```

## RagHash relationships

These tables join to the RagHash table:

```text
"AskJoobyRagChunk"."RagHashId" = "RagHash"."Id" (declared, many to zero or one, "RagHash" not readable by dynamic SQL)
```

The diagram of the RagHash table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyRagChunk {
        int RagHashId FK
    }
    RagHash["RagHash (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyRagChunk }o--o| RagHash : "RagHashId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RagHash". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## RagHash code

The RagHash table is mapped by the class `Jube.Data.Poco.RagHash` in `Jube.Data/Poco/RagHash.cs`.
