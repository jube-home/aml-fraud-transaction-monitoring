---
layout: default
title: RAG Corpus Operating the Corpus
nav_order: 7
parent: RAG Corpus
grand_parent: Ask Jooby
---

# Operating the Corpus

## The embedding ceremony

A chunk of the corpus has no vector until it is embedded on a developer's machine and the corpus is committed. Nothing
else embeds the corpus: the build does so only when asked, a continuous integration build refuses to, and the platform's
start-up task only loads what the corpus holds. So the ceremony is: before a release, and whenever `JUBERAG001` says
chunks are pending, run

```text
export AskJoobyEmbeddingApiKey=...            # in the shell only, never in a file of the repository
dotnet build Jube.App/Jube.App.csproj -p:RagEmbed=true
```

and commit `Jube.App/Rag/Corpus` on its own. No database, no running platform and no container are involved. The switch
is described in full on [The build steps](../BuildSteps/index.html).

### The settings

The settings are read from the environment of the shell that runs the build. The embedding engine is configured with
three settings. OpenRouter is the default, and any OpenAI-compatible endpoint that serves `baai/bge-m3` returns
compatible vectors, so vectors obtained from either sit in one corpus.

| Environment variable           | OpenRouter                                   |
|--------------------------------|----------------------------------------------|
| `AskJoobyEmbeddingApiEndpoint` | `https://openrouter.ai/api/v1` (the default) |
| `AskJoobyEmbeddingModel`       | `baai/bge-m3` (the default)                  |
| `AskJoobyEmbeddingApiKey`      | the key (no default)                         |

### Which engine the build uses: the one the platform embeds questions with

The build does not have a rule of its own for which engine to call. It asks the same function the platform uses when it
starts, `AskJoobyEmbeddingEngineResolver`, which is also what builds the engine that embeds a user's question for
`SearchRag`, so the vectors of the corpus come from the same engine as the vectors of the questions. The rule:

* the endpoint is `AskJoobyEmbeddingApiEndpoint`, and when that is blank the chat endpoint `AskJoobyApiEndpoint` (itself
  `http://localhost:11434/v1` if blank);
* the key is `AskJoobyEmbeddingApiKey`, and when that is blank **the chat key `AskJoobyApiKey`**;
* the model is `AskJoobyEmbeddingModel`, and when that is blank `baai/bge-m3`.

The defaults of the three embedding settings are `https://openrouter.ai/api/v1`, `baai/bge-m3` and no key. With no key
anywhere the build prints `Embedding engine: not configured` and stops with `JUBERAG003` before sending anything.

### What the client sends

What the code does with these values (`RagEmbeddingOptions`, `RagEmbeddingRequestBody`, `RagEmbeddingClient`):

* **The URL.** The endpoint is trimmed of a trailing `/`, and `/embeddings` is appended unless it already ends with it.
  `https://openrouter.ai/api/v1` therefore resolves to `https://openrouter.ai/api/v1/embeddings`, and
  `https://inference.do-ai.run/v1` to `https://inference.do-ai.run/v1/embeddings`. The endpoint must be an `http` or
  `https` URL without a user name.
* **The request.** A `POST` with a JSON body of exactly `model`, `input` (an array of the chunk texts) and
  `encoding_format` set to `float`. It does **not** send `dimensions` (the option exists in the client,
  `RequestDimensions`, and the build leaves it off), and sends no other field. Headers: `Authorization: Bearer <key>`,
  `Accept: application/json` and `Content-Type: application/json; charset=utf-8`; no referrer or title header.
* **The response.** The client reads `data[].embedding` and `data[].index`, and requires every vector to have 1,024
  finite numbers: a vector of another size or with a value that is not a number is never stored.
* **Model identity.** Nothing records which model produced a vector: there is no model column in `AskJoobyRagChunk`, no
  field for it in the corpus file, and nothing checks it. Vectors from two compatible endpoints mix freely, which is the
  point; a vector from a different model would also be accepted, if it had 1,024 numbers, and would make the search
  wrong without any error. **Do not switch to a different embedding model without re-embedding the whole corpus.** There
  is no command for that: it would mean regenerating the manifest without its vectors, which the safety rule
  on [The corpus directory](../Directory/index.html) forbids until a copy has been kept.

### Stopping and resuming

Ctrl-C ends the run after the requests in flight, and keeps what they returned. Every answered request is already
written into the corpus, so running the build again with the switch sends only the chunks still pending. A run that
stops on the engine (`JUBERAG003`) is resumed the same way once the cause is fixed.

### Committing and pushing

When the build says `RESULT: the corpus is current and every chunk searched by meaning has a vector.`, `git status`
shows changes under `Jube.App/Rag/Corpus`: the corpus files of the sources whose chunks were embedded. Commit that
directory **on its own** with `git add -A Jube.App/Rag/Corpus`. The vectors of the whole corpus come to about a quarter
of a gigabyte at half precision (see [The corpus directory](../Directory/index.html)); GitHub refuses a push of more
than 2 GB.

## Routine development

* An ordinary `dotnet build` of `Jube.App` runs both steps when their inputs changed. The schema pages are rewritten
  when a migration or a mapped class changed; the corpus directory is rewritten when any `.cs`, `.md`, `.yml` or cluster
  file changed, which is nearly every change.
* **Commit the result with the change that caused it**: the changed schema pages and the changed folders of the corpus.
  A new chunk, because its text is new, is pending; it is found by its text until the next embedding ceremony gives it a
  vector. `JUBERAG001` is a warning until then.
* A reviewer sees the folders of the changed sources under `Jube.App/Rag/Corpus` and, for a migration or class change,
  the regenerated pages under `docs/Schema`. If a source file changed and its folder in the corpus did not, the build
  was not run before the commit.
* Run `Jube.Test.App.Rag` and `Jube.Test.App.Schema` (the staleness tests) before pushing; they fail when the committed
  output is not what the tree renders.

## Releases

A release image is built with both strict build arguments (`.github/workflows/supply-chain.yml`):

```text
docker buildx build -f Jube.App/Dockerfile --build-arg RagStrictCurrent=true --build-arg RagStrictVectors=true ...
```

| Argument           | Effect when `true`                                                                                                                                                                                                                  | Failure                       |
|--------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------|
| `RagStrictCurrent` | The steps only check, so the image carries exactly the committed directory and the committed schema pages; a corpus or schema that is not current for the sources (a doc changed without rebuilding and committing) fails the build | `JUBERAG002`, `JUBESCHEMA001` |
| `RagStrictVectors` | A corpus with any pending vector fails the build, so a released image never makes an installation embed the shipped corpus                                                                                                          | `JUBERAG001`                  |

So a release needs: the corpus current, and **zero pending vectors**. A new chunk that arrives after the last embedding
ceremony, such as a changed doc, makes the release fail with `JUBERAG001` until the ceremony has been run again and
committed. This is by design. Both arguments are off by default, so that a developer image builds and warns.

The release workflow also sets `SOURCE_DATE_EPOCH` to the time of the commit and `rewrite-timestamp=true` on the image
output, so that building one commit twice gives the corpus layer the same digest.

## Continuous integration

With `CI=true` the build never writes: the steps check, and a stale schema page or corpus is a warning (`JUBESCHEMA001`,
`JUBERAG002`), pending vectors a warning (`JUBERAG001`). The unit test workflow runs the staleness tests, the
conventions and the schema guard against a database migrated from the tree.

## The container image

There is one build process. The image build runs the same two targets inside the SDK stage of `Jube.App/Dockerfile`, as
it runs the Vue build there. To let it, the stage is given what the chunker reads: `Jube.App/Dockerfile.dockerignore`
lets `docs/`, the markdown and the committed corpus into the build context (the other Dockerfiles keep the shorter root
`.dockerignore`, which still leaves them out), so the stage chunks the same files at the same paths as a developer build
and computes the same hashes. On a tree whose corpus is current the build reports `already current` and writes nothing.

The image build never embeds: it has no key, reads no embedding setting and makes no network call.

Neither the sources nor the documentation reach the final image. The final stage copies the corpus from the SDK stage
into `/app/Rag/Corpus` as its own layer (`COPY --link`), owned by the runtime user in the same instruction and made
read-only (`--chmod=a-w,a+rX`), ahead of the published application, so a change to application code alone does not
rebuild or re-push it. `/app/Rag/Corpus` is the folder the task looks for beside the application when
`RagCorpusDirectory` is empty. The task only reads it. The layer is considerably larger than its content, because the
many small files are stored in blocks, and grows with the vectors.

## Deploying

* **Which node runs the task.** The jobs node. In `Jube.Cluster/docker-compose.yml` and `Jube.Helm/values.yaml`
  `EnableRagCorpusSync` is `True` for `jube-jobs` and `False` for `jube-api` and `jube-ui`, next to the other background
  job switches. In the single node `docker-compose.yml` of the repository root (one `jube` service) there is no such
  separation, and the default (`True`) is left, so the single node syncs itself.
* **Ask Jooby off.** `EnableAskJooby` must be `True` for the task to run; with it off the task writes one line and
  nothing else. In the cluster files `EnableAskJooby` comes from `${EnableAskJooby}`.
* **No engine is involved.** The task loads the corpus as it is. A release carries a fully embedded corpus; a chunk
  without a vector is found by its text.
* **A fresh installation.** The migrations create an empty `AskJoobyRagChunk` and an empty `RagHash`. About 15 seconds
  after the jobs node starts, the task loads the corpus. Until it has, `SearchRag` carries the loading sentence
  ([Ask Jooby while loading](../Loading/index.html)).

## Upgrading an installation that already holds a corpus

The task compares the corpus with the rows already in `AskJoobyRagChunk` **by hash**. A row whose text is the same as a
chunk of the corpus is left alone, even if its line numbers moved; a chunk the table lacks is inserted; a row whose text
is no longer in the corpus is logically deleted with its vector cleared. Nothing is loaded again and no vector of a
surviving row is touched. See [Upgrading](../../../GettingStarted/Upgrading/index.html).
