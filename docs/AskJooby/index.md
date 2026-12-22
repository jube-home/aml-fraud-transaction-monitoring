---
layout: default
title: Ask Jooby
nav_order: 6
has_children: true
---

# Ask Jooby

Ask Jooby is the conversational assistant of the platform: a layer of agents over the Jube services. You ask in your own
words, it plans, searches the documentation, reads the data you are permitted to read, and proposes changes that wait
for your approval. It never does more than the person asking is permitted to do.

## The situation it addresses

An analyst or administrator has a question that takes several screens to answer, or a piece of configuration that takes
several steps to build. Ask Jooby does the reading and drafting, shows how it arrived at its answer, and leaves the
decisions with the person.

## Switching it on

Ask Jooby is switched on by the `EnableAskJooby` Environment Variable and needs a chat model: an API key
(`AskJoobyApiKey`) against any OpenAI compatible endpoint (`AskJoobyApiEndpoint`, `AskJoobyModel`), with embedding and
reranking settings for the documentation search. All are listed
in [Environment Variables](../Concepts/EnvironmentVariables/index.md). Using it requires permission 65.

## Where to read

| Section                                           | Read it for                                                                                        |
|---------------------------------------------------|----------------------------------------------------------------------------------------------------|
| [Using Ask Jooby](Using/index.md)                 | Conversations, attachments, approvals and limits, what it can and cannot do, and a worked example. |
| [How a run works](HowARunWorks/index.md)          | Routing, planning, delegation, staying on trail, run health, waiting for jobs and the guards.      |
| [Tools](Tools/index.md)                           | SQL, research and memory, data pointers, charts, R scripts and the other tools.                    |
| [Administering Ask Jooby](Administering/index.md) | Settings, conversations and runs, prompt additions and tuning.                                     |
| [Choosing a model](ChoosingAModel.md)             | Why a smaller model can be enough, how to check and measure one, and how to put it into use.       |
| [Agent Hierarchy](AgentHierarchy/index.md)        | Every agent and every tool it holds, the orchestration runtime and the tool inventory.             |
| [RAG Corpus](RagCorpus/index.md)                  | How the documentation and code Ask Jooby searches are made, loaded and maintained.                 |

## Words used on these pages

| Word            | Meaning                                                                                            |
|-----------------|----------------------------------------------------------------------------------------------------|
| Run             | One message and everything Ask Jooby does to answer it, with the tree of specialists it sends out. |
| Jooby           | The main agent that you talk to.                                                                   |
| Joobrik         | A specialist agent that Jooby sends out for part of a run.                                         |
| Stable          | A domain of specialists under one supervisor.                                                      |
| Pasture         | The searchable documentation and code corpus.                                                      |
| Bite            | One passage of the Pasture.                                                                        |
| Salt Lick       | Ask Jooby's memory.                                                                                |
| Hoofprints      | Past conversations that can be searched.                                                           |
| Chewing the cud | Searching a conversation that has been summarised.                                                 |
