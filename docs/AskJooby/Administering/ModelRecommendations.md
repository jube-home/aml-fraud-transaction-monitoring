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
| Validation     | `mistralai/ministral-8b-2512` | `qwen/qwen3-14b` | `google/gemma-4-26b-a4b-it` |
| Audit analysis | `ibm-granite/granite-4.2-8b`  | `qwen/qwen3-14b` | `google/gemma-4-26b-a4b-it` |

The shipped defaults are the 24 GB column: `AskJoobyModel` is `qwen/qwen3.8-27b`, and `AskJoobyValidationModel` and
`AskJoobyAiAnalysisModel` are `google/gemma-4-26b-a4b-it`. Every model recommended here is published with open weights.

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
