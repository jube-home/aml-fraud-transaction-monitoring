---
layout: default
title: AI and Agent Features
nav_order: 13
parent: FAQ
---

# AI and Agent Features

**Q: What is Ask Jooby?**

A: An embedded AI assistant built on an agent framework over Jube's own service layer, with semantic tools rather than
raw database access. It is the first item of the main menu and the page upon which every login lands, although it stays
off until `EnableAskJooby` is True and an inference key has been given. It helps with system monitoring and diagnostics,
rule construction (grounded in the documentation corpus and the Rule Taxonomy), model search and analytics. Every change
it proposes goes through the same Maker Checker approval as a human change, snapshots are taken for AI changes, and a
read-only switch (`AskJoobyReadOnly`) confines it to observation. A guard layer checks tool content so the assistant
stays on topic and inside its mandate. See [Ask Jooby](../AskJooby/index.html).

**Q: Which AI models does it need?**

A: Any OpenAI-compatible inference endpoint: an agentic model and an embedding model, with a validation model, a
reranker and an AI analysis model as optional roles. The validation and analysis models inherit the endpoint and key of
the first unless given their own.
Hosted serverless inference or a local endpoint (for example Ollama on a GPU box) both work. Data-sovereignty
requirements may rule out hosted providers outside your region, which is exactly why the endpoint is pluggable.

**Q: How does the agent query the database safely?**

A: Through heavily gated dynamic SQL, used only as a last resort behind the purpose-built tools. The SQL is parsed into
a syntax tree; only a single SELECT is allowed, with SELECT INTO, row locking, banned functions, system catalogues and
protected tables all refused. Each table must be on a closed allow-list, and the parser rewrites every table reference
into a subquery that enforces the caller's tenant and model-role scope. The connection is forced read-only with a
statement timeout, and every query is logged. The case tables are on the allow-list only for a user holding the case
permissions, and are scoped in the same manner.

**Q: How does the agent know about the documentation?**

A: A retrieval corpus built from this documentation is chunked and loaded into the database, then searched with hybrid
retrieval: keyword and embedding search fused by reciprocal rank, with a reranker on top. The corpus is written by the
build into the directory `Jube.App/Rag/Corpus`, committed with the change, and loaded into the database by a background
task when a node with Ask Jooby and `EnableRagCorpusSync` on starts; no migration carries it. So editing a docs page
takes effect at the next build and the next start of that node rather than immediately.
See [RAG Corpus](../AskJooby/RagCorpus/index.html).

**Q: Does the agent remember things between conversations?**

A: Yes. It keeps a memory store of facts and reflections, scoped to the user, to the system or to a single conversation,
which it can recall alongside document retrieval. Large tool results are parked in a data cache and handled by
reference, such that tools can render a chart or export a CSV from the full result without the model ever re-reading
every row. See [Research and Memory Tools](../AskJooby/Tools/ResearchAndMemoryTools.html)
and [Data Pointer Cache](../AskJooby/Tools/DataPointerCache.html).

**Q: Is an MCP server provided?**

A: No. It is considered optional and quick to add, and mostly useful for centralising prompts rather than for
orchestration.

**Q: Which model should a new installation use?**

A: Two models are supported, DeepSeek V4.1 Flash and Qwen 3.8 27B. The shipped choice is `qwen/qwen3.8-27b` for main chat, validation and audit analysis, with reasoning off and the
validator at temperature zero, embedding with `baai/bge-m3` and reranking with `qwen/qwen3-reranker-0.6b`. The defaults
call OpenRouter, so a key for it is needed unless the endpoints are changed.
See [Model recommendations](../AskJooby/Administering/ModelRecommendations.html).

**Q: How many people can use a model endpoint at once?**

A: Run a load sweep on the Model Benchmark page. It sends synthetic prompts to the endpoint with more and more requests
in flight and shows how speed holds up at each level. It says nothing about the quality of answers, and the tenant run
limit can then be set to what it shows.
See [Measuring how an endpoint holds up under load](../AskJooby/Administering/ModelBenchmark.html#measuring-how-an-endpoint-holds-up-under-load).

**Q: What happens to a benchmark run if the server restarts?**

A: A run whose node shuts down goes back to the queue and carries on from what it had recorded, so finished questions are
not asked or paid for again. A benchmark resumed after an upgrade fails instead, and a new run is needed.
See [Model benchmark](../AskJooby/Administering/ModelBenchmark.html).

**Q: Can Ask Jooby run entirely on our own hardware?**

A: Yes. The suggested setup loads one chat model for every role, needing about 17 to 20 GB of graphics memory at four
bit quantisation plus its context cache, with the embedding and reranking models beside it or on a second small card. Set
the endpoints and model names to what your server serves; a vLLM server also needs `AskJoobyThinkingDialect` set to 6.
Run the [compatibility check](../AskJooby/Administering/ModelCompatibility.html) against it before relying on it.

**Q: Should the answers be checked by a different model from the one that wrote them?**

A: It is a trade. One model for every role is less to serve, but the validator then shares the blind spots of the model
that wrote the answer. Where the other supported model can be served as well, set `AskJoobyValidationModel` and `AskJoobyAiAnalysisModel`
to it, with their own endpoints and keys if they are served elsewhere.

**Q: How do we serve the Qwen reranker ourselves?**

A: It is a language model that scores a passage by comparing the words "yes" and "no", so vLLM has to be told to serve it
as a sequence classifier with its own chat template, and `AskJoobyRerankerApiEndpoint` set to the full address of the
rerank route. A reranker that fails or takes longer than 10 seconds does not stop a search: the retrieval order is used
and a warning is logged.
See [Serving the Qwen reranker with vLLM](../AskJooby/Administering/ModelRecommendations.html#serving-the-qwen-reranker-with-vllm).

**Q: How can I tell how far Ask Jooby has got?**

A: While a run works, a status line above the message box shows the time taken, the step of the plan in hand and, when
there is something to say, the run health. Opening the step lists the whole plan with who has each step, the time it has
taken and how the current one will be judged done. A question answered by one search or call has no plan.

**Q: Why is part of an answer marked as interim?**

A: Text is shown as it is written, and is marked as interim until the run ends. Text written between tool calls and a
draft that is being checked are then replaced by a note, and the final answer is shown at the bottom of the chat. A
conversation opened again later holds only the final answer. An answer that says it was not checked is one the reply
checker did not finish with in time.

**Q: What happens if I leave the page while Ask Jooby is still answering?**

A: The run carries on. Opening the conversation again says that it is still going, shows Stop and loads the answer when
it ends, and a message sent in the meantime is passed to the run as guidance.

**Q: What does Ask Jooby do when a run starts going round in circles?**

A: A read asked for a third time with the same arguments is not run again, and the agent is told to answer with what it
has. Near a limit the agent is likewise told to answer, and at a limit its tools are removed and it wraps up. The chat
says when this happens.

**Q: Are there keyboard shortcuts for the chat, and where are the downloads?**

A: On the Ask Jooby page N starts a new conversation, ] shows or hides the list of conversations and / moves to the
message box. The menu at the end of the chat heading downloads the transcript, and for a landlord the audit record.
See [Ask Jooby](../AskJooby/Using/index.html).

**Q: Can Ask Jooby explore data without training a model for production?**

A: Yes. Ask Jooby's data exploration is its usual starting point: it prepares a sample of the Archive, screens the variables and fits a quick model to show what stands out, and saves no model. Preparing that working data does not ask for approval. A structured training run, whose result can be put into use, is a separate step that is taken only when you ask for it. See [Using Ask Jooby](../AskJooby/Using/index.md).

**Q: Why do the fraud rates in an exploratory model differ from the rates in the Archive?**

A: When Ask Jooby prepares training data from a large Archive it keeps the tagged rows, up to a limit, and samples the others, so fraud is a larger share of the sample than of the whole Archive. Probabilities and precision then read higher than they would on all rows, and Ask Jooby reports both rates with the result.

**Q: Why did Ask Jooby refuse to run a query because it reads a whole table?**

A: A query that the database estimates would read a whole large table is refused before it runs, so that it cannot stall a run. Narrow it with a filter on an indexed column, such as a date range. The limit is the `DynamicSqlMaximumFullScanCost` setting in [Environment Variables](../Concepts/EnvironmentVariables/index.md), and 0 turns the check off.
