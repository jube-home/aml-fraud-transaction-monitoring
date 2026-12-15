---
layout: default
title: RAG Corpus Directory
nav_order: 4
parent: RAG Corpus
grand_parent: Ask Jooby
---

# The Corpus Directory

The corpus is a directory, `Jube.App/Rag/Corpus`, and the directory is the whole of it: there is no other cache, no
database dump and no archive. It is the **manifest** of what Ask Jooby can search: every chunk, its text and, once it
has one, its vector. The build writes it, the start-up task reads it and adds vectors to it, git carries it, and the
container image copies it. The project excludes `Rag/Corpus/**` from its default items (as it does `Vue/node_modules`),
so its files are never evaluated as project items, copied to `bin` or `obj`, or published as loose content.

## Layout

The directory mirrors the source tree, with one corpus file for each source file. The corpus file is named by the path
of the source file with `.msgpack` added:

```text
Jube.App/Rag/Corpus/
  docs/AskJooby/Tuning.md.msgpack
  Jube.Engine/Invoke/Reflect/ReflectRule.cs.msgpack
  ...
```

A change to the corpus therefore reads like a change to the tree: the files that change are those of the sources that
changed, in the folders of the project and the area they belong to. A path of more than 150 characters is replaced by
its first 120 characters, a tilde and the first eight hexadecimal characters of the SHA-256 of the full path, before
`.msgpack` is added (`RagCorpusPaths`); the full path is kept inside the file.

Where two source files render an identical chunk, it is kept once, under the source path that sorts first.

## The corpus file

A corpus file holds one `RagCorpusSourceFile` serialised by MessagePack with no compression (`RagCorpusCodec`). Git
compresses what it stores, and an uncompressed file lets git store a change to one chunk as a small difference rather
than as a new copy of the whole file. The file has a header and then the rows:

| Key | Field           | Holds                                                                                                       |
|-----|-----------------|-------------------------------------------------------------------------------------------------------------|
| 0   | `FormatVersion` | 2. A file of another version is refused.                                                                    |
| 1   | `SourceFile`    | The repository relative path of the source file, in full                                                    |
| 2   | `SourceHash`    | The SHA-256 of the bytes of the source file when the build read it, as 64 lower case hexadecimal characters |
| 3   | `Dimensions`    | 1024, the length of a vector                                                                                |
| 4   | `Rows`          | One `RagPayloadRow` for each chunk of the source, in order of start line                                    |

A row (`RagPayloadRow`) has these keys:

| Key | Field              | Type    | Holds                                                                                                                                                                                                                                                                                                                                                                          |
|-----|--------------------|---------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 0   | `Hash`             | string  | The lower case hexadecimal MD5 of `Content`                                                                                                                                                                                                                                                                                                                                    |
| 1   | `ParentHash`       | string  | The hash of the parent chunk, or null for a chunk with no parent                                                                                                                                                                                                                                                                                                               |
| 2   | `CategoryId`       | byte    | 0 Unknown, 1 Document, 2 Code, 3 Schema, 4 Infrastructure (`RagChunkIds`)                                                                                                                                                                                                                                                                                                      |
| 3   | `KindId`           | byte    | 0 Unknown, 1 TableRow, 2 ConfigBlock, 3 Page, 4 FrontMatter, 5 SectionGroup, 6 Section, 7 SectionPart, 8 File, 9 Type, 10 Method, 11 Constructor, 12 Destructor, 13 Operator, 14 ConversionOperator, 15 Property, 16 PropertyAccessor, 17 Indexer, 18 IndexerAccessor, 19 Event, 20 EventAccessor, 21 MemberBlock, 22 Table, 23 View, 24 Infrastructure, 25 InfrastructureFile |
| 4   | `RoutingDomainId`  | byte    | The Ask Jooby routing domain of the source, worked out from its path (below), or null                                                                                                                                                                                                                                                                                          |
| 5   | `SourceRoute`      | string  | Where in the source the chunk sits: the heading path of a document section or the namespace of code, or null                                                                                                                                                                                                                                                                   |
| 6   | `StartLine`        | integer | First line of the chunk in the source                                                                                                                                                                                                                                                                                                                                          |
| 7   | `EndLine`          | integer | Last line                                                                                                                                                                                                                                                                                                                                                                      |
| 8   | `QualifiedName`    | string  | The qualified name of the chunk, for example `Jube.Rag.Building.RagCorpusPlanner.Plan` or a breadcrumb such as `Concepts > CLI`                                                                                                                                                                                                                                                |
| 9   | `Content`          | string  | The rendered markdown                                                                                                                                                                                                                                                                                                                                                          |
| 10  | `EmbeddingStateId` | byte    | The embedding state, below                                                                                                                                                                                                                                                                                                                                                     |
| 11  | `Embedding`        | bytes   | The vector at half precision: 1,024 numbers of two bytes each, little endian, 2,048 bytes in all; absent (null) for a chunk with no vector                                                                                                                                                                                                                                     |

The three states:

| State | Meaning                                                                                                             |
|-------|---------------------------------------------------------------------------------------------------------------------|
| 0     | Not a match target: the chunk is a parent, kept so that a found chunk can be put in context, and is never embedded. |
| 1     | Embedded: the row holds the vector.                                                                                 |
| 2     | Pending: the chunk is a match target and the row holds no vector yet.                                               |

When the task reads the corpus it requires that each file is the file of its own path, that every row's `Content` hashes
to its `Hash`, and that the state and the vector agree: a row in state 1 holds 2,048 bytes of finite numbers, and a row
in state 0 or 2 holds none.

The vectors are stored at half precision, as the database column `halfvec(1024)` holds them. Half precision keeps about
three significant figures, which changes no ranking that matters: the reranker reads the text of the candidates in any
case.

## The routing domain

The build gives every chunk the routing domain of its source, so that a search made by an agent can favour the material
of that agent's domain. The domain comes from the path (`RagRoutingDomainRules`): the segments of the path are read from
the file name upwards, a leading `Jube.` and anything after the first dot are dropped, folder names that say nothing
(`Models`, `Interfaces`, `Exceptions`, `Helpers`, `Abstractions` and the like) are passed over, and the first segment
that begins with a word of one of the rules gives the domain. `Jube.Case/...` and
`docs/Configuration/CaseManagement/...` give `case-analyst`, `Jube.Process/Fluxnova/...` gives `case-workflow-admin`,
`Jube.Engine/...` gives `model-admin`, and shared code that no rule places has none. The ids are those of
`RagChunkIds.RoutingDomains`: 1 model-admin, 2 model-risk, 3 model-support, 4 case-analyst, 5 case-workflow-admin, 6
data-analyst, 7 access-admin, 8 platform-ops, 9 calculation-desk, 10 assistant-admin, 11 researcher.

## The directory digest

The start-up task has to know, cheaply, whether the directory has changed since it last put it in the database. It takes
a **digest** of the directory:

1. It takes every corpus file and sorts them by path in plain ordinal order.
2. It feeds one SHA-256 hash, in that order, with, for each file, the length of its path (eight bytes, little endian),
   the path as UTF-8 text, the length of the file (eight bytes) and the bytes of the file.
3. The digest is the 64 hexadecimal characters of the result.

In plain words: it is a fingerprint of every corpus file and of where each one is, so any change to a source, to a chunk
or to a vector changes it. Touching a file without changing its contents changes nothing, because the digest is of the
contents. The same digest is what the build prints at the end of a run (`directory digest ...`), and the task records it
in `RagHash.Sha256`.

## What changes when a source changes

* The build writes a corpus file only when the bytes it would write differ from the bytes on disk, so a build of an
  unchanged tree writes nothing and git sees nothing.
* An edit to one source file rewrites the corpus file of that source alone, because its `SourceHash` changes. Every
  chunk whose text is unchanged keeps its vector, taken from the old file by its hash; a chunk whose text changed is
  pending.
* A chunk that moves from one source to another keeps its vector: before it writes, the build gathers the vectors of the
  chunks that left the files it rewrites or deletes, and gives them to any pending chunk with the same hash.
* A source file that is deleted loses its corpus file; a folder left empty is removed.
* Each file is written to a temporary name (ending `.tmp`) and moved into place, so a build that is interrupted leaves
  no half-written file; the next build removes any temporary file left over.

The build holds a lock while it writes (a file under the system temporary folder named for a digest of the corpus path,
held for up to 15 minutes by the build) and so does the task when it writes a vector back (up to two minutes), so a
build and a run of the platform started in the same checkout cannot write at the same moment.

## Size

With 15,154 sources, 215,385 chunks and 55,590 vectors, the directory is 519 MB of 15,154 files, and the same directory
compressed as git compresses it is about 150 MB. Each vector adds 2,048 bytes; a chunk's text and its row take the rest.
Adding vectors to a source rewrites that one corpus file.

## Git

* The directory is committed with the change that caused it. The root `.gitattributes` marks `Jube.App/Rag/Corpus/**` as
  `binary`, so git never tries to diff, merge or normalise the line endings of a corpus file.
* The files are ordinary git blobs: there is no Git LFS.
* **The 2 GB push limit.** GitHub refuses a single push of more than 2 GB. Commit the corpus of an embedding ceremony on
  its own, and push it before anything else is added to the branch.
* **Merging.** A corpus file conflicts, as a binary file, when two branches change the same source or embed chunks of
  it. Take either side and build, which rewrites the file from the merged source and keeps every vector either side's
  file held for a chunk the merged source still renders, as long as that file is in the directory when the build runs.
  Where the side not taken holds vectors the other lacks, build once on each side before merging, or let the platform
  embed them again.
* **Reviewing.** A reviewer sees which corpus files changed, and so which sources changed. The content cannot be read as
  a diff. To read a chunk, decode the file (the format above), or look at the source it came from.

## Why not edit it by hand, and how to recover

The directory is generated. Do not edit, move or delete files in it. The build rewrites whatever differs from what the
tree renders, so a hand edit is overwritten by the next build, and the task refuses a run over a file whose rows do not
match their hashes.

To recover from a damaged directory (a missing or truncated file, a stray one), build `Jube.App` or run
`dotnet Jube.App.dll --rag-corpus <repository root>`: the generator reads what is there, keeps every vector of a
readable file whose chunk is still rendered, rewrites what is missing or wrong and deletes what is extra. A folder that
holds an `index.msgpack` is a directory of the earlier per-chunk layout: the build takes its vectors and removes it. **A
vector can be restored only from the directory or from git**: a vector that exists only in an uncommitted working
directory exists nowhere else, so do not delete the directory, do not check out over it and do not regenerate it from
nothing while it holds vectors that are not committed. The `Embedding` column of `AskJoobyRagChunk` is a second copy of
the vectors, but the task does not write the table back to the directory.
