---
layout: default
title: Reprocessing Tests
nav_order: 31
parent: Testing
grand_parent: Developers
---

# Reprocessing

Tests that pin what a replay of archived transactions does today, through the real engine, a model of its own in a
tenant of its own, a local stub in place of the HTTP Adaptation endpoint and a recording channel in place of the AMQP
broker.

The fixture is `ReprocessingReplayFixture` with `ReplayModel`: the seeded Inline Script Events demonstration model,
copied into a fresh tenant, with its decline rule not flagged for reprocessing, run through the real reprocessing task
starter.

A test marked as a known gap states the behaviour wanted and fails today because the slice named in the audit has not
been built. It is skipped, with the slice and the missing behaviour as the reason, until the environment variable
`JubeRunReprocessingGaps` is set, when it runs and shows its failure. The slice that builds the behaviour removes the
attribute.

## Replay effects

### ReprocessingReplayEffectsTests

`Jube.Test.Service.Reprocessing.ReprocessingReplayEffectsTests` — 10 tests. Category: Service. Collection: Database.

| Test                                                                           | Kind | Verifies                                                                                                                                                                                                                                                                                                                                                            |
|--------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AReplayMakesNoHttpAdaptationCallAsync`                                        | Fact | A replay posts to no HTTP Adaptation endpoint: the local stub counts the same number of requests after a replay as before it.                                                                                                                                                                                                                                       |
| `AReplayKeepsTheHttpAdaptationValueTheTransactionWasOriginallyGivenAsync`      | Fact | The HTTP Adaptation value stored in the archived document after a replay is the value the transaction was originally given. Since slice 1 a replay makes no call and writes no value, so the rewritten document holds none and the test fails until the archived value is carried over.                                                                             |
| `AReplayPublishesNothingToAmqpAsync`                                           | Fact | A replay publishes nothing to the outbound exchange, observed through a recording channel that stands in for the broker.                                                                                                                                                                                                                                            |
| `AReplayLeavesTheResponseElevationQueueAndTheModelCountersAsLiveLeftThemAsync` | Fact | A replay of a model with the response elevation limit on leaves the live elevation queue empty and no model, gateway or billing counter above where live traffic left it. The model counters are primed to a large value first, because the counter job zeroes them shortly after live traffic, so a replay that incremented one would show above the primed value. |
| `ALiveTransactionAfterAReplayIsElevatedAsIfNoReplayHadRunAsync`                | Fact | A live transaction on a model with the response elevation limit on is elevated as it would have been had no replay run, so a replay does not leave live activations suppressed.                                                                                                                                                                                     |
| `ASecondLiveTransactionUnderTheResponseElevationLimitIsStillElevatedAsync`     | Fact | With the response elevation limit on and under its threshold, a second live transaction is elevated as the first was.                                                                                                                                                                                                                                               |
| `ALiveTransactionAtTheResponseElevationLimitIsWithheldAsync`                   | Fact | With a threshold of one, the first live transaction is elevated and the second returns a response elevation of zero.                                                                                                                                                                                                                                                |
| `AReplayDoesNotWriteTheSanctionsCacheAsync`                                    | Fact | With the sanctions cache entry removed, a replay does not write it again.                                                                                                                                                                                                                                                                                           |
| `AReplayThatTripsTheHttpCircuitBreakerDoesNotSuppressLiveAdaptationsAsync`     | Fact | A replay against a failing endpoint does not open the circuit breaker that live traffic to the same endpoint shares, so a live transaction afterwards still receives its adaptation.                                                                                                                                                                                |
| `AReplayCreatesNoCasesNotificationsWebhooksOrHoldChangesAsync`                 | Fact | A replay creates no case, queues no notification or webhook and leaves the hold of the payment exactly as it was.                                                                                                                                                                                                                                                   |

## Replay records

### ReprocessingReplayRecordTests

`Jube.Test.Service.Reprocessing.ReprocessingReplayRecordTests` — 13 tests. Category: Service. Collection: Database.

| Test                                                                               | Kind                                   | Verifies                                                                                                                                                 |
|------------------------------------------------------------------------------------|----------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AReplayLeavesTagsAsTheyWereAsync`                                                 | Fact                                   | The tags in the archived document are the same after a replay.                                                                                           |
| `AReplayKeepsTheRecordedDeclineOfARuleNotFlaggedForReprocessingAsync`              | Fact                                   | The elevation, prevailing rule and activation count recorded when a rule not flagged Enable reprocessing declined the payment are unchanged by a replay. |
| `AReplayKeepsPayloadFieldsTheModelDoesNotDefineAsync`                              | Fact                                   | A payload field present in the archived document that the model no longer defines is still present after a replay.                                       |
| `AReplayOfAModelSampledAtOneInFiveRewritesNoRowAsEmptyAsync`                       | Fact                                   | With the gateway sampling one transaction in five, a replay rewrites no row with a zero elevation and no activations.                                    |
| `AReplayKeepsTheTtlCounterValueTheTransactionWasOriginallyGivenAsync`              | Fact                                   | Each replayed transaction keeps the counter value it was originally given rather than today's running total.                                             |
| `AReplayNeverIncrementsATtlCounterAsync`                                           | Fact                                   | The counter stores in the cache are exactly as live traffic left them after a replay.                                                                    |
| `AReplayKeepsAnAbstractionValueTheCacheNoLongerCoversAsync`                        | Fact                                   | With the cache emptied, an abstraction keeps its archived value instead of being recomputed from nothing, and the row is counted as partial history.     |
| `AReplayKeepsTheArchiveCreatedDateAsync`                                           | Fact                                   | The created date of the archive row and of the document is the time the transaction was first processed after a replay.                                  |
| `AReplayKeepsTheArchiveKeyOfAnInlineScriptPropertyWhoseValueIsStillInTheJsonAsync` | Fact                                   | The Archive Key of an inline script property, still held by the rewritten document, stays live after a replay.                                           |
| `ThePreviousArchiveRowIsKeptInArchiveVersionAsync`                                 | Fact                                   | The row as it was before a replay is copied whole into the version table and the live row advances one version.                                          |
| `AValueThatNoLongerConvertsToItsFieldTypeCostsOneRowNotTheRunAsync`                | Fact                                   | One historic value that does not convert to its field's type is one row in error and the run completes.                                                  |
| `AnInterruptedRunDoesNotStartAgainFromTheBeginningAsync`                           | Fact (known gap, reprocessing slice 5) | A run interrupted after its first page and started again rewrites each matched row exactly once.                                                         |
| `TwoRunsOnOneModelDoNotOverlapAsync`                                               | Fact                                   | While one run is in progress on a model, a second queued run on the same model is not claimed.                                                           |

### ReprocessingReplayDecisionTests

`Jube.Test.Service.Reprocessing.ReprocessingReplayDecisionTests` — 10 tests. Category: Service. Collection: Database.

| Test                                                                                                     | Kind | Verifies                                                                                                                                                                                             |
|----------------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AFlaggedRuleThatNoLongerMatchesLowersTheElevationOnlyByItsOwnContributionAsync`                         | Fact | With the decline rule flagged and no longer matching and the other rule kept, the elevation falls from 6 to the 2 the kept rule contributed, the count to 1 and the prevailing rule is the kept one. |
| `AFlaggedRuleThatHasChangedOrWasDeletedKeepsTheArchivedElevationAsAFloorAsync`                           | Fact | A kept rule changed since the transaction was archived keeps the archived elevation as a floor although the flagged rule no longer matches and is removed from the activations.                      |
| `ARuleDeletedSinceKeepsItsArchivedOutcomeAsync`                                                          | Fact | A rule removed from the model since keeps its archived activation, the archived elevation, count and prevailing rule.                                                                                |
| `ANewlyAddedFlaggedRuleThatMatchesRaisesTheElevationAndIsListedAsync`                                    | Fact | A flagged rule added since, and matching, raises the elevation, is listed in the activations, counted and prevailing.                                                                                |
| `AnUnflaggedRuleThatWouldMatchTodayButDidNotThenIsNotAddedAsync`                                         | Fact | A rule not flagged and added since, which would match, is not listed and changes neither the elevation nor the count.                                                                                |
| `AnUnflaggedRulesActivationEntryAndArchiveKeySurviveAReplayAsync`                                        | Fact | The activation entry and the live Archive Key of a rule not flagged are still there after a replay.                                                                                                  |
| `TheActivationCountIsTheKeptRulesPlusTheReevaluatedRulesAsync`                                           | Fact | The count after a replay is the visible kept activations plus the visible re-evaluated ones.                                                                                                         |
| `AReplayRunTwiceOverAKeptDecisionChangesNothingTheSecondTimeAsync`                                       | Fact | A second replay over a kept decision rewrites no row and counts it unchanged.                                                                                                                        |
| `ACoveredAbstractionIsRecomputedAsync`                                                                   | Fact | An archived abstraction value that does not match the cache is replaced with the value computed from the cache where the cache covers the window, and no row is counted as partial history.          |
| `AnAbstractionRuleWithNoArchivedValueIsWrittenAndCountedAsPartialHistoryWhenTheCacheDoesNotCoverItAsync` | Fact | An abstraction with no archived value is written from the recomputation although the cache was emptied, and the row is counted as partial history.                                                   |

### ReprocessingReplayCarryOverTests

`Jube.Test.Service.Reprocessing.ReprocessingReplayCarryOverTests` — 7 tests. Category: Service. Collection: Database.

| Test                                                                       | Kind | Verifies                                                                                                                                                           |
|----------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ACounterWithNoArchivedValueIsAbsentFromTheRewrittenRecordNotZeroAsync`    | Fact | A counter the archived document holds no value for is absent from the rewritten document and has no Archive Key, not zero.                                         |
| `ARuleThatReadsACarriedOverCounterSeesTheArchivedValueAsync`               | Fact | With the live counter stores emptied, an Activation Rule that reads a counter during the replay sees the archived value.                                           |
| `AReplayRunTwiceLeavesTheSecondPassWithNoChangedRowsAsync`                 | Fact | A second replay over the same rows writes no version row, moves no Version, leaves the last rewritten date and the run on the row, and counts every row unchanged. |
| `ARowThatMatchesNoGatewayRuleIsLeftExactlyAsItWasAndCountedAsync`          | Fact | A row that matches no Gateway Rule on the replay keeps its document, columns and version, has no version row and is counted as left as it was.                     |
| `TheLastRewrittenDateIsSetOnARewrittenRowAndLeftNullOnAnUntouchedOneAsync` | Fact | The last rewritten date is set on a rewritten row and stays null on a row the replay left alone, while the created date does not move.                             |
| `AConversionErrorIsACategoryAndCarriesNoDatabaseTextAsync`                 | Fact | A value that does not convert is one counted error, the run completes with no failure text, and nothing stored holds the value or any database text.               |
| `AFailedRunReportsAFixedSentenceAndNeverTheDatabaseTextAsync`              | Fact | A run that fails on an unreachable report database reports the fixed sentence and none of the connection error text.                                               |

## Replay gate

### ReplayEffectsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Replay.ReplayEffectsTests` — 10 tests. Category: Unit.

| Test                                                      | Kind | Verifies                                                                                                                  |
|-----------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------|
| `ALiveInvocationAllowsEveryEffect`                        | Fact | The gate of a live invocation allows every declared effect.                                                               |
| `ALiveInvocationAllowsEveryEffectEvenWhenOptInsAreSet`    | Fact | An opt-in set on a live invocation changes nothing, as live allows everything.                                            |
| `AReplayAllowsNoEffectByDefault`                          | Fact | The gate of a replay with no opt-in allows no declared effect.                                                            |
| `TheHttpAdaptationOptInAllowsOnlyTheHttpAdaptationCall`   | Fact | The flag CallHttpAdaptations allows the HTTP Adaptation call and nothing else.                                            |
| `TheRemoteSvirfdOptInAllowsOnlyTheRemoteSvirfdLookup`     | Fact | The flag RemoteSvirfd allows the remote Svirfd lookup and nothing else.                                                   |
| `NoOptInEverAllowsAnAmqpPublishOrAnyEffectWithoutAnOptIn` | Fact | With every flag set, a replay still never publishes to AMQP and allows only the two effects that have a flag.             |
| `TheGateIsDerivedFromTheReprocessingInstanceOnThePayload` | Fact | A context is a replay exactly when its payload carries a reprocessing instance.                                           |
| `AContextWithNoPayloadIsLive`                             | Fact | A context with no payload reads as live.                                                                                  |
| `TheOptInsAreCarriedOnTheContextAndOnlyApplyToAReplay`    | Fact | The opt-ins set on the context reach the gate of a replay.                                                                |
| `TheGateIsAStructSoTheLivePathAllocatesNothing`           | Fact | The gate is a value type, and asking a live gate whether an effect is allowed allocates nothing measurable on the thread. |

### ActivationRuleLegacyNotificationTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ActivationRuleLegacyNotificationTests` — 3 tests. Category: Unit.

| Test                                                           | Kind   | Verifies                                                                   |
|----------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `ARuleFromVersionOneWithANotificationNotCarriedSendsItsOwn`    | Fact   | A rule from version one with a notification not carried sends its own.     |
| `ARuleWhoseNotificationWasCarriedOntoARangeLeavesItToTheRange` | Fact   | A rule whose notification was carried onto a range leaves it to the range. |
| `ARuleWithTheNotificationOffOrWithoutADestinationSendsNothing` | Theory | A rule with the notification off or without a destination sends nothing.   |

### ReplayDeclarationsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Replay.ReplayDeclarationsTests` — 6 tests. Category: Unit.

| Test                                                          | Kind | Verifies                                                                                                                                                                    |
|---------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryInvokeStageHasExactlyOneDeclaredReplayBehaviour`        | Fact | Every value of the invoke stage enumeration has exactly one entry in the declared list of stages, so a stage added without a decision on how a replay treats it fails here. |
| `EveryReplayEffectHasExactlyOneDeclaredReplayBehaviour`       | Fact | Every effect of the gate has exactly one entry in the declared list of effects.                                                                                             |
| `EveryDeclarationHasAStableNameADefinedBehaviourAndASummary`  | Fact | Names are unique and equal to the enumeration name, behaviours are defined, and each entry has a summary, which is the input to the generated documentation table.          |
| `TheEnumIdsOfTheDeclaredBehavioursAreStable`                  | Fact | Allowed, suppressed, recomputed and carried over keep the ids 1 to 4.                                                                                                       |
| `EveryDeclaredEffectIsSuppressedAndOnlyTwoCanBeOptedInto`     | Fact | Every gated effect is suppressed on a replay, and only the HTTP Adaptation call and the remote Svirfd lookup have an opt-in flag.                                           |
| `AStageThatLeavesTheProcessIsDeclaredSuppressedOrCarriedOver` | Fact | The HTTP Adaptation and TTL Counter stages are declared carried over, the HTTP Adaptation call itself suppressed, and the cache storage stage suppressed.                   |

### ReplayKeptActivationTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Replay.ReplayKeptActivationTests` — 8 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                                                           |
|-----------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------|
| `NothingIsContributedWhenTheArchivedTransactionWasNotElevated`              | Fact | A kept rule contributes nothing where the archived elevation is zero.                                              |
| `ARuleUnchangedSinceItWasArchivedContributesItsOwnElevation`                | Fact | A rule not changed since the archive, elevating no more than was recorded, contributes its own elevation.          |
| `ARuleUnchangedSinceItWasArchivedThatDoesNotElevateContributesNothing`      | Fact | A rule not changed since the archive that does not elevate contributes nothing.                                    |
| `ARuleThatNowElevatesMoreThanWasRecordedFallsBackToTheArchivedElevation`    | Fact | A rule that now elevates more than was recorded is not believed, and the archived elevation is the floor.          |
| `ARuleChangedSinceDeletedOrWithNoKnownDatesFallsBackToTheArchivedElevation` | Fact | A rule changed, gone or with an unknown date keeps the archived elevation as a floor.                              |
| `TheElevationIsTheHighestOfTheKeptAndTheReevaluatedRules`                   | Fact | The recomputed elevation is the highest of the kept and the re-evaluated contributions.                            |
| `AReplayNeverLowersTheRecordedElevationByOmission`                          | Fact | A floor holds the archived elevation whatever else is kept.                                                        |
| `AFlaggedRuleThatNoLongerMatchesLowersTheElevationByItsOwnContributionOnly` | Fact | With the flagged rule gone the elevation falls to the kept rule's own contribution, and to zero with nothing kept. |

### ReplayAbstractionCoverageTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Replay.ReplayAbstractionCoverageTests` — 6 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                               |
|---------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `AWindowIsCoveredWhenTheFetchWasNotAtItsLimit`                            | Fact | A fetch below its limit holds every entry, so the window is covered.                   |
| `AWindowIsCoveredWhenTheFetchAtItsLimitReachesBackToTheStartOfTheWindow`  | Fact | A fetch at its limit whose oldest entry is no newer than the window start is covered.  |
| `AWindowIsNotCoveredWhenTheFetchAtItsLimitStartsAfterTheStartOfTheWindow` | Fact | A fetch at its limit whose oldest entry is newer than the window start is not covered. |
| `AWindowIsNotCoveredWhenTheCacheNoLongerHoldsTheTransactionItself`        | Fact | A journal that no longer holds the transaction shows the cache expired past it.        |
| `AWindowIsNotCoveredWhenItStartsBeforeTheRetentionHorizonOfTheCache`      | Fact | A window that starts before the oldest history the cache keeps is not covered.         |
| `ARuleIsCoveredOnlyWhenItsGroupingKeyWasAssessedAsCovered`                | Fact | A rule never assessed, or assessed on a key the cache does not hold, is not covered.   |

### ReplayStageGateTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Replay.ReplayStageGateTests` — 4 tests. Category: Unit.

| Test                                                     | Kind | Verifies                                                                                                                 |
|----------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------|
| `AReplayExecutesNoHttpAdaptationAndWritesNoValueAsync`   | Fact | The HTTP Adaptation stage of a replay writes no value and no Archive Key.                                                |
| `AReplayDoesNotConsultTheLiveResponseElevationLimit`     | Fact | With the limit reached the suppression check answers true for a live invocation and false for a replay.                  |
| `AReplayAddsNothingToTheLiveResponseElevationLimitQueue` | Fact | A replay adds nothing to the response elevation limit queue where a live invocation adds one entry.                      |
| `AReplayLeavesTheModelCountersAndTheBillingJournalAlone` | Fact | A replay leaves the response elevation counters and the billing journal at zero where a live invocation increments them. |

### ReplayGateConventionTests

`Jube.Test.Convention.ReplayGateConventionTests` — 1 test. Category: Convention.

| Test                                                                     | Kind | Verifies                                                                                                                        |
|--------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------|
| `NoEngineCodeOutsideTheReplayGateTestsTheReprocessingInstanceIdDirectly` | Fact | No file of the engine outside the replay gate folder tests the reprocessing instance id directly, so every stage asks the gate. |

## Reprocessing runs card

Vitest specs under `Jube.App/Vue/src/reprocessing/__tests__`, run by `npm run test:unit`. These are hand-written rows.

| Spec                            | Verifies                                                                                                                                                                                      |
|---------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `model.spec.ts`                 | The unfinished statuses, the badge tones, and the order of the reasons a run cannot be started.                                                                                               |
| `ReprocessingRuns.spec.ts`      | Reprocess is disabled with its reason, a confirmed press posts only the rule id, a declined one posts nothing, a refusal message is shown, and the platform hold line appears only when held. |
| `ReprocessingRunsGrid.spec.ts`  | The status is shown by name, and Stop is offered only on an unfinished run to a user who may stop it.                                                                                         |
| `ReprocessingRunRecord.spec.ts` | The rule as run and the failure reason are shown, and missing record members say they were not recorded.                                                                                      |
