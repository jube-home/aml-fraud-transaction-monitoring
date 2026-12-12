---
layout: default
title: Regression of Ingestion, Request and Response
nav_order: 41
parent: Testing
grand_parent: Developers
---

# Regression of Ingestion, Request and Response

Tests that pin the behaviour of everything between the socket and the first pipeline stage and from the last stage back
to the caller: the response contract of the invoke routes, the orchestrator and its failure handling, asynchronous
enqueue, payload extraction, request hardening middleware and the numeric converters.

### AsyncInvokeQueueWorkAuditTests

`Jube.Test.Audit.Ingestion.BackgroundTasks.AsyncInvokeQueueWorkAuditTests` — 5 tests. Category: Service. Collection:
Database.

| Test                                                                                 | Kind   | Verifies                                                                                    |
|--------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------|
| `AQueuedMessageIsProcessedUnderItsOwnGuidAndItsCallbackIsCompletedAsync`             | Fact   | A queued message is processed under its own guid and its callback is completed.             |
| `ABatchProcessedWithACancelledTokenThrowsEvaluatesNothingAndDeadLettersNothingAsync` | Fact   | A batch processed with a cancelled token throws evaluates nothing and dead letters nothing. |
| `ACancellationRaisedWhileTheFirstMessageIsEvaluatedStopsBeforeTheSecondAsync`        | Fact   | A cancellation raised while the first message is evaluated stops before the second.         |
| `AMixedBatchArchivesTheValidMessagesInOrderAndDeadLettersOnlyTheMalformedOneAsync`   | Fact   | A mixed batch archives the valid messages in order and dead letters only the malformed one. |
| `DataThatCanNeverBeProcessedIsDeadLetteredAsDataRejectedAndNothingIsArchivedAsync`   | Theory | Data that can never be processed is dead lettered as data rejected and nothing is archived. |

### FiniteDoubleJsonConverterAuditTests

`Jube.Test.Audit.Ingestion.Code.FiniteDoubleJsonConverterAuditTests` — 5 tests. Category: Unit.

| Test                                                          | Kind   | Verifies                                                                  |
|---------------------------------------------------------------|--------|---------------------------------------------------------------------------|
| `ANumberOrANumericStringIsReadAsAFiniteDouble`                | Theory | A number or a numeric string is read as a finite double.                  |
| `AStringThatIsNotANumberIsRefusedWithTheDocumentedMessage`    | Fact   | A string that is not a number is refused with the documented message.     |
| `ANonFiniteStringIsRefusedWithTheDocumentedMessage`           | Theory | A non finite string is refused with the documented message.               |
| `AnOverflowingNumberABooleanOrANullIsRefusedAsAJsonException` | Theory | An overflowing number a boolean or a null is refused as a json exception. |
| `ADoubleIsWrittenAsAPlainJsonNumber`                          | Fact   | A double is written as a plain json number.                               |

### FiniteDoubleNewtonsoftConverterAuditTests

`Jube.Test.Audit.Ingestion.Code.FiniteDoubleNewtonsoftConverterAuditTests` — 6 tests. Category: Unit.

| Test                                                      | Kind   | Verifies                                                             |
|-----------------------------------------------------------|--------|----------------------------------------------------------------------|
| `NumbersAndNumericStringsAreReadAndANullableMayBeNull`    | Fact   | Numbers and numeric strings are read and a nullable may be null.     |
| `ANullForANonNullableDoubleIsRefusedAsNotFinite`          | Fact   | A null for a non nullable double is refused as not finite.           |
| `ATokenThatIsNotANumberIsRefusedWithTheDocumentedMessage` | Theory | A token that is not a number is refused with the documented message. |
| `ANonFiniteValueIsRefusedWithTheDocumentedMessage`        | Theory | A non finite value is refused with the documented message.           |
| `ADoubleIsWrittenAsANumberAndANullableNullAsNull`         | Fact   | A double is written as a number and a nullable null as null.         |
| `OnlyDoubleAndNullableDoubleAreConvertible`               | Fact   | Only double and nullable double are convertible.                     |

### AdmissionExtensionsAuditTests

`Jube.Test.Audit.Ingestion.Context.Extensions.AdmissionExtensionsAuditTests` — 3 tests. Category: Unit. Collection:
PlatformHoldGate.

| Test                                                                        | Kind | Verifies                                                                                |
|-----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `AdmittingTwiceCountsOnceAndReleasingTwiceUncountsOnce`                     | Fact | Admitting twice counts once and releasing twice uncounts once.                          |
| `AdoptingAdmissionMovesTheCountWithoutChangingItAndOnlyTheHolderCanRelease` | Fact | Adopting admission moves the count without changing it and only the holder can release. |
| `AdoptingFromAContextThatWasNeverAdmittedAdmitsNothing`                     | Fact | Adopting from a context that was never admitted admits nothing.                         |

### QueueOwnerExtensionsAuditTests

`Jube.Test.Audit.Ingestion.Context.Extensions.QueueOwnerExtensionsAuditTests` — 1 test. Category: Unit.

| Test                                                                                 | Kind | Verifies                                                                                              |
|--------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `TheOwnerCombinesTheTenantAndTheModelGuidSoTheSameGuidInAnotherTenantIsAnotherOwner` | Fact | The owner combines the tenant and the model guid so the same guid in another tenant is another owner. |

### WriteResponseStageAuditTests

`Jube.Test.Audit.Ingestion.Context.Extensions.WriteResponseStageAuditTests` — 4 tests. Category: Service. Collection:
PlatformHoldGate.

| Test                                                                                             | Kind | Verifies                                                                                                       |
|--------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `AThePartialSwitchWritesPascalCaseAndTheFullSwitchWritesCamelCaseWithTheBodyEqualToTheJsonAsync` | Fact | A the partial switch writes pascal case and the full switch writes camel case with the body equal to the json. |
| `TheFullResponseHidesStagesAndLogsUnlessFlaggedButTheArchivedPayloadKeepsThemAsync`              | Fact | The full response hides stages and logs unless flagged but the archived payload keeps them.                    |
| `EveryAnsweredTransactionIsQueuedForTheArchiveExactlyOnceWithItsQueuedDateAsync`                 | Fact | Every answered transaction is queued for the archive exactly once with its queued date.                        |
| `OnlyAnAsynchronousContextPublishesItsCompletedResponseToTheCallbackAsync`                       | Fact | Only an asynchronous context publishes its completed response to the callback.                                 |

### InvokeConfigurationDefaultsAuditTests

`Jube.Test.Audit.Ingestion.DynamicEnvironment.InvokeConfigurationDefaultsAuditTests` — 1 test. Category: Unit.

| Test                                                        | Kind   | Verifies                                                             |
|-------------------------------------------------------------|--------|----------------------------------------------------------------------|
| `AnUnconfiguredSettingTakesTheDefaultTheInvokePathRelaysOn` | Theory | An unconfigured setting takes the default the invoke path relays on. |

### InvokeBodyLimitAuditTests

`Jube.Test.Audit.Ingestion.Endpoints.InvokeBodyLimitAuditTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                              | Kind   | Verifies                                                                                     |
|-----------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------|
| `AnOversizeChunkedBodyIsRefusedForItsSizeBeforeItsMissingLengthAsync`             | Fact   | An oversize chunked body is refused for its size before its missing length.                  |
| `TheBodyIsReadBeforeTheGuidIsResolvedSoSizeAndEmptinessAreRefusedForAnyGuidAsync` | Theory | The body is read before the guid is resolved so size and emptiness are refused for any guid. |

### TagMediaTypeAuditTests

`Jube.Test.Audit.Ingestion.Endpoints.TagMediaTypeAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                               | Kind   | Verifies                                                                                       |
|------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------|
| `OnlyAJsonMediaTypeIsAcceptedByTheTagRouteAndOthersAreRefusedWithAnEmptyBodyAsync` | Theory | Only a json media type is accepted by the tag route and others are refused with an empty body. |

### InvokeAsyncEnqueueAuditTests

`Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke.InvokeAsyncEnqueueAuditTests` — 4 tests. Category: Service.
Collection: PlatformHoldGate.

| Test                                                                              | Kind | Verifies                                                                                 |
|-----------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `AnAsynchronousInvocationOnlyQueuesAndAnswersWithTheCallbackTokenAsync`           | Fact | An asynchronous invocation only queues and answers with the callback token.              |
| `TheQueueLimitAdmitsExactlyTheConfiguredNumberAndRefusesTheNextAsync`             | Fact | The queue limit admits exactly the configured number and refuses the next.               |
| `AQueueLimitOfZeroRefusesEveryAsynchronousInvocationAsync`                        | Fact | A queue limit of zero refuses every asynchronous invocation.                             |
| `TheQueuedMessageCarriesTheRequestBytesTheArrivalDateAndTheIdempotencyStateAsync` | Fact | The queued message carries the request bytes the arrival date and the idempotency state. |

### InvokeAsyncRoundTripAuditTests

`Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke.InvokeAsyncRoundTripAuditTests` — 2 tests. Category: Service.
Collection: PlatformHoldGate.

| Test                                                              | Kind | Verifies                                                             |
|-------------------------------------------------------------------|------|----------------------------------------------------------------------|
| `TheAsynchronousAnswerThroughTheQueueIsTheSynchronousAnswerAsync` | Fact | The asynchronous answer through the queue is the synchronous answer. |
| `TheQueueDepthLimitIsKeptPerModelOwnerAsync`                      | Fact | The queue depth limit is kept per model owner.                       |

### InvokeCatchLadderAuditTests

`Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke.InvokeCatchLadderAuditTests` — 4 tests. Category: Service.
Collection: PlatformHoldGate.

| Test                                                                            | Kind | Verifies                                                                                  |
|---------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `AGeneralErrorIsLoggedAndSwallowedLeavingNoResponseAndNothingArchivedAsync`     | Fact | A general error is logged and swallowed leaving no response and nothing archived.         |
| `ACancellationPropagatesUnloggedAndNothingIsArchivedAsync`                      | Fact | A cancellation propagates unlogged and nothing is archived.                               |
| `AReferenceDateInTheFutureIsRefusedWithoutAnUpsertAnArchiveOrALoggedErrorAsync` | Fact | A reference date in the future is refused without an upsert an archive or a logged error. |
| `AFailureOfAQueuedTransactionIsDeadLetteredAsProcessingFailedNotSwallowedAsync` | Fact | A failure of a queued transaction is dead lettered as processing failed not swallowed.    |

### InvokeFailureAfterResponseAuditTests

`Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke.InvokeFailureAfterResponseAuditTests` — 4 tests. Category: Service.
Collection: PlatformHoldGate.

| Test                                                                                          | Kind | Verifies                                                                                               |
|-----------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `AFailureAfterTheResponseIsWrittenIsSwallowedAndTheTransactionStaysDurableAndIdempotentAsync` | Fact | A failure after the response is written is swallowed and the transaction stays durable and idempotent. |
| `ACancelledInvocationReleasesItsClaimSoTheSameBodyIsTakenOverUnderTheSameGuidAsync`           | Fact | A cancelled invocation releases its claim so the same body is taken over under the same guid.          |
| `ARejectedFutureReferenceDateIsReleasedNotRememberedSoItIsRefusedEveryTimeAsync`              | Fact | A rejected future reference date is released not remembered so it is refused every time.               |
| `ASwallowedGeneralErrorLeavesTheClaimTakenOverByTheNextCallAsync`                             | Fact | A swallowed general error leaves the claim taken over by the next call.                                |

### InvokeImplicitAsyncAuditTests

`Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke.InvokeImplicitAsyncAuditTests` — 1 test. Category: Service.
Collection: PlatformHoldGate.

| Test                                                                        | Kind | Verifies                                                                         |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `AnImplicitAsynchronousInvocationThatFinishesInTimeIsAnOrdinaryAnswerAsync` | Fact | An implicit asynchronous invocation that finishes in time is an ordinary answer. |

### InvokeImplicitAsyncTimeoutAuditTests

`Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke.InvokeImplicitAsyncTimeoutAuditTests` — 1 test. Category: Service.
Collection: PlatformHoldGate.

| Test                                                     | Kind | Verifies                                                  |
|----------------------------------------------------------|------|-----------------------------------------------------------|
| `TheExplicitAsynchronousRouteWinsOverImplicitAsyncAsync` | Fact | The explicit asynchronous route wins over implicit async. |

### InvokeLengthGuardAuditTests

`Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke.InvokeLengthGuardAuditTests` — 2 tests. Category: Unit. Collection:
PlatformHoldGate.

| Test                                                       | Kind | Verifies                                                        |
|------------------------------------------------------------|------|-----------------------------------------------------------------|
| `AnEmptyStreamWithALimitIsRefusedBeforeAnythingRunsAsync`  | Fact | An empty stream with a limit is refused before anything runs.   |
| `ABodyOneByteOverTheLimitIsRefusedBeforeAnythingRunsAsync` | Fact | A body one byte over the limit is refused before anything runs. |

### InvokeOrchestratorAuditTests

`Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke.InvokeOrchestratorAuditTests` — 4 tests. Category: Service.
Collection: PlatformHoldGate.

| Test                                                                         | Kind | Verifies                                                                          |
|------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `ASynchronousInvocationAnswersWithTheParsedEntryAndCountsTheInvocationAsync` | Fact | A synchronous invocation answers with the parsed entry and counts the invocation. |
| `TheResponseTimePipelineRecordsTheStagesInOrderAsync`                        | Fact | The response time pipeline records the stages in order.                           |
| `ABodyExactlyAtTheByteLimitIsAcceptedBecauseTheLimitIsInclusiveAsync`        | Fact | A body exactly at the byte limit is accepted because the limit is inclusive.      |
| `AnEmptyBodyWithNoByteLimitIsProcessedWithDefaultsAsync`                     | Fact | An empty body with no byte limit is processed with defaults.                      |

### InvokeParallelAuditTests

`Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke.InvokeParallelAuditTests` — 1 test. Category: Service. Collection:
PlatformHoldGate.

| Test                                                                    | Kind | Verifies                                                                      |
|-------------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `SixtyFourParallelInvocationsDoNotCrossTalkAndAreEachArchivedOnceAsync` | Fact | Sixty four parallel invocations do not cross talk and are each archived once. |

### RebuildContextAuditTests

`Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke.RebuildContextAuditTests` — 2 tests. Category: Unit.

| Test                                                                                              | Kind | Verifies                                                                                                           |
|---------------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------|
| `AQueuedTransactionIsRebuiltWithTheDatesTheSamplingDecisionAndTheIdempotencyStateItWasQueuedWith` | Fact | A queued transaction is rebuilt with the dates the sampling decision and the idempotency state it was queued with. |
| `TheSamplingDecisionMadeOnArrivalIsCarriedAndNotDrawnAgain`                                       | Fact | The sampling decision made on arrival is carried and not drawn again.                                              |

### JsonExtractorAssumeLocalAuditTests

`Jube.Test.Audit.Ingestion.Extraction.JsonExtractorAssumeLocalAuditTests` — 4 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                                |
|---------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------|
| `AnOffsetlessDateIsLocalOnlyWhenTheSettingSaysTrueIgnoringCase`           | Theory | An offsetless date is local only when the setting says true ignoring case.              |
| `ADateCarryingZIsUniversalUnderEverySetting`                              | Theory | A date carrying z is universal under every setting.                                     |
| `WhenTheSettingIsNotConfiguredTheDefaultIsToAssumeLocal`                  | Fact   | When the setting is not configured the default is to assume local.                      |
| `AReferenceDateLocationOfNowIgnoresTheBodyDateAndAnyOtherLocationReadsIt` | Fact   | A reference date location of now ignores the body date and any other location reads it. |

### JsonExtractorDataTypeTableAuditTests

`Jube.Test.Audit.Ingestion.Extraction.JsonExtractorDataTypeTableAuditTests` — 1 test. Category: Unit.

| Test                                                                           | Kind   | Verifies                                                                                        |
|--------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `EachDataTypeIsStoredAsItsOwnTypeInThePayloadAndInTheMatchingArchiveKeyColumn` | Theory | Each data type is stored as its own type in the payload and in the matching archive key column. |

### JsonExtractorDocumentShapeAuditTests

`Jube.Test.Audit.Ingestion.Extraction.JsonExtractorDocumentShapeAuditTests` — 3 tests. Category: Unit.

| Test                                                                                    | Kind   | Verifies                                                                                                  |
|-----------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------|
| `OnlyTheFirstObjectIsReadAndAnythingAfterItIsIgnoredAndADuplicatedKeyTakesTheLastValue` | Theory | Only the first object is read and anything after it is ignored and a duplicated key takes the last value. |
| `ADocumentThatIsNotOneCompleteObjectIsRefusedWithAJsonException`                        | Theory | A document that is not one complete object is refused with a json exception.                              |
| `AnObjectNestedSixtyFiveLevelsDeepIsRefusedWithAJsonException`                          | Fact   | An object nested sixty five levels deep is refused with a json exception.                                 |

### JsonExtractorEncodingAuditTests

`Jube.Test.Audit.Ingestion.Extraction.JsonExtractorEncodingAuditTests` — 1 test. Category: Unit.

| Test                                                            | Kind   | Verifies                                                                   |
|-----------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `TheSameDocumentIsReadIntactWhateverItsEncodingOrByteOrderMark` | Theory | The same document is read intact whatever its encoding or byte order mark. |

### JsonExtractorEntryAuditTests

`Jube.Test.Audit.Ingestion.Extraction.JsonExtractorEntryAuditTests` — 2 tests. Category: Unit.

| Test                                                       | Kind   | Verifies                                                              |
|------------------------------------------------------------|--------|-----------------------------------------------------------------------|
| `ScalarEntryValuesAreRenderedAsTheirJsonTokenText`         | Theory | Scalar entry values are rendered as their json token text.            |
| `AnObjectOrArrayEntryValueIsRenderedAsItsIndentedJsonText` | Theory | An object or array entry value is rendered as its indented json text. |

### JsonExtractorJsonPathAuditTests

`Jube.Test.Audit.Ingestion.Extraction.JsonExtractorJsonPathAuditTests` — 2 tests. Category: Unit.

| Test                                                                                | Kind | Verifies                                                                                            |
|-------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `FullJsonPathFiltersSlicesAndBracketNamesSelectASingleToken`                        | Fact | Full json path filters slices and bracket names select a single token.                              |
| `APathMatchingSeveralTokensIsAbsentWithoutADefaultAndTakesTheDefaultWhenOneIsGiven` | Fact | A path matching several tokens is absent without a default and takes the default when one is given. |

### JsonExtractorNullAndDefaultAuditTests

`Jube.Test.Audit.Ingestion.Extraction.JsonExtractorNullAndDefaultAuditTests` — 2 tests. Category: Unit.

| Test                                                                             | Kind | Verifies                                                                                          |
|----------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `AJsonNullIsTheEmptyStringForTextAndMissingForNumbersWithBooleanFalseAndDateNow` | Fact | A json null is the empty string for text and missing for numbers with boolean false and date now. |
| `AMissingMemberTakesItsTypedDefaultAndAPresentNullDoesNot`                       | Fact | A missing member takes its typed default and a present null does not.                             |

### JsonExtractorReferenceDateAuditTests

`Jube.Test.Audit.Ingestion.Extraction.JsonExtractorReferenceDateAuditTests` — 2 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                             |
|-----------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------|
| `AnOffsetReferenceDateIsConvertedToUtcAndAddedToThePayload`           | Theory | An offset reference date is converted to utc and added to the payload.               |
| `AReferenceDateThatIsNotAReadableDateStringFallsBackToNowOnBothPaths` | Theory | A reference date that is not a readable date string falls back to now on both paths. |

### RequestFieldExtractionConvertAuditTests

`Jube.Test.Audit.Ingestion.Extraction.RequestFieldExtractionConvertAuditTests` — 4 tests. Category: Unit.

| Test                                                           | Kind   | Verifies                                                                    |
|----------------------------------------------------------------|--------|-----------------------------------------------------------------------------|
| `AnIntegerFieldAcceptsOnlyAWholeNumberThatFitsAnInt`           | Theory | An integer field accepts only a whole number that fits an int.              |
| `ADoubleFieldAcceptsDecimalsExponentsAndNaNAndRefusesText`     | Theory | A double field accepts decimals exponents and na n and refuses text.        |
| `ABooleanFieldIsTrueOnlyForTrueIgnoringCaseOrOneAndNeverFails` | Theory | A boolean field is true only for true ignoring case or one and never fails. |
| `AStringIpOrUnknownTypedFieldKeepsTheTextAsItIs`               | Theory | A string ip or unknown typed field keeps the text as it is.                 |

### RequestFieldExtractionDateAuditTests

`Jube.Test.Audit.Ingestion.Extraction.RequestFieldExtractionDateAuditTests` — 5 tests. Category: Unit.

| Test                                                                              | Kind   | Verifies                                                                                         |
|-----------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------|
| `ADateIsReadInInvariantCultureAndReturnedAsUtcTakingAnOffsetlessValueAsUniversal` | Theory | A date is read in invariant culture and returned as utc taking an offsetless value as universal. |
| `AnUnreadableDateNeverThrowsAndFallsBackToTheClock`                               | Theory | An unreadable date never throws and falls back to the clock.                                     |
| `ADefaultFallbackIsANumberOfDaysBackFromNowAndAPresentValueIgnoresTheDefault`     | Theory | A default fallback is a number of days back from now and a present value ignores the default.    |
| `AssumeLocalReadsTheZoneOfTheHostAsItWasBeforeTheProcessWasPinnedToUtc`           | Fact   | Assume local reads the zone of the host as it was before the process was pinned to utc.          |
| `AssumeLocalTreatsAnOffsetlessValueAsTheHostZoneAndLeavesAnExplicitOffsetAlone`   | Fact   | Assume local treats an offsetless value as the host zone and leaves an explicit offset alone.    |

### DateHelperAuditTests

`Jube.Test.Audit.Ingestion.Helpers.DateHelperAuditTests` — 6 tests. Category: Unit.

| Test                                                            | Kind   | Verifies                                                                    |
|-----------------------------------------------------------------|--------|-----------------------------------------------------------------------------|
| `ElapsedUnitsTruncateAndCalendarUnitsCountTheBoundariesCrossed` | Theory | Elapsed units truncate and calendar units count the boundaries crossed.     |
| `CrossingTheTurnOfTheYearCountsOneCalendarUnit`                 | Theory | Crossing the turn of the year counts one calendar unit.                     |
| `ANegativeSpanTruncatesTowardZero`                              | Theory | A negative span truncates toward zero.                                      |
| `AFourYearSpanAcrossALeapDayIsMeasuredInEachUnit`               | Theory | A four year span across a leap day is measured in each unit.                |
| `TheWeekBoundaryFollowsTheFirstDayOfTheWeekOfTheCurrentCulture` | Theory | The week boundary follows the first day of the week of the current culture. |
| `AnUndefinedIntervalIsZero`                                     | Fact   | An undefined interval is zero.                                              |

### ImplicitAsyncInvocationTrackerAuditTests

`Jube.Test.Audit.Ingestion.ImplicitAsync.ImplicitAsyncInvocationTrackerAuditTests` — 1 test. Category: Unit.

| Test                                                                                       | Kind | Verifies                                                                                             |
|--------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `AnOverdueInvocationIsCountedPerModelUntilItCompletesOrFaultsAndTheOutcomeIsRecordedAsync` | Fact | An overdue invocation is counted per model until it completes or faults and the outcome is recorded. |

### AmqpInboundConsumerParseModelAuditTests

`Jube.Test.Audit.Ingestion.InboundQueue.AmqpInboundConsumerParseModelAuditTests` — 2 tests. Category: Unit.

| Test                                                               | Kind | Verifies                                                                           |
|--------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `TheModelHeaderIsReadFromUtf8BytesAsMasterDidAndFromAStringAsWell` | Fact | The model header is read from utf 8 bytes as master did and from a string as well. |
| `AnythingElseGivesNoModelAndNeverThrows`                           | Fact | Anything else gives no model and never throws.                                     |

### InboundQueueBackoffAuditTests

`Jube.Test.Audit.Ingestion.InboundQueue.InboundQueueBackoffAuditTests` — 1 test. Category: Unit.

| Test                                                      | Kind   | Verifies                                                            |
|-----------------------------------------------------------|--------|---------------------------------------------------------------------|
| `TheBackoffDoublesFromFiveSecondsAndIsCappedAtTheMaximum` | Theory | The backoff doubles from five seconds and is capped at the maximum. |

### ConditionalConnectionCloseMiddlewareAuditTests

`Jube.Test.Audit.Ingestion.Middlewares.ConditionalConnectionCloseMiddlewareAuditTests` — 1 test. Category: Unit.

| Test                                                              | Kind | Verifies                                                              |
|-------------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `TheResponseCarriesConnectionCloseAndTheNextHandlerRunsOnceAsync` | Fact | The response carries connection close and the next handler runs once. |

### EmptyBodyGuardMiddlewareAuditTests

`Jube.Test.Audit.Ingestion.Middlewares.EmptyBodyGuardMiddlewareAuditTests` — 9 tests. Category: Unit.

| Test                                                                                    | Kind   | Verifies                                                                                            |
|-----------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `ABodyDeclaredEmptyIsRefusedForEveryStateChangingMethodAsync`                           | Theory | A body declared empty is refused for every state changing method.                                   |
| `AnEmptyChunkedPostIsRefusedButAnEmptyChunkedDeleteAndAGetAreNotAsync`                  | Fact   | An empty chunked post is refused but an empty chunked delete and a get are not.                     |
| `AnEndpointThatDoesNotAcceptJsonIsNotGuardedAsync`                                      | Fact   | An endpoint that does not accept json is not guarded.                                               |
| `AnEndpointWithNoAcceptsMetadataIsNotGuardedAsync`                                      | Fact   | An endpoint with no accepts metadata is not guarded.                                                |
| `ABodyWithAnEscapedNulOrAnOverflowingNumberIsRefusedAsync`                              | Theory | A body with an escaped nul or an overflowing number is refused.                                     |
| `ABodyWithARawNulByteIsRefusedAsync`                                                    | Fact   | A body with a raw nul byte is refused.                                                              |
| `ABodyThatOnlyLooksHostileIsPassedOnRewoundAndReadableInFullAsync`                      | Theory | A body that only looks hostile is passed on rewound and readable in full.                           |
| `ABodyOfExactlyFourMebibytesIsPassedOnAndOneByteMoreIsRefusedUnreadAsync`               | Fact   | A body of exactly four mebibytes is passed on and one byte more is refused unread.                  |
| `AnEndpointWithItsOwnLargerLimitIsInspectedUpToThatLimitAndTheServerLimitIsRaisedAsync` | Fact   | An endpoint with its own larger limit is inspected up to that limit and the server limit is raised. |

### RequestHardeningCsrfAuditTests

`Jube.Test.Audit.Ingestion.Middlewares.RequestHardeningCsrfAuditTests` — 7 tests. Category: Unit.

| Test                                                                                | Kind   | Verifies                                                                                     |
|-------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------|
| `ACookieSessionPostIsJudgedBySecFetchSiteWhenTheBrowserSendsItAsync`                | Theory | A cookie session post is judged by sec fetch site when the browser sends it.                 |
| `WithoutSecFetchSiteTheOriginOrRefererMustMatchTheHostAsync`                        | Theory | Without sec fetch site the origin or referer must match the host.                            |
| `ACookiePostWithNeitherOriginNorRefererIsRefusedAsync`                              | Fact   | A cookie post with neither origin nor referer is refused.                                    |
| `TheForwardedHostCountsAsTheRequestHostAsync`                                       | Fact   | The forwarded host counts as the request host.                                               |
| `ACallerThatPresentsACredentialHeaderIsNeverOriginCheckedAsync`                     | Theory | A caller that presents a credential header is never origin checked.                          |
| `ARequestWithoutTheSessionCookieOrWithTheCheckSwitchedOffIsNeverOriginCheckedAsync` | Fact   | A request without the session cookie or with the check switched off is never origin checked. |
| `OnlyTheSideEffectingGetsAreRefusedWhenCrossSiteAsync`                              | Theory | Only the side effecting gets are refused when cross site.                                    |

### RequestHardeningMiddlewareAuditTests

`Jube.Test.Audit.Ingestion.Middlewares.RequestHardeningMiddlewareAuditTests` — 12 tests. Category: Unit.

| Test                                                                            | Kind   | Verifies                                                                                |
|---------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------|
| `ANulByteOrItsPercentEncodingInThePathOrQueryIsRefusedAsync`                    | Theory | A nul byte or its percent encoding in the path or query is refused.                     |
| `AnEncodedPercentFollowedByTwoZerosIsNotANulAndIsPassedOnAsync`                 | Fact   | An encoded percent followed by two zeros is not a nul and is passed on.                 |
| `AnOrdinaryRequestIsPassedOnExactlyOnceAsync`                                   | Fact   | An ordinary request is passed on exactly once.                                          |
| `AJsonBodyThatIsTheNullLiteralIsRefusedForEveryStateChangingMethodAsync`        | Theory | A json body that is the null literal is refused for every state changing method.        |
| `ABodyThatOnlyResemblesNullIsPassedOnWithTheBodyRewoundAsync`                   | Theory | A body that only resembles null is passed on with the body rewound.                     |
| `TheNullLiteralIsOnlyRefusedForStateChangingJsonRequestsAsync`                  | Fact   | The null literal is only refused for state changing json requests.                      |
| `TheNullLiteralCheckIsSkippedForTheRoutesThatAnswerForThemselvesAsync`          | Theory | The null literal check is skipped for the routes that answer for themselves.            |
| `OnlyABodyShorterThanTheInspectionWindowIsTestedForTheNullLiteralAsync`         | Theory | Only a body shorter than the inspection window is tested for the null literal.          |
| `EveryResponseIsStampedNosniffUnlessTheHandlerSetItsOwnValueAsync`              | Fact   | Every response is stamped nosniff unless the handler set its own value.                 |
| `ABadHttpRequestFromTheHandlerBecomesItsOwnStatusWithoutAnExceptionAsync`       | Fact   | A bad http request from the handler becomes its own status without an exception.        |
| `InvalidUtf8AndAnUnknownCharsetBecome400AndAnyOtherFailureStillPropagatesAsync` | Fact   | Invalid utf 8 and an unknown charset become 400 and any other failure still propagates. |
| `NegotiateAuthenticationIsNotFoundUnlessSwitchedOnAsync`                        | Fact   | Negotiate authentication is not found unless switched on.                               |

### BuildFullJsonContractAuditTests

`Jube.Test.Audit.Ingestion.Models.Payload.BuildFullJsonContractAuditTests` — 8 tests. Category: Unit.

| Test                                                                         | Kind | Verifies                                                                                                               |
|------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------|
| `TheFullResponseCarriesTheThirtySixMasterMembersInMasterOrder`               | Fact | The full response carries the thirty six master members in master order.                                               |
| `EveryMemberAddedSinceMasterIsAppendedAfterTheLastMasterMember`              | Fact | Every member added since master is appended after the last master member.                                              |
| `NullMembersAreOmittedAndDefaultValuedMembersAreWrittenAsLiterals`           | Fact | Null members are omitted and default valued members are written as literals.                                           |
| `ThePayloadKeepsItsOriginalKeyCasingAndWritesEachValueWithItsOwnJsonType`    | Fact | The payload keeps its original key casing and writes each value with its own json type.                                |
| `TheNumericAndActivationSectionsKeepTheirKeysAndValues`                      | Fact | The numeric and activation sections keep their keys and values.                                                        |
| `TheAsyncCallbackTokenSerialisesToExactlyTheEntryGuidWithNoByteOrderMark`    | Fact | The async callback token serialises to exactly the entry guid with no byte order mark.                                 |
| `MembersAddedSinceMasterAreAbsentUnlessTheirFeatureIsUsedExceptTheOutcomeId` | Fact | Members added since master, graph and svirfd included, are absent unless their feature is used, except the outcome id. |
| `TheGraphAndSvirfdMembersAppearOnlyWhenTheModelArchivesThem`                 | Fact | The graph and svirfd members appear only when the model archives a graph entity or a Svirfd entry.                     |

### BuildPartialResponseContractAuditTests

`Jube.Test.Audit.Ingestion.Models.Payload.BuildPartialResponseContractAuditTests` — 10 tests. Category: Unit.

| Test                                                                                                        | Kind   | Verifies                                                                                                                         |
|-------------------------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------|
| `AnEmptySnapshotGivesTheSixHeaderMembersAnEmptyPayloadAndTheTaskPerformance`                                | Fact   | An empty snapshot gives the six header members an empty payload and the task performance.                                        |
| `OnlyRequestPathsFlaggedForTheResponseAppearInThePayloadWithTheirOwnJsonTypes`                              | Fact   | Only request paths flagged for the response appear in the payload with their own json types.                                     |
| `EachNumericSectionCarriesOnlyTheItemsFlaggedForTheResponse`                                                | Fact   | Each numeric section carries only the items flagged for the response.                                                            |
| `AnActivationRuleIsReturnedOnlyWhenFlaggedAndOnlyWhenItActivated`                                           | Fact   | An activation rule is returned only when flagged and only when it activated.                                                     |
| `NoSectionAppearsWhenNothingIsFlaggedForTheResponseEvenIfTheEngineProducedValues`                           | Fact   | No section appears when nothing is flagged for the response even if the engine produced values.                                  |
| `EveryFlaggedKindIsPresentInTheDocumentedOrderWithItsNumericShape`                                          | Fact   | Every flagged kind is present in the documented order with its numeric shape.                                                    |
| `TheStagesAndLogsMembersFollowTheTraceAndLogFlags`                                                          | Theory | The stages and logs members follow the trace and log flags.                                                                      |
| `LogsAreOmittedWhenFlaggedButNullAndPipelineAndWrapperStatsOnlyWhenPresent`                                 | Fact   | Logs are omitted when flagged but null and pipeline and wrapper stats only when present.                                         |
| `AnInlineFunctionFlaggedForTheResponseCarriesItsValueWithTheMatchingJsonTypeAndOneNotFlaggedIsNeverAMember` | Fact   | An inline function flagged for the response carries its value with the matching json type and one not flagged is never a member. |
| `TheResponseElevationMemberKeepsMastersMembersWithTheirPascalCaseNamesAndJsonTypes`                         | Fact   | The response elevation member keeps masters members with their pascal case names and json types.                                 |

### IdempotentReplayMarkerAuditTests

`Jube.Test.Audit.Ingestion.Response.IdempotentReplayMarkerAuditTests` — 4 tests. Category: Unit.

| Test                                                                         | Kind   | Verifies                                                                                  |
|------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------|
| `AJsonObjectIsMarkedBeforeItsClosingBraceAndAnythingElseIsReturnedUnchanged` | Theory | A json object is marked before its closing brace and anything else is returned unchanged. |
| `ANonJsonContentTypeIsReturnedAsTheSameInstance`                             | Theory | A non json content type is returned as the same instance.                                 |
| `AnEmptyOrNullBodyIsReturnedAsGiven`                                         | Fact   | An empty or null body is returned as given.                                               |
| `AnXmlResponseIsMarkedBeforeItsClosingRootAndLoadsAsXml`                     | Theory | An xml response is marked before its closing root and loads as xml.                       |

### CallbackRouteAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.CallbackRouteAuditTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                 | Kind   | Verifies                                                                   |
|----------------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `ADeliveredCallbackIsDeletedAndCannotBeReadTwiceAsync`               | Fact   | A delivered callback is deleted and cannot be read twice.                  |
| `ACallbackThatArrivesWhileTheCallerWaitsIsDeliveredByteForByteAsync` | Fact   | A callback that arrives while the caller waits is delivered byte for byte. |
| `ACompletedCallbackIsReturnedWhateverTheTimeoutTextAsync`            | Theory | A completed callback is returned whatever the timeout text.                |
| `ACallbackIsDeliveredWithItsOwnContentTypeOrJsonByDefaultAsync`      | Theory | A callback is delivered with its own content type or json by default.      |

### InvokeAcceptHeaderAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokeAcceptHeaderAuditTests` — 1 test. Category: Service. Collection:
Database.

| Test                                                               | Kind   | Verifies                                                                |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------|
| `TheInvokeResponseIsAlwaysJsonWhateverTheAcceptHeaderAsksForAsync` | Theory | The invoke response is always json whatever the accept header asks for. |

### InvokeConfigurationEffectAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokeConfigurationEffectAuditTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                        | Kind | Verifies                                                         |
|-------------------------------------------------------------|------|------------------------------------------------------------------|
| `TheInvokeBodyLimitIsInclusiveAtFourThousandBytesAsync`     | Fact | The invoke body limit is inclusive at four thousand bytes.       |
| `OneKeyGovernsTheTagAndExhaustiveRoutesAsWellAsInvokeAsync` | Fact | One key governs the tag and exhaustive routes as well as invoke. |

### InvokeFullResponseContractAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokeFullResponseContractAuditTests` — 1 test. Category: Service. Collection:
Database.

| Test                                                                     | Kind | Verifies                                                                       |
|--------------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `TheFullResponseCarriesTheMasterMembersInOrderWithTheRequestValuesAsync` | Fact | The full response carries the master members in order with the request values. |

### InvokeHttpCountersAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokeHttpCountersAuditTests` — 3 tests. Category: Service. Collection:
Database.

| Test                                                                          | Kind   | Verifies                                                                              |
|-------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------|
| `ASynchronousInvocationCountsOneRequestAndOneModelCallAndNoAsyncOrErrorAsync` | Fact   | A synchronous invocation counts one request and one model call and no async or error. |
| `AnySecondRouteSegmentCountsAsAnAsyncCallAndOnlyAsyncAnswersWithATokenAsync`  | Theory | Any second route segment counts as an async call and only async answers with a token. |
| `AnEngineErrorIsAnEmpty500CountedOnceAsAnErrorAndLoggedAsync`                 | Fact   | An engine error is an empty 500 counted once as an error and logged.                  |

### InvokeHttpCountersByRouteAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokeHttpCountersByRouteAuditTests` — 1 test. Category: Service. Collection:
Database.

| Test                                                                | Kind   | Verifies                                                                  |
|---------------------------------------------------------------------|--------|---------------------------------------------------------------------------|
| `EachRouteMovesItsOwnCountersAndTheRequestCounterByExactlyOneAsync` | Theory | Each route moves its own counters and the request counter by exactly one. |

### InvokeParallelHttpAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokeParallelHttpAuditTests` — 1 test. Category: Service. Collection:
Database.

| Test                                                                            | Kind | Verifies                                                                              |
|---------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `ThirtyTwoSynchronousAndThirtyTwoAsynchronousCallersEachGetTheirOwnAnswerAsync` | Fact | Thirty two synchronous and thirty two asynchronous callers each get their own answer. |

### InvokePartialResponseContractAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokePartialResponseContractAuditTests` — 1 test. Category: Service.
Collection: Database.

| Test                                                                               | Kind | Verifies                                                                                    |
|------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `TheDefaultPublicResponseStartsWithTheSixHeaderMembersInOrderAndIsPascalCaseAsync` | Fact | The default public response starts with the six header members in order and is pascal case. |

### InvokePublicGateAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokePublicGateAuditTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                                                     | Kind   | Verifies                                                                                             |
|------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `WithThePublicControllerSwitchedOffEveryInvokeRouteIsNotFoundAndCountsNothingAsync`      | Theory | With the public controller switched off every invoke route is not found and counts nothing.          |
| `TheBatchRouteIsNotFoundWithThePublicControllerSwitchedOffBeforeItsMediaTypeIsReadAsync` | Fact   | The batch route is not found with the public controller switched off, before its media type is read. |

### InvokeQueueFullAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokeQueueFullAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                  |
|-----------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `AFullAsynchronousQueueAnswersTooManyRequestsWithRetryAfterAndLeavesNoClaimAsync` | Fact | A full asynchronous queue answers too many requests with retry after and leaves no claim. |

### InvokeRefusalOrderAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokeRefusalOrderAuditTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                                                    | Kind | Verifies                                                                                         |
|-----------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `AnUngrantedModelAndAnUnknownModelRefuseWithTheSameBodiesForEveryMalformedRequestAsync` | Fact | An ungranted model and an unknown model refuse with the same bodies for every malformed request. |
| `AChunkedBodyIsRefusedAsNotFoundForAnUnknownModelAndForbiddenForAnUngrantedUserAsync`   | Fact | A chunked body is refused as not found for an unknown model and forbidden for an ungranted user. |

### InvokeRouteMatrixAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokeRouteMatrixAuditTests` — 6 tests. Category: Service. Collection:
Database.

| Test                                                                                         | Kind   | Verifies                                                                                                    |
|----------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------|
| `EveryGuidFormTheGuidParserAcceptsReachesTheModelAsync`                                      | Theory | Every guid form the guid parser accepts reaches the model.                                                  |
| `OnlyTheWordAsyncInAnyCasingAnswersWithTheCallbackTokenAsync`                                | Theory | Only the word async in any casing answers with the callback token.                                          |
| `TheModelRouteReadsTheRawBodyWhateverTheContentTypeAsync`                                    | Theory | The model route reads the raw body whatever the content type.                                               |
| `AWrongVerbIsRefusedWithMethodNotAllowedAndNothingIsCountedAsync`                            | Theory | A wrong verb is refused with method not allowed and nothing is counted.                                     |
| `ACallbackTokenThatIsNotAGuidIsNotFoundAsync`                                                | Fact   | A callback token that is not a guid is not found.                                                           |
| `APostToTheCallbackPathIsReadAsAnInvokeOfAModelNamedCallbackAndIsNotFoundAfterCountingAsync` | Fact   | A post to the callback path is read as an invoke of a model named callback and is not found after counting. |

### InvokeTenantIsolationAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokeTenantIsolationAuditTests` — 4 tests. Category: Service. Collection:
Database.

| Test                                                                            | Kind   | Verifies                                                                                                |
|---------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------|
| `EveryRouteAnswersEachPrincipalWithItsOwnStatusAndRefusalsHaveEmptyBodiesAsync` | Theory | Every route answers each principal with its own status and refusals have empty bodies.                  |
| `TheQueueRouteRefusesAnUnpermittedCallerBeforeItReadsTheBodyAsync`              | Theory | The queue route refuses an unpermitted caller, of the same or another tenant, before it reads the body. |
| `TheBatchRouteAnswersAnUnknownInstanceBeforeItLooksAtTheMediaTypeAsync`         | Fact   | The batch route answers an unknown instance before it looks at the media type.                          |
| `ACallbackIsScopedByTenantSoAForeignCallerCannotReadOrConsumeItAsync`           | Fact   | A callback is scoped by tenant so a foreign caller cannot read or consume it.                           |

### InvokeUnicodeAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.InvokeUnicodeAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                        | Kind | Verifies                                                                              |
|-----------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `ANonAsciiEntryIdRoundTripsCodePointForCodePointWithoutAByteOrderMarkAsync` | Fact | A non ascii entry id round trips code point for code point without a byte order mark. |

### SanctionRouteAuditTests

`Jube.Test.Audit.Ingestion.Service.Invoke.SanctionRouteAuditTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                   | Kind | Verifies                                                   |
|--------------------------------------------------------|------|------------------------------------------------------------|
| `TheSanctionSearchIsRateLimitedPerUserAsync`           | Fact | The sanction search is rate limited per user.              |
| `ARefusedSanctionSearchIsLoggedAtWarnWithTheUserAsync` | Fact | A refused sanction search is logged at WARN with the user. |

