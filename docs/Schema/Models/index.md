---
layout: default
title: Models Tables
nav_order: 1
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Models Tables

Entity analysis models, their rules, lists, dictionaries, counters and every version of each. The Models area of the database schema has 63 tables.

## Models table list

- [ActivationWatcher](ActivationWatcher.md): Live feed of activations a model chose to publish for human watching.
- [DictionaryEvalExpression](DictionaryEvalExpression.md): Named expressions available to the rule dictionary, with the compiled form and any compilation error.
- [EntityAnalysisInlineScript](EntityAnalysisInlineScript.md): A reusable inline script, written in Visual Basic .NET or C# and compiled by Roslyn, that models may attach.
- [EntityAnalysisModel](EntityAnalysisModel.md): The central configuration object: one entity analysis model, defining how a transaction payload is read, which caches and archives are enabled, what the response elevation limits are, and every switch that governs invocation.
- [EntityAnalysisModelAbstractionCalculation](EntityAnalysisModelAbstractionCalculation.md): A calculation over abstraction values, written as a function script, producing a further named value rules may predicate on.
- [EntityAnalysisModelAbstractionCalculationVersion](EntityAnalysisModelAbstractionCalculationVersion.md): Audit history for EntityAnalysisModelAbstractionCalculation.
- [EntityAnalysisModelAbstractionRule](EntityAnalysisModelAbstractionRule.md): An abstraction: a rule evaluated over the entity's own recent history rather than the transaction in front of it, defined by a search key, an interval and an aggregation function.
- [EntityAnalysisModelAbstractionRuleVersion](EntityAnalysisModelAbstractionRuleVersion.md): Audit history for EntityAnalysisModelAbstractionRule.
- [EntityAnalysisModelActivationRule](EntityAnalysisModelActivationRule.md): An activation rule: the rule that decides whether a transaction is acted on, carrying the response elevation it raises, the case it opens, the counter it increments, the notification it sends and the override and bypass behaviour around it.
- [EntityAnalysisModelActivationRuleCounterHistory](EntityAnalysisModelActivationRuleCounterHistory.md): Periodic snapshots of an activation rule's evaluation and activation counters per instance, which is what the activation rate over time is drawn from.
- [EntityAnalysisModelActivationRuleOverride](EntityAnalysisModelActivationRuleOverride.md): An override of one named activation rule for one key value, suppressing or forcing it until DeleteExpiryDate.
- [EntityAnalysisModelActivationRuleOverrideVersion](EntityAnalysisModelActivationRuleOverrideVersion.md): Audit history for EntityAnalysisModelActivationRuleOverride.
- [EntityAnalysisModelActivationRuleVersion](EntityAnalysisModelActivationRuleVersion.md): Audit history for EntityAnalysisModelActivationRule.
- [EntityAnalysisModelBacktestInstance](EntityAnalysisModelBacktestInstance.md): One backtest of a rule against archived data, claimed by a server and heartbeating while it works, recording how much was scanned and evaluated and what the result was.
- [EntityAnalysisModelDictionary](EntityAnalysisModelDictionary.md): A named lookup available to rules, whose entries are in EntityAnalysisModelDictionaryKvp.
- [EntityAnalysisModelDictionaryCsvFileUpload](EntityAnalysisModelDictionaryCsvFileUpload.md): One upload of a CSV file into a dictionary, recording how many records and errors it produced.
- [EntityAnalysisModelDictionaryKvp](EntityAnalysisModelDictionaryKvp.md): One key and value pair in a dictionary, optionally expiring at DeleteExpiryDate.
- [EntityAnalysisModelDictionaryKvpVersion](EntityAnalysisModelDictionaryKvpVersion.md): Audit history for EntityAnalysisModelDictionaryKvp.
- [EntityAnalysisModelDictionaryVersion](EntityAnalysisModelDictionaryVersion.md): Audit history for EntityAnalysisModelDictionary.
- [EntityAnalysisModelGatewayRule](EntityAnalysisModelGatewayRule.md): A gateway rule: evaluated before the model does any work, to decide whether this transaction is processed at all and at what maximum elevation.
- [EntityAnalysisModelGatewayRuleCounterHistory](EntityAnalysisModelGatewayRuleCounterHistory.md): Periodic snapshots of a gateway rule's evaluation and activation counters per instance.
- [EntityAnalysisModelGatewayRuleVersion](EntityAnalysisModelGatewayRuleVersion.md): Audit history for EntityAnalysisModelGatewayRule.
- [EntityAnalysisModelGraphRecall](EntityAnalysisModelGraphRecall.md): An entity a model recalls from the graph at invocation: the payload field whose value names a graph node, read as a typed object under Graph.{Name} in rules (distances to confirmed cases and to tags, hub flag, degrees, community rate, centralities, pattern membership and, against a named counterpart entity, the edge facts).
- [EntityAnalysisModelGraphRecallVersion](EntityAnalysisModelGraphRecallVersion.md): Version history of EntityAnalysisModelGraphRecall, one row per saved change.
- [EntityAnalysisModelHoldDecision](EntityAnalysisModelHoldDecision.md): A request to release or refuse a held payment outside a case.
- [EntityAnalysisModelHoldDecisionVersion](EntityAnalysisModelHoldDecisionVersion.md): The earlier state of an EntityAnalysisModelHoldDecision recorded each time it is resubmitted or retracted; the live row is in EntityAnalysisModelHoldDecision.
- [EntityAnalysisModelHttpAdaptation](EntityAnalysisModelHttpAdaptation.md): An external HTTP call made during invocation whose response becomes a named value rules may predicate on, ordered by Priority.
- [EntityAnalysisModelHttpAdaptationVersion](EntityAnalysisModelHttpAdaptationVersion.md): Audit history for EntityAnalysisModelHttpAdaptation.
- [EntityAnalysisModelInlineFunction](EntityAnalysisModelInlineFunction.md): A function script evaluated during invocation, producing a named, typed value rules may predicate on, optionally encrypted at rest.
- [EntityAnalysisModelInlineFunctionVersion](EntityAnalysisModelInlineFunctionVersion.md): Audit history for EntityAnalysisModelInlineFunction.
- [EntityAnalysisModelInlineScript](EntityAnalysisModelInlineScript.md): The attachment of a reusable EntityAnalysisInlineScript to one model, which is what makes that script's public properties available as payload values.
- [EntityAnalysisModelInlineScriptVersion](EntityAnalysisModelInlineScriptVersion.md): Audit history for EntityAnalysisModelInlineScript.
- [EntityAnalysisModelInstance](EntityAnalysisModelInstance.md): The pairing of one model with one running engine instance, which is what lets per model, per instance counters be attributed.
- [EntityAnalysisModelList](EntityAnalysisModelList.md): A named list available to rules, whose values are in EntityAnalysisModelListValue.
- [EntityAnalysisModelListCsvFileUpload](EntityAnalysisModelListCsvFileUpload.md): One upload of a CSV file into a list, recording how many records and errors it produced.
- [EntityAnalysisModelListValue](EntityAnalysisModelListValue.md): One value in a list, optionally expiring at DeleteExpiryDate.
- [EntityAnalysisModelListValueVersion](EntityAnalysisModelListValueVersion.md): Audit history for EntityAnalysisModelListValue.
- [EntityAnalysisModelListVersion](EntityAnalysisModelListVersion.md): Audit history for EntityAnalysisModelList.
- [EntityAnalysisModelOverride](EntityAnalysisModelOverride.md): An override of a whole model for one key value, suppressing or forcing processing until DeleteExpiryDate.
- [EntityAnalysisModelOverrideVersion](EntityAnalysisModelOverrideVersion.md): Audit history for EntityAnalysisModelOverride.
- [EntityAnalysisModelReleaseHook](EntityAnalysisModelReleaseHook.md): The web hook called to release, or refuse, a payment held on a transaction of the model, whether the decision is made on a case or on the held payments of the model.
- [EntityAnalysisModelReleaseHookVersion](EntityAnalysisModelReleaseHookVersion.md): The earlier state of an EntityAnalysisModelReleaseHook recorded each time it is changed; the live row is in EntityAnalysisModelReleaseHook.
- [EntityAnalysisModelReprocessingRule](EntityAnalysisModelReprocessingRule.md): A rule selecting archived transactions to be put back through the model, with the sample and the interval it reaches over.
- [EntityAnalysisModelReprocessingRuleInstance](EntityAnalysisModelReprocessingRuleInstance.md): One run of a reprocessing rule, claimed by a server, recording how much was available, sampled, matched and processed, and where it got to.
- [EntityAnalysisModelRequestXpath](EntityAnalysisModelRequestXpath.md): One element extracted from the request payload: its name, its datatype, the path it is read from, whether it is a search key, how it is cached and whether it is encrypted at rest.
- [EntityAnalysisModelRequestXpathVersion](EntityAnalysisModelRequestXpathVersion.md): Audit history for EntityAnalysisModelRequestXpath.
- [EntityAnalysisModelResponseElevationRange](EntityAnalysisModelResponseElevationRange.md): A band of response elevation levels defined under a model.
- [EntityAnalysisModelResponseElevationRangeVersion](EntityAnalysisModelResponseElevationRangeVersion.md): The earlier state of an EntityAnalysisModelResponseElevationRange recorded each time it is updated or deleted; the live row is in EntityAnalysisModelResponseElevationRange.
- [EntityAnalysisModelRole](EntityAnalysisModelRole.md): Grants one role sight of one EntityAnalysisModel.
- [EntityAnalysisModelSampleExecutionLog](EntityAnalysisModelSampleExecutionLog.md): One run of the model sampling query over the archive, with the range it covered, how long it took and the error if it failed.
- [EntityAnalysisModelSanction](EntityAnalysisModelSanction.md): A sanction screening configuration for one model: which multipart string is screened, at what Levenshtein distance, how the matches are aggregated into a single value and how long a result is cached.
- [EntityAnalysisModelSanctionVersion](EntityAnalysisModelSanctionVersion.md): Audit history for EntityAnalysisModelSanction.
- [EntityAnalysisModelSearchKeyCalculationInstance](EntityAnalysisModelSearchKeyCalculationInstance.md): One background pass over a search key for a model, counting its distinct values and expiring stale cache, which is the work that keeps abstraction rules answerable without scanning the archive.
- [EntityAnalysisModelSearchKeyDistinctValueCalculationInstance](EntityAnalysisModelSearchKeyDistinctValueCalculationInstance.md): One distinct value of a search key within a calculation pass, with its entry count and when its abstraction matches were last refreshed.
- [EntityAnalysisModelSvirfd](EntityAnalysisModelSvirfd.md): An IP address field of a model that is looked up for IP intelligence (svirfd.com) at invocation: geolocation with its evidence and confidence, ASN and routing with RPKI, VPN, Tor and relay lists, cloud and connection type.
- [EntityAnalysisModelSvirfdVersion](EntityAnalysisModelSvirfdVersion.md): Version history of EntityAnalysisModelSvirfd, one row per saved change.
- [EntityAnalysisModelTag](EntityAnalysisModelTag.md): A tag that may be applied to an archived invocation of this model.
- [EntityAnalysisModelTagVersion](EntityAnalysisModelTagVersion.md): Audit history for EntityAnalysisModelTag.
- [EntityAnalysisModelTtlCounter](EntityAnalysisModelTtlCounter.md): A time to live counter: a count of occurrences of a data value over a rolling interval, maintained incrementally rather than queried, which is what lets velocity rules run at invocation speed.
- [EntityAnalysisModelTtlCounterVersion](EntityAnalysisModelTtlCounterVersion.md): Audit history for EntityAnalysisModelTtlCounter.
- [EntityAnalysisModelVersion](EntityAnalysisModelVersion.md): Audit history for EntityAnalysisModel.
- [ModelInvokeWarning](ModelInvokeWarning.md): One row per invocation that ran slower than its warning threshold, with the elapsed time, the gap since the previous entry and the thread it ran on.
- [RuleScriptToken](RuleScriptToken.md): Tokens recognised by the rule script language.

## Models joins

Every declared, mapped or by name join that has a table of the Models area at either end, child table first:

```text
"ActivationWatcher"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"Archive"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"Archive"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
"ArchiveEntityAnalysisModelAbstractionEntry"."EntityAnalysisModelAbstractionRuleId" = "EntityAnalysisModelAbstractionRule"."Id" (by name, many to zero or one)
"ArchiveEntityAnalysisModelAbstractionEntry"."EntityAnalysisModelSearchKeyDistinctValueCalculationInstanceId" = "EntityAnalysisModelSearchKeyDistinctValueCalculationInstance"."Id" (declared, many to zero or one)
"ArchiveKeyReindex"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "ArchiveKeyReindex" not readable by dynamic SQL)
"ArchiveVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ArchiveVersion"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
"ArchiverStagePerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"ArchiverWarning"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"AskJoobyAnalyticsInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"AskJoobyAnalyticsInstanceVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"CacheAbstraction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheAbstraction" not readable by dynamic SQL)
"CachePayload"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CachePayload" not readable by dynamic SQL)
"CachePayloadLatest"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CachePayloadLatest" not readable by dynamic SQL)
"CacheReferenceDate"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheReferenceDate" not readable by dynamic SQL)
"CacheSanction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheSanction" not readable by dynamic SQL)
"CacheTtlCounter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheTtlCounter" not readable by dynamic SQL)
"CacheTtlCounter"."EntityAnalysisModelTtlCounterId" = "EntityAnalysisModelTtlCounter"."Id" (by name, many to zero or one, "CacheTtlCounter" not readable by dynamic SQL)
"CacheTtlCounterEntry"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheTtlCounterEntry" not readable by dynamic SQL)
"CacheTtlCounterEntry"."EntityAnalysisModelTtlCounterId" = "EntityAnalysisModelTtlCounter"."Id" (by name, many to zero or one, "CacheTtlCounterEntry" not readable by dynamic SQL)
"CaseWorkflow"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"CaseWorkflowStatus"."Guid" = "EntityAnalysisModelActivationRule"."CaseWorkflowStatusGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisInlineScript"."LanguageId" = "Language"."Id" (by name, many to zero or one)
"EntityAnalysisModel"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModel"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelAbstractionCalculation"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionCalculation"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionCalculationVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelAbstractionCalculationVersion"."EntityAnalysisModelAbstractionCalculationId" = "EntityAnalysisModelAbstractionCalculation"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionRule"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionRuleVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelAbstractionRuleVersion"."EntityAnalysisModelAbstractionRuleId" = "EntityAnalysisModelAbstractionRule"."Id" (declared, many to zero or one)
"EntityAnalysisModelActivationRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelActivationRule"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelActivationRuleCounterHistory"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (declared, many to zero or one)
"EntityAnalysisModelActivationRuleOverride"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelActivationRuleOverride"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelActivationRuleOverrideVersion"."EntityAnalysisModelActivationRuleOverrideId" = "EntityAnalysisModelActivationRuleOverride"."Id" (declared, many to zero or one)
"EntityAnalysisModelActivationRuleVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelActivationRuleVersion"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (declared, many to zero or one)
"EntityAnalysisModelAsynchronousQueueBalance"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelBacktestInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one)
"EntityAnalysisModelBacktestInstance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"EntityAnalysisModelDictionary"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelDictionary"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelDictionaryCsvFileUpload"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (declared, many to zero or one)
"EntityAnalysisModelDictionaryKvp"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (declared, many to zero or one)
"EntityAnalysisModelDictionaryKvp"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelDictionaryKvpVersion"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (by name, many to zero or one)
"EntityAnalysisModelDictionaryKvpVersion"."EntityAnalysisModelDictionaryKvpId" = "EntityAnalysisModelDictionaryKvp"."Id" (declared, many to zero or one)
"EntityAnalysisModelDictionaryVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelDictionaryVersion"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (declared, many to zero or one)
"EntityAnalysisModelEngineSnapshot"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "EntityAnalysisModelEngineSnapshot" not readable by dynamic SQL)
"EntityAnalysisModelGatewayRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelGatewayRule"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelGatewayRuleCounterHistory"."EntityAnalysisModelGatewayRuleId" = "EntityAnalysisModelGatewayRule"."Id" (declared, many to zero or one)
"EntityAnalysisModelGatewayRuleVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelGatewayRuleVersion"."EntityAnalysisModelGatewayRuleId" = "EntityAnalysisModelGatewayRule"."Id" (declared, many to zero or one)
"EntityAnalysisModelGraphRecall"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to one, "EntityAnalysisModelGraphRecall" not readable by dynamic SQL)
"EntityAnalysisModelGraphRecall"."ImportId" = "Import"."Id" (by name, many to zero or one, "EntityAnalysisModelGraphRecall" not readable by dynamic SQL)
"EntityAnalysisModelGraphRecallVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "EntityAnalysisModelGraphRecallVersion" not readable by dynamic SQL)
"EntityAnalysisModelGraphRecallVersion"."EntityAnalysisModelGraphRecallId" = "EntityAnalysisModelGraphRecall"."Id" (by name, many to one, "EntityAnalysisModelGraphRecallVersion" not readable by dynamic SQL, "EntityAnalysisModelGraphRecall" not readable by dynamic SQL)
"EntityAnalysisModelHoldDecision"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one, "EntityAnalysisModelHoldDecision" not readable by dynamic SQL)
"EntityAnalysisModelHoldDecisionVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "EntityAnalysisModelHoldDecisionVersion" not readable by dynamic SQL)
"EntityAnalysisModelHoldDecisionVersion"."EntityAnalysisModelHoldDecisionId" = "EntityAnalysisModelHoldDecision"."Id" (by name, many to zero or one, "EntityAnalysisModelHoldDecisionVersion" not readable by dynamic SQL, "EntityAnalysisModelHoldDecision" not readable by dynamic SQL)
"EntityAnalysisModelHttpAdaptation"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one, "EntityAnalysisModelHttpAdaptation" not readable by dynamic SQL)
"EntityAnalysisModelHttpAdaptation"."ImportId" = "Import"."Id" (declared, many to zero or one, "EntityAnalysisModelHttpAdaptation" not readable by dynamic SQL)
"EntityAnalysisModelHttpAdaptationVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "EntityAnalysisModelHttpAdaptationVersion" not readable by dynamic SQL)
"EntityAnalysisModelHttpAdaptationVersion"."EntityAnalysisModelHttpAdaptationId" = "EntityAnalysisModelHttpAdaptation"."Id" (declared, many to zero or one, "EntityAnalysisModelHttpAdaptationVersion" not readable by dynamic SQL, "EntityAnalysisModelHttpAdaptation" not readable by dynamic SQL)
"EntityAnalysisModelInlineFunction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineFunction"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineFunctionVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelInlineFunctionVersion"."EntityAnalysisModelInlineFunctionId" = "EntityAnalysisModelInlineFunction"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineScript"."EntityAnalysisInlineScriptId" = "EntityAnalysisInlineScript"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineScript"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineScript"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelInlineScriptVersion"."EntityAnalysisInlineScriptId" = "EntityAnalysisInlineScript"."Id" (by name, many to zero or one)
"EntityAnalysisModelInlineScriptVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelInlineScriptVersion"."EntityAnalysisModelInlineScriptId" = "EntityAnalysisModelInlineScript"."Id" (declared, many to zero or one)
"EntityAnalysisModelInstance"."EntityAnalysisInstanceGuid" = "EntityAnalysisInstance"."Guid" (declared, many to zero or one, "EntityAnalysisInstance" not readable by dynamic SQL)
"EntityAnalysisModelInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelList"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelList"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelListCsvFileUpload"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (declared, many to zero or one)
"EntityAnalysisModelListValue"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (declared, many to zero or one)
"EntityAnalysisModelListValue"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelListValueVersion"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (by name, many to zero or one)
"EntityAnalysisModelListValueVersion"."EntityAnalysisModelListValueId" = "EntityAnalysisModelListValue"."Id" (declared, many to zero or one)
"EntityAnalysisModelListVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelListVersion"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (declared, many to zero or one)
"EntityAnalysisModelOverride"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelOverride"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelOverrideVersion"."EntityAnalysisModelOverrideId" = "EntityAnalysisModelOverride"."Id" (declared, many to zero or one)
"EntityAnalysisModelProcessingCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelReleaseHook"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one, "EntityAnalysisModelReleaseHook" not readable by dynamic SQL)
"EntityAnalysisModelReleaseHook"."ImportId" = "Import"."Id" (declared, many to zero or one, "EntityAnalysisModelReleaseHook" not readable by dynamic SQL)
"EntityAnalysisModelReleaseHookVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "EntityAnalysisModelReleaseHookVersion" not readable by dynamic SQL)
"EntityAnalysisModelReleaseHookVersion"."EntityAnalysisModelReleaseHookId" = "EntityAnalysisModelReleaseHook"."Id" (by name, many to zero or one, "EntityAnalysisModelReleaseHookVersion" not readable by dynamic SQL, "EntityAnalysisModelReleaseHook" not readable by dynamic SQL)
"EntityAnalysisModelReleaseHookVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "EntityAnalysisModelReleaseHookVersion" not readable by dynamic SQL)
"EntityAnalysisModelReprocessingRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelReprocessingRuleInstance"."EntityAnalysisModelReprocessingRuleId" = "EntityAnalysisModelReprocessingRule"."Id" (declared, many to zero or one)
"EntityAnalysisModelRequestXpath"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelRequestXpath"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelRequestXpathVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelRequestXpathVersion"."EntityAnalysisModelRequestXpathId" = "EntityAnalysisModelRequestXpath"."Id" (declared, many to zero or one)
"EntityAnalysisModelResponseElevationRange"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelResponseElevationRange"."ImportId" = "Import"."Id" (by name, many to zero or one)
"EntityAnalysisModelResponseElevationRangeVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelResponseElevationRangeVersion"."EntityAnalysisModelResponseElevationRangeId" = "EntityAnalysisModelResponseElevationRange"."Id" (by name, many to zero or one)
"EntityAnalysisModelResponseElevationRangeVersion"."ImportId" = "Import"."Id" (by name, many to zero or one)
"EntityAnalysisModelResponseTimePipelineCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelRole"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"EntityAnalysisModelRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"EntityAnalysisModelSampleExecutionLog"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelSanction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelSanction"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelSanctionVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelSanctionVersion"."EntityAnalysisModelSanctionId" = "EntityAnalysisModelSanction"."Id" (declared, many to zero or one)
"EntityAnalysisModelSearchKeyCalculationInstance"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelSearchKeyDistinctValueCalculationInstance"."EntityAnalysisModelSearchKeyCalculationInstanceId" = "EntityAnalysisModelSearchKeyCalculationInstance"."Id" (declared, many to zero or one)
"EntityAnalysisModelStagePerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelSvirfd"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to one, "EntityAnalysisModelSvirfd" not readable by dynamic SQL)
"EntityAnalysisModelSvirfd"."ImportId" = "Import"."Id" (by name, many to zero or one, "EntityAnalysisModelSvirfd" not readable by dynamic SQL)
"EntityAnalysisModelSvirfdVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "EntityAnalysisModelSvirfdVersion" not readable by dynamic SQL)
"EntityAnalysisModelSvirfdVersion"."EntityAnalysisModelSvirfdId" = "EntityAnalysisModelSvirfd"."Id" (by name, many to one, "EntityAnalysisModelSvirfdVersion" not readable by dynamic SQL, "EntityAnalysisModelSvirfd" not readable by dynamic SQL)
"EntityAnalysisModelSynchronisationSchedule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelTag"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelTag"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelTagVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelTagVersion"."EntityAnalysisModelTagId" = "EntityAnalysisModelTag"."Id" (declared, many to zero or one)
"EntityAnalysisModelTaskPerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"EntityAnalysisModelTtlCounter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelTtlCounter"."ImportId" = "Import"."Id" (declared, many to zero or one)
"EntityAnalysisModelTtlCounterVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelTtlCounterVersion"."EntityAnalysisModelTtlCounterId" = "EntityAnalysisModelTtlCounter"."Id" (by name, many to zero or one)
"EntityAnalysisModelVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"ExhaustiveSearchInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"MockArchive"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"MockArchive"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
"ModelDriftObservation"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "ModelDriftObservation" not readable by dynamic SQL)
"RespMessageQueueDeadLetter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "RespMessageQueueDeadLetter" not readable by dynamic SQL)
"RespMessageQueuePerformanceCounter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (mapped in code, many to zero or one, "RespMessageQueuePerformanceCounter" not readable by dynamic SQL)
"SanctionRescreenHit"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL)
```

The diagram of the Models area shows its 63 tables, the 79 joins between them and 40 of the 70 joins that leave the area, those joined by a declared foreign key first and then in name order, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    ActivationWatcher
    Archive
    ArchiveEntityAnalysisModelAbstractionEntry
    ArchiveVersion
    ArchiverStagePerformanceCounter
    ArchiverWarning
    AskJoobyAnalyticsInstance
    CaseWorkflow
    CaseWorkflowStatus
    CaseWorkflowVersion
    DictionaryEvalExpression
    EntityAnalysisInlineScript
    EntityAnalysisInstance["EntityAnalysisInstance (not readable by dynamic SQL)"]
    EntityAnalysisModel
    EntityAnalysisModelAbstractionCalculation
    EntityAnalysisModelAbstractionCalculationVersion
    EntityAnalysisModelAbstractionRule
    EntityAnalysisModelAbstractionRuleVersion
    EntityAnalysisModelActivationRule
    EntityAnalysisModelActivationRuleCounterHistory
    EntityAnalysisModelActivationRuleOverride
    EntityAnalysisModelActivationRuleOverrideVersion
    EntityAnalysisModelActivationRuleVersion
    EntityAnalysisModelAsynchronousQueueBalance
    EntityAnalysisModelBacktestInstance
    EntityAnalysisModelDictionary
    EntityAnalysisModelDictionaryCsvFileUpload
    EntityAnalysisModelDictionaryKvp
    EntityAnalysisModelDictionaryKvpVersion
    EntityAnalysisModelDictionaryVersion
    EntityAnalysisModelGatewayRule
    EntityAnalysisModelGatewayRuleCounterHistory
    EntityAnalysisModelGatewayRuleVersion
    EntityAnalysisModelGraphRecall["EntityAnalysisModelGraphRecall (not readable by dynamic SQL)"]
    EntityAnalysisModelGraphRecallVersion["EntityAnalysisModelGraphRecallVersion (not readable by dynamic SQL)"]
    EntityAnalysisModelHoldDecision["EntityAnalysisModelHoldDecision (not readable by dynamic SQL)"]
    EntityAnalysisModelHoldDecisionVersion["EntityAnalysisModelHoldDecisionVersion (not readable by dynamic SQL)"]
    EntityAnalysisModelHttpAdaptation["EntityAnalysisModelHttpAdaptation (not readable by dynamic SQL)"]
    EntityAnalysisModelHttpAdaptationVersion["EntityAnalysisModelHttpAdaptationVersion (not readable by dynamic SQL)"]
    EntityAnalysisModelInlineFunction
    EntityAnalysisModelInlineFunctionVersion
    EntityAnalysisModelInlineScript
    EntityAnalysisModelInlineScriptVersion
    EntityAnalysisModelInstance
    EntityAnalysisModelList
    EntityAnalysisModelListCsvFileUpload
    EntityAnalysisModelListValue
    EntityAnalysisModelListValueVersion
    EntityAnalysisModelListVersion
    EntityAnalysisModelOverride
    EntityAnalysisModelOverrideVersion
    EntityAnalysisModelProcessingCounter
    EntityAnalysisModelReleaseHook["EntityAnalysisModelReleaseHook (not readable by dynamic SQL)"]
    EntityAnalysisModelReleaseHookVersion["EntityAnalysisModelReleaseHookVersion (not readable by dynamic SQL)"]
    EntityAnalysisModelReprocessingRule
    EntityAnalysisModelReprocessingRuleInstance
    EntityAnalysisModelRequestXpath
    EntityAnalysisModelRequestXpathVersion
    EntityAnalysisModelResponseElevationRange
    EntityAnalysisModelResponseElevationRangeVersion
    EntityAnalysisModelResponseTimePipelineCounter
    EntityAnalysisModelRole
    EntityAnalysisModelSampleExecutionLog
    EntityAnalysisModelSanction
    EntityAnalysisModelSanctionVersion
    EntityAnalysisModelSearchKeyCalculationInstance
    EntityAnalysisModelSearchKeyDistinctValueCalculationInstance
    EntityAnalysisModelStagePerformanceCounter
    EntityAnalysisModelSvirfd["EntityAnalysisModelSvirfd (not readable by dynamic SQL)"]
    EntityAnalysisModelSvirfdVersion["EntityAnalysisModelSvirfdVersion (not readable by dynamic SQL)"]
    EntityAnalysisModelSynchronisationSchedule
    EntityAnalysisModelTag
    EntityAnalysisModelTagVersion
    EntityAnalysisModelTtlCounter
    EntityAnalysisModelTtlCounterVersion
    EntityAnalysisModelVersion
    ExhaustiveSearchInstance
    ExhaustiveSearchInstanceVersion
    Import
    MockArchive
    ModelInvokeWarning["ModelInvokeWarning (not readable by dynamic SQL)"]
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"]
    RuleScriptToken
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    ActivationWatcher }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    Archive }o--o| EntityAnalysisModel : "declared"
    ArchiveEntityAnalysisModelAbstractionEntry }o--o| EntityAnalysisModelSearchKeyDistinctValueCalculationInstance : "declared"
    ArchiveVersion }o--o| EntityAnalysisModel : "declared"
    ArchiverStagePerformanceCounter }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    ArchiverWarning }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    AskJoobyAnalyticsInstance }o--o| EntityAnalysisModel : "declared"
    CaseWorkflow }o--o| EntityAnalysisModel : "declared"
    CaseWorkflowStatus }o..o{ EntityAnalysisModelActivationRule : "mapped in code, direction unknown"
    CaseWorkflowVersion }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModel }o--o| Import : "declared"
    EntityAnalysisModel }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    EntityAnalysisModelAbstractionCalculation }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelAbstractionCalculation }o--o| Import : "declared"
    EntityAnalysisModelAbstractionCalculationVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelAbstractionCalculationVersion }o--o| EntityAnalysisModelAbstractionCalculation : "declared"
    EntityAnalysisModelAbstractionRule }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelAbstractionRule }o--o| Import : "declared"
    EntityAnalysisModelAbstractionRuleVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelAbstractionRuleVersion }o--o| EntityAnalysisModelAbstractionRule : "declared"
    EntityAnalysisModelActivationRule }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelActivationRule }o--o| Import : "declared"
    EntityAnalysisModelActivationRuleCounterHistory }o--o| EntityAnalysisModelActivationRule : "declared"
    EntityAnalysisModelActivationRuleOverride }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelActivationRuleOverride }o--o| Import : "declared"
    EntityAnalysisModelActivationRuleOverrideVersion }o--o| EntityAnalysisModelActivationRuleOverride : "declared"
    EntityAnalysisModelActivationRuleVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelActivationRuleVersion }o--o| EntityAnalysisModelActivationRule : "declared"
    EntityAnalysisModelAsynchronousQueueBalance }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelBacktestInstance }o..|| EntityAnalysisModel : "by name"
    EntityAnalysisModelDictionary }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelDictionary }o--o| Import : "declared"
    EntityAnalysisModelDictionaryCsvFileUpload }o--o| EntityAnalysisModelDictionary : "declared"
    EntityAnalysisModelDictionaryKvp }o--o| EntityAnalysisModelDictionary : "declared"
    EntityAnalysisModelDictionaryKvp }o--o| Import : "declared"
    EntityAnalysisModelDictionaryKvpVersion }o..o| EntityAnalysisModelDictionary : "by name"
    EntityAnalysisModelDictionaryKvpVersion }o--o| EntityAnalysisModelDictionaryKvp : "declared"
    EntityAnalysisModelDictionaryVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelDictionaryVersion }o--o| EntityAnalysisModelDictionary : "declared"
    EntityAnalysisModelGatewayRule }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelGatewayRule }o--o| Import : "declared"
    EntityAnalysisModelGatewayRuleCounterHistory }o--o| EntityAnalysisModelGatewayRule : "declared"
    EntityAnalysisModelGatewayRuleVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelGatewayRuleVersion }o--o| EntityAnalysisModelGatewayRule : "declared"
    EntityAnalysisModelGraphRecall }o--|| EntityAnalysisModel : "declared, not readable by dynamic SQL"
    EntityAnalysisModelGraphRecallVersion }o..|| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    EntityAnalysisModelGraphRecallVersion }o..|| EntityAnalysisModelGraphRecall : "by name, not readable by dynamic SQL"
    EntityAnalysisModelHoldDecision }o--o| EntityAnalysisModel : "declared, not readable by dynamic SQL"
    EntityAnalysisModelHoldDecisionVersion }o..o| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    EntityAnalysisModelHoldDecisionVersion }o..o| EntityAnalysisModelHoldDecision : "by name, not readable by dynamic SQL"
    EntityAnalysisModelHttpAdaptation }o--o| EntityAnalysisModel : "declared, not readable by dynamic SQL"
    EntityAnalysisModelHttpAdaptation }o--o| Import : "declared, not readable by dynamic SQL"
    EntityAnalysisModelHttpAdaptationVersion }o..o| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    EntityAnalysisModelHttpAdaptationVersion }o--o| EntityAnalysisModelHttpAdaptation : "declared, not readable by dynamic SQL"
    EntityAnalysisModelInlineFunction }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelInlineFunction }o--o| Import : "declared"
    EntityAnalysisModelInlineFunctionVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelInlineFunctionVersion }o--o| EntityAnalysisModelInlineFunction : "declared"
    EntityAnalysisModelInlineScript }o--o| EntityAnalysisInlineScript : "declared"
    EntityAnalysisModelInlineScript }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelInlineScript }o--o| Import : "declared"
    EntityAnalysisModelInlineScriptVersion }o..o| EntityAnalysisInlineScript : "by name"
    EntityAnalysisModelInlineScriptVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelInlineScriptVersion }o--o| EntityAnalysisModelInlineScript : "declared"
    EntityAnalysisModelInstance }o--o| EntityAnalysisInstance : "declared, not readable by dynamic SQL"
    EntityAnalysisModelInstance }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelList }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelList }o--o| Import : "declared"
    EntityAnalysisModelListCsvFileUpload }o--o| EntityAnalysisModelList : "declared"
    EntityAnalysisModelListValue }o--o| EntityAnalysisModelList : "declared"
    EntityAnalysisModelListValue }o--o| Import : "declared"
    EntityAnalysisModelListValueVersion }o..o| EntityAnalysisModelList : "by name"
    EntityAnalysisModelListValueVersion }o--o| EntityAnalysisModelListValue : "declared"
    EntityAnalysisModelListVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelListVersion }o--o| EntityAnalysisModelList : "declared"
    EntityAnalysisModelOverride }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelOverride }o--o| Import : "declared"
    EntityAnalysisModelOverrideVersion }o--o| EntityAnalysisModelOverride : "declared"
    EntityAnalysisModelProcessingCounter }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelReleaseHook }o--o| EntityAnalysisModel : "declared, not readable by dynamic SQL"
    EntityAnalysisModelReleaseHook }o--o| Import : "declared, not readable by dynamic SQL"
    EntityAnalysisModelReleaseHookVersion }o..o| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    EntityAnalysisModelReleaseHookVersion }o..o| EntityAnalysisModelReleaseHook : "by name, not readable by dynamic SQL"
    EntityAnalysisModelReprocessingRule }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelReprocessingRuleInstance }o--o| EntityAnalysisModelReprocessingRule : "declared"
    EntityAnalysisModelRequestXpath }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelRequestXpath }o--o| Import : "declared"
    EntityAnalysisModelRequestXpathVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelRequestXpathVersion }o--o| EntityAnalysisModelRequestXpath : "declared"
    EntityAnalysisModelResponseElevationRange }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelResponseElevationRangeVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelResponseElevationRangeVersion }o..o| EntityAnalysisModelResponseElevationRange : "by name"
    EntityAnalysisModelResponseTimePipelineCounter }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelRole }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelRole }o..o{ RoleRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    EntityAnalysisModelSampleExecutionLog }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelSanction }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelSanction }o--o| Import : "declared"
    EntityAnalysisModelSanctionVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelSanctionVersion }o--o| EntityAnalysisModelSanction : "declared"
    EntityAnalysisModelSearchKeyCalculationInstance }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelSearchKeyDistinctValueCalculationInstance }o--o| EntityAnalysisModelSearchKeyCalculationInstance : "declared"
    EntityAnalysisModelStagePerformanceCounter }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    EntityAnalysisModelSvirfd }o--|| EntityAnalysisModel : "declared, not readable by dynamic SQL"
    EntityAnalysisModelSvirfdVersion }o..|| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    EntityAnalysisModelSvirfdVersion }o..|| EntityAnalysisModelSvirfd : "by name, not readable by dynamic SQL"
    EntityAnalysisModelSynchronisationSchedule }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelTag }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelTag }o--o| Import : "declared"
    EntityAnalysisModelTagVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelTagVersion }o--o| EntityAnalysisModelTag : "declared"
    EntityAnalysisModelTtlCounter }o--o| EntityAnalysisModel : "declared"
    EntityAnalysisModelTtlCounter }o--o| Import : "declared"
    EntityAnalysisModelTtlCounterVersion }o..o| EntityAnalysisModel : "by name"
    EntityAnalysisModelTtlCounterVersion }o..o| EntityAnalysisModelTtlCounter : "by name"
    EntityAnalysisModelVersion }o--o| EntityAnalysisModel : "declared"
    ExhaustiveSearchInstance }o--o| EntityAnalysisModel : "declared"
    ExhaustiveSearchInstanceVersion }o--o| EntityAnalysisModel : "declared"
    MockArchive }o--o| EntityAnalysisModel : "declared"
```

The diagram does not draw the other 30 joins that leave the Models area. Every one of them is in the list of joins above.

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisInstance", "EntityAnalysisModelGraphRecall", "EntityAnalysisModelGraphRecallVersion", "EntityAnalysisModelHoldDecision", "EntityAnalysisModelHoldDecisionVersion", "EntityAnalysisModelHttpAdaptation", "EntityAnalysisModelHttpAdaptationVersion", "EntityAnalysisModelReleaseHook", "EntityAnalysisModelReleaseHookVersion", "EntityAnalysisModelSvirfd", "EntityAnalysisModelSvirfdVersion", "ModelInvokeWarning", "RoleRegistry", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
