---
layout: default
title: RAG Corpus
nav_order: 6
has_children: true
parent: Ask Jooby
---

# RAG Corpus

The RAG corpus is the documentation, code and database schema that Ask Jooby searches when it answers a question about
the platform. This section describes how it is made, where it lives, how it reaches the database and how to run, change
and release it. It is written for the person who validates the system, for a developer who has not seen it before, and
for an operator deploying an image.

Ask Jooby calls the table the corpus is loaded into, `AskJoobyRagChunk`, the Pasture, and each row of it a Bite. A
change under `docs/` reaches the Pasture when the build has rewritten the corpus directory (every local build does, and
a test fails when the committed directory is not what the tree chunks to) and a node with the sync switched on has
started against it.

## The design in one screen

* There is one build process, and it is the same everywhere: a local build, the continuous integration build and the
  container image build run the same two targets of `Jube.App/Jube.App.csproj`, `ConstituteSchema` and `BuildRagCorpus`,
  beside the targets that build the wire decoders and the Vue application.
* The build writes a directory, `Jube.App/Rag/Corpus`, which is the manifest of the corpus. It mirrors the source tree,
  with one corpus file for each source file (`<source path>.msgpack`) that holds every chunk of that source: its text,
  its place in the source, its routing domain and, once it has one, its vector at half precision. The directory is
  committed to git with the change that caused it.
* A vector is requested from the embedding engine only for a chunk whose hash has no vector in the manifest, and only by
  a local build with `-p:RagEmbed=true`, which writes it into the manifest at once; the manifest is then committed and
  the vector is never asked for again. An ordinary build, CI, the image build and the platform never embed.
* Nothing arrives through a migration. A new database starts with an empty `AskJoobyRagChunk` table, a database upgraded
  from version 1 has the table emptied by the migration, and the start-up task fills it. The task runs only on a node
  where `EnableRagCorpusSync` is `True`, whether or not Ask Jooby is on, once, about 15 seconds after the node starts, and
  loads the manifest exactly as it is.

```text
 sources                    build (Jube.App)                      committed
 -------                    ----------------                      ---------
 Jube.Data POCOs ---> ConstituteSchema ---> docs/Schema/*.md (pages, ERDs)
 (schema inferred from their attributes)       |
                                                v
 *.cs  *.md  *.yml  Jube.Cluster/**  ---> BuildRagCorpus ---> Jube.App/Rag/Corpus/
 docs/Schema/*.md                                               <source path>.msgpack
                                                                  |
 local build with -p:RagEmbed=true (AskJoobyEmbedding* settings)  |
   embeds the pending chunks and writes each vector into  <-------'
   its corpus file (commit it)

 start of a node with EnableAskJooby and EnableRagCorpusSync on
 --------------------------------------------------------------
 Rag/Corpus --digest--> RagHash (in step? stop)
      |  not in step
      v
 load into AskJoobyRagChunk (insert, update, then logical delete)
                                          |
 Ask Jooby SearchRag <---- AskJoobyRagChunk
   (carries a sentence while the load is not finished)
```

## The pages of this section

| Page                                          | What it answers                                                                                                                                         |
|-----------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------|
| [The build steps](BuildSteps/index.html)      | The two targets, their order, inputs, outputs, switches, what `CI=true` does, timings, how to run each command by hand, and the console output.         |
| [Constituting the schema](Schema/index.html)  | How the schema pages and the entity relationship diagrams are inferred from the mapped classes without a database or a migration, and what guards them. |
| [Creating the chunks](Chunks/index.html)      | What is scanned and excluded, how each kind of file is chunked, with one real file taken through to its chunks.                                         |
| [The corpus directory](Directory/index.html)  | The layout, the file formats field by field, the embedding states, the directory digest, git handling and recovery.                                     |
| [The start-up task](SyncTask/index.html)      | Switches, settings, the run step by step, the `RagHash` table and the log output.                                                                       |
| [Ask Jooby while loading](Loading/index.html) | What Ask Jooby says while the corpus is still loading.                                                                                                  |
| [Operating the corpus](Operating/index.html)  | The embedding ceremony, routine development, releases, CI, the image, deployment and upgrading.                                                         |
| [Troubleshooting](Troubleshooting/index.html) | Symptoms, causes and what to do.                                                                                                                        |
| [Reference](Reference/index.html)             | Every setting, property, command and code, the glossary, what is deliberately not done and the known limits.                                            |
