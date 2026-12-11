---
layout: default
title: RAG Corpus Troubleshooting
nav_order: 8
parent: RAG Corpus
grand_parent: Ask Jooby
---

# Troubleshooting the RAG Corpus

Each entry gives what you see, the cause and what to do. The codes and categories are listed together on the [Reference](../Reference/index.html) page.

## At build time

### `JUBERAG001`: chunks have no vector yet

*You see:* `Jube.Rag : warning JUBERAG001: n chunks that are searched by meaning have no vector yet...`, or, in a release image build, `error JUBERAG001` and a failed build.

*Cause:* some match targets are pending (state 2). This is normal after any change that adds a chunk, until the next embedding ceremony has been run and committed.

*Do:* on a developer machine nothing: the chunks are found by their text. Before a release, run the embedding ceremony (`-p:RagEmbed=true`, see [Operating the corpus](../Operating/index.html)), commit the directory, and build again. Do not set `RagStrictVectors` to `false` to get a release through: the image would then ship chunks that are found by their text only.

### `JUBERAG003`: the embedding stopped

*You see:* `Jube.Rag : error JUBERAG003: Embedding stopped because the engine answered <category>; n chunks are still pending.` in a build with `-p:RagEmbed=true`, or `Embedding is refused in check mode and under CI=true`, or `Embedding was cancelled`.

*Causes and what to do:* **NotConfigured**: no key is set in the shell; export `AskJoobyEmbeddingApiKey`, or `AskJoobyApiKey` which it inherits. **Unauthorized**: the key is refused; correct it. **RateLimited**, **ServerError**, **Unreachable**, **Timeout**, **EngineFailing**: a whole slice obtained nothing after the client's own retries; wait and build again with the switch. **ClientError** or a response category: the engine refused the request or answered in a form the client does not accept (for a model that is not available at that endpoint, check `AskJoobyEmbeddingModel`). In every case, what was obtained before the stop is already in the corpus, and the next run sends only what is pending. Under `CI=true` or with `-p:RagCheck=true` the switch is refused: embed on a developer machine.

### `JUBERAG002`: the corpus is not current

*You see:* `Jube.Rag : warning JUBERAG002` in a `CI=true` or check-only build, or an error when `RagStrictCurrent` is on; or `RagCorpusStalenessTests` fails with "build Jube.App, or run it with --rag-corpus".

*Cause:* a source file, a doc or a schema page changed since the corpus was written, and the corpus was not rebuilt and committed.

*Do:* build `Jube.App` (or run `--rag-corpus <repository root>`) without `CI=true`, and commit the changed folders of `Jube.App/Rag/Corpus`. If it fails again straight after, another session or tool is changing files (generated docs, for example); rebuild once the tree is quiet.

### `JUBERAG000`: the corpus could not be written

*You see:* `error JUBERAG000: The RAG corpus could not be written: ...`.

*Cause:* an input or output failure (permission, disk full, a file in use) or a corpus file that cannot be decoded.

*Do:* read the message for the path. Fix the permission or space and build again; the generator repairs what is damaged. If it names a file that does not decode, delete that one file by its path and build again: the generator rewrites it, and it keeps the vector only if the file was intact (so first check that the file is not the only copy of a vector, see [The corpus directory](../Directory/index.html)).

### The build says nothing and the corpus did not change

*Cause:* the target's stamp is newer than its inputs, or the skip switch is set (`-p:RagCorpus=false`), or `docs` was not found next to the project.

*Do:* delete `Jube.App/obj/rag.corpus.stamp`, or run the command by hand.

### Rider did not run the target after a change to a doc only

The targets are tied to the build of `Jube.App` and not to the editor. When a change is made only to a markdown or YAML file, the build may be skipped by Rider's incremental up-to-date check. That behaviour was not tested in Rider. Run `dotnet build Jube.App/Jube.App.csproj`, or `dotnet Jube.App.dll --rag-corpus <repository root>`, or delete the stamp.

### `JUBESCHEMA001`: the schema pages are not current

*You see:* `Jube.Schema : warning JUBESCHEMA001: n schema pages are not what the migrations and mapped classes constitute (...)`, or `SchemaPagesStalenessTests` fails.

*Cause:* a migration or a mapped class changed without the pages being regenerated, or a page was edited by hand.

*Do:* build without `CI=true` (or run `--schema-constitute`), commit the pages. Never edit a page under `docs/Schema` by hand.

### `JUBESCHEMA000`: the schema pages could not be written

*Cause:* a file could not be written, or a page exists under `docs/Schema` without the front matter line `generated: schema-constitution`, so it is taken for a hand-written page, or the description could not be rendered.

*Do:* read the message. For a hand-written page, move or rename it, or restore the front matter line if it was lost.

### The DO block rule test fails after a new migration

*You see:* `RealDoBlockTests` (`NoDoBlockIsLeftUnevaluableOrUnexcluded`, or the pinned counts) fails, with the version, name and position of a block.

*Cause:* a new `DO` block whose shape the interpreter does not know, or one that changed the totals.

*Do:* see [Constituting the schema](../Schema/index.html), "When the rule test fails after a new migration".

### The schema guard fails

*You see:* `SchemaConstitutionConventionTests` reports a difference with an unexplained cause.

*Cause:* what the migrations constitute and what a migrated database holds disagree. That is a bug in the fold or in a migration, or a database that was migrated before a change and not migrated again.

*Do:* migrate a fresh database from the tree and run again. If it still differs, the fault is in the fold or the migration; never widen the guard. The four known stale items of `EnvironmentSetting` are tolerated on a local database and not in CI.

### The POCO equality test fails

*You see:* `PocoSchemaEqualityTests.ThePocoDerivedDescriptionEqualsTheMigrationDerivedDescriptionOnEveryFacet` fails. Each item names the table, the column, constraint or index, the facet (for example column type, nullability, default, comment, constraint, index), what the migrations say and what the class says.

*Cause:* a migration added or changed a column, comment, index, constraint, default or identity and the class in `Jube.Data/Poco` was not changed to say the same, or a class was changed without a migration.

*Do:* write the attribute shown under the item on the class, by hand; nothing generates it, and the text is exactly what the other classes carry. The comment text must match the migration's `COMMENT ON` byte for byte. If the migration is wrong, fix the migration, never the test. A column the platform never writes through the entity is mapped with `[Column(SkipOnInsert = true, SkipOnUpdate = true, Order = n)]` and `[IgnoreMember]`. After a deliberate change that moves the statements linq2db writes, recapture the snapshots (see [Constituting the Schema](../Schema/index.html)) and review the diff.

### The POCO association test fails

*You see:* `NoAssociationNamesAColumnOrATableTheMigrationsDoNotCreate` lists an association whose key columns or target table do not exist.

*Do:* point the `[Association]` at the real key, or remove it. If the property only carries preserved data, keep the property and its `[Key(n)]` and drop the attribute.

### A corpus path is over the limit

A source path of more than 150 characters is shortened by the build, so a corpus path inside the repository never exceeds 214 characters. Nothing enforces a shorter absolute path: a checkout in a very deep folder on Windows can still exceed the operating system's own limit of 260 characters. Check the repository out near the root of the drive, or enable long paths.

### The image build fails strict

*You see:* the Docker build fails at `dotnet build` with `JUBERAG001`, `JUBERAG002` or `JUBESCHEMA001` as an error.

*Cause:* the release arguments are on and the committed corpus has pending vectors, or is not current for the sources, or the schema pages are not current.

*Do:* fix it in the working tree as above and commit, then build the image again. Build with the strict arguments off for a developer image.

## At run time

### The task refuses the corpus

The `RagHash` row is Failed with a `FailureId`, and the log says `FAILED: the sync stopped and wrote nothing further: <category>.` What to do for each of the ten categories is in the table on [The start-up task](../SyncTask/index.html). In short: a missing, unreadable or inconsistent directory is repaired by building (`--rag-corpus`); `ImplausiblySmall` and `Superseded` are about the checkout being older or smaller than the table, and are overridden only on purpose with `RagCorpusSyncForce`; `DatabaseFailure` is read from the SQLSTATE in the log.

### A `RagHash` row stays in state Running

*Cause:* the node was killed, or the task is stuck in a platform hold wait, or it is still working. Look at `UpdatedDate`: it moves every few seconds while the task works.

*Do:* if the date is old and no node is running the task, start the node again. The next start-up that has work to do marks the old row Failed (Cancelled) and starts a new run. A start-up that finds the corpus already in step does not touch it.

### Search returns the loading sentence for ever

*Cause:* the latest `RagHash` row that is Running or Applied is not an Applied row. Either no node with both switches on has run the task, or a run is Running.

*Do:* read the latest rows with the query on [The start-up task](../SyncTask/index.html). If there is no row, check that `EnableAskJooby` and `EnableRagCorpusSync` are `True` on one node and that the node has been up for 15 seconds. The sentence is cached for 30 seconds on each node.

### The corpus is loaded and search by meaning finds nothing

*Cause:* the vectors of the question and of the corpus come from different models, or the question's engine is not configured on the node that serves Ask Jooby. Nothing checks the model of a vector (see [Operating the corpus](../Operating/index.html)).

*Do:* check the `AskJoobyEmbedding*` settings of the node that answers questions are those the corpus was embedded with.
