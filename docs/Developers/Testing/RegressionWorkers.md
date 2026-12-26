---
layout: default
title: Regression of the workers, queues and cache
nav_order: 43
parent: Testing
grand_parent: Developers
---

# Regression of the workers, queues and cache

Tests that pin the behaviour of the background workers, the durable queues, the cache key layouts and the case and
archive writers against the established behaviour.

### AbstractionRuleCachingCacheServiceAuditTests

`Jube.Test.Audit.Workers.AbstractionRuleCaching.AbstractionRuleCachingCacheServiceAuditTests` — 6 tests. Category: Unit. Collection: JubeCache.

| Test                                                            | Kind   | Verifies                                                               |
|-----------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `AZeroAbstractionWithNothingCachedStoresNothingAsync`           | Fact   | A zero abstraction with nothing cached stores nothing.                 |
| `APositiveAbstractionWithNothingCachedIsInsertedAsync`          | Fact   | A positive abstraction with nothing cached is inserted.                |
| `AZeroAbstractionOverACachedValueDeletesItAsync`                | Fact   | A zero abstraction over a cached value deletes it.                     |
| `APositiveAbstractionOverACachedValueReplacesItAsync`           | Fact   | A positive abstraction over a cached value replaces it.                |
| `ASearchKeyNeverCachedHasNoExpiredKeysAndMakesNoCacheCallAsync` | Fact   | A search key never cached has no expired keys and makes no cache call. |
| `OnlyKeysNotUpdatedSinceTheTtlThresholdAreExpiredAsync`         | Theory | Only keys not updated since the ttl threshold are expired.             |

### AbstractionRuleUtilitiesAuditTests

`Jube.Test.Audit.Workers.AbstractionRuleCaching.AbstractionRuleUtilitiesAuditTests` — 6 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                                 |
|-----------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `ASearchKeyNeverCachedIsReady`                                  | Fact | A search key never cached is ready.                                      |
| `ASearchKeyLastCachedBeyondItsIntervalIsReady`                  | Fact | A search key last cached beyond its interval is ready.                   |
| `ASearchKeyLastCachedWithinItsIntervalIsNotReady`               | Fact | A search key last cached within its interval is not ready.               |
| `AGroupingKeyThatIsNotASearchKeyIsNeverReady`                   | Fact | A grouping key that is not a search key is never ready.                  |
| `ExpiredValuesAreAppendedOnceAndExistingValuesAreNotDuplicated` | Fact | Expired values are appended once and existing values are not duplicated. |
| `AddingExpiredValuesWithACancelledTokenThrows`                  | Fact | Adding expired values with a cancelled token throws.                     |

### ArchiveQueueWorkCaseAuditTests

`Jube.Test.Audit.Workers.Archiver.ArchiveQueueWorkCaseAuditTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                           | Kind | Verifies                                                                                 |
|--------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `AModelThatRaisesCasesButDoesNotArchiveStillQueuesItsCaseWithTheFullJsonAsync` | Fact | A model that raises cases but does not archive still queues its case with the full json. |
| `ACommittedTransactionNeverLosesItsCaseWhenTheCaseQueueIsFullAtFirstAsync`     | Fact | A committed transaction never loses its case when the case queue is full at first.       |

### ArchiveQueueWorkLoneMessageAuditTests

`Jube.Test.Audit.Workers.Archiver.ArchiveQueueWorkLoneMessageAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                      | Kind | Verifies                                                                          |
|---------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `ALoneTransactionIsArchivedWithItsKeysWithoutWaitingForABatchToFillAsync` | Fact | A lone transaction is archived with its keys without waiting for a batch to fill. |

### ArchiveQueueWorkMatrixAuditTests

`Jube.Test.Audit.Workers.Archiver.ArchiveQueueWorkMatrixAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                            | Kind | Verifies                                                             |
|-----------------------------------------------------------------|------|----------------------------------------------------------------------|
| `TwoConsumersOfOneArchiveMessageArchiveItInExactlyOneHostAsync` | Fact | Two consumers of one archive message archive it in exactly one host. |

### ArchiverStageAuditTests

`Jube.Test.Audit.Workers.Archiver.ArchiverStageAuditTests` — 2 tests. Category: Unit.

| Test                                               | Kind   | Verifies                                                    |
|----------------------------------------------------|--------|-------------------------------------------------------------|
| `AStageNameParsesToTheNumberStoredWithItsCounters` | Theory | A stage name parses to the number stored with its counters. |
| `ThereAreExactlyFourStages`                        | Fact   | There are exactly four stages.                              |

### ReprocessingArchiveBatchAuditTests

`Jube.Test.Audit.Workers.Archiver.ReprocessingArchiveBatchAuditTests` — 1 test. Category: Unit.

| Test                                                          | Kind | Verifies                                                             |
|---------------------------------------------------------------|------|----------------------------------------------------------------------|
| `TheBatchCountsEntriesPartialHistoriesAndUntouchedSeparately` | Fact | The batch counts entries partial histories and untouched separately. |

### CacheAbstractionRepositoryKeyAuditTests

`Jube.Test.Audit.Workers.Cache.CacheAbstractionRepositoryKeyAuditTests` — 4 tests. Category: Unit. Collection: JubeCache.

| Test                                                             | Kind | Verifies                                                               |
|------------------------------------------------------------------|------|------------------------------------------------------------------------|
| `AnAbstractionIsStoredUnderTheKeyAndFieldLayoutOfMasterAsync`    | Fact | An abstraction is stored under the key and field layout of master.     |
| `AStoredAbstractionIsReadBackAndAnUnwrittenNameReadsAsNullAsync` | Fact | A stored abstraction is read back and an unwritten name reads as null. |
| `ADeletedAbstractionReadsAsNullAsync`                            | Fact | A deleted abstraction reads as null.                                   |
| `AnAbstractionOfAnotherTenantIsNotReadAsync`                     | Fact | An abstraction of another tenant is not read.                          |

### CachePayloadLatestRepositoryKeyAuditTests

`Jube.Test.Audit.Workers.Cache.CachePayloadLatestRepositoryKeyAuditTests` — 3 tests. Category: Unit. Collection: JubeCache.

| Test                                                                 | Kind | Verifies                                                                    |
|----------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `TheLatestEntryIsStoredUnderTheMasterHashSortedSetAndIndexKeysAsync` | Fact | The latest entry is stored under the master hash sorted set and index keys. |
| `TheDistinctKeysAreFilteredByWhenTheyWereLastUpdatedAsync`           | Fact | The distinct keys are filtered by when they were last updated.              |
| `AnotherTenantSeesNoDistinctKeysAsync`                               | Fact | Another tenant sees no distinct keys.                                       |

### CachePayloadRepositoryKeyAuditTests

`Jube.Test.Audit.Workers.Cache.CachePayloadRepositoryKeyAuditTests` — 1 test. Category: Unit. Collection: JubeCache.

| Test                                                                          | Kind | Verifies                                                                                |
|-------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `APayloadIsJournalledUnderTheMasterKeysAndItsBodyIsAStringKeyPerPayloadAsync` | Fact | A payload is journalled under the master keys and its body is a string key per payload. |

### CacheTtlCounterEntryRepositoryKeyAuditTests

`Jube.Test.Audit.Workers.Cache.CacheTtlCounterEntryRepositoryKeyAuditTests` — 3 tests. Category: Unit. Collection: JubeCache.

| Test                                                                                     | Kind | Verifies                                                                                            |
|------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `EachEntryIsAFieldPerReferenceDateTimestampAndIsIndexedForExpiryUnderTheMasterKeysAsync` | Fact | Each entry is a field per reference date timestamp and is indexed for expiry under the master keys. |
| `TheAggregationSumsTheWindowAndADeletedEntryLeavesItAsync`                               | Fact | The aggregation sums the window and a deleted entry leaves it.                                      |
| `TheAggregationExcludesEntriesOutsideTheWindowAsync`                                     | Fact | The aggregation excludes entries outside the window.                                                |

### CacheTtlCounterRepositoryKeyAuditTests

`Jube.Test.Audit.Workers.Cache.CacheTtlCounterRepositoryKeyAuditTests` — 4 tests. Category: Unit. Collection: JubeCache.

| Test                                                                               | Kind | Verifies                                                                                   |
|------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `TheCounterIsKeptUnderTheMasterKeyAndFieldAndNetsIncrementsAgainstDecrementsAsync` | Fact | The counter is kept under the master key and field and nets increments against decrements. |
| `ADataValueNeverCountedReadsAsZeroAsync`                                           | Fact | A data value never counted reads as zero.                                                  |
| `ADecrementToZeroOrBelowRemovesTheFieldAndReturnsZeroAsync`                        | Fact | A decrement to zero or below removes the field and returns zero.                           |
| `AFailedReadIsLoggedAsAnErrorAndReadsAsZeroSoARuleDoesNotThrowAsync`               | Fact | A failed read is logged as an error and reads as zero so a rule does not throw.            |

### EnvelopeGoldenBytesAuditTests

`Jube.Test.Audit.Workers.Cache.EnvelopeGoldenBytesAuditTests` — 4 tests. Category: Unit. Collection: JubeCache.

| Test                                                                                      | Kind | Verifies                                                                                                |
|-------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------|
| `BytesWrittenByTheMasterStringKeyedFormatterAreReadBackIntactNotAMasterDifferential`      | Fact | Bytes written by the master string keyed formatter are read back intact not a master differential.      |
| `TheStringKeyedFormatterStillWritesTheBytesTheMasterFormatterWroteNotAMasterDifferential` | Fact | The string keyed formatter still writes the bytes the master formatter wrote not a master differential. |
| `ACompressedStringKeyedEnvelopeRoundTripsToTheSameFiveEntries`                            | Fact | A compressed string keyed envelope round trips to the same five entries.                                |
| `TheIntKeyedFormatterReadsAndWritesTheMasterBytesNotAMasterDifferential`                  | Fact | The int keyed formatter reads and writes the master bytes not a master differential.                    |

### RespReconnectRetryPolicyAuditTests

`Jube.Test.Audit.Workers.Cache.RespReconnectRetryPolicyAuditTests` — 2 tests. Category: Unit.

| Test                                                     | Kind   | Verifies                                                            |
|----------------------------------------------------------|--------|---------------------------------------------------------------------|
| `ARefusalFromTheInnerPolicyIsPassedOnAndNothingIsLogged` | Fact   | A refusal from the inner policy is passed on and nothing is logged. |
| `AnAcceptedRetryIsLoggedOnceWithItsNumberClampedToAnInt` | Theory | An accepted retry is logged once with its number clamped to an int. |

### CaseProcessingDuplicateAuditTests

`Jube.Test.Audit.Workers.Case.CaseProcessingDuplicateAuditTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                  | Kind   | Verifies                                                                    |
|-----------------------------------------------------------------------|--------|-----------------------------------------------------------------------------|
| `AnActivationOfEqualPriorityLeavesTheExistingCaseUntouchedAsync`      | Fact   | An activation of equal priority leaves the existing case untouched.         |
| `AnActivationOfLowerPriorityDoesNotEscalateOrRecordAnEscalationAsync` | Fact   | An activation of lower priority does not escalate or record an escalation.  |
| `ANonClosedExistingCaseSuppressesANewRowWhateverItsClosedStatusAsync` | Theory | A non closed existing case suppresses a new row whatever its closed status. |
| `AClosedExistingCaseIsLeftAloneAndANewOpenCaseIsCreatedAsync`         | Fact   | A closed existing case is left alone and a new open case is created.        |
| `ADifferentKeyValueKeyOrWorkflowEachCreatesItsOwnCaseAsync`           | Fact   | A different key value key or workflow each creates its own case.            |

### CaseProcessingEscalationAuditTests

`Jube.Test.Audit.Workers.Case.CaseProcessingEscalationAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                    | Kind | Verifies                                                                                         |
|-----------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `AnEscalationOverwritesTheWholeRowWithTheNewActivationAndClearsLockRatingAndDiaryAsync` | Fact | An escalation overwrites the whole row with the new activation and clears lock rating and diary. |

### CaseProcessingFailureAuditTests

`Jube.Test.Audit.Workers.Case.CaseProcessingFailureAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                      | Kind | Verifies                                                                        |
|---------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `ARejectedInsertIsLoggedAndSwallowedByDefaultAndThrownWhenRequestedAsync` | Fact | A rejected insert is logged and swallowed by default and thrown when requested. |

### CaseProcessingRowAuditTests

`Jube.Test.Audit.Workers.Case.CaseProcessingRowAuditTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                                  | Kind | Verifies                                                                                         |
|---------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `ANewCaseRowCarriesEveryFieldOfTheActivationAndTheDiaryDateIsTheCreationInstantAsync` | Fact | A new case row carries every field of the activation and the diary date is the creation instant. |
| `ASuspendBypassCaseIsCreatedOnTheDiaryAtTheBypassDateAndClosedStatusFourAsync`        | Fact | A suspend bypass case is created on the diary at the bypass date and closed status four.         |

### CaseQueueWorkAuditTests

`Jube.Test.Audit.Workers.Case.CaseQueueWorkAuditTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind | Verifies                                                                                      |
|--------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `ACaseCommittedByAHostThatDiesBeforeAcknowledgingIsNotDuplicatedOrDeadLetteredAsync` | Fact | A case committed by a host that dies before acknowledging is not duplicated or dead lettered. |
| `TwoConsumersOfOneCaseMessageCreateTheCaseInExactlyOneHostAsync`                     | Fact | Two consumers of one case message create the case in exactly one host.                        |
| `APoisonCaseIsDeadLetteredWithItsEntryGuidAndTheGoodCasesAroundItAreCreatedAsync`    | Fact | A poison case is dead lettered with its entry guid and the good cases around it are created.  |

### ManageCountersFlushAuditTests

`Jube.Test.Audit.Workers.Counters.ManageCountersFlushAuditTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                              | Kind | Verifies                                                               |
|-------------------------------------------------------------------|------|------------------------------------------------------------------------|
| `TheCountersOfTheMinuteAreWrittenAsOneRowForThisHostAsync`        | Fact | The counters of the minute are written as one row for this host.       |
| `AfterTheFlushTheLiveCountersAreResetAndTheExtremesRestoredAsync` | Fact | After the flush the live counters are reset and the extremes restored. |
| `AMinuteWithNoInvocationStillWritesARowWithNullExtremesAsync`     | Fact | A minute with no invocation still writes a row with null extremes.     |
| `IncrementsMadeWhileTheFlushIsWritingAreNotLostAsync`             | Fact | Increments made while the flush is writing are not lost.               |

### StoreRuleCounterValuesAuditTests

`Jube.Test.Audit.Workers.Counters.StoreRuleCounterValuesAuditTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                          | Kind | Verifies                                                                             |
|-------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `TheInMemoryCountersAreAddedToTheDatabaseRecordedInHistoryAndSubtractedAsync` | Fact | The in memory counters are added to the database recorded in history and subtracted. |
| `ASecondFlushAddsOnlyWhatWasCountedSinceTheFirstAsync`                        | Fact | A second flush adds only what was counted since the first.                           |
| `ARuleWithBothCountersAtZeroIsNotWrittenAndLeavesNoHistoryAsync`              | Fact | A rule with both counters at zero is not written and leaves no history.              |
| `AGatewayRuleCounterIsAddedToTheDatabaseAndSubtractedFromMemoryAsync`         | Fact | A gateway rule counter is added to the database and subtracted from memory.          |
| `AFailedUpdateIsLoggedAndTheCountIsKeptForTheNextFlushAsync`                  | Fact | A failed update is logged and the count is kept for the next flush.                  |

### BackgroundJobRunAuditTests

`Jube.Test.Audit.Workers.Helpers.BackgroundJobRunAuditTests` — 1 test. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                                 |
|---------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `ARunIsCountedOnceHoweverOftenItIsDisposedAndItsItemsAndFailureAreSummed` | Fact | A run is counted once however often it is disposed and its items and failure are summed. |

### DispatchNotificationShapeAuditTests

`Jube.Test.Audit.Workers.Helpers.DispatchNotificationShapeAuditTests` — 5 tests. Category: Unit. Collection: DispatchNotificationHelpers.

| Test                                                                           | Kind   | Verifies                                                                                |
|--------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------|
| `ASmsIsSentAsOneClickatellGetWithTheDestinationStrippedAndTheBodyEncodedAsync` | Fact   | A sms is sent as one clickatell get with the destination stripped and the body encoded. |
| `EveryNotificationTypeOtherThanEmailGoesToClickatellAsync`                     | Theory | Every notification type other than email goes to clickatell.                            |
| `AClickatellServerErrorIsLoggedAndSwallowedAsync`                              | Fact   | A clickatell server error is logged and swallowed.                                      |
| `AClickatellTransportFailureIsLoggedAndSwallowedAsync`                         | Fact   | A clickatell transport failure is logged and swallowed.                                 |
| `ACancellationWhileSendingPropagatesAndIsNotLoggedAsAnErrorAsync`              | Fact   | A cancellation while sending propagates and is not logged as an error.                  |

### EnabledByFlagAuditTests

`Jube.Test.Audit.Workers.Helpers.EnabledByFlagAuditTests` — 2 tests. Category: Unit.

| Test                                                                                      | Kind   | Verifies                                                                                                  |
|-------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------|
| `RetentionPurgeRunsOnlyWhenItsFlagSpellsTrue`                                             | Theory | Retention purge runs only when its flag spells true.                                                      |
| `ErasureExecutionRunsUnlessItsFlagIsSpelledOtherwiseAndAnEmptyValueTakesTheDefaultOfTrue` | Theory | Erasure execution runs unless its flag is spelled otherwise and an empty value takes the default of true. |

### JobWakeSignalAuditTests

`Jube.Test.Audit.Workers.Helpers.JobWakeSignalAuditTests` — 2 tests. Category: Unit.

| Test                                                           | Kind | Verifies                                                          |
|----------------------------------------------------------------|------|-------------------------------------------------------------------|
| `SignalsGivenBeforeAnyWaiterCollapseIntoOneImmediateWakeAsync` | Fact | Signals given before any waiter collapse into one immediate wake. |
| `APendingSignalWithACancelledTokenThrowsInsteadOfWakingAsync`  | Fact | A pending signal with a cancelled token throws instead of waking. |

### NotificationDestinationValidityAuditTests

`Jube.Test.Audit.Workers.Helpers.NotificationDestinationValidityAuditTests` — 2 tests. Category: Unit.

| Test                                                            | Kind   | Verifies                                                                    |
|-----------------------------------------------------------------|--------|-----------------------------------------------------------------------------|
| `AnEmailDestinationIsValidOnlyWhenItParsesAsOneOrMoreAddresses` | Theory | An email destination is valid only when it parses as one or more addresses. |
| `APhoneDestinationNeedsAsciiDigitsAndOnlyPhonePunctuation`      | Theory | A phone destination needs ascii digits and only phone punctuation.          |

### RespMessageQueueEachAuditTests

`Jube.Test.Audit.Workers.Helpers.RespMessageQueueEachAuditTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                          | Kind | Verifies                                                                                                |
|-----------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------|
| `ATransientFailureMidBatchReturnsTheWholeBatchInOrderAndRedeliversItemsBeforeTheFailureAsync` | Fact | A transient failure mid batch returns the whole batch in order and redelivers items before the failure. |
| `APermanentItemIsDeadLetteredWithItsOwnBodyAndTheRestOfTheBatchIsProcessedOnceAsync`          | Fact | A permanent item is dead lettered with its own body and the rest of the batch is processed once.        |
| `AnUnreadableBodyBetweenTwoGoodOnesDoesNotMisalignTheBodyOfALaterDeadLetterAsync`             | Fact | An unreadable body between two good ones does not misalign the body of a later dead letter.             |

### RespMessageQueueFailureAuditTests

`Jube.Test.Audit.Workers.Helpers.RespMessageQueueFailureAuditTests` — 6 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                                |
|---------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------|
| `OnlyAClientErrorOtherThanTimeoutOrTooManyRequestsIsAPermanentHttpStatus` | Theory | Only a client error other than timeout or too many requests is a permanent http status. |
| `AGoneStatusTwoLevelsDeepIsADestinationRejectionAndOneWithNoStatusIsNot`  | Fact   | A gone status two levels deep is a destination rejection and one with no status is not. |
| `APostgresStateMapsToItsDeadLetterReason`                                 | Theory | A postgres state maps to its dead letter reason.                                        |
| `ATransientPostgresStateIsNotPermanent`                                   | Theory | A transient postgres state is not permanent.                                            |
| `AnExplicitPermanentExceptionKeepsItsReasonEvenWhenItWrapsAPostgresError` | Fact   | An explicit permanent exception keeps its reason even when it wraps a postgres error.   |
| `AMessagePackFailureIsUndeserialisableAndAPlainTimeoutIsTransient`        | Fact   | A message pack failure is undeserialisable and a plain timeout is transient.            |

### RespMessageQueueRelayHoldAuditTests

`Jube.Test.Audit.Workers.Helpers.RespMessageQueueRelayHoldAuditTests` — 1 test. Category: Service. Collection: PlatformHoldGate.

| Test                                                                                | Kind | Verifies                                                                                      |
|-------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `AHoldLandingMidStreamStopsNewWorkAndALaterReleaseDrainsEverythingOnceInOrderAsync` | Fact | A hold landing mid stream stops new work and a later release drains everything once in order. |

### ThrottledLoggerAuditTests

`Jube.Test.Audit.Workers.Helpers.ThrottledLoggerAuditTests` — 2 tests. Category: Unit.

| Test                                                               | Kind | Verifies                                                                       |
|--------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `ALineIsWrittenOncePerIntervalAndTheNextCarriesTheSuppressedCount` | Fact | A line is written once per interval and the next carries the suppressed count. |
| `ADisabledWarnLevelStillReportsTheDecisionButWritesNothing`        | Fact | A disabled warn level still reports the decision but writes nothing.           |

### ActivationWatcherQueueWorkAuditTests

`Jube.Test.Audit.Workers.QueueWork.ActivationWatcherQueueWorkAuditTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                                    | Kind | Verifies                                                                                        |
|-----------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------|
| `AQueuedWatcherMessageIsInsertedAsOneRowWithEveryColumnAndNothingIsDeadLetteredAsync`   | Fact | A queued watcher message is inserted as one row with every column and nothing is dead lettered. |
| `ABatchRetriedAfterATransientFailureMidBatchInsertsEachRowExactlyOnceAsync`             | Fact | A batch retried after a transient failure mid batch inserts each row exactly once.              |
| `TwoConsumersOfOneMessageInsertItInExactlyOneHostAsync`                                 | Fact | Two consumers of one message insert it in exactly one host.                                     |
| `AMessageProcessedByAHostThatDiesBeforeAcknowledgingIsInsertedOnceAfterRedeliveryAsync` | Fact | A message processed by a host that dies before acknowledging is inserted once after redelivery. |

### ProcessQueueWorkAuditTests

`Jube.Test.Audit.Workers.QueueWork.ProcessQueueWorkAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                               | Kind | Verifies                                                                                   |
|------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `AProcessMessageRedeliveredAfterTheHostDiedIsWrittenOnceAndNeverDeadLetteredAsync` | Fact | A process message redelivered after the host died is written once and never dead lettered. |

### TagQueueWorkAuditTests

`Jube.Test.Audit.Workers.QueueWork.TagQueueWorkAuditTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                   | Kind | Verifies                                                                       |
|------------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `ATagMessageUpdatesTheArchiveJsonTheCaseJsonAndTheArchiveTagRowsAsync` | Fact | A tag message updates the archive json the case json and the archive tag rows. |
| `ATagDeliveredTwiceLeavesEachTagOnceAndNothingDeadLetteredAsync`       | Fact | A tag delivered twice leaves each tag once and nothing dead lettered.          |
| `TwoConsumersOfOneTagMessageTagItInExactlyOneHostAsync`                | Fact | Two consumers of one tag message tag it in exactly one host.                   |

### ReplayFieldConverterMasterCastAuditTests

`Jube.Test.Audit.Workers.Reprocessing.ReplayFieldConverterMasterCastAuditTests` — 8 tests. Category: Unit.

| Test                                                             | Kind   | Verifies                                                                     |
|------------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `ATextFieldKeepsTheTextOfTheJsonToken`                           | Theory | A text field keeps the text of the json token.                               |
| `AnIntegerFieldIsParsedLikeTheMasterIntCast`                     | Theory | An integer field is parsed like the master int cast.                         |
| `ADoubleFieldIsParsedLikeTheMasterFloatCast`                     | Theory | A double field is parsed like the master float cast.                         |
| `ALatitudeAndLongitudeAreDoubles`                                | Theory | A latitude and longitude are doubles.                                        |
| `ADateFieldAcceptsBothSpellingsOfATimestamp`                     | Theory | A date field accepts both spellings of a timestamp.                          |
| `ABooleanFieldAcceptsTheSpellingsPostgresBooleanCastAccepts`     | Theory | A boolean field accepts the spellings postgres boolean cast accepts.         |
| `ANullTokenIsSkippedAndAddsNoKeyForEveryDataType`                | Theory | A null token is skipped and adds no key for every data type.                 |
| `AValueTheMasterCastWouldRejectIsReportedAsFailedAndAddsNothing` | Theory | A value the master cast would reject is reported as failed and adds nothing. |

### ReplayPayloadBuilderDataTypeAuditTests

`Jube.Test.Audit.Workers.Reprocessing.ReplayPayloadBuilderDataTypeAuditTests` — 1 test. Category: Unit.

| Test                                                         | Kind   | Verifies                                                               |
|--------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `APropertyTypeMapsToItsPayloadDataTypeWithNullableUnwrapped` | Theory | A property type maps to its payload data type with nullable unwrapped. |

### RespMessageQueueEnumAuditTests

`Jube.Test.Audit.Workers.RespMessageQueue.RespMessageQueueEnumAuditTests` — 4 tests. Category: Unit.

| Test                                                 | Kind   | Verifies                                                     |
|------------------------------------------------------|--------|--------------------------------------------------------------|
| `EveryQueueNameKeepsItsStoredIdentifier`             | Theory | Every queue name keeps its stored identifier.                |
| `TheQueueNamesAreExactlyTheTenKnownMembers`          | Fact   | The queue names are exactly the ten known members.           |
| `EveryDeadLetterReasonKeepsItsStoredIdentifier`      | Theory | Every dead letter reason keeps its stored identifier.        |
| `TheDeadLetterReasonsAreExactlyTheEightKnownMembers` | Fact   | The dead letter reasons are exactly the eight known members. |

### RespMessageQueueIsolationAuditTests

`Jube.Test.Audit.Workers.RespMessageQueue.RespMessageQueueIsolationAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                | Kind | Verifies                                                                 |
|---------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `OwnersOfDifferentTenantsAndModelsOnlyEverSeeTheirOwnMessagesAsync` | Fact | Owners of different tenants and models only ever see their own messages. |

### RespMessageQueueKeysAuditTests

`Jube.Test.Audit.Workers.RespMessageQueue.RespMessageQueueKeysAuditTests` — 5 tests. Category: Unit.

| Test                                                               | Kind   | Verifies                                                                      |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `ATenantOnlyOwnerAndAModelOwnerHaveTheExactDocumentedListKeys`     | Fact   | A tenant only owner and a model owner have the exact documented list keys.    |
| `NoTenantOnlyKeyEverEqualsAModelOwnerKeyForAnyQueueName`           | Fact   | No tenant only key ever equals a model owner key for any queue name.          |
| `TheSameTenantAndModelAreIsolatedFromAnotherTenantAndAnotherModel` | Theory | The same tenant and model are isolated from another tenant and another model. |
| `AProcessingKeyParsesBackToItsListKeyAndConsumer`                  | Fact   | A processing key parses back to its list key and consumer.                    |
| `AMalformedProcessingKeyIsRejected`                                | Theory | A malformed processing key is rejected.                                       |
