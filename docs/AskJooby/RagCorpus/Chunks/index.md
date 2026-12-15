---
layout: default
title: RAG Corpus Creating the Chunks
nav_order: 3
parent: RAG Corpus
grand_parent: Ask Jooby
---

# Creating the Chunks

A chunk is a piece of the repository, rendered as markdown, that Ask Jooby can find and read: a method with its
signature and source, a section of a documentation page, a row of a table, one service of a compose file. The second
build step reads the repository and cuts it into chunks. The extraction is the code of the project `Jube.Rag` (the
folders `Scanning`, `Chunking`, `Code`, `Documents` and `Infrastructure`); it is a port of the extraction that the
platform's earlier external tool, the Chunker, had proven, and `RagExtractionFidelityTests` keeps it faithful by
checking that the chunks of a set of fixture files hash to chunks of the committed corpus and the other way about, which
is how an existing vector stays valid. The directory the chunks are written to is the subject
of [The corpus directory](../Directory/index.html).

## What is scanned and what is not

`SourceFileScanner` walks the repository from its root and takes a file when it is one of these:

| Kind of file     | Which                                                                                                                                                                      | Chunked as     |
|------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------------|
| Code             | `.cs`, including generated code (`IncludeGenerated` is `true` for this step)                                                                                               | Code           |
| Documentation    | `.md`, `.markdown`, which includes the schema pages `docs/Schema` that the first step writes                                                                               | Document       |
| Configuration    | `.yml`, `.yaml`                                                                                                                                                            | Infrastructure |
| Cluster material | every file under a folder named `Jube.Cluster` that is not binary (the extensions `.png`, `.jpg`, `.zip`, `.dll`, `.pdb`, fonts, audio and video and the like are skipped) | Infrastructure |

It does not enter:

* a folder whose name starts with a dot;
* a folder named `bin`, `obj`, `node_modules`, `TestResults` or `packages` (matched without regard to case);
* the corpus folder itself, `Jube.App/Rag/Corpus`;
* the vendored libraries named by the MSBuild property `RagExcludedDirectories` in `Jube.App/Jube.App.csproj`
  (`Accord.Core`, `Accord.Genetic`, `Accord.MachineLearning`, `Accord.Math`, `Accord.Math.Core`, `Accord.Neuro` and
  `Accord.Statistics`). That property is the only place the list is kept; the target passes it to the command as
  `--exclude-dir`, and the test that checks the image build context reads it from there. To exclude another folder, add
  its name to the property.

Files are processed in parallel and in path order, and the output is the same for the same input:
`ExtractingTheSameTreeTwiceGivesTheSameChunksInTheSameOrder`. A NUL byte, which PostgreSQL text cannot hold, is replaced
by U+FFFD before chunking and reported as a note (one test file of the repository, `PenTestPayloads.cs`, carries two).
Chunks of the cluster material carry a caveat saying they describe a reference cluster and not necessarily the reader's
own.

## Chunks, parents and match targets

Every chunk has a hash, a parent hash (the chunk it belongs to, or none), a category, a kind, a qualified name, its
rendered markdown and the lines of the source it came from. Only some chunks are **match targets**: the ones that are
embedded, and that a search by meaning finds. The others, **parents**, exist so that a found chunk can be set in its
context (its parent chain is how the search tool shows the section group, the type or the page around a hit) and are
found, if at all, by text.

| Source         | Parents (not embedded)                                                                                                     | Match targets (embedded)                                                                                                                 |
|----------------|----------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------|
| Code           | the file (kind `File`), each type (kind `Type`, with its member list and source)                                           | each method, constructor, destructor, operator, property (or each implemented accessor), indexer, event, and the blocks of a long member |
| Documentation  | the page, the front matter, a section group (a heading that has nested headings) and the whole of a section that was split | a section, each part of a split section, each row of a table                                                                             |
| Infrastructure | the container of a file that was split (`InfrastructureFile`)                                                              | a whole small file, or each part of a split one                                                                                          |

## How each kind of source is chunked

**Code** (`CodeChunkWalker`, with `ChunkRenderer`, `DocCommentFormatter` and `MemberBlockChunker`). The file is parsed
with Roslyn; a file that does not parse still gives its file chunk and never throws. Types are walked to any depth of
nesting, each type chunk parented to the one around it. Fields do not become chunks; they appear in the member list of
the type. A property with no logic is one chunk; a property with real accessors splits one chunk for each accessor; an
interface property is one chunk; an event declared like a field gives one chunk for each name. Local functions and
lambdas stay inside their method. The rendered text has the qualified name as the heading, the category, the file, the
link to the file on GitHub, the kind, the namespace, the signature and the source in a code fence, widened when the
source itself contains backticks. XML documentation comments are rendered into the text. A member longer than 1,200
characters keeps its own chunk and also emits blocks beneath it, each up to 1,000 characters and not under 300 (tiny
statements are merged into their neighbour), named by the developer's own comment where there is one and by the opening
line otherwise, and nested to three levels; a member with no internal boundary to cut on is left whole.

**Documentation** (`MarkdownChunker`, with `DocChunkRenderer`). A page gives a page chunk whose qualified name is the
breadcrumb built from the `grand_parent` and `parent` front matter plus the title, and a front matter chunk when there
is front matter. Headings down to level four start sections; deeper headings stay inside their section. A heading with
nested headings gives a section group chunk and a chunk for each section beneath it. A section of up to 1,000 characters
is one match target whose body begins with its own heading; a longer one is split on paragraphs into numbered parts
under a whole-section container, and a paragraph bigger than the target is kept whole rather than cut mid thought. A
table gives one match target for each data row, labelled with the header row and carrying the raw row text; a row whose
only cell is bold is a group label. Heading and table syntax inside a code fence is not taken for the real thing. A page
whose `parent` front matter is `FAQ` (any case) is split into one chunk for each question, the lines beginning `Q:`,
regardless of length. A chunk's text does not contain its line numbers or its parent's hash, so moving a section in a
file does not change its hash.

**Configuration and cluster files** (`InfrastructureChunker`). A file of up to 8,000 characters is one chunk that is its
own root and leaf. A shell script is never split. A larger YAML file is split by top-level key under a container chunk
that lists its keys; a key that is itself too large splits one level deeper, so each service of a compose file is its
own chunk. The text is fenced so indentation survives, and each chunk carries the link to the file and the
Infrastructure category.

**Schema pages** are documentation, chunked by the rules above. A table page's `CREATE TABLE` code block, join lists and
diagram are different sections of the page, so they are different chunks. Nothing separate renders the schema into the
corpus.

## The size limit, duplicates and the hash

`OversizedChunkSplitter` applies one rule after the extraction: a match target of more than 3,500 characters is demoted
to a parent, and mechanical line-packed parts of at most 3,500 characters each are emitted beneath it as match targets
named `(continued n of m)`, covering the original in order with no lines dropped. A line is never split, even when one
line exceeds the cap. At the time of writing 10,095 chunks of the corpus are such continuation parts, most of them from
the long code and cluster files.

Chunks with the same hash are duplicates. The first in path order is kept and the others are dropped, with a note in the
console output (`Duplicate Hash ...`, at most five printed and a count of the rest): two sections that render
identically, as the same "Reject" heading of two process steps does, are one chunk.

The **hash** of a chunk is the lower case hexadecimal MD5 of its rendered markdown encoded in UTF-8 (`Hashing.Md5Hex`).
MD5 is used as a content name here, not for security. Because the text carries no line numbers and no parent hash, the
hash changes only when the text of the chunk, its qualified name or its source changes. That is the property the whole
design relies on: a vector belongs to a hash, so a chunk whose text is unchanged keeps its vector wherever it moves.

## A worked example: one source file

`Jube.Rag/Building/RagCorpusPending.cs` is 57 lines. The generator, pointed at a tree that holds only this file and one
short documentation page, writes one corpus file for it:

```text
Jube.App/Rag/Corpus/Jube.Rag/Building/RagCorpusPending.cs.msgpack
```

and the file holds four chunks, in start line order (the hashes are the real ones):

| Hash          | Parent        | Lines    | Kind                   | Embedding state       |
|---------------|---------------|----------|------------------------|-----------------------|
| `ef376977...` | none          | 1 to 58  | `File`                 | 0, not a match target |
| `57a195c9...` | `ef376977...` | 18 to 56 | `Type`                 | 0, not a match target |
| `9a510ece...` | `57a195c9...` | 20 to 40 | `Method` (`Enumerate`) | 2, pending            |
| `fea60d33...` | `57a195c9...` | 42 to 55 | `Method` (`Count`)     | 2, pending            |

The file chunk is a summary, with the qualified name `RagCorpusPending.cs`:

````text
# RagCorpusPending.cs

- **Category:** Code
- **File:** `Jube.Rag/Building/RagCorpusPending.cs`
- **Link:** https://github.com/jube-home/aml-fraud-transaction-monitoring/blob/master/Jube.Rag/Building/RagCorpusPending.cs
- **Kind:** File

## Contents
```
Using directives:
- using Jube.Rag.Building.Models;

Types declared in this file:
- Class: RagCorpusPending

```
````

The type chunk, `Jube.Rag.Building.RagCorpusPending`, has the same header with `Kind: Type` and
`Namespace: Jube.Rag.Building`, the signature `public static class RagCorpusPending`, a member list
(`Method: Enumerate(string corpusDirectory)`, `Method: Count(string corpusDirectory)`) and then the whole source of the
class. The match target for `Count` is:

````text
# Jube.Rag.Building.RagCorpusPending.Count

- **Category:** Code
- **File:** `Jube.Rag/Building/RagCorpusPending.cs`
- **Link:** https://github.com/jube-home/aml-fraud-transaction-monitoring/blob/master/Jube.Rag/Building/RagCorpusPending.cs
- **Kind:** Method
- **Namespace:** Jube.Rag.Building
- **Type:** class `RagCorpusPending`

## Signature
```csharp
public static int Count(string corpusDirectory)
```

## Source
```csharp
        public static int Count(string corpusDirectory)
        {
            var count = 0;
            ...
            return count;
        }
```
````

(The `...` stands for the eleven lines of the body, which the real chunk holds in full.) Its MD5 is
`fea60d33162cfc43ac18a2bbf8d63268`, which is its hash. If someone changes the body of `Count`, its text changes, so it
has a new hash and is pending; the type chunk's text also contains the source of the class, so it too gets a new hash;
the file chunk, which lists only the types, does not change; the method `Enumerate` does not change, so it keeps its
hash and, once embedded, its vector; and the corpus file is rewritten with the new rows and the new `SourceHash` of the
source. If instead someone adds blank lines above `Enumerate`, no chunk text changes at all (the text carries no line
numbers), so every chunk keeps its hash and its vector; the corpus file is still rewritten, with the new lines and the
new `SourceHash`.

A documentation page works the same way. `docs/Concepts/CLI/index.md` is seven lines of front matter and no body. It
gives two chunks: the page chunk `50a5bece...` (kind `Page`, qualified name `Concepts > CLI`, the front matter listed in
its text, link `https://jube-home.github.io/aml-fraud-transaction-monitoring/Concepts/CLI/index.html`) and the front
matter chunk `dbbb0542...` (kind `FrontMatter`, parent `50a5bece...`), and neither is a match target.

A chunk that is a match target and has no vector is a row with the vector absent and state 2; when its vector arrives
the corpus file is written again with the 2,048 bytes of the vector in that row, and the row's state becomes 1.
