---
layout: default
title: Cache and Redis
nav_order: 12
parent: Testing
grand_parent: Developers
---

# Cache and Redis

Tests of the cache layer: Redis serialisation, callbacks, observability and cache-backed lookups used by the engine.

## General

### CacheServiceSentinelEventTests

`Jube.Test.Cache.CacheServiceSentinelEventTests` — 1 test. Category: Unit. Collection: JubeCache.

| Test                                             | Kind | Verifies                                               |
|--------------------------------------------------|------|--------------------------------------------------------|
| `HandleSentinelEventCapturesEventAndLogsWarning` | Fact | Handle sentinel event captures event and logs warning. |

### CacheServiceReconnectTests

`Jube.Test.Cache.CacheServiceReconnectTests` — 7 tests. Category: Service. Collection: JubeCache.

| Test                                                                                | Kind | Verifies                                                                                                                                             |
|-------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ReconnectingToTheStringItAlreadyHasIsANoOpAsync`                                   | Fact | Reconnecting to the string the service already has is a no-op and keeps the same connection.                                                         |
| `AFailedConnectKeepsTheOldConnectionAndLogsNothingOfTheConnectionStringAsync`       | Fact | A failed connect keeps the old connection working, logs one error that carries no part of the connection string and is tried again on the next call. |
| `ASuccessfulReconnectMovesTheDatabaseTheCallersHoldAndClosesTheOldMultiplexerAsync` | Fact | A successful reconnect moves the database object the callers already hold onto the new multiplexer and closes the old multiplexer.                   |
| `TwoConcurrentReconnectsToTheSameStringSwitchOnceAsync`                             | Fact | Concurrent reconnects to the same string switch once and the others are no-ops.                                                                      |
| `ConcurrentReconnectsToDifferentStringsAreSerialisedAndEachSwitchesAsync`           | Fact | Concurrent reconnects to different strings are serialised and each one switches.                                                                     |
| `EachReconnectReadsTheConnectTimeSettingsAgainAsync`                                | Fact | Each reconnect reads the connect time settings again.                                                                                                |
| `ReconnectingToNothingIsRefusedAsync`                                               | Fact | Reconnecting to an empty connection string is refused.                                                                                               |

### RespConnectionHolderTests

`Jube.Test.ResilientRespConnection.RespConnectionHolderTests` — 7 tests. Category: Unit.

| Test                                                          | Kind | Verifies                                                                                                               |
|---------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------|
| `TheHolderStartsOnTheConnectionItWasGiven`                    | Fact | The holder starts on the connection it was given and has no subscriptions.                                             |
| `AHolderRefusesANullConnection`                               | Fact | A holder refuses a null connection.                                                                                    |
| `ASwapIsVisibleToReadersAndReturnsThePreviousConnectionAsync` | Fact | A swap is visible to readers and returns the previous connection.                                                      |
| `ASwapToNothingIsRefusedAndTheCurrentConnectionKeptAsync`     | Fact | A swap to nothing is refused and the current connection kept.                                                          |
| `ReadersDuringManySwapsAlwaysSeeAWholeConnectionAsync`        | Fact | Readers during many swaps always see a whole connection and never a mix of two.                                        |
| `ConcurrentSwapsLeaveExactlyOneOfTheConnectionsCurrentAsync`  | Fact | Concurrent swaps leave exactly one of the connections current and hand back a different previous connection each time. |
| `AConnectionBuiltWithASentinelKeepsItsServiceName`            | Fact | A connection built with a Sentinel multiplexer keeps its service name.                                                 |

### RespConnectionHolderSubscriptionTests

`Jube.Test.ResilientRespConnection.RespConnectionHolderSubscriptionTests` — 3 tests. Category: Service.

| Test                                                                              | Kind | Verifies                                                                                               |
|-----------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `ASubscriptionTakenBeforeASwapKeepsDeliveringOnTheNewConnectionAsync`             | Fact | A subscription taken before a swap keeps delivering on the new connection after the old one is closed. |
| `ADisposedSubscriptionIsNotCarriedAcrossASwapAsync`                               | Fact | A disposed subscription is not carried across a swap.                                                  |
| `ASwapOntoAnUnreachableConnectionIsRefusedAndTheOldOneKeepsItsSubscriptionsAsync` | Fact | A swap onto an unreachable connection is refused and the old one keeps its subscriptions.              |

### CacheServiceTests

`Jube.Test.Cache.CacheServiceTests` — 8 tests. Category: Unit. Collection: JubeCache.

| Test                                                                                         | Kind | Verifies                                                                                                |
|----------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------|
| `HandleConnectionFailedIncrementsCounterCapturesEventAndLogsError`                           | Fact | Handle connection failed increments counter captures event and logs error.                              |
| `HandleConnectionRestoredIncrementsCounterCapturesEventAndLogsWarning`                       | Fact | Handle connection restored increments counter captures event and logs warning.                          |
| `HandleErrorMessageIncrementsCounterCapturesEventAndLogsError`                               | Fact | Handle error message increments counter captures event and logs error.                                  |
| `HandleInternalErrorIncrementsCounterCapturesEventAndLogsError`                              | Fact | Handle internal error increments counter captures event and logs error.                                 |
| `HandleConfigurationChangedIncrementsCounterCapturesEventAndLogsWarning`                     | Fact | Handle configuration changed increments counter captures event and logs warning.                        |
| `HandleConfigurationChangedBroadcastIncrementsCounterCapturesEventAndLogsWarning`            | Fact | Handle configuration changed broadcast increments counter captures event and logs warning.              |
| `TheRateLimitCounterStaysInTheRespServerAndExpiresEvenWhenHashesAreOffloadedToPostgresAsync` | Fact | The rate limit counter stays in the resp server and expires even when hashes are offloaded to postgres. |
| `ConnectionFailedAndRestoredRaiseTheFailureSignal`                                           | Fact | Connection failed and restored raise the failure signal.                                                |

### RespConnectionDiagnosticsCountersTests

`Jube.Test.Cache.RespConnectionDiagnosticsCountersTests` — 3 tests. Category: Unit. Collection: JubeCache.

| Test                                           | Kind | Verifies                                           |
|------------------------------------------------|------|----------------------------------------------------|
| `TakeSnapshotReflectsEachCounterIndependently` | Fact | Take snapshot reflects each counter independently. |
| `TakeSnapshotResetsAllCountersToZero`          | Fact | Take snapshot resets all counters to zero.         |
| `FreshInstanceStartsAtZero`                    | Fact | Fresh instance starts at zero.                     |

### RespConnectionEventCaptureTests

`Jube.Test.Cache.RespConnectionEventCaptureTests` — 3 tests. Category: Unit. Collection: JubeCache.

| Test                                                         | Kind | Verifies                                                               |
|--------------------------------------------------------------|------|------------------------------------------------------------------------|
| `EnqueueThenDrainAllReturnsRecordsInOrderAndEmptiesTheQueue` | Fact | Enqueue then drain all returns records in order and empties the queue. |
| `TakeDroppedCountResetsToZeroAfterReading`                   | Fact | Take dropped count resets to zero after reading.                       |
| `EnqueueBeyondTheCapDropsInsteadOfGrowingTheQueueUnbounded`  | Fact | Enqueue beyond the cap drops instead of growing the queue unbounded.   |

### RespReconnectRetryPolicyTests

`Jube.Test.Cache.RespReconnectRetryPolicyTests` — 4 tests. Category: Unit. Collection: JubeCache.

| Test                                                                      | Kind | Verifies                                                                           |
|---------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `ShouldRetryDelegatesToInnerPolicyAndForwardsArguments`                   | Fact | Should retry delegates to inner policy and forwards arguments.                     |
| `ShouldRetryReturnsFalseWithoutEnqueueingAnEventWhenInnerPolicyDeclines`  | Fact | Should retry returns false without enqueueing an event when inner policy declines. |
| `ShouldRetryEnqueuesAReconnectRetryEventWhenInnerPolicyAgrees`            | Fact | Should retry enqueues a reconnect retry event when inner policy agrees.            |
| `ShouldRetryReportsTransactionsImpactedFromCacheDiagnosticsInFlightCount` | Fact | Should retry reports transactions impacted from cache diagnostics in flight count. |

### RespSentinelEventCaptureTests

`Jube.Test.Cache.RespSentinelEventCaptureTests` — 3 tests. Category: Unit. Collection: JubeCache.

| Test                                                         | Kind | Verifies                                                               |
|--------------------------------------------------------------|------|------------------------------------------------------------------------|
| `EnqueueThenDrainAllReturnsRecordsInOrderAndEmptiesTheQueue` | Fact | Enqueue then drain all returns records in order and empties the queue. |
| `TakeDroppedCountResetsToZeroAfterReading`                   | Fact | Take dropped count resets to zero after reading.                       |
| `EnqueueBeyondTheCapDropsInsteadOfGrowingTheQueueUnbounded`  | Fact | Enqueue beyond the cap drops instead of growing the queue unbounded.   |

## Observability

### CacheCallCountersTests

`Jube.Test.Cache.Observability.CacheCallCountersTests` — 4 tests. Category: Unit. Collection: JubeCache.

| Test                                                              | Kind | Verifies                                                                    |
|-------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `RecordAccumulatesCountTotalMinAndMaxForOneCall`                  | Fact | Record accumulates count total min and max for one call.                    |
| `TakeSnapshotResetsCountersButKeepsTheAccumulatorForTheNextCycle` | Fact | Take snapshot resets counters but keeps the accumulator for the next cycle. |
| `TakeSnapshotOmitsCallsWithZeroCount`                             | Fact | Take snapshot omits calls with zero count.                                  |
| `RecordUnderConcurrentLoadProducesExactAggregatesAsync`           | Fact | Record under concurrent load produces exact aggregates.                     |

### CacheDiagnosticsTests

`Jube.Test.Cache.Observability.CacheDiagnosticsTests` — 6 tests. Category: Unit. Collection: JubeCache.

| Test                                                                        | Kind | Verifies                                                                          |
|-----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `RecordAsyncOfTReturnsFuncResultAndRecordsOneCallAsync`                     | Fact | Record async of t returns func result and records one call.                       |
| `RecordAsyncVoidRecordsOneCallAsync`                                        | Fact | Record async void records one call.                                               |
| `RecordOfTReturnsFuncResultAndRecordsOneCall`                               | Fact | Record of t returns func result and records one call.                             |
| `RecordWithTimeSpanRecordsOneCallWithTheGivenDuration`                      | Fact | Record with time span records one call with the given duration.                   |
| `InFlightCallCountIncrementsWhileAsyncCallIsPendingAndDecrementsAfterAsync` | Fact | In flight call count increments while async call is pending and decrements after. |
| `InFlightCallCountDecrementsEvenWhenTheDelegateThrowsAsync`                 | Fact | In flight call count decrements even when the delegate throws.                    |

## Redis

### CacheAbstractionRepositoryTests

`Jube.Test.Cache.Resp.CacheAbstractionRepositoryTests` — 6 tests. Category: Unit. Collection: JubeCache.

| Test                                                                       | Kind | Verifies                                                                           |
|----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `UpsertThenGetPreferReplicaReturnsStoredValueAsync`                        | Fact | Upsert then get prefer replica returns stored value.                               |
| `GetPreferReplicaOnMissingKeyReturnsNullAsync`                             | Fact | Get prefer replica on missing key returns null.                                    |
| `DeleteRemovesTheStoredValueAsync`                                         | Fact | Delete removes the stored value.                                                   |
| `UpsertUsesDocumentedAbstractionKeyFormatAsync`                            | Fact | Upsert uses documented abstraction key format.                                     |
| `GetAsyncGroupsBySearchKeyAndSearchValueAndReturnsZeroForMissingRuleAsync` | Fact | Get async groups by search key and search value and returns zero for missing rule. |
| `GetAsyncWhenOneGroupFailsStillReturnsOtherGroupsAsync`                    | Fact | Get async when one group fails still returns other groups.                         |

### CacheCallbackPublishSubscribeTests

`Jube.Test.Cache.Resp.CacheCallbackPublishSubscribeTests` — 18 tests. Category: Unit. Collection: JubeCache.

| Test                                                                                       | Kind | Verifies                                                                                                  |
|--------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------|
| `AddToDictionaryFromSubscriptionWithSelfOriginChannelIsIgnored`                            | Fact | Add to dictionary from subscription with self origin channel is ignored.                                  |
| `AddToDictionaryFromSubscriptionWithOtherOriginChannelAddsToCallbacks`                     | Fact | Add to dictionary from subscription with other origin channel adds to callbacks.                          |
| `AddToDictionaryFromSubscriptionWithTooFewChannelSegmentsIsCaughtAndLogged`                | Fact | Add to dictionary from subscription with too few channel segments is caught and logged.                   |
| `AddToDictionaryFromSubscriptionWithUnparsableGuidIsCaughtAndLogged`                       | Fact | Add to dictionary from subscription with unparsable guid is caught and logged.                            |
| `RemoveFromDictionaryFromSubscriptionWithSelfOriginChannelIsIgnored`                       | Fact | Remove from dictionary from subscription with self origin channel is ignored.                             |
| `RemoveFromDictionaryFromSubscriptionWithOtherOriginChannelRemovesFromCallbacks`           | Fact | Remove from dictionary from subscription with other origin channel removes from callbacks.                |
| `RemoveFromDictionaryFromSubscriptionWithUnparsableValueIsCaughtAndLogged`                 | Fact | Remove from dictionary from subscription with unparsable value is caught and logged.                      |
| `AddToDictionaryForNewGuidCreatesAnAlreadyCompletedTaskCompletionSource`                   | Fact | Add to dictionary for new guid creates an already completed task completion source.                       |
| `AddToDictionaryForExistingPendingTaskCompletionSourceCompletesTheSameInstance`            | Fact | Add to dictionary for existing pending task completion source completes the same instance.                |
| `SweepExpiredCallbacksRemovesOnlyCompletedEntriesOlderThanThreshold`                       | Fact | Sweep expired callbacks removes only completed entries older than threshold.                              |
| `SweepExpiredCallbacksWithNoEntriesDoesNothing`                                            | Fact | Sweep expired callbacks with no entries does nothing.                                                     |
| `SweepExpiredCallbacksDoesNotTouchAPendingCallbackOnItsFirstObservation`                   | Fact | Sweep expired callbacks does not touch a pending callback on its first observation.                       |
| `SweepExpiredCallbacksFaultsAndRemovesAPendingCallbackOnceItHasNeverArrivedPastItsTimeout` | Fact | Sweep expired callbacks faults and removes a pending callback once it has never arrived past its timeout. |
| `SweepExpiredCallbacksDoesNotFaultAPendingCallbackStillWithinItsTimeout`                   | Fact | Sweep expired callbacks does not fault a pending callback still within its timeout.                       |
| `SweepExpiredCallbacksIgnoresAPendingEntryThatIsSubsequentlyRemovedBeforeItExpires`        | Fact | Sweep expired callbacks ignores a pending entry that is subsequently removed before it expires.           |
| `PublishAsyncAddsToCallbacksAndPublishesToCallbackSetChannelAsync`                         | Fact | Publish async adds to callbacks and publishes to callback set channel.                                    |
| `DeleteAsyncRemovesFromCallbacksAndPublishesToCallbackRemoveChannelAsync`                  | Fact | Delete async removes from callbacks and publishes to callback remove channel.                             |
| `PublishAsyncSwallowsExceptionsAndLogsThemInsteadAsync`                                    | Fact | Publish async swallows exceptions and logs them instead.                                                  |

### CacheCallbackContentTypeTests

`Jube.Test.Cache.Resp.CacheCallbackContentTypeTests` — 9 tests. Category: Unit. Collection: JubeCache.

| Test                                                                           | Kind   | Verifies                                                                               |
|--------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `ACallbackIsJsonByDefault`                                                     | Fact   | A callback is json by default.                                                         |
| `APublishWithNoContentTypeKeepsTheOriginalChannelShapeAndJsonAsync`            | Fact   | A publish with no content type keeps the original channel shape and json.              |
| `AnExplicitJsonContentTypeAlsoKeepsTheOriginalChannelShapeAsync`               | Fact   | An explicit json content type also keeps the original channel shape.                   |
| `AnXmlContentTypeIsStoredLocallyAndAppendedEscapedToTheChannelAsync`           | Fact   | An xml content type is stored locally and appended escaped to the channel.             |
| `AChannelFromAnotherInstanceCarriesTheContentTypeAcrossTheClusterIntactAsync`  | Theory | A channel from another instance carries the content type across the cluster intact.    |
| `AChannelWithoutAContentTypeSegmentFromAnOlderNodeIsTreatedAsJsonAsync`        | Fact   | A channel without a content type segment from an older node is treated as json.        |
| `AnEmptyContentTypeSegmentIsTreatedAsJsonAsync`                                | Fact   | An empty content type segment is treated as json.                                      |
| `ATypeWithColonsAndGlobCharactersCannotBreakTheChannelFieldsOrThePatternAsync` | Fact   | A type with colons and glob characters cannot break the channel fields or the pattern. |
| `TheRemoveChannelIsUnaffectedByContentTypeAsync`                               | Fact   | The remove channel is unaffected by content type.                                      |

### CachePayloadLatestRepositoryDeleteByReferenceDateAsyncPostgresBackedTests

`Jube.Test.Cache.Resp.CachePayloadLatestRepositoryDeleteByReferenceDateAsyncPostgresBackedTests` — 1 test. Category:
Service. Collection: Database.

| Test                                                                                                                         | Kind | Verifies                                                                                                                                                                                                                                                   |
|------------------------------------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `DeleteByReferenceDateAsyncAppliesAPerSearchKeyOverrideAndFallsBackToTheGlobalThresholdAndPersistsTheRealReferenceDateAsync` | Fact | Pruning by reference date removes an expired entry under its search key's own retention interval, falls back to the global threshold for a search key with no override, and records the real reference date on each removal batch rather than a threshold. |

### CachePayloadLatestRepositoryIntervalTests

`Jube.Test.Cache.Resp.CachePayloadLatestRepositoryIntervalTests` — 5 tests. Category: Unit. Collection: JubeCache.

| Test                                                          | Kind   | Verifies                                                              |
|---------------------------------------------------------------|--------|-----------------------------------------------------------------------|
| `EachRecognisedIntervalSubtractsFromReferenceDate`            | Theory | Each recognised interval subtracts from reference date.               |
| `SecondsIntervalSupportsVeryShortRetentionWindows`            | Fact   | Seconds interval supports very short retention windows.               |
| `UnrecognisedIntervalFallsBackToDays`                         | Fact   | Unrecognised interval falls back to days.                             |
| `ZeroIntervalValueReturnsReferenceDateUnchanged`              | Fact   | Zero interval value returns reference date unchanged.                 |
| `NegativeIntervalValuePushesTheThresholdIntoTheFutureInstead` | Fact   | Negative interval value pushes the threshold into the future instead. |

### CachePayloadLatestRepositoryTests

`Jube.Test.Cache.Resp.CachePayloadLatestRepositoryTests` — 9 tests. Category: Unit. Collection: JubeCache.

| Test                                                                                       | Kind | Verifies                                                                                           |
|--------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------|
| `UpsertAsyncWithoutPayloadWritesPayloadLatestHashReferenceDateLatestHashAndSortedSetAsync` | Fact | Upsert async without payload writes payload latest hash reference date latest hash and sorted set. |
| `UpsertAsyncWithPayloadUsesKeyIncludingInstanceEntryGuidAndLeavesFieldUnsetAsync`          | Fact | Upsert async with payload uses key including instance entry guid and leaves field unset.           |
| `GetDistinctKeysPreferReplicaAsyncWithNoDateFilterReturnsAllFieldNamesAsync`               | Fact | Get distinct keys prefer replica async with no date filter returns all field names.                |
| `GetDistinctKeysPreferReplicaAsyncWithDateBeforeFiltersOutNewerEntriesAsync`               | Fact | Get distinct keys prefer replica async with date before filters out newer entries.                 |
| `GetDistinctKeysPreferReplicaAsyncWithDateRangeFiltersToWindowAsync`                       | Fact | Get distinct keys prefer replica async with date range filters to window.                          |
| `UpsertAsyncWritesAKeyThatGetDistinctKeysPreferReplicaAsyncCanFindAsync`                   | Fact | Upsert async writes a key that get distinct keys prefer replica async can find.                    |
| `BatchSortedSetRemoveAsyncRemovesAllValuesAcrossMultipleThousandEntryBatchesAsync`         | Fact | Batch sorted set remove async removes all values across multiple thousand entry batches.           |
| `BatchHashDeleteAsyncDeletesAllFieldsAcrossMultipleThousandEntryBatchesAsync`              | Fact | Batch hash delete async deletes all fields across multiple thousand entry batches.                 |
| `AggregateResponseTimesForBulkInsertGroupsByTaskTypeAndSumsComputeTime`                    | Fact | Aggregate response times for bulk insert groups by task type and sums compute time.                |

### CachePayloadRepositoryLocalCacheTests

`Jube.Test.Cache.Resp.CachePayloadRepositoryLocalCacheTests` — 13 tests. Category: Unit. Collection: JubeCache.

| Test                                                                              | Kind | Verifies                                                                                          |
|-----------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `ClearingTheLocalCacheEmptiesEveryEntryAndTheKeyEntries`                          | Fact | Clearing the local cache empties every entry and forgets the key entries.                         |
| `CheckThatTheEventDidNotComeFromThisHostReturnsTrueOnlyWhenBothHostAndGuidMatch`  | Fact | Check that the event did not come from this host returns true only when both host and guid match. |
| `HandleHashSetMessageIgnoresMessageThatOriginatedFromThisInstance`                | Fact | Handle hash set message ignores message that originated from this instance.                       |
| `HandleHashSetMessageFromAnotherInstanceAddsToLocalCache`                         | Fact | Handle hash set message from another instance adds to local cache.                                |
| `HandleHashRemoveMessageIgnoresMessageThatOriginatedFromThisInstance`             | Fact | Handle hash remove message ignores message that originated from this instance.                    |
| `HandleHashRemoveMessageFromAnotherInstanceRemovesFromLocalCache`                 | Fact | Handle hash remove message from another instance removes from local cache.                        |
| `DeleteFromLocalCacheSubscriptionBranchCountsOnceOnAHitAndDoesNotIncrementMiss`   | Fact | Delete from local cache subscription branch counts once on a hit and does not increment miss.     |
| `DeleteFromLocalCacheSubscriptionBranchCountsOnceAndIncrementsMissOnAMiss`        | Fact | Delete from local cache subscription branch counts once and increments miss on a miss.            |
| `DeleteFromLocalCacheNonSubscriptionBranchDoesNotIncrementHashRemoveMissOnAHit`   | Fact | Delete from local cache non subscription branch does not increment hash remove miss on a hit.     |
| `DeleteFromLocalCacheNonSubscriptionBranchIncrementsHashRemoveMissOnAGenuineMiss` | Fact | Delete from local cache non subscription branch increments hash remove miss on a genuine miss.    |
| `DeleteFromLocalCacheDoesNothingWhenLocalCacheIsDisabled`                         | Fact | Delete from local cache does nothing when local cache is disabled.                                |
| `GetPayloadBatchAsyncPrefersLocalCacheAndFallsBackToRespOnMissAsync`              | Fact | Get payload batch async prefers local cache and falls back to redis on miss.                      |
| `GetPayloadBatchAsyncAlwaysGoesToRespWhenLocalCacheDisabledAsync`                 | Fact | Get payload batch async always goes to redis when local cache disabled.                           |

### CachePayloadRepositoryFillTests

`Jube.Test.Cache.Resp.CachePayloadRepositoryFillTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                | Kind | Verifies                                                                   |
|---------------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `TheStartupFillStoresEachPayloadUnderTheKeyThatALookupAsksForAsync` | Fact | The startup fill stores each payload under the key that a lookup asks for. |

### CachePayloadRepositoryTests

`Jube.Test.Cache.Resp.CachePayloadRepositoryTests` — 11 tests. Category: Unit. Collection: JubeCache.

| Test                                                                            | Kind | Verifies                                                                             |
|---------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `InsertAsyncWritesPayloadHashAndReferenceDateSortedSetAsync`                    | Fact | Insert async writes payload hash and reference date sorted set.                      |
| `InsertAsyncWithPublishSubscribeDisabledPublishesNothingAsync`                  | Fact | Insert async with publish subscribe disabled publishes nothing.                      |
| `InsertAsyncWithStorePayloadCountsAndBytesIncrementsCountersAsync`              | Fact | Insert async with store payload counts and bytes increments counters.                |
| `UpsertAsyncSwallowsExceptionsAndLogsAsync`                                     | Fact | Upsert async swallows exceptions and logs.                                           |
| `GetSortedSetKeysAsyncTouchesLruJournalAndExcludesGivenGuidAsync`               | Fact | Get sorted set keys async touches lru journal and excludes given guid.               |
| `InsertPayloadJournalAndLedgerAsyncWritesExpectedKeysAsync`                     | Fact | Insert payload journal and ledger async writes expected keys.                        |
| `PurgeExpiredLruJournalEntriesAsyncRemovesOnlyEntriesOlderThanMaxAgeAsync`      | Fact | Purge expired lru journal entries async removes only entries older than max age.     |
| `AggregateResponseTimesForBulkInsertGroupsByTaskTypeAndSumsComputeTime`         | Fact | Aggregate response times for bulk insert groups by task type and sums compute time.  |
| `BatchSortedSetRemoveAsyncRemovesAllValuesAcrossMultipleBatchesAsync`           | Fact | Batch sorted set remove async removes all values across multiple batches.            |
| `CleanupIdempotencyAsyncRemovesJournalEntryOnceUnderlyingSetIsEmptyAsync`       | Fact | Cleanup idempotency async removes journal entry once underlying set is empty.        |
| `CleanupIdempotencyAsyncKeepsJournalEntryWhenUnderlyingSetStillHasMembersAsync` | Fact | Cleanup idempotency async keeps journal entry when underlying set still has members. |

### CacheRateLimitRepositoryTests

`Jube.Test.Cache.Resp.CacheRateLimitRepositoryTests` — 5 tests. Category: Unit. Collection: JubeCache.

| Test                                                                     | Kind | Verifies                                                                      |
|--------------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `EachCallIncrementsAndReturnsTheRunningCountAsync`                       | Fact | Each call increments and returns the running count.                           |
| `DifferentSourceKeysAreCountedIndependentlyAsync`                        | Fact | Different source keys are counted independently.                              |
| `DifferentRateLimitNamesAreCountedIndependentlyForTheSameSourceKeyAsync` | Fact | Different rate limit names are counted independently for the same source key. |
| `TheKeyIsExpiredOnceOnTheFirstIncrementOnlyAsync`                        | Fact | The key is expired once on the first increment only.                          |
| `AnExceptionFromRespIsSwallowedAndTreatedAsNotExceededAsync`             | Fact | An exception from redis is swallowed and treated as not exceeded.             |

### CacheReferenceDateRepositoryTests

`Jube.Test.Cache.Resp.CacheReferenceDateRepositoryTests` — 5 tests. Category: Unit. Collection: JubeCache.

| Test                                                              | Kind | Verifies                                                              |
|-------------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `UpsertThenGetReferenceDateRoundTripsToMillisecondPrecisionAsync` | Fact | Upsert then get reference date round trips to millisecond precision.  |
| `UpsertUsesDocumentedReferenceDateKeyFormatAsync`                 | Fact | Upsert uses documented reference date key format.                     |
| `GetReferenceDateOnGenuineCacheMissReturnsNullAsync`              | Fact | Get reference date on genuine cache miss returns null.                |
| `GetReferenceDatePreferReplicaOnGenuineCacheMissReturnsNullAsync` | Fact | Get reference date prefer replica on genuine cache miss returns null. |
| `UpsertOverwritesPreviousReferenceDateForSameModelAsync`          | Fact | Upsert overwrites previous reference date for same model.             |

### CacheActivationWatcherLastLocationRepositoryTests

`Jube.Test.Cache.Resp.CacheActivationWatcherLastLocationRepositoryTests` — 6 tests. Category: Unit. Collection:
JubeCache.

| Test                                                                         | Kind | Verifies                                                                             |
|------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `TheFirstSightingHasNoPreviousAndTheSecondFindsTheFirstAsync`                | Fact | The first sighting has no previous and the second finds the first.                   |
| `EntitiesTenantsAndKeysDoNotShareALocationAsync`                             | Fact | Entities tenants and keys do not share a location.                                   |
| `TheLocationIsKeptUnderTheDocumentedKeyWithARetentionAsync`                  | Fact | The location is kept under the documented key with a retention.                      |
| `AMalformedStoredValueIsTreatedAsNoPreviousAndIsReplacedAsync`               | Fact | A malformed stored value is treated as no previous and is replaced.                  |
| `AVeryLongKeyValueIsCappedSoTheKeyStaysBoundedAsync`                         | Fact | A very long key value is capped so the key stays bounded.                            |
| `ConcurrentSightingsOfOneEntityEachFindADifferentPreviousSoNoLegIsLostAsync` | Fact | Concurrent sightings of one entity each find a different previous so no leg is lost. |

### CacheSanctionRepositoryTests

`Jube.Test.Cache.Resp.CacheSanctionRepositoryTests` — 7 tests. Category: Unit. Collection: JubeCache.

| Test                                                                                  | Kind | Verifies                                                                                                        |
|---------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------|
| `InsertThenGetRoundTripsValueAndCreatedDateAsync`                                     | Fact | Insert then get round trips value and created date.                                                             |
| `GetOnMissingKeyReturnsNullAsync`                                                     | Fact | Get on missing key returns null.                                                                                |
| `InsertUsesDocumentedSanctionKeyFormatWithSearchStringAndDistanceCompositeFieldAsync` | Fact | Insert uses documented sanction key format with search string and distance composite field.                     |
| `InsertWithNullValueRoundTripsAsNullAsync`                                            | Fact | Insert with null value round trips as null.                                                                     |
| `DifferentDistanceThresholdsForSameStringAreStoredIndependentlyAsync`                 | Fact | Different distance thresholds for same string are stored independently.                                         |
| `DifferentVariantsForSameStringAndDistanceAreStoredIndependentlyAsync`                | Fact | Different check variants (name, aggregation, ratios) for the same string and distance are stored independently. |
| `TheMatchDetailJsonRoundTripsWithTheValueAsync`                                       | Fact | The match detail JSON round-trips with the value and is null when none was stored.                              |

### CacheTtlCounterEntryRepositoryTests

`Jube.Test.Cache.Resp.CacheTtlCounterEntryRepositoryTests` — 7 tests. Category: Unit. Collection: JubeCache.

| Test                                                                               | Kind | Verifies                                                                                  |
|------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `UpsertThenGetAllExpiredReturnsTheEntryOnceReferenceDateHasPassedAsync`            | Fact | Upsert then get all expired returns the entry once reference date has passed.             |
| `GetAllExpiredExcludesEntriesNewerThanTheReferenceDateThresholdAsync`              | Fact | Get all expired excludes entries newer than the reference date threshold.                 |
| `GetAllExpiredCorrectlyMapsDataNameAndDataValueAsync`                              | Fact | Get all expired correctly maps data name and data value.                                  |
| `DeleteRemovesTheEntryFromBothTheCounterHashAndTheExpiryIndexAsync`                | Fact | Delete removes the entry from both the counter hash and the expiry index.                 |
| `GetAggregationSumsOnlyEntriesWithinTheDateRangeAsync`                             | Fact | Get aggregation sums only entries within the date range.                                  |
| `GetAggregationOnNoMatchingEntriesReturnsZeroAsync`                                | Fact | Get aggregation on no matching entries returns zero.                                      |
| `UpsertIncrementsAnExistingEntryAtTheSameReferenceDateInsteadOfDuplicatingItAsync` | Fact | Upsert increments an existing entry at the same reference date instead of duplicating it. |

### RespScanPageSizeTests

`Jube.Test.Cache.Resp.RespScanPageSizeTests` — 3 tests. Category: Unit. Collection: JubeCache.

| Test                                                                      | Kind   | Verifies                                                                                    |
|---------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------|
| `TheTtlCounterAggregationScansWithTheConfiguredPageSizeFromAReplicaAsync` | Fact   | The TTL counter aggregation scans with the configured page size and prefers a replica.      |
| `EveryPayloadLatestScanUsesTheConfiguredPageSizeFromAReplicaAsync`        | Fact   | All four latest payload scans use the configured page size and prefer a replica.            |
| `TheSettingIsReadWithADefaultForAnythingThatIsNotAPositiveWholeNumber`    | Theory | RespScanPageSize defaults to 10000, takes a positive whole number and falls back otherwise. |

### CacheTtlCounterRepositoryTests

`Jube.Test.Cache.Resp.CacheTtlCounterRepositoryTests` — 6 tests. Category: Unit. Collection: JubeCache.

| Test                                                                         | Kind | Verifies                                                                           |
|------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `IncrementThenGetReturnsTheAccumulatedValueAsync`                            | Fact | Increment then get returns the accumulated value.                                  |
| `IncrementUsesDocumentedTtlCounterKeyFormatAsync`                            | Fact | Increment uses documented ttl counter key format.                                  |
| `DecrementToExactlyZeroDeletesTheHashFieldAndReturnsZeroAsync`               | Fact | Decrement to exactly zero deletes the hash field and returns zero.                 |
| `DecrementBelowZeroAlsoClampsToZeroAndDeletesTheHashFieldAsync`              | Fact | Decrement below zero also clamps to zero and deletes the hash field.               |
| `DecrementAboveZeroReturnsTheRemainingValueAndKeepsTheHashFieldAsync`        | Fact | Decrement above zero returns the remaining value and keeps the hash field.         |
| `GetOnANeverIncrementedCounterReturnsZeroDespiteTheInternalCastFailureAsync` | Fact | Get on a never incremented counter returns zero despite the internal cast failure. |

### ResilientRespDatabaseCacheSetHashLogicalDeleteTests

`Jube.Test.Cache.Resp.ResilientRespDatabaseCacheSetHashLogicalDeleteTests` — 2 tests. Category: Service. Collection:
Database. Runs as the restricted application role when `JubeTestApplicationConnectionString` is set.

| Test                                                         | Kind | Verifies                                                                                                                                                                                                                                                                  |
|--------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `DeletingAHashFieldIsLogicalAndSettingItAgainRevivesItAsync` | Fact | With the hash offload to Postgres, deleting a field (one or several) marks the row Deleted and empties its values without removing it, reads and the length ignore it, and setting (including set if not exists) or incrementing the field again revives it from nothing. |
| `WithTheOffloadOnAKeyFieldIsARowAndNoRespKeyIsUsedAsync`     | Fact | With the offload on a key field is a row and no resp key is used.                                                                                                                                                                                                         |

### CacheInvokeIdempotencyBehaviourTests

`Jube.Test.Cache.Resp.CacheInvokeIdempotencyBehaviourTests` — 7 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind   | Verifies                                                                                        |
|--------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `AClaimARepeatACompletionAndAReplayAreSeenByAnotherNodeAsync`                        | Theory | A claim, a repeat, a completion and a replay are seen by another node.                          |
| `AFailedOrAbandonedRequestIsTakenOverAndAReleasedOneIsClaimedAfreshAsync`            | Theory | A failed or abandoned request is taken over and a released one is claimed afresh.               |
| `ConcurrentClaimsOfOneRequestHaveExactlyOneWinnerAsync`                              | Theory | Concurrent claims of one request have exactly one winner.                                       |
| `ConcurrentBodiesUnderOneKeyHaveExactlyOneWinnerAndTheOthersStayFreeAsync`           | Theory | Concurrent bodies under one key have exactly one winner and the others stay free.               |
| `ThePruneRemovesOnlyWhatIsPastTheThresholdAndTheMinimumRetentionAsync`               | Theory | The prune removes only what is past the threshold and the minimum retention.                    |
| `OnlyTheResponseAndTheTakeoverLockExpireAndTheClaimOutlivesBothAsync`                | Theory | Only the response and the takeover lock expire and the claim outlives both.                     |
| `ClaimRepeatCompletionReleaseAndPruneLeaveOnlyStringKeysAndRecordsHaveNoExpiryAsync` | Fact   | Claim, repeat, completion, release and prune leave only string keys and records have no expiry. |

### CacheInvokeIdempotencyRepositoryTests

`Jube.Test.Cache.Resp.CacheInvokeIdempotencyRepositoryTests` — 19 tests. Category: Unit. Collection: JubeCache.

| Test                                                                     | Kind | Verifies                                                                        |
|--------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `AKeyBoundToOneBodyRefusesAnotherBodyAndLeavesNoClaimForItAsync`         | Fact | A key bound to one body refuses another body and leaves no claim for it.        |
| `TheSameKeyWithTheSameBodyIsAnOrdinaryDuplicateAsync`                    | Fact | The same key with the same body is an ordinary duplicate.                       |
| `ReleasingAClaimFreesItsKeyForAnotherBodyAsync`                          | Fact | Releasing a claim frees its key for another body.                               |
| `TheKeyStaysBoundThroughCompletionFailureAndTakeoverAsync`               | Fact | The key stays bound through completion, failure and takeover.                   |
| `PurgeFreesTheKeyOfARecordItRemovesAsync`                                | Fact | Purge frees the key of a record it removes.                                     |
| `TheFirstClaimWinsAndTheSecondIsToldTheOriginalIsInFlightAsync`          | Fact | The first claim wins and the second is told the original is in flight.          |
| `ACompletedRequestIsReportedWithItsGuidAndItsResponseCanBeReplayedAsync` | Fact | A completed request is reported with its guid and its response can be replayed. |
| `NoResponseIsHeldWhenTheReplayWindowIsZeroAsync`                         | Fact | No response is held when the replay window is zero.                             |
| `AFailedRequestIsTakenOverOnceWithTheOriginalGuidAsync`                  | Fact | A failed request is taken over once with the original guid.                     |
| `ATakenOverRequestThatFailsAgainCanBeTakenOverAgainAsync`                | Fact | A taken over request that fails again can be taken over again.                  |
| `AnInFlightRequestIsOnlyTakenOverOnceItsLeaseHasPassedAsync`             | Fact | An in flight request is only taken over once its lease has passed.              |
| `AReleasedClaimLeavesNothingBehindAndTheNextRequestClaimsAfreshAsync`    | Fact | A released claim leaves nothing behind and the next request claims afresh.      |
| `TheSameBodyIsIndependentAcrossTenantsAndModelsAsync`                    | Fact | The same body is independent across tenants and models.                         |
| `ACacheFailureIsReportedAsUnavailableAndNeverAsADuplicateOrAClaimAsync`  | Fact | A cache failure is reported as unavailable and never as a duplicate or a claim. |
| `AClaimThatCannotBeIndexedForPurgeIsWithdrawnAsync`                      | Fact | A claim that cannot be indexed for purge is withdrawn.                          |
| `PurgeRemovesRecordsOlderThanTheThresholdAndKeepsTheRestAsync`           | Fact | Purge removes records older than the threshold and keeps the rest.              |
| `PurgeKeepsABackDatedRecordUntilTheMinimumRetentionHasPassedAsync`       | Fact | Purge keeps a back dated record until the minimum retention has passed.         |
| `PurgeWorksThroughMoreRecordsThanOneBatchAsync`                          | Fact | Purge works through more records than one batch.                                |
| `TheRecordSurvivesARoundTripAndRejectsMalformedBytes`                    | Fact | The record survives a round trip and rejects malformed bytes.                   |

### IdempotencyRepositoriesTests

`Jube.Test.Cache.Resp.IdempotencyRepositoriesTests` — 7 tests. Category: Unit. Collection: JubeCache.

| Test                                                                                           | Kind   | Verifies                                                                                                                     |
|------------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------|
| `FirstClaimSucceedsAndSecondClaimForSameTransactionIsReportedAsDuplicateAsync`                 | Theory | First claim succeeds and second claim for same transaction is reported as duplicate.                                         |
| `DifferentTransactionEntryGuidsDoNotCollideAsync`                                              | Theory | Different transaction entry guids do not collide.                                                                            |
| `ClaimRecordsTheKeyInTheSharedIdempotencyJournalForCleanupAsync`                               | Theory | Claim records the key in the shared idempotency journal for cleanup.                                                         |
| `ConcurrentClaimsForTheSameTransactionAdmitExactlyOneAsync`                                    | Theory | Concurrent claims for the same transaction admit exactly one (single atomic set add).                                        |
| `OnUnderlyingFailureMidClaimTheTtlCounterReturnsFalseSinceTheClaimMayNotHaveBeenRecordedAsync` | Fact   | On underlying failure mid claim the ttl counter returns false since the claim may not have been recorded.                    |
| `OnUnderlyingFailureAnActivationClaimFailsClosedAsync`                                         | Theory | When RESP fails during an activation claim the claim is refused, so no case, notification or process is created without one. |
| `AReleasedClaimCanBeTakenAgainAndLeavesOtherTransactionsClaimedAsync`                          | Theory | A released claim can be taken again and leaves other transactions claimed.                                                   |

### PayloadPruneAndAbstractionRuleFetchTests

`Jube.Test.Cache.Resp.PayloadPruneAndAbstractionRuleFetchTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                                             | Kind | Verifies                                                                                                   |
|--------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------|
| `PayloadLatestWrittenThroughTheRealUpsertIsPrunedAndAuditedByTheRealPruneJobAsync`               | Fact | Payload latest written through the real upsert is pruned and audited by the real prune job.                |
| `PayloadPrunedByTheRealPruneJobDisappearsFromTheAbstractionRuleFetchPathButSurvivorsRemainAsync` | Fact | Payload pruned by the real prune job disappears from the abstraction rule fetch path but survivors remain. |

## Redis cache user registry api key

### CacheUserStateRepositoryTests

`Jube.Test.Cache.Resp.CacheUserState.CacheUserStateRepositoryTests` — 4 tests. Category: Unit. Collection: JubeCache.

| Test                                             | Kind | Verifies                                                  |
|--------------------------------------------------|------|-----------------------------------------------------------|
| `AMessageNamingAUserRaisesTheEventWithThatUser`  | Fact | A message naming a user raises the event with that user.  |
| `AMessageNamingNoUserRaisesTheEventForEveryUser` | Fact | A message naming no user raises the event for every user. |
| `AMessageWithNoSubscribersDoesNotThrow`          | Fact | A message with no subscribers does not throw.             |
| `PublishingAnnouncesOnTheUserStateChannelAsync`  | Fact | Publishing announces the user on the user state channel.  |

### CacheUserRegistryApiKeyRepositoryTests

`Jube.Test.Cache.Resp.CacheUserRegistryApiKey.CacheUserRegistryApiKeyRepositoryTests` — 7 tests. Category: Unit.
Collection: JubeCache.

| Test                                                                            | Kind | Verifies                                                                                   |
|---------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `HandleSetMessageRaisesOnCaseUserRegistryApiKeySetEventWithApiKeyHash`          | Fact | Handle set message raises on case user registry api key set event with api key hash.       |
| `HandleRemoveMessageRaisesOnCaseUserRegistryApiKeyRemoveEventWithApiKeyHash`    | Fact | Handle remove message raises on case user registry api key remove event with api key hash. |
| `HandleSetMessageWithNoSubscribersDoesNotThrow`                                 | Fact | Handle set message with no subscribers does not throw.                                     |
| `HandleRemoveMessageWithNoSubscribersDoesNotThrow`                              | Fact | Handle remove message with no subscribers does not throw.                                  |
| `PublishSetAsyncPublishesToUserRegistryApiKeySetChannelWithHostNameAsync`       | Fact | Publish set async publishes to user registry api key set channel with host name.           |
| `PublishRemoveAsyncPublishesToUserRegistryApiKeyRemoveChannelWithHostNameAsync` | Fact | Publish remove async publishes to user registry api key remove channel with host name.     |
| `PublishSetAsyncSwallowsExceptionsAndLogsThemInsteadAsync`                      | Fact | Publish set async swallows exceptions and logs them instead.                               |

## Redis callback

### CallbackTests

`Jube.Test.Cache.Resp.Callback.CallbackTests` — 1 test. Category: Unit. Collection: JubeCache.

| Test                                 | Kind | Verifies                                 |
|--------------------------------------|------|------------------------------------------|
| `HoldsAssignedCreatedDateAndPayload` | Fact | Holds assigned created date and payload. |

## Redis models

### ModelsTests

`Jube.Test.Cache.Resp.Models.ModelsTests` — 8 tests. Category: Unit. Collection: JubeCache.

| Test                                                                              | Kind | Verifies                                                                                      |
|-----------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `CachePayloadLatestHoldsAssignedFields`                                           | Fact | Cache payload latest holds assigned fields.                                                   |
| `CachePayloadLatestRoundTripsThroughContractlessMessagePack`                      | Fact | Cache payload latest round trips through contractless message pack.                           |
| `CacheSanctionHoldsAssignedFieldsAndRoundTripsThroughContractlessMessagePack`     | Fact | Cache sanction holds assigned fields and round trips through contractless message pack.       |
| `CacheSanctionWithNullValueRoundTrips`                                            | Fact | Cache sanction with null value round trips.                                                   |
| `SanctionHoldsAssignedFieldsAndRoundTripsThroughContractlessMessagePack`          | Fact | Sanction holds assigned fields and round trips through contractless message pack.             |
| `EntityAnalysisModelIdAbstractionRuleNameSearchKeySearchValueHoldsAssignedFields` | Fact | Entity analysis model id abstraction rule name search key search value holds assigned fields. |
| `ExpiredTtlCounterEntryHoldsAssignedFields`                                       | Fact | Expired ttl counter entry holds assigned fields.                                              |
| `LocalCacheInstanceKeyStartsAtZeroForAllCountersAndExposesTheGivenLruCache`       | Fact | Local cache instance key starts at zero for all counters and exposes the given lru cache.     |

## Redis serialization

### MessagePackSerializerOptionsHelperTests

`Jube.Test.Cache.Resp.Serialization.MessagePackSerializerOptionsHelperTests` — 5 tests. Category: Unit. Collection:
JubeCache.

| Test                                                           | Kind   | Verifies                                                               |
|----------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `EnveloperOptionsRoundTripAnEnvelopeDictionaryNoBoxingPayload` | Theory | Enveloper options round trip an envelope dictionary no boxing payload. |
| `ContractlessStandardResolverOptionsRoundTripAPlainObject`     | Theory | Contractless standard resolver options round trip a plain object.      |
| `StandardOptionsRoundTripAContractObject`                      | Theory | Standard options round trip a contract object.                         |
| `CompressionMeaningfullyReducesSizeForARepetitivePayload`      | Fact   | Compression meaningfully reduces size for a repetitive payload.        |
| `CompressedAndUncompressedOptionsAreDistinctInstances`         | Fact   | Compressed and uncompressed options are distinct instances.            |

## Redis serialization dictionary no boxing

### EnvelopeDictionaryNoBoxingMessagePackTests

`Jube.Test.Cache.Resp.Serialization.DictionaryNoBoxing.EnvelopeDictionaryNoBoxingMessagePackTests` — 18 tests.
Category: Unit. Collection: JubeCache.

| Test                                                                         | Kind   | Verifies                                                                                   |
|------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `RoundTripsAnEmptyIntKeyedDictionary`                                        | Fact   | Round trips an empty int keyed dictionary.                                                 |
| `RoundTripsAnEmptyStringKeyedDictionary`                                     | Fact   | Round trips an empty string keyed dictionary.                                              |
| `RoundTripsStringValueForIntKey`                                             | Fact   | Round trips string value for int key.                                                      |
| `RoundTripsStringValueForStringKey`                                          | Fact   | Round trips string value for string key.                                                   |
| `RoundTripsSmallIntValues`                                                   | Theory | Round trips small int values.                                                              |
| `RoundTripsDoubleValuesIncludingSpecialValues`                               | Theory | Round trips double values including special values.                                        |
| `RoundTripsBoolValues`                                                       | Theory | Round trips bool values.                                                                   |
| `RoundTripsDateTimeValuesRegardlessOfKind`                                   | Theory | Round trips date time values regardless of kind.                                           |
| `RoundTripsIntValuesAtTheInt32BoundaryWithoutBeingMisreadAsADateTime`        | Theory | Round trips int values at the int32 boundary without being misread as a date time.         |
| `RoundTripsMultipleMixedTypedEntriesInOneDictionary`                         | Fact   | Round trips multiple mixed typed entries in one dictionary.                                |
| `GuidTypedValueRoundTripsCorrectly`                                          | Fact   | Guid typed value round trips correctly.                                                    |
| `EmptyGuidRoundTripsCorrectly`                                               | Fact   | Empty guid round trips correctly.                                                          |
| `MultipleGuidTypedValuesInTheSameDictionaryEachRoundTripCorrectly`           | Fact   | Multiple guid typed values in the same dictionary each round trip correctly.               |
| `GuidTypedValueRoundTripsCorrectlyForStringKeyedDictionaryAsWell`            | Fact   | Guid typed value round trips correctly for string keyed dictionary as well.                |
| `EnvelopeWithNullDataRoundTripsBackToNullData`                               | Fact   | Envelope with null data round trips back to null data.                                     |
| `EnvelopeWithNullDataRoundTripsBackToNullDataForStringKeyedDictionaryAsWell` | Fact   | Envelope with null data round trips back to null data for string keyed dictionary as well. |
| `EnvelopeWithNullDataIsDistinguishableFromAnEmptyDataOnRoundTrip`            | Fact   | Envelope with null data is distinguishable from an empty data on round trip.               |
| `GetFormatterForAnUnsupportedKeyTypeThrowsTypeInitializationException`       | Fact   | Get formatter for an unsupported key type throws type initialization exception.            |

## RESP orchestrator

Tests of [RESP high availability](../../Configuration/Administration/RespHighAvailability/index.html). All but the
integration, row writer and hold tests run against in-memory doubles of etcd and of the store.
`RespTopologyAdminIntegrationTests` runs against real nodes and is skipped unless `RESP_ORCHESTRATOR_TEST_GARNET_NODES`
or `RESP_ORCHESTRATOR_TEST_REDIS_NODES` names them.

### Chaos check

`Jube.Cluster/chaos/resp-orchestrator/run.sh [redis|garnet] [scenario ...]` is not part of the xunit suite. It brings up
its own three store nodes, an etcd with authentication and three orchestrator runners (`Jube.CLI`) with Docker Compose,
injects faults, and removes what it created. With the `garnet` argument, the optional harness for watching the upstream,
it covers formation (also with early writes), a killed primary, a frozen primary, the leader lost with the primary, a
degraded quorum, a single runner left alone, an etcd outage, a wiped replica, a cluster at generation zero, switching
off and on, publishing during a failover, subscribers, endpoint forms and a failover shortly after every runner
restarted. By default, for Redis, it covers observe only behaviour and refusal when a Sentinel appears. Each scenario
prints a pass, fail or information line with the measured outage.

### ClusterNodesParserTests

`Jube.Test.Cache.Orchestrator.ClusterNodesParserTests` — 6 tests. Category: Unit.

| Test                                        | Kind   | Verifies                                          |
|---------------------------------------------|--------|---------------------------------------------------|
| `ParsesThePrimaryThatOwnsTheSlots`          | Fact   | Parses the primary that owns the slots.           |
| `ParsesAReplicaAndThePrimaryItNames`        | Fact   | Parses a replica and the primary it names.        |
| `ParsesADisconnectedOwnerAndAnEmptyPrimary` | Fact   | Parses a disconnected owner and an empty primary. |
| `OwnershipComesOnlyFromOwnedSlots`          | Theory | Ownership comes only from owned slots.            |
| `KeepsANodeWithoutAnAddress`                | Fact   | Keeps a node without an address.                  |
| `GarbageYieldsNoNodes`                      | Theory | Garbage yields no nodes.                          |

### EtcdGatewayClientTests

`Jube.Test.Cache.Orchestrator.EtcdGatewayClientTests` — 21 tests. Category: Unit. Collection: WallClock.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `TokenIsFetchedOnceAndReusedAsync`                             | Fact   | Token is fetched once and reused.                                  |
| `UnauthorisedReauthenticatesExactlyOnceAsync`                  | Fact   | Unauthorised reauthenticates exactly once.                         |
| `PersistentUnauthorisedGivesUpAfterOneRetryAsync`              | Fact   | Persistent unauthorised gives up after one retry.                  |
| `ForbiddenIsUnavailableAndNamesOnlyTheOperationAsync`          | Fact   | Forbidden is unavailable and names only the operation.             |
| `ServerErrorRotatesAndStaysOnTheEndpointThatAnsweredAsync`     | Fact   | Server error rotates and stays on the endpoint that answered.      |
| `EveryEndpointFailingIsUnavailableAsync`                       | Fact   | Every endpoint failing is unavailable.                             |
| `TimeoutRotatesForAReadAndIsNotACancellationAsync`             | Fact   | Timeout rotates for a read and is not a cancellation.              |
| `TransactionThatMayHaveBeenAppliedIsNeverResentAsync`          | Theory | Transaction that may have been applied is never resent.            |
| `TransactionThatNeverLeftIsTriedOnTheNextEndpointAsync`        | Fact   | Transaction that never left is tried on the next endpoint.         |
| `CallerCancellationIsNotReportedAsUnavailableAsync`            | Fact   | Caller cancellation is not reported as unavailable.                |
| `KeysValuesAndInt64RoundTripAsync`                             | Fact   | Keys values and int 64 round trip.                                 |
| `AReplyWithoutAHeaderIsNeverReadAsAnEmptyKeyspaceAsync`        | Fact   | A reply without a header is never read as an empty keyspace.       |
| `KeepAliveDistinguishesAliveGoneAndUnknownAsync`               | Fact   | Keep alive distinguishes alive gone and unknown.                   |
| `WatchLinesAreParsedIncludingADeleteAndTheEndIsReportedAsync`  | Fact   | Watch lines are parsed including a delete and the end is reported. |
| `ACanceledWatchEndsAsync`                                      | Fact   | A canceled watch ends.                                             |
| `ABrokenWatchLineIsUnavailableAsync`                           | Fact   | A broken watch line is unavailable.                                |
| `OnlyMembersAnsweringHealthyAreCountedAsync`                   | Fact   | Only members answering healthy are counted.                        |
| `ASchemeIsRespectedAsync`                                      | Fact   | A scheme is respected.                                             |
| `FiveHangingEndpointsAreAbandonedWithinOneOverallTimeoutAsync` | Fact   | Five hanging endpoints are abandoned within one overall timeout.   |
| `AWatchThatSaysNothingEndsAsStalledAsync`                      | Fact   | A watch that says nothing ends as stalled.                         |
| `NoEndpointsIsUnavailableAsync`                                | Fact   | No endpoints is unavailable.                                       |

### EtcdLeaderElectionTests

`Jube.Test.Cache.Orchestrator.EtcdLeaderElectionTests` — 18 tests. Category: Unit.

| Test                                                               | Kind   | Verifies                                                               |
|--------------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `ExactlyOneWinsAsync`                                              | Fact   | Exactly one wins.                                                      |
| `NoLeaseNoCampaignAsync`                                           | Fact   | No lease no campaign.                                                  |
| `CampaigningAgainKeepsTheTermAndTheTokenAsync`                     | Fact   | Campaigning again keeps the term and the token.                        |
| `DeadlinePassingEndsLeadershipAndTheLeaseBeforeEtcdExpiresItAsync` | Fact   | Deadline passing ends leadership and the lease before etcd expires it. |
| `TheDeadlineIsTakenBeforeTheKeepAliveIsSentAsync`                  | Fact   | The deadline is taken before the keep alive is sent.                   |
| `AKeepAliveAnsweredAfterTheOldDeadlineDoesNotKeepLeadershipAsync`  | Fact   | A keep alive answered after the old deadline does not keep leadership. |
| `AGrantWhoseReplyComesTooLateIsNotValidAsync`                      | Fact   | A grant whose reply comes too late is not valid.                       |
| `ACampaignAnsweredAfterTheDeadlineDoesNotLeadAsync`                | Fact   | A campaign answered after the deadline does not lead.                  |
| `ALapsedLeaderMustCampaignAgainEvenWhenItsLeaseSurvivedAsync`      | Fact   | A lapsed leader must campaign again even when its lease survived.      |
| `LeaseExpiryFreesTheKeyAndTheTermGrowsAsync`                       | Fact   | Lease expiry frees the key and the term grows.                         |
| `FailureNeverYieldsLeadershipAsync`                                | Fact   | Failure never yields leadership.                                       |
| `ACampaignAppliedButUnansweredIsNotLeadershipUntilConfirmedAsync`  | Fact   | A campaign applied but unanswered is not leadership until confirmed.   |
| `FailedKeepAlivesDoNotExtendTheDeadlineAsync`                      | Fact   | Failed keep alives do not extend the deadline.                         |
| `ObservingAnotherLeaderOrNoneDropsLeadershipAndNeverGrantsItAsync` | Fact   | Observing another leader or none drops leadership and never grants it. |
| `ReleaseGivesUpLeadershipAtOnceAndFreesTheKeyAsync`                | Fact   | Release gives up leadership at once and frees the key.                 |
| `ReleaseWhileCutOffStillGivesUpLeadershipLocallyAsync`             | Fact   | Release while cut off still gives up leadership locally.               |
| `NeverTwoLeadersUnderRandomPartitionsDelaysAndLostRepliesAsync`    | Theory | Never two leaders under random partitions delays and lost replies.     |
| `TheSystemClockIsMonotonicAndUtc`                                  | Fact   | The system clock is monotonic and utc.                                 |

### EtcdOrchestratorStoreTests

`Jube.Test.Cache.Orchestrator.EtcdOrchestratorStoreTests` — 19 tests. Category: Unit.

| Test                                                        | Kind   | Verifies                                                       |
|-------------------------------------------------------------|--------|----------------------------------------------------------------|
| `AnEmptyKeyspaceReadsAsNothingAsync`                        | Fact   | An empty keyspace reads as nothing.                            |
| `ADepartedMarkerIsClearedOnlyWhenNoObserverExistsAsync`     | Fact   | A departed marker is cleared only when no observer exists.     |
| `TheLoserIsToldWhoHoldsLeadershipAsync`                     | Fact   | The loser is told who holds leadership.                        |
| `StateRoundTripsWithIntentRosterAndUtcAsync`                | Fact   | State round trips with intent roster and utc.                  |
| `AStaleRevisionIsRefusedAsync`                              | Fact   | A stale revision is refused.                                   |
| `AMaintenanceWriteIsRefusedOnAStaleTermAsync`               | Fact   | A maintenance write is refused on a stale term.                |
| `ATermOfZeroNeverMeansThereIsNoLeaderAsync`                 | Fact   | A term of zero never means there is no leader.                 |
| `OfManyConcurrentIntentWritesExactlyOneSucceedsAsync`       | Fact   | Of many concurrent intent writes exactly one succeeds.         |
| `ObservationsAreLeaseBoundAndVanishWithTheLeaseAsync`       | Fact   | Observations are lease bound and vanish with the lease.        |
| `AnObservationIsNeverPublishedWithoutALeaseAsync`           | Fact   | An observation is never published without a lease.             |
| `DepartedIsWrittenReadAndClearedByTheNextObservationAsync`  | Fact   | Departed is written read and cleared by the next observation.  |
| `ReleaseRemovesOwnLeaderAndObservationOnlyAsync`            | Fact   | Release removes own leader and observation only.               |
| `ReleaseWithAStaleTermLeavesTheSuccessorAloneAsync`         | Fact   | Release with a stale term leaves the successor alone.          |
| `AnUnreadableStateIsNeverReadAsNoStateAsync`                | Theory | An unreadable state is never read as no state.                 |
| `AnUnreadableObservationIsNeverAVoteAgainstThePrimaryAsync` | Theory | An unreadable observation is never a vote against the primary. |
| `AnObservationWithoutALeaseIsNotCountedAsync`               | Fact   | An observation without a lease is not counted.                 |
| `AnotherClusterSharingAPrefixOfTheNameIsNotReadAsync`       | Fact   | Another cluster sharing a prefix of the name is not read.      |
| `AnInvalidClusterNameIsRefused`                             | Theory | An invalid cluster name is refused.                            |
| `TheWatchDeliversPutsAndDeletesAndReportsItsEndAsync`       | Fact   | The watch delivers puts and deletes and reports its end.       |

### RedisPrimaryEndpointResolverTests

`Jube.Test.Cache.Orchestrator.RedisPrimaryEndpointResolverTests` — 4 tests. Category: Unit.

| Test                                                     | Kind | Verifies                                                     |
|----------------------------------------------------------|------|--------------------------------------------------------------|
| `ANameThatDiffersOnlyInCaseIsTheConfiguredEndpointAsync` | Fact | A name that differs only in case is the configured endpoint. |
| `AnAddressOfAConfiguredNameIsTheConfiguredEndpointAsync` | Fact | An address of a configured name is the configured endpoint.  |
| `AnEndpointThatMatchesNothingIsReturnedAsReportedAsync`  | Fact | An endpoint that matches nothing is returned as reported.    |
| `NoReportedPrimaryResolvesToNothingAsync`                | Fact | No reported primary resolves to nothing.                     |

### ReplicationInfoParserTests

`Jube.Test.Cache.Orchestrator.ReplicationInfoParserTests` — 9 tests. Category: Unit.

| Test                                    | Kind   | Verifies                                      |
|-----------------------------------------|--------|-----------------------------------------------|
| `ParsesAGarnetPrimary`                  | Fact   | Parses a Garnet primary.                      |
| `ParsesAGarnetReplicaWithItsLinkDown`   | Fact   | Parses a Garnet replica with its link down.   |
| `ARedisReplicaReportsItsOwnOffset`      | Fact   | A Redis replica reports its own offset.       |
| `AnUnavailableOffsetIsAbsent`           | Fact   | An unavailable offset is absent.              |
| `ReadsThePromotionState`                | Theory | Reads the promotion state.                    |
| `GarbageIsRejected`                     | Theory | Garbage is rejected.                          |
| `UnreadableValuesAreAbsent`             | Fact   | Unreadable values are absent.                 |
| `ReadsWhetherANodeHoldsKeys`            | Theory | Reads whether a node holds keys.              |
| `AnUnreadableKeyspaceIsNotTakenAsEmpty` | Theory | An unreadable keyspace is not taken as empty. |

### RespAdminConnectionTests

`Jube.Test.Cache.Orchestrator.RespAdminConnectionTests` — 1 test. Category: Unit.

| Test                                             | Kind   | Verifies                                               |
|--------------------------------------------------|--------|--------------------------------------------------------|
| `CommandsTheOrchestratorNeedsAreNotLeftDisabled` | Theory | Commands the orchestrator needs are not left disabled. |

### RespOrchestratorExecutorTests

`Jube.Test.Cache.Orchestrator.RespOrchestratorExecutorTests` — 7 tests. Category: Unit. Collection: RespOrchestrator.

| Test                                                                | Kind   | Verifies                                                                 |
|---------------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `APromotionWritesTheIntentIssuesTheCommandAndCapturesTheEventAsync` | Fact   | A promotion writes the intent issues the command and captures the event. |
| `NoCommandPastTheDeadlineAsync`                                     | Fact   | No command past the deadline.                                            |
| `NoPromotionWithoutItsOwnObservationAsync`                          | Fact   | No promotion without its own observation.                                |
| `TwoInstancesRacingAnIntentIssueOneCommandAsync`                    | Fact   | Two instances racing an intent issue one command.                        |
| `NoCommandWhenTheTargetNoLongerQualifiesAsync`                      | Fact   | No command when the target no longer qualifies.                          |
| `CompletionEnsuresThePromotionOnlyForRedisAsync`                    | Theory | Completion ensures the promotion only for Redis.                         |
| `ADemotionIsRefusedUnlessTheStatePrimaryIsStillPrimaryAsync`        | Fact   | A demotion is refused unless the state primary is still primary.         |

### RespOrchestratorPlannerTests

`Jube.Test.Cache.Orchestrator.RespOrchestratorPlannerTests` — 76 tests. Category: Unit.

| Test                                                                             | Kind   | Verifies                                                                                     |
|----------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------|
| `PrimaryDiesAndTheBestReplicaIsPromotedWithHardEvidence`                         | Fact   | Primary dies and the best replica is promoted with hard evidence.                            |
| `FrozenPrimaryWaitsForTheSilentWindow`                                           | Fact   | Frozen primary waits for the silent window.                                                  |
| `HardEvidenceUsesTheHardWindow`                                                  | Fact   | Hard evidence uses the hard window.                                                          |
| `OneSilentVoteAmongHardOnesUsesTheSilentWindow`                                  | Fact   | One silent vote among hard ones uses the silent window.                                      |
| `LeaderDiesWithThePrimaryAndAFollowerActsOnlyAfterTheGrace`                      | Fact   | Leader dies with the primary and a follower acts only after the grace.                       |
| `FollowerNeverProposesASecondPromotionWhileAnIntentExists`                       | Fact   | Follower never proposes a second promotion while an intent exists.                           |
| `ZoneLostPromotesOnADegradedQuorumAndSaysSo`                                     | Fact   | Zone lost promotes on a degraded quorum and says so.                                         |
| `ZoneLostWithTheStrictSettingIsWithheld`                                         | Fact   | Zone lost with the strict setting is withheld.                                               |
| `OneInstanceThatCannotReachThePrimaryCausesNoFailover`                           | Fact   | One instance that cannot reach the primary causes no failover.                               |
| `NoInstanceReachingALivePrimaryFailsOverAfterTheSilentWindow`                    | Fact   | No instance reaching a live primary fails over after the silent window.                      |
| `ReplicaDiesAndNothingIsDone`                                                    | Fact   | Replica dies and nothing is done.                                                            |
| `PartitionBetweenStoreNodesCausesNoFailover`                                     | Fact   | Partition between store nodes causes no failover.                                            |
| `AllInstancesRestartedAndTheIntentInFlightIsResumedOnTheSameTarget`              | Fact   | All instances restarted and the intent in flight is resumed on the same target.              |
| `ActorDiesMidPromotionAndTheNextCompletesIt`                                     | Fact   | Actor dies mid promotion and the next completes it.                                          |
| `IntentIsLeftAloneWhileThePromotionIsInProgress`                                 | Fact   | Intent is left alone while the promotion is in progress.                                     |
| `ALateCommittedIntentNeverFailsOverARecoveredPrimary`                            | Fact   | A late committed intent never fails over a recovered primary.                                |
| `AnIntentIsAbandonedWhenTheObserversNoLongerJudgeThePrimaryDead`                 | Fact   | An intent is abandoned when the observers no longer judge the primary dead.                  |
| `AnIntentIsAbandonedWhenNoObserverQuorumCanBeFormed`                             | Fact   | An intent is abandoned when no observer quorum can be formed.                                |
| `AnIntentIsNotAbandonedWhileItsCommandMayStillBeInFlight`                        | Fact   | An intent is not abandoned while its command may still be in flight.                         |
| `APromotionInProgressIsNotAbandonedWhenThePrimaryReturns`                        | Fact   | A promotion in progress is not abandoned when the primary returns.                           |
| `ACompletedPromotionIsCompletedEvenWhenThePrimaryReturns`                        | Fact   | A completed promotion is completed even when the primary returns.                            |
| `AnOldPrimaryBackAsAReplicaDoesNotAbandonAPromotionNotYetSeen`                   | Fact   | An old primary back as a replica does not abandon a promotion not yet seen.                  |
| `ASuccessorWaitsForItsOwnConfirmWindowBeforeReissuing`                           | Fact   | A successor waits for its own confirm window before reissuing.                               |
| `AnInstanceThatStillReachesThePrimaryNeitherReissuesNorAbandonsAgainstTheQuorum` | Fact   | An instance that still reaches the primary neither reissues nor abandons against the quorum. |
| `IntentIsAbandonedAfterTheTimeout`                                               | Fact   | Intent is abandoned after the timeout.                                                       |
| `NewGarnetClusterIsFormedOnTheFirstNodeAfterThreeSeconds`                        | Fact   | New Garnet cluster is formed on the first node after three seconds.                          |
| `FormationWaitsForEveryNodeUnlessTheMinimumIsLowered`                            | Fact   | Formation waits for every node unless the minimum is lowered.                                |
| `StateHoldingOnlyARosterStillAllowsFormation`                                    | Fact   | State holding only a roster still allows formation.                                          |
| `NeverFormsWhenStateNamesAPrimary`                                               | Fact   | Never forms when state names a primary.                                                      |
| `SeveralEmptyRedisPrimariesAreFormed`                                            | Fact   | Several empty Redis primaries are formed.                                                    |
| `RedisReplicasOfAMissingPrimaryAreNeverFormedOver`                               | Fact   | Redis replicas of a missing primary are never formed over.                                   |
| `FreshlyFormedRedisPrimaryWithoutKeysHasItsReplicasAttached`                     | Fact   | Freshly formed Redis primary without keys has its replicas attached.                         |
| `AnIntentWithAnOldWriterClockIsNeitherTakenOverNorAbandonedOnFirstSight`         | Fact   | An intent with an old writer clock is neither taken over nor abandoned on first sight.       |
| `AnUnreachableAbandonedTargetHoldsTheNextFailoverUntilTheLocalCooldownPasses`    | Fact   | An unreachable abandoned target holds the next failover until the local cooldown passes.     |
| `ANewLeaderWaitsTheFullCooldownAndAChangedEntryRestartsIt`                       | Fact   | A new leader waits the full cooldown and a changed entry restarts it.                        |
| `ASettledAbandonedTargetIsAnOrdinaryCandidateAtOnce`                             | Fact   | A settled abandoned target is an ordinary candidate at once.                                 |
| `AnAbandonedTargetStillInProgressHoldsTheFailover`                               | Fact   | An abandoned target still in progress holds the failover.                                    |
| `AbandonedFieldsAreSetByAbandonmentAndClearedByCompletion`                       | Fact   | Abandoned fields are set by abandonment and cleared by completion.                           |
| `AnEmptyRedisStatePrimaryDemotesAReturningNodeWithKeysAndNeverAdoptsIt`          | Fact   | An empty Redis state primary demotes a returning node with keys and never adopts it.         |
| `ARedisStatePrimaryThatNowReplicatesAnotherHasThatPrimaryAdopted`                | Fact   | A Redis state primary that now replicates another has that primary adopted.                  |
| `AnUnreachableRedisStatePrimaryIsSupersededOnlyByAPrimaryWithAFollower`          | Fact   | An unreachable Redis state primary is superseded only by a primary with a follower.          |
| `ALoneRedisPrimaryWithKeysAndNoStateIsNotAdoptedWhileOthersAreUnseen`            | Fact   | A lone Redis primary with keys and no state is not adopted while others are unseen.          |
| `ReplicasAtZeroAndAheadChooseTheOneAhead`                                        | Fact   | Replicas at zero and ahead choose the one ahead.                                             |
| `ReplicasAtZeroArePromotedOnlyForAnEmptyStore`                                   | Theory | Replicas at zero are promoted only for an empty store.                                       |
| `AnUnknownOffsetIsNeverChosenOverAPositiveOne`                                   | Fact   | An unknown offset is never chosen over a positive one.                                       |
| `AStatePrimaryFollowingADeadNodeIsReseatedOnACarriedVoteAfterTheWindows`         | Fact   | A state primary following a dead node is reseated on a carried vote after the windows.       |
| `TheLeaderAloneNeverReseats`                                                     | Theory | The leader alone never reseats.                                                              |
| `AReseatNeedsTheNodeToBeSynchronised`                                            | Fact   | A reseat needs the node to be synchronised.                                                  |
| `AReseatIntentIsReissuedOnlyWhileTheVoteAndWindowStillHold`                      | Fact   | A reseat intent is reissued only while the vote and window still hold.                       |
| `AReseatIntentIsAbandonedWhenTheVoteIsLostOrTheFollowedNodeReturns`              | Fact   | A reseat intent is abandoned when the vote is lost or the followed node returns.             |
| `AReseatIntentWhoseTargetBecamePrimaryIsCompleted`                               | Fact   | A reseat intent whose target became primary is completed.                                    |
| `AStatePrimaryFollowingAReachableNodeWaitsAndReportsOncePerMinute`               | Fact   | A state primary following a reachable node waits and reports once per minute.                |
| `FormationBlockedByAReplicaOrALostPrimaryKeyIsReported`                          | Fact   | Formation blocked by a replica or a lost primary key is reported.                            |
| `LostStateIsRebuiltByAdoptingTheObservedPrimaryOnFirstSight`                     | Fact   | Lost state is rebuilt by adopting the observed primary on first sight.                       |
| `APrimaryAtAHigherGenerationIsAdopted`                                           | Fact   | A primary at a higher generation is adopted.                                                 |
| `EtcdDownStopsEveryAction`                                                       | Fact   | etcd down stops every action.                                                                |
| `WipedReplicaIsForgottenBeforeItIsMet`                                           | Fact   | Wiped replica is forgotten before it is met.                                                 |
| `WipedPrimaryIsUnreachableByIdentityAndReplaced`                                 | Fact   | Wiped primary is unreachable by identity and replaced.                                       |
| `ReturnedStaleGarnetPrimaryIsAttachedOnceEmpty`                                  | Fact   | Returned stale Garnet primary is attached once empty.                                        |
| `RedisStalePrimaryIsDemotedAtOnce`                                               | Fact   | Redis stale primary is demoted at once.                                                      |
| `RedisPrimariesAreNotDemotedWithoutStateToChooseBetweenThem`                     | Fact   | Redis primaries are not demoted without state to choose between them.                        |
| `ReturnedRedisPrimaryIsNotAdoptedWhileReplicasWaitOnTheStatePrimary`             | Fact   | Returned Redis primary is not adopted while replicas wait on the state primary.              |
| `LaggingReplicaIsPromotedWithoutDelay`                                           | Fact   | Lagging replica is promoted without delay.                                                   |
| `FlappingPrimaryIsHeldByTheLocallyTimedCooldown`                                 | Fact   | Flapping primary is held by the locally timed cooldown.                                      |
| `AnUnseenOrChangedLastFailoverStartsTheCooldownAgain`                            | Fact   | An unseen or changed last failover starts the cooldown again.                                |
| `NothingIsDoneForSentinelRedisClusterOrAnIdleTopology`                           | Theory | Nothing is done for Sentinel Redis cluster or an idle topology.                              |
| `SwitchedOffNothingIsDone`                                                       | Fact   | Switched off nothing is done.                                                                |
| `PromotionIsWithheldBelowTheMinimumObservers`                                    | Fact   | Promotion is withheld below the minimum observers.                                           |
| `PromotionIsWithheldWithoutACandidate`                                           | Fact   | Promotion is withheld without a candidate.                                                   |
| `AWithheldFailoverIsReportedOncePerReasonPerMinute`                              | Fact   | A withheld failover is reported once per reason per minute.                                  |
| `CandidateTiesGoToConfiguredOrder`                                               | Fact   | Candidate ties go to configured order.                                                       |
| `OwnershipIsRestoredOnlyWhenTheIdentityMatches`                                  | Fact   | Ownership is restored only when the identity matches.                                        |
| `AReplicaThatOwnsDataIsNeverAttached`                                            | Fact   | A replica that owns data is never attached.                                                  |
| `GenerationIsHardenedBeforeAnyOtherMaintenance`                                  | Fact   | Generation is hardened before any other maintenance.                                         |
| `MaintenanceIsForTheLeaderOnlyAndOnePerSecond`                                   | Fact   | Maintenance is for the leader only and one per second.                                       |
| `TheSameActionIsSpacedAndReportedWhenNotConverging`                              | Fact   | The same action is spaced and reported when not converging.                                  |

### RespOrchestratorQuorumEvaluatorTests

`Jube.Test.Cache.Orchestrator.RespOrchestratorQuorumEvaluatorTests` — 24 tests. Category: Unit.

| Test                                                             | Kind   | Verifies                                                                   |
|------------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `TheDenominatorIsTheRosterUntilHalfOfItOrMoreHasVanished`        | Theory | The denominator is the roster until half of it or more has vanished.       |
| `AVoteNeedsMoreThanHalfOfTheRoster`                              | Theory | A vote needs more than half of the roster.                                 |
| `ADegradedQuorumNeedsEveryLiveObserver`                          | Fact   | A degraded quorum needs every live observer.                               |
| `AStrictQuorumNeverActsDegraded`                                 | Fact   | A strict quorum never acts degraded.                                       |
| `BelowTheMinimumObserverQuorumIsLost`                            | Fact   | Below the minimum observer quorum is lost.                                 |
| `VotesAboutAnotherPrimaryAreNotCounted`                          | Fact   | Votes about another primary are not counted.                               |
| `AnUnreadableObservationCountsAsALiveObserverThatSeesThePrimary` | Theory | An unreadable observation counts as a live observer that sees the primary. |
| `ALostRosterNeverLooksLikeAHealthyFullQuorum`                    | Fact   | A lost roster never looks like a healthy full quorum.                      |
| `TheReportedCandidateFollowsTheSynchronisationRule`              | Fact   | The reported candidate follows the synchronisation rule.                   |
| `AStatePrimaryThatLostItsRoleIsNoPrimaryForRedundancy`           | Fact   | A state primary that lost its role is no primary for redundancy.           |
| `AReportCarriesAVoteAboutTheNodeADemotedStatePrimaryFollows`     | Fact   | A report carries a vote about the node a demoted state primary follows.    |
| `ADepartedInstanceLeavesTheDenominatorAtOnce`                    | Fact   | A departed instance leaves the denominator at once.                        |
| `ADepartedMarkerIsOverriddenByALiveObservation`                  | Fact   | A departed marker is overridden by a live observation.                     |
| `AVanishedInstanceLeavesOnlyAfterRetention`                      | Fact   | A vanished instance leaves only after retention.                           |
| `ANewLeaderExpiresNobodyUntilALeasePeriodHasPassed`              | Fact   | A new leader expires nobody until a lease period has passed.               |
| `TheRosterIsRewrittenForMembershipAndToKeepLastSeenFresh`        | Fact   | The roster is rewritten for membership and to keep last seen fresh.        |
| `EtcdQuorumIsMoreThanHalfOfTheConfiguredMembers`                 | Theory | etcd quorum is more than half of the configured members.                   |
| `AnInstanceCutOffFromEtcdCountsNobodyAndIsNotTheLeader`          | Fact   | An instance cut off from etcd counts nobody and is not the leader.         |
| `RedundancyStatesAreDerivedFromAttachedReplicas`                 | Fact   | Redundancy states are derived from attached replicas.                      |
| `MaximumLagCandidateAndCountsAreReported`                        | Fact   | Maximum lag candidate and counts are reported.                             |
| `TheOverallStateIsTheWorstParty`                                 | Fact   | The overall state is the worst party.                                      |
| `ASwitchedOffInstanceIsJudgedOnTheStoreAlone`                    | Fact   | A switched off instance is judged on the store alone.                      |
| `EvidenceIsHardOnlyWhenEveryReachableReplicaHasLostItsLink`      | Fact   | Evidence is hard only when every reachable replica has lost its link.      |
| `AChangeOfQuorumStateIsDetectedWithoutComparingLists`            | Fact   | A change of quorum state is detected without comparing lists.              |

### RespOrchestratorQuorumWarningsTests

`Jube.Test.Cache.Orchestrator.RespOrchestratorQuorumWarningsTests` — 23 tests. Category: Unit.

| Test                                                               | Kind | Verifies                                                                       |
|--------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `AHealthyEvaluationSaysNothing`                                    | Fact | A healthy evaluation says nothing.                                             |
| `OneWarningOnTransitionNonePerTickAReminderAndOneRestore`          | Fact | One warning on transition none per tick a reminder and one restore.            |
| `AWorseningStateWarnsAgainAtOnce`                                  | Fact | A worsening state warns again at once.                                         |
| `AFollowerSaysNoneOfTheLeaderOnlyFacts`                            | Fact | A follower says none of the leader only facts.                                 |
| `TheLeaderReportsLostAndDegradedObserverQuorum`                    | Fact | The leader reports lost and degraded observer quorum.                          |
| `EtcdUnreachableIsSaidByTheInstanceItselfAndRestored`              | Fact | etcd unreachable is said by the instance itself and restored.                  |
| `NoEtcdQuorumNamesTheMembers`                                      | Fact | No etcd quorum names the members.                                              |
| `NoLeaderIsSaidAfterTwoLeasePeriods`                               | Fact | No leader is said after two lease periods.                                     |
| `AnInstanceAloneInNotReachingThePrimarySaysSoAfterTheSilentWindow` | Fact | An instance alone in not reaching the primary says so after the silent window. |
| `SwitchedOffAndExternalManagerAreSaidByEveryInstance`              | Fact | Switched off and external manager are said by every instance.                  |
| `ReplicaLagIsReportedWhenItLastsTenSeconds`                        | Fact | Replica lag is reported when it lasts ten seconds.                             |
| `ALostPrimaryRoleIsSaidByTheLeaderOnlyWithoutASecondEvent`         | Fact | A lost primary role is said by the leader only without a second event.         |
| `AFormationRaisesNothing`                                          | Fact | A formation raises nothing.                                                    |
| `AFormationThatStallsIsStillWarned`                                | Fact | A formation that stalls is still warned.                                       |
| `ANormalFailoverWarnsOfTheLostPrimaryAndNothingElse`               | Fact | A normal failover warns of the lost primary and nothing else.                  |
| `ARedundancyThatStaysDegradedAfterAFailoverIsSaidOnceItSettles`    | Fact | A redundancy that stays degraded after a failover is said once it settles.     |
| `LosingEveryReplicaWarnsAtOnce`                                    | Fact | Losing every replica warns at once.                                            |
| `ADeadPrimaryWithoutACandidateWarnsAtOnce`                         | Fact | A dead primary without a candidate warns at once.                              |
| `AnObserverQuorumLostOnAnEstablishedClusterWarnsAtOnce`            | Fact | An observer quorum lost on an established cluster warns at once.               |
| `InstancesJoiningAnEstablishedClusterRaiseNothing`                 | Fact | Instances joining an established cluster raise nothing.                        |
| `AnInstanceThatStaysAloneWithNobodyVanishedIsStillWarned`          | Fact | An instance that stays alone with nobody vanished is still warned.             |
| `NoCandidateIsReported`                                            | Fact | No candidate is reported.                                                      |
| `ARosterShrinkingWithoutNoticeIsNamedOnceAndADepartureIsNot`       | Fact | A roster shrinking without notice is named once and a departure is not.        |

### RespOrchestratorRowWriterHoldTests

`Jube.Test.Cache.Orchestrator.RespOrchestratorRowWriterHoldTests` — 1 test. Category: Unit. Collection:
PlatformHoldGate.

| Test                                                                  | Kind | Verifies                                                                    |
|-----------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `NothingIsDrainedOrWrittenWhileHeldAndTheLoopEndsOnCancellationAsync` | Fact | Nothing is drained or written while held and the loop ends on cancellation. |

### RespOrchestratorRowWriterTests

`Jube.Test.Cache.Orchestrator.RespOrchestratorRowWriterTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                    | Kind   | Verifies                                                                        |
|-------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `AQuorumRowIsWrittenAtOnceOnAChangeAndOtherwiseEachSampleIntervalAsync` | Fact   | A quorum row is written at once on a change and otherwise each sample interval. |
| `ASwitchedOffInstanceWritesARowOnlyForAStoreItCouldManageAsync`         | Theory | A switched off instance writes a row only for a store it could manage.          |
| `AnEvaluationThatHasStoppedAdvancingIsNotRepeatedAsHealthyAsync`        | Fact   | An evaluation that has stopped advancing is not repeated as healthy.            |
| `NodeStatusRowsAreWrittenOnlyByTheLeaderAndOncePerIntervalAsync`        | Fact   | Node status rows are written only by the leader and once per interval.          |
| `QueuedEventsAreWrittenWithEveryColumnAndLongTextCutToTheColumnAsync`   | Fact   | Queued events are written with every column and long text cut to the column.    |
| `EventsAreKeptAndWrittenLaterWhenTheDatabaseCannotBeReachedAsync`       | Fact   | Events are kept and written later when the database cannot be reached.          |

### RespOrchestratorSettingsSourceTests

`Jube.Test.Cache.Orchestrator.RespOrchestratorSettingsSourceTests` — 4 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                |
|-----------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `NothingIsResolvedWhileSwitchedOffAsync`                                          | Fact | Nothing is resolved while switched off.                                                 |
| `AMemberThatStopsResolvingStaysInTheDenominatorUntilTheConfigurationChangesAsync` | Fact | A member that stops resolving stays in the denominator until the configuration changes. |
| `AnEmptyResolutionIsRetriedSoonAndAFullOneNotForFiveMinutesAsync`                 | Fact | An empty resolution is retried soon and a full one not for five minutes.                |
| `SettingsAreReadWithTheDefaultsForWhatIsAbsentOrUnreadable`                       | Fact | Settings are read with the defaults for what is absent or unreadable.                   |

### RespOrchestratorTests

`Jube.Test.Cache.Orchestrator.RespOrchestratorTests` — 28 tests. Category: Unit. Collection: RespOrchestrator.

| Test                                                                                       | Kind   | Verifies                                                                                               |
|--------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------|
| `AStartAgainstAHealthyStoreRaisesNoWarningAsync`                                           | Theory | A start against a healthy store raises no warning.                                                     |
| `ThreeOrchestratorsFormATopologyAndOnlyTheLeaderCommandsAsync`                             | Theory | Three orchestrators form a topology and only the leader commands.                                      |
| `AKilledPrimaryIsPromotedAfterTheHardWindowAndNotBeforeAsync`                              | Theory | A killed primary is promoted after the hard window and not before.                                     |
| `AFrozenPrimaryIsPromotedAfterTheSilentWindowAndNotBeforeAsync`                            | Fact   | A frozen primary is promoted after the silent window and not before.                                   |
| `TheLeaderDyingWithThePrimaryLeavesAFollowerToPromoteOnceAfterTheGraceAsync`               | Theory | The leader dying with the primary leaves a follower to promote once after the grace.                   |
| `APartitionedLeaderIssuesNothingAndTheOthersFailOverAsync`                                 | Fact   | A partitioned leader issues nothing and the others fail over.                                          |
| `ALeaderCutOffFromThePrimaryAloneDoesNotFailOverAsync`                                     | Fact   | A leader cut off from the primary alone does not fail over.                                            |
| `OneFailedProbePublishesNothingAsync`                                                      | Fact   | One failed probe publishes nothing.                                                                    |
| `AnIntentLeftByADeadActorIsCompletedOnTheSameTargetAsync`                                  | Fact   | An intent left by a dead actor is completed on the same target.                                        |
| `RetriesKeepTheIntentAndTheTimeoutRunsFromTheFirstIssueThenAbortsFirstAsync`               | Fact   | Retries keep the intent and the timeout runs from the first issue then aborts first.                   |
| `AnUnreadableStateIsNeverTreatedAsNoStateAsync`                                            | Fact   | An unreadable state is never treated as no state.                                                      |
| `AStateWriteThatCommitsLateLeadsToOnePromotionOfTheSameTargetAsync`                        | Fact   | A state write that commits late leads to one promotion of the same target.                             |
| `ALeaseThatLapsesDuringTheIntentWriteStopsTheActorAndAnotherFinishesAsync`                 | Fact   | A lease that lapses during the intent write stops the actor and another finishes.                      |
| `AnEtcdOutageStopsEveryCommandWarnsOnceAndTheyResumeAfterwardsAsync`                       | Fact   | An etcd outage stops every command warns once and they resume afterwards.                              |
| `AfterEveryInstanceRestartsTheStateIsResumedAndADeadPrimaryReplacedAsync`                  | Theory | After every instance restarts the state is resumed and a dead primary replaced.                        |
| `AFailoverShortlyAfterAnInstanceFirstSeesTheLastOneIsHeldByTheCooldownAndThenAllowedAsync` | Fact   | A failover shortly after an instance first sees the last one is held by the cooldown and then allowed. |
| `AStalledProbeLoopLosesItsLeaseAndIsNotCountedLiveAsync`                                   | Fact   | A stalled probe loop loses its lease and is not counted live.                                          |
| `TheReconfigureDelegateRunsOncePerInstancePerChangeOfPrimaryAsync`                         | Fact   | The reconfigure delegate runs once per instance per change of primary.                                 |
| `ASentinelStopsEveryCommandWithinTheCheckIntervalAsync`                                    | Fact   | A Sentinel stops every command within the check interval.                                              |
| `SwitchingOffMarksDepartedAndTheLeaderRemovesTheMarkerAsync`                               | Fact   | Switching off marks departed and the leader removes the marker.                                        |
| `AFollowerCompletingAPromotionLeavesTheRosterAloneAndTheLeaderRefreshesItAsync`            | Fact   | A follower completing a promotion leaves the roster alone and the leader refreshes it.                 |
| `HardeningUpdatesTheStateSoTheNextStepIsNotAnAdoptionAsync`                                | Fact   | Hardening updates the state so the next step is not an adoption.                                       |
| `AReturningRedisPrimaryIsDemotedAtOnceAndReportedOnceAsync`                                | Fact   | A returning Redis primary is demoted at once and reported once.                                        |
| `AnIntentStampedTenMinutesAgoIsAgedFromWhenItIsFirstSeenAsync`                             | Fact   | An intent stamped ten minutes ago is aged from when it is first seen.                                  |
| `AFailureSignalProbesImmediatelyAsync`                                                     | Fact   | A failure signal probes immediately.                                                                   |
| `CancellingTheCoordinatorLeavesNoLeaderOrObservationAndMarksDepartedAsync`                 | Fact   | Cancelling the coordinator leaves no leader or observation and marks departed.                         |
| `ASwitchedOffInstanceTouchesNoEtcdAndStartsWhenSwitchedOnAsync`                            | Fact   | A switched off instance touches no etcd and starts when switched on.                                   |
| `AChangedConnectionStringReleasesLeadershipAndAdoptsWithoutFormingAsync`                   | Fact   | A changed connection string releases leadership and adopts without forming.                            |

### RespOrchestratorWindowTrackerTests

`Jube.Test.Cache.Orchestrator.RespOrchestratorWindowTrackerTests` — 2 tests. Category: Unit.

| Test                                                     | Kind | Verifies                                                         |
|----------------------------------------------------------|------|------------------------------------------------------------------|
| `ConditionsLostForOneIterationRestartTheGrace`           | Fact | Conditions lost for one iteration restart the grace.             |
| `TheUnreachableWindowAndLastOffsetFollowTheStatePrimary` | Fact | The unreachable window and last offset follow the state primary. |

### RespTopologyAdminIntegrationTests

`Jube.Test.Cache.Orchestrator.RespTopologyAdminIntegrationTests` — 7 tests. Category: Integration.

| Test                                                                        | Kind | Verifies                                                                         |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `GarnetClusterIsFormedAttachedPromotedRepairedAndHardenedAsync`             | Fact | Garnet cluster is formed attached promoted repaired and hardened.                |
| `RedisReplicationIsAttachedPromotedAndDemotedAsync`                         | Fact | Redis replication is attached promoted and demoted.                              |
| `RedisTieBreakerRefusedAtPromotionIsWrittenAfterwardsAsync`                 | Fact | Redis tie breaker refused at promotion is written afterwards.                    |
| `SentinelWatchingTheRedisPrimaryIsDetectedAndRefusedAsync`                  | Fact | Sentinel watching the Redis primary is detected and refused.                     |
| `RedisConfiguredByNameAndReportingAnAddressNamesTheConfiguredEndpointAsync` | Fact | Redis configured by name and reporting an address names the configured endpoint. |
| `RedisConfiguredByAddressAndReportingANameNamesTheConfiguredEndpointAsync`  | Fact | Redis configured by address and reporting a name names the configured endpoint.  |
| `AnUnreachableNodeIsObservedAndDetectedWithoutThrowingAsync`                | Fact | An unreachable node is observed and detected without throwing.                   |

### RespTopologyDetectorTests

`Jube.Test.Cache.Orchestrator.RespTopologyDetectorTests` — 17 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                           |
|-----------------------------------------------------------------------|--------|------------------------------------------------------------------------------------|
| `ParsesServerInformation`                                             | Fact   | Parses server information.                                                         |
| `AServiceNameMeansSentinelManages`                                    | Fact   | A service name means Sentinel manages.                                             |
| `ASentinelIndicatorOnAnyNodeMeansSentinelManages`                     | Fact   | A Sentinel indicator on any node means Sentinel manages.                           |
| `ASentinelAmongTheEndpointsMeansSentinelManages`                      | Fact   | A Sentinel among the endpoints means Sentinel manages.                             |
| `RedisClusterIsObservedOnly`                                          | Fact   | Redis cluster is observed only.                                                    |
| `GarnetClusterIsActedOn`                                              | Theory | Garnet cluster is acted on.                                                        |
| `RedisWithSeveralEndpointsIsObservedOnlyAsReplication`                | Fact   | Redis with several endpoints is observed only as replication.                      |
| `GarnetStandaloneIsIdle`                                              | Theory | Garnet standalone is idle.                                                         |
| `OneRedisEndpointIsASingleNodeAndSilent`                              | Fact   | One Redis endpoint is a single node and silent.                                    |
| `NothingReachableIsUnknown`                                           | Fact   | Nothing reachable is unknown.                                                      |
| `MixedFlavoursAreUnknown`                                             | Theory | Mixed flavours are unknown.                                                        |
| `AGarnetClusterNodeThatDidNotAnswerClusterInfoIsNotTakenAsStandalone` | Fact   | A Garnet cluster node that did not answer cluster info is not taken as standalone. |
| `MoreThanOneSlotOwnerInOneViewIsUnknown`                              | Fact   | More than one slot owner in one view is unknown.                                   |
| `NodesThatDisagreeOnTheSingleOwnerAreStillOneShard`                   | Fact   | Nodes that disagree on the single owner are still one shard.                       |
| `AnExplicitTopologySkipsFlavourDetection`                             | Theory | An explicit topology skips flavour detection.                                      |
| `AnExplicitTopologyNeverSkipsTheSentinelCheck`                        | Theory | An explicit topology never skips the Sentinel check.                               |
| `GarbageNeverThrows`                                                  | Fact   | Garbage never throws.                                                              |

### RespWritablePrimaryWaitTests

`Jube.Test.Cache.Orchestrator.RespWritablePrimaryWaitTests` — 7 tests. Category: Unit.

| Test                                                                             | Kind | Verifies                                                                                       |
|----------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `AWritableStoreIsNotWaitedForAndNothingIsLoggedAsync`                            | Fact | A writable store is not waited for and nothing is logged.                                      |
| `StartUpIsHeldUntilAWriteSucceedsAndTheTopologyIsReadAgainMeanwhileAsync`        | Fact | Start up is held until a write succeeds and the topology is read again meanwhile.              |
| `TheWaitingWarningSaysWhyAndHowASingleInstanceTurnsTheOrchestratorOffAsync`      | Fact | The waiting warning says why and how a single instance turns the orchestrator off.             |
| `TheWaitIsLoggedAgainEveryIntervalAsync`                                         | Fact | The wait is logged again every interval.                                                       |
| `AWriteThatNeverReturnsIsGivenUpAndTriedAgainAsync`                              | Fact | A write that never returns is given up and tried again.                                        |
| `CancellationEndsTheWaitWithoutLettingStartUpContinueAsync`                      | Fact | Cancellation ends the wait without letting start up continue.                                  |
| `TheOrchestratorStartsAndIsWaitedForBeforeTheMigrationsAndItsRowWriterAfterThem` | Fact | The orchestrator starts and is waited for before the migrations and its row writer after them. |

## Durable RESP queues

### RespMessageQueueTests

`Jube.Test.RespMessageQueue.RespMessageQueueTests` — 22 tests. Category: Unit. Collection: RespMessageQueue.

| Test                                                                        | Kind | Verifies                                                                                |
|-----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `TheKeysCarryOneHashTagPerQueueAndAnOwnerWithoutAModelIsTaggedByTenant`     | Fact | The keys carry one hash tag per queue and an owner without a model is tagged by tenant. |
| `AnEnqueueLeavesOneIdInTheListAndAStringBodyBesideItAsync`                  | Fact | An enqueue leaves one id in the list and a string body beside it.                       |
| `ItemsComeBackEqualAndInOrderAndTheCountFollowsAsync`                       | Fact | Items come back equal and in order and the count follows.                               |
| `ADequeuedBatchIsHeldInItsProcessingListUntilTheAckRemovesEverythingAsync`  | Fact | A dequeued batch is held in its processing list until the ack removes everything.       |
| `ANackWithRequeuePutsTheBatchBackAtTheHeadInOrderAndKeepsTheBodiesAsync`    | Fact | A nack with requeue puts the batch back at the head in order and keeps the bodies.      |
| `ANackWithoutRequeueRemovesTheBatchAndItsBodiesAsync`                       | Fact | A nack without requeue removes the batch and its bodies.                                |
| `TryDequeueOnAnEmptyQueueReturnsAnEmptyBatchAndLeavesNothingAsync`          | Fact | Try dequeue on an empty queue returns an empty batch and leaves nothing.                |
| `AnIdWithoutABodyIsLeftOutLoggedAndStillAcknowledgedAsync`                  | Fact | An id without a body is left out logged and still acknowledged.                         |
| `ABodyThatCannotBeReadArrivesInUnreadableAsync`                             | Fact | A body that cannot be read arrives in unreadable.                                       |
| `DequeueReturnsWhatIsEnqueuedWhileItWaitsAsync`                             | Fact | Dequeue returns what is enqueued while it waits.                                        |
| `DequeueEndsWhenItsTokenIsCancelledAsync`                                   | Fact | Dequeue ends when its token is cancelled.                                               |
| `ABusyOwnerDoesNotStarveAQuietOneAsync`                                     | Fact | A busy owner does not starve a quiet one.                                               |
| `AnOwnerAddedWhileDequeueWaitsIsSeenOnTheNextLookAsync`                     | Fact | An owner added while dequeue waits is seen on the next look.                            |
| `ConsumersRunningTogetherNeverReceiveTheSameItemAsync`                      | Fact | Consumers running together never receive the same item.                                 |
| `TheMaximumLengthRefusesBeforePushingAsync`                                 | Fact | The maximum length refuses before pushing.                                              |
| `AnUnreachableServerFailsTheEnqueueAsync`                                   | Fact | An unreachable server fails the enqueue.                                                |
| `ABatchWhoseReadFailsAfterTheMoveIsReturnedBySweepingAsync`                 | Fact | A batch whose read fails after the move is returned by sweeping.                        |
| `ABatchOfAnAbandonedConnectionReturnsToTheHeadOnceItsHeartbeatExpiresAsync` | Fact | A batch of an abandoned connection returns to the head once its heartbeat expires.      |
| `ALiveConnectionsBatchIsNeverTakenAsync`                                    | Fact | A live connections batch is never taken.                                                |
| `TwoSweepersTogetherReturnEachItemOnceAndInOrderAsync`                      | Fact | Two sweepers together return each item once and in order.                               |
| `ASuspendedSweepLeavesTheBatchWhereItIsUntilItResumesAsync`                 | Fact | A suspended sweep leaves the batch where it is until it resumes.                        |
| `DisposingAConnectionRemovesItsHeartbeatKeyAsync`                           | Fact | Disposing a connection removes its heartbeat key.                                       |

## Message queue operator commands

### MessageQueueArgumentsTests

`Jube.Test.CommandLine.MessageQueue.MessageQueueArgumentsTests` — 3 tests. Category: Unit.

| Test                                  | Kind   | Verifies                                                                                 |
|---------------------------------------|--------|------------------------------------------------------------------------------------------|
| `AReplayIsReadWithItsDatesAsUtc`      | Fact   | A replay command is read with its tenant, model, queue and reason, and its dates as UTC. |
| `TheTagQueueTakesNoModel`             | Fact   | The Tag queue belongs to a tenant and takes no model.                                    |
| `AnIncompleteOrWrongCommandIsRefused` | Theory | An incomplete or wrong command is refused.                                               |

### MessageQueueCommandTests

`Jube.Test.CommandLine.MessageQueue.MessageQueueCommandTests` — 10 tests. Category: Service. Collection: Database.

| Test                                                                                           | Kind   | Verifies                                                                                                                                                                 |
|------------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `OneHundredDeadLettersWithOneAlreadyArchivedReplayNinetyNineOnceAndLeaveOtherModelsAloneAsync` | Fact   | 100 dead letters with one already archived queue 99 and clear 100, a repeated run changes nothing, another model is untouched and each transaction is archived once.     |
| `ABatchTheDatabaseRejectedIsReplayedOneAtATimeSoTheGoodAreArchivedAndTheBadStaysAsync`         | Theory | A batch the database rejected is written one transaction at a time, so the good ones and their cases are archived and only the bad one returns to the dead letter table. |
| `EveryReasonNeverCreatesASecondArchiveRowAsync`                                                | Theory | For every reason an archived transaction is cleared and never archived again.                                                                                            |
| `ARepeatedDeadLetterIsPushedOnceAndOnlyTheChosenReasonIsTouchedAsync`                          | Fact   | A repeated dead letter is queued once and only the chosen reason is touched.                                                                                             |
| `AMessageThatStillCannotBeReadIsKeptAsync`                                                     | Fact   | A message that still cannot be read stays in the dead letter table.                                                                                                      |
| `AnInvocationOfADeletedModelIsKeptUntilTheModelIsRestoredAsync`                                | Fact   | An asynchronous invocation of a deleted model is kept until the model is restored.                                                                                       |
| `ATagWhoseArchiveRowWasMissingStartsItsWaitAgainAsync`                                         | Fact   | A replayed tag starts its wait again.                                                                                                                                    |
| `ARefusedWebHookIsQueuedAgainAsItWasAsync`                                                     | Fact   | A refused webhook is queued again as it was.                                                                                                                             |
| `EveryOtherQueueIsReplayedToItsOwnListAsync`                                                   | Theory | Each other queue is replayed to its own list.                                                                                                                            |
| `SettingTheHeadAsideUnblocksTheListAndTheSetAsideCanBeReplayedAsync`                           | Fact   | Setting the head aside unblocks the list, and what was set aside can be replayed and is archived once.                                                                   |

### CachePayloadBehaviourTests

`Jube.Test.Cache.Resp.CachePayloadBehaviourTests` — 7 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind   | Verifies                                                                                       |
|--------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------|
| `StoredPayloadsAreReadBackAndAMissingOneIsSkippedAsync`                              | Theory | Stored payloads are read back and a missing one is skipped.                                    |
| `AnotherModelDoesNotSeeThePayloadAsync`                                              | Fact   | Another model does not see the payload.                                                        |
| `ASecondWriteOfOneEntryReplacesTheFirstAsync`                                        | Theory | A second write of one entry replaces the first.                                                |
| `APayloadOfSeveralMegabytesIsReadBackWholeAsync`                                     | Fact   | A payload of several megabytes is read back whole.                                             |
| `APruneRemovesExpiredPayloadsAndKeepsTheRestAsync`                                   | Theory | A prune removes expired payloads and keeps the rest.                                           |
| `APayloadPublishedByOneInstanceReachesTheLocalCacheOfAnotherAndAPruneRemovesItAsync` | Fact   | A payload published by one instance reaches the local cache of another and a prune removes it. |
| `TheStartupFillLoadsStoredPayloadsIntoTheLocalCacheAsync`                            | Theory | The startup fill loads stored payloads into the local cache.                                   |

### ResilientRespDatabaseKeyFieldTests

`Jube.Test.ResilientRespConnection.ResilientRespDatabaseKeyFieldTests` — 5 tests. Category: Service.

| Test                                                                | Kind | Verifies                                                                  |
|---------------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `AFieldIsStoredAsItsOwnStringKeyAndReadBackAsync`                   | Fact | A field is stored as its own string key and read back.                    |
| `ManyFieldsAreReadInTheOrderAskedWithAMissingOneInTheMiddleAsync`   | Fact | Many fields are read in the order asked with a missing one in the middle. |
| `ASetOnlyWhenAbsentDoesNotReplaceAsync`                             | Fact | A set only when absent does not replace.                                  |
| `TheLengthIsTheNumberOfBytesStoredAsync`                            | Fact | The length is the number of bytes stored.                                 |
| `ADeleteReturnsTheNumberRemovedAndASecondDeleteRemovesNothingAsync` | Fact | A delete returns the number removed and a second delete removes nothing.  |
