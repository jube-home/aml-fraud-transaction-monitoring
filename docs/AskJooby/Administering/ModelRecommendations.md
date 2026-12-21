---
layout: default
title: Model recommendations
nav_order: 9
parent: Administering Ask Jooby
grand_parent: Ask Jooby
---

# Model recommendations

Ask Jooby supports two models: **DeepSeek V4.1 Flash** and **Qwen 3.8 27B**. Both are published with open weights. They
were chosen after measuring a range of models with the [model benchmark](ModelBenchmark.md), and both can be defended.

## Choosing, kept simple

**Use what your market already offers, and pay as little as you can for an answer that does the job.**

* **Somebody hosts it for you:** DeepSeek V4.1 Flash, which costs less for each question.
* **You must run it yourself:** Qwen 3.8 27B, which fits on cards you can buy.

Jube ships set to Qwen 3.8 27B through OpenRouter, so that an installation can move to its own hardware without
changing model. To use DeepSeek, set `AskJoobyModel`, `AskJoobyValidationModel` and `AskJoobyAiAnalysisModel` to
`deepseek/deepseek-v4.1-flash`.

## The benchmark

The [golden asks](ModelBenchmark.md) are questions a person would put to Ask Jooby, each with the tools it should use. These
figures are 32 of them, each asked three times, so 96 answers a model, run through OpenRouter on 19 December 2026 with
reasoning off. DeepSeek V4.1 Flash is the baseline the score is measured against.

| Measure                                   | DeepSeek V4.1 Flash | Qwen 3.8 27B |
|-------------------------------------------|---------------------|--------------|
| Viability score (range)                   | 100 (89 to 100)     | 89 (78 to 89)|
| Expected tools used                       | 0.42                | 0.43         |
| Wasted tool calls for each question       | 7.4                 | 11.0         |
| Answers passing every rule, of 96         | 8                   | 6            |
| Questions passing on some repeats only    | 16%                 | 6%           |
| Errors                                    | 0                   | 0            |
| Unexpected writes                         | 0                   | 0            |
| Tokens for each question                  | 183,000             | 317,000      |
| Median time to answer                     | 19 s                | 31 s         |
| Nine in ten answered within               | 53 s                | 84 s         |
| Cost for each question, list price (US$)  | 0.010               | 0.023        |

* **Both do the job, by much the same route.** Each used the expected tools about as often as the other.
* **DeepSeek is cheaper and quicker.** It read less and wasted fewer calls.
* **Qwen is more consistent**, and it is the one you can run on your own cards.
* **The pass rule is strict on purpose.** An answer passes only if every expected tool was called within the call and
  effort budgets, so a good answer reached another way does not pass. Read the pass count beside the other measures,
  not as the share of answers that are right.

Times and prices are those of a hosted service on one day, and the score carries a wide range at this number of
questions. Run the [benchmark](ModelBenchmark.md) on the service you will actually use.

## Where to run it

In order of preference:

1. **A hosted service already available in your market.** Nothing to buy or run.
2. **A rented GPU server in your own country's cloud region**, running Qwen, where no hosted service is permitted.
3. **A server in your own cupboard, only if you must.**

Jube needs an OpenAI compatible address and a fixed key for chat, embedding and reranking. Only OpenRouter has been
measured, so run the [compatibility check](ModelCompatibility.md) and the [benchmark](ModelBenchmark.md) against any
other service. A provider that issues only short lived tokens needs a gateway in front.

### What is on offer

**Serverless is the normal case.** On 19 December 2026 OpenRouter listed 31 endpoints for DeepSeek V4.1 Flash and 24
for Qwen 3.8 27B, run by about two dozen companies each, at input prices from 0.03 to 0.58 US dollars a million tokens.
Most of those companies can also be bought from directly. Listings change often, so check before relying on any of this.

| Where                  | Where to start                                                                                                  |
|------------------------|-----------------------------------------------------------------------------------------------------------------|
| No residency rule      | OpenRouter, or any of the providers it lists.                                                                   |
| United States          | Most of the providers listed are American, several declaring United States data centres.                        |
| European Union         | OpenRouter's EU address (business plan) lists DeepSeek V4.1 Flash. Some providers declare Finnish data centres, and Nebius, based in the Netherlands, serves Qwen 3.8 27B. |
| Singapore              | Alibaba Cloud serves both models. Confirm where processing happens.                                             |
| Indonesia              | AWS Bedrock in Jakarta serves DeepSeek V3.2 and V3.1 and several Qwen3 models in region. Alibaba Cloud Model Studio lists no Indonesian region. |
| India                  | AWS Bedrock in Mumbai serves earlier models in region; Azure lists DeepSeek V4 Flash, processed globally.       |
| Middle East            | Azure lists DeepSeek V4 Flash from the UAE, processed globally.                                                 |

A provider's home country and declared data centres do not say where one model is processed. Before signing, confirm
that (including overflow), what is retained (prompts, logs, safety records and prompt cache) and exactly which model
version and quantisation is served. Where the only service in country carries an earlier model, that model is simply
another challenger: run the compatibility check and the benchmark against it.

### Cost and utilisation

A hosted service charges for what you use; your own box costs much the same busy or idle. As an illustration only, a
four card box at 8,000 US dollars written off over three years, with power, is about 4,000 dollars a year. Against Qwen
at list price it has to answer about 700 benchmark sized asks every working day to break even, about 135 where the hosted
price is five times higher and about 70 at ten times. Whether four cards can carry the first of those has not been
measured. A typical recorded turn reads about a tenth as much as a benchmark ask, so break even takes about ten times as
many turns. **Run your own because you must, or because you will keep it busy.**

### If it must be your own server

* **Cards.** One machine with 4 AMD Radeon AI PRO R9700 cards (32 GB each) holds two copies of Qwen, two cards to a copy.
  The `bge-m3` embedding model and the reranker fit together in one 32 GB card; lower `--gpu-memory-utilization` for the
  chat model where they share.
* **Serving.** Use vLLM, which batches the requests of many users; Ollama suits one person on a desktop. Pin the ROCm and
  vLLM versions you measured.
* **Load balancing.** All calls come from the Jube servers, so balancing by client address does not spread them. Route by
  the start of the prompt, such as with the prefix aware routing of the vLLM production stack, so the prompt cache is
  reused.
* **Users.** No concurrent user figure is given, because it has not been measured. Run a
  [load sweep](ModelBenchmark.md#measuring-how-an-endpoint-holds-up-under-load) and set the tenant run limit to what it
  shows (see [Settings and run limits](Settings.md)).
* **DeepSeek** is only worth hosting where a data centre GPU server with around 320 GB of graphics memory or more is
  already there. Its backbone alone is 552 billion parameters and no minimum hardware is published.

## Settings

| Setting | Value as shipped |
|---|---|
| `AskJoobyModel`, `AskJoobyValidationModel`, `AskJoobyAiAnalysisModel` | `qwen/qwen3.8-27b` |
| `AskJoobyValidationApiEndpoint`, `AskJoobyAiAnalysisApiEndpoint` | Empty, which follows chat |
| `AskJoobyEnableThinking`, `AskJoobyValidationEnableThinking`, `AskJoobyAiAnalysisEnableThinking`, `AskJoobyPlanningCallThinking` | `False` |
| `AskJoobyValidationTemperature` | `0.0` |
| `AskJoobyTemperature` | Not set |

One chat model serves every role. Reasoning stays off: switching it on did not improve tool use in testing and cost
more. A local server names the model in its own way, so use the name it serves, and for vLLM set
`AskJoobyThinkingDialect` to 6 (chat template arguments).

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
