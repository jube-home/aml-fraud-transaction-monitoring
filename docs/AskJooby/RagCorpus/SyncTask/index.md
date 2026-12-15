---
layout: default
title: RAG Corpus Start-up Task
nav_order: 5
parent: RAG Corpus
grand_parent: Ask Jooby
---

# The Start-up Task

The corpus directory is what the build writes and what the image carries. A task inside the platform, the **RAG corpus
sync**, puts it in the database, in the table `AskJoobyRagChunk` that Ask Jooby searches. It loads the corpus exactly as
it is, vectors included, and never calls an embedding engine: vectors are added to the corpus at build time, on a
developer's machine, with `-p:RagEmbed=true` (see [The build steps](../BuildSteps/index.html)
and [Operating the corpus](../Operating/index.html)). It exists so that nothing has to be loaded while the platform
starts: a new installation starts at once with an empty table and the task fills it in the background.

The code is `Jube.Service/Query/RagCorpusSync` (`RagCorpusSyncJob`, `RagCorpusSyncRun`), hosted by
`Jube.Service/Query/RagCorpusSync/RagCorpusSyncJobs.cs`; the file reading is in `Jube.Rag` (`Reading`).

## When it runs

| Condition                                                                        | Effect                                                                                                                                                                            |
|----------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EnableRagCorpusSync` is `True` (the default) **and** `EnableAskJooby` is `True` | The task runs, once, about 15 seconds after the node starts (`RagCorpusSyncJobs.StartDelay`), and ends when it has finished.                                                      |
| `EnableAskJooby` is not `True`                                                   | Nothing happens beyond one log line, `RagCorpusSyncJobs: the corpus sync was skipped because Ask Jooby is off.` It takes no lock, reads no directory and writes no `RagHash` row. |
| `EnableRagCorpusSync` is not `True`                                              | Nothing happens at all.                                                                                                                                                           |
| A platform hold is on (`PlatformHold`)                                           | The task waits for the hold to be released before it starts, and, in the middle of a run, between batches.                                                                        |

The task has no polling loop, no interval and no wake signal: a restart of the node is what makes the next check. In a
cluster, set `EnableRagCorpusSync` to `True` for the jobs node and `False` for the web and engine nodes, which is how
`Jube.Cluster/docker-compose.yml` and `Jube.Helm/values.yaml` ship it; in the single node compose file it is left at its
default. If two nodes with `EnableRagCorpusSync` `True` start together, the one that takes the session advisory lock
`7304031` (the constant `RagCorpusSyncJob.AdvisoryLockKey`) syncs, and the other writes
`another node holds the RAG corpus sync lock, so this node leaves the sync to it.` and ends.

The task is registered as a background job of the platform named `RagCorpusSyncJobs:Sync`, which is how the First
Responder checks and the job counters see it: a run that finds the corpus in step, or loses the lock, counts as a
skipped run; a run that did work counts the chunks it inserted, updated and removed as its items; a run that fails
counts as a failed run; and a run still going after two hours is flagged as long running.

## Settings

Every setting is read from the environment of the node and is listed, with the same defaults, on
the [Environment Variables](../../../Concepts/EnvironmentVariables/index.html) page. The test
`EnvironmentVariablesDocumentationTests` fails when that page and the code disagree.

| Setting                              | Default | Meaning and when to change it                                                                                                                                                                          |
|--------------------------------------|---------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EnableRagCorpusSync`                | `True`  | Switch. Off on every node but the one that should sync.                                                                                                                                                |
| `EnableAskJooby`                     | `False` | The task also needs Ask Jooby on.                                                                                                                                                                      |
| `RagCorpusDirectory`                 | empty   | The corpus folder. Empty finds `Rag/Corpus` beside the application (the image) and failing that `Jube.App/Rag/Corpus` in each folder above the application (a checkout). Set it to use another folder. |
| `RagCorpusSyncBatchSize`             | `500`   | Chunks written, updated or removed in one statement.                                                                                                                                                   |
| `RagCorpusSyncPauseMilliseconds`     | `100`   | Pause between two batches, to leave room for the rest of the platform.                                                                                                                                 |
| `RagCorpusSyncCommandTimeoutSeconds` | `120`   | Seconds one batch statement may run before the run is recorded as failed.                                                                                                                              |
| `RagCorpusSyncMinimumRowRatio`       | `0.5`   | The share of the table's live chunks that the corpus must hold. A smaller corpus is refused as implausible.                                                                                            |
| `RagCorpusSyncForce`                 | `False` | Go ahead although the corpus is implausibly small or older than one already applied. For a deliberate rollback.                                                                                        |
| `RagCorpusSyncProgressSeconds`       | `5`     | Seconds between the progress lines and between updates of the progress counters of the `RagHash` row.                                                                                                  |

## A run, step by step

1. **Gates.** The two switches above; then the task waits out the start delay and any platform hold.
2. **The lock.** It takes the advisory lock `7304031` on its own connection. If another node holds it, the run ends
   (outcome LockNotAcquired).
3. **The digest.** It computes the [digest of the directory](../Directory/index.html) and reads the latest `RagHash` row
   whose state is Applied.
4. **In step?** The corpus is **in step** when the latest Applied row has the same digest as the directory. The task
   then writes
   `the corpus digest ... is the corpus already applied by <host>, so there is nothing to do (31 ms to digest the directory).`,
   writes no row and ends. A corpus that gained vectors at build time has a new digest, so the next start loads them.
5. **A new run.** Otherwise it marks any row left in state Running by a node that was killed as Failed with the failure
   category Cancelled, and inserts a new `RagHash` row in state Running with the host name, the digest and the start
   time. It writes the START line, which names the host, the corpus folder and the first 12 characters of the digest.
6. **Guards.** Unless `RagCorpusSyncForce` is `True`, it refuses a corpus that is **superseded**, whose digest was
   already applied before a different one (the checkout is older than the database: category Superseded), and, once it
   has read the table, one that is **implausibly small**, with fewer chunks than `RagCorpusSyncMinimumRowRatio` times
   the table's live rows (a truncated checkout would look like this: category ImplausiblySmall).
7. **Read.** It reads every corpus file, and checks the whole directory before it writes anything: every file decodes
   and is the file of the source path it names, every row's text hashes to its hash, a row holds a vector of 1,024
   finite half precision numbers exactly when its state says it is embedded, and no chunk is in two files. If anything
   is wrong nothing is written and the run is recorded as failed with the reason.
8. **Compare.** It reads the table's hashes, and works out the differences. A chunk is to be **inserted** when the table
   has no row for it, has it only as logically deleted, or has it without the vector that the corpus now holds. It is to
   be **updated** when the table has the same text but a different parent, source file, lines, route, routing domain or
   source hash. It is **unchanged** otherwise. A live row whose hash is in no corpus file is to be **removed**.
9. **Insert, update, remove**, always in this order, in batches of 500, with the pause between batches. A chunk that
   returns after it was removed is revived by the same statement, and a chunk the table holds without a vector gets the
   one the corpus has. An update never touches a vector. A chunk the table holds exactly as the corpus has it is not
   written at all, so the vector index of the table is not disturbed. Every row the run inserts, updates or removes is
   stamped with the run's `RagHash` id in `RagHashId`. A removal is a **logical delete**: the row is kept with
   `Deleted` = 1, a delete date and user, and its vector cleared, because the application's database role may not delete
   rows; every read of the table ignores deleted rows. Removals come last on purpose: an interrupted run may leave the
   table with a little more than the corpus and never with a little less. The counters of the row are written after
   every batch.
10. **Applied.** The row's state becomes Applied, with the completion time. The task writes
    `COMPLETE: the corpus is applied after 4.9 seconds and every chunk has a vector.` or, when the corpus holds chunks
    without a vector,
    `COMPLETE: the corpus is applied after ... seconds; n chunks have no vector in the corpus and are found by their text until the corpus is embedded at build time.`

If the node stops half way, the row is left in state Running and is never counted as applied. The next start-up that has
work to do marks it Failed (Cancelled), starts a new run, finds that the batches already done are no longer differences,
and finishes what is left. A start-up that finds the corpus in step does not tidy a stale Running row; it stays until a
run with work replaces it.

### Failure categories

A run that fails is recorded with one category (`RagCorpusSyncFailure`), never the text of a database or engine error. A
database failure is reported in the log by SQLSTATE code only.

| Category         | Id | Cause                                                                                                                 | What to do                                                                     |
|------------------|----|-----------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------|
| CorpusMissing    | 1  | The folder does not exist                                                                                             | Check `RagCorpusDirectory` and where the image or checkout puts the folder     |
| FileUnreadable   | 2  | A corpus file cannot be read or decoded, is of another format version, or is not the file of the source path it names | Rebuild with `--rag-corpus`; look for a truncated or edited file               |
| FileMissing      | 3  | A corpus file went missing while the run read it                                                                      | Rebuild; check the checkout is complete and nothing else is writing the folder |
| ChunkInvalid     | 4  | A row's text does not hash to its hash, or its vector is of the wrong length, not finite, or disagrees with its state | Rebuild; do not edit corpus files                                              |
| DuplicateHash    | 6  | A chunk is in two corpus files                                                                                        | Rebuild, which keeps one                                                       |
| ImplausiblySmall | 7  | The corpus is under the minimum ratio of the table                                                                    | Check the checkout; set `RagCorpusSyncForce` only for a deliberate rollback    |
| Superseded       | 8  | A different corpus was applied after this one                                                                         | Update the checkout; `RagCorpusSyncForce` only for a deliberate rollback       |
| DatabaseFailure  | 9  | The database refused a statement                                                                                      | Read the SQLSTATE in the log; the next start-up resumes                        |

## The `RagHash` table

One row for each run that had work to do. A start that finds the corpus in step writes no row. The table's columns are
described by their database comments, which are also what Ask Jooby reads; the schema page
is [RagHash](../../../Schema/AskJooby/RagHash.html).

| Column                                                           | Meaning                                                                                                             |
|------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------|
| `Id`, `Guid`                                                     | Identity of the run                                                                                                 |
| `HostName`                                                       | `Environment.MachineName` of the node that ran it                                                                   |
| `Sha256`                                                         | The directory digest the run applied or tried to apply                                                              |
| `StatusId`                                                       | 1 Running, 2 Applied, 3 Failed                                                                                      |
| `FailureId`                                                      | The failure category above, null unless the run failed                                                              |
| `StartedDate`, `UpdatedDate`, `CompletedDate`                    | UTC. `UpdatedDate` moves on every progress write; `CompletedDate` is null while running or if the run was abandoned |
| `FileCount`, `FilesRead`                                         | Corpus files, one for each source, and read so far                                                                  |
| `ChunkCount`, `PendingCount`                                     | Chunks in the corpus, and chunks searched by meaning that the corpus holds no vector for                            |
| `InsertPlannedCount`, `UpdatePlannedCount`, `RemovePlannedCount` | What the comparison found                                                                                           |
| `InsertedCount`, `UpdatedCount`, `RemovedCount`                  | What the run has done                                                                                               |
| `UnchangedCount`                                                 | Chunks the table already held exactly                                                                               |
| `Deleted`, `DeletedDate`, `DeletedUser`                          | Logical deletion of the row itself                                                                                  |

### Reading a run

```sql
-- the latest runs, newest first
SELECT "Id", "HostName", "StatusId", "FailureId", "StartedDate", "CompletedDate",
       "InsertedCount", "UpdatedCount", "RemovedCount", "PendingCount"
FROM "RagHash" WHERE "Deleted" = 0 ORDER BY "Id" DESC LIMIT 10;

-- which run last wrote each chunk, and from which version of its source
SELECT "SourceFile", "SourceHash", "RagHashId", count(*)
FROM "AskJoobyRagChunk" WHERE "Deleted" = 0 GROUP BY 1, 2, 3 ORDER BY 1 LIMIT 20;

-- how many live chunks have a vector
SELECT count(*) AS live, count("Embedding") AS with_vector
FROM "AskJoobyRagChunk" WHERE "Deleted" = 0;
```

A healthy run is a row in state 2 whose `InsertedCount` equals `InsertPlannedCount`, `UpdatedCount` equals
`UpdatePlannedCount` and `RemovedCount` equals `RemovePlannedCount`. `PendingCount` above 0 means the corpus that was
loaded is not fully embedded: embed it at build time and commit it. A row in state 1 whose `UpdatedDate` is minutes old
is a run that is stuck or abandoned. A row in state 3 has its `FailureId`.

## The log output

The task does not write to the console. The `RagHash` row is the record of its progress, and the same progress is
written to the log at INFO level as lines starting `RagCorpusSyncJob:`. The text of the lines is shown here, each with a
UTC date and time and `RAG corpus sync:` in front, with the long folder shortened.

A first run on an empty table, with a small corpus of 43 chunks, all of them embedded:

```text
2026-11-27 21:42:15 RAG corpus sync: START host jube-jobs; corpus directory .../Jube.App/Rag/Corpus; digest 0c3d5ecfecc2.
2026-11-27 21:42:15 RAG corpus sync: read 3 corpus files and 43 chunks (0 without a vector in the corpus) in 0.0 s.
2026-11-27 21:42:15 RAG corpus sync: compared with 0 rows in 0.0 s: 43 to insert, 0 to update, 0 to remove, 0 unchanged.
2026-11-27 21:42:15 RAG corpus sync: inserted 43 chunks in 0.2 s.
2026-11-27 21:42:15 RAG corpus sync: updated 0 chunks in 0.0 s.
2026-11-27 21:42:15 RAG corpus sync: removed 0 chunks in 0.0 s; the load is complete.
2026-11-27 21:42:15 RAG corpus sync: Finished; 3 of 3 corpus files read; 43 of 43 chunks inserted, 0 of 0 updated, 0 of 0 removed; 0 chunks of 43 without a vector in the corpus.
2026-11-27 21:42:15 RAG corpus sync: COMPLETE: the corpus is applied after 0.4 seconds and every chunk has a vector.
```

How to read it:

* `START` names the host, the folder and the first 12 characters of the digest.
* `read`, `compared`, `inserted`, `updated`, `removed` are the phases, each with its time. The `compared` line is the
  plan: `n to insert, n to update, n to remove, n unchanged`.
* A progress line repeats every `RagCorpusSyncProgressSeconds` during a long phase, with the same counters as the
  `Finished` line.
* `Finished` is the closing counters line.
* The last line is `COMPLETE`, or `FAILED` with the category.

The second start-up, with the directory unchanged:

```text
2026-11-27 21:44:03 RAG corpus sync: the corpus digest 0c3d5ecfecc2 is the corpus already applied by jube-jobs, so there is nothing to do (31 ms to digest the directory).
```

A start-up after one source file changed (one section edited and one added, so the build rewrote that source's corpus
file with 4 new chunks) makes 4 inserts, the updates of the chunks of that source that moved to other lines or took its
new source hash, and the removals of the chunks that are gone; the rest are unchanged.

## How long it takes

On an empty table every chunk is an insert, and the load is a matter of seconds to a few minutes, of which the pause of
`RagCorpusSyncPauseMilliseconds` between batches of `RagCorpusSyncBatchSize` is a share. The task never waits on an
engine.
