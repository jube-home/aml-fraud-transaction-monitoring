---
layout: default
title: Regression of features, services and endpoints
nav_order: 45
parent: Testing
grand_parent: Developers
---

# Regression of features, services and endpoints

Tests that pin the behaviour of the model services, version history, case writes, visualisation datasources, the
Exhaustive helpers, the training validators and the small libraries against the established behaviour.

## Cases

### CaseDiaryExpiryTests

`Jube.Test.Audit.Features.Cases.CaseDiaryExpiryTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                                          | Kind   | Verifies                                                                                                  |
|-----------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------|
| `AnExpiredDiaryMovesTheCaseFromItsSuspendedStateToTheMastersTargetAndRemembersTheOldOneAsync` | Theory | An expired diary moves the case from its suspended state to the masters target and remembers the old one. |
| `TheExpiredListIsTenantGatedAndNeverIncludesOpenOrClosedCasesAsync`                           | Fact   | The expired list is tenant gated and never includes open or closed cases.                                 |

### CaseRepositoryLockTests

`Jube.Test.Audit.Features.Cases.CaseRepositoryLockTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                          | Kind | Verifies                                                                                |
|-------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `ACaseThatHasNeverBeenLockedCanBeClaimedOnceBecauseNullIsComparedAsNullAsync` | Fact | A case that has never been locked can be claimed once because null is compared as null. |

### CaseRepositoryMasterWritesTests

`Jube.Test.Audit.Features.Cases.CaseRepositoryMasterWritesTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                        | Kind | Verifies                                                                                            |
|---------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `AnArchiveJsonUpdateRewritesEveryCaseSharingTheEntryGuidAndTouchesNoOtherAsync`             | Fact | An archive json update rewrites every case sharing the entry guid and touches no other.             |
| `AnArchiveJsonUpdateCarriesNoTenantPredicateSoAnotherTenantsRepositoryRewritesTheRowsAsync` | Fact | An archive json update carries no tenant predicate so another tenants repository rewrites the rows. |
| `LockToUserOverwritesAnyExistingHolderAndAnyTenantsCaseAndIgnoresAnUnknownIdAsync`          | Fact | Lock to user overwrites any existing holder and any tenants case and ignores an unknown id.         |

### CaseServiceLevelSweepRecoveryTests

`Jube.Test.Audit.Features.Cases.CaseServiceLevelSweepRecoveryTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                                | Kind | Verifies                                                                                                       |
|-----------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `ADeathWhileRecordingTheBreachWritesNothingAndTheRerunRecordsAndNotifiesOnceAsync`                  | Fact | A death while recording the breach writes nothing and the rerun records and notifies once.                     |
| `ADeathWhileNotifyingTheHolderStillNotifiesOnTheRerunAsync`                                         | Fact | A death while notifying the holder still notifies on the rerun.                                                |
| `TwoConcurrentSweepsRecordEachBreachOnceAndNotifyEachRecipientOnceAndALaterSweepWritesNothingAsync` | Fact | Two concurrent sweeps record each breach once and notify each recipient once and a later sweep writes nothing. |

### CaseUpdateEventMatrixTests

`Jube.Test.Audit.Features.Cases.CaseUpdateEventMatrixTests` — 7 tests. Category: Service. Collection: Database.

| Test                                                                                             | Kind   | Verifies                                                                                                     |
|--------------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------|
| `ClosingAnOpenCaseStoresTheCloserTheTrimmedNoteAndOneTypeFiveEventAsync`                         | Fact   | Closing an open case stores the closer the trimmed note and one type five event.                             |
| `MovingBetweenTheSuspendedStatesWritesTheSuspendEventAndNeverTheCloseEventAsync`                 | Theory | Moving between the suspended states writes the suspend event and never the close event.                      |
| `ReopeningAClosedCaseClearsTheReasonWritesNoEventAndEntersAReopenedTransitionAsync`              | Fact   | Reopening a closed case clears the reason writes no event and enters a reopened transition.                  |
| `TurningTheDiaryOnWritesOneDiaryOnEventAndEachNewDateOneDateEventAsync`                          | Fact   | Turning the diary on writes one diary on event and each new date one date event.                             |
| `MovingToAnotherStatusWritesOneStatusEventCarryingBothGuidsAndNoDispatchAsync`                   | Fact   | Moving to another status writes one status event carrying both guids and no dispatch.                        |
| `EditingTheRatingOfAClosedCaseIsAcceptedAndLeavesTheCloseRecordAloneAsync`                       | Fact   | Editing the rating of a closed case is accepted and leaves the close record alone.                           |
| `OneUpdateChangingEveryAttributeWritesOneEventOfEachTypeInMastersOrderAndARepeatWritesNoneAsync` | Fact   | One update changing every attribute writes one event of each type in masters order and a repeat writes none. |

### CaseUpdateLockTests

`Jube.Test.Audit.Features.Cases.CaseUpdateLockTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                     |
|-----------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `AnotherAnalystCannotEditACaseHeldByAnAnalystAndNothingIsWrittenAsync`            | Fact | Another analyst cannot edit a case held by an analyst and nothing is written.                |
| `AnAnalystCanReleaseTheirLockAndThenAnotherAnalystClaimsItWithTheLockEventsAsync` | Fact | An analyst can release their lock and then another analyst claims it with the lock events.   |
| `TwoAnalystsClaimingTheSameFreeCaseTogetherLeaveExactlyOneWinnerAsync`            | Fact | Two analysts claiming the same free case together leave exactly one winner.                  |
| `HandingTheLockToAUserWhoDoesNotExistIsRefusedAndTheLockStaysWithTheHolderAsync`  | Fact | Handing the lock to a user who does not exist is refused and the lock stays with the holder. |

### GuardedHttpEndpointLoggingTests

`Jube.Test.Audit.Features.Cases.GuardedHttpEndpointLoggingTests` — 2 tests. Category: Unit.

| Test                                                     | Kind | Verifies                                                      |
|----------------------------------------------------------|------|---------------------------------------------------------------|
| `AFailedGetNeverLogsTheQueryStringSecretAtAnyLevelAsync` | Fact | A failed get never logs the query string secret at any level. |
| `AFailedPostNeverLogsThePayloadAndReportsTheStatusAsync` | Fact | A failed post never logs the payload and reports the status.  |

### LastArchiveByCaseKeyQueryTests

`Jube.Test.Audit.Features.Cases.LastArchiveByCaseKeyQueryTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                             | Kind | Verifies                                                                                    |
|----------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `TheNewestArchiveRowForTheCaseKeyIsReturnedWithItsEntryGuidAsync`                | Fact | The newest archive row for the case key is returned with its entry guid.                    |
| `TheLookupIsScopedToTheModelTheKeyNameAndTheKeyValueAsync`                       | Fact | The lookup is scoped to the model the key name and the key value.                           |
| `WhenALaterWrittenRowCarriesAnEarlierCreatedDateTheLaterDateWinsAsOnMasterAsync` | Fact | When a later written row carries an earlier created date the later date wins, as on master. |

## Exhaustive

### CategoricalExpansionTests

`Jube.Test.Audit.Features.Exhaustive.CategoricalExpansionTests` — 6 tests. Category: Unit.

| Test                                                                       | Kind   | Verifies                                                                           |
|----------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------|
| `OnlyTheTextualDataTypesAreCandidatesUnlessIncluded`                       | Theory | Only the textual data types are candidates unless included.                        |
| `ANumericFieldIsACandidateOnlyWhenIncludedByExactCase`                     | Fact   | A numeric field is a candidate only when included by exact case.                   |
| `ASelectedTokenIsReturnedAndAMalformedOrMissingPathYieldsNull`             | Fact   | A selected token is returned and a malformed or missing path yields null.          |
| `ExpansionKeepsTheOriginalVariablesAndAppendsContiguousIndicatorVariables` | Fact   | Expansion keeps the original variables and appends contiguous indicator variables. |
| `WithNoCandidateFieldTheSameDictionaryComesBackWithAnEmptyPlan`            | Fact   | With no candidate field the same dictionary comes back with an empty plan.         |
| `AnUnparseablePayloadRowFailsTheExpansionRatherThanBeingSkipped`           | Fact   | An unparseable payload row fails the expansion rather than being skipped.          |

### CategoricalValueTests

`Jube.Test.Audit.Features.Exhaustive.CategoricalValueTests` — 2 tests. Category: Unit.

| Test                                                                 | Kind   | Verifies                                                                       |
|----------------------------------------------------------------------|--------|--------------------------------------------------------------------------------|
| `ATokenIsReducedToTheTextTheCategoricalEncoderKeysOn`                | Theory | A token is reduced to the text the categorical encoder keys on.                |
| `TrainingTokensAndRecallInternalValuesAgreeOnTheSameCategoricalText` | Theory | Training tokens and recall internal values agree on the same categorical text. |

### DataSplitterSyntheticTests

`Jube.Test.Audit.Features.Exhaustive.DataSplitterSyntheticTests` — 3 tests. Category: Unit.

| Test                                                 | Kind | Verifies                                                    |
|------------------------------------------------------|------|-------------------------------------------------------------|
| `TheSameSeedYieldsTheSamePartitionsInTheSameOrder`   | Fact | The same seed yields the same partitions in the same order. |
| `SyntheticRowsAreAppendedToTheTrainingPartitionOnly` | Fact | Synthetic rows are appended to the training partition only. |
| `SyntheticRowsWithoutSyntheticOutputAppendNothing`   | Fact | Synthetic rows without synthetic output append nothing.     |

### DatasetShaperAppendTests

`Jube.Test.Audit.Features.Exhaustive.DatasetShaperAppendTests` — 3 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                      |
|----------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `ExistingRowsComeFirstLabelledZeroThenClassificationRowsLabelledOne` | Fact | Existing rows come first labelled zero then classification rows labelled one. |
| `AnEmptyExistingSetYieldsOnlyClassificationRows`                     | Fact | An empty existing set yields only classification rows.                        |
| `TwoEmptySetsYieldEmptyArrays`                                       | Fact | Two empty sets yield empty arrays.                                            |

### FilterParserEdgeTests

`Jube.Test.Audit.Features.Exhaustive.FilterParserEdgeTests` — 8 tests. Category: Unit.

| Test                                                           | Kind | Verifies                                                                 |
|----------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `AHostileValueTravelsAsAParameterAndNeverEntersTheSql`         | Fact | A hostile value travels as a parameter and never enters the sql.         |
| `AClientControlledFieldNameNeverReplacesTheAllowListedSqlPath` | Fact | A client controlled field name never replaces the allow listed sql path. |
| `ARuleNamingAFieldOutsideTheAllowListIsRefused`                | Fact | A rule naming a field outside the allow list is refused.                 |
| `ADatetimeValueIsParsedToUtc`                                  | Fact | A datetime value is parsed to utc.                                       |
| `ADatetimeValueThatDoesNotParseFallsBackToTheCurrentInstant`   | Fact | A datetime value that does not parse falls back to the current instant.  |
| `ABooleanValueIsParsedAndAnythingElseIsAFormatError`           | Fact | A boolean value is parsed and anything else is a format error.           |
| `AnIntegerValueWithADecimalPointIsAFormatError`                | Fact | An integer value with a decimal point is a format error.                 |
| `ARuleWithoutAValueProducesNoSqlAndNoToken`                    | Fact | A rule without a value produces no sql and no token.                     |

### NumericSanitiserTests

`Jube.Test.Audit.Features.Exhaustive.NumericSanitiserTests` — 2 tests. Category: Unit.

| Test                                                | Kind   | Verifies                                                     |
|-----------------------------------------------------|--------|--------------------------------------------------------------|
| `NanAndInfinityBecomeZeroAndEveryFiniteValueIsKept` | Theory | Nan and infinity become zero and every finite value is kept. |
| `NegativeZeroKeepsItsSign`                          | Fact   | Negative zero keeps its sign.                                |

### ObjectCloneTests

`Jube.Test.Audit.Features.Exhaustive.ObjectCloneTests` — 2 tests. Category: Unit.

| Test                                                                                                    | Kind | Verifies                                                                                                                      |
|---------------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------|
| `ADeepCloneDuplicatesTheJaggedArrayItsRowsAndThePrivateBaseFieldAndKeepsTheStringAndTheCycleInTheClone` | Fact | A deep clone duplicates the jagged array its rows and the private base field and keeps the string and the cycle in the clone. |
| `CopyOfAnObjectReturnsAnIndependentCloneAndCopyOfNullReturnsNull`                                       | Fact | Copy of an object returns an independent clone and copy of null returns null.                                                 |

### VariableProfileBuilderTests

`Jube.Test.Audit.Features.Exhaustive.VariableProfileBuilderTests` — 2 tests. Category: Unit.

| Test                                                                | Kind | Verifies                                                                       |
|---------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `TheProfileOfASmallSampleCarriesItsMomentsExtremesAndDistinctCount` | Fact | The profile of a small sample carries its moments extremes and distinct count. |
| `AConstantColumnHasNoNanOrInfinityAnywhereInItsProfile`             | Fact | A constant column has no nan or infinity anywhere in its profile.              |

## Model Services

### ModelServiceVersionRaceTests

`Jube.Test.Audit.Features.ModelServices.ModelServiceVersionRaceTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                             | Kind   | Verifies                                                                                                                                                                                                                                                                                                                                                                                             |
|----------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TwoConcurrentUpdatesFromTheSameVersionLetExactlyOneWinAndTheOtherConflictAsync` | Theory | Two updates of the same row of every versioned model kind (gateway, activation and abstraction rules, abstraction calculations, dictionaries, lists, sanctions, tags, TTL counters, HTTP adaptations, inline functions and request XPaths) sent at once from the same version: exactly one wins, the other is refused as a version conflict, the stored version is 2 and one history row is written. |

### ModelServiceAuditStampTests

`Jube.Test.Audit.Features.ModelServices.ModelServiceAuditStampTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                             | Kind   | Verifies                                                                                                    |
|--------------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------|
| `TheUpdatingUserAndTimeAreStampedWhateverTheClientSendsAndTheSupersededRowKeepsTheOriginalAsync` | Theory | The updating user and time are stamped whatever the client sends and the superseded row keeps the original. |

### ModelServiceDeleteTests

`Jube.Test.Audit.Features.ModelServices.ModelServiceDeleteTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                             | Kind   | Verifies                                                                                  |
|----------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------|
| `ADeleteIsLogicalHidesTheRowFromReadsAndASecondDeleteIsNotFoundAsync`            | Theory | A delete is logical hides the row from reads and a second delete is not found.            |
| `ADeletedDictionaryOrListIsHiddenFromTheListAsync`                               | Theory | A deleted dictionary or list is hidden from the list.                                     |
| `DeletingAGatewayRuleWritesItsPriorStateAndItsDeletedStateToTheHistoryOnceAsync` | Fact   | Deleting a gateway rule writes its prior state and its deleted state to the history once. |

### ModelServiceGuidStabilityTests

`Jube.Test.Audit.Features.ModelServices.ModelServiceGuidStabilityTests` — 1 test. Category: Service. Collection: Database.

| Test                                                            | Kind   | Verifies                                                             |
|-----------------------------------------------------------------|--------|----------------------------------------------------------------------|
| `TheRowGuidNeverChangesOnUpdateWhateverGuidTheClientSendsAsync` | Theory | The row guid never changes on update whatever guid the client sends. |

### ModelServiceLockedRowTests

`Jube.Test.Audit.Features.ModelServices.ModelServiceLockedRowTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                      | Kind   | Verifies                                                                          |
|---------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `ALockedRowCannotBeUpdatedAndIsReportedAsNotFoundWithNothingWrittenAsync` | Theory | A locked row cannot be updated and is reported as not found with nothing written. |

### ModelServiceParentReassignmentTests

`Jube.Test.Audit.Features.ModelServices.ModelServiceParentReassignmentTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                         | Kind   | Verifies                                                                             |
|------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------|
| `AnUpdateNamingAnotherTenantsModelIsRefusedAndTheRowStaysUnderItsModelAsync` | Theory | An update naming another tenants model is refused and the row stays under its model. |

### ModelServiceUndeleteByUpdateTests

`Jube.Test.Audit.Features.ModelServices.ModelServiceUndeleteByUpdateTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                              | Kind   | Verifies                                                                                  |
|-----------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------|
| `UpdatingADeletedRowRestoresItAndWritesNoVersionRowForTheDeletedPredecessorAsync` | Theory | Updating a deleted row restores it and writes no version row for the deleted predecessor. |

### ModelServiceVersionContractTests

`Jube.Test.Audit.Features.ModelServices.ModelServiceVersionContractTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                                    | Kind   | Verifies                                                                                            |
|-----------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `AClientThatNeverSendsAVersionStillUpdatesAndTheVersionAdvancesToTwoAsync`              | Theory | A client that never sends a version still updates and the version advances to two.                  |
| `AClientEchoingTheVersionItReadIsAcceptedAsync`                                         | Theory | A client echoing the version it read is accepted.                                                   |
| `AStaleVersionIsRefusedWithBothVersionsAndTheStoredRowStaysAsTheFirstUpdateLeftItAsync` | Theory | A stale version is refused with both versions and the stored row stays as the first update left it. |
| `ANonPositiveVersionIsTreatedAsNoVersionAndTheUpdateSucceedsAsync`                      | Theory | A non positive version is treated as no version and the update succeeds.                            |
| `ATamperedVersionIsAConflictWhereMasterIgnoredItAndTheRowKeepsItsVersionAsync`          | Fact   | A tampered version is a conflict where master ignored it and the row keeps its version.             |

### OptimisticConcurrencyVerifyTests

`Jube.Test.Audit.Features.ModelServices.OptimisticConcurrencyVerifyTests` — 2 tests. Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                              |
|--------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------|
| `AVersionThatIsAbsentNotPositiveOrCurrentIsNotRefused`                   | Theory | A version that is absent not positive or current is not refused.                      |
| `APositiveVersionThatIsNotTheCurrentOneIsRefusedWithBothVersionsCarried` | Theory | A positive version that is not the current one is refused with both versions carried. |

### OptimisticConcurrencyClaimTests

`Jube.Test.Audit.Features.ModelServices.OptimisticConcurrencyClaimTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind | Verifies                                                                                                                                                                    |
|--------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AClaimFromTheCurrentVersionWinsOnceAndASecondClaimFromTheSameVersionConflictsAsync` | Fact | The conditional claim moves the stored version from 1 to 2, and a second claim from version 1 is refused as a version conflict carrying both versions and changes nothing.  |
| `AClaimWithNoVersionExpectsTheStoredVersionItWasGivenAsync`                          | Fact | A claim with no version sent expects the stored version it was given: it succeeds while that is still the stored version and conflicts once another writer has moved it on. |
| `AClaimOutsideATransactionIsRefusedAndChangesNothingAsync`                           | Fact | A claim made outside a transaction is refused and leaves the stored version alone, so a claim is always atomic with the write that follows it.                              |
| `AConcurrentClaimFromTheSameVersionWaitsForTheWinnerAndThenConflictsAsync`           | Fact | A second claim from the same version waits on the row lock held by the first, and once the first commits it is refused as a version conflict, so the stored version is 2.   |

## Small

### CaseDigestIsDueTests

`Jube.Test.Audit.Features.Small.CaseDigestIsDueTests` — 6 tests. Category: Unit.

| Test                                                       | Kind | Verifies                                                              |
|------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `IsDueInTheConfiguredHourOnAConfiguredDayWhenNotRunToday`  | Fact | Is due in the configured hour on a configured day when not run today. |
| `IsNotDueOutsideTheConfiguredHour`                         | Fact | Is not due outside the configured hour.                               |
| `IsNotDueOnADayThatIsNotListed`                            | Fact | Is not due on a day that is not listed.                               |
| `IsNotDueTwiceOnTheSameDateButIsDueAgainTheNextDay`        | Fact | Is not due twice on the same date but is due again the next day.      |
| `SundayIsDayZeroAndSaturdayIsDaySix`                       | Fact | Sunday is day zero and saturday is day six.                           |
| `WhitespaceEmptyEntriesAndGarbageInTheDayListAreTolerated` | Fact | Whitespace empty entries and garbage in the day list are tolerated.   |

### ProtobufStringScannerTests

`Jube.Test.Audit.Features.Small.ProtobufStringScannerTests` — 10 tests. Category: Unit.

| Test                                                             | Kind | Verifies                                                                     |
|------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `ALengthDelimitedPrintableFieldIsExtracted`                      | Fact | A length delimited printable field is extracted.                             |
| `AStringInsideANestedMessageIsExtractedAndTheBinaryWrapperIsNot` | Fact | A string inside a nested message is extracted and the binary wrapper is not. |
| `AVarintFieldIsSkippedAndTheFollowingStringIsStillFound`         | Fact | A varint field is skipped and the following string is still found.           |
| `FixedWidthFieldsAreSkippedByTheirWidth`                         | Fact | Fixed width fields are skipped by their width.                               |
| `AOneCharacterStringAndAStringWithControlCharactersAreIgnored`   | Fact | A one character string and a string with control characters are ignored.     |
| `TabsAndNewlinesCountAsPrintable`                                | Fact | Tabs and newlines count as printable.                                        |
| `ALengthRunningPastTheBufferStopsTheScanWithoutThrowing`         | Fact | A length running past the buffer stops the scan without throwing.            |
| `AnOverlongVarintAndAnUnknownWireTypeStopTheScanWithoutThrowing` | Fact | An overlong varint and an unknown wire type stop the scan without throwing.  |
| `AnEmptyBufferYieldsNothing`                                     | Fact | An empty buffer yields nothing.                                              |
| `NoMoreThanTwoHundredStringsAreReturned`                         | Fact | No more than two hundred strings are returned.                               |

## Small Libraries

### NumericHelperCultureTests

`Jube.Test.Audit.Features.SmallLibraries.NumericHelperCultureTests` — 2 tests. Category: Unit.

| Test                                                                             | Kind   | Verifies                                                                                                                                                                        |
|----------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ValReadsADotAsTheDecimalSeparatorWhateverTheServerCulture`                      | Theory | Numbers in rules are read in the invariant format: "1.5" is one and a half under German, French and British server cultures, for a string, a numeric prefix and a boxed double. |
| `IsNumericJudgesABoxedDoubleAndADotDecimalStringTheSameWhateverTheServerCulture` | Theory | A boxed double and a dot-decimal string are numeric under comma-decimal server cultures, and text is not.                                                                       |

### EtcdAuthenticateBodyTests

`Jube.Test.Audit.Features.Samplers.EtcdAuthenticateBodyTests` — 1 test. Category: Unit.

| Test                                                  | Kind   | Verifies                                                                                                                                                                                                     |
|-------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheBodyIsValidJsonCarryingTheNameAndPasswordExactly` | Theory | The etcd authentication body is serialised, not interpolated: quotes, backslashes, control characters, an injected field and non-ASCII text all arrive as valid JSON carrying exactly the name and password. |

### NumericHelperTests

`Jube.Test.Audit.Features.SmallLibraries.NumericHelperTests` — 5 tests. Category: Unit.

| Test                                                         | Kind   | Verifies                                                                   |
|--------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `AStringIsNumericWhenItParsesAsANumberAHexLiteralOrABoolean` | Theory | A string is numeric when it parses as a number a hex literal or a boolean. |
| `NullAndNonNumericObjectsAreNotNumericWhileABoxedIntegerIs`  | Fact   | Null and non numeric objects are not numeric while a boxed integer is.     |
| `ValOfAStringReadsTheLongestNumericPrefix`                   | Theory | Val of a string reads the longest numeric prefix.                          |
| `ValOfAnObjectFallsBackToBooleanThenToTheDayOfADate`         | Fact   | Val of an object falls back to boolean then to the day of a date.          |
| `ValOfACharacterIsItsDigitOrZero`                            | Theory | Val of a character is its digit or zero.                                   |

### TokenisationTests

`Jube.Test.Audit.Features.SmallLibraries.TokenisationTests` — 1 test. Category: Unit.

| Test                                         | Kind   | Verifies                                           |
|----------------------------------------------|--------|----------------------------------------------------|
| `TokensAreReturnedInOrderWithDuplicatesKept` | Theory | Tokens are returned in order with duplicates kept. |

## Validators

### KMeansTrainingValidatorTests

`Jube.Test.Audit.Features.Validators.KMeansTrainingValidatorTests` — 12 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                                 |
|---------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `AValidRequestHasNoErrors`                                                | Fact   | A valid request has no errors.                                                           |
| `AnInstanceTheCallerCannotSeeIsNotFound`                                  | Fact   | An instance the caller cannot see is not found.                                          |
| `ANonPositiveInstanceIdIsInvalidAndTheVisibilityCheckIsNotMade`           | Fact   | A non positive instance id is invalid and the visibility check is not made.              |
| `ABlankModelNameIsRejected`                                               | Fact   | A blank model name is rejected.                                                          |
| `AModelNameOver256CharactersAndACorrelationKeyOver256AreRejected`         | Fact   | A model name over 256 characters and a correlation key over 256 are rejected.            |
| `DuplicateAndBlankVariableNamesAreRejected`                               | Fact   | Duplicate and blank variable names are rejected.                                         |
| `ProcessingTypeIdsMustMatchTheVariablesAndBeOneToSevenOr99`               | Fact   | Processing type ids must match the variables and be one to seven or 99.                  |
| `ARowOfTheWrongLengthIsRejected`                                          | Fact   | A row of the wrong length is rejected.                                                   |
| `TheClusterCountIsOneToTwoHundredAndNoMoreThanTheRows`                    | Theory | The cluster count is one to two hundred and no more than the rows.                       |
| `TheFractionsAreZeroUpToButNotIncludingOneAndTogetherNoMoreThanPointNine` | Theory | The fractions are zero up to but not including one and together no more than point nine. |
| `FractionsSummingToExactlyPointNineAreAccepted`                           | Fact   | Fractions summing to exactly point nine are accepted.                                    |
| `ZeroIterationsAndANegativeOrNonFiniteToleranceAreRejected`               | Fact   | Zero iterations and a negative or non finite tolerance are rejected.                     |

### TrainingValidatorCapsTests

`Jube.Test.Audit.Features.Validators.TrainingValidatorCapsTests` — 4 tests. Category: Unit.

| Test                                                                                 | Kind   | Verifies                                                                                            |
|--------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `ThereAreThirtyTwoTrainingValidators`                                                | Fact   | There are thirty two training validators.                                                           |
| `EveryValidatorCapsTheNameAt256AndTheVariablesAt500`                                 | Fact   | Every validator caps the name at 256 and the variables at 500.                                      |
| `EveryValidatorCapsTheRowsAtOneMillionExceptTheBalancedKMeansClustererAtTwoThousand` | Fact   | Every validator caps the rows at one million except the balanced k means clusterer at two thousand. |
| `TheFamilySpecificCapsHoldTheirValues`                                               | Theory | The family specific caps hold their values.                                                         |

## Version History

### VersionHistoryTableTests

`Jube.Test.Audit.Features.VersionHistory.VersionHistoryTableTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                                     | Kind   | Verifies                                                                                           |
|------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------|
| `TheHistoryHoldsTheTwoSupersededVersionsNewestFirstAndTheLatestAndByIdLookupsAgreeAsync` | Theory | The history holds the two superseded versions newest first and the latest and by id lookups agree. |
| `AnotherTenantSeesNothingOfTheHistoryAndAUserWithoutThePermissionIsForbiddenAsync`       | Theory | Another tenant sees nothing of the history and a user without the permission is forbidden.         |
| `TheDateRangeIsInclusiveAtBothEndsAndEmptyWhenReversedOrOutsideAsync`                    | Theory | The date range is inclusive at both ends and empty when reversed or outside.                       |
| `TheDateRangeIncludesAVersionStampedExactlyOnEitherEndAsync`                             | Theory | The date range includes a version stamped exactly on either end.                                   |

## Visualisation

### DatasourceParameterDefaultsTests

`Jube.Test.Audit.Features.Visualisation.DatasourceParameterDefaultsTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                                        | Kind | Verifies                                                                                               |
|---------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `EachParameterTypeDefaultsToItsZeroValueUnderTheUnderscoredNameAsync`                       | Fact | Each parameter type defaults to its zero value under the underscored name.                             |
| `AFlagParameterDefaultsToAByteZeroWhereMasterSuppliedTrueAndAFlagComparisonStillSavesAsync` | Fact | A flag parameter defaults to a byte zero where master supplied true and a flag comparison still saves. |
| `AskingForAnotherTenantsRegistryYieldsNoDefaultsAsync`                                      | Fact | Asking for another tenants registry yields no defaults.                                                |
| `TwoParametersWhoseNamesCollapseToOneKeyKeepTheFirstDefaultAndDoNotThrowAsync`              | Fact | Two parameters whose names collapse to one key keep the first default and do not throw.                |

### DatasourceSeriesReplacementTests

`Jube.Test.Audit.Features.Visualisation.DatasourceSeriesReplacementTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                         | Kind   | Verifies                                                                                               |
|----------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------|
| `UpdatingTheCommandReplacesTheLiveSeriesWithTheNewColumnsInOrderWithMastersTypeNumbersAsync` | Fact   | Updating the command replaces the live series with the new columns in order with masters type numbers. |
| `ARefusedCommandLeavesTheStoredCommandTheLiveSeriesAndTheHistoryUntouchedAsync`              | Fact   | A refused command leaves the stored command the live series and the history untouched.                 |
| `ACommandTheDatabaseRefusesIsAValidationFailureThatNeverCarriesTheDatabaseTextAsync`         | Theory | A command the database refuses is a validation failure that never carries the database text.           |

### SqlPlanParserTests

`Jube.Test.Audit.Features.Visualisation.SqlPlanParserTests` — 4 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                              |
|---------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `TheRootCostsAndRowsAreReadFromTheFirstLine`                              | Fact | The root costs and rows are read from the first line.                                 |
| `SequentialAndIndexedTablesAreListedOnceWithQuotesRemovedAndTheLinesKept` | Fact | Sequential and indexed tables are listed once with quotes removed and the lines kept. |
| `TheSequentialScanCostCountsOnlyTheScansThatReadEveryRow`                 | Fact | Only the scans that read every row are costed.                                        |
| `APlanWithoutLinesIsAllZeroAndEmpty`                                      | Fact | A plan without lines is all zero and empty.                                           |
