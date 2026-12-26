---
layout: default
title: Data Access, Migrations and Archive
nav_order: 22
parent: Testing
grand_parent: Developers
---

# Data Access, Migrations and Archive

Tests of the data layer itself: repositories, migrations, reporting SQL, resilient Npgsql behaviour, archive writes,
preservation and volume characteristics.

## Archive writes

### ArchiveReprocessingWriteTests

`Jube.Test.ArchiveWrites.ArchiveReprocessingWriteTests` — 9 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind | Verifies                                                                                                                                                              |
|--------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `UnchangedKeysAreLeftAloneWithoutAVersionAsync`                                      | Fact | Unchanged keys are left alone without a version.                                                                                                                      |
| `AChangedKeyIsVersionedAndUpdatedInPlaceAsync`                                       | Fact | A changed key is versioned and updated in place.                                                                                                                      |
| `NewKeysAreAddedAndKeysNoLongerProducedAreLogicallyDeletedAndKeepTheirVersionsAsync` | Fact | New keys are added and keys no longer produced are logically deleted, with their versions kept.                                                                       |
| `ARequestKeyThatReturnsAfterBeingDroppedIsRevivedInsteadOfCollidingAsync`            | Fact | A request key dropped by one reprocessing and produced again by the next is revived in place, with its version advanced, rather than colliding with the unique index. |
| `AnotherRecordsKeysAreNeverTouchedAsync`                                             | Fact | Another records keys are never touched.                                                                                                                               |
| `TheArchiveRecordIsVersionedAndUpdatedAsync`                                         | Fact | The archive record is versioned and updated.                                                                                                                          |
| `ABatchUpdatesEveryRecordInOneGoAndReportsTheOnesThatAreGoneAsync`                   | Fact | A batch updates every record in one go and reports the ones that are gone.                                                                                            |
| `ABatchVersionCarriesTheLastRewrittenDateOfTheRecordItSupersedesAsync`               | Fact | A batch update copies the last rewritten date of the record it supersedes into its version, null for a record never rewritten.                                        |
| `UpdatingAnArchiveRecordThatDoesNotExistThrowsAsync`                                 | Fact | Updating an archive record that does not exist throws.                                                                                                                |

### ArchiveKeyUpsertTests

`Jube.Test.ArchiveWrites.ArchiveKeyUpsertTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                                         | Kind | Verifies                                                                                                                                                                                                                                                                                             |
|----------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AReprocessingStyleReplaceOfANonRequestKindUpsertsOnTheUniqueIndexAndLeavesNoDuplicateAsync` | Fact | Replacing the keys of a transaction with a key of a kind other than a request field, a changed one and a new one each given twice, upserts on the unique index of entry, processing type and key: one live row of each remains, the last value is kept and the changed key has its version advanced. |
| `AKeyDroppedByAReplaceIsRevivedForAnyKindWhenItReturnsAsync`                                 | Fact | An abstraction rule key dropped by one reprocessing and produced again by the next is revived in place with its version advanced, as a request key is, so no logically deleted row is left beside it.                                                                                                |
| `UpsertingAKeyThatExistsCorrectsItOnlyWhenTheValueDiffersAndNeverDuplicatesItAsync`          | Fact | Upserting a key that exists leaves it alone when the value is the same, corrects it in place with its version advanced when it differs, and collapses a key given twice to the last.                                                                                                                 |
| `TheUniqueIndexRefusesASecondLiveRowOfAnyKindButAllowsADeletedOneAsync`                      | Fact | The database refuses a second live row with the same entry, processing type and key for a kind other than a request field with a unique violation, and allows a logically deleted one and a row of another processing type.                                                                          |
| `ALookupOfATtlCounterFieldFindsItsKeyAndNotAnAbstractionRuleOfTheSameNameAsync`              | Fact | A lookup built from a TTL counter field is on its own processing type and finds the long value of its key, while an abstraction rule of the same name finds its own float key, so the two no longer share one.                                                                                       |

### ArchiveKeyReprocessingKindsTests

`Jube.Test.ArchiveWrites.ArchiveKeyReprocessingKindsTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                      | Kind | Verifies                                                                                                                                                                                   |
|-------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ReprocessingCorrectsTheTtlCounterAndHttpAdaptationKeysToTheValuesItEmitsAsync`           | Fact | Reprocessing replaces the TTL counter and HTTP adaptation keys with the values it emits, keeping each key's identity and raising its version.                                              |
| `ReprocessingRetiresEveryKindItNoLongerEmitsIncludingTheTtlCounterAndHttpAdaptationAsync` | Fact | Reprocessing retires payload, abstraction rule, inline function, activation rule, TTL counter and HTTP adaptation keys that it no longer emits, and corrects the payload key that it does. |
| `ARetiredTtlCounterOrHttpAdaptationKeyIsNotRevivedOrDuplicatedWhenReprocessedTwiceAsync`  | Fact | Reprocessing the same transaction twice leaves no live TTL counter or HTTP adaptation key that it did not emit.                                                                            |

### ArchiveKeyNameNormalisationTests

`Jube.Test.ArchiveKeyLookup.ArchiveKeyNameNormalisationTests` — 4 tests. Category: Unit.

| Test                                                                                    | Kind   | Verifies                                                                                                                                                                         |
|-----------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheEnginesFormOfAKeyReplacesEverySpaceWithAnUnderscore`                                | Theory | The engine's form of a key replaces every space with an underscore.                                                                                                              |
| `TheFieldTheEngineDeclaresAndTheFieldTheQueryBuildsAgreeForANameWithASpaceForEveryKind` | Theory | For every kind the engine declaration and the field the query builds agree on the key and the JSON path for a name with a space, while the field keeps the raw name for display. |
| `AFieldIsFoundByItsRawNameItsEngineFormAndNothingElse`                                  | Fact   | A field is found by its raw name or its engine form and by nothing else.                                                                                                         |
| `TheEntryKeyKeepsItsRawNameBecauseTheEngineKeysTheEntryUnderItsRawName`                 | Fact   | The entry key keeps its raw name because the engine keys the entry under its raw name.                                                                                           |

### ArchiveHoldWriteTests

`Jube.Test.ArchiveWrites.ArchiveHoldWriteTests` — 10 tests. Category: Service. Collection: Database.

| Test                                                                               | Kind | Verifies                                                                                                                              |
|------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------|
| `ChangingTheHoldRewritesItInThePayloadBumpsTheVersionAndKeepsTheEarlierStateAsync` | Fact | Changing the hold rewrites it in the payload bumps the version and keeps the earlier state.                                           |
| `TheTransactionDateIsNotMovedByAHoldChangeAsync`                                   | Fact | The transaction date is not moved by a hold change.                                                                                   |
| `EveryChangeIsItsOwnVersionAsync`                                                  | Fact | Every change is its own version.                                                                                                      |
| `AMissingArchiveAndATransactionWithoutAHoldAreReportedNotChangedAsync`             | Fact | A missing archive and a transaction without a hold are reported not changed.                                                          |
| `ARefusedChangeRollsBackAndLeavesNeitherAVersionNorAChangeAsync`                   | Fact | A refused change rolls back and leaves neither a version nor a change.                                                                |
| `TwoDecisionsAtOnceAreSerialisedSoOnlyTheFirstFindsThePaymentHeldAsync`            | Fact | Two decisions at once are serialised so only the first finds the payment held.                                                        |
| `AReprocessedArchiveKeepsTheHoldItAlreadyHasAsync`                                 | Fact | A reprocessed archive keeps the hold it already has.                                                                                  |
| `ABatchReprocessKeepsTheHoldAndAddsNoneToATransactionWithoutOneAsync`              | Fact | A batch reprocess keeps the hold and adds none to a transaction without one.                                                          |
| `AReprocessKeepsTheResponseElevationOutcomeIdOfTheTransactionAsync`                | Fact | A single and a batch reprocess keep the responseElevationOutcomeId of the archived payload and the ResponseElevationOutcomeId column. |
| `ATagWrittenWhileAHoldLegIsBeingRecordedWaitsAndKeepsTheLegAsync`                  | Fact | A tag written while a hold leg is being recorded waits and keeps the leg.                                                             |

## Migrations

### UpgradeWorkerNeverDropsAnIndexTests

`Jube.Test.Migrations.UpgradeWorkerNeverDropsAnIndexTests` — 1 test. Category: Unit.

| Test                                         | Kind | Verifies                                                                            |
|----------------------------------------------|------|-------------------------------------------------------------------------------------|
| `NoSourceOfTheArchiveKeyUpgradeDropsAnIndex` | Fact | No source file of the archive key upgrade contains a statement that drops an index. |

### MigrationAnnouncementTests

`Jube.Test.Migrations.MigrationAnnouncementTests` — 1 test. Category: Unit.

| Test                            | Kind | Verifies                                                                                                              |
|---------------------------------|------|-----------------------------------------------------------------------------------------------------------------------|
| `EveryMigrationAnnouncesItself` | Fact | Every concrete migration in the migrations assembly derives from the announced migration base, so none runs silently. |

### ArchiveKeyLookupIndexSupersessionTests

`Jube.Test.Service.Repository.ArchiveKeyStatistics.ArchiveKeyLookupIndexSupersessionTests` — 4 tests. Category: Unit.

| Test                                                        | Kind | Verifies                                                                                            |
|-------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `AnUnfilteredLookupBesideAValidFilteredOneNeedsNoRebuild`   | Fact | An unfiltered lookup index beside a valid filtered replacement is not reported as awaiting rebuild. |
| `AnUnfilteredLookupOnItsOwnAwaitsRebuild`                   | Fact | An unfiltered lookup index with no replacement awaits rebuild.                                      |
| `AnUnfilteredLookupBesideAnInvalidFilteredOneAwaitsRebuild` | Fact | An unfiltered lookup index beside an invalid filtered replacement awaits rebuild.                   |
| `AnUnfilteredReplacementAwaitsRebuild`                      | Fact | A replacement index that carries no filter awaits rebuild.                                          |

### ArchiveKeyLookupSqlTests

`Jube.Test.ArchiveKeyLookup.ArchiveKeyLookupSqlTests` — 9 tests. Category: Unit.

| Test                                                                                | Kind   | Verifies                                                                                                         |
|-------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------|
| `TheTypedColumnFollowsTheFieldDataTypeAsTheEngineWritesIt`                          | Theory | The typed column follows the field data type as the engine writes it.                                            |
| `AnEqualityPredicateBindsTheProcessingTypeTheKeyAndTheValueInOrder`                 | Fact   | An equality predicate binds the processing type, the key and the value in order after the model and user tokens. |
| `ARangePredicateUsesTheTypedColumnWithTheOperator`                                  | Theory | A range predicate uses the typed column with the operator.                                                       |
| `ABetweenPredicateBindsBothBounds`                                                  | Fact   | A between predicate binds both bounds.                                                                           |
| `TheEntryKeyPredicatesOnTheArchiveRowItselfWithoutTheKeyTable`                      | Fact   | The entry key predicates on the Archive row itself without the key table.                                        |
| `TheExistsFormCorrelatesOnTheArchiveEntryGuid`                                      | Fact   | The exists form correlates on the Archive entry guid.                                                            |
| `TheValueTextOfATypedColumnRoundTripsThroughTheResolver`                            | Theory | The value text of a typed column round-trips through the resolver.                                               |
| `OnlyNumericAndDateColumnsAllowARange`                                              | Theory | Only numeric and date columns allow a range.                                                                     |
| `AnEntryKeyThatIsNotAPlainIdentifierSelectsByBracketAndAFieldNameIsKeyedAsItsToken` | Fact   | An entry key that is not a plain identifier selects by bracket, and a field name is keyed as its token.          |

### BoundedJsonPathValidityTests

`Jube.Test.JsonPathValidity.BoundedJsonPathValidityTests` — 5 tests. Category: Unit.

| Test                                                              | Kind   | Verifies                                                                     |
|-------------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `AValidJsonPathIsValid`                                           | Theory | A valid json path is valid.                                                  |
| `AMalformedJsonPathIsNotValid`                                    | Theory | A malformed json path is not valid.                                          |
| `ABlankPathIsNotValid`                                            | Theory | A blank path is not valid.                                                   |
| `APathThatIsValidIsAlsoSelectableAgainstADocumentWithoutThrowing` | Theory | A path that is valid is also selectable against a document without throwing. |
| `ValidityIsDecidedWithoutNeedingADocumentAndWithoutSideEffects`   | Fact   | Validity is decided without needing a document and without side effects.     |

### ArchiveKeyUpgradeTests

`Jube.Test.Migrations.ArchiveKeyUpgradeTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                    | Kind | Verifies                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   |
|-----------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryFlaggedFieldOfEveryKindIsKeyedForItsWholeHistoryAndTheBookkeepingReconcilesAsync` | Fact | Over two models of archived transactions with fields of every kind flagged Archive Key and no keys yet, some keys already present, TTL counter keys under the abstraction rule processing type, an abstraction rule and a TTL counter of the same name, duplicates of several kinds, a deleted key, a value that is wrong, a value that cannot be cast, an encrypted value, a date, a name with a space and journal expression indexes on Archive, the upgrade leaves every transaction with exactly one live key of the right type and typed column for each value it carries, TTL counter keys on their own type beside the rule of the same name, duplicates logically deleted with the lowest identity kept, a valid unique index and no request key index, the lookup indexes filtered on live rows, the unflagged request field flagged on its live and version rows without a new version or an approval, its Archive index dropped and its register row marked Dropped, the index of a name that matches nothing left in place, the baseline Archive indexes untouched, and every field Indexed with counts that reconcile and no sample mismatch. |
| `ASecondRunInsertsUpdatesAndDeletesNothingAsync`                                        | Fact | Running the upgrade a second time leaves every ArchiveKey, version, reindex, request field, register and Archive row exactly as it was, down to the row version, and the end state still holds.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                            |
| `AnInterruptedUpgradeHasCommittedItsBatchesAndResumesToTheSameEndStateAsync`            | Fact | An upgrade interrupted after two batches has committed them, with every running field holding a cursor part way through Archive and the keys of the first transactions written and the last not; started again it reads only the batches left and reaches the same end state with no duplicate.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                            |

### UnanalysedTableAnalyserTests

`Jube.Test.Migrations.UnanalysedTableAnalyserTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                    | Kind | Verifies                                                                                                                                 |
|-------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------|
| `ATableThatHasNeverBeenAnalysedIsAnalysedAndOneThatHasIsLeftAloneAsync` | Fact | After the migrations the analyser gives statistics to a table that has never been analysed, so the planner does not guess its size.      |
| `AnUnreachableDatabaseIsReportedAsNothingAnalysedRatherThanThrowing`    | Fact | An unreachable database is reported as nothing analysed rather than throwing, so a failed analysis never stops the application starting. |

### ExecutionSeedTests

`Jube.Test.Migrations.ExecutionSeedTests` — 16 tests. Category: Service. Collection: Database.

These tests pin the demonstration data that was captured from real use (see Demonstration Data Captured from Real Use).
The first three read only the capture files and the catalogue page. The others compare the database with the capture
file and return without asserting when the database does not hold the seed, so an installation without the demonstration
model is unaffected.

| Test                                                                                                       | Kind | Verifies                                                                                                                                                                                                                                  |
|------------------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheCataloguePageNamesTheCaptureAndTheMigrationItDescribes`                                                | Fact | The catalogue page names the five capture files, the five migrations and the script that wrote them.                                                                                                                                      |
| `TheCaseCaptureHoldsOnlyModelWrittenRecommendationsAndNarrativesByTheSystemUser`                           | Fact | The second capture holds recommendations with a rationale and evidence, none of them the smoke testing ones, every decision made by Reviewer and each override with its reason, and narratives written by the job user with a facts hash. |
| `TheCaptureNamesOnlySeededUsersAndHoldsEveryFeatureOfTheMigration`                                         | Fact | The capture holds each of the eight features and names no user other than the four seeded ones.                                                                                                                                           |
| `EveryCapturedReplayIsCompletedAndHoldsTheResultsThatWereCapturedAsync`                                    | Fact | Each seeded replay is completed, and its selected and scored counts and its number of results are those that were captured.                                                                                                               |
| `EveryScoredReplayResultKeepsTheReasonTheModelGaveWordForWordAsync`                                        | Fact | Every scored result in the capture has a reason, and each seeded result holds the reason and the cited facts of the run it was captured from.                                                                                             |
| `TheReplaysSeededBeforeReasonsWereKeptAreGoneAsync`                                                        | Fact | The two replays seeded before reasons were kept, and their results, are no longer present.                                                                                                                                                |
| `EveryReplayResultPointsAtAClosedCaseAndKeepsTheOutcomeThatWasCapturedAsync`                               | Fact | Every replay result is keyed to a closed case of this database, and the outcomes people reached and the model recommended are in the captured proportions.                                                                                |
| `TheSeededSettingsAndPromptAdditionsLeaveAskJoobyBehavingAsItDoesByDefaultAsync`                           | Fact | The setting and prompt addition history is present, every seeded setting ends on a reset and no seeded prompt addition is in force.                                                                                                       |
| `TheSeededBacktestsBelongToTheirRuleAndTheirSamplesResolveToTransactionsAsync`                             | Fact | Each seeded backtest sits in the history of the rule it was run for with the captured fired count, and every sample names a transaction of this database.                                                                                 |
| `TheEntityRiskProposalsAreInTheStatesTheyWereLeftInAsync`                                                  | Fact | Each entity risk proposal is in the state it was left in, and the approved one produced its rating and was decided by a second person.                                                                                                    |
| `EveryCapturedRecommendationIsOnACaseInTheStateItWasLeftInAsync`                                           | Fact | Each seeded recommendation sits on the case it was made for with the captured outcome, state and rationale, and each override left its reason in the history of the case.                                                                 |
| `EveryCapturedSavedFilterBelongsToItsOwnerOnTheExampleCaseWorkflowAsync`                                   | Fact | Each seeded saved filter belongs to Administrator on the example Case Workflow with the captured name and conditions.                                                                                                                     |
| `EveryCapturedFormValidatorIsActiveOnAFormThatExistsAndNamesAFieldOfItAsync`                               | Fact | Each seeded form validator is active, of the captured kind, on a form of this database, and checks a field of its template.                                                                                                               |
| `EveryCapturedNotificationReachesItsRecipientAndATakeOverNamesACaseLockedToWhoTookItAsync`                 | Fact | Each seeded notification is present for its recipient, and a take over names a case of this database that is locked to who took it, with the event behind it.                                                                             |
| `TheCapturedWatcherActivationsCarryAPreviousLocationAndTheCapturedRangesHoldAndDeclineAboveEveryRuleAsync` | Fact | The capture holds an activation whose key had moved and a range that holds and one that declines, and each seeded range sits above every rule of the demonstration model.                                                                 |
| `EveryCapturedNarrativeIsAVersionAboveTheTextItReplacedAsync`                                              | Fact | Each seeded narrative keeps its text and facts hash on the case it was written for and follows the version before it.                                                                                                                     |

### SmokeTestSeedTests

`Jube.Test.Migrations.SmokeTestSeedTests` — 6 tests. Category: Service. Collection: Database.

These tests read the smoke test seed (see Smoke Test Seed Data) and return without asserting when the database does not
hold it, so an installation without the demonstration model is unaffected. None of them asserts a time.

| Test                                                                      | Kind | Verifies                                                                                                                                                                                                                                                                                   |
|---------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryScenarioInTheCatalogueHasExactlyTheCasesItPromisesAsync`            | Fact | Every scenario listed on the catalogue page has exactly the number of cases it promises, and no seeded case belongs to a scenario the page does not list, so the seed and the documentation cannot drift.                                                                                  |
| `EverySmokeCaseHasItsTransactionAndKeysExceptTheOneThatMustNotAsync`      | Fact | Every smoke case has an archived transaction and its archive keys, except the single case that is meant to have none, and except the 2600 day old erasable case once the retention purge, which the retention tests run over the whole database, has legitimately removed its archive row. |
| `TheVisibilityScenariosHideAndShowTheCasesTheyAreMeantToAsync`            | Fact | The status and workflow grants that hide a case from every role, from the analyst role or from Administrator are in place, and the inactive and deleted statuses are marked as such.                                                                                                       |
| `TheChecklistScenariosCarryTheItemsAndOverridesThatDriveTheGateAsync`     | Fact | Each checklist scenario carries the open, done, overdue or orphaned items and the live, own, stale, consumed or wrong-status override that produces its gate behaviour.                                                                                                                    |
| `TheLockCloseHoldAndDiaryScenariosHaveTheShapeTheCatalogueDescribesAsync` | Fact | The lock, close, suspend, legal hold, diary and payment hold scenarios have the flags, reasons, dates and held payment states the catalogue describes.                                                                                                                                     |
| `TheDatabaseRefusesTheStatesTheCatalogueSaysItRefusesAsync`               | Fact | The database refuses a second open transition, a second view row, a second checklist item and an event for a case that does not exist, each rolled back, as the catalogue says it does.                                                                                                    |

### ProcessDemonstrationSeedTests

`Jube.Test.Migrations.ProcessDemonstrationSeedTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                                   | Kind | Verifies                                                                                                                                       |
|----------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------|
| `ReviewerIsSeededOnceInTheTenantOfAdministratorInItsOwnRoleWithAnExpiredPasswordAsync` | Fact | Reviewer is seeded once in the tenant of Administrator, in the role Process Reviewer and not in Administrator's own, with an expired password. |
| `SupervisorAndAnalystAreSeededInTheirOwnRolesWithTheDocumentedPermissionsAsync`        | Fact | Supervisor and analyst are seeded in their own roles with the documented permissions.                                                          |
| `OffersAreSeededForTheDemonstrationStatusesAndWorkflowAndSeedingAgainAddsNothingAsync` | Fact | Offers are seeded for the demonstration statuses and workflow and seeding again adds nothing.                                                  |
| `TheStartFormOfThePlatformHealthReviewIsATemplateThatCollectsOnlyTo`                   | Fact | The start form of the platform health review is a template that collects only to.                                                              |
| `TheStartFormIsSeededOnceInTheDemonstrationWorkflowWithRolesAndOffersAsync`            | Fact | The start form is seeded once in the demonstration workflow with roles and offers.                                                             |
| `PrcCasesAreSeededOnceWithoutChecklistItemsAndTheClosedOnesAreClosedAsync`             | Fact | Prc cases are seeded once without checklist items and the closed ones are closed.                                                              |

### DemonstrationFeatureSeedTests

`Jube.Test.Migrations.DemonstrationFeatureSeedTests` — 14 tests. Category: Service. Collection: Database.

| Test                                                                                    | Kind   | Verifies                                                                                                                                                                                                                                                                |
|-----------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheDocumentedFormTilesAndUploadedDatasetAreSeededAsync`                                | Fact   | The documented SAR form with its role, the map and list tiles of ExampleVisualisation and the uploaded Demonstration dataset are seeded.                                                                                                                                |
| `TheParametersDemonstrationHasAUsedAnUnusedAndAnUndeclaredParameterAsync`               | Fact   | The parameters demonstration has a used an unused and an undeclared parameter.                                                                                                                                                                                          |
| `TheSeedIsAppliedAndSeedingAgainAddsNothingAsync`                                       | Theory | Each demonstration feature seed is recorded as applied and running its SQL again adds no row.                                                                                                                                                                           |
| `EveryFeatureHasItsIllustrativeRowsAsync`                                               | Fact   | The euro threshold rule, the cursor examples, both case outcomes, the validators, drift of scores, response elevation and activation rules, files and the pending hold request are present.                                                                             |
| `NoSeededDashboardStillDecidesAnOutcomeFromTheCloseReasonAsync`                         | Fact   | No dashboard datasource decides a confirmed or not confirmed outcome from the close reason.                                                                                                                                                                             |
| `AValueFieldAPersonChoseIsKeptAsync`                                                    | Fact   | A Value field chosen on the example case workflow is not replaced.                                                                                                                                                                                                      |
| `AReprocessingRunAPersonStartedIsNotGivenARecordAsync`                                  | Fact   | A reprocessing run started by a person is not given a run record.                                                                                                                                                                                                       |
| `TheSqlOfTheSeededCaseRecordsRunsAndTheirTemplatesCompileAsync`                         | Fact   | The SQL of the demonstration display, form, status, action and macro returns rows and their templates compile.                                                                                                                                                          |
| `TheSeededTransactionsCarryTheResponseElevationOutcomeIdTheEngineWouldHaveStampedAsync` | Fact   | The demonstration held and declined transactions carry the ResponseElevationOutcomeId of the archive and the same responseElevationOutcomeId in the payload, consistent with their elevation range.                                                                     |
| `TheSeededTransactionsCarryScoresTheirThresholdBreachAndEveryTagOfTheModelAsync`        | Fact   | The demonstration transactions carry scores for some and not all, a threshold breach element that agrees with each score and its threshold, all four tags of the model, and a monitoring threshold of 0.8 on the Exhaustive adaptation and none on any HTTP Adaptation. |
| `TheRespOrchestratorHistoryTellsAFailoverAnEtcdOutageAndADegradedQuorumAsync`           | Fact   | The RESP orchestrator history tells a failover an etcd outage and a degraded quorum.                                                                                                                                                                                    |
| `TheSeededPendingOverrideRequestsCanBeApprovedExceptTheOneWhoseMakerIsGoneAsync`        | Fact   | The seeded pending override requests are made by an active user with a target on a rule that admits the override, except one whose maker is not a user.                                                                                                                 |
| `TheFirstResponderThresholdsRaiseOneCheckAndSwitchAnotherOffEachWithItsReasonAsync`     | Fact   | The first responder thresholds raise one check and switch another off each with its reason.                                                                                                                                                                             |
| `TheModelBenchmarkDemonstrationHasThreeProfilesOneBaselineAndAFailedBlockingProbeAsync` | Fact   | The model benchmark demonstration has three profiles, one baseline, none with a key, three compatibility runs, two benchmark runs, a failed blocking probe on the small profile, errored asks that are not data, and counters that agree with the rows.                 |

### ProcessOversightSeedTests

`Jube.Test.Migrations.ProcessOversightSeedTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                 | Kind | Verifies                                                                                                                                                                   |
|--------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheProcessDemonstrationShowsEveryTypeADisabledEventAndHoldBindingAndSeedsOnceAsync` | Fact | Every process type is present, the summary event and the release hook binding are switched off, the close decision expires after two days, and seeding again adds nothing. |

### SeedAnchorsApprovalKindTests

`Jube.Test.Migrations.SeedAnchorsApprovalKindTests` — 1 test. Category: Unit.

| Test                                    | Kind | Verifies                                                          |
|-----------------------------------------|------|-------------------------------------------------------------------|
| `EveryApprovalKindCanBeApprovedByASeed` | Fact | The seed approval function names a table for every approval kind. |

### GraphDemonstrationBuildSeedTests

`Jube.Test.Migrations.GraphDemonstrationBuildSeedTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                     | Kind | Verifies                                                                                                                                 |
|--------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------|
| `TheDemonstrationAccountHasItsNeighbourhoodAfterTheFirstBuildCycleAsync` | Fact | After the first build of the seeded demonstration graph the account ACC-441 is a node with its neighbours, with no edit to the database. |
| `EverySeededEdgeOfTheDemonstrationGraphNamesTheDefaultModelAsync`        | Fact | Every seeded edge of the demonstration graph names the default model, such that it is listed under that model.                           |
| `EverySeededEdgeOfTheDemonstrationGraphPassesItsValidatorAsync`          | Fact | Every seeded edge of the demonstration graph passes its validator, such that it can be saved as seeded.                                  |

### ProcessScenarioSeedTests

`Jube.Test.Migrations.ProcessScenarioSeedTests` — 10 tests. Category: Service. Collection: Database.

| Test                                                                                           | Kind | Verifies                                                                                                |
|------------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------|
| `ADemonstrationInstanceTheEngineRefusedToStartIsStartedOnTheNextPassAsync`                     | Fact | A demonstration instance the engine refused to start is started on the next pass.                       |
| `TheDemonstrationStartersCostNothingAndAddNothingWhenTheEngineCannotBeReachedAsync`            | Fact | The demonstration starters cost nothing and add nothing when the engine cannot be reached.              |
| `EveryScenarioCaseIsSeededOnceAndSeedingAgainAddsNothingAsync`                                 | Fact | Every scenario case is seeded once and seeding again adds nothing.                                      |
| `EverySeededCaseIsOpenAndInTheStatusItIsMeantToBeInAsync`                                      | Fact | Every seeded case is open and in the status it is meant to be in.                                       |
| `TheHeldPaymentsAreHeldInTheArchiveAndCarryAPaymentHoldDiaryAsync`                             | Fact | The held payments are held in the archive and carry a payment hold diary.                               |
| `OnlyTheSuspiciousActivityReportCaseCarriesARegulatoryDeadlineDiaryAsync`                      | Fact | Only the suspicious activity report case carries a regulatory deadline diary, dated in the future.      |
| `TheDefaultOffersTheBindingsAndTheIntakeFormAreSeededAsync`                                    | Fact | The default offers the bindings and the intake form are seeded.                                         |
| `TheSupervisorAndAnalystRolesCanReachTheDemonstrationWorkflowItsStatusesAndTheIntakeFormAsync` | Fact | The supervisor and analyst roles can reach the demonstration workflow its statuses and the intake form. |
| `ABindingAPersonHasEditedIsNeverSwitchedBackOnByTheSeedAsync`                                  | Fact | A binding a person has edited is never switched back on by the seed.                                    |
| `TheIntakeFormIsATemplateWhoseFieldsAreTheOnesTheProcessMapsToVariables`                       | Fact | The intake form is a template whose fields are the ones the process maps to variables.                  |

### ScaleSeedScriptTests

`Jube.Test.Migrations.ScaleSeedScriptTests` — 2 tests. Category: Service. Collection: Database.

These tests run the real scale seed script at 2,000 transactions and 300 cases, remove what it created when they finish,
and leave alone any larger scale data already present in the database. They assert counts and relationships only and
never a duration, so a slow build agent cannot fail them.

| Test                                                                                      | Kind | Verifies                                                                                                                                                                                                                            |
|-------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheScriptBuildsTheRequestedVolumesLinksEveryCaseToATransactionAndStopsOnASecondRunAsync` | Fact | The script creates the requested number of transactions with three archive keys each, opens a case for each alerted transaction with one transition and one risk assessment, grants its workflow, and does nothing on a second run. |
| `EveryStatementOfTheBenchmarkFileIsValidAgainstTheSchemaAsync`                            | Fact | Every statement of the benchmark file plans against the current schema once its sample keys are found, so a renamed column or table fails here rather than when someone next runs the benchmark.                                    |

### AbstractionCalculationCoderOnlyMigrationTests

`Jube.Test.Migrations.AbstractionCalculationCoderOnlyMigrationTests` — 26 tests. Category: Unit. Collection:
EvalExpressionRegistry.

| Test                                                                              | Kind   | Verifies                                                                                       |
|-----------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------|
| `EachArithmeticTypeBecomesItsFluentMethod`                                        | Theory | Each arithmetic type becomes its fluent method.                                                |
| `SpacesInAnAbstractionNameBecomeUnderscoresAsTheEngineDoes`                       | Fact   | Spaces in an abstraction name become underscores as the engine does.                           |
| `SurroundingWhiteSpaceIsTrimmed`                                                  | Fact   | Surrounding white space is trimmed.                                                            |
| `OnlyTheFourArithmeticTypesAreConverted`                                          | Theory | Only the four arithmetic types are converted.                                                  |
| `ANameThatCannotBeATokenIsNotConvertedSoNothingCanBeInjected`                     | Theory | A name that cannot be a token is not converted so nothing can be injected.                     |
| `APlanConvertsWhatItCanAndKeepsAPlaceholderForWhatItCannot`                       | Fact   | A plan converts what it can and keeps a placeholder for what it cannot.                        |
| `ThePlaceholderRecordsWhatTheCalculationWasSoDroppingTheColumnsLosesNothing`      | Theory | The placeholder records what the calculation was so dropping the columns loses nothing.        |
| `ThePlaceholderIsAlwaysASingleCommentLineSoANameCannotInjectCode`                 | Fact   | The placeholder is always a single comment line so a name cannot inject code.                  |
| `ThePlaceholderCapsVeryLongNames`                                                 | Fact   | The placeholder caps very long names.                                                          |
| `APlaceholderIsNotAValidFunctionSoItCannotBeActivatedByAccident`                  | Fact   | A placeholder is not a valid function so it cannot be activated by accident.                   |
| `APlanIgnoresRowsThatAreAlreadyCoderOrHaveNoType`                                 | Fact   | A plan ignores rows that are already coder or have no type.                                    |
| `APlanOfNothingIsEmpty`                                                           | Fact   | A plan of nothing is empty.                                                                    |
| `TheMigrationCarriesAVersionAndHasNoDownStep`                                     | Fact   | The migration carries a version and has no down step.                                          |
| `AMigratedCalculationGivesTheSameResultAsTheOldArithmetic`                        | Theory | A migrated calculation gives the same result as the old arithmetic.                            |
| `ADivisionByZeroStillStoresZeroNotNaNOrInfinity`                                  | Fact   | A division by zero still stores zero not na n or infinity.                                     |
| `AnOverflowStillStoresZero`                                                       | Fact   | An overflow still stores zero.                                                                 |
| `AMissingAbstractionStillReadsAsZeroRatherThanAnException`                        | Fact   | A missing abstraction still reads as zero rather than an exception.                            |
| `NamesWithSpacesResolveAgainstTheUnderscoredAbstractionKeys`                      | Fact   | Names with spaces resolve against the underscored abstraction keys.                            |
| `AMigratedScriptPassesTheSameParseTheEngineAppliesAtSync`                         | Fact   | A migrated script passes the same parse the engine applies at sync.                            |
| `AMigratedScriptNamingAnAbstractionThatDoesNotExistIsRefusedAtTranslation`        | Fact   | A migrated script naming an abstraction that does not exist is refused at translation.         |
| `ZeroIfUndefinedKeepsFiniteNumbersAndZeroesTheRest`                               | Theory | Zero if undefined keeps finite numbers and zeroes the rest.                                    |
| `ZeroIfUndefinedCompletesAFluentCalculationSoTheOldStoredZeroIsAChoice`           | Fact   | Zero if undefined completes a fluent calculation so the old stored zero is a choice.           |
| `TheDtoNoLongerExposesTheArithmeticSurface`                                       | Fact   | The dto no longer exposes the arithmetic surface.                                              |
| `ThePocoNoLongerMapsTheRemovedColumnsSoLinq2DbNeverSelectsThem`                   | Fact   | The poco no longer maps the removed columns so linq2 db never selects them.                    |
| `MessagePackKeysOfTheRemainingPropertiesAreUnchangedSoTheRemovedSlotsAreReserved` | Fact   | Message pack keys of the remaining properties are unchanged so the removed slots are reserved. |
| `MessagePackKeysOfTheVersionPocoAreUnchangedSoTheRemovedSlotsAreReserved`         | Fact   | Message pack keys of the version poco are unchanged so the removed slots are reserved.         |

### RekeySanctionEntryHashToSha256Tests

`Jube.Test.Migrations.RekeySanctionEntryHashToSha256Tests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                | Kind | Verifies                                                                |
|---------------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `EveryRowIsRekeyedToTheHashTheImporterNowComputesAsync`             | Fact | Every row is rekeyed to the hash the importer now computes.             |
| `RekeyingTwiceChangesNothingAsync`                                  | Fact | Rekeying twice changes nothing.                                         |
| `AnImportStraightAfterTheRekeyInsertsNothingAndRetiresNothingAsync` | Fact | An import straight after the rekey inserts nothing and retires nothing. |

### ListDictionaryValueUniquenessMigrationTests

`Jube.Test.Migrations.ListDictionaryValueUniquenessMigrationTests` — 9 tests. Category: Service. Collection: Database.

| Test                                                                        | Kind | Verifies                                                                         |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `ListValueDuplicatesAreDedupedKeepingNewestWithAuditAndApprovalAsync`       | Fact | List value duplicates are deduped keeping newest with audit and approval.        |
| `ListValueThreeOrMoreDuplicatesKeepsOnlyTheNewestAsync`                     | Fact | List value three or more duplicates keeps only the newest.                       |
| `ListValueMultipleDuplicateGroupsInTheSameListAreDedupedIndependentlyAsync` | Fact | List value multiple duplicate groups in the same list are deduped independently. |
| `ListValueDuplicatesAcrossDifferentListsAreDedupedIndependentlyAsync`       | Fact | List value duplicates across different lists are deduped independently.          |
| `ListValueAlreadyDeletedRowSharingTheValueIsLeftUntouchedAsync`             | Fact | List value already deleted row sharing the value is left untouched.              |
| `ListValueRunningTheMigrationAgainWithNothingNewToDedupeIsANoOpAsync`       | Fact | List value running the migration again with nothing new to dedupe is a no op.    |
| `ListValueKeepsTheNewestNonExpiredDuplicateOverAnExpiredNewerOneAsync`      | Fact | List value keeps the newest non expired duplicate over an expired newer one.     |
| `DictionaryKvpDuplicatesAreDedupedKeepingNewestWithAuditAndApprovalAsync`   | Fact | Dictionary kvp duplicates are deduped keeping newest with audit and approval.    |
| `DictionaryKvpKeepsTheNewestNonExpiredDuplicateOverAnExpiredNewerOneAsync`  | Fact | Dictionary kvp keeps the newest non expired duplicate over an expired newer one. |

### PenTestHardeningMigrationTests

`Jube.Test.Migrations.PenTestHardeningMigrationTests` — 17 tests. Category: Service. Collection: Database.

| Test                                                                                  | Kind | Verifies                                                                                       |
|---------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `TokensValidFromColumnExistsAsync`                                                    | Fact | Tokens valid from column exists.                                                               |
| `TokensValidFromIsANullableTimestampWithoutTimeZoneAsync`                             | Fact | Tokens valid from is a nullable timestamp without time zone.                                   |
| `EveryMigrationOfTheBranchIsRecordedAndTheRemovedOnesAreNotAsync`                     | Fact | Every migration of the branch is recorded and the removed ones are not.                        |
| `UserLogoutHasTheIntendedColumnsTypesAndNullabilityAsync`                             | Fact | User logout has the intended columns types and nullability.                                    |
| `UserLogoutIdIsTheIdentityPrimaryKeyAndInsertsGetAnIdAsync`                           | Fact | User logout id is the identity primary key and inserts get an id.                              |
| `UserLogoutHasItsTwoIndexesInTheIntendedColumnOrderAsync`                             | Fact | User logout has its two indexes in the intended column order.                                  |
| `AllowSynchronisationExistsAndTheAdministratorRoleHoldsItAsync`                       | Fact | Allow synchronisation exists and the administrator role holds it.                              |
| `EveryNameUniqueIndexExistsAsync`                                                     | Fact | Every name unique index exists.                                                                |
| `VisualisationRegistryNamesAreUniquePerTenantIgnoringCaseAmongLiveRowsAsync`          | Fact | Visualisation registry names are unique per tenant ignoring case among live rows.              |
| `AUniqueViolationIsMappedToTheNameDuplicateValidationOutcomeAsync`                    | Fact | A unique violation is mapped to the name duplicate validation outcome.                         |
| `OtherDatabaseErrorsAreNotSwallowedAsync`                                             | Fact | Other database errors are not swallowed.                                                       |
| `UserRegistryNameUniqueIndexExistsAndEnforcesAcrossTenantsIgnoringCaseAsync`          | Fact | User registry name unique index exists and enforces across tenants ignoring case.              |
| `DuplicateRenamingIsCollisionProofScopedAndIdempotentAsync`                           | Fact | Duplicate renaming is collision proof scoped and idempotent.                                   |
| `DuplicateRenamingWithoutAScopeColumnCoversTheWholeTableAsync`                        | Fact | Duplicate renaming without a scope column covers the whole table.                              |
| `GrantDuplicatesAreSoftDeletedKeepingTheLowestIdAndTheIndexEnforcesOneLiveGrantAsync` | Fact | Grant duplicates are soft deleted keeping the lowest id and the index enforces one live grant. |
| `EveryGrantTableAndParentColumnTheMigrationNamesExistsAsync`                          | Fact | Every grant table and parent column the migration names exists.                                |
| `EveryRoleGrantTableHasItsUniqueIndexAsync`                                           | Fact | Every role grant table has its unique index.                                                   |

## Preservation

### EntityApprovalPreservationTests

`Jube.Test.Preservation.EntityApprovalPreservationTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind | Verifies                                                                                  |
|--------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `ApprovalHistoryRoundTripsVerbatimAgainstPreservedVersionsAsync`                     | Fact | Approval history round trips verbatim against preserved versions.                         |
| `AnExportWithoutAnyApprovalsImportsEverythingStillAwaitingApprovalAsync`             | Fact | An export without any approvals imports everything still awaiting approval.               |
| `AFileWithoutTheApprovalCollectionIsBlanketApprovedIncludingAnalyticsInstancesAsync` | Fact | A file without the approval collection is blanket approved including analytics instances. |
| `ReimportingIntoTheSameTenantReplacesTheApprovalHistoryInsteadOfAppendingAsync`      | Fact | Reimporting into the same tenant replaces the approval history instead of appending.      |
| `ASnapshotAlwaysCarriesUnpromotedExhaustiveTrialsForLosslessRollbackAsync`           | Fact | A snapshot always carries unpromoted exhaustive trials for lossless rollback.             |
| `ApprovalLookupsChunkTheEntityIdListInsteadOfSendingOneGiantInClauseAsync`           | Fact | Approval lookups chunk the entity id list instead of sending one giant in clause.         |

### AdvancedAnalyticsPreservationTests

`Jube.Test.Preservation.AdvancedAnalyticsPreservationTests` — 11 tests. Category: Service. Collection: Database.

| Test                                                                                       | Kind   | Verifies                                                                                          |
|--------------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------|
| `ATrainedModelNameThatIsNotATokenIsImportedAsItsTokenAsync`                                | Fact   | A trained model name that is not a token is imported as its token.                                |
| `FullRoundTripIntoFreshTenantReproducesEveryRowWithRemappedKeysAsync`                      | Fact   | Full round trip into fresh tenant reproduces every row with remapped keys.                        |
| `ExportContainsNoTenantIdNoCacheAndOnlyTheCallersRowsAsync`                                | Fact   | Export contains no tenant id no cache and only the callers rows.                                  |
| `ImportedActiveVersionIsTheOneTheEngineSyncLoadsAsync`                                     | Fact   | Imported active version is the one the engine sync loads.                                         |
| `ImportOverAnExistingTenantReplacesItsRowsAndSoftDeletesTheOldOnesAsync`                   | Fact   | Import over an existing tenant replaces its rows and soft deletes the old ones.                   |
| `ExportMadeWithoutTheCollectionsStillImportsAndReplacesExistingRowsLikeTheNeighboursAsync` | Fact   | Export made without the collections still imports and replaces existing rows like the neighbours. |
| `GenuineLegacyFileWithFourPayloadKeysImportsAndAnOlderReaderReadsTheNewFileAsync`          | Fact   | Genuine legacy file with four payload keys imports and an older reader reads the new file.        |
| `TenantIdsAndModelIdsInsideTheFileAreNeverTrustedAsync`                                    | Fact   | Tenant ids and model ids inside the file are never trusted.                                       |
| `ACorruptOrHostileFileIsRejectedWholeAndLeavesTheTargetUntouchedAsync`                     | Theory | A corrupt or hostile file is rejected whole and leaves the target untouched.                      |
| `AFailureAfterTheAnalyticsRowsAreInsertedRollsEverythingBackAsync`                         | Fact   | A failure after the analytics rows are inserted rolls everything back.                            |
| `ACancelledImportChangesNothingAsync`                                                      | Fact   | A cancelled import changes nothing.                                                               |

### ExhaustiveInstanceDatasetUploadPreservationTests

`Jube.Test.Preservation.ExhaustiveInstanceDatasetUploadPreservationTests` — 14 tests. Category: Service. Collection: Database.

| Test                                                                                           | Kind   | Verifies                                                                                                                                                                  |
|------------------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheUploadRecordsAreCarriedWithTheTenantsOwnRowsOnlyAndNoFileContentByDefaultAsync`            | Fact   | The upload records are carried with the tenants own rows only and no file content by default.                                                                             |
| `WithTheContentOptionTheFilesAreCarriedWithTheirBytesAndThePackageRecordsItAsync`              | Fact   | With the content option the files are carried with their bytes and the package records it.                                                                                |
| `TheContentOptionWithoutExhaustiveCarriesNothingAndIsNotRecordedAsOnAsync`                     | Fact   | The content option without exhaustive carries nothing and is not recorded as on.                                                                                          |
| `UploadsRestoreWithTheirBytesAsTheSnapshotWithRunningBecomingPendingAndTheGuidsKeptAsync`      | Fact   | Uploads restore with their bytes as the snapshot, with running becoming pending and the guids kept.                                                                       |
| `ImportingIntoAnotherTenantWhileTheSourceStaysLiveGivesTheCopiesNewGuidsAsync`                 | Fact   | Importing into another tenant while the source stays live gives the copies new guids.                                                                                     |
| `WithoutTheContentAPendingOrRunningUploadIsRestoredFailedAndNeverClaimedByTheJobAsync`         | Fact   | Without the content a pending or running upload is restored failed and never claimed by the job.                                                                          |
| `ReimportingTheSamePackageIntoTheSameTenantTwiceLeavesExactlyOneLiveSetEqualToThePackageAsync` | Fact   | Reimporting the same package into the same tenant twice leaves exactly one live set equal to the package, the replaced rows logically deleted with their content emptied. |
| `AnotherTenantsUploadsAreUntouchedByAnImportAndTheTargetsOwnAreLogicallyDeletedAsync`          | Fact   | Another tenants uploads are untouched by an import and the targets own are logically deleted.                                                                             |
| `ARestoredPendingUploadIsClaimedAndReadByTheJobIntoExactlyOneDatasetAsync`                     | Fact   | A restored pending upload is claimed and read by the job into exactly one dataset.                                                                                        |
| `ASucceededUploadIsRestoredWithItsDatasetAndIsNeverReadAgainAsync`                             | Fact   | A succeeded upload is restored with its dataset and is never read again.                                                                                                  |
| `AFailureLateInThePackageLeavesTheTenantsOwnUploadsExactlyAsTheyWereAsync`                     | Fact   | A failure late in the package leaves the tenants own uploads exactly as they were.                                                                                        |
| `APackageExportedWithoutTheExhaustiveOptionCarriesNoUploadsAsync`                              | Fact   | A package exported without the exhaustive option carries no uploads.                                                                                                      |
| `ALogicallyDeletedUploadIsInvisibleToTheServiceReadersTheClaimAndTheQueueLimitAsync`           | Fact   | A logically deleted upload is invisible to the service readers, the claim and the queue limit, and its guid can be used again.                                            |
| `AHostileFileIsRejectedWholeAndTheTargetIsLeftUntouchedAsync`                                  | Theory | A hostile file is rejected whole and the target is left untouched.                                                                                                        |

### PreservationExportOptionsTests

`Jube.Test.Preservation.PreservationExportOptionsTests` — 24 tests. Category: Service. Collection: Database.

| Test                                                                                                                    | Kind   | Verifies                                                                                                                                    |
|-------------------------------------------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryOptionIsOnInEveryDefault`                                                                                         | Fact   | Every option is on in every default and the export limit defaults to the import size.                                                       |
| `ASnapshotAndTheLivePayloadCarryTheLargeOptionsByDefaultAsync`                                                          | Fact   | A snapshot and the live payload carry the large options by default.                                                                         |
| `AMinimalExportCarriesTrialsAndPromotionsButNoneOfTheThreeTrainingTablesAsync`                                          | Fact   | A minimal export carries trials and promotions but none of the three training tables.                                                       |
| `TheTrainingDetailOptionAddsExactlyThoseThreeTablesAndIsRecordedAsync`                                                  | Fact   | The training detail option adds exactly those three tables and is recorded.                                                                 |
| `TheTrainingDetailOptionWithoutExhaustiveCarriesNothingAndIsRecordedOffAsync`                                           | Fact   | The training detail option without exhaustive carries nothing and is recorded off.                                                          |
| `AMinimalPackageRestoresEverythingButTheThreeTrainingTablesIntoAFreshTenantAsync`                                       | Fact   | A minimal package restores everything but the three training tables into a fresh tenant.                                                    |
| `APackageWithTheDetailRestoresItAndImportingTwiceLeavesExactlyOneLiveCopyAsync`                                         | Fact   | A package with the detail restores it and importing twice leaves exactly one live copy.                                                     |
| `ThePromotedTrialsObjectBytesAndCreatedDateRoundTripAsync`                                                              | Fact   | The promoted trials object bytes and created date round trip.                                                                               |
| `TheSummaryListsBothLargeSectionsWithTheirSizesAndTheGuardSettingsAsync`                                                | Fact   | The summary lists both large sections with their sizes and the guard settings.                                                              |
| `AnExportThatWouldBeOverTheLimitIsRefusedBeforeBuildingAndNamesTheOptionToSwitchOffAsync`                               | Fact   | An export that would be over the limit is refused before building and names the option to switch off.                                       |
| `APackageOverTheLimitAfterBuildingIsRefusedWithoutStoringItAndTheSameExportUnderTheLimitSucceedsAsync`                  | Fact   | A package over the limit after building is refused without storing it and the same export under the limit succeeds.                         |
| `AFailureLateInTheImportLeavesTheTenantsExhaustiveInstanceExactlyAsItWasAsync`                                          | Fact   | A failure late in the import leaves the tenants exhaustive instance exactly as it was.                                                      |
| `ThePreviewOfAPackageSaysWhatItWasMadeWithAndAnOlderPackageSaysItDoesNotKnowAsync`                                      | Fact   | The preview of a package says what it was made with and an older package says it does not know.                                             |
| `APackageMadeBeforeTheOptionsWereRecordedStillImportsAsync`                                                             | Fact   | A package made before the options were recorded still imports.                                                                              |
| `TheExhaustiveChartsSayTheDetailMayNotHaveBeenCarriedWhenTheyHaveNothingToDraw`                                         | Fact   | The exhaustive charts say the detail may not have been carried when they have nothing to draw.                                              |
| `TheDatasetRowsSwitchedOffTheRecordTravelsAndTheReplacedDatasetHasNoRowsAsync`                                          | Fact   | With the dataset rows switched off the record travels and the replaced dataset has no rows.                                                 |
| `TheDatasetRowsOptionRestoresTheRowsAndTheSummaryListsItAsync`                                                          | Fact   | The dataset rows option restores the rows and the summary lists it.                                                                         |
| `ARestoredDatasetWithoutRowsSaysSoAndTrainingIsToldToUploadAgainAsync`                                                  | Fact   | A restored dataset without rows says so and training is told to upload again.                                                               |
| `EveryExportDefaultOnTheServerEqualsWhatThePagePreSelects`                                                              | Fact   | Every export default on the server equals what the page pre-selects.                                                                        |
| `InstancesQueuedOrStillTrainingAreWarnedOfOnExportSummaryPreviewAndImportAndTheStatesAreRecordedAsync`                  | Fact   | Instances queued or still training are warned of on export, summary, preview and import and the states are recorded.                        |
| `TheBeforeImportSafetySnapshotCoversEveryOptionWhateverThePackageCarriesAsync`                                          | Fact   | The before import safety snapshot covers every option whatever the package carries.                                                         |
| `ImportBehaviourForANotCarriedFamilyIsPinnedAsItIsToday_DatasetsCarriedEmptyNotCarriedAndOldPackageAreAllReplacedAsync` | Fact   | Import behaviour for a not carried family is pinned as it is today: carried empty, not carried and an old package all replace the datasets. |
| `TheSnapshotThePageAsksForEqualsTheServersOwnDefaults`                                                                  | Fact   | The snapshot the page asks for equals the server's own defaults.                                                                            |
| `ImportingAPackageThatCarriesNoAnalyticsOrExhaustiveRemovesTheTenantsAsync`                                             | Theory | Importing a package that carries no analytics or Exhaustive removes the tenant's.                                                           |

### ExhaustivePreservationTests

`Jube.Test.Preservation.ExhaustivePreservationTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                           | Kind | Verifies                                                                             |
|--------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `EveryExhaustiveTableRoundTripsWithEveryColumnAndEveryForeignKeyRemappedAsync` | Fact | Every exhaustive table round trips with every column and every foreign key remapped. |
| `PerParentChildrenAreNotMixedAcrossParentsOrLeakedFromOtherTenantsAsync`       | Fact | Per parent children are not mixed across parents or leaked from other tenants.       |
| `AnExportMadeBeforeThePrescriptionHistogramWasCarriedStillImportsAsync`        | Fact | An export made before the prescription histogram was carried still imports.          |
| `LivePayloadCarriesTheExhaustiveAndAnalyticsCollectionsAsync`                  | Fact | Live payload carries the exhaustive and analytics collections.                       |

### PocoMessagePackKeysAreUniqueTests

`Jube.Test.Preservation.PocoMessagePackKeysAreUniqueTests` — 2 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                         |
|-----------------------------------------------------------------------|--------|----------------------------------------------------------------------------------|
| `KeysAreUniqueAndNonNegativeWithinEveryMessagePackPoco`               | Theory | Keys are unique and non negative within every message pack poco.                 |
| `EveryMappedColumnOfTheExhaustiveAndAdvancedAnalyticsFamiliesHasAKey` | Theory | Every mapped column of the exhaustive and advanced analytics families has a key. |

### PreservationModelTreeCoverageTests

`Jube.Test.Preservation.PreservationModelTreeCoverageTests` — 3 tests. Category: Unit.

| Test                                                          | Kind | Verifies                                                                |
|---------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `EveryModelTreeTableIsCarriedOrExplicitlyExcludedWithAReason` | Fact | Every model tree table is carried or explicitly excluded with a reason. |
| `TheExclusionsAreRealUncarriedTablesWithReasons`              | Fact | The exclusions are real uncarried tables with reasons.                  |
| `EveryApprovableKindIsCarriedSoItsHistoryCanReplay`           | Fact | Every approvable kind is carried so its history can replay.             |

### ChecklistItemSwitchPreservationTests

`Jube.Test.Preservation.ChecklistItemSwitchPreservationTests` — 2 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                           |
|-------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `TheShowAndValidationSwitchesSurviveAnExportAndImportRoundTrip`         | Fact | The show and validation switches survive an export and import round trip.          |
| `TheSwitchesTakeKeysAboveEveryExistingMemberSoOlderExportsStayReadable` | Fact | The switches take keys above every existing member so older exports stay readable. |

### PreservationImportTwinsTests

`Jube.Test.Preservation.PreservationImportTwinsTests` — 11 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind   | Verifies                                                                                      |
|--------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `TheSeededTwinsReallyMultiplyAnUnfilteredGuidJoinAsync`                              | Fact   | The seeded twins really multiply an unfiltered guid join.                                     |
| `TheCasesPageListsEachCaseOnceWhateverTheSortWhenWorkflowAndStatusesCarryTwinsAsync` | Theory | The cases page lists each case once whatever the sort when workflow and statuses carry twins. |
| `TheCasesPageNamesTheLiveStatusAndNeverTheDeadTwinAsync`                             | Fact   | The cases page names the live status and never the dead twin.                                 |
| `TheCasesCountsAndTheRiskMatrixAgreeWithThePageWhenTwinsExistAsync`                  | Fact   | The cases counts and the risk matrix agree with the page when twins exist.                    |
| `TheAnalyticsReportCountsEachCaseOnceWhenWorkflowAndStatusesCarryTwinsAsync`         | Fact   | The analytics report counts each case once when workflow and statuses carry twins.            |
| `TheWorkflowOutcomeCountsUseTheLiveStatusOutcomeAndCountEachCaseOnceAsync`           | Fact   | The workflow outcome counts use the live status outcome and count each case once.             |
| `TheKeyOutcomeHistoryUsesTheLiveStatusOutcomeAndCountsEachCaseOnceAsync`             | Fact   | The key outcome history uses the live status outcome and counts each case once.               |
| `ChecklistItemsAndEventsListOnceForACaseInATwinnedWorkflowAsync`                     | Fact   | Checklist items and events list once for a case in a twinned workflow.                        |
| `TheChecklistSlaSweepOffersEachBreachedItemOnceInATwinnedWorkflowAsync`              | Fact   | The checklist sla sweep offers each breached item once in a twinned workflow.                 |
| `TheChecklistItemValidationReadsTheLiveItemAndNeverTheDeadTwinAsync`                 | Fact   | The checklist item validation reads the live item and never the dead twin.                    |
| `TheCaseChecklistLoadsWhenItsChecklistDefinitionCarriesASoftDeletedTwinAsync`        | Fact   | The case checklist loads when its checklist definition carries a soft deleted twin.           |

### PreservationImportTwinsGraphTests

`Jube.Test.Preservation.PreservationImportTwinsGraphTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                                   | Kind | Verifies                                                                                         |
|----------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `TheHubJobRestrictsAndWeighsEdgesFromTheLiveDefinitionAndNeverItsSoftDeletedTwinAsync` | Fact | The hub job restricts and weighs edges from the live definition and never its soft deleted twin. |
| `ASoftDeletedGraphRegistryIsNeverGrantedOrReturnedAsActiveAsync`                       | Fact | A soft deleted graph registry is never granted or returned as active.                            |

### PreservationImportVisualisationReferenceTests

`Jube.Test.Preservation.PreservationImportVisualisationReferenceTests` — 1 test. Category: Service. Collection:
Database.

| Test                                                                        | Kind | Verifies                                                                         |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `ASameTenantImportKeepsEachWorkflowPointingAtItsVisualisationRegistryAsync` | Fact | A same tenant import keeps each workflow pointing at its visualisation registry. |

### RestrictedApplicationRoleTests

`Jube.Test.Infrastructure.ApplicationRole.RestrictedApplicationRoleTests` — 3 tests. Category: Service. Collection: Database. Skipped unless `JubeTestApplicationConnectionString` is set.

| Test                                                                        | Kind | Verifies                                                                                                                                                 |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheApplicationConnectionRefusesAPhysicalDeleteOfProcessConfigurationAsync` | Fact | The application connection is refused a physical delete of process configuration with SQLSTATE 42501, so the harness really runs as the restricted role. |
| `TheApplicationConnectionStillReadsAndUpdatesProcessConfigurationAsync`     | Fact | The same connection can still read and update the table, which is all that logical deletion needs.                                                       |
| `TheFixtureSeparatesTheSeedingLoginFromTheApplicationLogin`                 | Fact | The fixture holds a seeding login and a different application login.                                                                                     |

### ProcessPreservationTests

`Jube.Test.Preservation.ProcessPreservationTests` — 9 tests (the seventh is a theory of 7 cases). Category: Service.
Collection: Database.

| Test                                                                                   | Kind   | Verifies                                                                                                                                                                                                                             |
|----------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ProcessConfigurationRoundTripsIntoAnotherTenantWithItsReferencesRemappedAsync`        | Fact   | Definitions, versions with their approval history, offers, bindings, hooks and the calendar round trip, with deployment cleared and every case reference remapped.                                                                   |
| `AnImportReplacesTheTargetsExistingProcessConfigurationAsync`                          | Fact   | An import logically deletes the target's own definitions, hooks, offers, bindings and calendar, stamped with the import id, and inserts the package's, as the application role that holds no DELETE right.                           |
| `AVersionAnInstanceRunsIsNeverDeletedAndTheNewApprovedVersionSupersedesItAsync`        | Fact   | A version a process instance refers to is kept and marked deleted by the clearing step, never physically removed, and a definition the package omits is marked deleted rather than physically removed.                               |
| `RestoringASnapshotPutsTheApprovedVersionBackAndRemovesWhatWasAddedAfterItAsync`       | Fact   | A snapshot restore puts the approved version and the hooks back and removes a version added after it.                                                                                                                                |
| `AnImportedApprovedVersionIsDeployedByTheCatalogueReconcilerAsync`                     | Fact   | The catalogue reconciler deploys an imported approved version to the engine and records the new deployment.                                                                                                                          |
| `APackageFromBeforeProcessesWereCarriedLeavesTheTargetsProcessConfigurationAloneAsync` | Fact   | A package with no process section leaves the target's process configuration untouched.                                                                                                                                               |
| `APackageWithContentTheGuardWouldRefuseIsRefusedBeforeAnythingChangesAsync`            | Theory | A package with a forbidden element, a wrong hash or key or bad content is refused naming the definition, and one with two approved versions, an unknown status or time zone is refused as unreadable, before any change or snapshot. |
| `AFailureWhileImportingProcessConfigurationRollsTheWholeImportBackAsync`               | Fact   | A failure while inserting process rows rolls back the model changes and every process row of the same import.                                                                                                                        |
| `TheExportCarriesNoRuntimeProcessDataAsync`                                            | Fact   | A snapshot body holds none of the runtime process data of an instance.                                                                                                                                                               |

### GraphPreservationTests

`Jube.Test.Preservation.GraphPreservationTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                                                | Kind | Verifies                                                                                                                                                                                                    |
|-----------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheExportCarriesTheRegistryItsEdgesAndItsRoleGrantsAsync`                                          | Fact | The package carries the graph registry with its edges nested, and the role grant on it.                                                                                                                     |
| `ARegistryRoundTripsIntoAnotherTenantRekeyedAndEveryReferenceResolvesAsync`                         | Fact | A registry imported into another tenant is re-keyed with its edges, the case workflow and the model graph recall follow the new guid, grants are dropped when no roles travel, and the source is untouched. |
| `ReimportingIntoTheSameTenantKeepsGuidsSoftDeletesTheOldRowsAndResetsTheBuildOfEventEdgesOnlyAsync` | Fact | A same tenant import keeps guids, soft deletes the old and the omitted rows under the import id, re-grants the role, and resets the build state of event edges but not of the case edge.                    |
| `APackageWithoutAGraphSectionLeavesTheTargetsGraphConfigurationAloneAsync`                          | Fact | A package from before graphs were carried leaves the target's registries, edges and grants alone.                                                                                                           |
| `AGrantOnARegistryOrRoleThePackageDoesNotCarryIsDroppedAsync`                                       | Fact | A grant naming a registry or a role that is not in the package is discarded.                                                                                                                                |
| `AFailureAfterTheGraphIsImportedRollsTheGraphAndTheWholeImportBackAsync`                            | Fact | A failure after the graph rows are imported rolls back their soft delete and insert and the model changes together.                                                                                         |

### ProcessPreservationRefusalTests

`Jube.Test.Preservation.ProcessPreservationRefusalTests` — 9 tests. Category: Service. Collection: Database.

| Test                                                                                               | Kind | Verifies                                                                                                                                                                   |
|----------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `SkippingInvalidDefinitionsIsOffUnlessTheCallerAsksForIt`                                          | Fact | The request and the library option both default to refusing rather than skipping.                                                                                          |
| `ARefusedPackageNamesTheDefinitionAndTheFindingCodeAndLeavesAnAuditRecordAsync`                    | Fact | A refused package names the definition key and the finding code and nothing else, writes an audit record, marks the import as failed with the reason, and changes nothing. |
| `SkippingInvalidDefinitionsImportsEverythingElseAndListsWhatWasLeftOutAsync`                       | Fact | A failing definition is not imported at all, the offers, bindings and hooks naming it are dropped, everything else imports, and the result and the audit record list it.   |
| `SkippingInvalidDefinitionsReportsNothingWhenNothingFailsAsync`                                    | Fact | The skip option on a clean package reports nothing skipped and imports every definition.                                                                                   |
| `TheTargetsProcessConfigurationIsClearedBeforeThePackageIsInsertedAndRestoredIfAnythingFailsAsync` | Fact | The clearing step is inside the transaction, so a failure after it restores the target's definitions, versions and offers.                                                 |
| `TheClearRetiresAVersionAnInstanceRunsAndNeverDeletesItAsync`                                      | Fact | A version a process instance refers to is marked deleted and kept with its content, and its definition stays.                                                              |
| `ThePreviewWarnsWhenAnApprovedVersionRunsAsAUserTheTargetDoesNotHaveAsync`                         | Fact | The preview warns, naming the user, when the run-as user of an approved version is not in the tenant, and does not when the user exists.                                   |
| `ThePreviewBlocksOnAFailingDefinitionAndOnlyWarnsWhenTheCallerWillSkipItAsync`                     | Fact | The preview blocks, naming the definition, on a failing definition, and only warns when the caller will skip it.                                                           |
| `ARestoreThatFailsTheGuardSurfacesTheNamedReasonNotAnUnexpectedErrorAsync`                         | Fact | A snapshot restore refused by the guard raises the named reason and an audit record instead of an unexpected error.                                                        |

### PreservationResourceLocalisationTests

`Jube.Test.Preservation.PreservationResourceLocalisationTests` — 25 test cases (two theories of 4 messages each and one
of 17 job messages). Category: Unit.

| Test                                                           | Kind   | Verifies                                                                                                                                                             |
|----------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EachNewMessageExistsInAllTenLanguagesWithTheSamePlaceholders` | Theory | The run-as warning, the skipped definition warning, the refusal blocker and the refusal message exist in all ten languages, translated , with the same placeholders. |
| `EachNewMessageFormatsWithItsArgumentsInEveryLanguage`         | Theory | Each of those messages formats with its arguments and shows the definition key in every language.                                                                    |
| `EachJobMessageExistsInAllTenLanguagesWithTheSamePlaceholders` | Theory | Each message of the Preservation background jobs exists in all ten languages, translated , with the same placeholders.                                               |

### PreservationLimitsTests

`Jube.Test.Preservation.PreservationLimitsTests` — 5 tests. Category: Unit.

| Test                                                                                          | Kind   | Verifies                                                                                     |
|-----------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------|
| `ThePackageCapsDefaultToOneGibibyteAndTheSynchronousAndSnapshotCapsStayAtOneHundredMebibytes` | Fact   | The package caps default to 1 GiB while the synchronous and snapshot caps stay at 100 MiB.   |
| `EverySettingIsRead`                                                                          | Fact   | Every Preservation limit setting is read.                                                    |
| `AByteCapLargerThanAnArrayIsHeldAtTwoThousandMillion`                                         | Fact   | A byte cap larger than an array can hold is held at 2000000000.                              |
| `ThePieceSizeIsKeptWithinItsBounds`                                                           | Theory | The piece size is kept between 1 MiB and 32 MiB.                                             |
| `TheSynchronousImportCapNeverExceedsThePackageCap`                                            | Fact   | The synchronous import cap never exceeds the package cap.                                    |

### PreservationPackagePlanTests

`Jube.Test.Preservation.PreservationPackagePlanTests` — 6 tests. Category: Unit.

| Test                                                     | Kind   | Verifies                                                                           |
|----------------------------------------------------------|--------|------------------------------------------------------------------------------------|
| `ThePieceCountCoversTheWholePackage`                     | Theory | The piece count covers the whole package.                                          |
| `EveryPieceButTheLastIsFull`                             | Theory | Every piece but the last is full and a sequence outside the package has no length. |
| `OnlyTheNextPieceOrAnIdenticalRepeatOfTheLastIsAccepted` | Theory | Only the next piece, or an identical repeat of the last, is accepted.              |
| `TheHashIsLowerCaseHexadecimalSha256`                    | Fact   | A piece hash is lower case hexadecimal SHA-256.                                    |
| `TheFileNameIsReducedToItsFinalSegment`                  | Theory | A file name is reduced to its final segment without control characters.            |
| `ALongFileNameIsCut`                                     | Fact   | A long file name is cut to 256 characters.                                         |

### PreservationOperationOutcomesTests

`Jube.Test.Preservation.PreservationOperationOutcomesTests` — 6 tests. Category: Unit.

| Test                                                     | Kind | Verifies                                                                   |
|----------------------------------------------------------|------|----------------------------------------------------------------------------|
| `ARefusedPermissionIsRejected`                           | Fact | A refused permission ends the job Rejected as Forbidden.                   |
| `ABadPackageOrOneTooLargeIsRejected`                     | Fact | A bad or oversized package ends the job Rejected.                          |
| `ARefusedProcessDefinitionKeepsItsKeyAndFindings`        | Fact | A refused process definition keeps its key and findings.                   |
| `ARefusedSafetySnapshotAndARefusedExportCarryTheirCodes` | Fact | A refused safety snapshot and a refused export carry their codes.          |
| `ANodeStoppingReturnsTheOperationAndACancelEndsIt`       | Fact | A stopping node returns the job to Pending and a cancel ends it.           |
| `AnythingElseFailsWithAFixedSentenceAndNoDetail`         | Fact | Any other failure ends the job Failed with a fixed sentence and no detail. |

### PayloadLightenerTests

`Jube.Test.Preservation.PayloadLightenerTests` — 3 tests. Category: Unit.

| Test                                                           | Kind | Verifies                                                                                  |
|----------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `ALightenedPayloadReadsAsOneBuiltWithTheLargeSwitchesOff`      | Fact | A payload with the large sections removed reads as one built with the large switches off. |
| `ALightenedSnapshotBodyReadsAsOneBuiltWithTheLargeSwitchesOff` | Fact | A snapshot body with the large sections removed reads the same way.                       |
| `APayloadThatCarriesNothingStaysAsItIs`                        | Fact | A payload that carries none of them is left as it is.                                     |

### PreservationExportBoundTests

`Jube.Test.Preservation.PreservationExportBoundTests` — 2 tests. Category: Unit.

| Test                                                                   | Kind   | Verifies                                                                             |
|------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------|
| `AnExportThatUnpacksToMoreThanAnImportAcceptsIsRefusedAndNamesASwitch` | Fact   | An export that unpacks to more than an import accepts is refused and names a switch. |
| `AnExportWithinTheBoundOrWithoutOneIsAccepted`                         | Theory | An export within the bound, or with none, is accepted.                               |

### PreservationSchemaCoverageTests

`Jube.Test.Preservation.PreservationSchemaCoverageTests` — 2 tests. Category: Convention.

| Test                                                                                   | Kind | Verifies                                                                                                                             |
|----------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------|
| `EveryTableInTheSchemaIsCarriedExcludedOrClassifiedSoANewTableCannotBeAddedUnreviewed` | Fact | Every table in the schema is carried by the export, excluded with a reason or classified, so a new table cannot be added unreviewed. |
| `EveryOpenGapNamesARealTableThatIsStillNotCarried`                                     | Fact | Every open gap names a real table that is still not carried, so a gap is removed once it is closed.                                  |

### PreservationCoverageTests

`Jube.Test.Preservation.PreservationCoverageTests` — 9 tests. Category: Convention.

| Test                                                                                  | Kind   | Verifies                                                                                          |
|---------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------|
| `EveryExhaustiveAnalyticsAndProcessTableIsExportedOrExplicitlyExcludedWithAReason`    | Fact   | Every exhaustive, analytics and process table is exported or explicitly excluded with a reason.   |
| `TheProcessPayloadCarriesExactlyTheConfigurationTablesAndTheRuntimeTablesAreExcluded` | Fact   | The process payload carries exactly the configuration tables and the runtime tables are excluded. |
| `ExclusionsAreRealFamilyTablesThatAreNotAlsoExportedAndCarryAReason`                  | Fact   | Exclusions are real family tables that are not also exported and carry a reason.                  |
| `TheCacheIsExcludedAndTheAnalyticsPayloadCarriesExactlyTheRoundTrippedTables`         | Fact   | The cache is excluded and the analytics payload carries exactly the round tripped tables.         |
| `TheExhaustiveTreeSpecCoversEveryExportedExhaustiveTable`                             | Fact   | The exhaustive tree spec covers every exported exhaustive table.                                  |
| `EveryMappedMemberHasAUniqueMessagePackKeyOnAMessagePackObject`                       | Theory | Every mapped member has a unique message pack key on a message pack object.                       |
| `EnumColumnsAreWrittenAsTheirIntegerValue`                                            | Fact   | Enum columns are written as their integer value.                                                  |
| `EveryAnalyticsColumnSurvivesMessagePackWhetherSetOrNull`                             | Theory | Every analytics column survives message pack whether set or null.                                 |
| `KeysOfTheCoveredTypesNeverRenumberAndNewMembersOnlyAppend`                           | Fact   | Keys of the covered types never renumber and new members only append.                             |

### PreservationSummarySectionsTests

`Jube.Test.Preservation.PreservationSummarySectionsTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                                   | Kind | Verifies                                                                                                                                                                                                                     |
|--------------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EverySectionCountAndRowEqualsTheFullExportAndItsSizeIsPresentExactlyWhenTheExportsIsAsync`            | Fact | The summary's count and rows of every section equal what the full export summarises for a tenant with models, a list, a dictionary, a role and analytics, a size is present exactly when the export's is, and the total is the sum of the sections. |
| `ASummaryWithNoTimeLeftAnswersWithEverySectionAndNothingMeasuredAsync`                                 | Fact | A summary whose time budget is spent still answers with all thirteen sections, unmeasured sections empty, no warnings and the export cap intact.                                                                              |
| `AnotherTenantsRowsAreNeverCountedAsync`                                                               | Fact | A second tenant's models, list values, dictionaries and analytics never appear in the summary of the first.                                                                                                                  |

## Reporting

### PostgresJitTests

`Jube.Test.Reporting.PostgresJitTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                     | Kind | Verifies                                                                                             |
|------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `ByDefaultJitIsOffInsideTheGuardTransactionAsync`                                        | Fact | By default JIT is off inside the guard transaction.                                                  |
| `WithJitEnabledTheServerSettingIsLeftAloneAsync`                                         | Fact | With JIT enabled the server setting is left alone.                                                   |
| `AfterTheGuardEndsTheSameConnectionIsBackOnTheServerDefaultSoNothingLeaksToThePoolAsync` | Fact | After the guard ends the same connection is back on the server default so nothing leaks to the pool. |

### PostgresArchiveSampleDefaultRangeTests

`Jube.Test.Reporting.PostgresArchiveSampleDefaultRangeTests` — 1 test. Category: Service. Collection: Database.

| Test                                                       | Kind | Verifies                                                                                                         |
|------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------|
| `StreamingAnArchiveSampleWithNoDatesCoversTheLastDayAsync` | Fact | Streaming an archive sample with no dates covers the last day, from a day ago to now, and not an inverted range. |

### ReportConnectionAdviceTests

`Jube.Test.Reporting.ReportConnectionAdviceTests` — 4 tests (the first is a theory of 7 cases). Category: Unit.

| Test                                                                    | Kind   | Verifies                                                                                                     |
|-------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------|
| `TheReportConnectionIsAssessedAgainstTheApplicationLogin`               | Theory | Unset, same-login and separate report connections are told apart.                                            |
| `WithNoApplicationConnectionASetReportConnectionIsLeftAlone`            | Fact   | A set report connection is not flagged when there is no application connection to compare.                   |
| `TheWarningNamesTheRemedyAndNeverCarriesAnyConnectionDetail`            | Fact   | The startup warning names the remedy and carries no connection detail.                                       |
| `TheDocumentedSelectOnlyRoleGrantsExactlyTheTablesTheAllowListCanReach` | Fact   | The GRANT SELECT list in the Visualisations security policy page equals the tables the allow-list can reach. |

### ReportLimitsTests

`Jube.Test.Reporting.ReportLimitsTests` — 4 tests (the first is a theory of 4 cases). Category: Unit.

| Test                                                       | Kind   | Verifies                                                                      |
|------------------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `SettingsFallBackToTheDefaultsWhenMissingOrNotPositive`    | Theory | Report limit settings fall back to the defaults when missing or not positive. |
| `ApproximateBytesCountsStringsBytesAndNestedArrays`        | Fact   | Cell size is counted for strings, byte arrays, arrays and scalars.            |
| `ApproximateBytesStopsEarlyOnceTheCeilingIsPassed`         | Fact   | Counting stops once the ceiling is passed.                                    |
| `ACodedRefusalSurvivesTheErrorDescriberSoItCanBeLocalised` | Fact   | A coded refusal survives the error describer so it can be localised.          |

### PostgresErrorDescriberTests

`Jube.Test.Reporting.PostgresErrorDescriberTests` — 1 test (a theory of 4 cases). Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                                                                                                                      |
|-----------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ADatabaseErrorIsDescribedGenericallyWithNothingOfTheDatabaseMessage` | Theory | A database error is described with the generic coded message and carries none of the database message, SQLSTATE or hint, while the real exception stays attached for logging. |

### PostgresSqlValidatorTests

`Jube.Test.Reporting.PostgresSqlValidatorTests` — 16 tests. Category: Reporting.

| Test                                                                      | Kind | Verifies                                                                            |
|---------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `AssertSelectOnlyAllowsAPlainSelect`                                      | Fact | Assert select only allows a plain select.                                           |
| `AssertSelectOnlyRejectsAnInsert`                                         | Fact | Assert select only rejects an insert.                                               |
| `AssertSelectOnlyRejectsADataModifyingCte`                                | Fact | Assert select only rejects a data modifying cte.                                    |
| `EscapeStringLiteralWrapsInSingleQuotes`                                  | Fact | Escape string literal wraps in single quotes.                                       |
| `EscapeStringLiteralDoublesEmbeddedSingleQuotes`                          | Fact | Escape string literal doubles embedded single quotes.                               |
| `EscapeStringLiteralNeutralisesAClassicInjectionAttempt`                  | Fact | Escape string literal neutralises a classic injection attempt.                      |
| `RewriteTableReferencesSubstitutesATopLevelFromReference`                 | Fact | Rewrite table references substitutes a top level from reference.                    |
| `RewriteTableReferencesFindsATableHiddenInsideAWhereClauseSubquery`       | Fact | Rewrite table references finds a table hidden inside a where clause subquery.       |
| `RewriteTableReferencesLeavesAnExplicitlySafeTableUntouched`              | Fact | Rewrite table references leaves an explicitly safe table untouched.                 |
| `RewriteTableReferencesThrowsForAnUnregisteredTopLevelTable`              | Fact | Rewrite table references throws for an unregistered top level table.                |
| `RewriteTableReferencesThrowsForAnUnregisteredTableHiddenInsideASubquery` | Fact | Rewrite table references throws for an unregistered table hidden inside a subquery. |
| `RewriteTableReferencesThrowsForAnUnregisteredTableInAJoin`               | Fact | Rewrite table references throws for an unregistered table in a join.                |
| `RewriteTableReferencesThrowsForAnUnregisteredTableInACte`                | Fact | Rewrite table references throws for an unregistered table in a cte.                 |
| `RewriteTableReferencesPreservesAnExplicitAliasForColumnQualification`    | Fact | Rewrite table references preserves an explicit alias for column qualification.      |
| `RewriteTableReferencesRejectsANonSelectEvenIfEveryTableIsRegistered`     | Fact | Rewrite table references rejects a non select even if every table is registered.    |
| `RewriteTableReferencesOutputIsItselfReparseableAsAPureSelect`            | Fact | Rewrite table references output is itself reparseable as a pure select.             |

### PostgresDataTypeClassifierTests

`Jube.Test.Reporting.PostgresDataTypeClassifierTests` — 4 tests. Category: Unit.

| Test                                                     | Kind   | Verifies                                                           |
|----------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ClassifiesTheCommonPostgresTypes`                       | Theory | Classifies the common postgres types.                              |
| `IgnoresTypeModifiersCaseAndSpacing`                     | Theory | Ignores type modifiers case and spacing.                           |
| `TreatsAnythingUnreadableAsText`                         | Theory | Treats anything unreadable as text.                                |
| `KeepsTheStoredNumbersTheOldViewerAndExistingRowsRelyOn` | Fact   | Keeps the stored numbers the old viewer and existing rows rely on. |

## Repository

### PostgresErrorPositionTests

`Jube.Test.Reporting.PostgresErrorPositionTests` — 6 tests. Category: Unit.

| Test                                                                   | Kind   | Verifies                                                                            |
|------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------|
| `APositionInAnUnchangedStatementIsKept`                                | Fact   | A position in an unchanged statement is kept.                                       |
| `APositionBeforeARewrittenTableIsKept`                                 | Fact   | A position before a rewritten table is kept.                                        |
| `APositionAfterARewrittenTableIsShiftedBackByTheLengthTheRewriteAdded` | Fact   | A position after a rewritten table is shifted back by the length the rewrite added. |
| `APositionInsideTheRewrittenTableIsNotGuessed`                         | Fact   | A position inside the rewritten table is not guessed.                               |
| `NothingUsableGivesNoPosition`                                         | Theory | Nothing usable gives no position.                                                   |
| `ALineAndColumnAreCountedFromOne`                                      | Theory | A line and column are counted from one.                                             |

### DeleteAsVersionRepositoryTests

`Jube.Test.Repository.DeleteAsVersionRepositoryTests` — 8 tests. Category: Service. Collection: Database.

| Test                                                                                | Kind | Verifies                                                                                      |
|-------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `DeletingARequestXPathWritesThePreDeleteRowToTheVersionTableAsync`                  | Fact | Deleting a request x path writes the pre delete row to the version table.                     |
| `DeletingARequestXPathBumpsTheCoreVersionSoTheDeleteIsItsOwnApprovableVersionAsync` | Fact | Deleting a request x path bumps the core version so the delete is its own approvable version. |
| `DeletingARequestXPathWhoseVersionIsUnsetTreatsItAsVersionOneAsync`                 | Fact | Deleting a request x path whose version is unset treats it as version one.                    |
| `DeletingALockedRequestXPathThrowsAndWritesNoVersionRowAsync`                       | Fact | Deleting a locked request x path throws and writes no version row.                            |
| `DeletingAnAlreadyDeletedRequestXPathThrowsAndDoesNotVersionItTwiceAsync`           | Fact | Deleting an already deleted request x path throws and does not version it twice.              |
| `DeletingAnActivationRuleVersionsItBecauseItIsTheKindTheEngineGatesOnAsync`         | Fact | Deleting an activation rule versions it because it is the kind the engine gates on.           |
| `DeletingAListValueVersionsItThroughTheGrandparentScopedPredicateAsync`             | Fact | Deleting a list value versions it through the grandparent scoped predicate.                   |
| `DeletingAModelVersionsItThroughTheDirectlyTenantedPredicateAsync`                  | Fact | Deleting a model versions it through the directly tenanted predicate.                         |

### DeleteTransactionTests

`Jube.Test.Repository.DeleteTransactionTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                        | Kind | Verifies                                                                          |
|-----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `ADeleteInsideACallersTransactionIsUndoneWhenThatTransactionRollsBackAsync` | Fact | A delete inside a callers transaction is undone when that transaction rolls back. |
| `AStandaloneDeleteCommitsTheRowAndBothVersionRowsTogetherAsync`             | Fact | A standalone delete commits the row and both version rows together.               |

### DictionaryEvalExpressionRepositoryTests

`Jube.Test.Repository.DictionaryEvalExpressionRepositoryTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                    | Kind | Verifies                                                                    |
|-------------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `GetAsyncReturnsASeededRowAsync`                                        | Fact | Get async returns a seeded row.                                             |
| `GetAsyncReturnsMultipleSeededRowsAsync`                                | Fact | Get async returns multiple seeded rows.                                     |
| `UpdateCompileStatusAsyncMarksARowAsSuccessfullyCompiledAsync`          | Fact | Update compile status async marks a row as successfully compiled.           |
| `UpdateCompileStatusAsyncRecordsAFailureAndItsErrorMessageAsync`        | Fact | Update compile status async records a failure and its error message.        |
| `UpdateCompileStatusAsyncOverwritesAPreviousCompileErrorOnceFixedAsync` | Fact | Update compile status async overwrites a previous compile error once fixed. |
| `UpdateCompileStatusAsyncOnlyAffectsTheTargetedRowAsync`                | Fact | Update compile status async only affects the targeted row.                  |

### DictionaryKvpReviveTests

`Jube.Test.Repository.DictionaryKvpReviveTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                           | Kind | Verifies                                                              |
|----------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `ADeletedKeyValuePairIsReachableByIdAndRevivedByAnUpdateAsync` | Fact | A deleted key value pair is reachable by id and revived by an update. |
| `ReviveWritesOnlyTheTwoDeleteArchivesAndNoExtraVersionAsync`   | Fact | Revive writes only the two delete archives and no extra version.      |

### EngineNodeRetirementTests

`Jube.Test.Repository.EngineNodeRetirementTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                            | Kind | Verifies                                                                      |
|-----------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `ANodeThatStopsCleanlyRetiresItsOwnHeartbeatAndNoOneElsesAsync` | Fact | A node that stops cleanly retires its own heartbeat rows and no other node's. |
| `ARetiredNodeIsNoLongerOfferedToTheModelIntegrityCheckAsync`    | Fact | A retired node is no longer offered to the model integrity check.             |
| `ANodeThatStartsAgainRevivesItsRetiredHeartbeatAsync`           | Fact | A node that starts again revives its retired heartbeat.                       |

### EngineSnapshotPruneTests

`Jube.Test.Repository.EngineSnapshotPruneTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                          | Kind | Verifies                                                                                      |
|-------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `ASnapshotOfAnInstanceThatStoppedReportingIsRemovedButALiveOneIsKeptAsync`    | Fact | A snapshot of an instance that stopped reporting is logically deleted but a live one is kept. |
| `TheInstanceDoingThePruneIsNeverRemovedEvenWithoutAFreshHeartbeatAsync`       | Fact | The instance doing the prune is never removed even without a fresh heartbeat.                 |
| `ASyncRemovesTheNodeRowOfAnInstanceThatStoppedReportingButKeepsLiveOnesAsync` | Fact | A sync removes the node row of an instance that stopped reporting but keeps live ones.        |

### LogicalDeletionRepositoryTests

`Jube.Test.Repository.LogicalDeletionRepositoryTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                   | Kind | Verifies                                                                                                                                                                                                      |
|----------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AnUnlinkedCaseLinkIsLogicallyDeletedHiddenFromTheListAndCanBeLinkedAgainAsync`        | Fact | An unlinked case link is marked deleted with who and when, is hidden from the list, and the same pair can be linked again because the unique index covers live rows only.                                     |
| `ReplacingATagLogicallyDeletesTheNodesItNoLongerHoldsAndRevivesTheOnesThatReturnAsync` | Fact | Replacing a graph node tag marks the nodes it no longer holds deleted, a node that returns is revived in place with its new distance, readers see only live rows, and removing other tags marks them deleted. |
| `ANodeThatReportsAgainAfterBeingLogicallyDeletedRevivesItsOwnRowAsync`                 | Fact | An engine node whose row was marked deleted for silence revives the same row, with its heartbeat and synchronised date refreshed, when it reports again.                                                      |

### ApprovalRequirementsTests

`Jube.Test.Repository.ApprovalRequirementsTests` — 7 tests. Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                                  |
|--------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------|
| `WithNothingConfiguredEveryKindNeedsOneApproval`                         | Fact   | With nothing configured every kind needs one approval.                                    |
| `TheSettingForOneKindOverridesTheSettingForEveryKind`                    | Fact   | The setting for one kind overrides the setting for every kind.                            |
| `ASettingThatCannotBeReadResolvesToOneNeverToNone`                       | Theory | ASetting that cannot be read resolves to one never to none.                               |
| `ASettingAboveTenOrWithWhitespaceOrASignIsTakenAsWrittenAndNeverLowered` | Theory | A setting above ten, or with whitespace or a sign, is taken as written and never lowered. |
| `AModelsOwnNumbersOverrideTheSettingsForTheKindsItNames`                 | Fact   | AModels own numbers override the settings for the kinds it names.                         |
| `AModelValueThatCannotBeReadLeavesTheSettingInForce`                     | Theory | AModel value that cannot be read leaves the setting in force.                             |
| `TheStoredFormIsOrderedByKindAndReadsBackTheSame`                        | Fact   | The stored form is ordered by kind and reads back the same.                               |

### EntityApprovalResolverTests

`Jube.Test.Repository.EntityApprovalResolverTests` — 28 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                    |
|-----------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `AnEntityWithNoApprovalAtAllHasNoEffectiveVersion`                                | Fact | An entity with no approval at all has no effective version.                                 |
| `TheCurrentVersionRunsWhenItIsApproved`                                           | Fact | The current version runs when it is approved.                                               |
| `AnUnapprovedEditFallsBackToTheLastApprovedVersion`                               | Fact | An unapproved edit falls back to the last approved version.                                 |
| `TheHighestApprovedVersionWins`                                                   | Fact | The highest approved version wins.                                                          |
| `AnApprovalForAVersionAheadOfTheCurrentRowIsIgnored`                              | Fact | An approval for a version ahead of the current row is ignored.                              |
| `ARejectedVersionNeverRuns`                                                       | Fact | A rejected version never runs.                                                              |
| `ARejectionOnTheCurrentVersionFallsBackToTheEarlierApprovedOne`                   | Fact | A rejection on the current version falls back to the earlier approved one.                  |
| `ARejectionSittingBetweenTwoApprovalsDoesNotBlockTheLaterOne`                     | Fact | A rejection sitting between two approvals does not block the later one.                     |
| `ARejectionOnAnOtherwiseApprovedVersionWinsOverTheApproval`                       | Fact | A rejection on an otherwise approved version wins over the approval.                        |
| `OneApprovalIsNotEnoughWhenTwoAreRequired`                                        | Fact | One approval is not enough when two are required.                                           |
| `TwoDistinctApproversSatisfyATwoApproverThreshold`                                | Fact | Two distinct approvers satisfy a two approver threshold.                                    |
| `TheSameApproverTwiceDoesNotSatisfyATwoApproverThreshold`                         | Fact | The same approver twice does not satisfy a two approver threshold.                          |
| `WithTwoRequiredTheResolverFallsBackToAFullyApprovedEarlierVersion`               | Fact | With two required the resolver falls back to a fully approved earlier version.              |
| `EffectiveVersionsAreResolvedPerEntity`                                           | Fact | Effective versions are resolved per entity.                                                 |
| `AnEntityWithApprovalsButNoCurrentRowIsNotResolved`                               | Fact | An entity with approvals but no current row is not resolved.                                |
| `RejectionIsReportedForTheVersionItWasMadeAgainst`                                | Fact | Rejection is reported for the version it was made against.                                  |
| `AVersionWithNoRowsAtAllIsPending`                                                | Fact | A version with no rows at all is pending.                                                   |
| `AnApprovedVersionIsNotPending`                                                   | Fact | An approved version is not pending.                                                         |
| `ARejectedVersionIsNotPendingBecauseItNeedsAnEditToStartAgain`                    | Fact | A rejected version is not pending because it needs an edit to start again.                  |
| `AVersionShortOfItsApproverThresholdIsStillPending`                               | Fact | A version short of its approver threshold is still pending.                                 |
| `APendingDeleteResolvesToThePreDeleteVersionSoTheEntityKeepsRunning`              | Fact | A pending delete resolves to the pre delete version so the entity keeps running.            |
| `AnApprovedDeleteResolvesToTheDeletedVersionSoTheEntityCanBeDropped`              | Fact | An approved delete resolves to the deleted version so the entity can be dropped.            |
| `ARejectedDeleteLeavesTheEntityRunningAtThePreDeleteVersion`                      | Fact | A rejected delete leaves the entity running at the pre delete version.                      |
| `ADeleteOfANeverApprovedEntityLeavesNothingToFallBackTo`                          | Fact | A delete of a never approved entity leaves nothing to fall back to.                         |
| `ARequirementOfNoneIsMetByTheOneRecordedRow`                                      | Fact | ARequirement of none is met by the one recorded row.                                        |
| `ARowWithoutARecordedRequirementIsReadAsNeedingOne`                               | Fact | ARow without arecorded requirement is read as needing one.                                  |
| `AVersionApprovedUnderItsRecordedRequirementStaysApprovedWhateverIsRequiredLater` | Fact | AVersion approved under its recorded requirement stays approved whatever is required later. |
| `TheHighestRequirementRecordedOnAVersionGoverns`                                  | Fact | The highest requirement recorded on aversion governs.                                       |

### GetApprovedEntityQueryMappingTests

`Jube.Test.Repository.GetApprovedEntityQueryMappingTests` — 12 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                             |
|-------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `AVersionRowMapsOntoTheEntityItIsAVersionOf`                            | Fact | A version row maps onto the entity it is a version of.                               |
| `TheEntityTakesTheParentIdAndNotTheIdOfTheVersionRow`                   | Fact | The entity takes the parent id and not the id of the version row.                    |
| `MembersTheVersionTableDoesNotCarryAreLeftUnset`                        | Fact | Members the version table does not carry are left unset.                             |
| `TheVersionNumberIsReadFromTheVersionRow`                               | Fact | The version number is read from the version row.                                     |
| `AVersionRowWithNoVersionNumberNeverMatchesAWantedVersion`              | Fact | A version row with no version number never matches a wanted version.                 |
| `TheParentIdPredicateSelectsOnlyTheRequestedParents`                    | Fact | The parent id predicate selects only the requested parents.                          |
| `TheParentIdPredicateSkipsRowsWhoseNullableParentIsNotSet`              | Fact | The parent id predicate skips rows whose nullable parent is not set.                 |
| `AListValueVersionMapsOntoTheValueItIsAVersionOf`                       | Fact | A list value version maps onto the value it is a version of.                         |
| `ADeletedRowIsRecognisedAsDeletedSoAnApprovedDeleteTakesEffect`         | Fact | A deleted row is recognised as deleted so an approved delete takes effect.           |
| `AnUndeletedRowIsNotTreatedAsDeletedWhetherTheFlagIsZeroOrUnset`        | Fact | An undeleted row is not treated as deleted whether the flag is zero or unset.        |
| `TheVersionRowBehindAPendingDeleteMapsBackToAnUndeletedEntity`          | Fact | The version row behind a pending delete maps back to an undeleted entity.            |
| `AVersionTypeWithoutTheNamedParentPropertyIsRefusedWhenTheQueryIsBuilt` | Fact | A version type without the named parent property is refused when the query is built. |

### VersionMappersTests

`Jube.Test.Repository.VersionMappersTests` — 3 tests. Category: Unit.

| Test                                                                                          | Kind | Verifies                                                                                                        |
|-----------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------|
| `EveryVersionedApprovalRepositoryPairHasAMapperInBothDirections`                              | Fact | Every versioned approval repository pair has a mapper in both directions.                                       |
| `AnEntityMapsToItsVersionAndBackWithoutLosingValues`                                          | Fact | An entity maps to its version and back without losing values.                                                   |
| `EveryMemberAnEntityAndItsVersionShareIsCarriedInBothDirectionsExceptTheIdentityOnTheWayBack` | Fact | Every member an entity and its version share is carried in both directions except the identity on the way back. |

### ReviveDeletedRepositoryTests

`Jube.Test.Repository.ReviveDeletedRepositoryTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                     | Kind | Verifies                                                                        |
|--------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `ADeletedRowIsReachableByIdSoItCanBeOpenedAndEditedAsync`                | Fact | A deleted row is reachable by id so it can be opened and edited.                |
| `RevivingADeletedRowMakesItLiveAgainAndArchivesTheDeletedStateOnceAsync` | Fact | Reviving a deleted row makes it live again and archives the deleted state once. |

### CaseRiskAssessmentRepositoryTests

`Jube.Test.Repository.CaseRiskAssessmentRepositoryTests` — 9 tests.
Category: Service. Collection: Database.

| Test                                                               | Kind | Verifies                                                                |
|--------------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `SequencesCountUpFromOnePerCaseAndAreIndependentBetweenCasesAsync` | Fact | Sequences count up from one per case and are independent between cases. |
| `InsertStampsTheDateAndEveryFieldRoundTripsIncludingTheJsonAsync`  | Fact | Insert stamps the date and every field round trips including the json.  |
| `LatestIsTheHighestSequenceAndACaseWithNoAssessmentHasNoneAsync`   | Fact | Latest is the highest sequence and a case with no assessment has none.  |
| `LatestForManyCasesReturnsOneCurrentRowPerAssessedCaseAsync`       | Fact | Latest for many cases returns one current row per assessed case.        |
| `HistoryIsNewestFirstAndHonoursTheLimitAsync`                      | Fact | History is newest first and honours the limit.                          |
| `ConcurrentWritersForOneCaseEachGetADistinctSequenceAsync`         | Fact | Concurrent writers for one case each get a distinct sequence.           |
| `AssessmentsAreRemovedWithTheirCaseAsync`                          | Fact | Assessments are removed with their case.                                |
| `TheRepositoryOffersNoWayToChangeOrRemoveAnAssessment`             | Fact | The repository offers no way to change or remove an assessment.         |
| `TheDatabaseRefusesTwoAssessmentsWithTheSameSequenceForACaseAsync` | Fact | The database refuses two assessments with the same sequence for a case. |

### CaseViewRepositoryTests

`Jube.Test.Repository.CaseViewRepositoryTests` — 5 tests.
Category: Service. Collection: Database.

| Test                                                           | Kind | Verifies                                                              |
|----------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `TheFirstViewInsertsAndLaterViewsReplaceTheSameRowAsync`       | Fact | The first view inserts and later views replace the same row.          |
| `EachUserHasTheirOwnViewOfACaseAndNeverSeesAnothersAsync`      | Fact | Each user has their own view of a case and never sees anothers.       |
| `ViewsForManyCasesComeBackKeyedByCaseAndOnlyForTheCallerAsync` | Fact | Views for many cases come back keyed by case and only for the caller. |
| `ConcurrentViewsOfTheSameCaseByTheSameUserLeaveOneRowAsync`    | Fact | Concurrent views of the same case by the same user leave one row.     |
| `ViewsAreRemovedWithTheirCaseAsync`                            | Fact | Views are removed with their case.                                    |

### CaseStatusTransitionRepositoryTests

`Jube.Test.Repository.CaseStatusTransitionRepositoryTests` — 7 tests.
Category: Service. Collection: Database.

| Test                                                                         | Kind | Verifies                                                                               |
|------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `EnteringAStatusOpensAStayAndMovingOnClosesItWithTheTimeSpentAsync`          | Fact | Entering a status opens a stay and moving on closes it with the time spent.            |
| `EnteringTheStatusTheCaseIsAlreadyInChangesNothingAsync`                     | Fact | Entering the status the case is already in changes nothing.                            |
| `ClosingEndsTheOpenStayAndClosingACaseWithNoOpenStayIsHarmlessAsync`         | Fact | Closing ends the open stay and closing a case with no open stay is harmless.           |
| `ConcurrentEntriesIntoTheSameStatusLeaveExactlyOneOpenStayAsync`             | Fact | Concurrent entries into the same status leave exactly one open stay.                   |
| `TheDatabaseRefusesASecondOpenStayForACaseAsync`                             | Fact | The database refuses a second open stay for a case.                                    |
| `TheBackfillRebuildsStaysFromTheCaseEventsOfAnExistingClosedCaseAsync`       | Fact | The backfill rebuilds stays from the case events of an existing closed case.           |
| `TheBackfillOfAnOpenCaseWithNoMovesLeavesOneOpenStayInItsCurrentStatusAsync` | Fact | The backfill of an open case with no moves leaves one open stay in its current status. |

## Repository sanctions

### AskJoobyBenchmarkInstanceRepositoryTests

`Jube.Test.Repository.AskJooby.AskJoobyBenchmarkInstanceRepositoryTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                | Kind | Verifies                                                                                              |
|---------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `InsertAsyncStartsPendingWithAGuidAndTheCreatingUserAsync`          | Fact | A new run starts Pending with a guid and the creating user.                                           |
| `ClaimTakesTheOldestPendingOnlyWhenNoneIsRunningAsync`              | Fact | The claim takes the oldest pending run, and takes none while another is running.                      |
| `PendingRowCanBeCancelledAndARunningRowOnlyHasCancelRequestedAsync` | Fact | A pending run is cancelled outright and a running run only has a cancel requested.                    |
| `HeartbeatAndProgressApplyOnlyWhileRunningAsync`                    | Fact | The heartbeat and the progress counters are written only while the run is running.                    |
| `StaleRunningRowIsFailedAndAShutdownRowReturnsToPendingAsync`       | Fact | A running run with an old heartbeat is failed as stale and a run held at shutdown returns to pending. |
| `LogicalDeleteIsRefusedWhileActiveAndAppliesOnceFinishedAsync`      | Fact | A run is logically deleted only once it is no longer pending or running.                              |

### AskJoobyBenchmarkSummaryQueryTests

`Jube.Test.Repository.AskJooby.AskJoobyBenchmarkSummaryQueryTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                    | Kind | Verifies                                                                                                                                                                        |
|-------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `KnownRowsGiveTheExpectedFiguresAndErroredRowsAreExcludedAsync`         | Fact | Known rows give the pass rate, tool recall, wasted calls, median duration and flake rate, by area and overall, and errored rows are left out of every rate and counted by kind. |
| `AnInstanceWithNoRowsGivesNoFiguresAndDoesNotThrowAsync`                | Fact | A run with no rows gives no figures and does not throw.                                                                                                                         |
| `ComparisonCarriesTheProfileAndTheLatestSucceededCompatibilityRunAsync` | Fact | The comparison carries the profile and the latest succeeded compatibility run with its blocking failures.                                                                       |
| `ComparisonOfNoInstancesIsEmptyAsync`                                   | Fact | The comparison of no runs is empty.                                                                                                                                             |

### SanctionEntryImportRepositoryTests

`Jube.Test.Repository.Sanctions.SanctionEntryImportRepositoryTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                  | Kind | Verifies                                                                    |
|-----------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `InsertAsyncPersistsAndAssignsAnIdAsync`                              | Fact | Insert async persists and assigns an id.                                    |
| `UpdateAsyncPersistsTheCompletionCountsAndOutcomeAsync`               | Fact | Update async persists the completion counts and outcome.                    |
| `UpdateAsyncPersistsAFailureWithAnErrorMessageAsync`                  | Fact | Update async persists a failure with an error message.                      |
| `GetBySanctionEntrySourceIdAsyncReturnsOnlyImportsForThatSourceAsync` | Fact | Get by sanction entry source id async returns only imports for that source. |
| `GetByIdAsyncForAMissingIdReturnsNullAsync`                           | Fact | Get by id async for a missing id returns null.                              |

### SanctionEntryRejectionRepositoryTests

`Jube.Test.Repository.Sanctions.SanctionEntryRejectionRepositoryTests` — 5 tests. Category: Service. Collection:
Database.

| Test                                                                              | Kind   | Verifies                                                                                   |
|-----------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `InsertAsyncPersistsTheRejectionWithItsReasonAndRawDataAsync`                     | Fact   | Insert async persists the rejection with its reason and raw data.                          |
| `InsertAsyncRoundTripsEveryRejectionReasonAsync`                                  | Theory | Insert async round trips every rejection reason.                                           |
| `GetBySanctionEntryImportIdAsyncReturnsAllRejectionsForThatImportInAnyOrderAsync` | Fact   | Get by sanction entry import id async returns all rejections for that import in any order. |
| `GetBySanctionEntryImportIdAsyncForAnImportWithNoRejectionsReturnsEmptyAsync`     | Fact   | Get by sanction entry import id async for an import with no rejections returns empty.      |
| `GetByIdAsyncForAMissingIdReturnsNullAsync`                                       | Fact   | Get by id async for a missing id returns null.                                             |

### SanctionEntryRepositoryTests

`Jube.Test.Repository.Sanctions.SanctionEntryRepositoryTests` — 9 tests. Category: Service. Collection: Database.

| Test                                                                                | Kind | Verifies                                                                                      |
|-------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `UpsertAsyncOnANewHashInsertsAndReturnsInsertedOutcomeAsync`                        | Fact | Upsert async on a new hash inserts and returns inserted outcome.                              |
| `UpsertAsyncWithTheSameHashAndSourceASecondTimeIsUnchangedAndDoesNotDuplicateAsync` | Fact | Upsert async with the same hash and source a second time is unchanged and does not duplicate. |
| `UpsertAsyncWithTheSameHashButADifferentSourceInsertsASeparateRowAsync`             | Fact | Upsert async with the same hash but a different source inserts a separate row.                |
| `DeleteAsyncSoftDeletesAndSetsAuditColumnsAsync`                                    | Fact | Delete async soft deletes and sets audit columns.                                             |
| `UpsertAsyncOnAPreviouslyDeletedHashRevivesItAndClearsDeletionColumnsAsync`         | Fact | Upsert async on a previously deleted hash revives it and clears deletion columns.             |
| `GetAsyncExcludesSoftDeletedRowsButIncludesActiveOnesAsync`                         | Fact | Get async excludes soft deleted rows but includes active ones.                                |
| `GetActiveBySanctionEntrySourceIdAsyncOnlyReturnsRowsForThatSourceAsync`            | Fact | Get active by sanction entry source id async only returns rows for that source.               |
| `GetActiveBySanctionEntrySourceIdAsyncExcludesSoftDeletedRowsAsync`                 | Fact | Get active by sanction entry source id async excludes soft deleted rows.                      |
| `GetActiveBySanctionEntrySourceIdAsyncForASourceWithNoRowsReturnsEmptyAsync`        | Fact | Get active by sanction entry source id async for a source with no rows returns empty.         |

### SanctionEntrySourceRepositoryTests

`Jube.Test.Repository.Sanctions.SanctionEntrySourceRepositoryTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                      | Kind | Verifies                                                   |
|-----------------------------------------------------------|------|------------------------------------------------------------|
| `GetByIdAsyncReturnsThePersistedConfigurationAsync`       | Fact | Get by id async returns the persisted configuration.       |
| `GetByIdAsyncForAMissingIdReturnsNullAsync`               | Fact | Get by id async for a missing id returns null.             |
| `GetAsyncIncludesEveryConfiguredSourceIncludingOursAsync` | Fact | Get async includes every configured source including ours. |

### SanctionStopTokenRepositoryTests

`Jube.Test.Repository.Sanctions.SanctionStopTokenRepositoryTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                       | Kind | Verifies                                                       |
|------------------------------------------------------------|------|----------------------------------------------------------------|
| `GetAsyncReturnsTheSeededBaselineHonorificsAndTitlesAsync` | Fact | Get async returns the seeded baseline honorifics and titles.   |
| `GetAsyncOnlyReturnsTheTwoDocumentedCategoriesAsync`       | Fact | Get async only returns the two documented categories.          |
| `GetAsyncTokensAreAllLowercaseAsStoredByTheMigrationAsync` | Fact | Get async tokens are all lowercase as stored by the migration. |
| `GetAsyncTokensAreAllUniqueAsync`                          | Fact | Get async tokens are all unique.                               |

## Resilient npgsql

### PgRetryBudgetTests

`Jube.Test.ResilientNpgsql.PgRetryBudgetTests` — 3 tests. Category: Unit. Collection: PgRetryBudget.

| Test                                                    | Kind   | Verifies                                                         |
|---------------------------------------------------------|--------|------------------------------------------------------------------|
| `TheDefaultMatchesTheDocumentedSetting`                 | Fact   | The default matches the documented setting.                      |
| `AConfiguredBudgetIsWhatTheLayerReads`                  | Theory | A configured budget is what the layer reads.                     |
| `ANegativeBudgetIsFlooredAtNoRetriesRatherThanThrowing` | Theory | A negative budget is floored at no retries rather than throwing. |

### PoolClearGateTests

`Jube.Test.ResilientNpgsql.PoolClearGateTests` — 9 tests. Category: Unit.

| Test                                                    | Kind | Verifies                                                          |
|---------------------------------------------------------|------|-------------------------------------------------------------------|
| `TheFirstCallerForAKeyEnters`                           | Fact | The first caller for a key enters.                                |
| `ASecondCallerInsideTheWindowIsBlocked`                 | Fact | A second caller inside the window is blocked.                     |
| `ACallerEntersAgainOnceTheWindowHasElapsed`             | Fact | A caller enters again once the window has elapsed.                |
| `TheWindowIsMeasuredFromTheLastEntryRatherThanTheFirst` | Fact | The window is measured from the last entry rather than the first. |
| `ABlockedAttemptDoesNotExtendTheWindow`                 | Fact | A blocked attempt does not extend the window.                     |
| `KeysAreIndependentOfOneAnother`                        | Fact | Keys are independent of one another.                              |
| `ExactlyOneOfManyConcurrentCallersEntersAsync`          | Fact | Exactly one of many concurrent callers enters.                    |
| `AZeroWindowNeverBlocks`                                | Fact | A zero window never blocks.                                       |
| `TheSharedGateIsReplacedByConfiguration`                | Fact | The shared gate is replaced by configuration.                     |

### PostgresErrorClassificationTests

`Jube.Test.ResilientNpgsql.PostgresErrorClassificationTests` — 18 tests. Category: Unit.

| Test                                                                                    | Kind   | Verifies                                                                                                                                                                            |
|-----------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ARecoverableStateIsRetryable`                                                          | Theory | A recoverable state is retryable.                                                                                                                                                   |
| `AnUnrecoverableStateIsNotRetryable`                                                    | Theory | An unrecoverable state is not retryable.                                                                                                                                            |
| `APermissionDeniedIsNotRetryableSoThePurgeFailureSurfacesRatherThanLooping`             | Fact   | A permission denied is not retryable so the purge failure surfaces rather than looping.                                                                                             |
| `AStateThatSaysNothingAboutConnectionHealthDoesNotClearThePool`                         | Theory | A state that says nothing about connection health does not clear the pool.                                                                                                          |
| `AStaleOrBrokenConnectionClearsThePool`                                                 | Theory | A stale or broken connection clears the pool.                                                                                                                                       |
| `ANonPostgresFailureClearsThePool`                                                      | Fact   | A non postgres failure clears the pool.                                                                                                                                             |
| `AStatementThatExceedsAConfiguredLimitIsNotRetriedBecauseRunningItAgainFailsTheSameWay` | Fact   | A statement that exceeds a configured server limit such as the temporary file limit (53400) is not retried, while too many connections (53300) and out of memory (53200) still are. |
| `AnExhaustedPoolIsRecognisedAsAConnectionAcquisitionTimeout`                            | Fact   | An exhausted pool is recognised as a connection acquisition timeout.                                                                                                                |
| `RecognisingAnAcquisitionTimeoutNeverReadsTheMessage`                                   | Theory | Recognising an acquisition timeout never reads the message.                                                                                                                         |
| `AServerErrorIsNeverAConnectionAcquisitionTimeout`                                      | Theory | A server error is never a connection acquisition timeout.                                                                                                                           |
| `ABareTimeoutIsNotAConnectionAcquisitionTimeout`                                        | Fact   | A bare timeout is not a connection acquisition timeout.                                                                                                                             |
| `AnExhaustedPoolNeitherClearsThePoolNorRecyclesTheConnection`                           | Fact   | An exhausted pool neither clears the pool nor recycles the connection.                                                                                                              |
| `AStaleOrBrokenConnectionIsRecycled`                                                    | Theory | A stale or broken connection is recycled.                                                                                                                                           |
| `AHealthyConnectionIsNotRecycled`                                                       | Theory | A healthy connection is not recycled.                                                                                                                                               |
| `AReadOnlyTransactionIsRetriedRecycledAndClearedTogether`                               | Fact   | A read only transaction is retried recycled and cleared together.                                                                                                                   |
| `TooManyClientsIsRetriedWithoutDisturbingTheConnectionOrThePool`                        | Fact   | Too many clients is retried without disturbing the connection or the pool.                                                                                                          |
| `OnlyALostOrStoppingServerStateIsUnavailability`                                        | Theory | Only the SQL states of a lost or stopping server count as the database being unavailable.                                                                                           |
| `UnreachabilityIsUnavailabilityAndOtherFailuresAreNot`                                  | Fact   | A refused socket and an exhausted pool are unavailability; a protocol error and a programming error are not.                                                                        |

### ShortTimeoutConnectionStringTests

`Jube.Test.ResilientNpgsql.ShortTimeoutConnectionStringTests` — 1 test. Category: Unit.

| Test                            | Kind | Verifies                                                                                              |
|---------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `TheInvokeReadHasShortTimeouts` | Fact | The connection string used by the read of a user's state has two second connect and command timeouts. |

## Volume

### BacktestVolumeTests

`Jube.Test.Volume.BacktestVolumeTests` — 2 tests. Category: Service. Collection: DatabaseExclusive.

| Test                                                                       | Kind | Verifies                                                                          |
|----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `TheBacktestCountsMillionsOfGeneratedRowsExactlyInBoundedMemoryAsync`      | Fact | The backtest counts millions of generated rows exactly in bounded memory.         |
| `TheBacktestReadsTheArchivePageByPageAndCountsExactlyInBoundedMemoryAsync` | Fact | The backtest reads the archive page by page and counts exactly in bounded memory. |

### ReprocessingVolumeTests

`Jube.Test.Volume.ReprocessingVolumeTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                  | Kind | Verifies                                                                                   |
|---------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `ReprocessingProcessesEveryArchivedDocumentOnceUpdatesEveryMatchInBoundedMemoryAsync` | Fact | Reprocessing processes every archived document once updates every match in bounded memory. |

Seeds the archive of a synchronised copy of the example model, reprocesses it with a rule that matches about 5% of
records, and checks that every record is read exactly once, that exactly the matches are updated and updated once each,
that every page but the last is a full page, and that memory stays bounded. It seeds 100,000 records by default, which
`JubeReprocessingVolumeRows` raises for a deeper run.

What it deliberately does not do is assert a throughput. It is a functional test that happens to need volume to be
meaningful, as paging, exactly-once processing and bounded memory are only interesting over more rows than fit in one
page, and a records-per-second floor measured on whatever hardware happens to be running says very little about the
code. The previous floor of 2,000 records a second demonstrated the point: on a four-core runner the test recorded 741,
and the test's own stage breakdown showed why, with sanctions screening taking 34.5 ms of each of the 4,914
re-invocations. The number being measured was sanctions latency, not reprocessing throughput. Performance belongs in a
suite of its own, run on hardware whose capacity is known, rather than in a correctness gate where it can only produce
false alarms.

On a development machine, 1,000,000 records were read and 48,677 matches re-run and updated in 1 minute 25 seconds
(about 11,800 records a second, 570 re-runs a second), in 200 pages of 5,000, with pages read in about 45 ms from first
to last and the heap growing by 74 MB. Writing each match's archive record in its own transaction took more than twice
as long (3 minutes 40 seconds); writing a page's matches together removed most of that cost.

### CasePagesQueryPlanTests

`Jube.Test.Volume.CasePagesQueryPlanTests` — 11 tests. Category: Service. Collection: Database.

Seeds one model with 100,000 archived transactions, 300,000 Archive Key rows and 30,000 cases (3,000 open, 300 held by
the caller, 750 QA samples), runs `EXPLAIN (ANALYZE, BUFFERS)` on the exact statement each Case and Cases page query
builds, and asserts the plan's shape: which indexes are used, that the hot tables are never scanned sequentially, and
how many rows each per-row node touches. Execution time and buffers are written to the test output as a witness and are
never asserted.

| Test                                                                         | Kind   | Verifies                                                                           |
|------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------|
| `EveryIndexBuiltConcurrentlyExistsAndIsValidAsync`                           | Fact   | Every index the migration builds concurrently exists and is valid.                 |
| `TheTriagePageReadsABoundedCandidateSetNotTheWholeQueueAsync`                | Fact   | The triage page reads a bounded candidate set not the whole queue.                 |
| `EveryOtherSortReadsOnlyThePageItReturnsAsync`                               | Theory | Every other sort reads only the page it returns.                                   |
| `TheRailCountsRunAsOneStatementAndAgreeWithTheSeedAsync`                     | Fact   | The rail counts run as one statement and agree with the seed.                      |
| `TheAnalyticsFactsReachTheirEventsThroughTheCaseEventIndexAsync`             | Fact   | The analytics facts reach their events through the case event index.               |
| `TheNetworkCasesPerNodeUseTheKeyIndexAsync`                                  | Fact   | The network cases per node use the key index.                                      |
| `TheJournalForAHeavyKeyTouchesOnlyTheTransactionsThatMatchAsync`             | Fact   | The journal for a heavy key touches only the transactions that match.              |
| `TheJournalForALightKeyReturnsExactlyItsTransactionsAsync`                   | Fact   | The journal for a light key returns exactly its transactions.                      |
| `TheJournalCappedCountUsesTheArchiveKeyIndexAsync`                           | Fact   | The journal capped count uses the Archive Key index.                               |
| `SimilarCasesAreFoundThroughTheComponentLookupFromABoundedCandidateSetAsync` | Fact   | Similar cases are found through the component lookup from a bounded candidate set. |
| `TheSimilaritySweepFindsItsNextCasesThroughTheDueIndexAsync`                 | Fact   | The similarity sweep finds its next cases through the due index.                   |

### ArchiveKeyReindexJobTests

`Jube.Test.Service.Query.ArchiveKeyReindex.ArchiveKeyReindexJobTests` — 9 tests. Category: Service. Collection: Database.

| Test                                                                                      | Kind | Verifies                                                                                                                                   |
|-------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------|
| `AFieldFlaggedAfterHistoryEndsIndexedWithOneKeyForEveryEarlierArchiveRowAsync`            | Fact | Thirty thousand archived rows that predate a flagged field end with the field Indexed and exactly one key of the right type for every row. |
| `ASecondRunInsertsAndUpdatesNothingAndLeavesEveryVersionAloneAsync`                       | Fact | A second walk of an Indexed field inserts and updates nothing and leaves every key version unchanged.                                      |
| `AWalkStoppedByItsCycleBudgetKeepsItsPlaceAndFinishesInLaterCyclesWithoutDuplicatesAsync` | Fact | A walk stopped by its cycle budget releases its claim, keeps its cursor and finishes over later cycles with no duplicate keys.             |
| `AClaimThatWentQuietMidWalkIsRecoveredAndResumesFromTheStoredCursorAsync`                 | Fact | A walk whose claim went quiet is recovered by another node and resumes from the stored cursor without starting a new run.                  |
| `AValueThatCannotBeCastIsCountedAndSkippedWhileTheRestAreKeyedAsync`                      | Fact | A value that cannot be cast to the field's type is counted as a cast failure and skipped while the other rows are keyed.                   |
| `AnEncryptedRequestValueIsCopiedAsTheCiphertextStoredInTheArchivedJsonAsync`              | Fact | An encrypted request value is copied as the ciphertext stored in the archived JSON.                                                        |
| `AKeyThatDiffersFromTheArchivedJsonIsCorrectedWithAVersionBumpAndTheOldValueKeptAsync`    | Fact | A key that differs from the archived JSON is corrected with a version bump and the old value is kept in the key history.                   |
| `AFailingBatchFailsTheFieldWithTheSqlStateAloneAndNeverTheDatabaseTextAsync`              | Fact | A failing batch marks the field Failed with the SQLSTATE alone and no database text.                                                       |
| `ASecondRunnerIsBlockedWhileTheAdvisoryLockIsHeldAndWalksOnceItIsReleasedAsync`           | Fact | A second runner is blocked while the walk's advisory lock is held and walks once it is released.                                           |

### ArchiveKeyReindexReconcilerTests

`Jube.Test.Service.Query.ArchiveKeyReindex.ArchiveKeyReindexReconcilerTests` — 8 tests. Category: Service. Collection: Database.

| Test                                                                                        | Kind | Verifies                                                                                              |
|---------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `AFieldEveryLiveNodeDeclaresIsQueuedPendingAfterTheSettlePeriodAsync`                       | Fact | A field every live node declares is queued Pending with an eligible date after the settle period.     |
| `AFieldOnlyOneOfTwoLiveNodesDeclaresStaysAwaitingSynchronisationUntilTheOtherDoesAsync`     | Fact | A field only one of two live nodes declares stays Awaiting synchronisation until the other does.      |
| `ANodeWithAStaleHeartbeatIsIgnoredWhenDecidingWhetherEveryNodeDeclaresAFieldAsync`          | Fact | A node with a stale heartbeat is ignored when deciding whether every node declares a field.           |
| `ARenamedFieldIsQueuedAgainAsDefinitionChangedWhileAnUnchangedIndexedFieldIsLeftAloneAsync` | Fact | A renamed field is queued again as Definition changed while an unchanged Indexed field is left alone. |
| `AFieldNoLiveNodeDeclaresAnyMoreIsRetiredAndAFreshFlagQueuesItAgainAsync`                   | Fact | A field no live node declares any more is Retired, and flagging it again queues it afresh.            |
| `NothingIsRetiredForAModelWhenNoLiveNodeHasLoadedItAsync`                                   | Fact | Nothing is retired for a model while no live node has loaded it.                                      |
| `AGuardedUpdateLeavesARowAClaimMovedUnderneathTheReaderUntouchedAsync`                      | Fact | A guarded update leaves a row whose claim moved underneath the reader untouched.                      |
| `ARunningFieldWithALiveClaimIsNeitherRequeuedNorRetiredUntilTheWalkReleasesItAsync`         | Fact | A running field with a live claim is neither requeued nor retired until the walk releases it.         |

### ArchiveKeyReindexRestrictedRoleTests

`Jube.Test.Service.Query.ArchiveKeyReindex.ArchiveKeyReindexRestrictedRoleTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                   | Kind | Verifies                                                                                                                                      |
|------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------|
| `TheWholeWalkRunsAsTheRestrictedApplicationRoleWithNoDeleteGrantAsync` | Fact | The whole walk runs as the restricted application role, which has no DELETE grant. Skipped unless JubeTestApplicationConnectionString is set. |

### ArchiveKeyReindexErrorCodesTests

`Jube.Test.Service.Query.ArchiveKeyReindex.ArchiveKeyReindexErrorCodesTests` — 3 tests. Category: Unit.

| Test                                                    | Kind | Verifies                                                          |
|---------------------------------------------------------|------|-------------------------------------------------------------------|
| `APostgresFailureIsReducedToItsSqlStateAndNeverItsText` | Fact | A Postgres failure is reduced to its SQLSTATE and never its text. |
| `ATimeoutAnywhereInTheChainIsReportedAsAQueryTimeout`   | Fact | A timeout anywhere in the chain is reported as a query timeout.   |
| `AnythingElseIsReportedAsUnknown`                       | Fact | Anything else is reported as unknown.                             |

### ArchiveKeyReindexQueryPlanTests

`Jube.Test.Volume.ArchiveKeyReindexQueryPlanTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                                                        | Kind | Verifies                                                                                                                                                                                                                                                             |
|-------------------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheBatchStatementReachesArchiveByPrimaryKeyRangeAndProbesArchiveKeyByTheUniqueIndexWithoutScanningItAsync` | Fact | The plan of the statement that writes the keys of one batch of the Archive Key history walk reads Archive through its primary key and arbitrates the upsert on the unique index of entry, processing type and key, with no sequential scan of Archive or ArchiveKey. |
| `TheBoundaryStatementWalksArchiveByPrimaryKeyRangeAsync`                                                    | Fact | The plan of the statement that finds where the next batch ends reads Archive through its primary key and does not scan it sequentially.                                                                                                                              |

### PreservationDifferTests

`Jube.Test.Preservation.PreservationDifferTests` — 21 tests. Category: Unit.

| Test                                                                         | Kind   | Verifies                                                                                |
|------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------|
| `TwoIdenticalPayloadsAreIdentical`                                           | Fact   | Two identical payloads are identical.                                                   |
| `AnEntityOnlyOnTheRightIsAdded`                                              | Fact   | An entity only on the right is added.                                                   |
| `AnEntityOnlyOnTheLeftIsRemoved`                                             | Fact   | An entity only on the left is removed.                                                  |
| `AChangedPropertyIsReportedWithItsBeforeAndAfter`                            | Fact   | A changed property is reported with its before and after.                               |
| `EntitiesAreMatchedByNameNotByPosition`                                      | Fact   | Entities are matched by name not by position.                                           |
| `IdentifiersAndAuditStampsNeverCountAsChanges`                               | Theory | Identifiers and audit stamps never count as changes.                                    |
| `AReferenceToAnotherEntityIsIgnoredButCounted`                               | Fact   | A reference to another entity is ignored but counted.                                   |
| `AnEnumerationIdThatIsNotAnEntityIsARealChange`                              | Fact   | An enumeration id that is not an entity is a real change.                               |
| `NestedEntitiesAreComparedAndTheirPathShowsTheirParent`                      | Fact   | Nested entities are compared and their path shows their parent.                         |
| `AnAddedEntityCountsEveryEntityNestedBeneathIt`                              | Fact   | An added entity counts every entity nested beneath it.                                  |
| `AnArrayWithoutAKeyIsComparedAsASetOfValues`                                 | Fact   | An array without a key is compared as a set of values.                                  |
| `DuplicateNamesFallBackToSetSemanticsInsteadOfPairingTheWrongOnes`           | Fact   | Duplicate names fall back to set semantics instead of pairing the wrong ones.           |
| `ALongValueIsShortenedWithItsLength`                                         | Fact   | A long value is shortened with its length.                                              |
| `ANestedObjectThatIsNotACollectionIsComparedPropertyByProperty`              | Fact   | A nested object that is not a collection is compared property by property.              |
| `TheEntryListIsCappedButTheCountsAreComplete`                                | Fact   | The entry list is capped but the counts are complete.                                   |
| `SectionsAreCountedSeparately`                                               | Fact   | Sections are counted separately.                                                        |
| `APropertyPresentOnOneSideOnlyIsAChange`                                     | Fact   | A property present on one side only is a change.                                        |
| `ThePayloadIsTakenFromAWrapperBody`                                          | Fact   | The payload is taken from a wrapper body.                                               |
| `ProcessRowsThatDifferOnlyInEnvironmentSpecificIdsAndDeploymentAreUnchanged` | Fact   | Process rows that differ only in environment specific ids and deployment are unchanged. |
| `AnEmptyCollectionAndAMissingOneAreTheSame`                                  | Fact   | An empty collection and a missing one are the same.                                     |
| `NullAndMissingValuesAreTheSame`                                             | Fact   | Null and missing values are the same.                                                   |

### PreservationSummariserTests

`Jube.Test.Preservation.PreservationSummariserTests` — 8 tests. Category: Unit.

| Test                                            | Kind | Verifies                                                       |
|-------------------------------------------------|------|----------------------------------------------------------------|
| `EverySectionIsAlwaysPresent`                   | Fact | Every section, including the graph section, is always present. |
| `ListsCountTheListsAndTheirValues`              | Fact | Lists count the lists and their values.                        |
| `DictionariesCountTheDictionariesAndTheirPairs` | Fact | Dictionaries count the dictionaries and their pairs.           |
| `ModelsDoNotCountWhatTheOtherSwitchesCarry`     | Fact | Models do not count what the other switches carry.             |
| `VisualisationsAndRolesCountTheirChildren`      | Fact | Visualisations and roles count their children.                 |
| `ExhaustiveCountsTheInstancesNestedUnderModels` | Fact | Exhaustive counts the instances nested under models.           |
| `EverySectionCarriesItsSizeInBytes`             | Fact | Every section carries its size in bytes.                       |
| `ApprovalsAreCountedButNotNested`               | Fact | Approvals are counted but not nested.                          |

### PreservationDiffServiceTests

`Jube.Test.Preservation.PreservationDiffServiceTests` — 20 tests. Category: Service. Collection: Database.

| Test                                                                                | Kind   | Verifies                                                                                      |
|-------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `ComparingTwoSnapshotsReportsTheModelAddedBetweenThemAsync`                         | Fact   | Comparing two snapshots reports the model added between them.                                 |
| `ComparingASnapshotWithTheLiveTenantIsIdenticalWhenNothingHasChangedAsync`          | Fact   | Comparing a snapshot with the live tenant is identical when nothing has changed.              |
| `ComparingAgainstTheLiveTenantReportsAModelRemovedSinceTheSnapshotAsync`            | Fact   | Comparing against the live tenant reports a model removed since the snapshot.                 |
| `ComparingReportsAChangedPropertyWithItsBeforeAndAfterAsync`                        | Fact   | Comparing reports a changed property with its before and after.                               |
| `EveryComparisonIsRecordedForAuditWithItsCountsAsync`                               | Fact   | Every comparison is recorded for audit with its counts.                                       |
| `AComparisonNeedsAtLeastOneSnapshotAsync`                                           | Fact   | A comparison needs at least one snapshot.                                                     |
| `ASnapshotCannotBeComparedWithItselfAsync`                                          | Fact   | A snapshot cannot be compared with itself.                                                    |
| `AnotherTenantsSnapshotCannotBeComparedAsync`                                       | Fact   | Another tenants snapshot cannot be compared.                                                  |
| `PreviewingAPackageWorksOutTheImpactWithoutChangingAnythingAsync`                   | Fact   | Previewing a package works out the impact without changing anything.                          |
| `APackageWithoutRolesWouldOrphanTheTenantsUsersAndSaysSoAsync`                      | Fact   | A package without roles would orphan the tenants users and says so.                           |
| `APackageWithTheTenantsRolesLeavesNoUserOrphanedAsync`                              | Fact   | A package with the tenants roles leaves no user orphaned.                                     |
| `APackageWhoseRolesBelongToAnotherTenantIsNotBlockedAndNamesTheUsersItOrphansAsync` | Fact   | A package whose roles belong to another tenant is not blocked and names the users it orphans. |
| `APackageWithoutAnApprovalHistoryIsWarnedAboutAsync`                                | Fact   | A package without an approval history is warned about.                                        |
| `APackageFromAnOlderFormatIsWarnedAboutAsync`                                       | Fact   | A package from an older format is warned about.                                               |
| `APreviewWithTheWrongPasswordIsRefusedAsAnInvalidFileAsync`                         | Fact   | A preview with the wrong password is refused as an invalid file.                              |
| `APreviewWithNoFileIsRefusedAsync`                                                  | Fact   | A preview with no file is refused.                                                            |
| `PreviewingASnapshotRestoreShowsWhatItWouldReplaceAsync`                            | Fact   | Previewing a snapshot restore shows what it would replace.                                    |
| `ImportingTakesASnapshotFirstSoTheImportCanBeUndoneAsync`                           | Fact   | Importing takes a snapshot first so the import can be undone.                                 |
| `TheSummaryCountsWhatAnExportWouldCarryAsync`                                       | Fact   | The summary counts what an export would carry.                                                |
| `ThePreviewOrphanCountEqualsWhatTheImportThenDoesAsync`                             | Theory | The users the preview names as orphaned are those the import then moves to the orphan role.   |

### CarryRuleNotificationsOntoResponseElevationRangesTests

`Jube.Test.Migrations.CarryRuleNotificationsOntoResponseElevationRangesTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                            | Kind | Verifies                                                                                                              |
|---------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------|
| `ARuleWhoseNotificationIsNotCarriedRecordsNoCarrySoItStillSendsItselfAsync`     | Fact | A rule whose notification is not carried records no carry so it still sends itself.                                   |
| `TheOnlyRuleWithANotificationAtALevelHasItCarriedOntoTheRangeOfThatLevelAsync`  | Fact | The only rule with a notification at a level has it carried onto the range of that level, and no other range changes. |
| `TwoRulesWithANotificationAtOneLevelCarryNeitherAsync`                          | Fact | Two rules with a notification at one level carry neither.                                                             |
| `ARuleThatDoesNotElevateTheResponseOrIsDeletedCarriesNothingAsync`              | Fact | A rule that does not elevate the response, has no level or is deleted carries nothing.                                |
| `ARangeThatAlreadyNotifiesIsLeftAsItIsAsync`                                    | Fact | A range that already notifies is left as it is.                                                                       |
| `ARuleWithoutADestinationIsNotCarriedAndRunningTwiceChangesNothingFurtherAsync` | Fact | A rule without a destination is not carried, and running the migration twice changes nothing further.                 |

### StoredTokenNameDataTests

`Jube.Test.Migrations.StoredTokenNameDataTests` — 14 tests. Category: Service. Collection: Database.

| Test                                                                                                  | Kind   | Verifies                                                                                                                                             |
|-------------------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AReferenceIsStoredAsTheTokenTheSharedFixtureGivesItAsync`                                            | Fact   | A stored reference is rewritten to the token the shared fixture of the Vue mirror gives it, which proves the rewrite agrees with `TokenName.Escape`. |
| `ANameIsStoredAsItsTokenAndATokenAlreadyHeldIsLeftAloneAsync`                                         | Fact   | A name is stored as its token and a name that already is a token is left alone.                                                                      |
| `TheActivationRuleNameOfAnOverrideIsStoredAsTheTokenOfTheRuleAsync`                                   | Theory | The activation rule name of an override is stored as the token of the rule.                                                                          |
| `TwoNamesWithTheSameTokenKeepTheFirstByIdAndTheLaterOnesGetADuplicateSuffixAsync`                     | Fact   | Two names with the same token keep the first by Id and the later ones get the escaped duplicate suffix.                                              |
| `ANameThatAlreadyIsTheTokenKeepsItAndTheRawNameBeforeItTakesTheSuffixAsync`                           | Fact   | A name that already is the token keeps it and the raw name takes the suffix, whatever the Ids.                                                       |
| `TheSameNameInAnotherModelOrOnASoftDeletedRowIsNotACollisionAsync`                                    | Fact   | The same token in another model or on a soft-deleted row is not a collision.                                                                         |
| `ASecondRunChangesNothingAsync`                                                                       | Fact   | A second run changes nothing.                                                                                                                        |
| `ANameWhoseTokenCollidesIgnoringCaseUnderAUniqueIndexIsSuffixedSoTheIndexHoldsAsync`                  | Fact   | A name whose token collides ignoring case under a unique index is suffixed, so the index holds.                                                      |
| `TheFieldsThatNameAnotherNameAreStoredAsTokensAndRuleCodeIsNotTouchedAsync`                           | Fact   | The fields that name another name are stored as tokens and rule code, the builder script and a gateway rule name are not touched.                    |
| `TheSeededGatewayRuleOfTheExampleModelIsRenamedAndNoOtherModelIsTouchedAsync`                         | Fact   | The seeded gateway rule of the example model is renamed and a rule of the same name in another model is not.                                         |
| `TheDatabaseMigrationThatStoresTheNamesRunsBeforeTheSeedLooksTheGatewayRuleUp`                        | Fact   | The database migration calls the rewrite and runs before the seed migration.                                                                         |
| `TheSeedsAndTheMigrationAgreeOnTheGatewayRuleName`                                                    | Fact   | The seeds and the rewrite agree on the gateway rule name, which is a token.                                                                          |
| `NoInlineScriptAttachedToAModelOfTheSeededDatabaseHasAPropertyWhoseArchiveKeyWouldChangeAsync`        | Fact   | No seeded inline script has a public property whose archive key would change under `TokenName.Escape`.                                               |
| `TheReportCountsThePropertiesOfAnAttachedInlineScriptWhoseArchiveKeyWouldChangeAndWritesNothingAsync` | Fact   | The report-only check counts the properties of an attached inline script that `KeyOf` would rename, names none of them and rewrites nothing.         |

### ResponseElevationRangeSeedApprovalTests

`Jube.Test.Migrations.ResponseElevationRangeSeedApprovalTests` — 1 test.
Category: Service. Collection: Database.

| Test                                                                                   | Kind | Verifies                                                                                       |
|----------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `EveryRangeTheMigrationSeededHasApprovalsFromEnoughDifferentApproversToBeInForceAsync` | Fact | Every range the migration seeded has approvals from enough different approvers to be in force. |

### SplitReprocessingPermissionMigrationTests

`Jube.Test.Migrations.SplitReprocessingPermissionMigrationTests` — 8 tests.
Category: Service. Collection: Database.

| Test                                                                                       | Kind | Verifies                                                                                             |
|--------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `ARoleHoldingTheOriginalPermissionGainsBothNewOnesAndNothingElseAndKeepsItsAbilitiesAsync` | Fact | A role holding the original permission gains both new ones and nothing else and keeps its abilities. |
| `ARoleWithoutTheOriginalPermissionGainsNothingAsync`                                       | Fact | A role without the original permission gains nothing.                                                |
| `ADeletedGrantOfTheOriginalPermissionIsNotCarriedForwardAsync`                             | Fact | A deleted grant of the original permission is not carried forward.                                   |
| `AnInactiveGrantStaysInactiveSoNothingIsWidenedAsync`                                      | Fact | An inactive grant stays inactive so nothing is widened.                                              |
| `RunningTheBackfillTwiceOrOverAnExistingGrantNeverDuplicatesAsync`                         | Fact | Running the backfill twice or over an existing grant never duplicates.                               |
| `EveryTenantsRolesAreBackfilledAndKeepTheirOwnTenantAsync`                                 | Fact | Every tenants roles are backfilled and keep their own tenant.                                        |
| `TheAdministratorRoleHoldsAllThreeAfterwardsAsync`                                         | Fact | The administrator role holds all three afterwards.                                                   |
| `TheCatalogueNamesTheThreePermissionsDistinctlyAsync`                                      | Fact | The catalogue names the three permissions distinctly.                                                |

### CaseTakeOverMigrationTests

`Jube.Test.Migrations.CaseTakeOverMigrationTests` — 3 tests.
Category: Service. Collection: Database.

| Test                                                                                 | Kind | Verifies                                                                                                          |
|--------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------|
| `AnAdministratorRoleWithoutPermission18IsGrantedItOnceAndARepeatChangesNothingAsync` | Fact | An Administrator role lacking permission 18 gains one active grant, and running the migration again adds nothing. |
| `AnExistingActiveGrantIsLeftAloneAndADeletedGrantIsNeverRevivedOrDuplicatedAsync`    | Fact | An active grant is left alone, and a deleted grant is neither revived nor given a second row.                     |
| `ADeletedAdministratorRoleAndAnyOtherRoleAreNotGrantedAnythingAsync`                 | Fact | A deleted Administrator role and a role of any other name gain nothing.                                           |

### BackfillEntityApprovalForForceOverridesTests

`Jube.Test.Migrations.BackfillEntityApprovalForForceOverridesTests` — 5 tests.
Category: Service. Collection: Database.

| Test                                                                          | Kind | Verifies                                                                            |
|-------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `ASuppressOverrideWithoutAnApprovalDoesNotActUntilTheBackfillStampsItAsync`   | Fact | ASuppress override without an approval does not act until the backfill stamps it.   |
| `EveryLiveOverrideStaysLiveAfterTheBackfillAsync`                             | Fact | Every live override stays live after the backfill.                                  |
| `ExistingApprovalsWithoutARecordedRequirementTakeTheConfiguredOneAsync`       | Fact | Existing approvals without arecorded requirement take the configured one.           |
| `OverridesWithoutAGuidEachGetTheirOwnApprovalAsync`                           | Fact | Overrides without a guid each get their own approval.                               |
| `TheBackfillStampsOneRecordedApprovalOnEveryLiveOverrideAndIsRepeatableAsync` | Fact | The backfill stamps one recorded approval on every live override and is repeatable. |

### SeedGuidTests

`Jube.Test.DataSeeding.SeedGuidTests` — 4 tests. Category: Unit.

| Test                                                | Kind | Verifies                                                     |
|-----------------------------------------------------|------|--------------------------------------------------------------|
| `TheSameTableAndKeyAlwaysGiveTheSameGuid`           | Fact | The same table and key always give the same guid.            |
| `ADifferentTableOrKeyGivesADifferentGuid`           | Fact | A different table or key gives a different guid.             |
| `TheGuidIsTheMd5OfTheSeedPrefixedTableAndKey`       | Fact | The guid is the MD5 of the seed prefixed table and key.      |
| `EmptyAndUnicodeInputsStillGiveAStableNonEmptyGuid` | Fact | Empty and unicode inputs still give a stable non empty guid. |

### BoundedJsonPathTests

`Jube.Test.DataHelpers.BoundedJsonPathTests` — 3 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                                     |
|---------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `APlainPathStillSelectsTheValue`                                                | Fact | A plain path still selects the value.                                                        |
| `ACatastrophicRegexFilterIsCutShortAndSelectsNothingInsteadOfHangingOrThrowing` | Fact | A catastrophic regex filter is cut short and selects nothing instead of hanging or throwing. |
| `ANullDocumentSelectsNothing`                                                   | Fact | A null document selects nothing.                                                             |

### InlineScriptPropertyCaseKeyTests

`Jube.Test.DataHelpers.InlineScriptPropertyCaseKeyTests` — 5 tests. Category: Unit.

| Test                                                         | Kind | Verifies                                                              |
|--------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `APropertyDecoratedWithReportTableIsRecognisedInCSharp`      | Fact | A property decorated with report table is recognised in c sharp.      |
| `APropertyDecoratedWithReportTableIsRecognisedInVisualBasic` | Fact | A property decorated with report table is recognised in visual basic. |
| `TheGuidOfAPropertyIsTheSameEveryTime`                       | Fact | The guid of a property is the same every time.                        |
| `TwoPropertiesOfOneRegistrationHaveDifferentGuids`           | Fact | Two properties of one registration have different guids.              |
| `TheSamePropertyOfTwoRegistrationsHasDifferentGuids`         | Fact | The same property of two registrations has different guids.           |

### SqlSchemaCheckerDifferentialTests

`Jube.Test.Reporting.Check.SqlSchemaCheckerDifferentialTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                         | Kind | Verifies                                                                                   |
|------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `TheCorpusHasAtLeastOneHundredAndFiftyStatements`                            | Fact | The corpus has at least one hundred and fifty statements.                                  |
| `EveryGoodStatementPassesTheCheckerAndTheDatabaseAcceptsItAsync`             | Fact | Every good statement passes the checker and the database accepts it.                       |
| `EveryBadStatementIsRejectedByTheCheckerBeforeTheDatabaseAsync`              | Fact | Every bad statement is rejected by the checker before the database.                        |
| `ATableThatExistsButIsNotAllowedIsRefusedAsUnknownWithoutNamingItAsExisting` | Fact | Atable that exists but is not allowed is refused as unknown without naming it as existing. |
| `ASuggestionOnlyNamesATablePermittedToTheCaller`                             | Fact | Asuggestion only names atable permitted to the caller.                                     |

### SqlSchemaCheckerUnitTests

`Jube.Test.Reporting.Check.SqlSchemaCheckerUnitTests` — 10 tests. Category: Unit.

| Test                                                              | Kind | Verifies                                                                    |
|-------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `AnUnknownColumnReportsItsLineAndColumn`                          | Fact | An unknown column reports its line and column.                              |
| `APositionIsCorrectAfterNamedParametersAreSubstituted`            | Fact | Aposition is correct after named parameters are substituted.                |
| `APositionIsCorrectAfterMultiByteCharacters`                      | Fact | Aposition is correct after multi byte characters.                           |
| `AnUnsuppliedNamedParameterIsReportedWithItsName`                 | Fact | An unsupplied named parameter is reported with its name.                    |
| `ASuppliedNamedParameterOfTheWrongTypeIsReportedAgainstTheColumn` | Fact | Asupplied named parameter of the wrong type is reported against the column. |
| `ASuppliedNamedParameterOfTheRightTypeIsAccepted`                 | Fact | Asupplied named parameter of the right type is accepted.                    |
| `ASnapshotThatCouldNotBeLoadedLeavesTheStatementToTheLaterGates`  | Fact | Asnapshot that could not be loaded leaves the statement to the later gates. |
| `ANonSelectStatementIsLeftToTheSelectOnlyGate`                    | Fact | Anon select statement is left to the select only gate.                      |
| `EveryFindingCodeIsExercisedByTheCorpusOrAnExplicitTest`          | Fact | Every finding code is exercised by the corpus or an explicit test.          |
| `EveryMessageHasItsOwnPlaceholdersInOrder`                        | Fact | Every message has its own placeholders in order.                            |

### SqlCheckLocalisationTests

`Jube.Test.Reporting.Check.SqlCheckLocalisationTests` — 3 tests. Category: Unit.

| Test                                                    | Kind   | Verifies                                                        |
|---------------------------------------------------------|--------|-----------------------------------------------------------------|
| `EveryCodeIsTranslatedWithTheSamePlaceholders`          | Theory | Every code is translated with the same placeholders.            |
| `TheRendererUsesTheTranslationForTheCurrentCulture`     | Theory | The renderer uses the translation for the current culture.      |
| `TheRendererFallsBackToEnglishForAnUntranslatedCulture` | Fact   | The renderer falls back to english for an untranslated culture. |

### ExhaustiveFilterSqlSchemaCheckTests

`Jube.Test.Reporting.Check.ExhaustiveFilterSqlSchemaCheckTests` — 3 tests. Category: Unit.

| Test                                                              | Kind | Verifies                                                              |
|-------------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `AFilterOverAColumnThatDoesNotExistIsRefusedAtSaveTimeAsync`      | Fact | Afilter over acolumn that does not exist is refused at save time.     |
| `AFilterOverTheArchiveColumnsIsAcceptedAsync`                     | Fact | Afilter over the archive columns is accepted.                         |
| `AFilterAlreadyRefusedByTheStructuralRulesIsNotCheckedAgainAsync` | Fact | Afilter already refused by the structural rules is not checked again. |

### UserNotificationRepositoryTests

`Jube.Test.Repository.UserNotificationRepositoryTests` — 6 tests. Category: Service.

| Test                                                                       | Kind | Verifies                                                                                |
|----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `InsertIfNewIsIdempotentOnTheDedupeKeyForOneRecipientAsync`                | Fact | Insert if new is idempotent on the dedupe key for one recipient.                        |
| `AResolvedNotificationFreesItsDedupeKeyAsync`                              | Fact | A resolved notification frees its dedupe key.                                           |
| `ListActiveReturnsOnlyTheCallersRowsInTheirTenantNewestFirstAsync`         | Fact | List active returns only the caller rows in their tenant, newest first.                 |
| `MarkReadOnlyAffectsTheCallersOwnRowAsync`                                 | Fact | Mark read only affects the caller own row, not another user or tenant.                  |
| `MarkAllReadMarksOnlyTheCallersUnreadRowsAsync`                            | Fact | Mark all read marks only the caller unread rows.                                        |
| `VisibleIdsAreLimitedToCasesTheUserHoldsTheWorkflowAndStatusRolesForAsync` | Fact | Visible case ids are limited to cases the user holds the workflow and status roles for. |

### ArchiveKeyForeignKeyIndexTests

`Jube.Test.Migrations.ArchiveKeyForeignKeyIndexTests` — 1 test. Category: Service.

| Test                                                                                           | Kind | Verifies                                                                                                   |
|------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------|
| `TheArchiveForeignKeyHasAPlainIndexLeadingWithTheGuidBecausePartialIndexesCannotAnswerItAsync` | Fact | The Archive foreign key has a plain index leading with the Guid, because partial indexes cannot answer it. |

### ExampleModelDefinitionTests

`Jube.Test.Migrations.ExampleModelDefinitionTests` — 3 tests. Category: Unit and SeedState.

These tests guard the restated definition of the example model that the seeds use to recreate it when it is missing and
to build the demonstration copy: it must hold the same entries as the baseline migrations created, one each.

| Test                                                                                       | Kind | Verifies                                                                                                                                                                                                                                                                                                                                                          |
|--------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheDefinitionHoldsOneHundredAndSixtyFourEntriesWithNoDuplicate`                           | Fact | The restated definition holds one hundred and sixty four entries with no duplicate.                                                                                                                                                                                                                                                                               |
| `TheSeededCaseWorkflowFilterTheDocumentationDemonstratesStoresTheColumnsTheCasesListDraws` | Fact | The seeded Cases Workflow Filter OpenCasesNotLockedByCreatedDate stores the six payload columns and Created Date, in that order and ending with Created Date descending, after leaving out the case key, its value, the status and the lock that the Cases list already shows, so that a fresh installation draws the filter columns the documentation describes. |
| `TheRestatedDefinitionRecreatesTheBaselineAsync`                                           | Fact | Recreating the example model from the restated definition on a database restored from master gives the content the baseline migrations created.                                                                                                                                                                                                                   |

### SeedStateTests

`Jube.Test.Migrations.SeedStateTests` — 3 tests. Category: SeedState.

Each test builds a database of its own from the committed dump of master's schema and baseline, applies the fixture for
one starting state, runs this tree's migrations, and checks the two generic assertions: nothing a person changed is
altered, and every seed is applied with its approvals. The databases are dropped when the test ends and need a Postgres
user that may create databases.

| Test                                                                    | Kind   | Verifies                                                                                                                                                                                                                                                  |
|-------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryStateEndsWithTheSeedsAppliedAndNothingAPersonChangedAlteredAsync` | Theory | Each of the nine starting states (intact, model edited, renamed, logically deleted, physically gone, ids shifted, tenant 1 unusable, already seeded, seeded by hand) ends with every seed applied to the expected target and no pre-existing row changed. |
| `ARenamedExampleModelReceivesNoWorkflowOrStatusFromTheSeedsAsync`       | Fact   | On a database whose example model was renamed, no workflow or status is created under the customer's model; the demonstration copy receives its own.                                                                                                      |
| `ARowAPersonSeededByHandIsNeverDuplicatedBySeedingAsync`                | Fact   | A row a person inserted by hand under a seeded name is left as it is and the seed adds no second row of that name.                                                                                                                                        |

### ContentSecurityPolicyMigrationTests

`Jube.Test.Migrations.ContentSecurityPolicyMigrationTests` — 6 tests. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                                                           |
|------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------|
| `TheStatementIsValidSqlWhoseLiteralsAreTheHeaderAndBothPoliciesIntact` | Fact | The statement is valid sql whose literals are the header and both policies intact.                                 |
| `TheStatementOnlyReplacesTheStockPolicyAndNeverOneAPersonEdited`       | Fact | The statement only replaces the stock policy and never one a person edited.                                        |
| `ThePolicyAllowsScriptFromTheOriginOnlyWithNeitherInlineScriptNorEval` | Fact | The policy allows script from the origin only, with neither inline script nor eval, and names no remote host.      |
| `ThePolicyAllowsStyleFromTheOriginOnlyWithNoInlineStyle`               | Fact | The policy allows style from the origin only, with no inline style, hash, nonce or element and attribute override. |
| `TheBuiltClientShellCarriesNoInlineScript`                             | Fact | The built client shell carries no inline script.                                                                   |
| `TheBuiltClientShellCarriesNoInlineStyle`                              | Fact | The built client shell carries no style element and no style attribute.                                            |

### ArchiveKeyKindDescriptorTests

`Jube.Test.ArchiveKeyLookup.ArchiveKeyKindDescriptorTests` — 6 tests. Category: Unit.

| Test                                                                                         | Kind   | Verifies                                                                                                     |
|----------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------|
| `EveryKindThatWritesKeysHasOneDescriptorAndTheEntryKeyHasNone`                               | Fact   | Every source kind that writes keys has one descriptor and the entry key has none.                            |
| `TheProcessingTypeIsWhatTheEngineWriteSiteWrites`                                            | Theory | The processing type is what the engine write site writes.                                                    |
| `TheJsonPathAndExtractionFollowTheArchivedJson`                                              | Theory | The JSON path and extraction follow the archived JSON.                                                       |
| `AFieldNameThatIsNotATokenIsKeyedAsItsTokenInTheMiddleOfAHttpAdaptationPath`                 | Fact   | A field name that is not a token is keyed as its token in the middle of an HTTP Adaptation path.             |
| `TheValueColumnIsFixedForNonPayloadKindsAndFollowsTheDataTypeForPayloadKinds`                | Fact   | The value column is fixed for non payload kinds and follows the data type for payload kinds.                 |
| `AnHttpAdaptationAndAnActivationRuleFieldResolveFromAnArchivedPayloadThroughTheCasePagePath` | Fact   | An HTTP adaptation and an activation rule field resolve from an archived payload through the Case page path. |

### IntervalDurationTests

`Jube.Test.DataHelpers.IntervalDurationTests` — 6 tests. Category: Unit.

| Test                                                       | Kind   | Verifies                                                                     |
|------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `EveryLetterConvertsToMinutes`                             | Theory | Every interval letter converts to minutes, and an unknown one gives nothing. |
| `AnAmountThatIsNotWholeInTheUnitOrDoesNotFitIsNull`        | Fact   | An amount that is not whole in the unit, or does not fit, gives nothing.     |
| `StoredMinutesBecomeTheLargestExactUnitAndComeBackTheSame` | Theory | Stored minutes become the largest exact unit and convert back unchanged.     |
| `StoredHoursAndDaysKeepTheirMeaning`                       | Fact   | Stored hours and days keep their meaning as a pair.                          |
| `NothingStoredGivesNoPair`                                 | Fact   | Nothing stored gives no pair.                                                |
| `OnlyTheOfferedLettersAreAllowed`                          | Fact   | Only the offered letters are allowed.                                        |

## Application schema

### ApplicationSchemaResolverTests

`Jube.Test.DataSchema.ApplicationSchemaResolverTests` — 3 tests. Category: Unit.

| Test                                                          | Kind   | Verifies                                                                                                          |
|---------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------|
| `TheSchemaIsResolvedFromTheDatabaseAndTheConnection`          | Theory | The schema is the one that holds `VersionInfo`, and for an empty database the first configured entry or `public`. |
| `AStateThatWouldMigrateTheWrongSchemaIsRefused`               | Theory | A current schema other than the one holding `VersionInfo`, and `VersionInfo` in two schemas, are refused.         |
| `AnotherSettingThatResolvesToADifferentSchemaIsRefusedByName` | Fact   | A connection string that resolves to another schema is refused, naming the setting.                               |

### ApplicationSchemaConventionSetTests

`Jube.Test.Migrations.ApplicationSchemaConventionSetTests` — 1 theory. Category: Unit.

| Test                                                                    | Kind   | Verifies                                                                                              |
|-------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------|
| `TheConventionSetCarriesTheSchemaIntoEveryExpressionAndTheVersionTable` | Theory | The convention set places every migration expression and the version table in the application schema. |

### MigrationSchemaNeutralityTests

`Jube.Test.Convention.MigrationSchemaNeutralityTests` — 2 tests. Category: Unit.

| Test                                               | Kind | Verifies                                |
|----------------------------------------------------|------|-----------------------------------------|
| `NoRawMigrationStatementNamesTheApplicationSchema` | Fact | No raw migration SQL names `public`.    |
| `EveryExtensionIsCreatedInThePublicSchema`         | Fact | Every extension is created in `public`. |

## Preservation operation job

### PreservationOperationJobTests

`Jube.Test.Preservation.PreservationOperationJobTests` — 10 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind | Verifies                                                                                         |
|--------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `AnUploadedPackageIsPreviewedAndImportedByTheJobAndThenEmptiedAsync`                 | Fact | An uploaded package is previewed and imported by the job and then emptied.                       |
| `AWrongPasswordRejectsTheOperationClearsTheKeyAndKeepsThePackageAsync`               | Fact | A wrong password rejects the operation clears the key and keeps the package.                     |
| `AUserWhoLostThePermissionBeforeTheJobRanChangesNothingAsync`                        | Fact | A user who lost the permission before the job ran changes nothing.                               |
| `ACancelledPendingOperationIsNeverRunAndCannotBeCancelledTwiceAsync`                 | Fact | A cancelled pending operation is never run and cannot be cancelled twice.                        |
| `TwoNodesClaimingAtOnceRunAnOperationOnceAsync`                                      | Fact | Two nodes claiming at once run an operation once.                                                |
| `ARunningOperationWithNoHeartbeatIsFailedAndNotRunAgainAsync`                        | Fact | A running operation with no heartbeat is failed and not run again.                               |
| `AnExportRunByTheJobIsDownloadedInPiecesAndImportsElsewhereAsync`                    | Fact | An export run by the job is downloaded in pieces and imports elsewhere.                          |
| `PiecesOutOfOrderOfTheWrongSizeOrWithAnotherHashAreRefusedAndARepeatIsAcceptedAsync` | Fact | Pieces out of order of the wrong size or with another hash are refused and a repeat is accepted. |
| `PackagesHeldAndOperationsQueuedAreLimitedPerTenantAsync`                            | Fact | Packages held and operations queued are limited per tenant.                                      |
| `AnExpiredPackageIsEmptiedByTheSweepUnlessAQueuedOperationNeedsItAsync`              | Fact | An expired package is emptied by the sweep unless a queued operation needs it.                   |

### RespHashFieldMoverTests

`Jube.Test.Migrations.RespHashFieldMoverTests` — 10 tests. Category: Service.

| Test                                                              | Kind   | Verifies                                                                 |
|-------------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `EveryFieldBecomesAStringWithTheSameBytesAndTheHashIsGoneAsync`   | Theory | Every field becomes a string with the same bytes and the hash is gone.   |
| `AMoveInterruptedAtAnyStepLosesNothingAndARerunEndsTheSameAsync`  | Theory | A move interrupted at any step loses nothing and a rerun ends the same.  |
| `AStringThatIsNotConfirmedWrittenKeepsItsWholePageInTheHashAsync` | Theory | A string that is not confirmed written keeps its whole page in the hash. |
| `ADeleteThatFailsStopsTheMoveWithNothingLostAsync`                | Theory | A delete that fails stops the move with nothing lost.                    |
| `ASetOrADeleteTheServerRefusesLosesNothingAsync`                  | Fact   | A set or a delete the server refuses loses nothing.                      |
| `AConnectionDroppedMidMoveLosesNothingAndARerunEndsTheSameAsync`  | Theory | A connection dropped mid move loses nothing and a rerun ends the same.   |
| `NoPageIsEverLargerThanTheStatedSizeAsync`                        | Fact   | No page is ever larger than the stated size.                             |
| `RepeatedFieldsAndEmptyScansDoNotEndOrDisturbTheMoveAsync`        | Fact   | Repeated fields and empty scans do not end or disturb the move.          |
| `FieldNamesThatReadAsTheSameNumberAreStillDifferentFieldsAsync`   | Fact   | Field names that read as the same number are still different fields.     |
| `ScansThatStayEmptyWhileTheHashHoldsFieldsFailTheMoveAsync`       | Fact   | Scans that stay empty while the hash holds fields fail the move.         |

### MoveHashFieldsToTopLevelKeysTests

`Jube.Test.Migrations.MoveHashFieldsToTopLevelKeysTests` — 11 tests. Category: Service. Collection: PlatformHoldGate.

| Test                                                                                  | Kind | Verifies                                                                                       |
|---------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `OneHoldCoversThePayloadsAndTheIdempotencyRecordsAndIsReleasedWhenBothHaveMovedAsync` | Fact | One hold covers the payloads and the idempotency records and is released when both have moved. |
| `AHoldLeftByAnEarlierRunOfTheMoveIsReleasedWhenNothingIsLeftToMoveAsync`              | Fact | A hold left by an earlier run of the move is released when nothing is left to move.            |
| `EveryPayloadHashOfEveryTenantIsMovedAndAHashOfAnUnknownModelIsLeftAsync`             | Fact | Every payload hash of every tenant is moved and a hash of an unknown model is left.            |
| `EveryIdempotencyHashOfEveryTenantIsMovedAndAHashOfAnUnknownModelIsLeftAsync`         | Fact | Every idempotency hash of every tenant is moved and a hash of an unknown model is left.        |
| `AMovePartlyDoneByAnEarlierRunIsFinishedToTheSameEndAsync`                            | Fact | A move partly done by an earlier run is finished to the same end.                              |
| `WithTheOffloadOnNothingChangesAsync`                                                 | Fact | With the offload on nothing changes.                                                           |
| `WithNoRespConnectionTheMigrationDoesNothing`                                         | Fact | With no resp connection the migration does nothing.                                            |
| `AFailedPayloadMoveIsNotRecordedAsAppliedAndTheNextRunFinishesAsync`                  | Fact | A failed payload move is not recorded as applied and the next run finishes.                    |
| `AFailedIdempotencyMoveIsNotRecordedAsAppliedAndTheNextRunFinishesAsync`              | Fact | A failed idempotency move is not recorded as applied and the next run finishes.                |
| `PayloadsCachedBeforeTheMoveAreFetchedAndPrunedAfterItAsync`                          | Fact | Payloads cached before the move are fetched and pruned after it.                               |
| `ARequestClaimedBeforeTheMoveIsRefusedAsARepeatAfterItAsync`                          | Fact | A request claimed before the move is refused as a repeat after it.                             |

### CaseWorkflowXPathSourceMigrationTests

`Jube.Test.Migrations.CaseWorkflowXPathSourceMigrationTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                           | Kind | Verifies                                                                                                                                                                                 |
|----------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryCatalogueFieldPathNamesTheSameSourceAsTheCatalogueAsync` | Fact | Every field path offered by the case field catalogue resolves to the same source kind, Guid and member as the catalogue, covering every source kind.                                     |
| `LegacyRowsAreNamedAndUnmatchedRowsDeactivatedAsync`           | Fact | Legacy case workflow XPath rows are given their source; unmatched rows are deactivated only when asked; composed, already named and deleted rows are left; a second run changes nothing. |

### LegacyXPathSegmentsTests

`Jube.Test.Migrations.LegacyXPathSegmentsTests` — 2 tests. Category: Unit.

| Test                             | Kind   | Verifies                                                                                |
|----------------------------------|--------|-----------------------------------------------------------------------------------------|
| `EveryFormSplitsIntoItsSegments` | Theory | Dotted, bracketed, quoted, filtered and indexed legacy paths split into their segments. |
| `AMalformedPathHasNoSegments`    | Theory | An empty or malformed path yields no segments.                                          |

### MigrationPlatformHoldTests

`Jube.Test.Migrations.MigrationPlatformHoldTests` — 7 tests. Category: Service. Collection: PlatformHoldGate.

| Test                                                                | Kind | Verifies                                                                  |
|---------------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `AGoodRunEngagesTheHoldAndReleasesItAsync`                          | Fact | A good run engages the hold and releases it.                              |
| `NothingToMoveLeavesTheHoldAloneAsync`                              | Fact | Nothing to move leaves the hold alone.                                    |
| `AHoldEngagedBySomeoneElseIsUsedAndNeverReleasedAsync`              | Fact | A hold engaged by someone else is used and never released.                |
| `AFailureOrAFailedVerificationLeavesItHeldAndARerunReleasesAsync`   | Fact | A failure or a failed verification leaves it held and a rerun releases.   |
| `ADrainThatFinishesEarlyIsNotWaitedOutAsync`                        | Fact | A drain that finishes early is not waited out.                            |
| `ANodeThatNeverDrainsIsReportedAndTheMigrationCarriesOnAsync`       | Fact | A node that never drains is reported and the migration carries on.        |
| `AFailureSaysNotToReleaseTheHoldUntilTheMigrationHasCompletedAsync` | Fact | A failure says not to release the hold until the migration has completed. |

### FraudRiskArchiveSeedTests

`Jube.Test.Migrations.FraudRiskArchiveSeedTests` — 2 tests. Category: Service. Collection: Database.

The seeded Archive carries the fraud risk file and a learnable class.

| Test                                                                          | Kind   | Verifies                                                                              |
|-------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------|
| `TheSeedCarriesEveryRowOfTheFraudRiskFile`                                    | Fact   | The seed carries every row of the fraud risk file.                                    |
| `TheSeededArchiveTrainsLikeTheFraudRiskFileWithoutOneColumnGivingItAwayAsync` | Fact   | The seeded archive trains like the fraud risk file without one column giving it away. |
