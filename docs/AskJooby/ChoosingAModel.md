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

## The situation

The model that Ask Jooby was developed against is a large hosted model. It is very good, and for a platform that is
installed on a single host, often one with a modest graphics card or none, it is the wrong size. The memory of the card
is the constraint. Everything else, the price of a token included, is secondary to whether the model will load at all,
and then whether it answers quickly enough to be pleasant.

The question is therefore not which model is best. It is which is the smallest model that still drives the loop
properly, with how much loss, and how to know.

The suggested setup is `qwen/qwen3.8-27b` for every chat role, with reasoning off and the validator at temperature zero.
It runs on consumer grade hardware. The settings and the trade offs are on
[Model recommendations](Administering/ModelRecommendations.html). The rest of this page is about checking that choice, or
another, on your own server.

## Why a smaller model can be enough

Three properties of the design carry most of the weight.

1. **No specialist holds more than fifteen tools.** There are many hundreds of operations behind Ask Jooby, but a
   specialist sees a short, relevant list of them. Choosing the right one from fifteen is a far easier task than
   choosing from a thousand, and it is the part of the work that small models do well.
2. **The answer is in the tool result, not in the model.** Counts, totals, rankings and statistics are computed by the
   tools and handed back. The model reads and reports; it is not asked to compute or to remember the schema.
3. **Long jobs are waited for, not reasoned about.** A model is not asked to plan across dozens of dependent steps. The
   plan is short, specialists are sent out for parts of the work, and each does a few things.
   See [How a run works](HowARunWorks/index.html).

The published evidence agrees with the direction, with a caution. A study of small open weight models on a ladder of
tool use tasks (AgentFloor, 2026) found that small and mid sized models, from under one billion to about thirty billion
parameters, were sufficient for much of the short, structured tool use work, that the strongest of them matched a
frontier model overall, and that every model, large or small, was unreliable on long, constrained, multi step planning.
Short and structured is the shape of most of Ask Jooby. The study also found that a thinking mode could make a model
many times slower, and that the effect of a change of prompt was specific to the model rather than general. Both are
reasons to measure the model you intend to use and not to trust a table.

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

## How big, in memory

A model is stored as weights, and the memory needed is, roughly, the number of parameters multiplied by the number of
bytes each is stored in. At four bit quantisation, the usual choice for local use, that is a little over half a gigabyte
for every billion parameters. The cache for the context window comes on top, and the prompts of Ask Jooby are large (see
below), so leave headroom.

| Class of model                       | Approximate memory at four bits | Typical card |
|--------------------------------------|---------------------------------|--------------|
| 8 to 9 billion, dense                | 5 to 6 GB                       | 8 GB         |
| 14 billion, dense                    | about 9 GB                      | 12 to 16 GB  |
| 20 to 30 billion, mixture of experts | 12 to 20 GB                     | 16 to 24 GB  |
| 27 to 32 billion, dense              | 17 to 20 GB                     | 24 GB        |

These are approximations to plan with, not a guarantee, and the model card of the model you choose is the authority. One
feature is worth understanding: a mixture of experts model has a large total number of parameters, which sets the
memory, but only a small number are active for each token, which sets the speed. A model of thirty billion parameters
with three billion active needs the memory of a thirty billion model and generates at about the speed of a three billion
one. That makes this class the most promising for a host with little graphics memory, and the only one that has any hope
of a usable pace without a graphics card at all, where the weights live in ordinary memory.

## What a run costs a small model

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

## Finding out, in four steps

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
evidence, the same. When they are, take the smaller. The memory tier is not part of the score on purpose: the
recommendation picks the smallest model that clears the bar within each tier, and a card with less memory is a reason to
look at a smaller tier, not a reason for a lower score.

Read the verdict of each role beside the score. A model can score well and still fail the validator or the utility
format, and a deployment can fill those roles from a different model.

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
afterwards: the run health grades and the number of tool calls show a model that is too small before a user does.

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
| [Model recommendations](Administering/ModelRecommendations.html)   | The models measured, the smallest that clears the bar in each memory tier and the results behind it. |
| [Settings and run limits](Administering/Settings.html)             | Every setting named above.                                                                           |
| [Tuning](Administering/Tuning.html)                                | Judging a change on ordinary use.                                                                    |
