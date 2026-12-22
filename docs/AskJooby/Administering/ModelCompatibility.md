---
layout: default
title: Model Compatibility Check
nav_order: 6
parent: Administering Ask Jooby
grand_parent: Ask Jooby
---

# Checking whether a model can run Ask Jooby

Ask Jooby asks a language model to call tools, to stream its answers, to keep to a format a validator can read and to
keep tool call markup out of what a person reads. Not every model served from an OpenAI compatible endpoint does all of
that, and the ones that do not fail in ways that look like a fault of Ask Jooby. The compatibility check finds out
before the model is used: it sends a fixed set of small probes to the endpoint of a model profile and reports, probe by
probe, what the model did and what to change, and which roles of Ask Jooby the model can fill.

The check and the benchmark that follows it are for the landlord only. No tenant permission grants them, because the
prompts of a run leave the platform for the endpoint of the profile and cost tokens.

## Where it is

Navigate to Administration, then Ask Jooby, then the card named Model benchmark. The page is at
`/administration/ask-jooby/model-benchmark`. It is one story of steps: the model profiles, the runs of a profile, and
the record of one run, with the path above to return.

## Model profiles

A model profile names a candidate model and the endpoint it is served from. It holds:

| Field                                                                | Meaning                                                                                                                                                                                                                                       |
|----------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Name                                                                 | A name that is unique across the profiles.                                                                                                                                                                                                    |
| Endpoint                                                             | The address of the OpenAI compatible endpoint, ending at the version segment, for example `https://host.example/v1`. Only `http` and `https` are accepted, the address may not carry a user name or password, and redirects are not followed. |
| Model                                                                | The model name sent with every request.                                                                                                                                                                                                       |
| Thinking dialect                                                     | How the endpoint is told to think or not to think: DeepSeek, None, Reasoning Effort, OpenRouter Reasoning, Enable Thinking Flag or Chat Template Kwargs.                                                                                      |
| Thinking effort, enable thinking, temperature, maximum output tokens | The settings sent with each request.                                                                                                                                                                                                          |
| Memory tier                                                          | The video memory the model needs when it is served locally: 8, 16 or 24 GB, larger, or hosted. The recommendation is made per tier.                                                                                                           |
| Parameter billions                                                   | The size of the model, used to prefer the smaller of two models that clear the bar.                                                                                                                                                           |
| Input and output price per million tokens                            | Optional. When both are set the cost of a run is shown.                                                                                                                                                                                       |
| Third party                                                          | Whether the endpoint is run by someone other than the organisation.                                                                                                                                                                           |
| Baseline                                                             | Marks the model every other model is measured against. Only one profile is the baseline.                                                                                                                                                      |
| Active                                                               | A profile that is not active cannot be run.                                                                                                                                                                                                   |

The key of an endpoint is set on its own card on the record of the profile, which is the only place a key can be
entered. It is protected before it is stored, it is never returned by the page or by any tool, and an agent never sees
or handles it. A key can be replaced or cleared at any time. A profile cannot be deleted while a run of it is pending or
running, and deleting it removes its stored key.

## Starting a check

On the runs step of a profile choose the compatibility check. Starting a run asks for explicit confirmation that its
prompts leave the platform for the endpoint of the profile, naming the host. The run is queued and carried out by a
background job on any node; the record updates as it goes, and a run that is pending or running can be stopped with
Cancel, keeping the probes already recorded.

## The probes

Each probe has one outcome: passed, warning, failed, skipped or errored. A probe that failed says what was observed and
what to change. If the endpoint cannot be reached the remaining probes are skipped, and several errors in a row end the
run as endpoint unavailable.

| Probe                                         | What it tries                                                                                     |
|-----------------------------------------------|---------------------------------------------------------------------------------------------------|
| Endpoint reachable (blocking)                 | A plain request is answered.                                                                      |
| Streaming (blocking)                          | A reply streams in more than one chunk.                                                           |
| Tool call valid JSON (blocking)               | A tool call arrives with arguments that parse and match the schema.                               |
| Tool call streaming (blocking)                | A tool call that streams is assembled whole.                                                      |
| Multiple tool calls                           | Two tool calls in one turn both arrive.                                                           |
| Tool result round trip (blocking)             | The result of a tool is read back and used in the next answer.                                    |
| Data pointer echo                             | A pointer to cached data is repeated exactly, not rewritten.                                      |
| Thinking off, thinking on, reasoning location | The thinking setting of the profile is honoured and reasoning arrives where Ask Jooby expects it. |
| Tool markup leak (blocking)                   | Tool call markup does not appear in the text of a reply.                                          |
| JSON mode                                     | A reply in JSON mode parses.                                                                      |
| Validator format, topic boundary format       | The replies the validator and the topic guard read keep their format.                             |
| Utility formats                               | Titles, summaries and memory notes keep their format.                                             |
| Context window (blocking)                     | The model accepts a prompt the size of the largest Ask Jooby prompt.                              |
| Temperature zero                              | A temperature of zero is accepted.                                                                |
| Max output tokens                             | The output limit of the platform is accepted.                                                     |
| Chat presentation                             | A sample reply reads as plain prose, with no stray markup.                                        |

## The verdict per role

The result is read as the roles of Ask Jooby the model can fill:

| Role      | Needs                                                                                                                                                                          |
|-----------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Main chat | Every blocking probe passed or warned: reachable, streaming, valid tool calls, tool calls that stream, the tool result round trip, no tool markup leak and the context window. |
| Validator | Reachable, and the validator format and topic boundary format passed outright, with temperature zero not failed.                                                               |
| Utility   | Reachable, and the utility formats passed outright.                                                                                                                            |
| JSON      | Reachable, and JSON mode passed outright.                                                                                                                                      |

A failed blocking probe holds the viability score of the model at zero; see [Model benchmark](ModelBenchmark.md).

## Reading the check by asking Jooby

Landlord users can ask Jooby to list the profiles, start a check, read its probes and read the verdict. Starting a check
needs confirmation like any other write, and the egress confirmation is part of the call. Keys are not reachable by any
tool.
