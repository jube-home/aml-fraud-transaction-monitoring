---
layout: default
title: RAG Corpus Build Steps
nav_order: 1
parent: RAG Corpus
grand_parent: Ask Jooby
---

# RAG Corpus Build Steps

Building `Jube.App` runs two steps that write files into the repository: the first constitutes the database schema pages
under `docs/Schema`, and the second runs the source tree, the documentation (including those pages) and the cluster
material into the corpus directory `Jube.App/Rag/Corpus`. They follow the same convention as the generated wire decoders
described on the [Vue Protocols](../../../Developers/VueProtocols/index.html) page: a command of `Jube.App` does the
work, a target of `Jube.App/Jube.App.csproj` runs it after the build when its inputs have changed, it writes only what
differs and deletes what is stale, the output is committed with the change that caused it, and a test fails when the
committed output is stale.

## The targets and their order

All the targets are in `Jube.App/Jube.App.csproj`. Each is skipped during a design time build (the evaluation an IDE
performs), so opening the solution in an IDE starts none of them.

| Target                 | Runs after | Depends on                         | Inputs                                                                                                                                                                     | Output (stamp)                        | Skip switch                 |
|------------------------|------------|------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|---------------------------------------|-----------------------------|
| `GenerateWireDecoders` | `Build`    |                                    | `Jube.App.dll`, `Jube.Dto.dll`                                                                                                                                             | `obj/wire.generated.stamp`            | `-p:WireGenerate=false`     |
| `InstallVue`           |            |                                    | `Vue/package-lock.json`                                                                                                                                                    | `Vue/node_modules/.package-lock.json` | `-p:SkipClientBuild=true`   |
| `BuildVue`             | `Build`    | `GenerateWireDecoders;InstallVue`  | the Vue input files and the wire stamp                                                                                                                                     | `wwwroot/index.html`                  | `-p:SkipClientBuild=true`   |
| `ConstituteSchema`     | `Build`    | `CollectSchemaInput`               | `docs/Schema/**/*.md`, `Jube.Data.dll`, `Jube.Schema.dll`, the project file                                                                                                | `obj/schema.constitution.stamp`       | `-p:SchemaConstitute=false` |
| `BuildRagCorpus`       | `Build`    | `ConstituteSchema;CollectRagInput` | every `.cs`, `.md`, `.markdown`, `.yml`, `.yaml` file of the repository outside the excluded folders and everything under `Jube.Cluster`, `Jube.Rag.dll`, the project file | `obj/rag.corpus.stamp`                | `-p:RagCorpus=false`        |

`BuildRagCorpus` depends on `ConstituteSchema`, so when both have work to do the schema pages are written first and the
chunker reads the pages just written. Both are conditional on the repository containing a `docs` folder, which is why a
project built outside the repository (a published package) does not run them. In the container image the `Dockerfile`
lets `docs/` into the build stage, so both run there too; see [Operating the corpus](../Operating/index.html).

A target that finds its stamp newer than all its inputs does nothing and starts no process. To run one again when
nothing has changed, delete its stamp from `Jube.App/obj`.

## Step 1: constitute the schema

The command is `dotnet Jube.App.dll --schema-constitute <repository root>`, handled by
`Jube.App/Schema/SchemaConstitutionGeneration.cs`. It infers the schema from the mapped classes of `Jube.Data/Poco`
alone, which state it exactly, and writes `docs/Schema`. It runs no migration and reads no database, and the only
assembly it reads for the schema is `Jube.Data.dll`, so a change to a migration alone never needs it to run (a migration
changed without the matching class fails `PocoSchemaEqualityTests`, which is the signal). How it does this is the
subject of [Constituting the schema](../Schema/index.html).

| To                                          | Do                                                                  |
|---------------------------------------------|---------------------------------------------------------------------|
| Regenerate by hand                          | `dotnet Jube.App.dll --schema-constitute <repository root>`         |
| Check without writing                       | `dotnet Jube.App.dll --schema-check <repository root>`              |
| Skip the step in a build                    | `-p:SchemaConstitute=false`                                         |
| Check instead of write in a build           | `-p:SchemaCheck=true`                                               |
| Fail a build when the pages are not current | `-p:SchemaStrictCurrent=true`, or `--strict-current` on the command |

A sample of the console output of a run that finds the pages current, from a local build (every line carries the time of
day):

```text
Schema constitution starting.
  Repository root: /home/.../aml-fraud-transaction-monitoring
  Inputs:          the mapped classes in Jube.Data/Poco; no migration is run and no database is read
Timings (ms): read 889, join 88, render 429.
Constituted 392 relations into 409 pages; 0 have no mapped class.
Schema pages: 409 pages, 2.0 MB: wrote 0, left 409 unchanged, deleted 0 pages of tables that no longer exist; total time 00:00:01.
RESULT: the schema pages are current.
```

The figures are from a local machine: reading the schema from the classes takes under a second (the attributes of 392
classes are read by reflection and the expressions in indexes and checks are parsed), the join with the mapped classes
and the rendering take well under a second between them, and the whole step takes about a second. Before the pages were
inferred from the classes this step recorded and folded the 576 migrations and took about 25 seconds; that path remains
only in tests, as the proof that the classes equal the migrations.

When the pages differ, a local build writes them and ends with
`RESULT: the schema pages were regenerated; commit them with the change that caused it.` With `CI=true`, or
`-p:SchemaCheck=true`, it writes nothing and, when pages are stale, prints
`Jube.Schema : warning JUBESCHEMA001: n schema pages are not what the mapped classes constitute (...)`, which
`-p:SchemaStrictCurrent=true` turns into an error. A file that cannot be written, or a page that already exists under
`docs/Schema` without the front matter line `generated: schema-constitution` (a hand-written page, which the command
refuses to overwrite), ends the run with
`Jube.Schema : error JUBESCHEMA000: The schema pages could not be written: ...`.

## Step 2: create the chunks

The command is `dotnet Jube.App.dll --rag-corpus <repository root>`, handled by `Jube.App/Rag/RagGeneration.cs`. The
target also passes `--exclude-dir` with the vendored folders named by the property `RagExcludedDirectories`, the only
place that list is kept. What is read and how it is chunked is the subject
of [Creating the chunks](../Chunks/index.html), and what is written of [The corpus directory](../Directory/index.html).

| To                                                                  | Do                                                               |
|---------------------------------------------------------------------|------------------------------------------------------------------|
| Regenerate by hand                                                  | `dotnet Jube.App.dll --rag-corpus <repository root>`             |
| Check without writing                                               | `dotnet Jube.App.dll --rag-check <repository root>`              |
| Skip the step in a build                                            | `-p:RagCorpus=false`                                             |
| Check instead of write in a build                                   | `-p:RagCheck=true`                                               |
| Fail a build when the corpus is not current for the sources         | `-p:RagStrictCurrent=true`, or `--strict-current` on the command |
| Fail a build while any vector is pending, as a release does         | `-p:RagStrictVectors=true`, or `--strict-vectors` on the command |
| Embed every pending chunk into the corpus, on a developer's machine | `-p:RagEmbed=true`, or `--embed` on the command (see below)      |
| Run it again although nothing changed                               | delete `Jube.App/obj/rag.corpus.stamp`                           |

Without `-p:RagEmbed=true` the step never embeds, never reads the embedding settings or any key and never makes a
network call. It keeps every vector already in the directory and writes a chunk that has none with the embedding state 2
(pending).

A sample of a local build after one test file changed, so that one corpus file was rewritten (the notes from the
chunker, of which at most five are printed, are left out):

```text
RAG corpus generation starting.
  Repository root:  /home/.../aml-fraud-transaction-monitoring
  Corpus directory: /home/.../aml-fraud-transaction-monitoring/Jube.App/Rag/Corpus
  Embedding:        off; build with -p:RagEmbed=true to embed the pending chunks
Scanned 15154 source files and chunked them into 215386 chunks (7 duplicates dropped, 10095 continuation parts) in 19.0 s.
Read the directory: 15154 corpus files, 15154 files in all, in 0.1 s.
Compared with the directory in 4.1 s: 55590 chunks kept their vectors, 0 took a vector from another file, 120037 need a vector, 1 corpus files to write.
Directory settled in 0.3 s: 1 corpus files written, 0 deleted, 0 directories of the per-chunk layout converted and removed.
RAG corpus in .../Jube.App/Rag/Corpus: 15154 sources, 215386 chunks (55590 with vectors, 120037 pending): wrote 1 corpus files, deleted 0.
Timings (ms): snapshot 91, plan 4050, write 307, chunk 18993.
Summary: 55590 vectors kept, 0 carried from another file, 120037 pending; 1 corpus files written, 0 deleted; corpus 518.0 MB in 15154 files holding 215386 chunks; directory digest eb1bcfb2d9b241f46e0247c55361d375b3a2437f8ae4944ede35cd9f99bb20ca; total time 00:00:23.
Jube.Rag : warning JUBERAG001: 120037 chunks that are searched by meaning have no vector yet. They are searchable by text until the corpus is embedded: build Jube.App with -p:RagEmbed=true and commit Jube.App/Rag/Corpus.
RESULT: the corpus is current; 120037 chunks have no vector yet and are found by their text until the corpus is embedded: build with -p:RagEmbed=true and commit Jube.App/Rag/Corpus.
```

(That is a sample of the output, with the long paths shortened to `...`; the counts move with every change to the tree.)
The step took 23 seconds on a machine that was loaded, most of it the scan and chunking of the 15,000 source files. The
plan step reads every corpus file of a source being built, and a build of a tree that has not changed writes nothing.

### Embedding: `-p:RagEmbed=true`

The corpus is embedded here and nowhere else: the platform's start-up task only loads what the corpus holds. Embedding
is a local ceremony, run by a developer before the corpus is committed:

```text
export AskJoobyEmbeddingApiKey=...            # in the shell only, never in a file of the repository
dotnet build Jube.App/Jube.App.csproj -p:RagEmbed=true
git add -A Jube.App/Rag/Corpus
```

* **The engine** is the one the platform embeds a question with, resolved by `AskJoobyEmbeddingEngineResolver` from the
  environment of the shell: `AskJoobyEmbeddingApiEndpoint` (default `https://openrouter.ai/api/v1`),
  `AskJoobyEmbeddingModel` (default `baai/bge-m3`) and `AskJoobyEmbeddingApiKey`, each falling back to the chat settings
  `AskJoobyApiEndpoint` and `AskJoobyApiKey` when blank. The corpus and the questions are therefore embedded by the same
  model. The key is never printed or written.
* **What is sent.** First the step writes the corpus as usual. Then every chunk in state 2 is sent, in slices of 512,
  through `RagEmbeddingClient`: up to 64 chunks a request and 8 requests in flight, each text cut to 16,000 characters,
  with the client's own retries (a rate limit up to 5 times, a server error up to 4, a transport failure up to 3,
  exponential delays of 2 to 60 seconds, a `Retry-After` of up to 120 seconds honoured).
* **Where it goes.** As each request returns, its vectors are written into the corpus files of their sources at half
  precision and the rows' state becomes 1 (`RagCorpusEmbedder`, through `RagCorpusWriteBack`). A vector of the wrong
  length or with a value that is not a finite number is never written.
* **Resuming.** Ctrl-C, a failure or a stop loses at most the requests in flight: everything answered is already in the
  corpus, and running the build again with the switch sends only what is still pending.
* **Stopping.** The step stops at once when the engine is not configured or refuses the key, and when a slice of 512
  obtains nothing: `error JUBERAG003` with the engine's category, and the build fails. Chunks the engine declines one by
  one (an empty text, for example) stay pending and are reported as `JUBERAG001`, a warning, or an error with
  `-p:RagStrictVectors=true`.
* **Refused under `CI=true` and with `-p:RagCheck=true`**, with `JUBERAG003`: a continuous integration build never
  embeds.
* **The output** adds a progress line after every slice,
  `embedded n of m (p%), r per second, elapsed ..., remaining about ...; k requests.`, then `Embedding summary: ...`
  with the new directory digest, and
  `RESULT: the corpus is current and every chunk searched by meaning has a vector. Commit Jube.App/Rag/Corpus.`
* **Time and cost.** The time is set by the engine's rate limit and may be hours for the whole corpus; the cost is the
  engine's price for the text sent. Only chunks without a vector are ever sent.

After the run, commit `Jube.App/Rag/Corpus` on its own (see [Operating the corpus](../Operating/index.html)).

### Warnings

Two conditions are kept apart, because pending vectors are normal until the corpus has been embedded and committed,
while a corpus that is not current for the sources is always a defect.

| Code         | Meaning                                                                                                                                                  | Local build                         | `CI=true` | Strict switch             |
|--------------|----------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------|-----------|---------------------------|
| `JUBERAG001` | n chunks that are searched by meaning have no vector yet                                                                                                 | warning                             | warning   | `RagStrictVectors`: error |
| `JUBERAG003` | the embedding stopped (engine not configured, key refused, or a slice that obtained nothing), was cancelled, or was asked for under `CI=true` or a check | error                               | error     |                           |
| `JUBERAG002` | the committed corpus is not what the tree chunks to: a corpus file differs from what its source renders, is missing, or has no source                    | cannot occur, the build rewrites it | warning   | `RagStrictCurrent`: error |
| `JUBERAG000` | the corpus could not be written (an input or output error, or a corpus file that cannot be decoded)                                                      | error                               | error     |                           |

The messages are written as `Jube.Rag : warning JUBERAG001: ...`, the form MSBuild reads, so they appear in the build
output and in the IDE.

## What `CI=true` does

With the environment variable `CI` equal to `true`, both steps only check. The targets run `--schema-check` and
`--rag-check`, and each command checks even when it is asked to generate. Nothing is written, so a continuous
integration build never changes the checkout; a stale schema page or corpus is reported as `JUBESCHEMA001` or
`JUBERAG002`, which the strict switches make errors. The unit test project does the same check from the other side:
`SchemaPagesStalenessTests` and `RagCorpusStalenessTests` fail when the committed files differ from what the tree
renders.

## What a docs-only change does

Editing a markdown file under `docs/` changes an input of `BuildRagCorpus` and nothing else: the schema step, whose
inputs are the `docs/Schema` pages and the mapping assemblies, does not run, and neither does the wire or Vue step. In
Rider the target runs as part of the solution build in the same way; that it also runs when the only change is to a file
outside any project has not been tested in Rider.

## Running the steps by hand

```text
cd Jube.App/bin/Debug/net10.0
dotnet Jube.App.dll --schema-check <repository root>
dotnet Jube.App.dll --rag-check <repository root>
dotnet Jube.App.dll --schema-constitute <repository root>
dotnet Jube.App.dll --rag-corpus <repository root>
dotnet Jube.App.dll --rag-corpus <repository root> --embed
```

The two corpus commands above leave the vendored libraries in: the target adds
`--exclude-dir "Accord.Core,Accord.Genetic,Accord.MachineLearning,Accord.Math,Accord.Math.Core,Accord.Neuro,Accord.Statistics"`
(the value of `RagExcludedDirectories` with commas), and a run by hand without it chunks those folders too and reports
`1068 source files differ` against a corpus that is current. Add the option to a run by hand.

The exit code is 0 on success, 1 on an error or on a strict warning, and 2 when the repository root argument is missing
or is not a directory.
