---
layout: default
title: Model Benchmark
nav_order: 7
parent: Administering Ask Jooby
grand_parent: Ask Jooby
---

# Benchmarking a model against the golden asks

The [compatibility check](ModelCompatibility.md) says whether a model can run Ask Jooby at all. The benchmark says how
well it does it. It runs the golden asks, the corpus of questions Ask Jooby is expected to answer with the tools it is
expected to call, against the model of a profile, and scores every ask.

## Starting a benchmark

On the runs step of a profile choose the benchmark. The form asks for the capability areas or the asks to run (all by
default), how many times to repeat each ask, and the confirmation that the prompts leave the platform and spend tokens.
A run is bounded by these settings, each of which is a [platform setting](../../Concepts/EnvironmentVariables/index.md):
the most asks, the most tokens, the most repeats, the token budget, model calls and seconds of one ask, the seconds of
one probe call, the provider errors in a row that stop a run, the seconds waited before a retry, the most runs waiting
at once and the share of the baseline pass rate the main chat role must reach.

A run is carried out by a background job. It can be cancelled while pending or running and keeps the asks already
scored. A run whose node shuts down goes back to the queue and carries on from what it had recorded. A benchmark that finds the
application has been upgraded in the meantime fails instead, so that one run never mixes two builds. It stops with a cause: completed, budget exhausted, cancelled, endpoint unavailable, stale after a node was
lost or failed. A run asks that the platform is not on hold, and waits while it is.

## What is scored

Every ask is run through the real agent with the model of the profile and scored against the golden ask: the tools
called against the tools expected, the calls that were not wanted, any write call that was not expected, the tokens, the
model calls, the time and how it ended. An ask that is lost to a provider error is classified by kind (rate limit,
quota, transport, timeout, server, content filter) and is counted apart. It is not data about the model, and it is left
out of the pass rate.

The record of a run shows, overall and per capability area, tool recall, wasted calls per ask, unexpected write calls,
tokens and time per ask, the flake rate across repeats, the asks lost to errors by kind and, when the profile has
prices, the cost.

## Measuring how an endpoint holds up under load

A load sweep says how fast an endpoint answers when several requests arrive at once. It says nothing about whether the
answers are good, and it needs neither a compatibility check nor the demonstration data.

On the runs step of a profile choose the load sweep and give two figures: the most requests in flight (16 by default, up
to 64) and the prompt size in tokens (20,000 by default, from 1,000 to 100,000). The sweep steps through 1, 4, 8, 16, 32
and 64 requests in flight, up to the number chosen, sending twice that many requests at each level and never fewer than
four. Each request is a synthetic prompt of about the size asked for, with reasoning off, and asks for 300 tokens of
reply. No record, document or question from the platform is sent.

| Column                    | Meaning                                                                             |
|---------------------------|-------------------------------------------------------------------------------------|
| In flight                 | The requests held open at once.                                                     |
| Requests, errored         | How many were sent, and how many failed or timed out. Failures are not timed.       |
| First token, median, 95th | The wait before the reply starts, which is mostly the reading of the prompt.        |
| Median, 95th percentile   | The time to the whole reply.                                                        |
| Output tokens per second  | Everything the level produced divided by the time it took. The throughput of a box. |

Each request has a new prompt, so nothing is served from the prompt cache and the figures are the cautious end. In use,
the part of a conversation already seen is cheaper. Read the sweep for the level at which the wait becomes longer than
users will accept: beyond it, more users mean queueing. A turn makes several calls one after another, so it takes several
times as long as one request here.

A sweep spends tokens: with the defaults about 1.2 million in, more at higher levels or longer prompts. It stops at the
token budget of a run, and stops as failed when a whole level gets no answer. To compare two sets of hardware, use the
same two figures on both.

## Comparing models

The compare step puts runs side by side with the compatibility result of each. A row is marked when its corpus or
documentation build differs from the baseline run, because such figures are not comparable. For every role and memory
tier the page recommends the smallest model that clears the bar; the main chat role must reach the configured share of
the tool recall of the baseline run, and the validator and utility roles need only the compatibility verdict. The
comparison can be exported as CSV and drawn as charts.

## The viability score

The viability score is one figure for capability relative to the baseline run, 100 being the baseline. It is shown next
to the verdicts per role, never in place of them, and it is computed from the stored results each time it is read, so a
change of weights does not need a run again.

* A blocking compatibility probe that failed holds the score at zero and names the probes.
* Without a baseline run there is no score, and the page says so.
* Each component is the candidate as a ratio of the baseline, between 0 and 100: it never exceeds the baseline.
* The components and weights of version 1:

| Component        | Weight | Taken from                                                                                                                   |
|------------------|--------|------------------------------------------------------------------------------------------------------------------------------|
| Tool recall      | 50     | The share of the expected tools that were called.                                                                            |
| Tool correctness | 20     | Tool recall, reduced by wasted calls and by unexpected write calls.                                                          |
| Reliability      | 15     | One less the flake rate across repeats, and one less the share of asks lost to provider errors.                              |
| Efficiency       | 10     | Tokens per ask and wasted calls per ask, against the baseline.                                                               |
| Latency          | 5      | The median time of an ask, against the baseline. Left out, with the weights of the rest scaled, when either run has no time. |

* The score is shown with a band, for example 74 (68-80): the Wilson interval of the tool recall carried through the
  score. With fewer than 20 scored asks the band is shown with a note that there are too few asks.
* The memory tier is not part of the score. The smallest model that clears the bar in a tier is chosen by the
  recommendation, not by the score.

## Asking Jooby

Landlord users can ask Jooby to start a benchmark, read its asks and summary, compare runs and cancel a run. The summary
and the comparison carry the viability score.
