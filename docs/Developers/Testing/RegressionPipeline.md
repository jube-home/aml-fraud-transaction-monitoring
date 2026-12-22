---
layout: default
title: Regression Pipeline
nav_order: 42
parent: Testing
grand_parent: Developers
---

# Regression Pipeline

Tests that pin the behaviour of the invocation pipeline stages, activation rules, model synchronisation, the rule parser
and replay against the behaviour of the previous release, so that a change in any of them is noticed.

## Pipeline

### AbstractionRuleSyncAuditTests

`Jube.Test.Audit.Pipeline.Sync.AbstractionRuleSyncAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                                | Kind | Verifies                                                                                                                    |
|-----------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------|
| `ActiveAbstractionRulesCountAndSumTheAccountsHistoryAndInactiveDeletedAndBrokenRulesAreAbsentAsync` | Fact | Verifies that active abstraction rules count and sum the accounts history and inactive deleted and broken rules are absent. |

### AbstractionRulesWithSearchKeysStageAuditTests

`Jube.Test.Audit.Pipeline.ContextExtensions.AbstractionRulesWithSearchKeysStageAuditTests` — 9 tests. Category: Unit.

| Test                                                                                                 | Kind | Verifies                                                                                                                          |
|------------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------|
| `TheCurrentTransactionIsCountedAndSummedWithTheCachedHistoryAsync`                                   | Fact | Verifies that the current transaction is counted and summed with the cached history.                                              |
| `BothEndsOfTheWindowAreInclusiveSoAnEntryExactlyOnTheStartIsCountedAndOneMillisecondOlderIsNotAsync` | Fact | Verifies that both ends of the window are inclusive so an entry exactly on the start is counted and one millisecond older is not. |
| `TheFirstTransactionOfAnAccountIsStillCountedAndItsJournalWriteIsQueuedAsync`                        | Fact | Verifies that the first transaction of an account is still counted and its journal write is queued.                               |
| `AJournalEntryWhosePayloadIsNoLongerStoredIsSkippedWithoutAnErrorAsync`                              | Fact | Verifies that a journal entry whose payload is no longer stored is skipped without an error.                                      |
| `WithTheCacheDisabledNothingIsReadOrWrittenAndNoAbstractionIsProducedAsync`                          | Fact | Verifies that with the cache disabled nothing is read or written and no abstraction is produced.                                  |
| `OnlyTheSearchKeysPresentInThePayloadAreReadAndRulesOnAnAbsentKeyAggregateToZeroAsync`               | Fact | Verifies that only the search keys present in the payload are read and rules on an absent key aggregate to zero.                  |
| `ARuleWhoseDelegateThrowsDoesNotStopTheNextRuleOrTheInvocationAsync`                                 | Fact | Verifies that a rule whose delegate throws does not stop the next rule or the invocation.                                         |
| `AFailedSortedSetReadForOneKeyZeroesItsRulesLogsTheKeyAndLeavesTheOtherKeyAsync`                     | Fact | Verifies that a failed sorted set read for one key zeroes its rules logs the key and leaves the other key.                        |
| `ACacheBackedRuleTakesItsValueFromTheCacheAndACacheMissMeansZeroAsync`                               | Fact | Verifies that a cache backed rule takes its value from the cache and a cache miss means zero.                                     |

### ActivationClaimAuditTests

`Jube.Test.Audit.Pipeline.ActivationRules.ActivationClaimAuditTests` — 2 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                                         |
|---------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `AClaimIsGrantedOncePerTenantModelRuleAndEntryAndRefusedOnTheRepeatAsync` | Fact | Verifies that a claim is granted once per tenant model rule and entry and refused on the repeat. |
| `ReleasingTheClaimsLetsTheSameEntryClaimAgainAsync`                       | Fact | Verifies that releasing the claims lets the same entry claim again.                              |

### ActivationIterationCharacterisationAuditTests

`Jube.Test.Audit.Pipeline.ActivationRules.ActivationIterationCharacterisationAuditTests` — 2 tests. Category: Unit.

| Test                                                                                                 | Kind   | Verifies                                                                                                                      |
|------------------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------|
| `TheReprocessingFlagOfARuleHasNoEffectOnALiveTransactionAsync`                                       | Theory | Verifies that the reprocessing flag of a rule has no effect on a live transaction.                                            |
| `ASuppressedRuleIsListedButElevatesNothingAndCreatesNoCaseWhileAnUnsuppressedContextIsElevatedAsync` | Fact   | Verifies that a suppressed rule is listed but elevates nothing and creates no case while an unsuppressed context is elevated. |

### ActivationRuleSyncAuditTests

`Jube.Test.Audit.Pipeline.Sync.ActivationRuleSyncAuditTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind | Verifies                                                                                                   |
|--------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------|
| `RulesAreOrderedByPriorityAndOnlyThoseThatMatchActivateWithTheHighestElevationAsync` | Fact | Verifies that rules are ordered by priority and only those that match activate with the highest elevation. |
| `ARuleWithEveryNullableColumnNullTakesTheDocumentedDefaultsAsync`                    | Fact | Verifies that a rule with every nullable column null takes the documented defaults.                        |
| `ARuleWhoseAbstractionDoesNotExistIsLeftOutWhileTheGoodRuleStillActivatesAsync`      | Fact | Verifies that a rule whose abstraction does not exist is left out while the good rule still activates.     |

### AdaptationInputExtractionAuditTests

`Jube.Test.Audit.Pipeline.ContextExtensions.AdaptationInputExtractionAuditTests` — 6 tests. Category: Unit.

| Test                                                                        | Kind   | Verifies                                                                                                  |
|-----------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------|
| `CleanNameStripsTheNamespaceAndKeepsTheRestOfASvirfdPath`                   | Theory | Verifies that clean name strips the namespace and keeps the rest of a svirfd path.                        |
| `OnlyAProcessingTypeOfSevenNamingACalculationIsRemappedToSix`               | Theory | Verifies that only a processing type of seven naming a calculation is remapped to six.                    |
| `ANumberIsReadFromTheSourceTheProcessingTypeNamesAndAMissingNameIsNotFound` | Theory | Verifies that a number is read from the source the processing type names and a missing name is not found. |
| `AnIntegerPayloadFieldIsReadAsItsNumber`                                    | Fact   | Verifies that an integer payload field is read as its number.                                             |
| `EachProcessingTypeMapsToItsProtocolSourceAndTheRestToAbstraction`          | Theory | Verifies that each processing type maps to its protocol source and the rest to abstraction.               |
| `TextIsInvariantUnderAGermanCultureAndAnAbsentValueIsNotFound`              | Fact   | Verifies that text is invariant under a german culture and an absent value is not found.                  |

### AdvancedAnalyticsVariableRowsAuditTests

`Jube.Test.Audit.Pipeline.Sync.AdvancedAnalyticsVariableRowsAuditTests` — 3 tests. Category: Unit.

| Test                                                                    | Kind   | Verifies                                                                                             |
|-------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `AMissingVariablesDocumentIsRefusedWithTheNoVariablesMessage`           | Theory | Verifies that a missing variables document is refused with the no variables message.                 |
| `ADocumentOfJsonNullIsRefusedAsEmptyAndGarbageIsRefusedAsAParseFailure` | Fact   | Verifies that a document of json null is refused as empty and garbage is refused as a parse failure. |
| `AValidArrayOfTwoRowsIsReadBackInOrderWithItsNamesAndProcessingTypes`   | Fact   | Verifies that a valid array of two rows is read back in order with its names and processing types.   |

### AsyncQueueBoundaryAuditTests

`Jube.Test.Audit.Pipeline.Invoke.AsyncQueueBoundaryAuditTests` — 1 test. Category: Unit.

| Test                                                                                  | Kind | Verifies                                                                                                         |
|---------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------|
| `TheGuardIsCountAtOrAboveTheMaximumSoTheLastFreeSlotIsAcceptedAndTheNextRefusedAsync` | Fact | Verifies that the guard is count at or above the maximum so the last free slot is accepted and the next refused. |

### CachedPayloadDecoderAuditTests

`Jube.Test.Audit.Pipeline.ContextExtensions.CachedPayloadDecoderAuditTests` — 2 tests. Category: Unit.

| Test                                                                                          | Kind | Verifies                                                                                                                    |
|-----------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------|
| `TheReferenceDateIndexAndMappedIndexesAreDecodedByNameAndUnmappedOrNegativeIndexesAreSkipped` | Fact | Verifies that the reference date index and mapped indexes are decoded by name and unmapped or negative indexes are skipped. |
| `AMissingParseIndexStillDecodesTheReferenceDateAndDropsEveryOtherIndex`                       | Fact | Verifies that a missing parse index still decodes the reference date and drops every other index.                           |

### CompiledRuleArgumentOrderAuditTests

`Jube.Test.Audit.Pipeline.Parser.CompiledRuleArgumentOrderAuditTests` — 2 tests. Category: Unit.

| Test                                                  | Kind   | Verifies                                                              |
|-------------------------------------------------------|--------|-----------------------------------------------------------------------|
| `EverySourceReachesTheRuleThroughItsOwnArgumentAsync` | Fact   | Verifies that every source reaches the rule through its own argument. |
| `ChangingAnyOneSourceMakesTheRuleFalseAsync`          | Theory | Verifies that changing any one source makes the rule false.           |

### EntityApprovalVersionAuditTests

`Jube.Test.Audit.Pipeline.Sync.EntityApprovalVersionAuditTests` — 7 tests. Category: Unit.

| Test                                                                                       | Kind | Verifies                                                                                                                  |
|--------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------|
| `OneApprovalWithNoRecordedRequirementIsEnoughWhereTheDefaultIsOne`                         | Fact | Verifies that one approval with no recorded requirement is enough where the default is one.                               |
| `TheSameApproverInADifferentCaseCountsOnceAgainstARequirementOfTwo`                        | Fact | Verifies that the same approver in a different case counts once against a requirement of two.                             |
| `TwoDistinctApproversMeetARequirementOfTwo`                                                | Fact | Verifies that two distinct approvers meet a requirement of two.                                                           |
| `AVersionShortOfItsRequiredApprovalsFallsBackToTheLastFullyApprovedVersion`                | Fact | Verifies that a version short of its required approvals falls back to the last fully approved version.                    |
| `ARejectionOnAVersionVoidsItsApprovalsAndAnEarlierApprovedVersionStaysLive`                | Fact | Verifies that a rejection on a version voids its approvals and an earlier approved version stays live.                    |
| `AnApprovalOfAVersionNewerThanTheCurrentOneAndNoRowsAtAllYieldNoEffectiveVersion`          | Fact | Verifies that an approval of a version newer than the current one and no rows at all yield no effective version.          |
| `TheRequirementOfAVersionIsTheLargestRecordedOnItsApprovalsOrTheDefaultWhenNoneIsRecorded` | Fact | Verifies that the requirement of a version is the largest recorded on its approvals or the default when none is recorded. |

### ExhaustiveAdaptationBudgetAuditTests

`Jube.Test.Audit.Pipeline.ContextExtensions.ExhaustiveAdaptationBudgetAuditTests` — 2 tests. Category: Unit.

| Test                                                                       | Kind | Verifies                                                                                             |
|----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `ADefaultOrUnparsableSettingOrNoEnvironmentGivesTheOneSecondBudget`        | Fact | Verifies that a default or unparsable setting or no environment gives the one second budget.         |
| `APositiveSettingIsTheBudgetInMillisecondsAndZeroOrNegativeMeansUnlimited` | Fact | Verifies that a positive setting is the budget in milliseconds and zero or negative means unlimited. |

### GatewayReplayAuditTests

`Jube.Test.Audit.Pipeline.ContextExtensions.GatewayReplayAuditTests` — 2 tests. Category: Unit.

| Test                                                                                         | Kind | Verifies                                                                                                            |
|----------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------|
| `AReplayEvaluatesAndMatchesTheGatewayRuleWhateverTheDrawAndLeavesEveryCounterUntouchedAsync` | Fact | Verifies that a replay evaluates and matches the gateway rule whatever the draw and leaves every counter untouched. |
| `ALiveTransactionWithTheSameDrawAboveTheSampleMatchesNothingAndAMatchCountsItselfAsync`      | Fact | Verifies that a live transaction with the same draw above the sample matches nothing and a match counts itself.     |

### GatewayRuleSyncAuditTests

`Jube.Test.Audit.Pipeline.Sync.GatewayRuleSyncAuditTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                                  | Kind | Verifies                                                                                                    |
|---------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------|
| `OnlyTheActiveLiveGatewayRuleIsSynchronisedWithItsNameSampleAndMaximumElevationAsync` | Fact | Verifies that only the active live gateway rule is synchronised with its name sample and maximum elevation. |
| `ANullSampleAndNullMaximumSynchroniseAsZeroSoNothingIsEverSampledIntoTheModelAsync`   | Fact | Verifies that a null sample and null maximum synchronise as zero so nothing is ever sampled into the model. |
| `ARuleThatDoesNotCompileIsLeftOutAndDoesNotStopTheModelAsync`                         | Fact | Verifies that a rule that does not compile is left out and does not stop the model.                         |
| `ARuleUsingRestrictedTokensIsNeverCompiledAndLeavesNoErrorRowAsync`                   | Fact | Verifies that a rule using restricted tokens is never compiled and leaves no error row.                     |

### HostileRuleAllRuleTypesAuditTests

`Jube.Test.Audit.Pipeline.Parser.HostileRuleAllRuleTypesAuditTests` — 1 test. Category: Unit.

| Test                                                                         | Kind   | Verifies                                                                                                |
|------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------|
| `AHostileRuleNeverCompilesAsAnAbstractionRuleACalculationOrAnInlineFunction` | Theory | Verifies that a hostile rule never compiles as an abstraction rule a calculation or an inline function. |

### InlineScriptHookIndexAuditTests

`Jube.Test.Audit.Pipeline.InlineScriptEvents.InlineScriptHookIndexAuditTests` — 2 tests. Category: Unit.

| Test                                                                                | Kind | Verifies                                                                                                          |
|-------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------|
| `HooksOnTheSameStageAreReturnedInPriorityOrderAndAScriptAddedLaterRebuildsTheIndex` | Fact | Verifies that hooks on the same stage are returned in priority order and a script added later rebuilds the index. |
| `ASettingOfFalseForTheEventsYieldsTheEmptyIndexWithNoHooks`                         | Fact | Verifies that a setting of false for the events yields the empty index with no hooks.                             |

### KeepArchivedActivationAuditTests

`Jube.Test.Audit.Pipeline.ActivationRules.KeepArchivedActivationAuditTests` — 4 tests. Category: Unit.

| Test                                                                                                 | Kind   | Verifies                                                                                                                            |
|------------------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------|
| `AnArchivedShadowActivationOfARuleNotFlaggedForReprocessingIsKeptAsAShadowAndNotCounted`             | Fact   | Verifies that an archived shadow activation of a rule not flagged for reprocessing is kept as a shadow and not counted.             |
| `ARuleNoLongerActiveKeepsItsArchivedActivationTheCountThePrevailingRuleAndTheArchivedElevationFloor` | Fact   | Verifies that a rule no longer active keeps its archived activation the count the prevailing rule and the archived elevation floor. |
| `AnArchivedFloorNeverLowersAHigherMarkAndZeroNeverApplies`                                           | Theory | Verifies that an archived floor never lowers a higher mark and zero never applies.                                                  |
| `AnArchivedFloorAtOrAboveTheMarkReplacesTheValueAndAllFourPresentationFields`                        | Fact   | Verifies that an archived floor at or above the mark replaces the value and all four presentation fields.                           |

### LiteralBoundaryInjectionAuditTests

`Jube.Test.Audit.Pipeline.Parser.LiteralBoundaryInjectionAuditTests` — 1 test. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                                       |
|-----------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------|
| `CodeHiddenAroundALiteralBoundaryNeverCompilesAndIsReportedAsRefused` | Theory | Verifies that code hidden around a literal boundary never compiles and is reported as refused. |

### ModelIsolationAuditTests

`Jube.Test.Audit.Pipeline.Invoke.ModelIsolationAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                       | Kind | Verifies                                                                                         |
|----------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `PayloadHistoryOfOneModelIsNotVisibleToAnotherModelForTheSameAccountAsync` | Fact | Verifies that payload history of one model is not visible to another model for the same account. |

### ModelSnapshotBuilderAuditTests

`Jube.Test.Audit.Pipeline.Snapshots.ModelSnapshotBuilderAuditTests` — 3 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                                       |
|-----------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `ActivationRuleCountersAreCarriedForwardByIdAcrossAPublishAndNewRulesStartAtZero` | Fact | Verifies that activation rule counters are carried forward by id across a publish and new rules start at zero. |
| `ARemovedActivationRuleLosesItsCountersAndARecreatedOneStartsAtZero`              | Fact | Verifies that a removed activation rule loses its counters and a recreated one starts at zero.                 |
| `GatewayRuleCountersAreCarriedForwardByIdAndARemovedGatewayRuleIsAbsent`          | Fact | Verifies that gateway rule counters are carried forward by id and a removed gateway rule is absent.            |

### ModelsInScopeAuditTests

`Jube.Test.Audit.Pipeline.Sync.ModelsInScopeAuditTests` — 2 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                                      |
|-----------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `ASynchronisationScopeRestrictsTheModelsAndNullMeansEveryActiveModel` | Theory | Verifies that a synchronisation scope restricts the models and null means every active model. |
| `AModelOutsideAScopeIsNotInScope`                                     | Fact   | Verifies that a model outside a scope is not in scope.                                        |

### PipelineFailureContractAuditTests

`Jube.Test.Audit.Pipeline.Invoke.PipelineFailureContractAuditTests` — 6 tests. Category: Unit.

| Test                                                                                           | Kind | Verifies                                                                                                                |
|------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------|
| `AStageFailureOnALiveSynchronousInvocationIsLoggedSwallowedAndLeavesTheRequestRetriableAsync`  | Fact | Verifies that a stage failure on a live synchronous invocation is logged swallowed and leaves the request retriable.    |
| `AFutureReferenceDateIsRejectedBeforeAnyStageRunsAndLeavesNothingBehindAsync`                  | Fact | Verifies that a future reference date is rejected before any stage runs and leaves nothing behind.                      |
| `AFailureOfAnInvocationFromTheAsynchronousQueueIsPermanentSoThePoisonMessageIsNotRetriedAsync` | Fact | Verifies that a failure of an invocation from the asynchronous queue is permanent so the poison message is not retried. |
| `AFailureDuringAReplayRowIsRethrownToTheReplayRunnerAsync`                                     | Fact | Verifies that a failure during a replay row is rethrown to the replay runner.                                           |
| `ACancellationRaisedInsideAStagePropagatesAndFailsTheIdempotencyClaimAsync`                    | Fact | Verifies that a cancellation raised inside a stage propagates and fails the idempotency claim.                          |
| `ATransportFailureAfterACaseClaimReleasesTheClaimSoARetryCanCreateTheCaseAsync`                | Fact | Verifies that a transport failure after a case claim releases the claim so a retry can create the case.                 |

### PipelineGatewayGateAuditTests

`Jube.Test.Audit.Pipeline.Invoke.PipelineGatewayGateAuditTests` — 2 tests. Category: Unit.

| Test                                                                                            | Kind | Verifies                                                                                                                 |
|-------------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------|
| `ATransactionThatMatchesNoGatewayRuleRunsNoLaterStageButStillWritesAZeroElevationResponseAsync` | Fact | Verifies that a transaction that matches no gateway rule runs no later stage but still writes a zero elevation response. |
| `ATransactionThatMatchesAGatewayRuleRunsTheLaterStagesAsync`                                    | Fact | Verifies that a transaction that matches a gateway rule runs the later stages.                                           |

### PipelineSettingsDefaultsAuditTests

`Jube.Test.Audit.Pipeline.Invoke.PipelineSettingsDefaultsAuditTests` — 1 test. Category: Unit.

| Test                                                               | Kind   | Verifies                                                                                    |
|--------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------|
| `ASettingTheStagesReadKeepsItsMasterDefaultWhenNothingOverridesIt` | Theory | Verifies that a setting the stages read keeps its master default when nothing overrides it. |

### PipelineStageOrderAuditTests

`Jube.Test.Audit.Pipeline.Invoke.PipelineStageOrderAuditTests` — 3 tests. Category: Unit.

| Test                                                                                        | Kind | Verifies                                                                                                            |
|---------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------|
| `ALiveInvocationThatMatchesTheGatewayRaisesEveryStageInThePipelineOrderAsync`               | Fact | Verifies that a live invocation that matches the gateway raises every stage in the pipeline order.                  |
| `ALiveInvocationThatMatchesNoGatewayRuleSkipsEveryStageBetweenTheGatewayAndTheWriteAsync`   | Fact | Verifies that a live invocation that matches no gateway rule skips every stage between the gateway and the write.   |
| `AReplayRaisesTheSameStagesAsALiveMatchExceptTheIdempotencyStageWhichReplaySuppressesAsync` | Fact | Verifies that a replay raises the same stages as a live match except the idempotency stage which replay suppresses. |

### ReplaceTokensAuditTests

`Jube.Test.Audit.Pipeline.Models.ReplaceTokensAuditTests` — 5 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                                      |
|-----------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `EveryNamespaceIsReplacedWithItsValueIgnoringTheCaseOfTheNamespace`   | Fact   | Verifies that every namespace is replaced with its value ignoring the case of the namespace.  |
| `NumbersAreWrittenWithTheInvariantCultureWhateverTheCurrentCultureIs` | Fact   | Verifies that numbers are written with the invariant culture whatever the current culture is. |
| `TheEncodeFunctionIsAppliedToEveryReplacedValueAndOnlyToThose`        | Fact   | Verifies that the encode function is applied to every replaced value and only to those.       |
| `ANullOrEmptyInputIsReturnedUnchanged`                                | Theory | Verifies that a null or empty input is returned unchanged.                                    |
| `ATokenWithNoNamespaceSeparatorAndAnUnknownNamespaceAreLeftAlone`     | Fact   | Verifies that a token with no namespace separator and an unknown namespace are left alone.    |

### ReplayArchivedTransactionReaderAuditTests

`Jube.Test.Audit.Pipeline.Replay.ReplayArchivedTransactionReaderAuditTests` — 4 tests. Category: Unit.

| Test                                                                                 | Kind | Verifies                                                                                                          |
|--------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------|
| `TheRowColumnsTakePrecedenceOverTheDocumentForElevationAndActivationCount`           | Fact | Verifies that the row columns take precedence over the document for elevation and activation count.               |
| `WithNoRowColumnsTheDocumentSuppliesThemAndTheArchivedDateIsTheRowCreatedDate`       | Fact | Verifies that with no row columns the document supplies them and the archived date is the row created date.       |
| `ADocumentWithNeitherElevationNorCountReadsAsZeroAndActivationsKeepTheirFlags`       | Fact | Verifies that a document with neither elevation nor count reads as zero and activations keep their flags.         |
| `CountersKeepOnlyNumericValuesAndTagsKeepOnlyStringsAndDateLikePayloadTextStaysText` | Fact | Verifies that counters keep only numeric values and tags keep only strings and date like payload text stays text. |

### ReplayDeclarationsTableAuditTests

`Jube.Test.Audit.Pipeline.Replay.ReplayDeclarationsTableAuditTests` — 2 tests. Category: Unit.

| Test                                           | Kind   | Verifies                                                             |
|------------------------------------------------|--------|----------------------------------------------------------------------|
| `EveryInvokeStageHasExactlyOneDeclaration`     | Fact   | Verifies that every invoke stage has exactly one declaration.        |
| `EachStageDeclaresTheBehaviourAReplayHasItRun` | Theory | Verifies that each stage declares the behaviour a replay has it run. |

### ReplayEffectsTableAuditTests

`Jube.Test.Audit.Pipeline.Replay.ReplayEffectsTableAuditTests` — 3 tests. Category: Unit.

| Test                                                                    | Kind   | Verifies                                                                                            |
|-------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `LiveAllowsEveryEffectAndAReplayAllowsNoneWithoutAnOptIn`               | Theory | Verifies that live allows every effect and a replay allows none without an opt in.                  |
| `AnOptInReleasesOnlyTheEffectThatDeclaresItAsRequired`                  | Theory | Verifies that an opt in releases only the effect that declares it as required.                      |
| `EveryEffectIsDeclaredExactlyOnceAndOnlyTheTwoRemoteEffectsNameAnOptIn` | Fact   | Verifies that every effect is declared exactly once and only the two remote effects name an opt in. |

### ReplayFieldConverterAuditTests

`Jube.Test.Audit.Pipeline.Replay.ReplayFieldConverterAuditTests` — 6 tests. Category: Unit.

| Test                                                                       | Kind   | Verifies                                                                                                |
|----------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------|
| `AnIntegerFieldAcceptsWholeNumbersAndRefusesFractionsGarbageAndOverflow`   | Theory | Verifies that an integer field accepts whole numbers and refuses fractions garbage and overflow.        |
| `ADoubleFieldAcceptsFiniteNumbersAndRefusesNaNInfinityAndNonNumbers`       | Theory | Verifies that a double field accepts finite numbers and refuses na n infinity and non numbers.          |
| `ADateFieldAcceptsAnIsoStringAndRefusesAnIntegerAndGarbage`                | Theory | Verifies that a date field accepts an iso string and refuses an integer and garbage.                    |
| `ABooleanFieldAcceptsTheListedSpellingsAndRefusesTheRest`                  | Theory | Verifies that a boolean field accepts the listed spellings and refuses the rest.                        |
| `ATextFieldKeepsTheTextOfAnyScalarAndANullIsAcceptedWithoutAddingAnything` | Fact   | Verifies that a text field keeps the text of any scalar and a null is accepted without adding anything. |
| `AnIntegerWiderThanSixtyFourBitsIsRefusedAsAFieldThatDoesNotConvert`       | Fact   | An integer wider than sixty four bits is refused as a field that does not convert and adds no key.      |

### ReplayPayloadBuilderAuditTests

`Jube.Test.Audit.Pipeline.Replay.ReplayPayloadBuilderAuditTests` — 3 tests. Category: Unit.

| Test                                                                                         | Kind | Verifies                                                                                                                   |
|----------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------|
| `EachArchivedFieldIsConvertedToItsDeclaredTypeAndInlineFunctionResultsAreLeftToBeRecomputed` | Fact | Verifies that each archived field is converted to its declared type and inline function results are left to be recomputed. |
| `AFieldMissingFromTheArchivedDocumentAddsNothingAndNoDefaultIsApplied`                       | Fact | Verifies that a field missing from the archived document adds nothing and no default is applied.                           |
| `ADocumentThatIsNotJsonIsReportedUnreadableAndAFieldThatCannotConvertNamesTheField`          | Fact | Verifies that a document that is not json is reported unreadable and a field that cannot convert names the field.          |

### ResponseElevationBoundaryAuditTests

`Jube.Test.Audit.Pipeline.ActivationRules.ResponseElevationBoundaryAuditTests` — 2 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                                             |
|---------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `TheGatewayLimitAndTheModelMaximumCapTheElevationAndCountTheirOwnBreach`  | Theory | Verifies that the gateway limit and the model maximum cap the elevation and count their own breach.  |
| `ALowerElevationAfterAHigherOneChangesNothingNotEvenTheContentOrRedirect` | Fact   | Verifies that a lower elevation after a higher one changes nothing not even the content or redirect. |

### ResponseElevationFieldsAuditTests

`Jube.Test.Audit.Pipeline.ActivationRules.ResponseElevationFieldsAuditTests` — 1 test. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                                                 |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------|
| `TheFiveFieldsAlwaysComeFromTheRuleThatLastRaisedOrMatchedTheHighWaterMark` | Fact | Verifies that the five fields always come from the rule that last raised or matched the high water mark. |

### ResponseElevationRangeBoundaryAuditTests

`Jube.Test.Audit.Pipeline.ActivationRules.ResponseElevationRangeBoundaryAuditTests` — 2 tests. Category: Unit.

| Test                                                                 | Kind   | Verifies                                                                                  |
|----------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------|
| `BothEndsOfARangeAreInclusiveAndAFractionIsTruncatedNotRoundedAsync` | Theory | Verifies that both ends of a range are inclusive and a fraction is truncated not rounded. |
| `AnElevationAboveEveryRangeNamesNothingAndHoldsNothingAsync`         | Fact   | Verifies that an elevation above every range names nothing and holds nothing.             |

### ResponseElevationRangeNotificationAuditTests

`Jube.Test.Audit.Pipeline.ActivationRules.ResponseElevationRangeNotificationAuditTests` — 6 tests. Category: Unit.

| Test                                                                                                   | Kind | Verifies                                                                                                                        |
|--------------------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------|
| `NothingIsQueuedWhenNotificationIsGloballyDisabledAsync`                                               | Fact | Verifies that nothing is queued when notification is globally disabled.                                                         |
| `ARangeWithNeitherNotificationNorEndpointNamesTheElevationAndQueuesNothingAsync`                       | Fact | Verifies that a range with neither notification nor endpoint names the elevation and queues nothing.                            |
| `AnEnabledNotificationIsQueuedOnceWithTheConfiguredDestinationSubjectBodyAndTypeAsync`                 | Fact | Verifies that an enabled notification is queued once with the configured destination subject body and type.                     |
| `WithIdempotencyOnTheSameEntryAndRangeQueuesOnlyOneNotificationAsync`                                  | Fact | Verifies that with idempotency on the same entry and range queues only one notification.                                        |
| `TheNotificationClaimIsIndependentOfTheCaseCreationClaimForTheSameGuidAsync`                           | Fact | Verifies that the notification claim is independent of the case creation claim for the same guid.                               |
| `PayloadAndAbstractionTokensAreReplacedInDestinationSubjectAndBodyAndUnknownTokensAreLeftAsTypedAsync` | Fact | Verifies that payload and abstraction tokens are replaced in destination subject and body and unknown tokens are left as typed. |

### RestrictedLanguageWordsAuditTests

`Jube.Test.Audit.Pipeline.Parser.RestrictedLanguageWordsAuditTests` — 3 tests. Category: Unit.

| Test                                                               | Kind   | Verifies                                                                                        |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `AVisualBasicWordOutsideTheAllowListIsRefusedAtTheFirstOccurrence` | Theory | Verifies that a visual basic word outside the allow list is refused at the first occurrence.    |
| `ALineIndentedWithATabIsNotSplitOnTheTabSoTheTabbedWordIsRefused`  | Fact   | Verifies that a line indented with a tab is not split on the tab so the tabbed word is refused. |
| `EveryRefusedRuleReportsOneErrorPerRefusedWordInOrder`             | Fact   | Verifies that every refused rule reports one error per refused word in order.                   |

### RuleEditPickupAuditTests

`Jube.Test.Audit.Pipeline.Sync.RuleEditPickupAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                     | Kind | Verifies                                                                                                       |
|------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `AnEditedRuleIsLiveOnlyAfterTheNextSynchronisationAndTheSnapshotGenerationAdvancesAsync` | Fact | Verifies that an edited rule is live only after the next synchronisation and the snapshot generation advances. |

### RuleLimitsBoundaryAuditTests

`Jube.Test.Audit.Pipeline.Parser.RuleLimitsBoundaryAuditTests` — 3 tests. Category: Unit.

| Test                                                                 | Kind   | Verifies                                                                                        |
|----------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `ARuleOfExactlyTheMaximumLengthIsParsedAndOneCharacterMoreIsRefused` | Theory | Verifies that a rule of exactly the maximum length is parsed and one character more is refused. |
| `ParenthesesNestedToTheLimitAreAcceptedAndOneDeeperIsRefused`        | Theory | Verifies that parentheses nested to the limit are accepted and one deeper is refused.           |
| `AChainOfNotKeywordsToTheLimitIsAcceptedAndOneLongerIsRefused`       | Theory | Verifies that a chain of not keywords to the limit is accepted and one longer is refused.       |

### RuleParseClassNameAuditTests

`Jube.Test.Audit.Pipeline.Parser.RuleParseClassNameAuditTests` — 2 tests. Category: Unit.

| Test                                                             | Kind   | Verifies                                                                                 |
|------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `EachRuleTypeIsGivenItsWrapperClassNameAndUnknownTypesNone`      | Theory | Verifies that each rule type is given its wrapper class name and unknown types none.     |
| `TheEngineReferencesAreExactlyTheListedAssembliesForTheRuleType` | Theory | Verifies that the engine references are exactly the listed assemblies for the rule type. |

### SanctionMatchDetailLimitAuditTests

`Jube.Test.Audit.Pipeline.ContextExtensions.SanctionMatchDetailLimitAuditTests` — 2 tests. Category: Unit.

| Test                                                                          | Kind   | Verifies                                                                                                   |
|-------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------|
| `TheMatchDetailMaximumIsClampedToZeroToFiftyAndFallsBackToFiveWhenUnparsable` | Theory | Verifies that the match detail maximum is clamped to zero to fifty and falls back to five when unparsable. |
| `WithNoEnvironmentTheMatchDetailMaximumIsFive`                                | Fact   | Verifies that with no environment the match detail maximum is five.                                        |

### SnapshotPinningStageAuditTests

`Jube.Test.Audit.Pipeline.Snapshots.SnapshotPinningStageAuditTests` — 2 tests. Category: Unit.

| Test                                                                                       | Kind | Verifies                                                                                                            |
|--------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------|
| `AnInvocationPinnedBeforeAPublishActivatesTheOldRuleSetWhileALaterOneActivatesTheNewAsync` | Fact | Verifies that an invocation pinned before a publish activates the old rule set while a later one activates the new. |
| `AnInvocationPinnedBeforeAnAdvancedAnalyticsModelIsPublishedProducesNoAdaptationAsync`     | Fact | Verifies that an invocation pinned before an advanced analytics model is published produces no adaptation.          |

### TokenAllowListAuditTests

`Jube.Test.Audit.Pipeline.Parser.TokenAllowListAuditTests` — 4 tests. Category: Unit.

| Test                                                                                | Kind   | Verifies                                                                                                       |
|-------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------|
| `ASeparatorBuiltConstructIsRefusedAtTheFirstWordOutsideTheAllowList`                | Theory | Verifies that a separator built construct is refused at the first word outside the allow list.                 |
| `EveryWordOfTheConstructorsAllowListParsesWithNoInstallationTokens`                 | Theory | Verifies that every word of the constructors allow list parses with no installation tokens.                    |
| `EveryStaticMethodNameOfTheDictionaryExtensionsIsAllowedByTheConstructorExceptEval` | Fact   | Verifies that every static method name of the dictionary extensions is allowed by the constructor except eval. |
| `AWordJustOutsideTheAllowListIsRefusedWhereItsNeighbourIsAccepted`                  | Fact   | Verifies that a word just outside the allow list is refused where its neighbour is accepted.                   |

### TokenCaseInsensitivityAuditTests

`Jube.Test.Audit.Pipeline.Parser.TokenCaseInsensitivityAuditTests` — 2 tests. Category: Unit.

| Test                                               | Kind   | Verifies                                                                  |
|----------------------------------------------------|--------|---------------------------------------------------------------------------|
| `TheLanguageWordsAreAcceptedInAnySpellingOfCase`   | Theory | Verifies that the language words are accepted in any spelling of case.    |
| `AWordOutsideTheAllowListIsRefusedWhateverItsCase` | Fact   | Verifies that a word outside the allow list is refused whatever its case. |

### WaitReadTasksAuditTests

`Jube.Test.Audit.Pipeline.ContextExtensions.WaitReadTasksAuditTests` — 1 test. Category: Unit.

| Test                                                                                             | Kind | Verifies                                                                                                                   |
|--------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------|
| `AFaultedReadTaskDoesNotStopTheInvocationIsCountedAndTheCompletedTasksResultIsStillAppliedAsync` | Fact | Verifies that a faulted read task does not stop the invocation is counted and the completed tasks result is still applied. |
