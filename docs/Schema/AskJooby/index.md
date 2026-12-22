---
layout: default
title: Ask Jooby Tables
nav_order: 5
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Ask Jooby Tables

Ask Jooby conversations, messages, memory, runs, tool calls, costs, settings and the retrieval corpus. The Ask Jooby area of the database schema has 40 tables.

## Ask Jooby table list

- [AskJoobyAgentGuardRejection](AskJoobyAgentGuardRejection.md): One AgentGuard rule firing against this conversation, recorded whether the rule blocked the turn outright or only redacted part of it: the chat widget and the thrown exception already say so to whoever is in the conversation at the time, but neither persists anywhere, so a deployment asking how often its guardrails actually fire, and on what, had no record to ask it of.
- [AskJoobyAgentGuardRule](AskJoobyAgentGuardRule.md): One configurable row per AgentGuard rule, read by AskJoobyInjectionGuard.ResolveRule to decide whether that rule is enabled (and, for the two topic-boundary rules, what topics it should judge against).
- [AskJoobyAnalyticsInstance](AskJoobyAnalyticsInstance.md): An Advanced Analytics configuration attached to one entity analysis model: the unit a trained model and its training runs hang from, named and switched on or off independently of the model itself.
- [AskJoobyAnalyticsInstanceVersion](AskJoobyAnalyticsInstanceVersion.md)
- [AskJoobyAnalyticsTrainedModel](AskJoobyAnalyticsTrainedModel.md): A trained Advanced Analytics model, of the kind named in Kind, belonging to one AskJoobyAnalyticsInstance.
- [AskJoobyAnalyticsTrainedModelVersion](AskJoobyAnalyticsTrainedModelVersion.md): One fitted version of an Advanced Analytics model, carrying the serialised model, its variables, its metrics and its calibrator as JSON, and naming the training run that produced it.
- [AskJoobyBenchmarkAskResult](AskJoobyBenchmarkAskResult.md): One golden ask run in a benchmark run, once per repeat: whether it passed, what the model did against what was expected, and what it cost.
- [AskJoobyBenchmarkInstance](AskJoobyBenchmarkInstance.md): One queued, running or finished compatibility check or benchmark run of a model profile.
- [AskJoobyBenchmarkLoadResult](AskJoobyBenchmarkLoadResult.md): One concurrency level of a load sweep: how long requests of one size took and how much the endpoint produced while that many were in flight.
- [AskJoobyBenchmarkProbeResult](AskJoobyBenchmarkProbeResult.md): One compatibility probe of a check run: what it observed against the candidate model and whether it passed, warned or failed.
- [AskJoobyCompaction](AskJoobyCompaction.md): The record of a conversation being compacted: what the compacted span said before and after, how many messages and characters it covered, how long it took, and the embedding that makes the original text searchable afterwards.
- [AskJoobyConversation](AskJoobyConversation.md): One Ask Jooby conversation, owned by a tenant and a user.
- [AskJoobyDataCache](AskJoobyDataCache.md): Tabular tool results held out of the model's context and addressed by PointerKey.
- [AskJoobyEmbeddingCall](AskJoobyEmbeddingCall.md)
- [AskJoobyEndpointFee](AskJoobyEndpointFee.md): Per-kind token pricing for everything that bills per token -- chat completions and embeddings alike.
- [AskJoobyErrata](AskJoobyErrata.md): Superseded by AskJoobyPromptAddition, which is per tenant, versioned and edited in the application.
- [AskJoobyFile](AskJoobyFile.md): Files attached to a conversation or produced by it, with the bytes in Object.
- [AskJoobyMemory](AskJoobyMemory.md): The Salt Lick: durable memories the assistant or a user has laid down, each with a scope, a kind and an embedding so it can be recalled semantically.
- [AskJoobyMessage](AskJoobyMessage.md): One message in a conversation, with its role, its content and an embedding for semantic search.
- [AskJoobyModelCall](AskJoobyModelCall.md): One call to a language model within a run, with the model used, the tokens in and out, why it stopped, and how long it took to first chunk and in total.
- [AskJoobyModelProfile](AskJoobyModelProfile.md): One candidate model on one endpoint that the Model Benchmark page can check for compatibility and benchmark against the Ask Jooby golden asks.
- [AskJoobyOpenCorporatesCall](AskJoobyOpenCorporatesCall.md): One OpenCorporatesTool call made against the configured KYB/UBO provider (see IOpenCorporatesClient, EnableOpenCorporates) -- Query is exactly what was sent (a name, a jurisdiction/company number pair, or a UBO search term), ResponseJson is the provider's own response verbatim.
- [AskJoobyPromptAddition](AskJoobyPromptAddition.md): A piece of standing guidance a tenant has added to what Ask Jooby is told, in the tenant's own words.
- [AskJoobyPromptAdditionVersion](AskJoobyPromptAdditionVersion.md): The append only history of every change made to a prompt addition: one row per save, retirement, deletion and revert, holding the whole addition as it stood after the change, with who made it, when, and the optional note they gave.
- [AskJoobyRagChunk](AskJoobyRagChunk.md): The retrieval corpus: documentation and source chunked for search, each chunk carrying its origin file and line range, its qualified name, its text and its embedding.
- [AskJoobyRerankCall](AskJoobyRerankCall.md)
- [AskJoobyRerankFee](AskJoobyRerankFee.md): Kept apart from AskJoobyEndpointFee because a reranker's billing unit varies by provider -- a hosted BGE Reranker v2 m3 may bill per token, while a self-hosted cross encoder with no usage reporting can only be priced per document compared.
- [AskJoobyRouting](AskJoobyRouting.md): One routing decision, which is the parent of the runs it produced: routing is what decides which agent a turn is handed to, so it is written before any run exists.
- [AskJoobyRun](AskJoobyRun.md): One agent run, which is either the top level turn or a specialist spawned by one, linked to its parent by ParentAskJoobyRunId.
- [AskJoobySeedProvenance](AskJoobySeedProvenance.md): How each seeded Ask Jooby conversation was produced, one row per seeded conversation.
- [AskJoobySetting](AskJoobySetting.md): An override of one Ask Jooby setting, made in the application rather than in the environment.
- [AskJoobySettingVersion](AskJoobySettingVersion.md): The append only history of every change made to an Ask Jooby setting: one row per set, reset and revert, with who made it, when, and the optional note they gave.
- [AskJoobyToolCall](AskJoobyToolCall.md): One tool invocation within a run, with the arguments it was given, what it returned, and how long it took.
- [AskJoobyTurnCommand](AskJoobyTurnCommand.md): An instruction for a turn that is running, left in the database so it reaches the node that is running the turn whichever node received it.
- [AskJoobyTurnCost](AskJoobyTurnCost.md): One durable row per completed top-level turn (AskJoobyRunId is that turn's own root run, unique here), written once at the same point the live Stats banner is computed, so cost can be reported on across turns later without re-walking the run tree.
- [AskJoobyTurnEvent](AskJoobyTurnEvent.md): The append only timeline of things that happened to a turn rather than inside it: a person stopped it, a person steered it, it was wrapped up from evidence.
- [AskJoobyWebSearchCall](AskJoobyWebSearchCall.md): One SearchWeb tool call made against the configured web search provider (see IWebSearchClient, EnableWebSearch) -- Query is exactly what was sent, ResponseJson is the provider's own response verbatim, kept for audit and for replaying what the caller actually saw without a second live call against a result that may since have changed on the open web.
- [AskJoobyWorkflowStep](AskJoobyWorkflowStep.md): An agent's own statement about where a graph-directed workflow has got to, scoped to the conversation rather than to a run, because a workflow outlives the turn that began it: a build stopped at step four by a spent budget has to restart at step five, and a run ends with the turn.
- [RagHash](RagHash.md): One row for each run of the RAG corpus sync job, which compares the corpus directory shipped with the application against AskJoobyRagChunk when a node with EnableRagCorpusSync switched on starts.
- [SeedProvenance](SeedProvenance.md): The record of what each seed did on this database, written by the seed itself in the same transaction.

## Ask Jooby joins

Every declared, mapped or by name join that has a table of the Ask Jooby area at either end, child table first:

```text
"AdvancedAnalyticsTrainingRun"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunCurvePoint"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunIteration"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunMetric"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunStep"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunTrial"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunVariable"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AskJoobyAgentGuardRejection"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one, "AskJoobyAgentGuardRejection" not readable by dynamic SQL)
"AskJoobyAgentGuardRejection"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "AskJoobyAgentGuardRejection" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyAnalyticsInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"AskJoobyAnalyticsInstance"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyAnalyticsInstanceVersion"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AskJoobyAnalyticsInstanceVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"AskJoobyAnalyticsInstanceVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyAnalyticsTrainedModel"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AskJoobyAnalyticsTrainedModel"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyAnalyticsTrainedModelVersion"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to zero or one)
"AskJoobyAnalyticsTrainedModelVersion"."AskJoobyAnalyticsTrainedModelId" = "AskJoobyAnalyticsTrainedModel"."Id" (declared, many to one)
"AskJoobyAnalyticsTrainedModelVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyBenchmarkAskResult"."AskJoobyBenchmarkInstanceId" = "AskJoobyBenchmarkInstance"."Id" (declared, many to one, "AskJoobyBenchmarkAskResult" not readable by dynamic SQL, "AskJoobyBenchmarkInstance" not readable by dynamic SQL)
"AskJoobyBenchmarkAskResult"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one, "AskJoobyBenchmarkAskResult" not readable by dynamic SQL)
"AskJoobyBenchmarkInstance"."AskJoobyModelProfileId" = "AskJoobyModelProfile"."Id" (declared, many to one, "AskJoobyBenchmarkInstance" not readable by dynamic SQL, "AskJoobyModelProfile" not readable by dynamic SQL)
"AskJoobyBenchmarkLoadResult"."AskJoobyBenchmarkInstanceId" = "AskJoobyBenchmarkInstance"."Id" (declared, many to one, "AskJoobyBenchmarkLoadResult" not readable by dynamic SQL, "AskJoobyBenchmarkInstance" not readable by dynamic SQL)
"AskJoobyBenchmarkProbeResult"."AskJoobyBenchmarkInstanceId" = "AskJoobyBenchmarkInstance"."Id" (declared, many to one, "AskJoobyBenchmarkProbeResult" not readable by dynamic SQL, "AskJoobyBenchmarkInstance" not readable by dynamic SQL)
"AskJoobyCompaction"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyCompaction"."AskJoobyMessageId" = "AskJoobyMessage"."Id" (by name, many to zero or one)
"AskJoobyCompaction"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyConversation"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyDataCache"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyDataCache"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyEmbeddingCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyFile"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyFile"."AskJoobyMessageId" = "AskJoobyMessage"."Id" (by name, many to zero or one)
"AskJoobyMemory"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyMemory"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyMessage"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyMessage"."AskJoobyRunId" = "AskJoobyRun"."Id" (by name, many to zero or one)
"AskJoobyModelCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyOpenCorporatesCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyPromptAddition"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "AskJoobyPromptAddition" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyPromptAdditionVersion"."AskJoobyPromptAdditionId" = "AskJoobyPromptAddition"."Id" (declared, many to zero or one, "AskJoobyPromptAdditionVersion" not readable by dynamic SQL, "AskJoobyPromptAddition" not readable by dynamic SQL)
"AskJoobyPromptAdditionVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "AskJoobyPromptAdditionVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyRagChunk"."RagHashId" = "RagHash"."Id" (declared, many to zero or one, "RagHash" not readable by dynamic SQL)
"AskJoobyRerankCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyRouting"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one)
"AskJoobyRouting"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyRun"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyRun"."AskJoobyRoutingId" = "AskJoobyRouting"."Id" (by name, many to zero or one)
"AskJoobyRun"."ParentAskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyRun"."ProcessInstanceId" = "ProcessInstance"."Id" (by name, many to zero or one, "ProcessInstance" not readable by dynamic SQL)
"AskJoobyRun"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobySeedProvenance"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to one, "AskJoobySeedProvenance" not readable by dynamic SQL)
"AskJoobySeedProvenance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "AskJoobySeedProvenance" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobySetting"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "AskJoobySetting" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobySettingVersion"."AskJoobySettingId" = "AskJoobySetting"."Id" (declared, many to zero or one, "AskJoobySettingVersion" not readable by dynamic SQL, "AskJoobySetting" not readable by dynamic SQL)
"AskJoobySettingVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "AskJoobySettingVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyToolCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyTurnCommand"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to one, "AskJoobyTurnCommand" not readable by dynamic SQL)
"AskJoobyTurnCommand"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one, "AskJoobyTurnCommand" not readable by dynamic SQL)
"AskJoobyTurnCommand"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "AskJoobyTurnCommand" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyTurnCost"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, one to zero or one)
"AskJoobyTurnEvent"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to one, "AskJoobyTurnEvent" not readable by dynamic SQL)
"AskJoobyTurnEvent"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "AskJoobyTurnEvent" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyWebSearchCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
"AskJoobyWorkflowStep"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one)
"AskJoobyWorkflowStep"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"CaseAgentRun"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one, "CaseAgentRun" not readable by dynamic SQL)
"CaseNote"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one)
"DynamicSqlQueryLog"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"SeedProvenance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "SeedProvenance" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the Ask Jooby area shows its 40 tables, the 36 joins between them and the 34 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    AdvancedAnalyticsTrainingRun
    AdvancedAnalyticsTrainingRunCurvePoint
    AdvancedAnalyticsTrainingRunIteration
    AdvancedAnalyticsTrainingRunMetric
    AdvancedAnalyticsTrainingRunStep
    AdvancedAnalyticsTrainingRunTrial
    AdvancedAnalyticsTrainingRunVariable
    AskJoobyAgentGuardRejection["AskJoobyAgentGuardRejection (not readable by dynamic SQL)"]
    AskJoobyAgentGuardRule["AskJoobyAgentGuardRule (not readable by dynamic SQL)"]
    AskJoobyAnalyticsInstance
    AskJoobyAnalyticsInstanceVersion
    AskJoobyAnalyticsTrainedModel
    AskJoobyAnalyticsTrainedModelVersion
    AskJoobyBenchmarkAskResult["AskJoobyBenchmarkAskResult (not readable by dynamic SQL)"]
    AskJoobyBenchmarkInstance["AskJoobyBenchmarkInstance (not readable by dynamic SQL)"]
    AskJoobyBenchmarkLoadResult["AskJoobyBenchmarkLoadResult (not readable by dynamic SQL)"]
    AskJoobyBenchmarkProbeResult["AskJoobyBenchmarkProbeResult (not readable by dynamic SQL)"]
    AskJoobyCompaction
    AskJoobyConversation
    AskJoobyDataCache
    AskJoobyEmbeddingCall
    AskJoobyEndpointFee
    AskJoobyErrata
    AskJoobyFile
    AskJoobyMemory
    AskJoobyMessage
    AskJoobyModelCall
    AskJoobyModelProfile["AskJoobyModelProfile (not readable by dynamic SQL)"]
    AskJoobyOpenCorporatesCall
    AskJoobyPromptAddition["AskJoobyPromptAddition (not readable by dynamic SQL)"]
    AskJoobyPromptAdditionVersion["AskJoobyPromptAdditionVersion (not readable by dynamic SQL)"]
    AskJoobyRagChunk
    AskJoobyRerankCall
    AskJoobyRerankFee
    AskJoobyRouting
    AskJoobyRun
    AskJoobySeedProvenance["AskJoobySeedProvenance (not readable by dynamic SQL)"]
    AskJoobySetting["AskJoobySetting (not readable by dynamic SQL)"]
    AskJoobySettingVersion["AskJoobySettingVersion (not readable by dynamic SQL)"]
    AskJoobyToolCall
    AskJoobyTurnCommand["AskJoobyTurnCommand (not readable by dynamic SQL)"]
    AskJoobyTurnCost
    AskJoobyTurnEvent["AskJoobyTurnEvent (not readable by dynamic SQL)"]
    AskJoobyWebSearchCall
    AskJoobyWorkflowStep
    CaseAgentRun["CaseAgentRun (not readable by dynamic SQL)"]
    CaseNote
    DynamicSqlQueryLog
    EntityAnalysisModel
    ProcessInstance["ProcessInstance (not readable by dynamic SQL)"]
    RagHash["RagHash (not readable by dynamic SQL)"]
    SeedProvenance["SeedProvenance (not readable by dynamic SQL)"]
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    AdvancedAnalyticsTrainingRun }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunCurvePoint }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunIteration }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunMetric }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunStep }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunTrial }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunVariable }o--|| AskJoobyAnalyticsInstance : "declared"
    AskJoobyAgentGuardRejection }o..o| AskJoobyConversation : "by name, not readable by dynamic SQL"
    AskJoobyAgentGuardRejection }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    AskJoobyAnalyticsInstance }o--o| EntityAnalysisModel : "declared"
    AskJoobyAnalyticsInstance }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyAnalyticsInstanceVersion }o--|| AskJoobyAnalyticsInstance : "declared"
    AskJoobyAnalyticsInstanceVersion }o..o| EntityAnalysisModel : "by name"
    AskJoobyAnalyticsInstanceVersion }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    AskJoobyAnalyticsTrainedModel }o--|| AskJoobyAnalyticsInstance : "declared"
    AskJoobyAnalyticsTrainedModel }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyAnalyticsTrainedModelVersion }o--o| AdvancedAnalyticsTrainingRun : "declared"
    AskJoobyAnalyticsTrainedModelVersion }o--|| AskJoobyAnalyticsTrainedModel : "declared"
    AskJoobyAnalyticsTrainedModelVersion }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyBenchmarkAskResult }o--|| AskJoobyBenchmarkInstance : "declared, not readable by dynamic SQL"
    AskJoobyBenchmarkAskResult }o..o| AskJoobyConversation : "by name, not readable by dynamic SQL"
    AskJoobyBenchmarkInstance }o--|| AskJoobyModelProfile : "declared, not readable by dynamic SQL"
    AskJoobyBenchmarkLoadResult }o--|| AskJoobyBenchmarkInstance : "declared, not readable by dynamic SQL"
    AskJoobyBenchmarkProbeResult }o--|| AskJoobyBenchmarkInstance : "declared, not readable by dynamic SQL"
    AskJoobyCompaction }o--o| AskJoobyConversation : "declared"
    AskJoobyCompaction }o..o| AskJoobyMessage : "by name"
    AskJoobyCompaction }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyConversation }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyDataCache }o--o| AskJoobyConversation : "declared"
    AskJoobyDataCache }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyEmbeddingCall }o--o| AskJoobyRun : "declared"
    AskJoobyFile }o--o| AskJoobyConversation : "declared"
    AskJoobyFile }o..o| AskJoobyMessage : "by name"
    AskJoobyMemory }o--o| AskJoobyConversation : "declared"
    AskJoobyMemory }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyMessage }o--o| AskJoobyConversation : "declared"
    AskJoobyMessage }o..o| AskJoobyRun : "by name"
    AskJoobyModelCall }o--o| AskJoobyRun : "declared"
    AskJoobyOpenCorporatesCall }o--o| AskJoobyRun : "declared"
    AskJoobyPromptAddition }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyPromptAdditionVersion }o--o| AskJoobyPromptAddition : "declared, not readable by dynamic SQL"
    AskJoobyPromptAdditionVersion }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyRagChunk }o--o| RagHash : "declared, not readable by dynamic SQL"
    AskJoobyRerankCall }o--o| AskJoobyRun : "declared"
    AskJoobyRouting }o..o| AskJoobyConversation : "by name"
    AskJoobyRouting }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    AskJoobyRun }o--o| AskJoobyConversation : "declared"
    AskJoobyRun }o..o| AskJoobyRouting : "by name"
    AskJoobyRun }o--o| AskJoobyRun : "declared"
    AskJoobyRun }o..o| ProcessInstance : "by name, not readable by dynamic SQL"
    AskJoobyRun }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    AskJoobySeedProvenance }o..|| AskJoobyConversation : "by name, not readable by dynamic SQL"
    AskJoobySeedProvenance }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    AskJoobySetting }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobySettingVersion }o--o| AskJoobySetting : "declared, not readable by dynamic SQL"
    AskJoobySettingVersion }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyToolCall }o--o| AskJoobyRun : "declared"
    AskJoobyTurnCommand }o--|| AskJoobyConversation : "declared, not readable by dynamic SQL"
    AskJoobyTurnCommand }o--o| AskJoobyRun : "declared, not readable by dynamic SQL"
    AskJoobyTurnCommand }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    AskJoobyTurnCost |o--o| AskJoobyRun : "declared"
    AskJoobyTurnEvent }o--|| AskJoobyRun : "declared, not readable by dynamic SQL"
    AskJoobyTurnEvent }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    AskJoobyWebSearchCall }o--o| AskJoobyRun : "declared"
    AskJoobyWorkflowStep }o..o| AskJoobyConversation : "by name"
    AskJoobyWorkflowStep }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    CaseAgentRun }o..o| AskJoobyConversation : "by name, not readable by dynamic SQL"
    CaseNote }o..o| AskJoobyConversation : "by name"
    DynamicSqlQueryLog }o--o| AskJoobyConversation : "declared"
    SeedProvenance }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyAgentGuardRejection", "AskJoobyAgentGuardRule", "AskJoobyBenchmarkAskResult", "AskJoobyBenchmarkInstance", "AskJoobyBenchmarkLoadResult", "AskJoobyBenchmarkProbeResult", "AskJoobyModelProfile", "AskJoobyPromptAddition", "AskJoobyPromptAdditionVersion", "AskJoobySeedProvenance", "AskJoobySetting", "AskJoobySettingVersion", "AskJoobyTurnCommand", "AskJoobyTurnEvent", "CaseAgentRun", "ProcessInstance", "RagHash", "SeedProvenance", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
