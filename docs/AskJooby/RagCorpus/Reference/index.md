---
layout: default
title: RAG Corpus Reference
nav_order: 9
parent: RAG Corpus
grand_parent: Ask Jooby
---

# RAG Corpus Reference

## Environment variables

All are read by the platform at run time through `DynamicEnvironment`, and are described, with their defaults, on
the [Environment Variables](../../../Concepts/EnvironmentVariables/index.html) page. The first column lists them in the
order of the run.

| Variable                             | Default                                                                                | Used by                                                                               |
|--------------------------------------|----------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------|
| `EnableAskJooby`                     | `False`                                                                                | Has no effect on the task                                                             |
| `EnableRagCorpusSync`                | `True`                                                                                 | The task runs only when it is `True`                                                  |
| `RagCorpusDirectory`                 | empty (finds `Rag/Corpus` beside the application, then `Jube.App/Rag/Corpus` above it) | The corpus folder                                                                     |
| `RagCorpusSyncBatchSize`             | `500`                                                                                  | Chunks in one write statement                                                         |
| `RagCorpusSyncPauseMilliseconds`     | `100`                                                                                  | Pause between batches                                                                 |
| `RagCorpusSyncCommandTimeoutSeconds` | `120`                                                                                  | Statement timeout                                                                     |
| `RagCorpusSyncMinimumRowRatio`       | `0.5`                                                                                  | The plausibility guard                                                                |
| `RagCorpusSyncForce`                 | `False`                                                                                | Overrides the plausibility and superseded guards                                      |
| `RagCorpusSyncProgressSeconds`       | `5`                                                                                    | Progress lines and counter updates                                                    |
| `AskJoobyEmbeddingApiEndpoint`       | `https://openrouter.ai/api/v1`                                                         | The engine of `-p:RagEmbed=true` and of question embedding; `/embeddings` is appended |
| `AskJoobyEmbeddingModel`             | `baai/bge-m3`                                                                          | The model sent in the request                                                         |
| `AskJoobyEmbeddingApiKey`            | none                                                                                   | The bearer key, read from the shell of the build                                      |
| `CI`                                 | none                                                                                   | `true` makes both build steps check only                                              |

## Compose variables

| Variable                                    | Default                                                                  | Passed to                                                           |
|---------------------------------------------|--------------------------------------------------------------------------|---------------------------------------------------------------------|
| `DockerComposeEnableRagCorpusSync`          | `True`                                                                   | `EnableRagCorpusSync` of the `jube` service of `docker-compose.yml` |
| `DockerComposeAskJoobyEmbeddingApiEndpoint` | `https://openrouter.ai/api/v1`                                           | `AskJoobyEmbeddingApiEndpoint`                                      |
| `DockerComposeAskJoobyEmbeddingModel`       | `baai/bge-m3`                                                            | `AskJoobyEmbeddingModel`                                            |
| `DockerComposeAskJoobyEmbeddingApiKey`      | empty, which the platform treats as not set and so inherits the chat key | `AskJoobyEmbeddingApiKey`                                           |

In the cluster files, `EnableRagCorpusSync` is a fixed `True` on `jube-jobs` and `False` on `jube-api` and `jube-ui`
(and `env.jobs`, `env.api`, `env.ui` in `Jube.Helm/values.yaml`).

## MSBuild properties

| Property                 | Default                              | Effect                                                                                                 |
|--------------------------|--------------------------------------|--------------------------------------------------------------------------------------------------------|
| `SchemaConstitute`       | on                                   | `false` skips step 1                                                                                   |
| `SchemaCheck`            | off                                  | `true` checks instead of writing; also set by `CI=true`                                                |
| `SchemaStrictCurrent`    | off                                  | `true` makes `JUBESCHEMA001` an error                                                                  |
| `RagCorpus`              | on                                   | `false` skips step 2                                                                                   |
| `RagCheck`               | off                                  | `true` checks instead of writing; also set by `CI=true`                                                |
| `RagStrictCurrent`       | off                                  | `true` makes `JUBERAG002` an error                                                                     |
| `RagStrictVectors`       | off                                  | `true` makes `JUBERAG001` an error                                                                     |
| `RagEmbed`               | off                                  | `true` embeds every pending chunk into the corpus after step 2; refused under `CI=true` and `RagCheck` |
| `RagExcludedDirectories` | the seven `Accord.*` library folders | Folders the chunker does not enter; passed as `--exclude-dir`                                          |
| `WireGenerate`           | on                                   | `false` skips the wire decoders                                                                        |
| `SkipClientBuild`        | off                                  | `true` skips the Vue build and its install                                                             |
| `DocsShots`              | off                                  | `true` renders the documentation screenshots after the Vue build                                       |

The Docker build arguments are `RagStrictCurrent` and `RagStrictVectors`; the first also turns on `RagCheck`,
`SchemaCheck` and `SchemaStrictCurrent`.

## Forms of the values

Environment settings, compose variables and Docker run values are `True` and `False` (the platform compares them without
regard to case, as it does for `EnableAskJooby`), and a variable that is present but empty is treated as not set. The
MSBuild properties and the Docker build arguments keep the lower case `true` and `false` of the neighbouring Vue and
wire switches in `Jube.App.csproj`. The command line modes take no values.

## Command line modes of `Jube.App`

| Command                                                                                   | Effect                                                                     |
|-------------------------------------------------------------------------------------------|----------------------------------------------------------------------------|
| `--schema-constitute <root> [--strict-current]`                                           | Write `docs/Schema`                                                        |
| `--schema-check <root> [--strict-current]`                                                | Report whether `docs/Schema` is current                                    |
| `--rag-corpus <root> [--strict-current] [--strict-vectors] [--exclude-dir a,b] [--embed]` | Write `Jube.App/Rag/Corpus`; with `--embed`, then embed its pending chunks |
| `--rag-check <root> [--strict-current] [--strict-vectors] [--exclude-dir a,b]`            | Report whether it is current                                               |
| `--wire-generate <dir>`                                                                   | Write the wire decoders (not part of this section)                         |

Exit codes: 0 success, 1 error or strict warning, 2 a missing or invalid root argument.

## Warnings and failure codes

| Code                                      | Raised by                        | Meaning                                                                                                                           |
|-------------------------------------------|----------------------------------|-----------------------------------------------------------------------------------------------------------------------------------|
| `JUBESCHEMA000`                           | schema step                      | The schema pages could not be written                                                                                             |
| `JUBESCHEMA001`                           | schema step                      | The schema pages are not current                                                                                                  |
| `JUBERAG000`                              | corpus step                      | The corpus could not be written                                                                                                   |
| `JUBERAG001`                              | corpus step                      | Chunks without a vector                                                                                                           |
| `JUBERAG002`                              | corpus step                      | The corpus is not current for the sources                                                                                         |
| `JUBERAG003`                              | corpus step with `RagEmbed`      | The embedding stopped, was cancelled, or was asked for in a check                                                                 |
| `RagCorpusSyncFailure` 1 to 10, without 5 | the task, in `RagHash.FailureId` | CorpusMissing, FileUnreadable, FileMissing, ChunkInvalid, DuplicateHash, ImplausiblySmall, Superseded, DatabaseFailure, Cancelled |
| `RagCorpusSyncStatus` 1 to 3              | `RagHash.StatusId`               | Running, Applied, Failed                                                                                                          |

## Glossary

| Term            | Meaning                                                                                                                                                                                     |
|-----------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Manifest        | The corpus directory `Jube.App/Rag/Corpus`: every chunk, its text and, once obtained, its vector.                                                                                           |
| Chunk           | A piece of a source file rendered as markdown, named by the MD5 hash of its text.                                                                                                           |
| Match target    | A chunk that is embedded and found by meaning. The others, parents, give a found chunk its context.                                                                                         |
| Parent          | A chunk that contains others, such as a file, a type, a page or a section group.                                                                                                            |
| Hash            | The lower case hexadecimal MD5 of a chunk's rendered text.                                                                                                                                  |
| Corpus file     | `<source path>.msgpack`, every chunk of one source file with its parent, lines, route, routing domain, text, embedding state and vector, under a header with the source's path and SHA-256. |
| Routing domain  | The Ask Jooby routing domain a chunk's source belongs to, worked out from its path; search favours the chunks of the searching agent's domain.                                              |
| Source route    | Where in its source a chunk sits: the heading path of a document section or the namespace of code.                                                                                          |
| Source hash     | The SHA-256 of a source file when the build read it; every chunk of the source carries it.                                                                                                  |
| Embedding state | 0 not a match target, 1 embedded, 2 pending.                                                                                                                                                |
| Digest          | The SHA-256 over every corpus file in path order, each with its path and length; the fingerprint of the directory.                                                                          |
| In step         | The latest Applied `RagHash` row has the directory's digest.                                                                                                                                |
| Pending         | A match target with no vector. Found by text until it has one.                                                                                                                              |
| Write-back      | Writing a vector the engine returned into its corpus file, which `-p:RagEmbed=true` does as each request returns.                                                                           |
| Logical delete  | Setting `Deleted` to 1 and clearing the vector, because the application role cannot delete rows.                                                                                            |
| Pasture         | Ask Jooby's name for the corpus.                                                                                                                                                            |
| Bite            | Ask Jooby's name for a chunk.                                                                                                                                                               |

## What the corpus does not include

* **No migrations and no deltas.** The directory is the whole corpus, and the task converges the table to it by hash.
* **No embedding at run time.** Only a local build with `-p:RagEmbed=true` embeds; an ordinary build, an image build, a
  CI build and the platform's start-up task never read a key or call an engine.
* **No Git LFS and no pack file.** The files are ordinary blobs.
* **No sequences and no date partitions in the schema pages.** The pages describe tables, columns, indexes, constraints
  and joins; the monthly `GraphEdgeEvent_YYYYMM` children depend on the date and are left out, while the partitioned
  parent is described.
* **No rendered diagrams.** The Mermaid blocks exist for their text structure, which an agent reads.

## Known limits

* **The model of a vector is not recorded or checked.** Do not switch embedding model without re-embedding the whole
  corpus.
* **Some columns have a database type the C# property cannot hold exactly.** The schema pages state the database's real
  type.
