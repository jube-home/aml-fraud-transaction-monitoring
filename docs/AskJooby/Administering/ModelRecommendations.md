---
layout: default
title: Model recommendations
nav_order: 9
parent: Administering Ask Jooby
grand_parent: Ask Jooby
---

# Model recommendations

This page lists the models that were measured with the [model benchmark](ModelBenchmark.md), the model each memory tier
is best served by for each role, and the numbers behind the choice. The benchmark runs the golden asks against a model
and reports how much of the expected tool use it recovers, how correct its tool calls are, how many tokens it reads, how
long it takes, and a viability score against the baseline profile. Measure the model you intend to run with the
benchmark itself before relying on any figure here, because a figure is only true of the model, the provider and the
settings it was measured with.

## The suggested setup

Use `qwen/qwen3.8-27b` for main chat, validation and audit analysis, with reasoning off. One chat model is loaded and
serves every role, so Ask Jooby can run entirely on consumer grade hardware, with simple load balancing if any is needed
at all. The roles differ only in sampling temperature: the validator runs at 0, so that the same evidence gets the same
verdict, and the agents are left at the default of the server.

| Setting                                                             | Value                        |
|---------------------------------------------------------------------|------------------------------|
| `AskJoobyModel`, `AskJoobyValidationModel`, `AskJoobyAiAnalysisModel` | `qwen/qwen3.8-27b`           |
| `AskJoobyValidationApiEndpoint`, `AskJoobyAiAnalysisApiEndpoint`    | Empty, which follows chat    |
| `AskJoobyEnableThinking`, `AskJoobyValidationEnableThinking`, `AskJoobyAiAnalysisEnableThinking`, `AskJoobyPlanningCallThinking` | `False` |
| `AskJoobyValidationTemperature`                                     | `0.0`                        |
| `AskJoobyTemperature`                                               | Not set                      |

These are the shipped values, so a new installation that sets none of them runs this way. `qwen/qwen3.8-27b` passed the compatibility check for the main chat,
validator, utility and JSON step roles.

A local server names the model in its own way, so use the name it serves. It also usually needs a different reasoning
dialect from the OpenRouter one that ships: for vLLM set `AskJoobyThinkingDialect` to 6 (chat template arguments). The
validator and the audit analysis follow it. Run the [compatibility check](ModelCompatibility.md) against the server to
confirm that reasoning really is off.

### The trade offs

| Choosing this                        | Gives                                                                        | Costs                                                                                                                                              |
|--------------------------------------|------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------|
| One model for every role             | One model to hold in graphics memory, to serve and to watch.                 | The validator shares the blind spots of the model that wrote the answer, so it is less of an independent check than a second model would be. Validation calls also queue behind chat calls on the same server. |
| `qwen/qwen3.8-27b` for main chat     | Open weights on a 24 GB card, and more of the expected tool use than the hosted baseline (0.32 against 0.29). | About twice the tokens of the baseline, a longer median ask (38 s against 21 s) and lower tool correctness (73 against 100).                        |
| Reasoning off                        | The best tool recall of the four reasoning settings measured.                | No thinking pass before a hard, many step question.                                                                                                 |
| Temperature 0 for the validator only | Repeatable verdicts, with agents that can still vary their approach.         | Two runs of the same ask can take different routes.                                                                                                 |

The benchmark asks run with validation off, so the figures describe the main chat role. The validator role rests on the
compatibility check, which tests the format and the verdicts of the replies and not how many wrong answers are caught.
The figures were also measured on a hosted endpoint. A quantised copy on your own card can differ in accuracy and speed,
so run the [benchmark](ModelBenchmark.md) against it before relying on it.

### Hardware and load

The chat model needs about 17 to 20 GB at four bit quantisation, plus the cache for its context window. A 24 GB card
holds that with little to spare, so put the embedding and reranking models on a second small card, or check that all
three fit with the context window the compatibility check asks for. A 48 GB card, or a pair of 24 GB cards, gives room
for all three and for a larger cache.

One server answers for a small team: further requests wait their turn, and Ask Jooby limits how many runs each user and
each tenant may have at once (see [Settings and run limits](Settings.md)). If the wait grows too long, add a second
server with the same model behind a round robin load balancer. Every call carries its whole conversation, so no server
has to remember anything, although keeping one conversation on one server makes better use of its prompt cache.

## What the figures mean

* **Tool recall** is the share of the tools an ask is expected to use that the model actually called, over the asks both
  runs completed.
* **Tool correctness** is the share of its tool calls that were well formed and accepted.
* **Tokens** are the thousands of tokens read and written for one ask. The platform sends the conversation, the tool
  catalogue and the evidence on every call, so reading dominates and output is under two per cent of the total.
* **Latency** is the median time to finish one ask.
* **Viability** is a score from 0 to 100 against the baseline profile, with the 95 per cent band the number of asks
  allows. It weighs tool recall, tool correctness, reliability, token efficiency and latency, and a failed blocking
  compatibility probe scores 0. A score of 100 means as good as the baseline on every measure; the band is wide while a
  run holds few asks.

A run of fewer than the minimum number of asks is labelled as having too few asks and its band is wide. When the
baseline is weak or incomplete, the score is shown on absolute values of tool correctness and reliability and says so.

## The recommendation by memory tier

The tiers are the graphics memory the model needs: 8 GB, 16 GB and 24 GB.

| Role           | 8 GB                          | 16 GB            | 24 GB                       |
|----------------|-------------------------------|------------------|-----------------------------|
| Main chat      | `mistralai/ministral-8b-2512` | `qwen/qwen3-14b` | `qwen/qwen3.8-27b`          |
| Validation     | `mistralai/ministral-8b-2512` | `qwen/qwen3-14b` | `qwen/qwen3.8-27b`          |
| Audit analysis | `ibm-granite/granite-4.2-8b`  | `qwen/qwen3-14b` | `qwen/qwen3.8-27b`          |

The 24 GB column is the suggested setup above. Where a second model can be served as well, for example on a hosted
endpoint, `google/gemma-4-26b-a4b-it` for validation and audit analysis gives a check that is independent of the chat
model. Every model recommended here is published with open weights.

Reasoning stays off for every role. Switching reasoning on for the whole run, or only for the first model call that
writes the plan, did not improve tool recall for `qwen/qwen3.8-27b` and cost more tokens or time, so the shipped default
is reasoning off with the OpenRouter reasoning dialect, which is the dialect that can switch it off on that provider.

Both 16 GB and 8 GB recommendations are the best measured fit and not an endorsement of quality: every model measured
recovers a minority of the expected tool use, the hosted baseline included. The larger the model, the more of it is
recovered, and a model that is not large enough to recover most of the expected tools still answers simple asks well.

## The models measured

The hosted baseline is `deepseek/deepseek-v4.1-flash`. Every figure below is over the asks all of the runs completed,
with reasoning off.

| Model                                     | Tool recall | Tool correctness | Tokens per ask (thousands) | Median latency (s) |
|-------------------------------------------|-------------|------------------|----------------------------|--------------------|
| `deepseek/deepseek-v4.1-flash` (baseline) | 0.29        | 100              | 207                        | 21                 |
| `qwen/qwen3-14b`                          | 0.19        | 100              | 48                         | 17                 |
| `qwen/qwen3.5-9b`                         | 0.23        | 85               | 307                        | 30                 |
| `mistralai/ministral-8b-2512`             | 0.26        | 88               | 343                        | 37                 |
| `nvidia/nemotron-3-nano-30b-a3b`          | 0.16        | 100              | 91                         | 7                  |
| `qwen/qwen3.5-35b-a3b`                    | 0.26        | 100              | 237                        | 26                 |
| `qwen/qwen3-30b-a3b-instruct-2507`        | 0.23        | 100              | 211                        | 36                 |
| `deepseek/deepseek-v4.1-flash-1017`       | 0.29        | 86               | 274                        | 28                 |
| `qwen/qwen3.8-27b`                        | 0.32        | 73               | 416                        | 38                 |
| `deepseek/deepseek-v4-flash-0731`         | 0.39        | 100              | 329                        | 37                 |
| `qwen/qwen3.6-35b-a3b`                    | 0.29        | 65               | 388                        | 43                 |
| `google/gemma-4-26b-a4b-it`               | 0.16        | 96               | 142                        | 17                 |
| `qwen/qwen3.5-27b`                        | 0.29        | 90               | 338                        | 44                 |
| `liquid/lfm-2.5-24b-a2b`                  | 0.23        | 19               | 471                        | 75                 |
| `deepseek/deepseek-v4-flash`              | 0.32        | 68               | 466                        | 53                 |
| `ibm-granite/granite-4.2-8b`              | 0.32        | 57               | 683                        | 74                 |

Reading the table:

* The Flash versions of DeepSeek are shown beside the smaller models so the cost of going small can be read off.
  `deepseek/deepseek-v4-flash-0731` recovers the most tool use of any model. `qwen/qwen3.8-27b` recovers more than the
  baseline, at about twice the tokens, and with a lower tool correctness.
* `qwen/qwen3-14b` and `nvidia/nemotron-3-nano-30b-a3b` read far fewer tokens and answer faster than every other model,
  because they make few tool calls; the same few calls are the reason their recall is the lowest.
* `liquid/lfm-2.5-24b-a2b` fails the validator role and has the lowest tool correctness; `mistralai/ministral-8b-2512`
  fails the utility role of the compatibility check. Neither should be given that role.
* Several models tried did not pass the compatibility check for main chat and are not listed:
  `nvidia/nemotron-3.5-lightning` and `qwen/qwen3-coder-30b-a3b-instruct`.
* Models that hold their weights outside graphics memory, such as `nvidia/nemotron-3-super-120b-a12b` and
  `qwen/qwen3-next-80b-a3b-instruct`, are outside the scope of this page.
* Hybrid models with linear attention or Mamba layers are cheaper in the memory their context takes, and that did not
  show up as fewer tokens read or faster answers in these runs: the platform sends the same conversation to every model,
  and `nvidia/nemotron-3-nano-30b-a3b` was fast because of how few calls it made.

## Reasoning for the lead model

`qwen/qwen3.8-27b` was run four ways over the same asks.

| Setting                                         | Tool recall | Tool correctness | Tokens per ask (thousands) | Median latency (s) |
|-------------------------------------------------|-------------|------------------|----------------------------|--------------------|
| Reasoning off                                   | 0.32        | 73               | 416                        | 38                 |
| Reasoning on the first call only, medium effort | 0.19        | 69               | 232                        | 36                 |
| Reasoning on the first call only, high effort   | 0.29        | 84               | 317                        | 31                 |
| Reasoning on for every call                     | 0.23        | 68               | 299                        | 33                 |

None of the reasoning settings beat reasoning off on tool recall. Reasoning on the first call only reads fewer tokens at
medium effort and recovers less, so it is not recommended. Reasoning is left off.

## The ceiling

Every model measured recovers under 40 per cent of the expected tool use, the hosted baseline 29 per cent. The golden
asks expect a certain set of tools to be called and a model that reaches the answer by another route, or that answers
without a tool, is counted as having missed them. A model is not penalised for answers that are right by another route
in the viability score only to the extent that it affects tool correctness and reliability, so read tool recall as how
closely a model follows the expected route and not as how often it is right.

The asks about processes cannot be completed in a benchmark environment that has no process engine, which lowers every
model's recall equally.

## Embedding and reranking

The shipped defaults embed with `baai/bge-m3` and rerank with `qwen/qwen3-reranker-0.6b`, both through the OpenRouter
endpoint. The Qwen reranker scores from 0 to 1, where the BGE rerankers score logits that can be negative, so
recalibrate the reranker floor settings before setting either of them.

### Serving the Qwen reranker with vLLM

`Qwen/Qwen3-Reranker-0.6B` is published as a language model that scores a passage by comparing the words "yes" and
"no", unlike an encoder reranker such as `BAAI/bge-reranker-v2-m3`. vLLM has to be told this:

```
vllm serve Qwen/Qwen3-Reranker-0.6B \
  --runner pooling \
  --hf-overrides '{"architectures":["Qwen3ForSequenceClassification"],"classifier_from_token":["no","yes"],"is_original_qwen3_reranker":true}' \
  --chat-template qwen3_reranker.jinja \
  --max-model-len 2048
```

`qwen3_reranker.jinja` is in the vLLM repository under `examples/pooling/score/template`. Set
`AskJoobyRerankerApiEndpoint` to the full address of the rerank route, such as `http://reranker:8000/v1/rerank`, and
`AskJoobyRerankerModel` to the name the server gives the model.

* **Give it an instruction.** The model follows a one line instruction about the task, and a domain instruction can
  improve its ranking. Ask Jooby sends only the query and the passages, so put the instruction in the template, in place
  of its default "Given a web search query, retrieve relevant passages that answer the query". For example: "Given a
  question about fraud and anti money laundering transaction monitoring in Jube, retrieve documentation passages that
  answer it".
* **Cap the length.** The model accepts about 32 thousand tokens, but a query with one passage needs far fewer, because
  `AskJoobyRagMaxCandidateCharacters` cuts each passage to 3500 characters. A limit of 1024 to 2048 tokens keeps the
  reranker from taking graphics memory that the context cache of the chat model needs. Use 2048 unless the passages are
  cut shorter.
* **Share the card deliberately.** Each vLLM server reserves its own share of the memory of a card. Give each a share
  with `--gpu-memory-utilization` when more than one runs on the same card.

A reranker that fails, or takes longer than 10 seconds, does not stop a search: the retrieval order is used and a warning
is written to the log. Watch for that warning after moving the reranker.
