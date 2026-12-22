---
layout: default
title: Choosing a Model
nav_order: 8
parent: Ask Jooby
---

# Choosing a model for Ask Jooby

Ask Jooby is built so that the model does as little as it can get away with. The reading, the arithmetic, the
permissions, the SQL, the charts and every change to configuration are done by deterministic tools that behave the same
way every time. The model is asked to do something much narrower: to read what it has been given, to pick the next tool,
to fill in the arguments, to notice when it has enough, and to say so plainly. That narrowness is what makes it
practical to run Ask Jooby on a model far smaller than the ones that make the headlines, and this page is about how to
find out, on evidence, how small.

## The models

Ask Jooby supports **DeepSeek V4.1 Flash** and **Qwen 3.8 27B**. Which to use, what each costs and where to run them is
on [Model recommendations](Administering/ModelRecommendations.html). This page is about what a model is asked to do, and
how to check one on your own service.

The model is asked to do little. The reading, the arithmetic, the permissions, the SQL, the charts and every change to
configuration are done by deterministic tools. The model reads what it is given, picks the next tool, fills in the
arguments, notices when it has enough and says so plainly. Each specialist holds the tools for its own job, including
those that look up the records its work depends on.

## What the model is asked to do, role by role

Ask Jooby uses a model for more than one job, and the jobs need different things. Each can be pointed at its own
endpoint and model; see [Settings and run limits](Administering/Settings.html).

| Role                            | What it must do                                                                                                                     | What goes wrong when it cannot                                                           |
|---------------------------------|-------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------|
| Main chat, and every specialist | Call tools with arguments that parse, stream its answer, stop when it has enough, keep tool call markup out of what a person reads. | Loops, wrong tools, arguments that do not match the schema, leaked markup in the answer. |
| Validator                       | Reply in the fixed terse form the check reads, at temperature zero.                                                                 | Answers that cannot be parsed are treated as not validated.                              |
| Audit analysis                  | Write a readable account of a run for the audit.                                                                                    | Rambling or malformed reports.                                                           |
| Utility calls                   | Titles, follow up suggestions, summaries for compaction and memory notes, in the shape asked.                                       | Untidy titles, broken summaries, memory that cannot be read back.                        |
| JSON steps                      | Reply in JSON when asked, for workflow steps.                                                                                       | Steps that cannot read their input.                                                      |
| Embeddings and reranking        | A separate, much smaller pair of models for the documentation search.                                                               | Poorer retrieval. They do not need a chat model, and are not part of this choice.        |

The main chat role is the demanding one, and it is the one that sets the size. The validator, the utility calls and the
JSON steps are short, formatted and forgiving, so a model too small for the main role can still fill them, and a
deployment can use a smaller model for those roles than for the chat. Serving a second model takes memory of its own,
which is why the suggested setup uses the chat model for them.

## Memory, for your own server

Qwen 3.8 27B needs about 17 to 20 GB of graphics memory at four bit quantisation, so a 24 GB card at the least, with
headroom for the context cache because the prompts are large. DeepSeek V4.1 Flash needs a data centre GPU server.

## What a run costs

The expensive part of an Ask Jooby run is reading, not writing. Each model call carries the instructions and the tool
definitions of the specialist, and a run makes many calls. In the benchmark on the demonstration tenant a run reads in
the order of a few hundred thousand tokens in total and writes a few thousand. On a hosted endpoint that is cheap. On
local hardware it means the time to the first word of every call, which depends on how fast the model reads a long
prompt, matters more than how fast it writes. Two consequences follow.

* A model with a context window smaller than the largest Ask Jooby prompt cannot run it.
  The [compatibility check](Administering/ModelCompatibility.html) measures this, and it is a blocking probe.
* Local servers often default to a context window far smaller than the model supports, and some truncate a long prompt
  silently instead of refusing it. Set the context window of the server to at least the size the check reports, and run
  the check against the server you will actually use.

## Checking a model, in four steps

### 1. Check that the model can talk to Ask Jooby at all

Create a model profile for the endpoint and the model on the Model benchmark page and run
the [compatibility check](Administering/ModelCompatibility.html). It takes minutes and costs almost nothing. A failure
says what was seen and what to change, and most failures are about the way a server presents the model and not about the
model: the way a request asks for thinking to be switched off, the field in which reasoning comes back, tool calls that
leak into the text, a context window set too small. Several have a setting, such as `AskJoobyThinkingDialect`.

Do not go further with a model that fails a blocking probe. The viability score of such a model is held at zero for that
reason.

### 2. Measure it against a model you trust

Run the [benchmark](Administering/ModelBenchmark.html) against the golden asks, a fixed set of questions with the tools
that should be called and the effort that is reasonable, and compare the result with a baseline run of the model you
have used until now. The baseline is what makes the figures mean anything: a score is the capability of the candidate
relative to it.

The pass rule is deliberately strict. An ask passes only if it stops in an acceptable way, every expected tool is
called, the tool and model call budgets are kept and the effort is proportionate. A model that reaches the right answer
by another route, or that explores for twenty calls where four will do, fails. That strictness makes the pass rate a
poor figure for ranking models on its own, and is why the viability score also counts how many of the expected tools
were called, how many calls were wasted, how reliably the result repeats and what each ask costs.

### 3. Read the score as a range, not a number

The score carries a band, and with a few dozen asks the band is wide. Two models whose bands overlap are, on this
evidence, the same; choose between them on what it costs to run them. Read the verdict of each role beside the score.

### 4. Try it where it will run

The benchmark runs against an endpoint and so measures the model as that endpoint serves it. A model served from a local
engine on a quantised copy can behave differently from the same model served by a hosted provider: tool calls are parsed
by the engine, reasoning is returned in whichever field the engine uses, and quantisation costs accuracy. Before relying
on a model, point a profile at the local server and run steps 1 and 2 again.

## Putting a model into use

Each of these is an Environment Variable, and each role has its own endpoint, model and key, so roles can differ. The
endpoint and key of the validator and of the analysis follow those of the chat model when they are left empty, but the
model names of both have a default of their own, so set them whenever the chat model is changed.

| Setting                                                                                | Meaning                                                                                                             |
|----------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------|
| `AskJoobyApiEndpoint`, `AskJoobyModel`, `AskJoobyApiKey`                               | The chat model, for the main agent and every specialist. The endpoint is a base address; the client adds the route. |
| `AskJoobyValidationApiEndpoint`, `AskJoobyValidationModel`, `AskJoobyValidationApiKey` | The validator and the guards that read its replies.                                                                 |
| `AskJoobyAiAnalysisApiEndpoint`, `AskJoobyAiAnalysisModel`, `AskJoobyAiAnalysisApiKey` | The audit analysis.                                                                                                 |
| `AskJoobyThinkingDialect` and the validation and analysis equivalents                  | How a request asks the model to think or not to, for the server in use.                                             |

Change one thing at a time, and use [Tuning](Administering/Tuning.html) to watch what it does to ordinary runs
afterwards: the run health grades and the number of tool calls show a struggling model before a user does.

## What the benchmark cannot tell you

* **It cannot tell you how a model will treat your data.** The asks run on demonstration data. A model that is good at
  the questions of the benchmark can still stumble on the oddities of a particular installation.
* **It is a snapshot of one set of questions.** It measures how well the model does these and says less about the ones
  that were not asked, which is why the benchmark is meant to grow with the capabilities of Ask Jooby.
* **It is not a security review.** Guards, approvals and permissions are enforced outside the model and do not depend on
  its size, but a model that follows instructions poorly is a different thing from one that has been tested against
  attack. See [AgentGuard](HowARunWorks/AgentGuard.html).
* **Long, constrained planning is the weak spot of models of every size.** Where a question needs that, expect it to be
  handled by sending out specialists, and expect the answer to be better for a good plan than for a bigger model.

## Where to read

| Page                                                               | Read it for                                                                                          |
|--------------------------------------------------------------------|------------------------------------------------------------------------------------------------------|
| [Model compatibility check](Administering/ModelCompatibility.html) | The probes, the verdict per role and what to change when one fails.                                  |
| [Model benchmark](Administering/ModelBenchmark.html)               | Running and comparing benchmarks, and how the viability score is made.                               |
| [Model recommendations](Administering/ModelRecommendations.html)   | The two supported models, their benchmark figures and where to run them.                             |
| [Settings and run limits](Administering/Settings.html)             | Every setting named above.                                                                           |
| [Tuning](Administering/Tuning.html)                                | Judging a change on ordinary use.                                                                    |
