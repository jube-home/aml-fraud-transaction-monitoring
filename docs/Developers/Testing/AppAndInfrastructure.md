---
layout: default
title: Application and Infrastructure
nav_order: 23
parent: Testing
grand_parent: Developers
---

# Application and Infrastructure

Tests of application plumbing: configuration, middlewares, HTTP adaptation, cryptography, clustering, task cancellation,
validations and the web application firewall.

## App code

### AuthorizationHeaderParameterOperationFilterTests

`Jube.Test.App.Code.AuthorizationHeaderParameterOperationFilterTests` — 4 tests. Category: Unit.

| Test                                                                                    | Kind | Verifies                                                                                              |
|-----------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `ApplyDoesNotThrowAndAddsSecurityRequirementsForAMinimalApiEndpointWithNoMethodInfo`    | Fact | Apply does not throw and adds security requirements for a minimal api endpoint with no method info.   |
| `ApplyAddsSecurityRequirementsForAControllerActionWithoutAllowAnonymous`                | Fact | Apply adds security requirements for a controller action without allow anonymous.                     |
| `ApplyDoesNotAddSecurityRequirementsForAControllerActionDecoratedWithAllowAnonymous`    | Fact | Apply does not add security requirements for a controller action decorated with allow anonymous.      |
| `ApplyDoesNotAddSecurityRequirementsForTheUnauthenticatedLoginPathEvenWithNoMethodInfo` | Fact | Apply does not add security requirements for the unauthenticated login path even with no method info. |

### BackgroundJobStartListTests

`Jube.Test.App.BackgroundJobStartListTests` — 7 tests. Category: Unit.

| Test                                                            | Kind   | Verifies                                                                                                                                                                              |
|-----------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AnEntryThatCannotBeStartedLeavesTheEntriesAfterItToStartAsync` | Fact   | An entry of the start list that throws while starting is logged by name and does not stop the entries after it.                                                                       |
| `AnEntryThatIsSwitchedOffIsNeitherPreparedNorRegistered`        | Theory | A job whose enable setting is not True is neither prepared nor registered.                                                                                                            |
| `AJobThatCannotBeResolvedFailsTheStartRatherThanBeingSkipped`   | Fact   | A job whose class or dependencies cannot be resolved throws while the start list is composed, so the host does not start without it.                                                  |
| `TheJobsAreResolvedWhereAFailureStopsTheStart`                  | Fact   | The jobs needed before the server listens are started from Program ahead of the host, and the rest are composed before the try in Configure, so a resolution failure stops the start. |
| `TheServerListensOnlyAfterTheWaitForTheIpIntelligenceIndex`     | Fact   | The server starts listening only after the wait for the IP intelligence index, and a stop signal is heard during that wait.                                                           |
| `TheRevokedSessionSweepRunsOnlyWithAPositiveInterval`           | Theory | The revoked session sweep is started only with a positive interval.                                                                                                                   |
| `ARegistryRefreshThatFailsOnTheFirstLoadIsTriedAgainAsync`      | Fact   | A web application firewall registry load that fails the first time is recorded and tried again on the next interval.                                                                  |

### FirstResponderThresholdChangeDtoValidatorTests

`Jube.Test.Validations.FirstResponderThresholdChangeDtoValidatorTests` — 7 tests. Category: Unit.

| Test                                               | Kind   | Verifies                                                   |
|----------------------------------------------------|--------|------------------------------------------------------------|
| `AThresholdWithinItsLimitsIsAccepted`              | Theory | A threshold within its limits is accepted.                 |
| `AThresholdOutsideItsLimitsIsRefusedWithOneReason` | Theory | A threshold outside its limits is refused with one reason. |
| `TheMaximumIsTheOneGivenForTheUnit`                | Fact   | The maximum is the one given for the unit.                 |
| `SwitchingACheckOffNeedsNoThreshold`               | Fact   | Switching a check off needs no threshold.                  |
| `AChangeThatLeavesTheDefaultIsRefused`             | Fact   | A change that leaves the default is refused.               |
| `AFixedThresholdCannotBeGivenAValue`               | Fact   | A fixed threshold cannot be given a value.                 |
| `ANoteLongerThanFiveHundredCharactersIsRefused`    | Fact   | A note longer than five hundred characters is refused.     |

### HealthRequestDtoValidatorTests

`Jube.Test.Validations.HealthRequestDtoValidatorTests` — 3 tests. Category: Unit.

| Test                                                         | Kind   | Verifies                                                              |
|--------------------------------------------------------------|--------|-----------------------------------------------------------------------|
| `AWindowFromOneToSixtyMinutesOrNoneIsAccepted`               | Theory | A window from one to sixty minutes or none is accepted.               |
| `AWindowOutsideOneToSixtyMinutesIsRefused`                   | Theory | A window outside one to sixty minutes is refused.                     |
| `KnownFamiliesAreAcceptedAndUnknownOrRepeatedOnesAreRefused` | Fact   | Known families are accepted and unknown or repeated ones are refused. |

### CanonicalPathDocumentFilterTests

`Jube.Test.App.Code.CanonicalPathDocumentFilterTests` — 2 tests. Category: Unit.

| Test | Kind | Verifies |
|------|------|----------|
| `APathPublishedWithATrailingSlashIsPublishedWithoutItAndEveryOtherPathIsLeftAsItIs` | Fact | A path of the OpenAPI document that ends in a slash is published without it; a path with a parameter and the root are left as they are. |
| `APathPublishedBothWaysKeepsTheOperationsOfBothUnderTheOneWithoutTheSlash` | Fact | A path published with and without the slash becomes one path holding the operations of both. |

### SortParameterOperationFilterTests

`Jube.Test.App.Code.SortParameterOperationFilterTests` — 2 tests. Category: Unit.

| Test | Kind | Verifies |
|------|------|----------|
| `TheSortOfAListIsPublishedAsTheColumnsItsGridSortsByWithTheDefaultFirstAndTheTwoDirections` | Fact | The OpenAPI document gives the sortField of a list as the columns its grid sorts by, the default first, and sortDirection as desc and asc, each with its first value as the example; other parameters are left alone. |
| `APathThatIsNotTheListOfAGridKeepsItsSortFieldFreeAndStillPublishesTheTwoDirections` | Fact | A path with no grid keeps a free sortField with no example and still publishes the two directions. |

### WafAttackFlushServiceTests

`Jube.Test.App.Code.WafAttackFlushServiceTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                    | Kind | Verifies                                                                                                                                                                            |
|-------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AttacksCapturedBeforeTheJobIsCancelledAreFlushedByTheFinalFlushAsync`  | Fact | Attacks still queued when the job is cancelled, after requests have drained, are written by the final flush, which runs in a finally because the timer wait throws on cancellation. |
| `AnAttackCarryingANulCharacterIsStoredWithTheCharacterMadeVisibleAsync` | Fact | An attack whose matched value carries a NUL character is stored with the character written as a visible backslash and zero, so the flush of the others does not fail.               |

### GraphFirstBuildGateTests

`Jube.Test.App.Code.GraphFirstBuildGateTests` — 4 tests. Category: Unit.

| Test                                                                       | Kind | Verifies                                                                                                                                                                                                                                       |
|----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheGateIsClosedUntilABuildCycleSucceeds`                                  | Fact | The gate stays closed for a skipped, a failed and an incomplete build cycle and opens on the first complete, successful one.                                                                                                                   |
| `TheHubsCycleWaitsForTheFirstSuccessfulBuildAndThenRunsAtOnceAsync`        | Fact | A job with the gate does not start its first cycle until the gate opens, and starts at once when it does.                                                                                                                                      |
| `TheHubsCycleStopsWaitingAfterTheLongestWaitWhenNoBuildEverCompletesAsync` | Fact | Where no build cycle ever completes (here one that is skipped for want of the archive key index), a job with the gate still starts its first cycle once the longest wait has passed on a stepped clock, not before, and the gate stays closed. |
| `ACycleWithNoGateRunsAtOnceAsync`                                          | Fact | A job with no gate starts its first cycle at once.                                                                                                                                                                                             |

### CaseNarrativeRefreshJobsTests

`Jube.Test.App.Code.CaseNarrativeRefreshJobsTests` — 3 tests. Category: Unit.

| Test                                                          | Kind | Verifies                                                                                                                      |
|---------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------|
| `ACaseVisibleOnlyToALaterConfiguredUserIsStillRefreshedAsync` | Fact | A requested refresh tries each configured narrative user in order, so a case visible only to a later user is still refreshed. |
| `ACaseNoConfiguredUserCanSeeLogsAWarningNamingTheCaseAsync`   | Fact | When every configured user finds the case not eligible the refresh logs a warning naming the case id.                         |
| `AnyOutcomeOtherThanNotEligibleStopsTheSearchAsync`           | Fact | Any outcome other than not eligible ends the search over the configured users.                                                |

### UtcDateTimeJsonConverterTests

`Jube.Test.App.Code.UtcDateTimeJsonConverterTests` — 8 tests. Category: Unit.

| Test                                                                | Kind | Verifies                                                                        |
|---------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `AnUnspecifiedDateTimeSerialisesWithTheUtcSuffix`                   | Fact | An unspecified date time serialises with the utc suffix.                        |
| `AUtcDateTimeSerialisesUnchangedWithTheUtcSuffix`                   | Fact | A utc date time serialises unchanged with the utc suffix.                       |
| `ALocalDateTimeSerialisesAsItsUtcInstant`                           | Fact | A local date time serialises as its utc instant.                                |
| `ANullableDateTimeSerialisesWithTheUtcSuffixAndNullStaysNull`       | Fact | A nullable date time serialises with the utc suffix and null stays null.        |
| `ADateTimeBoxedAsObjectInsideADictionarySerialisesWithTheUtcSuffix` | Fact | A date time boxed as object inside a dictionary serialises with the utc suffix. |
| `AnOffsetlessStringDeserialisesAsThatWallClockTimeInUtc`            | Fact | An offsetless string deserialises as that wall clock time in utc.               |
| `AnOffsetStringDeserialisesAsTheSameInstantInUtc`                   | Fact | An offset string deserialises as the same instant in utc.                       |
| `AZuluStringDeserialisesUnchangedInUtc`                             | Fact | A zulu string deserialises unchanged in utc.                                    |

## Optimistic concurrency

### ProcessTaskEndpointsMappingTests

`Jube.Test.App.Code.ProcessTaskEndpointsMappingTests` — 3 tests.
Category: Unit.

| Test                                                                   | Kind | Verifies                                                                             |
|------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `ACaseAreaRefusalRaisedWhileTheTaskIsActedOnAnswers403NotAServerError` | Fact | A case area refusal raised while the task is acted on answers403 not a server error. |
| `ACaseAreaConflictAnswers409`                                          | Fact | A case area conflict answers409.                                                     |
| `AnUnexpectedFailureStillAnswers500`                                   | Fact | An unexpected failure still answers500.                                              |

### ProcessMapEndpointsTests

`Jube.Test.App.Code.ProcessMapEndpointsTests` — 3 tests.
Category: Unit.

| Test                                                                                      | Kind | Verifies                                                                                                  |
|-------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------|
| `AnEngineThatCannotBeReachedLeavesTheCaseStatesListedWithoutTheTasksInsteadOfFailingThem` | Fact | An engine that cannot be reached leaves the case states listed without the tasks instead of failing them. |
| `AnInvalidOperationAndARefusalToListTasksAreAlsoLeftOut`                                  | Fact | An invalid operation and a refusal to list tasks are also left out.                                       |
| `AnyOtherFailureStillFailsTheRequest`                                                     | Fact | Any other failure still fails the request.                                                                |

### WireCompressionTests

`Jube.Test.App.Wire.WireCompressionTests` — 6 tests. Category: Unit.

| Test                                                                               | Kind   | Verifies                                                                                    |
|------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------|
| `ALargeResponseIsCompressedAndNamesItsCompressionAndDecodesBackToTheSameRowsAsync` | Fact   | A large response is compressed and names its compression and decodes back to the same rows. |
| `AResponseBelowTheThresholdIsLeftUncompressedAndNamesNoCompressionAsync`           | Fact   | A response below the threshold is left uncompressed and names no compression.               |
| `NoneLeavesEveryResponseUncompressedWhateverItsSizeAsync`                          | Fact   | None leaves every response uncompressed whatever its size.                                  |
| `TheBytesTheServerWroteAreTheBytesTheBrowserTestsDecode`                           | Fact   | The bytes the server wrote are the bytes the browser tests decode.                          |
| `ACompressedRequestBodyIsRefusedSoNoDecompressionIsEverDoneOnInputAsync`           | Fact   | A compressed request body is refused so no decompression is ever done on input.             |
| `OnlyTheTwoNamedCompressionsParse`                                                 | Theory | Only the two named compressions parse.                                                      |

### WireBytesTests

`Jube.Test.App.Wire.WireBytesTests` — 3 tests. Category: Unit.

| Test                                                      | Kind | Verifies                                                                                                    |
|-----------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------|
| `ABytesMemberHasABytesShapeAndTheRequestDtosAreEncodable` | Fact | A byte array member has the bytes wire shape and the preservation and case file request DTOs are encodable. |
| `APackageSurvivesAMessagePackRoundTripAsABinaryValue`     | Fact | A package survives a MessagePack round trip as a binary value rather than text.                             |
| `APackageSurvivesAJsonRoundTripAsBase64Text`              | Fact | A package survives a JSON round trip as base64 text.                                                        |

### WireColumnarJsonTests

`Jube.Test.App.Wire.WireColumnarJsonTests` — 10 tests. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                               |
|--------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `RowsAreWrittenOnceAsKeysAndColumnsWithMissingCellsAndNullRowsNamed`           | Fact | Rows are written once as keys and columns with missing cells and null rows named.      |
| `NoRowsAreWrittenAsAnEmptyGridWithNothingToDeclare`                            | Fact | No rows are written as an empty grid with nothing to declare.                          |
| `CellsKeepTheTextAnOrdinaryJsonResponseWouldGiveThem`                          | Fact | Cells keep the text an ordinary json response would give them.                         |
| `ADtoMemberOfRowsIsWrittenColumnarAndTheRestOfTheDtoIsOrdinaryJson`            | Fact | A dto member of rows is written columnar and the rest of the dto is ordinary json.     |
| `ARowGridIsAnsweredAsColumnarJsonWhenAskedForAndTheModeIsJsonAsync`            | Fact | A row grid is answered as columnar json when asked for and the mode is json.           |
| `AResponseWithoutRowGridsStaysOrdinaryJsonEvenWhenColumnarJsonIsAskedForAsync` | Fact | A response without row grids stays ordinary json even when columnar json is asked for. |
| `AClientThatDoesNotAskForColumnarJsonGetsTheOrdinaryJsonRowsAsync`             | Fact | A client that does not ask for columnar json gets the ordinary json rows.              |
| `MessagePackIsPreferredWhenTheModeAllowsItAndBothAreAskedForAsync`             | Fact | Message pack is preferred when the mode allows it and both are asked for.              |
| `JsonModeFallsBackToColumnarJsonWhereMessagePackIsAskedForButNotAllowedAsync`  | Fact | Json mode falls back to columnar json where message pack is asked for but not allowed. |
| `MixedModeAnswersAPlainResponseAsJsonAndARowGridAsMessagePackAsync`            | Fact | Mixed mode answers a plain response as json and a row grid as message pack.            |

### WireGeneratedDecodersTests

`Jube.Test.App.Wire.WireGeneratedDecodersTests` — 10 tests. Category: Unit.

| Test                                                                                       | Kind | Verifies                                                                                                 |
|--------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------|
| `TheTypesHashIgnoresTypesFromOutsideTheDtoAssemblyButTheFullHashDoesNot`                   | Fact | The types hash ignores types from outside the dto assembly but the full hash does not.                   |
| `TheSchemaAllowsGeneratedDecodersByDefaultAndNamesTheSwitchWhenItIsOff`                    | Fact | The schema allows generated decoders by default and names the switch when it is off.                     |
| `TheGeneratedDecodersCommittedWithTheUserInterfaceAreExactlyWhatTheServerWouldGenerateNow` | Fact | The generated decoders committed with the user interface are exactly what the server would generate now. |
| `WritingThenCheckingLeavesNothingStaleAndAnEditIsDetected`                                 | Fact | Writing then checking leaves nothing stale and an edit is detected.                                      |
| `AShapeThatNamesATypeOutsideTheDtoAssemblyStopsTheBuildInsteadOfSkippingAConversion`       | Fact | A shape that names a type outside the dto assembly stops the build instead of skipping a conversion.     |
| `ATypesFileCarriesTheHashAndTheTypesInTheShapeTheBrowserSchemaHas`                         | Fact | A types file carries the hash and the types in the shape the browser schema has.                         |
| `TheSameSchemaAlwaysGeneratesTheSameBytes`                                                 | Fact | The same schema always generates the same bytes.                                                         |
| `OnlyTypesFromTheDtoAssemblyAreGeneratedAndTheMapNamesThemByTheirFullNames`                | Fact | Only types from the dto assembly are generated and the map names them by their full names.               |
| `ListsMapsRowGridsAndNestedListsAreComposedAndPlainMembersAreReadDirectly`                 | Fact | Lists maps row grids and nested lists are composed and plain members are read directly.                  |
| `EachDtoBecomesOneFunctionThatReadsItsMembersByPositionInSchemaOrder`                      | Fact | Each dto becomes one function that reads its members by position in schema order.                        |

### WireGenerationTests

`Jube.Test.App.Wire.WireGenerationTests` — 3 tests. Category: Unit.

| Test                                                                                 | Kind   | Verifies                                                                                          |
|--------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------|
| `OnlyTheTwoWireFlagsTakeTheApplicationOutOfServingMode`                              | Theory | Only the two wire flags take the application out of serving mode.                                 |
| `GeneratingWritesBothFilesThenReportsThemCurrentAndLeavesThemUntouchedTheSecondTime` | Fact   | Generating writes both files then reports them current and leaves them untouched the second time. |
| `CheckingSucceedsOnCurrentFilesAndFailsWithTheStaleNamesWhenOneIsEdited`             | Fact   | Checking succeeds on current files and fails with the stale names when one is edited.             |

### WireGenericClosureTests

`Jube.Test.App.Wire.WireGenericClosureTests` — 4 tests. Category: Unit.

| Test                                                                            | Kind   | Verifies                                                                                      |
|---------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `AClosedGenericTypeAndItsArgumentAreInTheGeneratedSetWhateverCollectionWrapsIt` | Theory | A closed generic type and its argument are in the generated set whatever collection wraps it. |
| `AMemberTypedAsAClosedGenericIsFollowedToItsFields`                             | Fact   | A member typed as a closed generic is followed to its fields.                                 |
| `EveryTypeTheSchemaHoldsIsInTheGeneratedSetAndSoGetsAGeneratedDecoder`          | Fact   | Every type the schema holds is in the generated set and so gets a generated decoder.          |
| `ARowGridBehindAGenericResponseIsStillSeenAsCarryingRows`                       | Fact   | A row grid behind a generic response is still seen as carrying rows.                          |

### WireEncryptionBodyLimitsTests

`Jube.Test.App.Wire.WireEncryptionBodyLimitsTests` — 4 tests. Category: Unit.

| Test                                                                             | Kind   | Verifies                                                                                                             |
|----------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------|
| `AWellFormedSealedBodyReachesTheEndpointAsync`                                   | Fact   | A well formed sealed body reaches the endpoint.                                                                      |
| `ASealedBodyWithNoDeclaredLengthIsRefusedBeforeItIsBufferedAsync`                | Fact   | A sealed body with no declared length is refused before it is buffered.                                              |
| `ASealedBodyDeclaringMoreThanSixtyFourMegabytesIsRefusedBeforeItIsBufferedAsync` | Fact   | A sealed body declaring more than sixty four megabytes is refused before it is buffered and no replay claim is made. |
| `AnInnerTypeOutsideJsonAndMessagePackIsRefusedAsync`                             | Theory | An inner type outside json and message pack is refused and no replay claim is made.                                  |

### WireEncryptionEndToEndTests

`Jube.Test.App.Wire.WireEncryptionEndToEndTests` — 20 tests. Category: Unit.

| Test                                                                                   | Kind   | Verifies                                                                                        |
|----------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `AJsonBodyRoundTripsAndNeitherDirectionIsReadableOnTheWireAsync`                       | Fact   | A json body round trips and neither direction is readable on the wire.                          |
| `ALargeResponseIsCompressedBeforeItIsSealedSoEncryptionDoesNotCostTheCompressionAsync` | Fact   | A large response is compressed before it is sealed so encryption does not cost the compression. |
| `AMessagePackBodyAlsoRoundTripsInsideTheEnvelopeAsync`                                 | Fact   | A message pack body also round trips inside the envelope.                                       |
| `ABodylessReadHasItsResponseEncryptedAsync`                                            | Fact   | A bodyless read has its response encrypted.                                                     |
| `AnErrorResponseIsEncryptedTooAndKeepsItsStatusAsync`                                  | Fact   | An error response is encrypted too and keeps its status.                                        |
| `ARequestWithoutTheKeyHeaderIsServedAsBeforeSoEncryptionIsPerRequestAsync`             | Fact   | A request without the key header is served as before so encryption is per request.              |
| `ATamperedBodyIsRejectedAsync`                                                         | Fact   | A tampered body is rejected.                                                                    |
| `ABodySealedForAnotherPathCannotBeReplayedAtThisOneAsync`                              | Fact   | A body sealed for another path cannot be replayed at this one.                                  |
| `AnIdenticalRequestIsRejectedTheSecondTimeAsync`                                       | Fact   | An identical request is rejected the second time.                                               |
| `ARequestRepeatedAtAnotherNodeSharingTheSameRespIsRejectedAsync`                       | Fact   | A request repeated at another node sharing the same redis is rejected.                          |
| `ARespFailureRejectsTheRequestRatherThanSkippingTheReplayCheckAsync`                   | Fact   | A redis failure rejects the request rather than skipping the replay check.                      |
| `ARequestOutsideTheClockSkewIsRejectedAsync`                                           | Theory | A request outside the clock skew is rejected.                                                   |
| `AKeyWrappedForADifferentServerIsRejectedAsync`                                        | Fact   | A key wrapped for a different server is rejected.                                               |
| `AMalformedKeyHeaderIsRejectedWithoutAnErrorAsync`                                     | Theory | A malformed key header is rejected without an error.                                            |
| `AnAttackInsideAnEncryptedBodyIsStillBlockedByTheWafAsync`                             | Theory | An attack inside an encrypted body is still blocked by the waf.                                 |
| `AnUnauthenticatedCallerCannotMakeTheServerAttemptADecryptionAsync`                    | Fact   | An unauthenticated caller cannot make the server attempt a decryption.                          |
| `TheSealedFormIsNonceCiphertextAndTagAndOnlyOpensWithTheSameKeyAndContext`             | Fact   | The sealed form is nonce ciphertext and tag and only opens with the same key and context.       |
| `TwoSealsOfTheSamePlaintextNeverShareANonce`                                           | Fact   | Two seals of the same plaintext never share a nonce.                                            |
| `APublicKeyThatIsNotTheHalfOfThePrivateKeyIsRefusedAtStartup`                          | Fact   | A public key that is not the half of the private key is refused at startup.                     |
| `AKeyShorterThan2048BitsIsRefusedAtStartup`                                            | Fact   | A key shorter than2048 bits is refused at startup.                                              |

### WireEncryptionInteropTests

`Jube.Test.App.Wire.WireEncryptionInteropTests` — 3 tests. Category: Unit.

| Test                                                             | Kind | Verifies                                                                      |
|------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `AKeyWrappedByWebCryptoIsUnwrappedByTheServer`                   | Fact | A key wrapped by web crypto is unwrapped by the server.                       |
| `AMessageSealedByWebCryptoIsOpenedByTheServerWithTheSameContext` | Fact | A message sealed by web crypto is opened by the server with the same context. |
| `TheServerPublishesTheSubjectPublicKeyInfoTheBrowserImports`     | Fact | The server publishes the subject public key info the browser imports.         |

### WireEndToEndTests

`Jube.Test.App.Wire.WireEndToEndTests` — 11 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                             |
|-----------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `AGetAsksingForMessagePackComesBackAsMessagePackWithItsShapeAsync`          | Fact | A get asksing for message pack comes back as message pack with its shape.            |
| `AGetWithoutTheAcceptHeaderIsStillJsonAsync`                                | Fact | A get without the accept header is still json.                                       |
| `AMessagePackPostIsBoundByTheOrdinaryJsonBinderAndEchoedAsMessagePackAsync` | Fact | A message pack post is bound by the ordinary json binder and echoed as message pack. |
| `ARoutedPutWithAParameterBindsBothTheRouteValueAndTheMessagePackBodyAsync`  | Fact | A routed put with a parameter binds both the route value and the message pack body.  |
| `AJsonPostIsUntouchedAndAnswersJsonAsync`                                   | Fact | A json post is untouched and answers json.                                           |
| `AnErrorAnswersJsonEvenWhenMessagePackWasAskedForAsync`                     | Fact | An error answers json even when message pack was asked for.                          |
| `AResponseTypeThatCannotBeEncodedFallsBackToJsonAsync`                      | Fact | A response type that cannot be encoded falls back to json.                           |
| `GarbageMessagePackIsA400NotA500Async`                                      | Fact | Garbage message pack is a400 not a500.                                               |
| `TheSchemaNamesTheRequestRoutesAndItsHashMatchesTheResponseHeaderAsync`     | Fact | The schema names the request routes and its hash matches the response header.        |
| `AStaleSchemaHashIsRevalidatedEveryTimeAndNeverCachedAsImmutableAsync`      | Fact | A stale schema hash is revalidated every time and never cached as immutable.         |
| `AnUnchangedSchemaIsAnsweredWithNotModifiedWhenTheEntityTagMatchesAsync`    | Fact | An unchanged schema is answered with not modified when the entity tag matches.       |

### WireEndpointCoverageTests

`Jube.Test.App.Wire.WireEndpointCoverageTests` — 3 tests. Category: Unit.

| Test                                                               | Kind | Verifies                                                                      |
|--------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `EveryDeclaredApiResponseAndJsonRequestTypeCanTravelAsMessagePack` | Fact | Every declared api response and json request type can travel as message pack. |
| `EveryEndpointThatDeclaresNoResponseTypeIsAKnownReviewedException` | Fact | Every endpoint that declares no response type is a known reviewed exception.  |
| `VersionHistoryPayloadsCanTravelAsMessagePack`                     | Fact | Version history payloads can travel as message pack.                          |

### WireFormatterTests

`Jube.Test.App.Wire.WireFormatterTests` — 23 tests. Category: Unit.

| Test                                                                | Kind   | Verifies                                                                      |
|---------------------------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `DateTimeAlwaysComesBackAsTheSameUtcInstant`                        | Theory | Date time always comes back as the same utc instant.                          |
| `DateTimeOffsetComesBackAsTheSameInstantAtZeroOffset`               | Fact   | Date time offset comes back as the same instant at zero offset.               |
| `NullableDateTimeOffsetKeepsNull`                                   | Fact   | Nullable date time offset keeps null.                                         |
| `DynamicCellsOfTheTypesJsonWritesAsTextComeOutAsExactlyThatText`    | Fact   | Dynamic cells of the types json writes as text come out as exactly that text. |
| `ADatabaseNullInADynamicCellIsWrittenAsNull`                        | Fact   | A database null in a dynamic cell is written as null.                         |
| `NullableValuesAreWrittenExactlyAsTheirNonNullableForm`             | Fact   | Nullable values are written exactly as their non nullable form.               |
| `NullableValuesRoundTripAndKeepNull`                                | Fact   | Nullable values round trip and keep null.                                     |
| `NonFiniteNullableDoubleIsRejectedOnRead`                           | Fact   | Non finite nullable double is rejected on read.                               |
| `NonFiniteDoubleIsRejectedOnRead`                                   | Theory | Non finite double is rejected on read.                                        |
| `IntegerIsAcceptedWhereADoubleIsExpected`                           | Fact   | Integer is accepted where a double is expected.                               |
| `DecimalTravelsAsANumber`                                           | Fact   | Decimal travels as a number.                                                  |
| `RowDictionariesCarryMixedRuntimeValues`                            | Fact   | Row dictionaries carry mixed runtime values.                                  |
| `UntypedMapsComeBackAsStringKeyedDictionaries`                      | Fact   | Untyped maps come back as string keyed dictionaries.                          |
| `ACharTravelsAsAOneCharacterStringLikeJson`                         | Fact   | A char travels as a one character string like json.                           |
| `AMultiCharacterStringIsRejectedWhereACharIsExpected`               | Fact   | A multi character string is rejected where a char is expected.                |
| `ColumnarRowsRestoreEveryRowExactlyIncludingMissingKeysAndNullRows` | Fact   | Columnar rows restore every row exactly including missing keys and null rows. |
| `ColumnarRowsKeepTheRowCountOfEmptyDictionariesAndOfNoRows`         | Fact   | Columnar rows keep the row count of empty dictionaries and of no rows.        |
| `ColumnarRowsKeepColumnOrderAndTypedStringValues`                   | Fact   | Columnar rows keep column order and typed string values.                      |
| `ColumnarRowsAreMuchSmallerThanTheSameRowsWrittenAsMaps`            | Fact   | Columnar rows are much smaller than the same rows written as maps.            |
| `MalformedColumnarRowsAreRejected`                                  | Theory | Malformed columnar rows are rejected.                                         |
| `ColumnarRowsWriteExactlyTheBytesTheBrowserCodecWrites`             | Fact   | Columnar rows write exactly the bytes the browser codec writes.               |
| `ColumnarRowsReadTheBytesTheBrowserCodecWrites`                     | Fact   | Columnar rows read the bytes the browser codec writes.                        |
| `ExcessiveNestingIsRejected`                                        | Fact   | Excessive nesting is rejected.                                                |

### WireHttpCompressionTests

`Jube.Test.App.Wire.WireHttpCompressionTests` — 10 tests. Category: Unit.

| Test                                                                           | Kind   | Verifies                                                                               |
|--------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `OnlyTheThreeNamedHttpCompressionsParse`                                       | Theory | Only the three named http compressions parse.                                          |
| `OnlyTheThreeEffortLevelsParseAndTheNoCompressionLevelIsRefused`               | Theory | Only the three effort levels parse and the no compression level is refused.            |
| `TheChosenLevelReachesBothProviderOptionsAndCompressionIsAllowedOverHttps`     | Fact   | The chosen level reaches both provider options and compression is allowed over https.  |
| `BrotliCompressesWithBrotliAndNeverFallsBackToGzipAsync`                       | Fact   | Brotli compresses with brotli and never falls back to gzip.                            |
| `GzipCompressesAJsonResponseForAClientThatAcceptsItAsync`                      | Fact   | Gzip compresses a json response for a client that accepts it.                          |
| `GzipDoesNotUseBrotliEvenForAClientThatPrefersItAsync`                         | Fact   | Gzip does not use brotli even for a client that prefers it.                            |
| `AClientThatAcceptsNoEncodingGetsThePlainBodyAsync`                            | Fact   | A client that accepts no encoding gets the plain body.                                 |
| `MessagePackIsNotCompressedASecondTimeWhileTheMessagePackCompressionIsOnAsync` | Fact   | Message pack is not compressed a second time while the message pack compression is on. |
| `MessagePackIsCompressedHereWhenTheMessagePackCompressionIsOffAsync`           | Fact   | Message pack is compressed here when the message pack compression is off.              |
| `ASealedEnvelopeAndAnEventStreamAreNeverCompressedAsync`                       | Fact   | A sealed envelope and an event stream are never compressed.                            |

### WireCharMemberTests

`Jube.Test.App.Wire.WireCharMemberTests` — 3 tests. Category: Unit.

| Test                                                    | Kind | Verifies                                                            |
|---------------------------------------------------------|------|---------------------------------------------------------------------|
| `ACharMemberOfADtoTravelsAsAOneCharacterStringBothWays` | Fact | A char member of a DTO travels as a one character string both ways. |
| `ACharMemberSentAsAStringByTheSpaIsAccepted`            | Fact | A char member sent as a string by the SPA is accepted.              |
| `EveryDtoCharMemberUsesTheStringFormatter`              | Fact | Every DTO char member uses the string formatter.                    |

### WireMediaTypeTests

`Jube.Test.App.Wire.WireMediaTypeTests` — 3 tests. Category: Unit.

| Test                                                  | Kind   | Verifies                                                                                                                                      |
|-------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------|
| `AMessagePackBodyIsRecognisedOnlyByItsExactMediaType` | Theory | A MessagePack body is recognised only when its Content-Type parses to exactly application/x-msgpack; a prefix with trailing text is not.      |
| `AnEncryptedBodyIsRecognisedOnlyByItsExactMediaType`  | Theory | An encrypted body is recognised only when its Content-Type parses to exactly application/x-jube-encrypted.                                    |
| `AnAcceptedFormatIsRecognisedOnlyByItsExactMediaType` | Theory | MessagePack and columnar JSON answers are chosen only when the Accept header parses and names the exact media type with a quality above zero. |

### WireModeTests

`Jube.Test.App.Wire.WireModeTests` — 9 tests. Category: Unit.

| Test                                                                                 | Kind   | Verifies                                                                                        |
|--------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `JsonModeNeverWritesMessagePackEvenWhenAskedAsync`                                   | Fact   | Json mode never writes message pack even when asked.                                            |
| `MixedModeWritesMessagePackOnlyForResponsesThatCarryRowGridsAsync`                   | Fact   | Mixed mode writes message pack only for responses that carry row grids.                         |
| `MessagePackModeWritesMessagePackForEveryEncodableResponseAsync`                     | Fact   | Message pack mode writes message pack for every encodable response.                             |
| `ARequestBodyInMessagePackIsRejectedBeforeItIsParsedUnlessTheModeIsMessagePackAsync` | Theory | A request body in message pack is rejected before it is parsed unless the mode is message pack. |
| `MessagePackModeAcceptsAMessagePackRequestBodyAsync`                                 | Fact   | Message pack mode accepts a message pack request body.                                          |
| `TheSchemaNamesTheModeAndTheHashChangesWithItSoTheClientRefetchesAfterARestart`      | Fact   | The schema names the mode and the hash changes with it so the client refetches after a restart. |
| `ARegistryBuiltWithoutOptionsDefaultsToMessagePack`                                  | Fact   | A registry built without options defaults to message pack.                                      |
| `OnlyTypesWhoseGraphContainsRowGridsCarryRows`                                       | Fact   | Only types whose graph contains row grids carry rows.                                           |
| `OnlyTheThreeNamedModesParse`                                                        | Theory | Only the three named modes parse.                                                               |

### WireStringKeyedMapTests

`Jube.Test.App.Wire.WireStringKeyedMapTests` — 7 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                               |
|-----------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `AMapKeyedByGuidIsWrittenExactlyAsAMapKeyedByTheTextOfTheGuid`        | Fact   | A map keyed by guid is written exactly as a map keyed by the text of the guid.         |
| `IntegerAndGuidKeyedMapsRoundTripThroughEveryDictionaryInterface`     | Fact   | Integer and guid keyed maps round trip through every dictionary interface.             |
| `TheKeysAreExactlyTheNamesTheJsonSerialiserGivesTheSameMap`           | Fact   | The keys are exactly the names the json serialiser gives the same map.                 |
| `AKeyThatIsNotAValidNumberIsRefusedRatherThanSilentlyDropped`         | Fact   | A key that is not a valid number is refused rather than silently dropped.              |
| `ANullMapStaysNull`                                                   | Fact   | A null map stays null.                                                                 |
| `TheSchemaDescribesAMapWithANumericOrGuidKeyJustAsAMapWithAStringKey` | Theory | The schema describes a map with a numeric or guid key just as a map with a string key. |
| `AMapWithAKeyTheWireCannotTextualiseStaysOffTheWire`                  | Fact   | A map with a key the wire cannot textualise stays off the wire.                        |

### WirePipelineTests

`Jube.Test.App.Wire.WirePipelineTests` — 10 tests. Category: Unit.

| Test                                                               | Kind   | Verifies                                                                |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------|
| `ABenignMessagePackBodyReachesTheEndpointAsTheEquivalentJsonAsync` | Fact   | Abenign message pack body reaches the endpoint as the equivalent json.  |
| `AnAttackCarriedInAMessagePackBodyIsStillBlockedByTheWafAsync`     | Theory | An attack carried in amessage pack body is still blocked by the waf.    |
| `TheSameAttackInJsonAndInMessagePackGetsTheSameVerdictAsync`       | Fact   | The same attack in json and in message pack gets the same verdict.      |
| `ANilBodyIsRejectedLikeTheJsonNullLiteralAsync`                    | Fact   | Anil body is rejected like the json null literal.                       |
| `MalformedBytesAreRejectedAs400WithoutReachingTheEndpointAsync`    | Theory | Malformed bytes are rejected as400 without reaching the endpoint.       |
| `ADeeplyNestedBodyIsRejectedAs400Async`                            | Fact   | Adeeply nested body is rejected as400.                                  |
| `ABodyPackedForAnotherSchemaIsRefusedBeforeItIsDecodedAsync`       | Theory | A body packed for another schema is refused before it is decoded.       |
| `AMessagePackBodyToAnEndpointThatTakesNoBodyIsRejectedAs415Async`  | Fact   | Amessage pack body to an endpoint that takes no body is rejected as415. |
| `AJsonRequestPassesThroughUntouchedAsync`                          | Fact   | Ajson request passes through untouched.                                 |
| `ANumberJsonCannotCarryIsRejectedAs400LikeTheJsonModeAsync`        | Theory | A number json cannot carry is rejected as400 like the json mode.        |

### WireRequestDefaultsTests

`Jube.Test.App.Wire.WireRequestDefaultsTests` — 5 tests. Category: Unit.

| Test                                                                     | Kind | Verifies                                                                               |
|--------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `TheSnapshotRequestCarriesItsInitialisers`                               | Fact | The snapshot request carries its initialisers.                                         |
| `AnEmptyBodyOverMessagePackEqualsAnEmptyBodyOverJsonForEveryRequestType` | Fact | An empty body over message pack equals an empty body over json for every request type. |
| `DefaultsAreTheSameOnASecondRegistry`                                    | Fact | Defaults are the same on a second registry.                                            |
| `GenerationCarriesNoDefaults`                                            | Fact | Generation carries no defaults.                                                        |
| `TheSchemaSurvivesBothTransports`                                        | Fact | The schema survives both transports.                                                   |

### WireResponseFilterTests

`Jube.Test.App.Wire.WireResponseFilterTests` — 7 tests. Category: Unit.

| Test                                                               | Kind | Verifies                                                                  |
|--------------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `WithoutTheMessagePackAcceptHeaderTheResultIsLeftAsJsonAsync`      | Fact | Without the message pack accept header the result is left as json.        |
| `AnOkListIsWrittenAsMessagePackWithItsShapeAndSchemaHashAsync`     | Fact | An ok list is written as message pack with its shape and schema hash.     |
| `ABarePocoReturnedWithoutAnIResultIsAlsoWrittenAsMessagePackAsync` | Fact | A bare poco returned without an i result is also written as message pack. |
| `ErrorStatusesStayJsonSoTheClientErrorMappingIsUnchangedAsync`     | Fact | Error statuses stay json so the client error mapping is unchanged.        |
| `ACreatedResultIsWrittenAsMessagePackWithItsStatusAsync`           | Fact | A created result is written as message pack with its status.              |
| `ATypeThatCannotBeEncodedFallsBackToJsonAsync`                     | Fact | A type that cannot be encoded falls back to json.                         |
| `PlainTextAndEmptyResultsAreNotTouchedAsync`                       | Fact | Plain text and empty results are not touched.                             |

### WireRoundTripTests

`Jube.Test.App.Wire.WireRoundTripTests` — 5 tests. Category: Unit.

| Test                                                          | Kind | Verifies                                                                |
|---------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `EveryDtoTypeHasAWireShape`                                   | Fact | Every dto type has awire shape.                                         |
| `KeysAreUniqueWithinEveryHierarchy`                           | Fact | Keys are unique within every hierarchy.                                 |
| `EveryDtoSurvivesAMessagePackRoundTripUnchangedInItsJsonForm` | Fact | Every dto survives amessage pack round trip unchanged in its json form. |
| `SchemaFieldsAreInKeyOrderAndNamedAsTheJsonForm`              | Fact | Schema fields are in key order and named as the json form.              |
| `NullableValueTypesCarryAQuestionMarkAndCharHasItsOwnTag`     | Fact | Nullable value types carry aquestion mark and char has its own tag.     |

### WireEncryptionCachingTests

`Jube.Test.App.Wire.WireEncryptionCachingTests` — 16 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                       |
|-------------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `ASealedReadWithAMatchingTagIsServedInFullSealedAndUncacheableAsync`    | Fact | A sealed read with a matching tag is served in full sealed and uncacheable.    |
| `TheSameReadUnsealedIsAnswered304WithItsCacheHeadersAsync`              | Fact | The same read unsealed is answered 304 with its cache headers.                 |
| `ASealedReadWithIfModifiedSinceIsServedInFullAsync`                     | Fact | A sealed read with If-Modified-Since is served in full.                        |
| `ASealedEndpointDoesNotSeeTheCacheConditionalsButStillSeesIfMatchAsync` | Fact | A sealed endpoint does not see the cache conditionals but still sees If-Match. |
| `AnUnsealedEndpointSeesAllThreeConditionalsAsync`                       | Fact | An unsealed endpoint sees all three conditionals.                              |
| `ASealedSchemaReadIgnoresItsTagAndIsNotStorableAsync`                   | Fact | A sealed schema read ignores its tag and is not storable.                      |
| `ASealedReadKeepsItsShapeAndSchemaHeadersInClearAsync`                  | Fact | A sealed read keeps its shape and schema headers in clear.                     |
| `ASealedErrorIsNotStorableAsync`                                        | Fact | A sealed error is not storable.                                                |
| `ASealedNoContentAnswerIsNotSealedAsync`                                | Fact | A sealed no content answer is not sealed.                                      |
| `ASealedEmptySuccessPassesThroughUnsealedAsync`                         | Fact | A sealed empty success passes through unsealed.                                |
| `ASealedWriteForAnotherSchemaIsRefusedInClearNamingTheCurrentOneAsync`  | Fact | A sealed write for another schema is refused in clear naming the current one.  |
| `RepeatingARefusedEnvelopeIsRefusedAsAReplayAsync`                      | Fact | Repeating a refused envelope is refused as a replay.                           |
| `AFreshEnvelopeWithTheRightHashAfterARefusalSucceedsAsync`              | Fact | A fresh envelope with the right hash after a refusal succeeds.                 |
| `ABadTimeIsRejectedBeforeAnyConditionalIsHonouredAsync`                 | Fact | A bad time is rejected before any conditional is honoured.                     |
| `AnInvalidWrappedKeyIsRejectedBeforeAnyConditionalIsHonouredAsync`      | Fact | An invalid wrapped key is rejected before any conditional is honoured.         |
| `ALargeSealedReadWithATagIsCompressedSealedAndUncacheableAsync`         | Fact | A large sealed read with a tag is compressed sealed and uncacheable.           |

### WireFormModelEntityTagTests

`Jube.Test.App.Wire.WireFormModelEntityTagTests` — 15 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                          |
|-----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `TheTagJoinsTheModelHashToTheWireSchemaHashAsync`                           | Fact | The tag joins the model hash to the wire schema hash.                             |
| `AMessagePackResponseNamesTheSchemaThatItsTagEndsWithAsync`                 | Fact | A MessagePack response names the schema that its tag ends with.                   |
| `TheExactTagIsAnswered304WithItsCacheHeadersAsync`                          | Fact | The exact tag is answered 304 with its cache headers.                             |
| `TheTagFormWithoutTheSchemaHashIsNoLongerCurrentAsync`                      | Fact | The tag form without the schema hash is no longer current.                        |
| `TwoNodesShareTheModelHashAndDifferInTheSchemaHashAsync`                    | Fact | Two nodes share the model hash and differ in the schema hash.                     |
| `ABodyCachedFromTheOtherNodeIsNeverRevalidatedAsCurrentAsync`               | Fact | A body cached from the other node is never revalidated as current.                |
| `TheLanguageChangesTheModelHashOnlyAsync`                                   | Fact | The language changes the model hash only.                                         |
| `TheWeakFormOfTheTagIsAnswered304Async`                                     | Fact | The weak form of the tag is answered 304.                                         |
| `AListOfTagsThatContainsTheCurrentOneIsAnswered304Async`                    | Fact | A list of tags that contains the current one is answered 304.                     |
| `TheCultureCookieWinsOverTheAcceptLanguageHeaderAsync`                      | Fact | The culture cookie wins over the accept language header.                          |
| `TheCultureQueryWinsOverTheAcceptLanguageHeaderAsync`                       | Fact | The culture query wins over the accept language header.                           |
| `AnEnglishTagIsNotCurrentForAPolishRequestAsync`                            | Fact | An English tag is not current for a Polish request.                               |
| `AnUnsupportedLanguageGetsTheEnglishTagAsync`                               | Fact | An unsupported language gets the English tag.                                     |
| `ConcurrentFirstReadsAllGetOneTagAsync`                                     | Fact | Concurrent first reads all get one tag.                                           |
| `TheJsonAndMessagePackRepresentationsShareOneTagSeparatedByVaryAcceptAsync` | Fact | The JSON and MessagePack representations share one tag separated by Vary: Accept. |

### WireGoldenCorpusTests

`Jube.Test.App.Wire.WireGoldenCorpusTests` — 6 tests. Category: Unit.

| Test                                                                | Kind | Verifies                                                                        |
|---------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `TheCommittedServerCorpusIsExactlyWhatTheServerWouldWriteNow`       | Fact | The committed server corpus is exactly what the server would write now.         |
| `TheCorpusCarriesTheTypesHashOfTheRegistryAndOfTheCompiledDecoders` | Fact | The corpus carries the types hash of the registry and of the compiled decoders. |
| `GeneratingTheCorpusTwiceGivesIdenticalBytes`                       | Fact | Generating the corpus twice gives identical bytes.                              |
| `WhatTheBrowserPacksBindsToExactlyWhatItsJsonWouldHaveBoundTo`      | Fact | What the browser packs binds to exactly what its JSON would have bound to.      |
| `TheTwoHalvesOfTheCorpusWereGeneratedTogether`                      | Fact | The two halves of the corpus were generated together.                           |
| `EveryRequestShapeHasBothVariantsInTheClientHalf`                   | Fact | Every request shape has both variants in the client half.                       |

### WireRequestFuzzTests

`Jube.Test.App.Wire.WireRequestFuzzTests` — 7 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                             |
|-----------------------------------------------------------------|------|----------------------------------------------------------------------|
| `ASingleMutatedByteIsAnsweredOrRefusedForEveryRequestTypeAsync` | Fact | A single mutated byte is answered or refused for every request type. |
| `ATruncatedBodyIsAnsweredOrRefusedForEveryRequestTypeAsync`     | Fact | A truncated body is answered or refused for every request type.      |
| `RandomBytesAreAnsweredOrRefusedAsync`                          | Fact | Random bytes are answered or refused.                                |
| `TrailingBytesAreAnsweredOrRefusedAsync`                        | Fact | Trailing bytes are answered or refused.                              |
| `ExtraTrailingPositionsFromANewerClientAreIgnoredAsync`         | Fact | Extra trailing positions from a newer client are ignored.            |
| `MissingTrailingPositionsFromAnOlderClientTakeTheDefaultsAsync` | Fact | Missing trailing positions from an older client take the defaults.   |
| `AMutatedBodyForAnotherSchemaIsAlwaysAnswered412Async`          | Fact | A mutated body for another schema is always answered 412.            |

### WireRollingDeployTests

`Jube.Test.App.Wire.WireRollingDeployTests` — 12 tests. Category: Unit.

| Test                                                           | Kind   | Verifies                                                                 |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `ASchemaFromANodeIsAcceptedByThatNodeAsync`                    | Fact   | A schema from a node is accepted by that node.                           |
| `ASchemaFromTheOtherNodeIsRefusedAndTheHandlerDoesNotRunAsync` | Fact   | A schema from the other node is refused and the handler does not run.    |
| `RefetchingAfterTheRefusalRunsTheHandlerExactlyOnceAsync`      | Fact   | Refetching after the refusal runs the handler exactly once.              |
| `AReadFromTheOtherNodeNamesThatNodesSchemaAsync`               | Fact   | A read from the other node names that node's schema.                      |
| `ATagFromTheOtherNodeGetsTheNewSchemaAsync`                    | Fact   | A tag from the other node gets the new schema.                           |
| `ItsOwnTagIsAnswered304WithItsCacheHeadersAsync`               | Fact   | Its own tag is answered 304 with its cache headers.                      |
| `NeitherNodeEverAcceptsTheOthersLayoutAsync`                   | Fact   | Neither node ever accepts the other's layout.                             |
| `ThePutIsCheckedAsThePostIsAsync`                              | Fact   | The PUT is checked as the POST is.                                       |
| `AJsonBodyIsPortableAcrossNodesWhateverTheHeaderSaysAsync`     | Fact   | A JSON body is portable across nodes whatever the header says.           |
| `ANodeInJsonModeAnswers415ToAPackedBodyAsync`                  | Fact   | A node in JSON mode answers 415 to a packed body.                        |
| `ASettingThatChangesWhatTheBrowserMustDoChangesTheHash`        | Theory | A setting that changes what the browser must do changes the hash.        |
| `CompressionDoesNotChangeTheHashBecauseItRidesAResponseHeader` | Fact   | Compression does not change the hash because it rides a response header. |

### WireSchemaEntityTagTests

`Jube.Test.App.Wire.WireSchemaEntityTagTests` — 10 tests. Category: Unit.

| Test                                                              | Kind   | Verifies                                                                |
|-------------------------------------------------------------------|--------|-------------------------------------------------------------------------|
| `TheTagIsTheQuotedSchemaHashAndTheResponseMustBeRevalidatedAsync` | Fact   | The tag is the quoted schema hash and the response must be revalidated. |
| `TheSchemaHashIsTheOneAMessagePackResponseNamesAsync`             | Fact   | The schema hash is the one a MessagePack response names.                |
| `TheExactTagIsAnswered304WithoutABodyAsync`                       | Fact   | The exact tag is answered 304 without a body.                           |
| `AnotherTagGetsTheSchemaAsync`                                    | Fact   | Another tag gets the schema.                                            |
| `TheUnquotedHashIsNotTheTagAsync`                                 | Fact   | The unquoted hash is not the tag.                                       |
| `TwoReadsGiveTheSameTagAndTheSameBytesAsync`                      | Fact   | Two reads give the same tag and the same bytes.                         |
| `TheWeakFormOfTheTagIsAnswered304Async`                           | Fact   | The weak form of the tag is answered 304.                               |
| `AListOfTagsOrAStarThatMatchesIsAnswered304Async`                 | Theory | A list of tags or a star that matches is answered 304.                  |
| `TheBodyCarriesTheRoutesTheTypesAndTheWireSettingsAsync`          | Fact   | The body carries the routes the types and the wire settings.            |
| `AMessagePackRequestForTheSchemaKeepsTheSameTagAsync`             | Fact   | A MessagePack request for the schema keeps the same tag.                |

### WireSchemaRefusalTests

`Jube.Test.App.Wire.WireSchemaRefusalTests` — 16 tests. Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                       |
|--------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------|
| `AStaleHashIsAnswered412NamingTheCurrentOneWithNoBodyAsync`              | Fact   | A stale hash is answered 412 naming the current one with no body.              |
| `TheCurrentHashIsDecodedAndHandedOnAsJsonAsync`                          | Fact   | The current hash is decoded and handed on as JSON.                             |
| `APackedBodyWithNoSchemaHeaderIsStillDecodedAsync`                       | Fact   | A packed body with no schema header is still decoded.                          |
| `TheHashIsComparedOrdinallySoItsLowerCaseFormIsRefusedAsync`             | Fact   | The hash is compared ordinally so its lower case form is refused.              |
| `AHashWithSurroundingSpaceIsRefusedAsync`                                | Theory | A hash with surrounding space is refused.                                      |
| `TheRightHashSentTwiceIsRefusedAsync`                                    | Fact   | The right hash sent twice is refused.                                          |
| `AHostileHashIsRefusedAndNeverReflectedAsync`                            | Theory | A hostile hash is refused and never reflected.                                 |
| `TheBodyOfARefusedRequestIsNotReadAsync`                                 | Fact   | The body of a refused request is not read.                                     |
| `AStaleHashWinsOverGarbageBytesAsync`                                    | Fact   | A stale hash wins over garbage bytes.                                          |
| `AStaleHashWinsOverAnEndpointThatTakesNoBodyAsync`                       | Fact   | A stale hash wins over an endpoint that takes no body.                         |
| `AServerNotInMessagePackModeAnswers415WithoutNamingItsSchemaAsync`       | Theory | A server not in MessagePack mode answers 415 without naming its schema.        |
| `AJsonBodyIsNotSubjectToTheSchemaCheckAsync`                             | Fact   | A JSON body is not subject to the schema check.                                |
| `AContentTypeWithParametersIsStillCheckedAsync`                          | Fact   | A content type with parameters is still checked.                               |
| `ARefusedRequestNeverReachesTheWafAsync`                                 | Fact   | A refused request never reaches the WAF.                                       |
| `AHashFromADifferentlyConfiguredServerIsAnsweredWithThisServersOwnAsync` | Fact   | A hash from a differently configured server is answered with this server's own. |
| `TheHashIsStableAcrossCallsOnOneRegistryAsync`                           | Fact   | The hash is stable across calls on one registry.                               |

### WireStreamAndUploadTests

`Jube.Test.App.Wire.WireStreamAndUploadTests` — 9 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                         |
|---------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------|
| `AnUploadIsNotSubjectToTheSchemaCheckAsync`                               | Fact   | An upload is not subject to the schema check.                                    |
| `AnUploadAskingForMessagePackIsBoundAndAnsweredAsTheEndpointWroteItAsync` | Fact   | An upload asking for MessagePack is bound and answered as the endpoint wrote it. |
| `ADownloadAskingForMessagePackIsLeftAloneAsync`                           | Fact   | A download asking for MessagePack is left alone.                                 |
| `ASealedDownloadOpensToTheSameBytesAndKeepsItsFileNameAsync`              | Fact   | A sealed download opens to the same bytes and keeps its file name.               |
| `AnEventStreamDeliversItsFirstEventBeforeItEndsAsync`                     | Fact   | An event stream delivers its first event before it ends.                         |
| `ASealedEventStreamArrivesWholeAfterItEndsAsync`                          | Fact   | A sealed event stream arrives whole after it ends.                               |
| `APackedBodyToAnEndpointThatTakesNoJsonIsRefusedAs415Async`               | Fact   | A packed body to an endpoint that takes no JSON is refused as 415.               |
| `ASealedContentTypeWithoutAKeyIsNotOpenedAndAnswers415Async`              | Theory | A sealed content type without a key is not opened and answers 415.               |
| `AStaleSchemaWinsOverACompressedPackedBodyAsync`                          | Fact   | A stale schema wins over a compressed packed body.                               |

### WireFormatDocumentationTests

`Jube.Test.Documentation.WireFormatDocumentationTests` — 5 tests. Category: Unit.

| Test                                                                             | Kind   | Verifies                                                                                        |
|----------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `TheWireFormatPageSaysARequestNamingAnotherSchemaIsAnswered412WithTheCurrentOne` | Fact   | The wire format page says a request naming another schema is answered 412 with the current one. |
| `TheWireFormatErrorTableDoesNotSayEvery412IsAChangedRecord`                      | Fact   | The wire format error table does not say every 412 is a changed record.                         |
| `TheWireFormatPageSaysSealedResponsesAreNotStoredAndCarryNoEntityTag`            | Fact   | The wire format page says sealed responses are not stored and carry no entity tag.              |
| `TheVueProtocolsPageSaysTheFormModelTagIncludesTheWireSchemaHash`                | Fact   | The Vue protocols page says the form model tag includes the wire schema hash.                   |
| `TheVueProtocolsPageSaysTheTypeModelsAreFetchedAheadOnceTheShellIsReady`         | Theory | The Vue protocols page says the type models are fetched ahead once the shell is ready.          |

### OptimisticConcurrencyTests

`Jube.Test.Middlewares.OptimisticConcurrencyTests` — 2 tests. Category: Unit.

| Test                                                  | Kind   | Verifies                                                        |
|-------------------------------------------------------|--------|-----------------------------------------------------------------|
| `AVersionThatIsAbsentOrMatchesIsAccepted`             | Theory | A version that is absent or matches is accepted.                |
| `AVersionThatHasMovedOnIsRefusedAndNamesBothVersions` | Fact   | A version that has moved on is refused and names both versions. |

### VersionConflictMiddlewareTests

`Jube.Test.Middlewares.VersionConflictMiddlewareTests` — 3 tests. Category: Unit.

| Test                                                    | Kind | Verifies                                                  |
|---------------------------------------------------------|------|-----------------------------------------------------------|
| `AVersionConflictBecomesA409WithTheTwoVersionsAsync`    | Fact | A version conflict becomes a 409 with the two versions.   |
| `AnythingElseIsLeftToTheNextHandlerAsync`               | Fact | Anything else is left to the next handler.                |
| `ARequestThatDoesNotConflictPassesStraightThroughAsync` | Fact | A request that does not conflict passes straight through. |

### PlatformHoldMiddlewareTests

`Jube.Test.Middlewares.PlatformHoldMiddlewareTests` — 8 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                                                 | Kind   | Verifies                                                                                     |
|--------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------|
| `EveryRouteOfTheOpenSetCarriesTheMetadataAndNoOtherRouteDoes`                        | Fact   | Every route of the open set carries the metadata and no other route does.                    |
| `WhenHeldAnOrdinaryApiCallGetsTheMaintenanceResponseAndNeverReachesTheEndpointAsync` | Fact   | When held an ordinary api call gets the maintenance response and never reaches the endpoint. |
| `WhenHeldEveryClosedRouteAndAnUnmatchedApiPathIsTurnedAwayAsync`                     | Fact   | When held every closed route and an unmatched api path is turned away.                       |
| `WhenHeldEachOpenEndpointStillPassesAsync`                                           | Theory | When held each open endpoint still passes.                                                   |
| `WhenHeldNothingOutsideTheApiIsTurnedAwayAsync`                                      | Theory | When held nothing outside the api is turned away.                                            |
| `WhenNotHeldEverythingPassesAsync`                                                   | Fact   | When not held everything passes.                                                             |
| `TheResponseIsPlainJsonEvenWhenTheCallerAsksForMessagePackAsync`                     | Fact   | The response is plain json even when the caller asks for message pack.                       |
| `TheMessageFollowsTheCultureOfTheRequestAsync`                                       | Fact   | The message follows the culture of the request.                                              |

### RequestTrackingMiddlewareTests

`Jube.Test.Middlewares.RequestTrackingMiddlewareTests` — 4 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                                         | Kind | Verifies                                                                                                  |
|------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------|
| `AnOrdinaryApiRequestCountsAsBothActiveAndHoldRelevantAsync`                 | Fact | An ordinary api request counts as both active and hold relevant, and leaves both counts as it found them. |
| `ARequestToAnEndpointOpenDuringTheHoldCountsAsActiveButNotHoldRelevantAsync` | Fact | A request to an endpoint open during the hold counts as active but not hold relevant.                     |
| `ARequestOutsideTheApiCountsAsActiveButNotHoldRelevantAsync`                 | Fact | A request outside the api counts as active but not hold relevant.                                         |
| `AFailedRequestIsStillTakenOffBothCountsAsync`                               | Fact | A failed request is still taken off both counts.                                                          |

### FormAreaVersionTests

`Jube.Test.Service.Concurrency.FormAreaVersionTests` — 2 tests. Category: Unit.

| Test                                                            | Kind   | Verifies                                                                     |
|-----------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `TheMapperFromTheFormDtoCarriesTheVersionTheClientSawToThePoco` | Theory | The mapper from the form dto carries the version the client saw to the poco. |
| `MostFormAreasHaveAMapperThatTheGuardActuallyReaches`           | Fact   | Most form areas have a mapper that the guard actually reaches.               |

## Case

### HookGuardTests

`Jube.Test.Case.HookGuardTests` — 11 tests. Category: Unit.

| Test                                                               | Kind   | Verifies                                                                          |
|--------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `ALiteralHostWithTokensOnlyInThePathAndQueryIsAccepted`            | Theory | A literal host with tokens only in the path and query is accepted.                |
| `ATokenValueIsEscapedSoItCanNeverAddAPathSegmentOrAQueryParameter` | Fact   | A token value is escaped so it can never add a path segment or a query parameter. |
| `AHostThatIsNotWrittenOutLiterallyIsRefused`                       | Theory | A host that is not written out literally is refused.                              |
| `ATokenThatRendersToAnotherHostIsRefused`                          | Fact   | A token that renders to another host is refused.                                  |
| `ARenderedAddressWithCredentialsInTheAuthorityIsRefused`           | Fact   | A rendered address with credentials in the authority is refused.                  |
| `AnOverlongAddressIsRefused`                                       | Fact   | An overlong address is refused.                                                   |
| `OnlyAVariableWithTheHookPrefixCanBeNamedAsACredential`            | Theory | Only a variable with the hook prefix can be named as a credential.                |
| `ACredentialIsReadOnlyFromAVariableWithTheHookPrefix`              | Fact   | A credential is read only from a variable with the hook prefix.                   |
| `AReservedOrMalformedHeaderNameIsRefused`                          | Theory | A reserved or malformed header name is refused.                                   |
| `TokensAreMatchedWithoutRegardToCaseAndUnknownOnesAreLeftAlone`    | Fact   | Tokens are matched without regard to case and unknown ones are left alone.        |
| `ABodyValueIsEscapedForJsonSoItCanNeverBreakOutOfTheString`        | Fact   | A body value is escaped for json so it can never break out of the string.         |

### HookCredentialMessageTests

`Jube.Test.Case.HookCredentialMessageTests` — 1 test. Category: Unit.

| Test                                                    | Kind   | Verifies                                                                                                         |
|---------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------|
| `TheCredentialMessageOfEveryLocaleNamesTheTenantPrefix` | Theory | The credential message of every locale names the tenant prefix, for release hooks and response elevation ranges. |

### IpClassifierTests

`Jube.Test.Case.IpClassifierTests` — 11 tests. Category: Unit.

| Test                                                                | Kind   | Verifies                                                                        |
|---------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `ABlockedIpv4RangeIsRefused`                                        | Theory | A blocked ipv4 range is refused.                                                |
| `APublicIpv4AddressAtTheEdgeOfABlockedRangeIsPermitted`             | Theory | A public ipv4 address at the edge of a blocked range is permitted.              |
| `ABlockedIpv6RangeIsRefused`                                        | Theory | A blocked ipv6 range is refused.                                                |
| `APublicIpv6AddressIsPermitted`                                     | Theory | A public ipv6 address is permitted.                                             |
| `AnIpv4MappedIpv6FormOfABlockedAddressIsRefused`                    | Theory | An ipv4 mapped ipv6 form of a blocked address is refused.                       |
| `TheCategoryNamesTheRangeWithoutNamingTheAddress`                   | Theory | The category names the range without naming the address.                        |
| `ALegacyHostSpellingParsesToTheAddressTheSocketLayerWouldConnectTo` | Theory | A legacy host spelling parses to the address the socket layer would connect to. |
| `BracketsAndScopeIdsDoNotHideAnIpv6Literal`                         | Theory | Brackets and scope ids do not hide an ipv6 literal.                             |
| `ANameThatIsNotAnAddressDoesNotParse`                               | Theory | A name that is not an address does not parse.                                   |
| `ACidrContainsOnlyItsOwnAddresses`                                  | Theory | A cidr contains only its own addresses.                                         |
| `AMalformedCidrDoesNotParse`                                        | Theory | A malformed cidr does not parse.                                                |

### OutboundHostPolicyTests

`Jube.Test.Case.OutboundHostPolicyTests` — 19 tests. Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                               |
|--------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `AnInternalLiteralHostIsBlockedByDefault`                                | Theory | An internal literal host is blocked by default.                                        |
| `ANonHttpSchemeOrUserInfoIsRefused`                                      | Theory | A non http scheme or user info is refused.                                             |
| `APublicHostIsAcceptedAtSaveTime`                                        | Theory | A public host is accepted at save time.                                                |
| `ATokenInThePathIsNeutralisedBeforeTheHostIsChecked`                     | Fact   | A token in the path is neutralised before the host is checked.                         |
| `AnEmptyTemplateIsNotAnAbsoluteAddress`                                  | Theory | An empty template is not an absolute address.                                          |
| `ATokenCannotSupplyTheHostSoTheTemplateIsRefusedBeforeTheHostPolicyRuns` | Fact   | A token cannot supply the host so the template is refused before the host policy runs. |
| `AnAllowedHostIsAcceptedWhateverItResolvesTo`                            | Fact   | An allowed host is accepted whatever it resolves to.                                   |
| `AnAllowedHostDoesNotAllowItsNeighboursOrALookalikeSuffix`               | Fact   | An allowed host does not allow its neighbours or a lookalike suffix.                   |
| `AnAllowedCidrPermitsOnlyThatRangeAndNothingElseInternal`                | Fact   | An allowed cidr permits only that range and nothing else internal.                     |
| `AnAllowedLiteralHostOpensOnlyThatLiteral`                               | Fact   | An allowed literal host opens only that literal.                                       |
| `AnInvalidCidrIsReportedAndPermitsNothing`                               | Fact   | An invalid cidr is reported and permits nothing.                                       |
| `ResolutionToOnlyBlockedAddressesIsRefused`                              | Fact   | Resolution to only blocked addresses is refused.                                       |
| `ResolutionToNothingIsRefused`                                           | Fact   | Resolution to nothing is refused.                                                      |
| `AMixedAnswerKeepsOnlyThePublicAddresses`                                | Fact   | A mixed answer keeps only the public addresses.                                        |
| `ThePolicyIsReadFromTheDynamicEnvironment`                               | Fact   | The policy is read from the dynamic environment.                                       |
| `WithNoConfigurationNothingInternalIsAllowed`                            | Fact   | With no configuration nothing internal is allowed.                                     |
| `TheAllowListVariablesCanNeverBeNamedAsACredential`                      | Theory | The allow list variables can never be named as a credential.                           |
| `AnOrdinaryHookCredentialNameIsStillAccepted`                            | Fact   | An ordinary hook credential name is still accepted.                                    |
| `ARefusedDispatchCarriesTheCodeAndNoAddress`                             | Fact   | A refused dispatch carries the code and no address.                                    |

### GuardedHttpEndpointTests

`Jube.Test.Case.GuardedHttpEndpointTests` — 13 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                        |
|---------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `ANamedHostIsConnectedToTheAddressTheResolverReturnedAndNoOtherAsync`     | Fact   | A named host is connected to the address the resolver returned and no other.    |
| `ANameThatResolvesToAnInternalAddressIsRefusedAndNeverConnectedAsync`     | Fact   | A name that resolves to an internal address is refused and never connected.     |
| `EveryInternalAnswerFromTheResolverIsRefusedAsync`                        | Theory | Every internal answer from the resolver is refused.                             |
| `ANameThatResolvesToNothingIsRefusedAsync`                                | Fact   | A name that resolves to nothing is refused.                                     |
| `ARebindingAnswerIsCheckedAtConnectTimeNotJustAtSaveTimeAsync`            | Fact   | A rebinding answer is checked at connect time not just at save time.            |
| `AMixedAnswerIsPinnedToThePermittedAddressOnlyAsync`                      | Fact   | A mixed answer is pinned to the permitted address only.                         |
| `ALiteralInternalOrDisallowedTargetIsRefusedBeforeAnySocketIsOpenedAsync` | Theory | A literal internal or disallowed target is refused before any socket is opened. |
| `ARelativeAddressIsRefusedAsync`                                          | Fact   | A relative address is refused.                                                  |
| `ARedirectIsRefusedAndTheLocationIsNeverFollowedAsync`                    | Theory | A redirect is refused and the location is never followed.                       |
| `ARedirectToTheMetadataAddressIsNotFollowedEitherAsync`                   | Fact   | A redirect to the metadata address is not followed either.                      |
| `AnAllowListedCidrPermitsALoopbackReceiverAndASuccessIsReportedAsync`     | Fact   | An allow listed cidr permits a loopback receiver and a success is reported.     |
| `ANon2xxFromAPermittedHostIsAFailureNotARefusalAsync`                     | Fact   | A non2xx from a permitted host is a failure not a refusal.                      |
| `TheSharedEndpointForAnEnvironmentWithNoAllowListRefusesLoopbackAsync`    | Fact   | The shared endpoint for an environment with no allow list refuses loopback.     |

### PayloadEndpointCallTests

`Jube.Test.Case.PayloadEndpointCallTests` — 4 tests. Category: Unit.

| Test                                                              | Kind   | Verifies                                                                                                                               |
|-------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------|
| `AnInternalLiteralTargetIsRefusedAndNeverCalledAsync`             | Theory | Loopback, private, metadata, localhost and decimal-spelled targets in a payload-mode endpoint are refused by the outbound host policy. |
| `AHostThatTheTransactionCouldChooseOrAnotherSchemeIsRefusedAsync` | Theory | A token in the host or authority, a non http scheme and userinfo are refused.                                                          |
| `ATokenInThePathIsRenderedAndAnAllowedHostIsCalledAsync`          | Fact   | A token in the path is rendered and an allow-listed host is called.                                                                    |
| `ARepeatedlyFailingHostIsSuspendedAndNoLongerCalledAsync`         | Fact   | The per-host breaker of Jube.ResilientHttp opens after repeated 5xx answers and stops further calls.                                   |

## Cluster

### ClusterComposeSecretTests

`Jube.Test.Cluster.ClusterComposeSecretTests` — 7 tests. Category: Unit.

| Test                                                         | Kind   | Verifies                                                                                        |
|--------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `TheClusterDeploymentCarriesNoRespOrchestratorWiring`        | Fact   | The cluster deployment carries no RESP orchestrator wiring, because Sentinel manages the cache. |
| `EveryDeclaredSecretIsCreatedBySecretsInit`                  | Fact   | Every declared secret is created by secrets init.                                               |
| `NoClusterManagerServiceRemains`                             | Theory | No cluster manager service remains.                                                             |
| `NoClusterManagerFileRemains`                                | Fact   | No cluster manager file remains.                                                                |
| `EveryComposeServiceRunningTheEngineAuthenticatesToEtcd`     | Fact   | Every compose service running the engine authenticates to etcd.                                 |
| `EveryComposeServiceMountsTheSecretsItsEnvironmentTokenises` | Fact   | Every compose service mounts the secrets its environment tokenises.                             |
| `EveryComposeServiceSecretIsDeclaredOnce`                    | Fact   | Every compose service secret is declared once.                                                  |

### ClusterPatroniImageTests

`Jube.Test.Cluster.ClusterPatroniImageTests` — 4 tests. Category: Unit.

| Test                                                               | Kind | Verifies                                                                       |
|--------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `PatroniControlResolvesToTheShimAheadOfTheRealBinary`              | Fact | Patroni control resolves to the shim ahead of the real binary.                 |
| `TheShimLoadsTheSecretsAndHandsOffToTheRealBinaryWithoutRecursing` | Fact | The shim loads the secrets and hands off to the real binary without recursing. |
| `TheEntrypointAndTheShimReadTheirSecretsFromOneDefinition`         | Fact | The entrypoint and the shim read their secrets from one definition.            |
| `PatroniControlDefaultsToTheConfigurationFileTheContainerIsGiven`  | Fact | Patroni control defaults to the configuration file the container is given.     |

## Cryptography

### AesEncryptionTests

`Jube.Test.Cryptography.AesEncryptionTests` — 11 tests. Category: Unit.

| Test                                                                             | Kind | Verifies                                                                                       |
|----------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `IvModePropertyReflectsTheValuePassedToTheConstructor`                           | Fact | Iv mode property reflects the value passed to the constructor.                                 |
| `IvModePropertyDefaultsToRandom`                                                 | Fact | Iv mode property defaults to random.                                                           |
| `EncryptReturnsCipherTextThatCanBeDecryptedBackToTheOriginalPlainText`           | Fact | Encrypt returns cipher text that can be decrypted back to the original plain text.             |
| `EncryptWithDeterministicModeProducesTheSameCipherTextForTheSamePlainTextAndKey` | Fact | Encrypt with deterministic mode produces the same cipher text for the same plain text and key. |
| `EncryptWithDeterministicModeProducesDifferentCipherTextForDifferentPlainText`   | Fact | Encrypt with deterministic mode produces different cipher text for different plain text.       |
| `EncryptWithDeterministicModeEmbedsTheSha256HashOfThePlainTextAsTheIv`           | Fact | Encrypt with deterministic mode embeds the sha256 hash of the plain text as the iv.            |
| `EncryptWithRandomModeProducesDifferentCipherTextOnEachCall`                     | Fact | Encrypt with random mode produces different cipher text on each call.                          |
| `EncryptWithRandomModeProducesADifferentIvOnEachCall`                            | Fact | Encrypt with random mode produces a different iv on each call.                                 |
| `EncryptWithDifferentKeysProducesDifferentCipherTextForTheSamePlainText`         | Fact | Encrypt with different keys produces different cipher text for the same plain text.            |
| `EncryptRoundTripsAnEmptyPlainText`                                              | Fact | Encrypt round trips an empty plain text.                                                       |
| `EncryptReturnsValidBase64`                                                      | Fact | Encrypt returns valid base64.                                                                  |

### CryptographyExceptionsTests

`Jube.Test.Cryptography.CryptographyExceptionsTests` — 3 tests. Category: Unit.

| Test                                               | Kind | Verifies                                                |
|----------------------------------------------------|------|---------------------------------------------------------|
| `InvalidEncryptionExceptionExposesTheGivenMessage` | Fact | Invalid encryption exception exposes the given message. |
| `InvalidDecryptionExceptionExposesTheGivenMessage` | Fact | Invalid decryption exception exposes the given message. |
| `InvalidPasswordExceptionNamesTheMinimumLength`    | Fact | Invalid password exception names the minimum length.    |

### JempAesEncryptionTests

`Jube.Test.Cryptography.JempAesEncryptionTests` — 32 tests. Category: Unit.

| Test                                                                                       | Kind   | Verifies                                                                                                 |
|--------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------|
| `EncryptThenDecryptRoundTripsTheOriginalData`                                              | Fact   | Encrypt then decrypt round trips the original data.                                                      |
| `EncryptThenDecryptRoundTripsEmptyData`                                                    | Fact   | Encrypt then decrypt round trips empty data.                                                             |
| `DecryptNeedsOnlyThePasswordFromAnotherInstance`                                           | Fact   | Decrypt needs only the password from another instance.                                                   |
| `EncryptCarriesTheFormatMarkerAndVersionInTheClear`                                        | Fact   | Encrypt carries the format marker and version in the clear.                                              |
| `EncryptingTwiceGivesADifferentSaltNonceAndCipherText`                                     | Fact   | Encrypting twice gives a different salt nonce and cipher text.                                           |
| `EncryptRefusesAPasswordShorterThanTheMinimum`                                             | Theory | Encrypt refuses a password shorter than the minimum.                                                     |
| `EncryptAcceptsAPasswordOfExactlyTheMinimumLength`                                         | Fact   | Encrypt accepts a password of exactly the minimum length.                                                |
| `IsAcceptablePasswordAppliesTheMinimum`                                                    | Fact   | Is acceptable password applies the minimum.                                                              |
| `EncryptOfNullDataThrowsInvalidEncryptionException`                                        | Fact   | Encrypt of null data throws invalid encryption exception.                                                |
| `DecryptWithAWrongPasswordThrowsInvalidDecryptionException`                                | Fact   | Decrypt with a wrong password throws invalid decryption exception.                                       |
| `DecryptOfAnyTamperedByteThrowsInvalidDecryptionException`                                 | Theory | Decrypt of any tampered byte throws invalid decryption exception.                                        |
| `DecryptOfATamperedTagThrowsInvalidDecryptionException`                                    | Fact   | Decrypt of a tampered tag throws invalid decryption exception.                                           |
| `DecryptOfATruncatedPackageThrowsInvalidDecryptionException`                               | Fact   | Decrypt of a truncated package throws invalid decryption exception.                                      |
| `DecryptOfTooShortDataThrowsInvalidDecryptionException`                                    | Fact   | Decrypt of too short data throws invalid decryption exception.                                           |
| `DecryptOfNullDataThrowsInvalidDecryptionException`                                        | Fact   | Decrypt of null data throws invalid decryption exception.                                                |
| `DecryptOfBytesThatAreNeitherTheCurrentNorAnEarlierFormatThrowsInvalidDecryptionException` | Fact   | Decrypt of bytes that are neither the current nor an earlier format throws invalid decryption exception. |
| `DecryptRefusesAnIterationCountOutsideTheSupportedRange`                                   | Fact   | Decrypt refuses an iteration count outside the supported range.                                          |
| `DecryptRefusesAnIterationCountJustOutsideTheSupportedRangeBeforeDerivingAKey`             | Theory | Decrypt refuses an iteration count of 99,999 or 1,000,001 before deriving a key.                         |
| `DecryptOfAnIterationCountEditedWithinTheSupportedRangeFailsAuthentication`                | Fact   | Decrypt of an iteration count edited within the supported range fails authentication.                    |
| `APackageWrittenByMasterWithTheRandomVectorLayoutIsStillReadWithItsSalt`                   | Fact   | A package written by master with the random vector layout is still read with its salt.                   |
| `APackageWrittenByMasterWithNoSaltConfiguredIsReadWithAnEmptySalt`                         | Fact   | A package written by master with no salt configured is read with an empty salt.                          |
| `APackageWrittenByAnEarlierReleaseWithAFixedVectorIsReadWhileTheFallbackIsOn`              | Fact   | A package written by an earlier release with a fixed vector is read while the fallback is on.            |
| `APackageWrittenByAnEarlierReleaseWithAFixedVectorIsRefusedWhileTheFallbackIsOff`          | Fact   | A package written by an earlier release with a fixed vector is refused while the fallback is off.        |
| `APackageWrittenByMasterIsRefusedWithAWrongPasswordOrSalt`                                 | Theory | A package written by master is refused with a wrong password or salt.                                    |
| `ATamperedPackageWrittenByMasterIsRefused`                                                 | Fact   | A tampered package written by master is refused.                                                         |
| `ThePackageThisReleaseWritesIsNeverReadByTheMasterLayoutPath`                              | Fact   | The package this release writes is read by its own format whatever salt is configured.                   |
| `APackageSealedWithADerivedKeyOpensWithThePasswordAndTheReverse`                           | Fact   | A package sealed with a derived key opens with the password, and the reverse, so the format is one.      |
| `CreateHeaderCarriesTheMarkerTheVersionAndAFreshSaltAndNonce`                              | Fact   | A new header carries the marker, version, iteration count and a fresh salt and nonce.                    |
| `DeriveKeyRefusesABadMarkerVersionOrIterationCount`                                        | Theory | A key is not derived from a header with a bad marker, version or iteration count.                        |
| `AWrongKeyIsRefused`                                                                       | Fact   | A wrong key is refused.                                                                                  |
| `DecryptingInPlaceGivesTheSameBytesInsideTheSameArray`                                     | Fact   | Decrypting in place gives the same bytes inside the same array.                                          |
| `ALegacyPackageOpensWithDerivedKeyMaterialAsItDoesWithThePassword`                         | Fact   | An earlier format package opens with derived key material as it does with the password.                  |

### OperationKeyProtectorTests

`Jube.Test.Cryptography.OperationKeyProtectorTests` — 5 tests. Category: Unit.

| Test                                                  | Kind   | Verifies                                                                                        |
|-------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `AProtectedKeyOpensAgainForTheSameOperationAndSecret` | Fact   | A wrapped package key opens for the same operation and server secret and does not show the key. |
| `AProtectedKeyMovedToAnotherOperationDoesNotOpen`     | Fact   | A wrapped key moved to another operation does not open.                                         |
| `AnotherServerSecretDoesNotOpenTheKey`                | Fact   | Another server secret does not open the key.                                                    |
| `AnEmptyServerSecretIsRefused`                        | Theory | Nothing is wrapped without a server secret.                                                     |
| `ProtectingOneKeyTwiceGivesDifferentText`             | Fact   | Wrapping one key twice gives different text.                                                    |

### CiCategoryCoverageTests

`Jube.Test.Documentation.CiCategoryCoverageTests` — 1 test. Category: Unit.

| Test                                                        | Kind | Verifies                                                               |
|-------------------------------------------------------------|------|------------------------------------------------------------------------|
| `EveryTestCategoryIsNamedByAWorkflowFilterSoEveryTestGates` | Fact | Every test category is named by a workflow filter so every test gates. |

### ExtensionReferenceDocumentationTests

`Jube.Test.Documentation.ExtensionReferenceDocumentationTests` — 4 tests. Category: Unit.

| Test                                                                     | Kind | Verifies                                                                            |
|--------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `EveryPlainExtensionMethodHasARowThatMatchesItsDescriptionAndParameters` | Fact | Every plain extension method has a row that matches its description and parameters. |
| `NoRowDocumentsAMethodThatNoLongerExists`                                | Fact | No row documents a method that no longer exists.                                    |
| `EveryPipelineTestHasARowWhoseTextAndArgumentsMatchTheStep`              | Fact | Every pipeline test has a row whose text and arguments match the step.              |
| `EveryCalculationHasARowThatMatchesItsDescription`                       | Fact | Every calculation has a row that matches its description.                           |

### InlineScriptEventDocumentationTests

`Jube.Test.Documentation.InlineScriptEventDocumentationTests` — 3 tests. Category: Unit.

| Test                                                       | Kind | Verifies                                                                 |
|------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `EveryExampleOfTheSandboxIsListedOnThePageAsItIsInTheFile` | Fact | Every example of the sandbox is listed on the page as it is in the file. |
| `EveryEventHasASectionAndARowInTheTableOfEvents`           | Fact | Every event has a section and a row in the table of events.              |
| `ThePhasesGivenForEachEventAreThePhasesTheEngineRaises`    | Fact | The phases given for each event are the phases the engine raises.        |

### VueProtocolsDocumentationTests

`Jube.Test.Documentation.VueProtocolsDocumentationTests` — 3 tests. Category: Unit.

| Test                                   | Kind | Verifies                                                          |
|----------------------------------------|------|-------------------------------------------------------------------|
| `EveryFileThePageNamesExists`          | Fact | Every file the Vue Protocols page names exists in the repository. |
| `EveryRouteThePageNamesIsServed`       | Fact | Every route the page names is served.                             |
| `TheRoutesThatWereRemovedAreNotServed` | Fact | The routes that were removed are not served.                      |

### SandboxExampleTests

`Jube.Test.Sandbox.SandboxExampleTests` — 4 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                                        |
|---------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------|
| `EveryExampleLoadsThroughTheCompilerOfTheEngine`                                | Fact | Every example loads through the compiler of the engine.                                         |
| `TheExamplesCoverEveryEvent`                                                    | Fact | The examples cover every event.                                                                 |
| `EveryExampleIsNamedAfterItsFileAndCarriesNoComments`                           | Fact | Every example is named after its file and carries no comments.                                  |
| `ThePropertiesOfTheExamplesAreNullableSoThatAnUnsetValueIsNotAddedToThePayload` | Fact | The properties of the examples are nullable so that an unset value is not added to the payload. |

### TestDocumentationTests

`Jube.Test.Documentation.TestDocumentationTests` — 3 tests. Category: Unit.

| Test                                               | Kind | Verifies                                                       |
|----------------------------------------------------|------|----------------------------------------------------------------|
| `EveryTestClassIsDocumentedExactlyOnce`            | Fact | Every test class is documented exactly once.                   |
| `EveryTestHasARowInItsClassSectionAndNoRowIsStale` | Fact | Every test has a row in its class section and no row is stale. |
| `EveryDocumentedTestClassStillExists`              | Fact | Every documented test class still exists.                      |

## Dynamic environment

### ApplicationLogCaptureTests

`Jube.Test.DynamicEnvironment.ApplicationLogCaptureTests` — 2 tests. Category: Unit. Collection: ApplicationLogCapture.

| Test                                                                         | Kind | Verifies                                                                               |
|------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `DrainAllReturnsEveryEnqueuedRecordInOrderAndEmptiesTheQueue`                | Fact | Drain all returns every enqueued record in order and empties the queue.                |
| `EnqueueBeyondMaxQueueLengthIncrementsDroppedCountInsteadOfGrowingUnbounded` | Fact | Enqueue beyond max queue length increments dropped count instead of growing unbounded. |

### LegacyRespSettingAliasesTests

`Jube.Test.DynamicEnvironment.LegacyRespSettingAliasesTests` — 4 tests. Category: Unit. Collection:
EvalExpressionRegistry.

| Test                                                             | Kind   | Verifies                                                                                                     |
|------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------|
| `ThereAreFourteenAliasesAndEveryReplacementIsARealSetting`       | Fact   | There are fourteen aliases and every replacement is a real setting.                                          |
| `AnOldRedisNameStillSetsTheRespSettingAndIsReportedAsDeprecated` | Theory | An old Redis name still sets the Resp setting and is reported as deprecated, for each of the fourteen names. |
| `TheNewNameWinsWhenBothAreSetAndTheOldOneIsReportedAsIgnored`    | Fact   | The new name wins when both are set and the old one is reported as ignored.                                  |
| `NothingIsReportedWhenNoOldNameIsSet`                            | Fact   | Nothing is reported when no old name is set.                                                                 |

### RetentionDocumentationTests

`Jube.Test.DynamicEnvironment.RetentionDocumentationTests` — 3 tests. Category: Unit. Collection:
EvalExpressionRegistry.

| Test                                                                                        | Kind | Verifies                                                                                         |
|---------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `EveryRetentionSettingThePurgeReadsIsOnTheRetentionPageAndNothingElseIs`                    | Fact | Every retention setting the purge reads is on the Retention page and nothing else is.            |
| `TheDefaultOfEveryRetentionPeriodOnTheRetentionPageIsTheDefaultInCode`                      | Fact | The default of every retention period on the Retention page is the default in code.              |
| `ThePurgeIsOnByDefaultAndEvidenceIsKeptForSixYearsWhileOperationalLogsAreKeptForThirtyDays` | Fact | The purge is on by default, evidence is kept for six years and operational logs for thirty days. |

### ApiKeyUserStateCacheTests

`Jube.Test.App.Middlewares.ApiKeyUserStateCacheTests` — 15 tests. Category: Unit. Collection: EvalExpressionRegistry.

| Test                                                                                        | Kind   | Verifies                                                                                                    |
|---------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------|
| `ASecondRequestOfTheSameUserWithinTheWindowDoesNotReadTheDatabaseAsync`                     | Fact   | A second request of the same user within the window does not read the database.                             |
| `TheStateIsReadAgainOnceTheWindowHasPassedAsync`                                            | Fact   | The state is read again once the window has passed.                                                         |
| `AChangeAnnouncedForAUserIsReadAtOnceWithoutWaitingForTheWindowAsync`                       | Fact   | A change announced for a user is read at once without waiting for the window.                               |
| `AChangeAnnouncedForOneUserLeavesTheOthersHeldAsync`                                        | Fact   | A change announced for one user leaves the state held for the others.                                       |
| `AChangeAnnouncedForNoUserInParticularReadsEveryUserAgainAsync`                             | Fact   | A change announced for no user in particular drops the state held for every user.                           |
| `AUserNotHeldIsRefusedWhenTheDatabaseIsUnreachableAsync`                                    | Fact   | A user whose state is not held is refused when the database is unreachable.                                 |
| `AUserWhoseChangeWasAnnouncedIsRefusedWhenTheDatabaseIsUnreachableAsync`                    | Fact   | A user whose change was announced is refused when the database is unreachable.                              |
| `AnExpiredStateIsServedWhileTheDatabaseIsUnreachableAndNotReadAgainUntilTheNextWindowAsync` | Fact   | An expired state is served while the database is unreachable and is not read again until the next window.   |
| `AnExpiredStateIsNotServedWhenTheCallerAsksForItNotToBeAsync`                               | Fact   | An expired state is not served when the caller asks for it not to be, as outside the invoke endpoints.      |
| `TheDatabaseBeingUnreachableIsWarnedOnceInAWhileAsync`                                      | Fact   | The database being unreachable is warned once in a while and not for every user.                            |
| `AConnectionAcquisitionTimeoutIsNotAnsweredWithTheStateHeldAsync`                           | Fact   | A connection acquisition timeout, which is pool exhaustion, is thrown and not answered with the state held. |
| `AnErrorThatIsNotUnavailabilityIsNotAnsweredWithTheStateHeldAsync`                          | Fact   | An error other than unavailability is thrown and not answered with the state held.                          |
| `AWindowOfZeroReadsTheDatabaseOnEveryRequestAndNeverServesWhatIsHeldAsync`                  | Fact   | A window of zero reads the database on every request.                                                       |
| `AWindowOfZeroRefusesWhenTheDatabaseIsUnreachableAsync`                                     | Fact   | A window of zero refuses when the database is unreachable.                                                  |
| `TheWindowIsReadFromTheSettingAndKeptWithinItsBounds`                                       | Theory | The window is read from the setting and kept within its bounds.                                             |

### EnvironmentVariablesDocumentationTests

`Jube.Test.DynamicEnvironment.EnvironmentVariablesDocumentationTests` — 6 tests. Category: Unit. Collection:
EvalExpressionRegistry.

| Test                                                      | Kind   | Verifies                                                          |
|-----------------------------------------------------------|--------|-------------------------------------------------------------------|
| `EveryConfigurationKeyInCodeIsDocumented`                 | Fact   | Every configuration key in code is documented.                    |
| `EveryDocumentedKeyStillExistsInCode`                     | Fact   | Every documented key still exists in code.                        |
| `EveryDocumentedDefaultMatchesTheDefaultInCode`           | Fact   | Every documented default matches the default in code.             |
| `TheAllowListsHoldNoEntryThatIsNoLongerNeeded`            | Fact   | The allow lists hold no entry that is no longer needed.           |
| `TheSanctionLoaderKeysAreDocumentedWithTheirRealDefaults` | Theory | The sanction loader keys are documented with their real defaults. |
| `TheSanctionsLoaderPageMentionsTheChangePollKeys`         | Fact   | The sanctions loader page mentions the change poll keys.          |

## Http adaptation engine call

### EntityAnalysisModelHttpAdaptationTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.EntityAnalysisModelHttpAdaptationTests` — 12 tests. Category: Unit. Collection: WallClock. Each test serves a canned response from a loopback socket.

| Test                                                                          | Kind   | Verifies                                                                            |
|-------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------|
| `SuccessfulResponseBodyIsReturnedAsync`                                       | Fact   | Successful response body is returned.                                               |
| `RedirectIsNotFollowedAndIsRefusedAsync`                                      | Fact   | Redirect is not followed and is refused.                                            |
| `UnsuccessfulStatusThrowsInsteadOfReturningTheErrorPageAsync`                 | Fact   | Unsuccessful status throws instead of returning the error page.                     |
| `ResponseOverTheMaximumSizeIsRefusedAsync`                                    | Fact   | Response over the maximum size is refused.                                          |
| `RecallOfAnUnsuccessfulStatusIsASuppressedAdaptationNotAnExceptionAsync`      | Fact   | Recall of an unsuccessful status is asuppressed adaptation not an exception.        |
| `RecallOfAnUnreachableEndpointIsASuppressedAdaptationAsync`                   | Fact   | Recall of an unreachable endpoint is asuppressed adaptation.                        |
| `RecallOfAnEndpointThatNeverRespondsIsASuppressedAdaptationAtTheTimeoutAsync` | Fact   | Recall of an endpoint that never responds is asuppressed adaptation at the timeout. |
| `IsPlainPathAcceptsOnlyAPathBelowTheConfiguredHost`                           | Theory | Is plain path accepts only apath below the configured host.                         |
| `StrictModeRefusesALoopbackTargetAtConnectTimeAsync`                          | Fact   | Strict mode refuses aloopback target at connect time.                               |
| `StrictModeRefusesAHostNameThatResolvesToLoopbackAsync`                       | Fact   | Strict mode refuses ahost name that resolves to loopback.                           |
| `BreakerOpensAfterRepeatedFailuresAndIsKeyedPerBreakerKeyAsync`               | Fact   | Breaker opens after repeated failures and is keyed per breaker key.                 |
| `ARetryAfterATransientFailurePostsAgainInsteadOfReusingADisposedBodyAsync`    | Fact   | A retry after a transient failure posts again instead of reusing a disposed body.   |

### AdaptationHttpClientCacheTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.AdaptationHttpClientCacheTests` — 5 tests.
Category: Unit.

| Test                                                            | Kind | Verifies                                                            |
|-----------------------------------------------------------------|------|---------------------------------------------------------------------|
| `SameSettingsForATenantReuseTheClient`                          | Fact | The same settings for a tenant reuse the client.                    |
| `DifferentTenantsGetDifferentClients`                           | Fact | Different tenants get different clients.                            |
| `ChangedSettingsRetireTheOldClientOnlyAfterTheGracePeriodAsync` | Fact | Changed settings retire the old client only after the grace period. |
| `RetiringAClientDoesNotCutShortAnInFlightRequestAsync`          | Fact | Retiring a client does not cut short an in-flight request.          |
| `DisposingTheCacheStopsPendingRetirementsImmediatelyAsync`      | Fact | Disposing the cache stops pending retirements immediately.          |

### HttpAdaptationSettingsTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.HttpAdaptationSettingsTests` — 10 tests.
Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                               |
|--------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `WithNoTenantUrlTheGlobalSettingsApplyAndAreTrusted`                     | Fact   | With no tenant url the global settings apply and are trusted.                          |
| `GlobalValuesAreReadFromTheEnvironment`                                  | Fact   | Global values are read from the environment.                                           |
| `UnparseableGlobalValuesFallBackToTheSecureDefaults`                     | Fact   | Unparseable global values fall back to the secure defaults.                            |
| `ATenantUrlOverridesTheGlobalUrlAndIsHeldToTheOutboundPolicy`            | Fact   | Atenant url overrides the global url and is held to the outbound policy.               |
| `ATenantWithNoTimeoutInheritsTheGlobalTimeoutButKeepsItsOwnSslSetting`   | Fact   | Atenant with no timeout inherits the global timeout but keeps its own ssl setting.     |
| `ANullSslColumnMeansValidate`                                            | Fact   | Anull ssl column means validate.                                                       |
| `AnUnsafeTenantUrlIsRefusedAtSyncEvenIfItWasStoredBypassingTheValidator` | Theory | An unsafe tenant url is refused at sync even if it was stored bypassing the validator. |
| `TheDevelopmentFlagRelaxesATenantUrlOnly`                                | Fact   | The development flag relaxes atenant url only.                                         |
| `ResilienceDefaultsMatchTheDocumentedSettingsAndNeverRetry`              | Fact   | Resilience defaults match the documented settings and never retry.                     |
| `ResilienceValuesOutsideWhatThePipelineAcceptsAreClamped`                | Fact   | Resilience values outside what the pipeline accepts are clamped.                       |

## Resilient http

### ResilientHttpExecutorTests

`Jube.Test.ResilientHttp.ResilientHttpExecutorTests` — 12 tests. Category: Unit.

| Test                                                                       | Kind   | Verifies                                                                       |
|----------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------|
| `SuccessfulCallReturnsTheValueAsync`                                       | Fact   | Successful call returns the value.                                             |
| `CircuitOpensAfterRepeatedTransientFailuresAndStopsInvokingTheActionAsync` | Fact   | Circuit opens after repeated transient failures and stops invoking the action. |
| `OneKeyOpeningTheCircuitDoesNotAffectAnotherKeyAsync`                      | Fact   | One key opening the circuit does not affect another key.                       |
| `ClientErrorsDoNotOpenTheCircuitAsync`                                     | Fact   | Client errors do not open the circuit.                                         |
| `NoRetryIsMadeByDefaultAsync`                                              | Fact   | No retry is made by default.                                                   |
| `ConfiguredRetriesRetryOnlyTransientFailuresAsync`                         | Fact   | Configured retries retry only transient failures.                              |
| `CallExceedingTheTimeoutIsRejectedAsync`                                   | Fact   | Call exceeding the timeout is rejected.                                        |
| `SamePipelineIsReusedForTheSameKeyAndOptionsAsync`                         | Fact   | Same pipeline is reused for the same key and options.                          |
| `StatusClassification`                                                     | Theory | Status classification.                                                         |
| `NetworkLevelFailuresAreTransientAndCallerCancellationIsNot`               | Fact   | Network level failures are transient and caller cancellation is not.           |
| `ThrowIfUnsuccessfulCarriesTheStatusCode`                                  | Fact   | Throw if unsuccessful carries the status code.                                 |
| `DefaultsAreConfigurableAndDocumented`                                     | Fact   | Defaults are configurable and documented.                                      |

### TenantBaseUrlPolicyTests

`Jube.Test.Case.TenantBaseUrlPolicyTests` — 8 tests. Category: Unit.

| Test                                                                           | Kind   | Verifies                                                                                   |
|--------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `PublicHttpsUrlsArePermitted`                                                  | Theory | Public https urls are permitted.                                                           |
| `UnsafeUrlsAreRefusedWithTheirCode`                                            | Theory | Unsafe urls are refused with their code.                                                   |
| `TheDevelopmentFlagPermitsHttpAndInternalHostsButNotCredentialsOrOtherSchemes` | Theory | The development flag permits http and internal hosts but not credentials or other schemes. |
| `ResolvedAddressesAreCheckedSoARebindingNameIsRefused`                         | Fact   | Resolved addresses are checked so arebinding name is refused.                              |
| `AMixedAnswerKeepsOnlyThePublicAddress`                                        | Fact   | Amixed answer keeps only the public address.                                               |
| `NoAddressIsNotResolved`                                                       | Fact   | No address is not resolved.                                                                |
| `TheDevelopmentFlagPermitsInternalAddresses`                                   | Fact   | The development flag permits internal addresses.                                           |
| `TheFlagKeyIsTheDocumentedSetting`                                             | Fact   | The flag key is the documented setting.                                                    |

## Http adaptation protocol

### AdaptationTests

`Jube.Test.HttpAdaptationProtocol.AdaptationTests` — 13 tests. Category: Unit.

| Test                                                                | Kind | Verifies                                                                     |
|---------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `IsSuppressedIsTrueWhenValueIsNull`                                 | Fact | Is suppressed is true when value is null.                                    |
| `IsSuppressedIsTrueWhenErrorIsSet`                                  | Fact | Is suppressed is true when error is set.                                     |
| `IsSuppressedIsFalseWhenValueIsSetAndErrorIsNull`                   | Fact | Is suppressed is false when value is set and error is null.                  |
| `IsSuppressedIsFalseWhenValueIsSetAndErrorIsEmpty`                  | Fact | Is suppressed is false when value is set and error is empty.                 |
| `IsSuppressedIsTrueWhenValueIsNullAndErrorIsAlsoSet`                | Fact | Is suppressed is true when value is null and error is also set.              |
| `ImplicitConversionToNullableDoubleReturnsValue`                    | Fact | Implicit conversion to nullable double returns value.                        |
| `ImplicitConversionToNullableDoubleReturnsNullWhenValueIsNull`      | Fact | Implicit conversion to nullable double returns null when value is null.      |
| `ImplicitConversionToNullableDoubleReturnsNullWhenAdaptationIsNull` | Fact | Implicit conversion to nullable double returns null when adaptation is null. |
| `HoldsAssignedFields`                                               | Fact | Holds assigned fields.                                                       |
| `IsSuppressedIsIgnoredWhenSerializedToJson`                         | Fact | Is suppressed is ignored when serialized to json.                            |
| `RecordsWithEqualValuesAreEqual`                                    | Fact | Records with equal values are equal.                                         |
| `RecordsWithDifferentValuesAreNotEqual`                             | Fact | Records with different values are not equal.                                 |
| `WithExpressionProducesAModifiedCopyWithoutMutatingTheOriginal`     | Fact | With expression produces a modified copy without mutating the original.      |

### ProtocolConstantsTests

`Jube.Test.HttpAdaptationProtocol.ProtocolConstantsTests` — 8 tests. Category: Unit.

| Test                                            | Kind | Verifies                                            |
|-------------------------------------------------|------|-----------------------------------------------------|
| `CurrentProtocolVersionIsOneDotOne`             | Fact | Current protocol version is one dot one.            |
| `FamilyConstantsHaveExpectedValues`             | Fact | Family constants have expected values.              |
| `ContributionSpaceConstantsHaveExpectedValues`  | Fact | Contribution space constants have expected values.  |
| `ContributionMethodConstantsHaveExpectedValues` | Fact | Contribution method constants have expected values. |
| `ValueSpaceConstantsHaveExpectedValues`         | Fact | Value space constants have expected values.         |
| `CalibrationMethodConstantsHaveExpectedValues`  | Fact | Calibration method constants have expected values.  |
| `StructureLearningConstantsHaveExpectedValues`  | Fact | Structure learning constants have expected values.  |
| `SourceConstantsHaveExpectedValues`             | Fact | Source constants have expected values.              |

## Http adaptation protocol calibration

### CalibrationBandTests

`Jube.Test.HttpAdaptationProtocol.Calibration.CalibrationBandTests` — 4 tests. Category: Unit.

| Test                                         | Kind | Verifies                                          |
|----------------------------------------------|------|---------------------------------------------------|
| `HoldsAssignedFields`                        | Fact | Holds assigned fields.                            |
| `AllFieldsDefaultToNullWhenNotAssigned`      | Fact | All fields default to null when not assigned.     |
| `RoundTripsThroughJson`                      | Fact | Round trips through json.                         |
| `DeserializesFromLowerCaseJsonPropertyNames` | Fact | Deserializes from lower case json property names. |

### CalibrationDescriptorTests

`Jube.Test.HttpAdaptationProtocol.Calibration.CalibrationDescriptorTests` — 3 tests. Category: Unit.

| Test                                        | Kind | Verifies                                         |
|---------------------------------------------|------|--------------------------------------------------|
| `HoldsAssignedFields`                       | Fact | Holds assigned fields.                           |
| `AllFieldsDefaultToNullWhenNotAssigned`     | Fact | All fields default to null when not assigned.    |
| `RoundTripsThroughJsonIncludingNestedBands` | Fact | Round trips through json including nested bands. |

## Http adaptation protocol contribution

### ContributionItemTests

`Jube.Test.HttpAdaptationProtocol.Contribution.ContributionItemTests` — 3 tests. Category: Unit.

| Test                                    | Kind | Verifies                                      |
|-----------------------------------------|------|-----------------------------------------------|
| `HoldsAssignedFields`                   | Fact | Holds assigned fields.                        |
| `AllFieldsDefaultToNullWhenNotAssigned` | Fact | All fields default to null when not assigned. |
| `RoundTripsThroughJson`                 | Fact | Round trips through json.                     |

### ContributionSetTests

`Jube.Test.HttpAdaptationProtocol.Contribution.ContributionSetTests` — 4 tests. Category: Unit.

| Test                                            | Kind | Verifies                                                |
|-------------------------------------------------|------|---------------------------------------------------------|
| `HoldsAssignedFields`                           | Fact | Holds assigned fields.                                  |
| `AllFieldsDefaultToNullWhenNotAssigned`         | Fact | All fields default to null when not assigned.           |
| `RoundTripsThroughJsonIncludingNestedItems`     | Fact | Round trips through json including nested items.        |
| `EmptyItemsListRoundTripsAsEmptyRatherThanNull` | Fact | Empty items list round trips as empty rather than null. |

## Http adaptation protocol journey

### JourneyDescriptorTests

`Jube.Test.HttpAdaptationProtocol.Journey.JourneyDescriptorTests` — 3 tests. Category: Unit.

| Test                                       | Kind | Verifies                                        |
|--------------------------------------------|------|-------------------------------------------------|
| `HoldsAssignedPath`                        | Fact | Holds assigned path.                            |
| `PathDefaultsToNullWhenNotAssigned`        | Fact | Path defaults to null when not assigned.        |
| `RoundTripsThroughJsonPreservingNodeOrder` | Fact | Round trips through json preserving node order. |

### JourneyNodeTests

`Jube.Test.HttpAdaptationProtocol.Journey.JourneyNodeTests` — 4 tests. Category: Unit.

| Test                                            | Kind | Verifies                                            |
|-------------------------------------------------|------|-----------------------------------------------------|
| `HoldsAssignedFields`                           | Fact | Holds assigned fields.                              |
| `SupportsCategoricalThresholdsInsteadOfNumeric` | Fact | Supports categorical thresholds instead of numeric. |
| `AllFieldsDefaultToNullWhenNotAssigned`         | Fact | All fields default to null when not assigned.       |
| `RoundTripsThroughJson`                         | Fact | Round trips through json.                           |

## Http adaptation protocol models

### ModelDescriptorTests

`Jube.Test.HttpAdaptationProtocol.Models.ModelDescriptorTests` — 7 tests. Category: Unit.

| Test                                             | Kind | Verifies                                              |
|--------------------------------------------------|------|-------------------------------------------------------|
| `HoldsAssignedFieldsForAGlmModel`                | Fact | Holds assigned fields for a glm model.                |
| `HoldsAssignedFieldsForARandomForestModel`       | Fact | Holds assigned fields for a random forest model.      |
| `HoldsAssignedFieldsForAc5Model`                 | Fact | Holds assigned fields for ac5 model.                  |
| `HoldsAssignedFieldsForABayesianNetworkModel`    | Fact | Holds assigned fields for a bayesian network model.   |
| `HoldsAssignedFieldsForANeuralNetworkModel`      | Fact | Holds assigned fields for a neural network model.     |
| `AllFieldsDefaultToNullWhenNotAssigned`          | Fact | All fields default to null when not assigned.         |
| `RoundTripsThroughJsonIncludingNestedValidation` | Fact | Round trips through json including nested validation. |

### ResultDescriptorTests

`Jube.Test.HttpAdaptationProtocol.Models.ResultDescriptorTests` — 3 tests. Category: Unit.

| Test                                    | Kind | Verifies                                      |
|-----------------------------------------|------|-----------------------------------------------|
| `HoldsAssignedFields`                   | Fact | Holds assigned fields.                        |
| `AllFieldsDefaultToNullWhenNotAssigned` | Fact | All fields default to null when not assigned. |
| `RoundTripsThroughJson`                 | Fact | Round trips through json.                     |

### ValidationDescriptorTests

`Jube.Test.HttpAdaptationProtocol.Models.ValidationDescriptorTests` — 3 tests. Category: Unit.

| Test                                    | Kind | Verifies                                      |
|-----------------------------------------|------|-----------------------------------------------|
| `HoldsAssignedFields`                   | Fact | Holds assigned fields.                        |
| `AllFieldsDefaultToNullWhenNotAssigned` | Fact | All fields default to null when not assigned. |
| `RoundTripsThroughJson`                 | Fact | Round trips through json.                     |

## Http adaptation protocol parsing

### AdaptationResponseParserTests

`Jube.Test.HttpAdaptationProtocol.Parsing.AdaptationResponseParserTests` — 17 tests. Category: Unit.

| Test                                                                               | Kind   | Verifies                                                                                           |
|------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------|
| `NullBodyReturnsAnEmptyResponseError`                                              | Fact   | Null body returns an empty response error.                                                         |
| `EmptyBodyReturnsAnEmptyResponseError`                                             | Fact   | Empty body returns an empty response error.                                                        |
| `WhitespaceOnlyBodyReturnsAnEmptyResponseError`                                    | Fact   | Whitespace only body returns an empty response error.                                              |
| `BareNumericBodyIsParsedDirectlyAsTheValue`                                        | Theory | Bare numeric body is parsed directly as the value.                                                 |
| `BracketedBareNumericBodyIsUnwrappedAndParsedAsTheValue`                           | Theory | Bracketed bare numeric body is unwrapped and parsed as the value.                                  |
| `CommaDecimalSeparatorIsNotTreatedAsANumberAndFallsThroughToAnUnparsableError`     | Fact   | Comma decimal separator is not treated as a number and falls through to an unparsable error.       |
| `MalformedJsonReturnsAnUnparsableErrorAndLogsAWarning`                             | Fact   | Malformed json returns an unparsable error and logs a warning.                                     |
| `MalformedJsonWarningLogsOnlyTheFirstTwoHundredCharactersOfTheBody`                | Fact   | The warning for an unparsable response carries at most 200 characters of the body.                 |
| `JsonArrayThatCannotDeserializeIntoAnAdaptationReturnsAnUnparsableError`           | Fact   | Json array that cannot deserialize into an adaptation returns an unparsable error.                 |
| `WarningIsNotLoggedWhenWarnLevelIsDisabled`                                        | Fact   | Warning is not logged when warn level is disabled.                                                 |
| `JsonLiteralNullDeserializesToAFreshSuppressedAdaptation`                          | Fact   | Json literal null deserializes to a fresh suppressed adaptation.                                   |
| `SimpleJsonObjectWithOnlyAValueIsParsed`                                           | Fact   | Simple json object with only a value is parsed.                                                    |
| `UnknownJsonMembersAreIgnoredRatherThanCausingAFailure`                            | Fact   | Unknown json members are ignored rather than causing a failure.                                    |
| `WhenBothErrorAndValueArePresentTheValueIsForcedToNullSoTheAdaptationIsSuppressed` | Fact   | When both error and value are present the value is forced to null so the adaptation is suppressed. |
| `ErrorOnlyResponseHasNoValueAndIsSuppressed`                                       | Fact   | Error only response has no value and is suppressed.                                                |
| `FullProtocolResponseIsParsedIntoAllNestedDescriptors`                             | Fact   | Full protocol response is parsed into all nested descriptors.                                      |
| `LeadingAndTrailingWhitespaceAroundAFullJsonObjectIsTrimmedBeforeParsing`          | Fact   | Leading and trailing whitespace around a full json object is trimmed before parsing.               |

## Middlewares

### GlobalHttpRateLimitMiddlewareTests

`Jube.Test.Middlewares.GlobalHttpRateLimitMiddlewareTests` — 6 tests. Category: Unit. Collection: JubeCache.

| Test                                                                                       | Kind | Verifies                                                                                           |
|--------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------|
| `WhenDisabledEveryRequestReachesTheEndpointAsync`                                          | Fact | When disabled every request reaches the endpoint.                                                  |
| `WhenEnabledRequestsBeyondTheThresholdGet429AndDoNotReachTheEndpointAsync`                 | Fact | When enabled requests beyond the threshold get429 and do not reach the endpoint.                   |
| `DifferentSourceIpsHaveIndependentBudgetsAsync`                                            | Fact | Different source ips have independent budgets.                                                     |
| `WhenBackplaneIsEnabledTwoMiddlewareInstancesShareTheCountThroughTheSameCacheServiceAsync` | Fact | When backplane is enabled two middleware instances share the count through the same cache service. |
| `WithoutTheBackplaneTwoMiddlewareInstancesDoNotShareTheCountAsync`                         | Fact | Without the backplane two middleware instances do not share the count.                             |
| `ANonPositiveThresholdNeverRateLimitsAsync`                                                | Fact | A non positive threshold never rate limits.                                                        |

### GlobalHttpRequestSourceIpThrottleTests

`Jube.Test.Middlewares.GlobalHttpRequestSourceIpThrottleTests` — 7 tests. Category: Unit.

| Test                                          | Kind | Verifies                                            |
|-----------------------------------------------|------|-----------------------------------------------------|
| `RequestsWithinTheThresholdAreNeverExceeded`  | Fact | Requests within the threshold are never exceeded.   |
| `TheRequestThatCrossesTheThresholdIsExceeded` | Fact | The request that crosses the threshold is exceeded. |
| `EveryRequestCountsNotJustFailures`           | Fact | Every request counts not just failures.             |
| `DifferentSourceIpsAreCountedIndependently`   | Fact | Different source ips are counted independently.     |
| `TheWindowResetsOnceItHasElapsed`             | Fact | The window resets once it has elapsed.              |
| `ANullOrEmptyRemoteIpIsNeverThrottled`        | Fact | A null or empty remote ip is never throttled.       |
| `ANonPositiveThresholdIsNeverThrottled`       | Fact | A non positive threshold is never throttled.        |

### PermissionEndpointExtensionsTests

`Jube.Test.Middlewares.PermissionEndpointExtensionsTests` — 8 tests. Category: Unit.

| Test                                                                     | Kind | Verifies                                                                                                               |
|--------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------|
| `AUserHoldingNoListedPermissionIsRefusedBeforeAnInvalidBodyIsBoundAsync` | Fact | A user holding no listed permission is refused before an invalid body is bound.                                        |
| `AUserHoldingAnyListedPermissionPassesAndOnlyThenIsTheBodyCheckedAsync`  | Fact | A user holding any listed permission passes and only then is the body checked.                                         |
| `AnAnonymousRequestStaysUnauthorisedAndReadsNoPermissionsAsync`          | Fact | An anonymous request stays unauthorised and reads no permissions.                                                      |
| `TheLandlordGateAdmitsALandlordAndRefusesEveryoneElseAsync`              | Fact | The landlord gate admits a landlord and refuses everyone else.                                                         |
| `CombinedGatesNeedEveryRequirementAndReadThePermissionsOnceAsync`        | Fact | Combined gates need every requirement and read the permissions once.                                                   |
| `AUserInNoTenantIsRefusedWhateverItsRoleHoldsAsync`                      | Fact | A user in no tenant is refused by the permission and landlord gates before anything is bound, whatever its role holds. |
| `AnUnreadablePermissionStoreNeverOpensTheGateAsync`                      | Fact | An unreadable permission store never opens the gate.                                                                   |
| `AnEmptyPermissionListIsRefusedWhenTheEndpointIsDeclared`                | Fact | An empty permission list is refused when the endpoint is declared.                                                     |

### MissingRowEndpointExtensionsTests

`Jube.Test.Middlewares.MissingRowEndpointExtensionsTests` — 5 tests. Category: Unit.

| Test                                                                     | Kind | Verifies                                                                           |
|--------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `AGetByIdentityOfAMissingRowAnswersNotFoundAndAPresentRowAnswersOkAsync` | Fact | A get by identity of a missing row answers not found and a present row answers ok. |
| `AListARouteWithoutIdentityAndAWriteAreLeftAloneAsync`                   | Fact | A list, a route without identity and a write are left alone.                       |
| `ARouteCarryingMoreThanTheRowIdentityIsLeftAloneAsync`                   | Fact | A route carrying more than the row identity is left alone.                         |
| `AParentKeyLookupThatOptsOutStillAnswersOkWithNothingAsync`              | Fact | A parent key lookup that opts out still answers ok with nothing.                   |
| `OnlyTheRowLookupsDeclareTheNotFoundResponse`                            | Fact | Only the row lookups declare the not found response.                               |

### ChartResponseTests

`Jube.Test.Middlewares.ChartResponseTests` — 2 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                                |
|-----------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `AnSvgAnswersAsUtf8SvgThatCannotBeSniffedScriptedOrCachedAsync` | Fact | An svg answers as utf-8 svg that cannot be sniffed, scripted or cached. |
| `AHardenedJsonAnswerCarriesTheSameHeadersAsync`                 | Fact | A hardened json answer carries the same headers.                        |

## Mocks

### NullBodyEndpointExtensionsTests

`Jube.Test.Middlewares.NullBodyEndpointExtensionsTests` — 2 tests.
Category: Unit.

| Test                                                                          | Kind | Verifies                                                                               |
|-------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `ABodyThatBindsToNullNeverReachesTheHandlerEvenWhenItHidesBehindPaddingAsync` | Fact | A body that binds to null never reaches the handler even when it hides behind padding. |
| `ARealBodyAndABodylessReadPassThroughTheFilterAsync`                          | Fact | A real body and a bodyless read pass through the filter.                               |

### MockEndpointsGoldenTests

`Jube.Test.Mocks.MockEndpointsGoldenTests` — 7 tests. Category: Unit.

| Test                                                     | Kind   | Verifies                                                      |
|----------------------------------------------------------|--------|---------------------------------------------------------------|
| `ResponseIsByteIdenticalToTheLegacyControllerAsync`      | Theory | Response is byte identical to the legacy controller.          |
| `EveryCaseHasAGoldenAndNothingElse`                      | Fact   | Every case has a golden and nothing else.                     |
| `HttpAdaptationRoutesAndVerbsAreExactlyTheLegacyOnes`    | Fact   | Http adaptation routes and verbs are exactly the legacy ones. |
| `MfaIsASinglePostRoute`                                  | Fact   | Mfa is a single post route.                                   |
| `TheMockBankIsTwoPostRoutes`                             | Fact   | The mock bank is two post routes, release and refuse.         |
| `TheMockBankAcceptsWithAFixedBodyThatEchoesNothingAsync` | Theory | The mock bank accepts with a fixed body that echoes nothing.  |
| `EveryMockEndpointIsExplicitlyAnonymous`                 | Fact   | Every mock endpoint is explicitly anonymous.                  |

## Network golden

### ExhaustiveGoldenTests

`Jube.Test.NetworkGolden.ExhaustiveGoldenTests` — 6 tests. Category: Unit.

| Test                                          | Kind   | Verifies                                            |
|-----------------------------------------------|--------|-----------------------------------------------------|
| `RecallOfCommittedTopologyIsBitExact`         | Theory | Recall of committed topology is bit exact.          |
| `LoadedTopologyKeepsShapeAndAnnotations`      | Theory | Loaded topology keeps shape and annotations.        |
| `SerialiseThenLoadRoundTripIsBitExact`        | Theory | Serialise then load round trip is bit exact.        |
| `EveryNetworkHasExpectedOutputsForEveryProbe` | Fact   | Every network has expected outputs for every probe. |
| `RecallIsStableAcrossRepeatedCalls`           | Fact   | Recall is stable across repeated calls.             |
| `GenerateResourcesWhenRequested`              | Fact   | Generate resources when requested.                  |

## Task cancellation

### TaskHelperTests

`Jube.Test.TaskCancellation.TaskHelperTests` — 9 tests. Category: Unit.

| Test                                                                                      | Kind   | Verifies                                                                                          |
|-------------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------|
| `TimedTaskResultConstructorArgumentOrderIsComputeTimeThenMemory`                          | Fact   | Timed task result constructor argument order is compute time then memory.                         |
| `TaskTypeNumericValueIsStable`                                                            | Theory | Task type numeric value is stable.                                                                |
| `MeasureTaskTimeAndMemoryAllocatedAsyncWithoutLogPropagatesFaultUnchangedAsync`           | Fact   | Measure task time and memory allocated async without log propagates fault unchanged.              |
| `MeasureTaskTimeAndMemoryAllocatedAsyncWithLogReturnsFaultedResultInsteadOfThrowingAsync` | Fact   | Measure task time and memory allocated async with log returns faulted result instead of throwing. |
| `MeasureTaskTimeAndMemoryAllocatedAsyncWithLogAndRethrowOnFaultPropagatesFaultAsync`      | Fact   | Measure task time and memory allocated async with log and rethrow on fault propagates fault.      |
| `MeasureTaskTimeAndMemoryAllocatedAsyncOnSuccessIsNotFaultedAsync`                        | Fact   | Measure task time and memory allocated async on success is not faulted.                           |
| `MeasureTimeAndMemoryAllocatedSynchronousOverloadDoesNotThrowWhenLogSuppliedOnFault`      | Fact   | Measure time and memory allocated synchronous overload does not throw when log supplied on fault. |
| `MeasureTimeAndMemoryAllocatedSynchronousOverloadWithoutLogPropagatesFault`               | Fact   | Measure time and memory allocated synchronous overload without log propagates fault.              |
| `MeasureTimeAndMemoryAllocatedSynchronousOverloadOnSuccessRecordsElapsedTime`             | Fact   | Measure time and memory allocated synchronous overload on success records elapsed time.           |

## Validations

### CaseDtoValidatorTests

`Jube.Test.Validations.CaseDtoValidatorTests` — 10 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                                |
|---------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------|
| `TakingAnEngineCreatedCaseThatIsUnratedAndHasNoPayloadIsValid`            | Fact   | Taking an engine-created case that is unrated and has no payload is valid.              |
| `ReleasingAndClosingAnUnratedCaseWithNoPayloadIsValid`                    | Fact   | Releasing and closing an unrated case with no payload is valid.                         |
| `RatingsFromZeroToFiveAreValid`                                           | Theory | Ratings from zero to five are valid.                                                    |
| `ARatingAboveFiveIsRefused`                                               | Fact   | A rating above five is refused.                                                         |
| `ALockWithoutAUserIsStillRefused`                                         | Fact   | A lock without a user is still refused.                                                 |
| `ClosingWithAKnownCloseReasonIsValid`                                     | Theory | Closing with a known close reason is valid.                                             |
| `ACloseReasonOutsideTheEnumerationIsInvalid`                              | Fact   | A close reason outside the enumeration is invalid.                                      |
| `ACloseReasonNoteOverOneThousandCharactersIsInvalid`                      | Fact   | A close reason note over one thousand characters is invalid.                            |
| `AStaleCloseReasonCarriedOnAReopenIsNotRejectedBecauseTheServiceClearsIt` | Fact   | A stale close reason carried on a reopen is not rejected because the service clears it. |
| `TheCloseReasonAndStatusRefusalsCarryLocalisedMessages`                   | Fact   | The close reason and status refusals carry localised messages.                          |

### SanctionSearchRequestDtoValidatorTests

`Jube.Test.Validations.SanctionSearchRequestDtoValidatorTests` — 5 tests. Category: Unit.

| Test                                          | Kind   | Verifies                                                                 |
|-----------------------------------------------|--------|--------------------------------------------------------------------------|
| `ARequestWithoutTheMatchingOptionsIsValid`    | Fact   | A search without the matching options is accepted.                       |
| `TheMatchingOptionsOfASanctionCheckAreValid`  | Theory | The values a sanction check allows, and empty values, are accepted.      |
| `AnUndefinedMatchAlgorithmIsRefused`          | Theory | A match algorithm other than 1, 2 or 3 is refused.                       |
| `AMinimumSimilarityOutsideZeroToOneIsRefused` | Theory | A minimum similarity that is not a finite number from 0 to 1 is refused. |
| `ATransliterateThatIsNotTrueOrFalseIsRefused` | Theory | A transliterate value other than true or false is refused.               |

### ArchiveKeyReindexFieldRequestDtoValidatorTests

`Jube.Test.Validations.ArchiveKeyReindexFieldRequestDtoValidatorTests` — 3 tests. Category: Unit.

| Test                                     | Kind   | Verifies                                        |
|------------------------------------------|--------|-------------------------------------------------|
| `AKnownKindWithAGuidIsValid`             | Theory | A known kind of field with a guid is valid.     |
| `AnUnknownKindIsRefusedWithItsErrorCode` | Fact   | An unknown kind is refused with its error code. |
| `AnEmptyGuidIsRefusedWithItsErrorCode`   | Fact   | An empty guid is refused with its error code.   |

### CitationAddressTests

`Jube.Test.Validations.CitationAddressTests` — 8 tests. Category: Unit.

| Test                                                                       | Kind   | Verifies                                                                                                       |
|----------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------|
| `AnAbsoluteWebAddressWithAHostIsAccepted`                                  | Theory | An absolute http or https address with a host is accepted.                                                     |
| `ANullEmptyOrBlankAddressIsRefused`                                        | Theory | A null, empty or blank address is refused.                                                                     |
| `AnySchemeOtherThanHttpOrHttpsIsRefused`                                   | Theory | Script, data, file, ftp and mail addresses are refused.                                                        |
| `AnAddressThatIsNotAbsoluteIsRefused`                                      | Theory | A host without a scheme, a relative path and a scheme-relative address are refused.                            |
| `AnAddressCarryingCredentialsIsRefused`                                    | Theory | An address with a user name or password in it is refused.                                                      |
| `AnAddressWithWhitespaceControlOrMarkupCharactersIsRefused`                | Theory | An address with whitespace, control characters, angle brackets, quotes, back ticks or back slashes is refused. |
| `AnAddressOfExactlyTheMaximumLengthIsAcceptedAndOneCharacterMoreIsRefused` | Fact   | An address of exactly the maximum length is accepted and one character more is refused.                        |
| `TheLimitsAreTheDocumentedOnes`                                            | Fact   | The address, title and per-research limits are 2000, 300 and 10.                                               |

### EntityAnalysisModelActivationRuleOverrideDtoValidatorTests

`Jube.Test.Validations.EntityAnalysisModelActivationRuleOverrideDtoValidatorTests` — 6 tests. Category: Service.
Collection: Database.

| Test                                                                 | Kind | Verifies                                                                   |
|----------------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `ForceIsRefusedWhereTheActivationRuleIsNotEnabledForForceAsync`      | Fact | Force is refused where the activation rule is not enabled for force.       |
| `SuppressIsAdmittedWhereTheActivationRuleIsNotEnabledForForceAsync`  | Fact | Suppress is admitted where the activation rule is not enabled for force.   |
| `ForceIsAdmittedWhereTheActivationRuleIsEnabledForForceAsync`        | Fact | Force is admitted where the activation rule is enabled for force.          |
| `AnyKindIsRefusedWhereTheActivationRuleIsNotEnabledForOverrideAsync` | Fact | Any kind is refused where the activation rule is not enabled for override. |
| `OverrideIsRefusedWhereTheActivationRuleIsBoundToAnotherKeyAsync`    | Fact | Override is refused where the activation rule is bound to another key.     |
| `OverrideIsAdmittedFromAnyKeyWhereTheActivationRuleBindsNoKeyAsync`  | Fact | Override is admitted from any key where the activation rule binds no key.  |

### EntityAnalysisModelDtoValidatorPayloadFormatTests

`Jube.Test.Validations.EntityAnalysisModelDtoValidatorPayloadFormatTests` — 13 tests. Category: Unit.

| Test                                                                               | Kind   | Verifies                                                                                            |
|------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `BothKnownFormatsAndAnOmittedValueAreAccepted`                                     | Theory | Both known formats and an omitted value are accepted.                                               |
| `AnyOtherFormatIsRefused`                                                          | Theory | Any other format is refused.                                                                        |
| `ValidXPathExpressionsAreAcceptedForAnXmlModel`                                    | Theory | Valid x path expressions are accepted for an xml model.                                             |
| `AnExpressionThatIsNotXPathIsRefusedForAnXmlModelOnBothPaths`                      | Theory | An expression that is not x path is refused for an xml model on both paths.                         |
| `TheReferenceDatePathIsNotCheckedAsXPathWhenTheReferenceDateIsTheClock`            | Fact   | The reference date path is not checked as x path when the reference date is the clock.              |
| `ValidJsonPathExpressionsAreAcceptedForAJsonModel`                                 | Theory | Valid json path expressions are accepted for a json model.                                          |
| `AnExpressionThatIsNotJsonPathIsRefusedForAJsonModelOnBothPaths`                   | Theory | An expression that is not json path is refused for a json model on both paths.                      |
| `AJsonModelAppliesNoXPathCodeAndAnXmlModelAppliesNoJsonPathCode`                   | Theory | A json model applies no x path code and an xml model applies no json path code.                     |
| `TheJsonPathCheckIsNotAppliedToTheReferenceDatePathWhenTheReferenceDateIsTheClock` | Fact   | The json path check is not applied to the reference date path when the reference date is the clock. |
| `ABlankPathIsReportedAsRequiredAndNotAsInvalidJsonPathToo`                         | Fact   | A blank path is reported as required and not as invalid json path too.                              |
| `TheRegexOperatorIsStillRefusedForBothFormats`                                     | Fact   | The regex operator is still refused for both formats.                                               |
| `ABlankPathIsStillRequiredForAnXmlModelAndNotReportedAsInvalidXPathToo`            | Fact   | A blank path is still required for an xml model and not reported as invalid x path too.             |
| `AnOverlongPathIsStillRefusedForAnXmlModel`                                        | Fact   | An overlong path is still refused for an xml model.                                                 |

### EntityAnalysisModelRequestXPathDtoValidatorPayloadFormatTests

`Jube.Test.Validations.EntityAnalysisModelRequestXPathDtoValidatorPayloadFormatTests` — 7 tests. Category: Service.
Collection: Database.

| Test                                                                         | Kind   | Verifies                                                                                |
|------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------|
| `ValidXPathIsAcceptedForAnXmlModelAsync`                                     | Theory | Valid x path is accepted for an xml model.                                              |
| `ANonXPathExpressionIsRefusedForAnXmlModelAsync`                             | Theory | A non x path expression is refused for an xml model.                                    |
| `ValidJsonPathIsAcceptedForAJsonModelAsync`                                  | Theory | Valid json path is accepted for a json model.                                           |
| `ANonJsonPathExpressionIsRefusedForAJsonModelAsync`                          | Theory | A non json path expression is refused for a json model.                                 |
| `AModelWithNoStoredFormatIsTreatedAsJsonAndSoTheJsonPathCheckIsAppliedAsync` | Fact   | A model with no stored format is treated as json and so the json path check is applied. |
| `TheRegexOperatorIsStillRefusedForAnXmlModelAsync`                           | Fact   | The regex operator is still refused for an xml model.                                   |
| `ABlankPathIsReportedAsRequiredAndNotAsInvalidXPathAsync`                    | Fact   | A blank path is reported as required and not as invalid x path.                         |

### EntityAnalysisModelPayloadFormatChangeTests

`Jube.Test.Validations.EntityAnalysisModelPayloadFormatChangeTests` — 17 tests. Category: Service. Collection: Database.

| Test                                                                                    | Kind   | Verifies                                                                                            |
|-----------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `SwitchingAJsonModelToXmlIsRefusedWhileAnActiveRequestPathIsNotValidXPathAsync`         | Fact   | Switching a json model to xml is refused while an active request path is not valid x path.          |
| `SwitchingAJsonModelToXmlIsAllowedWhenEveryActiveRequestPathIsAlreadyValidXPathAsync`   | Fact   | Switching a json model to xml is allowed when every active request path is already valid x path.    |
| `AnInactiveRequestPathThatIsNotValidForTheNewFormatDoesNotBlockTheSwitchAsync`          | Fact   | An inactive request path that is not valid for the new format does not block the switch.            |
| `ADeletedRequestPathThatIsNotValidForTheNewFormatDoesNotBlockTheSwitchAsync`            | Fact   | A deleted request path that is not valid for the new format does not block the switch.              |
| `SwitchingAnXmlModelBackToJsonIsRefusedWhileAnActiveRequestPathIsNotValidJsonPathAsync` | Fact   | Switching an xml model back to json is refused while an active request path is not valid json path. |
| `SwitchingAnXmlModelBackToJsonIsAllowedWhenEveryActivePathIsAlreadyValidJsonPathAsync`  | Fact   | Switching an xml model back to json is allowed when every active path is already valid json path.   |
| `WhenTheFormatIsNotChangedTheRequestPathsAreNotExaminedAsync`                           | Theory | When the format is not changed the request paths are not examined.                                  |
| `AModelWithNoStoredFormatIsTreatedAsJsonSoSendingXmlIsAChangeAsync`                     | Fact   | A model with no stored format is treated as json so sending xml is a change.                        |
| `TheMessageNamesTheOffendersInOrderAndCountsThemAsync`                                  | Fact   | The message names the offenders in order and counts them.                                           |
| `MoreThanTenOffendersAreCountedInFullAndOnlyTheFirstTenAreListedAsync`                  | Fact   | More than ten offenders are counted in full and only the first ten are listed.                      |
| `OnlyTheOffendersAreListedWhenSomePathsAreAlreadyValidAsync`                            | Fact   | Only the offenders are listed when some paths are already valid.                                    |
| `TheRequestPathsOfAnotherModelAreNeverExaminedAsync`                                    | Fact   | The request paths of another model are never examined.                                              |
| `AModelThatDoesNotExistIsLeftToTheNotFoundOfTheUpdateAsync`                             | Fact   | A model that does not exist is left to the not found of the update.                                 |
| `ANewModelWithNoIdHasNothingToCheckAsync`                                               | Fact   | A new model with no id has nothing to check.                                                        |
| `WithoutARequestPathRepositoryTheCheckIsNotAppliedAsync`                                | Fact   | Without a request path repository the check is not applied.                                         |
| `TheServiceRefusesTheUpdateAndLeavesTheStoredFormatAsync`                               | Fact   | The service refuses the update and leaves the stored format.                                        |
| `TheServiceAcceptsTheUpdateOnceTheOffendingPathsAreDeactivatedAndPersistsXmlAsync`      | Fact   | The service accepts the update once the offending paths are deactivated and persists xml.           |

### JsonTextTests

`Jube.Test.Validations.JsonTextTests` — 8 tests. Category: Unit.

| Test                                                  | Kind | Verifies                                                     |
|-------------------------------------------------------|------|--------------------------------------------------------------|
| `NullOrWhiteSpaceIsAcceptable`                        | Fact | Null or white space is acceptable.                           |
| `OrdinaryJsonIsAcceptable`                            | Fact | Ordinary json is acceptable.                                 |
| `InvalidJsonIsRejected`                               | Fact | Invalid json is rejected.                                    |
| `NullCodePointEscapeIsRejected`                       | Fact | Null code point escape is rejected.                          |
| `ProperlyPairedSurrogateEscapeIsAcceptable`           | Fact | Properly paired surrogate escape is acceptable.              |
| `LoneHighSurrogateEscapeIsRejected`                   | Fact | Lone high surrogate escape is rejected.                      |
| `LoneLowSurrogateEscapeIsRejected`                    | Fact | Lone low surrogate escape is rejected.                       |
| `HighSurrogateFollowedByNonSurrogateEscapeIsRejected` | Fact | High surrogate followed by non surrogate escape is rejected. |

### FilterSqlTextTests

`Jube.Test.Validations.FilterSqlTextTests` — 9 tests. Category: Unit.

| Test                                                                                      | Kind   | Verifies                                                                                                               |
|-------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------|
| `EmptyFilterIsAcceptable`                                                                 | Theory | Null, empty and white space filters are acceptable.                                                                    |
| `OrdinaryPredicatesAreAcceptable`                                                         | Theory | Ordinary predicates, and forbidden words inside quoted values, are acceptable.                                         |
| `HostilePredicatesAreRefused`                                                             | Theory | Stacked statements, comments, subqueries, denied functions, wrapper escapes, dollar quoting and E strings are refused. |
| `AnIdentifierEndingInEBeforeALiteralIsNotAnEscapeString`                                  | Theory | An identifier ending in e before a literal is not mistaken for an escape string.                                       |
| `ANulOrOtherControlCharacterIsRefused`                                                    | Fact   | A NUL or other control character is refused, tabs and newlines are allowed.                                            |
| `APredicateOverTheMaximumLengthIsRefused`                                                 | Fact   | A predicate over 65,536 characters is refused.                                                                         |
| `AQuotedFunctionNameThatTheTextCheckCannotSeeIsStillRefusedByTheStatementGateAtExecution` | Theory | A quoted denied function passes the text check and is refused by the statement gate.                                   |
| `AFilterThatClosesTheWrapperParenthesisToEscapeTheModelKeyIsRefusedByTheTextCheck`        | Fact   | A filter that closes the wrapper parenthesis is refused.                                                               |
| `AUnionSmuggledThroughTheWrapperIsRefusedByTheTextCheckAndByTheStatementGate`             | Fact   | A union through the wrapper is refused by both layers.                                                                 |

## Waf

### JsonBodyFlattenerTests

`Jube.Test.Waf.JsonBodyFlattenerTests` — 8 tests. Category: Unit.

| Test                                           | Kind | Verifies                                              |
|------------------------------------------------|------|-------------------------------------------------------|
| `StringValuesAreFlattenedWithTheirPath`        | Fact | String values are flattened with their path.          |
| `NestedObjectsAndArraysAreTraversed`           | Fact | Nested objects and arrays are traversed.              |
| `ObjectKeysAreThemselvesInspectableFields`     | Fact | Object keys are themselves inspectable fields.        |
| `NullValuesAreSkipped`                         | Fact | Null values are skipped.                              |
| `MalformedJsonFallsBackToInspectingTheRawBody` | Fact | Malformed json falls back to inspecting the raw body. |
| `EmptyOrWhitespaceInputYieldsNothing`          | Fact | Empty or whitespace input yields nothing.             |
| `TheNumberOfValuesIsCapped`                    | Fact | The number of values is capped.                       |
| `ExcessivelyDeepJsonDoesNotThrowAndIsBounded`  | Fact | Excessively deep json does not throw and is bounded.  |

### WafAttackRepositoryTests

`Jube.Test.Waf.WafAttackRepositoryTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                   | Kind | Verifies                                                  |
|--------------------------------------------------------|------|-----------------------------------------------------------|
| `GetLastReturnsTheInsertedRowsWithinTheDateRangeAsync` | Fact | Get last returns the inserted rows within the date range. |
| `ADateRangeExcludesOlderRowsAsync`                     | Fact | A date range excludes older rows.                         |
| `SearchMatchesTheMatchedValueCaseInsensitivelyAsync`   | Fact | Search matches the matched value case insensitively.      |
| `SearchMatchesTheRouteAsync`                           | Fact | Search matches the route.                                 |
| `CountReflectsTheSearchFilterAsync`                    | Fact | Count reflects the search filter.                         |
| `SortAscendingOrdersByCreatedDateAsync`                | Fact | Sort ascending orders by created date.                    |

### WafInspectorTests

`Jube.Test.Waf.WafInspectorTests` — 9 tests. Category: Unit. Collection: WallClock.

| Test                                                             | Kind   | Verifies                                                                 |
|------------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `AnAttackPayloadIsMatchedAndDropped`                             | Theory | An attack payload is matched and dropped.                                |
| `ABenignPayloadIsNotMatched`                                     | Theory | A benign payload is not matched.                                         |
| `AnEmptyRuleSetBlocksNothing`                                    | Fact   | An empty rule set blocks nothing.                                        |
| `ADetectOnlySignatureRecordsButDoesNotBlock`                     | Fact   | A detect only signature records but does not block.                      |
| `AnExceptionForTheRouteSuppressesTheMatch`                       | Fact   | An exception for the route suppresses the match.                         |
| `AnExceptionForTheFieldSuppressesOnlyThatField`                  | Fact   | An exception for the field suppresses only that field.                   |
| `AnExceptionScopedToAnotherSignatureDoesNotSuppress`             | Fact   | An exception scoped to another signature does not suppress.              |
| `AScopeMismatchMeansTheSignatureDoesNotEvaluateThatField`        | Fact   | A scope mismatch means the signature does not evaluate that field.       |
| `ManySlowSignaturesTogetherStayWithinTheOverallInspectionBudget` | Fact   | Many slow signatures together stay within the overall inspection budget. |

### WafMiddlewareTests

`Jube.Test.Waf.WafMiddlewareTests` — 6 tests. Category: Unit.

| Test                                                                                     | Kind | Verifies                                                                                            |
|------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `AJsonBodyAttackIsBlockedWithForbiddenAndDoesNotReachTheEndpointAsync`                   | Fact | A json body attack is blocked with forbidden and does not reach the endpoint.                       |
| `ABenignJsonBodyReachesTheEndpointWithTheBodyStillReadableAsync`                         | Fact | A benign json body reaches the endpoint with the body still readable.                               |
| `WhenDisabledAnAttackPassesThroughAsync`                                                 | Fact | When disabled an attack passes through.                                                             |
| `AQueryStringAttackIsBlockedAsync`                                                       | Fact | A query string attack is blocked.                                                                   |
| `APathTraversalAttackIsBlockedAsync`                                                     | Fact | A path traversal attack is blocked.                                                                 |
| `ACaseUpdateCarryingTemplateBracesInItsArchiveJsonPassesButNoOtherFieldOrRouteDoesAsync` | Fact | A case update carrying template braces in its archive json passes but no other field or route does. |

### WafProcessDocumentTests

`Jube.Test.Waf.WafProcessDocumentTests` — 3 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                                                                    |
|-----------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------|
| `EveryLibraryDocumentSentAsJsonTripsNoSeededSignatureWithNoException` | Theory | Every library document sent as JSON to the upload, dry run and backtest routes trips no seeded signature with no exception. |
| `ADocumentInTheEarlierExpressionFormIsRefusedByTheTemplateSignature`  | Theory | A document holding the earlier expression form is refused by the template signature.                                        |
| `ARunOfAStoredVersionCarriesNothingTheFirewallRefuses`                | Theory | A run of a stored version carries nothing the firewall refuses.                                                             |

### WafRegistryAndTimeoutTests

`Jube.Test.Waf.WafRegistryAndTimeoutTests` — 4 tests. Category: Unit. Collection: WallClock.

| Test                                              | Kind | Verifies                                                   |
|---------------------------------------------------|------|------------------------------------------------------------|
| `ANewRegistryStartsEmpty`                         | Fact | A new registry starts empty.                               |
| `UpdateSwapsTheActiveRuleSet`                     | Fact | Update swaps the active rule set.                          |
| `UpdateWithNullFallsBackToEmpty`                  | Fact | Update with null falls back to empty.                      |
| `ACatastrophicRegexTimesOutAndDoesNotHangOrThrow` | Fact | A catastrophic regex times out and does not hang or throw. |

### WafRuleSetCompilerTests

`Jube.Test.Waf.WafRuleSetCompilerTests` — 8 tests. Category: Unit.

| Test                                                  | Kind   | Verifies                                                      |
|-------------------------------------------------------|--------|---------------------------------------------------------------|
| `AValidSignatureCompiles`                             | Fact   | A valid signature compiles.                                   |
| `ASignatureWithAnInvalidPatternIsSkipped`             | Fact   | A signature with an invalid pattern is skipped.               |
| `ASignatureWithNoPatternIsSkipped`                    | Fact   | A signature with no pattern is skipped.                       |
| `TargetScopeIsMappedFromTheStoredInteger`             | Theory | Target scope is mapped from the stored integer.               |
| `ARequestedTimeoutAboveTheMaximumIsCappedNotHonoured` | Fact   | A requested timeout above the maximum is capped not honoured. |
| `AnExceptionWithoutARouteRegexIsSkipped`              | Fact   | An exception without a route regex is skipped.                |
| `AnExceptionWithAnInvalidRouteRegexIsSkipped`         | Fact   | An exception with an invalid route regex is skipped.          |
| `AnExceptionWithAnInvalidFieldRegexIsSkipped`         | Fact   | An exception with an invalid field regex is skipped.          |

### LocalReturnUrlTests

`Jube.Test.Code.LocalReturnUrlTests` — 2 tests. Category: Unit.

| Test                         | Kind   | Verifies                        |
|------------------------------|--------|---------------------------------|
| `ALocalPathIsKept`           | Theory | A local path is kept.           |
| `AnythingElseBecomesTheRoot` | Theory | Anything else becomes the root. |

### LegacyPageRedirectsTests

`Jube.Test.Code.LegacyPageRedirectsTests` — 4 tests. Category: Unit.

| Test                                            | Kind   | Verifies                                                  |
|-------------------------------------------------|--------|-----------------------------------------------------------|
| `APageAddressWithItsParametersIsCarriedOver`    | Theory | A page address with its parameters is carried over.       |
| `AnAddressThatWasNotAVersionOnePageIsLeftAlone` | Theory | An address that was not a version one page is left alone. |
| `EveryTargetIsAClientRoute`                     | Fact   | Every target is a client route.                           |
| `EveryVersionOnePageHasATarget`                 | Fact   | Every version one page has a target.                      |

### ClientShellPathTests

`Jube.Test.Code.ClientShellPathTests` — 3 tests. Category: Unit.

| Test                                             | Kind   | Verifies                                                                                                                                                                 |
|--------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `APathWithAnApiSegmentAfterDecodingIsRecognised` | Theory | A path with an api segment once percent-decoded, trimmed of blanks and dots and stripped of a path parameter is recognised, whatever separator or encoding disguises it. |
| `AClientRouteIsNotRecognised`                    | Theory | Client routes, including ones whose segments merely begin with api, are not recognised.                                                                                  |
| `APathThatKeepsDecodingIsTreatedAsAnApiPath`     | Fact   | A path still changing after the last decoding pass is treated as an api path.                                                                                            |

### ClientRouteTableTests

`Jube.Test.Code.ClientRouteTableTests` — 6 tests. Category: Unit.

| Test                                                  | Kind   | Verifies                                                                                                                                                     |
|-------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `APathOfAClientRouteMatches`                          | Theory | The root, literal routes, a trailing slash, another letter case and a parameter segment that satisfies its pattern match the route table.                    |
| `APathThatIsNotAClientRouteDoesNotMatch`              | Theory | An empty or relative path, an unknown path, a parameter that fails its pattern, an extra or missing segment and an empty segment do not match.               |
| `ARouteTheTableCannotMatchAsSingleSegmentsIsRefused`  | Theory | A catch-all, a repeatable or optional parameter, an empty segment, a relative path or a literal with pattern characters is refused when the table is parsed. |
| `AWebRootWithoutAManifestAnswersNoPathAsAClientRoute` | Fact   | A web root without client-routes.json matches no path, so the server answers every non-api path 404.                                                         |
| `AManifestInTheWebRootIsReadAsTheRouteTable`          | Fact   | The client-routes.json of the web root is read as the route table.                                                                                           |
| `TheManifestOfTheRouterParsesAndServesItsDeepLinks`   | Fact   | The manifest generated from the Vue router parses and matches its deep links, and not an unknown path.                                                       |

### AllowedHostListTests

`Jube.Test.Code.AllowedHostListTests` — 4 tests. Category: Unit.

| Test                                                      | Kind   | Verifies                                                                                    |
|-----------------------------------------------------------|--------|---------------------------------------------------------------------------------------------|
| `NoValueMeansTheMachineItselfOnly`                        | Theory | An absent, empty or separator-only value allows localhost, 127.0.0.1 and [::1] only.        |
| `AListIsSplitOnSemicolonsAndCommasTrimmedAndDeduplicated` | Fact   | A list is split on semicolons and commas, trimmed, and deduplicated without regard to case. |
| `AnExplicitWildcardIsKeptAsTheOperatorsChoice`            | Fact   | An explicit * is kept.                                                                      |
| `TheDynamicEnvironmentDefaultIsTheMachineItself`          | Fact   | The AllowedHosts default of the dynamic environment parses to the machine's own names.      |

### ClientAssetStoreTests

`Jube.Test.Code.ClientAssetStoreTests` — 10 tests. Category: Unit.

| Test                                                                             | Kind   | Verifies                                                                                                                                                                                                               |
|----------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryStaticFileOfABuildIsServedFromTheStoreByThatBuildsKeyAsync`                | Fact   | Every static file a replica publishes for its build can be read back by another replica from the shared cache under that build's identifier.                                                                           |
| `TheIndexPageTheBuildIdFileAndTheServiceWorkerAreNotPublishedAsync`              | Fact   | The index page, the build identifier file and the service worker script are left out of the published set, so none can be fetched from the store and a worker update check always receives the current build's script. |
| `AnUnhashedFileThatChangedBetweenBuildsIsServedAsEachBuildHadItAsync`            | Fact   | A file whose name carries no content hash and whose content changed between two builds is returned with each build's own content.                                                                                      |
| `AnUnchangedFileIsStoredOnceAcrossBuildsAsync`                                   | Fact   | Publishing a second build adds a stored blob only for the file that changed, so identical content is held once across builds.                                                                                          |
| `TheTargetIsOnlyAdvertisedOncePublishingFinishesAndTheLastBuildToStartWinsAsync` | Fact   | The target build is the caller's fallback until a publish completes, and when two builds publish in turn the one that published last is the advertised target.                                                         |
| `ABadOrUnknownRequestIsNeverServedAsync`                                         | Theory | A path with traversal or illegal characters, a malformed or empty build identifier, and a build that was never published all return nothing.                                                                           |
| `AMissingBuildIdPublishesNothingAndDoesNotThrowAsync`                            | Fact   | Publishing from a web root with no build identifier file writes nothing to the cache and raises no error.                                                                                                              |
| `OnlyContentHashedNamesAreTreatedAsImmutable`                                    | Theory | Only file names carrying a content hash are recognised as immutable; plain names such as an image or the favicon are not.                                                                                              |
| `OnlyTheNewestTwoBuildsAreKeptAndTheOldestOnesFilesGoWithItAsync`                | Fact   | Only the newest two builds are kept and the oldest ones files go with it.                                                                                                                                              |
| `BuildsPublishedBeforeTheIndexExistedAreFoundAndRetiredLikeAnyOtherAsync`        | Fact   | Builds that predate the index are found by a key scan on the first publish after the upgrade and retired, newest two kept.                                                                                             |

### ClientBuildAssetMiddlewareTests

`Jube.Test.Code.ClientBuildAssetMiddlewareTests` — 7 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                                                      | Kind   | Verifies                                                                                                                                                                                      |
|-------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ATabOnAnOlderBuildGetsThatBuildsFileFromTheStoreAsync`                                   | Fact   | A request whose build cookie names an older build is answered from the store with that build's file, the right content type and a no-cache header, without reaching the rest of the pipeline. |
| `ATabOnThisReplicasOwnBuildIsLeftToTheNormalStaticFilesAsync`                             | Fact   | A request whose build cookie matches the replica's own build is passed on to the normal static file handling.                                                                                 |
| `ARequestWithNoBuildCookieIsLeftToTheNormalStaticFilesAsync`                              | Fact   | A request carrying no build cookie is passed on to the normal static file handling.                                                                                                           |
| `AFileTheOlderBuildNeverHadFallsThroughToThisReplicaAsync`                                | Fact   | A request from an older build for a file that build never published is passed on to the replica rather than refused.                                                                          |
| `ApiCallsAndWritesAreNeverServedFromTheStoreAsync`                                        | Theory | API paths and non-read methods are always passed on, even when the build cookie names an older build.                                                                                         |
| `ABadCookieIsIgnoredAsync`                                                                | Fact   | A build cookie that is not a valid build identifier is ignored and the request is passed on.                                                                                                  |
| `WhileThePlatformIsHeldAnOlderBuildIsLeftToTheNormalStaticFilesAndTheStoreIsNotReadAsync` | Fact   | While the platform is held a request from an older build is passed on to the normal static files and the shared store is not read.                                                            |

### SvirfdVendoredSourceConventionTests

`Jube.Test.Convention.SvirfdVendoredSourceConventionTests` — 2 tests. Category: Unit.

| Test                                                                | Kind | Verifies                                                                                             |
|---------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `NoProjectReferencesTheSvirfdPackage`                               | Fact | No project references the Svirfd package, so the vendored source is the only copy.                   |
| `TheLibraryIsCompiledIntoTheSvirfdProjectUnderItsOwnProductVersion` | Fact | The library is compiled into Jube.Svirfd under its own product version with its data files embedded. |

### TokenNameEscapeConventionTests

`Jube.Test.Convention.TokenNameEscapeConventionTests` — 3 tests. Category: Convention.

| Test                                           | Kind | Verifies                                               |
|------------------------------------------------|------|--------------------------------------------------------|
| `EveryAllowedEscapeNamesItsJustification`      | Fact | Every allowed escape names its justification.          |
| `NoBrowserCodeEscapesANameOutsideTheKeptSites` | Fact | No browser code escapes a name outside the kept sites. |
| `NoServerCodeEscapesANameOutsideTheKeptSites`  | Fact | No server code escapes a name outside the kept sites.  |

### ClientPrecompressedAssetMiddlewareTests

`Jube.Test.Code.ClientPrecompressedAssetMiddlewareTests` — 15 tests. Category: Unit.

| Test                                                                              | Kind   | Verifies                                                                                                                                                                                                                 |
|-----------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheBestAcceptedVariantIsServedAndDecodesToTheOriginalAsync`                      | Theory | For each Accept-Encoding offer the best accepted precompressed variant is sent with that Content-Encoding, a text/javascript content type and an exact Content-Length, and decodes back to the original bundle.          |
| `TheBrotliVariantIsSmallerThanTheGzipVariantAndBothAreSmallerThanTheSourceAsync`  | Fact   | The stored brotli variant is smaller than the stored gzip variant and both are much smaller than the source.                                                                                                             |
| `AHashedAssetIsImmutableAndEveryResponseVariesOnAcceptEncodingAsync`              | Fact   | A hashed asset keeps the one year immutable cache control and carries Vary Accept-Encoding, an ETag and a Last-Modified.                                                                                                 |
| `OnlyAssetsAreCompressedOnceSoOtherFilesAreServedByTheNormalPathAsync`            | Fact   | Only script, style and similar text files under assets are precompressed; fonts already compressed and files outside assets are left to the normal static files.                                                         |
| `AClientThatAcceptsNeitherVariantGetsTheOriginalBytesAsync`                       | Theory | A client sending no Accept-Encoding, identity, deflate or refusing both with q=0 receives the original uncompressed bytes.                                                                                               |
| `ARepeatedRequestHasTheSameBytesAndValidatorBecauseNothingIsRecompressedAsync`    | Fact   | Two requests for the bundle return identical bytes and the same ETag with a known Content-Length, since the variant is compressed once.                                                                                  |
| `EachEncodingHasItsOwnValidatorAsync`                                             | Fact   | The brotli and gzip variants of one file carry different ETags.                                                                                                                                                          |
| `AMatchingEntityTagGetsANotModifiedWithNoBodyAsync`                               | Fact   | A request whose If-None-Match matches the variant ETag gets 304 with no body and the ETag and cache headers.                                                                                                             |
| `AnEntityTagFromAnotherEncodingDoesNotMatchAsync`                                 | Fact   | An ETag belonging to the gzip variant does not produce a 304 for a brotli request.                                                                                                                                       |
| `ANotModifiedSinceTheLastModifiedGetsANotModifiedAsync`                           | Fact   | A request whose If-Modified-Since is the file's Last-Modified gets 304.                                                                                                                                                  |
| `AHeadRequestCarriesTheHeadersAndNoBodyAsync`                                     | Fact   | A HEAD request returns the encoding and length headers and no body.                                                                                                                                                      |
| `ARangeRequestIsLeftToTheNormalStaticFilesAsync`                                  | Fact   | A request with a Range header is passed to the normal static files and answered 206 uncompressed.                                                                                                                        |
| `AVariantThatIsNotReadyFallsBackToDynamicCompressionOfTheOriginalAsync`           | Fact   | Before the background compression has produced a variant, the file is served by the existing dynamic compressor and still decodes to the original, with the static file's own validator rather than a precompressed one. |
| `WhenCompressionIsConfiguredOffNothingIsPrecompressedAndTheOriginalIsServedAsync` | Fact   | With HTTP compression configured off no variant is produced or served.                                                                                                                                                   |
| `ApiResponsesAreStillCompressedDynamicallyAsync`                                  | Fact   | An API response is still compressed on the fly by the response compression middleware, with no precompressed validator.                                                                                                  |

### SubscriptionStreamShutdownConventionTests

`Jube.Test.Convention.SubscriptionStreamShutdownConventionTests` — 1 test. Category: Convention.

| Test                                                         | Kind | Verifies                                                                                                                            |
|--------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------|
| `EveryStreamHeldOpenForASubscriberEndsWhenTheHostIsStopping` | Fact | Every server sent event stream held open for a subscriber links the host stopping signal, so an open tab does not hold up shutdown. |

### FirstLoadConventionTests

`Jube.Test.Convention.FirstLoadConventionTests` — 5 tests. Category: Convention.

| Test                                                                    | Kind | Verifies                                                                                                                                                         |
|-------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheBuildIdentifierIsReadFromDiskOnceHoweverManyRequestsAskForIt`       | Fact | Reading the build identifier fifty times through one file provider looks the file up a single time, so the page shell never touches the disk to find its build.  |
| `PublishingTheBuildToTheSharedStoreRunsOffTheStartupThread`             | Fact | The job that copies the static files into the shared store hands the work to a background task and returns at once, so startup does not wait for it.             |
| `TheBuildAssetMiddlewareDoesNoFileWorkOfItsOwnOnTheRequestPath`         | Fact | The middleware that serves an older build's files reads from the store only and contains no file system calls of its own.                                        |
| `TheBrowserBundleStaysOneFileThatIsNotPreloadedChunkByChunk`            | Fact | The client build configuration keeps the single self contained bundle and turns off chunk preloading, so a browser never holds chunks from two different builds. |
| `TheTableAnalyserRunsOnceAfterTheMigrationsAndNeverFromARequestHandler` | Fact | The only caller of the unanalysed table analyser in the application is the startup migration step, never an endpoint or middleware.                              |

### SvirfdSnapshotFileTests

`Jube.Test.Svirfd.SvirfdSnapshotFileTests` — 2 tests. Category: Unit.

| Test | Type | Description |
|------|------|-------------|
| `ASnapshotWhoseBlockLengthListIsAFixedExtensionReadsBack` | Fact | A snapshot with a short block length list reads back. |
| `ASnapshotWithIncompressibleBlocksIsWrittenAndReadsBack` | Fact | A snapshot whose blocks do not compress is written and reads back. |

### SvirfdClientDownloadTests

`Jube.Test.Svirfd.Library.SvirfdClientDownloadTests` — 3 tests. Category: Unit.

| Test | Type | Description |
|------|------|-------------|
| `ADownloadThatFailsToDecodeLeavesNoFileInTheCacheAsync` | Fact | A download that cannot be decoded leaves nothing in the cache directory. |
| `AFeedRequestThatNeverAnswersFailsAsAConnectionErrorAsync` | Fact | A feed request with no answer fails after the stall timeout. |
| `AStreamThatSendsMoreThanItsLimitIsRefusedAsync` | Fact | A download larger than its limit is refused. |

## Svirfd

Tests of the Svirfd IP intelligence client: the member catalogue, Directory and Remote hosts, drift, geo extensions,
settings, cache, circuit and narrative, and of the vendored library's address type model and snapshot reader and writer.

### SvirfdMembersTests

`Jube.Test.Svirfd.SvirfdMembersTests` — 6 tests. Category: Unit.

| Test                                                    | Kind | Verifies                                                                      |
|---------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `EveryScalarOfTheRecordGraphIsCatalogued`               | Fact | Every Scalar Of The Record Graph Is Catalogued.                               |
| `TheTimezoneAndTheOperatorDomainMatchFlagAreCatalogued` | Fact | The timezone members and the operator domain match flag are in the catalogue. |
| `PathsFollowTheWireShape`                               | Fact | Paths Follow The Wire Shape.                                                  |
| `MethodsAndTokensAreRecognised`                         | Fact | Methods And Tokens Are Recognised.                                            |
| `SplitSeparatesEntityFromMember`                        | Fact | Split Separates Entity From Member.                                           |
| `ReadsNumbersAndTextFromARecordAsync`                   | Fact | Reads numbers and text from a record.                                         |

### SvirfdDirectoryHostTests

`Jube.Test.Svirfd.SvirfdDirectoryHostTests` — 3 tests. Category: Unit.

| Test                                               | Kind | Verifies                                            |
|----------------------------------------------------|------|-----------------------------------------------------|
| `LoadsTheFixtureSnapshotAndAnswersFromMemoryAsync` | Fact | Loads The Fixture Snapshot And Answers From Memory. |
| `EveryExpectedAddressResolvesAsync`                | Fact | Every Expected Address Resolves.                    |
| `DisabledSettingsNeverStartAClientAsync`           | Fact | Disabled Settings Never Start AClient.              |

### SvirfdResilienceTests

`Jube.Test.Svirfd.SvirfdResilienceTests` — 7 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                                                 |
|-----------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------|
| `TheLookupPipelineUsesTheSharedDefaultsWithTheConfiguredTimeoutAndNoRetry`        | Fact | The Svirfd pipeline takes the shared breaker defaults, the configured lookup timeout and no retries.                     |
| `ATimeoutBelowTheFloorIsRaisedSoThePipelineCanBeBuilt`                            | Fact | A lookup timeout under 50 ms is raised to 50 ms.                                                                         |
| `AServerFailureIsNeverRetriedBecauseTheCallerIsInsideATransactionAsync`           | Fact | A 500 reaches the service once and pauses lookups for about five seconds.                                                |
| `RepeatedNetworkFailuresStopReachingTheServiceAsync`                              | Fact | After the breaker's minimum throughput of failures the service is no longer called.                                      |
| `CallerCancellationIsNotAFailureAndDoesNotOpenAnyCircuitAsync`                    | Fact | Cancelling the caller rethrows and opens no pause.                                                                       |
| `EachHostKeepsItsOwnBreakerSoOneInstallationNeverTripsAnotherAsync`               | Fact | Breaker state is per host instance.                                                                                      |
| `TheLookupRunsOnTheSuppliedExecutorSoProductionSharesTheProcessWideBreakersAsync` | Fact | The lookup builds its pipeline on the executor passed in, which the application supplies as the shared process-wide one. |

### SvirfdTenantSwitchTests

`Jube.Test.Svirfd.SvirfdTenantSwitchTests` — 6 tests. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                                                                                 |
|------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------|
| `ARemoteLookupForATenantWithTheSwitchOffSendsNothingAsync`             | Fact | With the tenant switch off, plain and fresh lookups send nothing.                                                                        |
| `SwitchedOffLookupsNeverTripTheBreakerOrTheCircuitOrFillTheCacheAsync` | Fact | Switched-off lookups never reach the pipeline, so no breaker, pause or cache entry results and an allowed lookup afterwards still works. |
| `ASwitchedOffTenantDoesNotReadTheCacheAnotherTenantFilledAsync`        | Fact | A cached answer from another tenant is not served when the switch is off.                                                                |
| `TheDefaultOverloadsStillAllowTheRemoteLookupAsync`                    | Fact | The overloads without the flag still allow the remote lookup.                                                                            |
| `ADirectoryLookupIsUnaffectedByTheSwitchAsync`                         | Fact | Directory lookups answer regardless of the switch.                                                                                       |
| `TheNullLookupIgnoresTheSwitchAsync`                                   | Fact | The null lookup answers nothing either way.                                                                                              |

### SvirfdPrivacyTests

`Jube.Test.Svirfd.SvirfdPrivacyTests` — 5 tests (33 cases). Category: Unit.

| Test                                                             | Kind   | Verifies                                                                                 |
|------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `OnlyAnHttpsServiceWithoutCredentialsIsTrustedWithTheKey`        | Theory | SvirfdBaseUrl must be https, no user info; http only for loopback.                       |
| `AnInsecureBaseUrlTurnsLookupsOffAndSendsNothingAsync`           | Fact   | An insecure base URL disables the client and sends no request.                           |
| `NonPublicAddressesAreNotRoutable`                               | Theory | Private, loopback, link-local, CGNAT, multicast, unspecified addresses are never public. |
| `PublicAddressesAreRoutable`                                     | Theory | Public IPv4 and IPv6 addresses, including range boundaries, are routable.                |
| `ARemoteLookupSendsOnlyThePublicAddressAndNeverAPrivateOneAsync` | Fact   | One request, the address only in the path, no body; private addresses are not sent.      |

### SvirfdRemoteHostTests

`Jube.Test.Svirfd.SvirfdRemoteHostTests` — 15 tests. Category: Unit.

| Test                                                                         | Kind | Verifies                                                                                                                          |
|------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------|
| `RemoteLookupsAreCachedAndFreshLookupsBypassTheCacheAsync`                   | Fact | Remote Lookups Are Cached And Fresh Lookups Bypass The Cache.                                                                     |
| `RateLimitOpensTheCircuitAndLookupsAnswerNullMeanwhileAsync`                 | Fact | Rate Limit Opens The Circuit And Lookups Answer Null Meanwhile.                                                                   |
| `RetryAfterFromTheServiceSetsTheExactPauseAsync`                             | Fact | A Retry-After on a 429 sets the exact circuit pause.                                                                              |
| `EveryRequestNamesJubeInTheUserAgentAsync`                                   | Fact | Every request carries a Svirfd-dotnet user agent ending in -Jube.                                                                 |
| `AutoModeWithAKeyNeverCallsTheLookupAddressWhileTheSnapshotIsFailingAsync` | Fact | In Auto mode with a key a failing load stays Starting with a scheduled retry and never calls the lookup address. |
| `TheLastErrorIsACategoryAndAStableReferenceAndNeverTheRawExceptionTextAsync` | Fact | The last error reads as a category and an eight character reference, is stable across reads and carries no exception text. |
| `ARefusedKeyIsReportedAsKeyRefusedAsync` | Theory | A 401 or 403 from the feed is the state KeyRefused, which the status enumeration holds. |
| `ARefusedKeyWithADatasetLoadedKeepsAnsweringAsync` | Fact | A key refused after the dataset is loaded leaves lookups answering. |
| `AResyncReplaysDeltasAndDownloadsAgainOnlyWhenFarBehindAsync` | Theory | A resync replays deltas; the dataset is downloaded again only when no delta applies and the index is far behind. |
| `ARedirectToAnotherHostIsRefusedAndTheKeyIsNotSentThereAsync` | Fact | A redirect to another host is not followed. |
| `RefusedKeyOpensTheCircuitUntilRestartAsync`                                 | Fact | Refused Key Opens The Circuit Until Restart.                                                                                      |
| `IndexLoadingPausesBrieflyAsync`                                             | Fact | Index Loading Pauses Briefly.                                                                                                     |
| `SlowServiceIsCutOffByTheLookupTimeoutAsync`                                 | Fact | Slow Service Is Cut Off By The Lookup Timeout.                                                                                    |
| `NonAddressesNeverReachTheServiceAsync`                                      | Fact | Non Addresses Never Reach The Service.                                                                                            |
| `TimeoutOpensTheCircuitSoTheNextLookupDoesNotWaitAgainAsync`                 | Fact | Timeout opens the circuit so the next lookup does not wait again.                                                                 |

### SvirfdDriftTests

`Jube.Test.Svirfd.SvirfdDriftTests` — 6 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                           |
|-----------------------------------------------------------------|------|--------------------------------------------------------------------|
| `IdenticalRecordsHaveNoDriftAsync`                              | Fact | Identical Records Have No Drift.                                   |
| `ChangedScalarsAreReportedByPathWithVolatileFieldsIgnoredAsync` | Fact | Changed Scalars Are Reported By Path With Volatile Fields Ignored. |
| `MissingRecordsCompareAsNoDriftAsync`                           | Fact | Missing Records Compare As No Drift.                               |
| `AnArchivedRecordWithoutAnAddressTypeDoesNotDriftOnItAsync` | Fact | A record archived without an address type shows no drift for it. |
| `SmallScoreMovesModelAndEvidenceCountAreNotDriftAsync` | Fact | Score moves under 0.05, the model version and the evidence count are not drift. |
| `ALargeScoreMoveAndALostScoreAreDriftAsync` | Fact | A larger score move, or a score that becomes unknown, is drift. |

### SvirfdGeoExtensionsTests

`Jube.Test.Svirfd.SvirfdGeoExtensionsTests` — 3 tests. Category: Unit.

| Test                                                | Kind | Verifies                                               |
|-----------------------------------------------------|------|--------------------------------------------------------|
| `DistanceUsesTheLocatedCoordinatesAsync`            | Fact | Distance Uses The Located Coordinates.                 |
| `UnlocatedRecordsAnswerNullAsync`                   | Fact | Unlocated Records Answer Null.                         |
| `HubCoordinatesStandInWhenTheCityIsNotClaimedAsync` | Fact | Hub Coordinates Stand In When The City Is Not Claimed. |

### SvirfdRttChartTests

`Jube.Test.Svirfd.SvirfdRttChartTests` — 2 tests. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                   |
|------------------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `ARecordWithoutProbesHasNoChartAsync`                                  | Fact | A record without probes has no chart.                                      |
| `LocatedProbesAreChartedAgainstTheirDistanceWithThePhysicalBoundAsync` | Fact | Located probes are charted against their distance with the physical bound. |

### SvirfdStartupTests

`Jube.Test.Svirfd.SvirfdStartupTests` — 6 tests. Category: Unit.

| Test                                                         | Kind | Verifies                                                                                |
|--------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `ADisabledIndexIsNeitherStartedNorWaitedForAsync`            | Fact | With the IP intelligence index disabled no job is registered and the start is not held. |
| `WithoutWaitForReadyTheStartIsNotHeldAsync`                  | Fact | Without SvirfdWaitForReady the start is not held for the index.                         |
| `WithWaitForReadyTheStartIsHeldUntilTheIndexHasLoadedAsync`  | Fact | With SvirfdWaitForReady the start is held until the index has loaded.                   |
| `AnIndexThatDoesNotLoadInTimeLetsTheStartGoOnWithAWarnAsync` | Fact | An index that does not load within SvirfdStartupWait lets the start go on with a warn.  |
| `AStopSignalEndsTheWaitWithoutAnErrorAsync`                  | Fact | A stop signal ends the wait at once without a warn or an error.                         |
| `ALoadThatFailsReleasesTheStartAsync`                        | Fact | A load that fails releases the start rather than holding it for the whole wait.         |

### SvirfdSupportTests

`Jube.Test.Svirfd.SvirfdSupportTests` — 6 tests. Category: Unit.

| Test                                            | Kind | Verifies                                        |
|-------------------------------------------------|------|-------------------------------------------------|
| `SettingsReadEveryKeyWithDefaults`              | Fact | Settings Read Every Key With Defaults.          |
| `CacheExpiresAndEvictsWhenFull`                 | Fact | Cache Expires And Evicts When Full.             |
| `CircuitBacksOffOnRepeatedRateLimits`           | Fact | Circuit Backs Off On Repeated Rate Limits.      |
| `NarrativeAdapterKeepsGroupOrderAndTitlesAsync` | Fact | Narrative Adapter Keeps Group Order And Titles. |
| `JsonRoundTripsTheWireShapeAsync`               | Fact | Json Round Trips The Wire Shape.                |
| `NullLookupIsInert`                             | Fact | Null Lookup Is Inert.                           |

### SvirfdServiceTests

`Jube.Test.Svirfd.SvirfdServiceTests` — 7 tests. Category: Service. Collection: Database.

| Test                                                                            | Kind | Verifies                                                                                                                |
|---------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------|
| `LooksUpAnAddressWithTheRecordNarrativeAndCreditAsync`                          | Fact | The lookup returns the record JSON, the narrative groups, the credit and the mode, and the status reports ready.        |
| `EveryModeAndStateOfTheClientHasAnIdInTheDtoEnumerations`                       | Fact | Every mode and state name the Svirfd client can report has an id in the DTO enumerations.                               |
| `RefusesWithoutThePermissionAndOnBadInputAsync`                                 | Fact | The lookup refuses a caller without permission 72, an unauthenticated caller and a value that is not an address.        |
| `ADisabledInstallationAnswersNotFoundAsync`                                     | Fact | A disabled installation answers not found and reports Svirfd off.                                                       |
| `RefusalMessagesComeFromTheLocaliserInTheCallersCultureAsync`                   | Fact | Refusal messages come from `SvirfdResources` in the caller's culture for all ten locales.                               |
| `ATenantWithRemoteLookupsSwitchedOffIsRefusedInRemoteModeAndNothingIsSentAsync` | Fact | With the tenant switch off a Remote mode lookup answers not found, nothing is sent and the status shows the switch off. |
| `ATenantWithRemoteLookupsSwitchedOffStillGetsDirectoryLookupsAsync`             | Fact | With the tenant switch off a Directory mode lookup still answers.                                                       |

### WatcherStreamFrameTests

`Jube.Test.App.Code.Watcher.WatcherStreamFrameTests` — 4 tests. Category: Unit.

| Test                                                    | Kind   | Verifies                                                         |
|---------------------------------------------------------|--------|------------------------------------------------------------------|
| `AJsonPayloadBecomesOneNamedEventFrame`                 | Fact   | A JSON payload becomes one named event frame.                    |
| `LineBreaksInThePayloadCannotInjectAnotherEventOrField` | Fact   | Line breaks in the payload cannot inject another event or field. |
| `AnEmptyPayloadIsDropped`                               | Theory | An empty payload is dropped.                                     |
| `AnOversizePayloadIsDroppedAndOneAtTheLimitIsKept`      | Fact   | An oversize payload is dropped and one at the limit is kept.     |

### WatcherStreamRegistryTests

`Jube.Test.App.Code.Watcher.WatcherStreamRegistryTests` — 4 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                                       |
|---------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `DispatchReachesOnlyTheConnectionsOfThatTenant`                                 | Fact | Dispatch reaches only the connections of that tenant.                                          |
| `DispatchToATenantWithNoConnectionsIsANoOpAndARemovedConnectionReceivesNothing` | Fact | Dispatch to a tenant with no connections is a no op and a removed connection receives nothing. |
| `ASlowClientLosesTheOldestMessagesAndNeverBlocksTheDispatcher`                  | Fact | A slow client loses the oldest messages and never blocks the dispatcher.                       |
| `AbortingAUserCancelsOnlyThatUsersStreamsAndMarksThemRevoked`                   | Fact | Aborting a user cancels only that user's streams and marks them revoked.                       |

### CaseNarrativeRefreshQueueTests

`Jube.Test.App.CaseNarrativeRefreshQueueTests` — 1 test. Category: Unit.

| Test                                                             | Kind | Verifies                                                                      |
|------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `ARejectionBecauseTheQueueIsFullLeavesAWarnAndADuplicateDoesNot` | Fact | A rejection because the queue is full leaves a warn and a duplicate does not. |

### DynamicEnvironmentNumberTests

`Jube.Test.DynamicEnvironment.DynamicEnvironmentNumberTests` — 2 tests. Category: Unit.

| Test                                                       | Kind   | Verifies                                                               |
|------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `AValidNumberIsReadWithoutAWarn`                           | Fact   | A valid number is read without a warn.                                 |
| `ABadNumberFallsBackToTheDefaultWithAWarnNamingTheSetting` | Theory | A bad number falls back to the default with a warn naming the setting. |

### RemovedEnableCallbackSettingTests

`Jube.Test.DynamicEnvironment.RemovedEnableCallbackSettingTests` — 3 tests. Category: Convention.

| Test                                          | Kind   | Verifies                                            |
|-----------------------------------------------|--------|-----------------------------------------------------|
| `TheApplicationHasNoDefaultForEnableCallback` | Fact   | The application has no default for enable callback. |
| `NoDeploymentFileSetsEnableCallback`          | Theory | No deployment file sets enable callback.            |
| `NoSourceFileReadsEnableCallback`             | Fact   | No source file reads enable callback.               |

### DynamicEnvironmentRefreshTests

`Jube.Test.DynamicEnvironment.DynamicEnvironmentRefreshTests` — 9 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                              |
|---------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `AnOverrideIsAppliedAndReportedAsAnOverride`                              | Fact | An override is applied and reported as an override.                                   |
| `ClearingAnOverrideRevertsToTheEnvironmentValue`                          | Fact | Clearing an override reverts to the environment value.                                |
| `AnInvalidOverrideRejectsTheWholeCandidate`                               | Fact | An invalid override rejects the whole candidate.                                      |
| `AnUnknownKeyIsIgnoredAndNeverReported`                                   | Fact | An unknown key is ignored and never reported.                                         |
| `ATokenIsReResolvedEachTimeAndTheReportKeepsTheToken`                     | Fact | Atoken is re resolved each time and the report keeps the token.                       |
| `EveryKeyIsReportedWithItsValueBeforeTokenSubstitutionAndNothingIsMasked` | Fact | Every key is reported with its value before token substitution and nothing is masked. |
| `AChangedConnectionStringAndOtherKeysAreAppliedInOneSwap`                 | Fact | Achanged connection string and other keys are applied in one swap.                    |
| `ApplyingTheSameOverridesAgainChangesNothing`                             | Fact | Applying the same overrides again changes nothing.                                    |
| `ReadersDuringManySwapsOnlyEverSeeWholeSnapshotsAsync`                    | Fact | Readers during many swaps only ever see whole snapshots.                              |

### DynamicEnvironmentRefreshServiceTests

`Jube.Test.App.Code.DynamicEnvironmentRefreshServiceTests` — 3 tests. Category: Service. Collection: PlatformHoldGate.

| Test                                                                              | Kind   | Verifies                                                                                   |
|-----------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `TheFirstRefreshSeedsEveryKeyAndALaterOneAppliesAndClearsAnOverrideAsync`         | Fact   | The first refresh seeds every key and alater one applies and clears an override.           |
| `TheRefreshKeepsRunningWhileThePlatformIsHeldAndEndsWhenItsTokenIsCancelledAsync` | Fact   | The refresh keeps running while the platform is held and ends when its token is cancelled. |
| `AnIntervalOfZeroOrLessReturnsWithoutARunAsync`                                   | Theory | An interval of zero or less returns without a run.                                         |

### EnvironmentSettingCarryForwardTests

`Jube.Test.App.Code.EnvironmentSettingCarryForwardTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                         | Kind | Verifies                                                                                               |
|----------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `AnInstancePointedAtACopyCarriesItsWholeOverrideSetForwardAtTheVersionsFromTheOriginalAsync` | Fact | An instance pointed at acopy carries its whole override set forward at the versions from the original. |
| `ARowAtAnEqualOrHigherVersionIsNeverOverwrittenByTheCarriedSetAsync`                         | Fact | Arow at an equal or higher version is never overwritten by the carried set.                            |
| `NoKeyIsNamedInTheRefreshExceptTheConnectionAndTheIntervalItNeeds`                           | Fact | No key is named in the refresh except the connection and the interval it needs.                        |

### PlatformHoldBootTests

`Jube.Test.App.Code.PlatformHoldBootTests` — 8 tests. Category: Service. Collection: PlatformHoldGate.

| Test                                                                 | Kind | Verifies                                                                         |
|----------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `AMissingTableMeansNotHeldAsync`                                     | Fact | Amissing table means not held.                                                   |
| `TheRowIsReadAndANodeWaitsWhileHeldUntilReleasedAsync`               | Fact | The row is read and anode waits while held until released.                       |
| `AHeldNodeStopsWaitingWhenItIsShuttingDownAsync`                     | Fact | Aheld node stops waiting when it is shutting down.                               |
| `AZeroPollIntervalDisablesTheBootWaitEvenWhenTheRowIsHeldAsync`      | Fact | A zero poll interval skips the boot wait even when the row is held.              |
| `ATestEnvironmentDisablesTheMonitorByDefaultAndAnOrdinaryOneDoesNot` | Fact | A test environment disables the monitor by default and an ordinary one does not. |
| `AHeldMigratingNodeMigratesAndThenWaitsForTheReleaseAsync`           | Fact | A held migrating node migrates and then waits for the release.                   |
| `AHeldNodeThatDoesNotMigrateWaitsAndMigratesNothingAsync`            | Fact | A held node that does not migrate waits and migrates nothing.                    |
| `AFailedMigrationLeavesThePlatformHeldAsync`                         | Fact | A failed migration leaves the platform held.                                     |

### ConnectionStringChangeReactionTests

`Jube.Test.App.Code.ConnectionStringChangeReactionTests` — 9 tests. Category: Unit.

| Test                                                                                  | Kind   | Verifies                                                                                                         |
|---------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------|
| `EitherPostgresConnectionStringKeyClearsThePoolsAndInvalidatesTheSchemaSnapshotsOnce` | Theory | Either Postgres connection string key clears the pools and invalidates the schema snapshots once.                |
| `BothKeysInOneChangeReactOnceNotTwice`                                                | Fact   | Both keys in one change react once and not twice.                                                                |
| `AnyOtherKeyDoesNothing`                                                              | Theory | Any other key, including the cache and migration connection strings, does nothing and logs nothing.              |
| `TheLogLineNamesTheKeysAndNeverAValue`                                                | Fact   | The log line names the keys and never a value.                                                                   |
| `AThrowingPoolClearIsLoggedAndTheInvalidationStillRuns`                               | Fact   | A throwing pool clear is logged and the invalidation still runs.                                                 |
| `AThrowingReactionDoesNotBreakApplyAndTheNewValueIsStillPublished`                    | Fact   | A throwing reaction does not break apply and the new value is still published.                                   |
| `ApplyingAnUnrelatedOverrideThroughARealEnvironmentDoesNotReact`                      | Fact   | Applying an unrelated override through a real environment does not react.                                        |
| `ApplyingAConnectionStringOverrideThroughARealEnvironmentReactsOnce`                  | Fact   | Applying a connection string override through a real environment reacts once and applying it again does nothing. |
| `TheConsumedKeysAreExactlyTheTwoPostgresConnectionStrings`                            | Fact   | The consumed keys are exactly the two Postgres connection strings.                                               |

### RespConnectionStringChangeReactionTests

`Jube.Test.App.Code.RespConnectionStringChangeReactionTests` — 11 tests. Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                                  |
|--------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------|
| `AnyOtherKeyDoesNothingAsync`                                            | Theory | Any other key, including the Postgres connection strings, does nothing and logs nothing.  |
| `TheCurrentNameOrTheLegacyNameReconnectsToTheCurrentValueAsync`          | Theory | The current name or the legacy Redis name of the setting reconnects to the current value. |
| `TheLogLineNamesTheKeyAndNeverAValueAsync`                               | Fact   | The log line names the key and never a value.                                             |
| `AFailedReconnectIsRetriedUntilItSucceedsAsync`                          | Fact   | A failed reconnect is retried until it succeeds.                                          |
| `ARetryThatNeverSucceedsStopsAtTheLimitAndLogsOneErrorWithNoValueAsync`  | Fact   | A retry that never succeeds stops at the limit and logs one error with no value.          |
| `ARetryStopsWhenTheSettingHasMovedOnAsync`                               | Fact   | A retry stops when the setting has moved on to another value.                             |
| `AThrowingReconnectIsLoggedAndNotLostAsync`                              | Fact   | A throwing reconnect is logged and not lost.                                              |
| `AThrowingReconnectDoesNotBreakApplyAndTheNewValueIsStillPublishedAsync` | Fact   | A throwing reconnect does not break apply and the new value is still published.           |
| `ApplyingTheSameOverrideTwiceReactsOnceAsync`                            | Fact   | Applying the same override twice reacts once.                                             |
| `ApplyingAnUnrelatedOverrideThroughARealEnvironmentDoesNotReactAsync`    | Fact   | Applying an unrelated override through a real environment does not react.                 |
| `DisposingTheReactionCancelsAPendingRetryAsync`                          | Fact   | Disposing the reaction cancels a pending retry.                                           |

### PlatformHoldMonitorConnectionStringTests

`Jube.Test.App.Code.PlatformHoldMonitorConnectionStringTests` — 1 test. Category: Service. Collection: PlatformHoldGate.

| Test                                                                      | Kind | Verifies                                                                                                              |
|---------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------|
| `ANewConnectionStringMakesTheMonitorWriteItsUnchangedReportOnceMoreAsync` | Fact | A new connection string makes the monitor write its unchanged report once more and then only when the report changes. |

### PlatformHoldMonitorTests

`Jube.Test.App.Code.PlatformHoldMonitorTests` — 12 tests. Category: Service. Collection: PlatformHoldGate.

| Test                                                                                 | Kind | Verifies                                                                                                                                         |
|--------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------|
| `AQuietNodeRefreshesItsRowOnTheHeartbeatAndNotBeforeAsync`                           | Fact | A quiet node refreshes its row on the heartbeat and not before, and the heartbeat is shorter than the two minutes after which a node is ignored. |
| `AStoppingNodeMarksItsOwnRowStoppedAndStartingAgainClearsItAsync`                    | Fact | A stopping node marks its own row stopped and a node that starts again clears it.                                                                |
| `AStoppingNodeNeverThrowsWhenTheStoreIsUnreachableOrItNeverReportedAsync`            | Fact | Marking a node stopped never throws, whether the store is unreachable or the node never reported.                                                |
| `TheSwitchRowDrivesTheGateBothWaysAsync`                                             | Fact | The switch row drives the gate both ways.                                                                                                        |
| `AFailedReadKeepsTheLastKnownStateAndWritesNothingAsync`                             | Fact | Afailed read keeps the last known state and writes nothing.                                                                                      |
| `TheNodeRowIsWrittenOnlyWhenTheReportChangesAsync`                                   | Fact | The node row is written only when the report changes.                                                                                            |
| `ANodeThatIsNotHeldReportsNoCountsSoARunningNodeDoesNotWriteEveryPollAsync`          | Fact | Anode that is not held reports no counts so arunning node does not write every poll.                                                             |
| `QuiescedIsComputedFromTheThreeCountsAndIgnoresTheExemptJobs`                        | Fact | Quiesced is computed from the three counts and ignores the exempt jobs.                                                                          |
| `AMonitorWhosePollIntervalIsZeroRegistersAndReturnsWithoutTouchingTheGateAsync`      | Fact | A monitor whose poll interval is zero registers and returns without touching the gate.                                                           |
| `TheGateIsSetOnlyWhenTheStateReadDiffersFromTheStateLastAppliedAsync`                | Fact | The gate is set only when the state read differs from the state last applied.                                                                    |
| `ARunParkedInsideTheGateIsNotCountedAsRunningSoAHeldNodeReportsQuiescedAsync`        | Fact | A run parked inside the gate is not counted as running, so a held node reports quiesced.                                                         |
| `ARunningMonitorPollsThroughAHoldAndMarksTheNodeStoppedWhenItsTokenIsCancelledAsync` | Fact | A running monitor polls through a hold and marks the node stopped when its token is cancelled.                                                   |

### ShutdownSequenceTests

`Jube.Test.App.Code.ShutdownSequenceTests` — 2 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                                               | Kind | Verifies                                                                                                                             |
|------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------|
| `TheStoppingSignalIsActedOnBeforeTheHostStopsAndBeforeOtherTasksAreCancelledAsync` | Fact | A task that stops on the early signal has stopped before the host is asked to stop, and the other tasks are cancelled only after it. |
| `WorkThatIgnoresCancellationIsAbandonedWithinTheBudgetAndNamedAsync`               | Fact | A request, a host stop and a task that never finish are abandoned when the budget runs out and are named in the log.                 |

### CaseWorkflowDtoValidatorTests

`Jube.Test.Validations.CaseWorkflowDtoValidatorTests` — 10 tests. Category: Unit.

| Test                                                      | Kind   | Verifies                                                                              |
|-----------------------------------------------------------|--------|---------------------------------------------------------------------------------------|
| `AnEmptyOrKnownValueFieldPassesAsync`                     | Theory | An empty or known Value field passes, whatever its case.                              |
| `AValueFieldThatIsNotANumericFieldOfTheModelFailsAsync`   | Theory | A Value field that is not a numeric field of the model fails.                         |
| `AValueFieldOverOneHundredCharactersFailsAsync`           | Fact   | A Value field over 100 characters fails.                                              |
| `TypologySeverityMustBeADefinedBandAsync`                 | Theory | The typology severity must be a defined band.                                         |
| `TheResolutionTargetIsNotShorterThanAnEarlierTargetAsync` | Theory | The resolution target is not shorter than an earlier target.                          |
| `TheResolutionTargetIsComparedAcrossUnitsAsync`           | Fact   | The resolution target is compared with an earlier target across units.                |
| `AServiceLevelValueIsHeldToTheOldMinuteBoundsAsync`       | Theory | A service level value is held to one minute to 365 days in whatever unit it is given. |
| `AnIntervalThatIsNotOfferedIsRefusedAsync`                | Theory | A unit the field does not offer is refused.                                           |
| `TheDeadlineNearWindowKeepsItsBoundsInDaysAsync`          | Theory | The deadline near window is held to 0 to 365 days.                                    |
| `TheKeyHistoryHalfLifeKeepsItsBoundsInDaysAsync`          | Theory | The key history half life is held to its bounds in days.                              |

### CaseResearchDtoValidatorTests

`Jube.Test.Validations.CaseResearchDtoValidatorTests` — 2 tests. Category: Unit.

| Test                        | Kind | Verifies                       |
|-----------------------------|------|--------------------------------|
| `FiftySourcesAreAccepted`   | Fact | Fifty sources are accepted.    |
| `FiftyOneSourcesAreRefused` | Fact | Fifty one sources are refused. |

### DurationValidatorTests

`Jube.Test.Validations.DurationValidatorTests` — 4 tests. Category: Unit.

| Test                                           | Kind   | Verifies                                                                      |
|------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `TheStatusDwellPairIsCheckedAsync`             | Theory | The longest stay in a status is checked for its unit, value and bounds.       |
| `TheChecklistSlaPairIsCheckedAsync`            | Theory | The checklist item SLA is checked for its unit and value.                     |
| `TheGraphWindowPairIsCheckedAndRequiredAsync`  | Theory | The graph time window is required and checked for its unit, value and bounds. |
| `TheEdgeHalfLifePairIsCheckedAndRequiredAsync` | Theory | The edge half-life is required and checked for its unit, value and bounds.    |

### RespOrchestratorSettingsValidationTests

`Jube.Test.DynamicEnvironment.RespOrchestratorSettingsValidationTests` — 8 tests. Category: Unit.

| Test                                                                | Kind   | Verifies                                                                      |
|---------------------------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `TheKeyIsRegisteredWithItsDefault`                                  | Theory | The key is registered with its default.                                       |
| `TheDefaultsAreValidWithTheSwitchOn`                                | Fact   | The defaults are valid with the switch on.                                    |
| `AnInvalidValueStopsTheStartWithTheSwitchOnAndNamesTheSetting`      | Theory | An invalid value stops the start with the switch on and names the setting.    |
| `NothingIsValidatedWithTheSwitchOff`                                | Theory | Nothing is validated with the switch off.                                     |
| `AValueAtTheBoundaryIsAccepted`                                     | Theory | A value at the boundary is accepted.                                          |
| `AShortestLeaseNeedsACommandTimeoutBelowItsLimit`                   | Fact   | A shortest lease needs a command timeout below its limit.                     |
| `AClusterNameLongerThanSixtyFourCharactersIsRejected`               | Fact   | A cluster name longer than sixty four characters is rejected.                 |
| `AnInvalidLiveOverrideThatSwitchesTheOrchestratorOnIsRejectedWhole` | Fact   | An invalid live override that switches the orchestrator on is rejected whole. |

### AddressTypeScorerTests

`Jube.Test.Svirfd.Library.AddressType.AddressTypeScorerTests` — 24 tests (27 cases). Category: Unit.

| Test                                                                    | Kind   | Verifies                                                                             |
|-------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------|
| `NoEvidenceAtAll_IsUnknown_NotNo`                                       | Fact   | With no facts there is no type, basis or score, and no evidence.                     |
| `Tor_HasNoWeight_BecauseExitsRunAtHomesToo`                             | Fact   | The facts carry no Tor field, so a Tor listing cannot move a score.                  |
| `ACloudRange_IsHostingWithAListedBasis`                                 | Fact   | A cloud range scores as hosting with a listed basis.                                 |
| `AVpnOperatorOrRelay_IsHosting_ButLessThanACloudRange`                  | Fact   | A VPN operator or relay leans to hosting but does not reach a label alone.           |
| `TheCommunityVpnAggregate_OnlyNudgesHosting`                            | Fact   | The community VPN list only nudges hosting.                                          |
| `ABlocksOwnHostnameClass_IsLabelledWithAHostnameBasis`                  | Theory | Each hostname class gets its label with a hostname basis.                            |
| `SampleAgreement_ScalesTheHostnameWeight_AndZeroMeansFullWeight`        | Fact   | Sample agreement scales the hostname weight, and no sample counts means full weight. |
| `TheOperatorsName_CountsOnlyWhereTheHostnameSaysNothing`                | Fact   | The operator's name counts only where the hostname says nothing.                     |
| `CarrierGradeNat_NudgesResidentialAndMobileOnly`                        | Fact   | A shared address nudges residential and mobile only.                                 |
| `TheOperatorMix_NeedsAtLeastTenOtherBlocks`                             | Fact   | The operator mix counts only from ten other classified blocks.                       |
| `AStrongMajorityInTheMix_ReachesALabelAlone_WithAnOperatorBasis`        | Fact   | A strong majority in the operator mix gives a label with an operator basis.          |
| `AnEvenMix_ClaimsNothing`                                               | Fact   | An evenly split operator mix gives no label.                                         |
| `AWeakHint_DoesNotLetALabelTheOperatorMade_PastTheGate`                 | Fact   | A weak hint does not carry an operator label past a closed gate.                     |
| `TheMix_CountsForHalfBesideAHostnameOrAList`                            | Fact   | The operator mix counts for half beside a hostname or a list.                        |
| `ACloudRange_BeatsAResidentialHostname_AsAConflictOfListedAgainstNamed` | Fact   | A cloud range outweighs a residential hostname.                                      |
| `AHostnameAndAnOperatorMixThatDisagree_GiveNoLabel`                     | Fact   | A hostname and an operator mix that disagree give no label.                          |
| `TwoClassesThatTie_GiveNoLabel`                                         | Fact   | Two classes that tie give no label.                                                  |
| `TheGate_WithholdsAnOperatorBasisLabel_ButKeepsTheScores`               | Fact   | A closed gate withholds an operator label but keeps the scores and evidence.         |
| `TheGate_NeverWithholdsAListedOrHostnameLabel`                          | Fact   | A closed gate never withholds a listed or hostname label.                            |
| `TheBasis_IsTheStrongestKindOfEvidenceForTheLabel`                      | Fact   | The basis is the strongest kind of evidence for the label.                           |
| `TheEvidence_IsAtMostFive_StrongestFirst`                               | Fact   | At most five distinct evidence items are given, strongest first.                     |
| `TheScores_AreTwoDecimalsBetweenZeroAndOne`                             | Fact   | Every score is between zero and one with two decimals.                               |
| `ScoringTheSameFactsTwice_GivesTheSameBlock`                            | Fact   | The same facts give the same block twice.                                            |
| `TheNetworkTypes_MapToTheFourClasses_AndTheRestCountForNothing`         | Fact   | Network types map to the four classes and all others count for nothing.              |

### AddressTypeModelTests

`Jube.Test.Svirfd.Library.AddressType.AddressTypeModelTests` — 15 tests (17 cases). Category: Unit.

| Test                                                                                             | Kind   | Verifies                                                                                             |
|--------------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `TheMix_CountsBlocksByClass_PerOriginOperator_AndSkipsTheRest`                                   | Fact   | The mix counts classified blocks per origin operator and skips other types.                          |
| `TheBlocksOwnCount_IsTakenOutOfTheMix_ForItsOwnLookup`                                           | Fact   | A block is taken out of the operator mix for its own lookup.                                         |
| `AnAddressWithNoBlockOfItsOwn_IsComparedWithEveryBlockOfTheOperator`                             | Fact   | An address without a block of its own is compared with every block of the operator.                  |
| `HeldOutBlocks_AreAboutATenth_AndTheSameWhateverTheOrder`                                        | Fact   | About one block in ten is held out, whatever the order of the blocks.                                |
| `AnOperatorWhoseBlocksAgreeWithTheirNames_OpensTheGate_AndTheLabelIsServedOnAnOperatorBasis`     | Fact   | An operator whose blocks agree with their names opens the gate and is labelled on an operator basis. |
| `AnOperatorWhoseBlocksDisagreeWithTheirNames_ShutsTheGate_AndTheLabelIsWithheldButTheScoresShow` | Fact   | An operator whose blocks disagree with their names shuts the gate, so scores show without a label.   |
| `AClassWithTooFewHeldOutLabels_IsGatedClosed_WhateverItsAgreement`                               | Fact   | A class with too few held out labels stays gated whatever its agreement.                             |
| `TheCheck_ScoresHeldOutBlocksWithoutTheirHostname_AndWithoutAnyHeldOutBlockInTheMix`             | Fact   | Held out blocks are scored without their own hostname and outside the check mix.                     |
| `BlocksInsideCloudRanges_AreCheckedForHostnamesThatSayHosting`                                   | Fact   | Blocks in cloud ranges are checked for hostnames that say hosting.                                   |
| `Coverage_CountsLabelledBlocksByBasis_AndWhatTheGateWithheld`                                    | Fact   | Coverage counts labelled blocks by basis and those the gate withheld.                                |
| `BuildingTwice_GivesTheSameModel_NoMatterTheOrderThePrefixesWereAdded`                           | Fact   | The same data gives the same model whatever the order the prefixes were added.                       |
| `TheModelHoldsNoReferenceToTheSnapshot_SoReplacingTheSnapshotFreesTheOldIndex`                   | Fact   | The model keeps no reference to the snapshot it was built from.                                      |
| `ASnapshotThatNoStoreHasInstalled_ScoresWithoutAMix_AndNeverClaimsAnOperatorLabel`               | Fact   | A snapshot no store has installed scores without a mix and claims no operator label.                 |
| `BogonSpecialAndUnroutedAddresses_HaveNoBlock`                                                   | Theory | Bogon, shared and unrouted addresses have no address type block.                                     |
| `TheRecord_NeverImpliesAProxyVerdict`                                                            | Fact   | The address type block never implies a proxy verdict.                                                |

### AddressTypeStoreTests

`Jube.Test.Svirfd.Library.AddressType.AddressTypeStoreTests` — 5 tests. Category: Unit.

| Test                                                                                      | Kind | Verifies                                                                        |
|-------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `AFullSnapshot_GetsAModelBeforeItIsServed`                                                | Fact | A full snapshot gets a model before it is served.                               |
| `ADelta_CarriesTheModelOver_AndABuildIsNotRepeated`                                       | Fact | A delta within a day carries the model over without a rebuild.                  |
| `ADeltaAfterADay_IsServedAtOnceWithTheOldModel_AndTheModelIsRebuiltOffTheLookupPathAsync` | Fact | A delta after a day is served at once and the model is rebuilt behind the swap. |
| `ARebuildThatFinishesAfterANewerDelta_ReachesTheNewerSnapshotTooAsync`                    | Fact | A rebuild that ends after a newer delta reaches the newer snapshot.             |
| `ANewFullSnapshot_GetsAModelOfItsOwn_NotTheOldOnes`                                       | Fact | A new full snapshot gets a model of its own.                                    |

### AddressTypeFeedTests

`Jube.Test.Svirfd.Library.AddressType.AddressTypeFeedTests` — 4 tests. Category: Unit.

| Test                                                           | Kind | Verifies                                                                              |
|----------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `AnOldPayloadWithoutTheFields_ReadsAsUnknownAgreement`         | Fact | A record written without the agreement fields reads them as zero.                     |
| `TheVotes_RoundTripThroughTheFeed`                             | Fact | The agreement fields survive a round trip through the feed.                           |
| `TheNewFields_ComeLastInTheRecord_SoNoExistingFieldMoves`      | Fact | The agreement fields are last in the record, so no earlier field moves.               |
| `TheLocalLibraryAndTheService_GiveTheSameBlock_ForTheSameFeed` | Fact | A store loaded from feed bytes gives the same blocks and check as the original store. |

### SnapshotWriterTests

`Jube.Test.Svirfd.Library.SnapshotWriterTests` — 9 tests. Category: Unit.

| Test                                                                               | Kind | Verifies                                                                                        |
|------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------|
| `TheUncompressedBytesAreTheSerializersOwn`                                         | Fact | The uncompressed bytes equal the serializer's own.                                              |
| `TheReaderThatExistsReadsTheNewFile_AndGetsTheSameIndex`                           | Fact | The serializer reads the written file back into the same index.                                 |
| `AFileFromTheOldWriterStillLoads_AndTheTinyCaseHasNoBlockBelowTheMinimum`          | Fact | A file written by the serializer still loads, as does a very small written file.                |
| `ABlockOfALiteralFewBytesIsAValidBlock`                                            | Fact | A file whose last block is only a few bytes still reads.                                        |
| `WritingDoesNotBufferThePayload`                                                   | Fact | Writing allocates far less than the size of the payload.                                        |
| `TheOldWayAllocatesTheWholePayloadAndMore_SoTheTestAboveCanFail`                   | Fact | The serializer allocates well over the payload, so the memory bound above can fail.             |
| `TheStreamingReaderGivesTheSerializersDto_FromTheNewFile_AndFromTheOldWritersFile` | Fact | The streaming reader gives the same data as the serializer for new, old and uncompressed files. |
| `TheStreamingReaderReadsAnIndexThatServesTheSame`                                  | Fact | An index read by the streaming reader has the same table counts.                                |
| `TheStreamingReaderSkipsATableItDoesNotKnow`                                       | Fact | The streaming reader skips a table it does not know.                                            |

### SnapshotReaderLimitsTests

`Jube.Test.Svirfd.Library.SnapshotReaderLimitsTests` — 5 tests (6 cases). Category: Unit.

| Test                                                                             | Kind   | Verifies                                                                                            |
|----------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `ACancelledReadOnAStalledStreamEndsPromptlyAsCancelledAsync`                     | Fact   | Cancelling a read on a stalled stream ends it as cancelled.                                         |
| `AStalledStreamFailsAfterTheStallTimeoutAsADroppedConnectionAsync`               | Fact   | A stalled stream fails as an I/O error after the stall timeout.                                     |
| `ASlowButMovingStreamIsNeverCutAsync`                                            | Fact   | A slow stream that keeps moving is not cut.                                                         |
| `NestingOneHundredThousandDeepInAnUnknownValueFailsCleanlyNotWithAStackOverflow` | Fact   | Very deep nesting in an unknown value fails with a serialisation error instead of a stack overflow. |
| `ADeclaredCountOfIntMaxWithNoDataFailsCleanlyWithoutALargeAllocation`            | Theory | A huge declared count with no data fails without a large allocation, compressed or not.             |

## Upload scanning

### ClamAvUploadScannerTests

`Jube.Test.UploadScan.ClamAvUploadScannerTests` — 8 tests. Category: Unit.

| Test                                                          | Kind   | Verifies                                                                                                                |
|---------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------|
| `TheContentIsSentAsLengthPrefixedChunksWithATerminatorAsync`  | Theory | The content reaches clamd as INSTREAM chunks of at most 64 KiB, each prefixed with its length, ended by an empty chunk. |
| `TheTestFileIsReportedInfectedWithItsSignatureAsync`          | Fact   | The EICAR test file is infected and carries the name of the threat.                                                     |
| `AReplyThatIsNotExactlyOkIsNeverCleanAsync`                   | Theory | A size limit, an error or any other reply is never clean.                                                               |
| `ASizeLimitReachedPartWayThroughTheStreamIsTooLargeAsync`     | Fact   | A daemon that stops the stream at its limit gives too large.                                                            |
| `AServerThatClosesWithoutReplyingIsUnavailableAsync`          | Fact   | No reply is unavailable.                                                                                                |
| `TheProbeExpectsPongAsync`                                    | Theory | The probe sends PING and accepts only PONG.                                                                             |
| `ARefusedConnectionIsUnavailableThroughTheGateAsync`          | Fact   | A refused connection refuses the upload as unavailable.                                                                 |
| `AServerThatNeverRepliesTimesOutWithinTheConfiguredTimeAsync` | Fact   | A silent daemon times out within the configured time.                                                                   |

### IcapUploadScannerTests

`Jube.Test.UploadScan.IcapUploadScannerTests` — 7 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                                                           |
|---------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------|
| `NoModificationIsCleanAndTheContentArrivesWholeAsync`                     | Fact   | Status 204 is clean and the chunked content arrives whole.                                                         |
| `AnInfectionHeaderIsInfectedWithTheSignatureAsync`                        | Theory | A 200 with an infection header is infected with the name of the threat where one is given.                         |
| `OnlyNoModificationIsCleanAsync`                                          | Theory | Every other status is a refusal.                                                                                   |
| `TheEncapsulatedOffsetsAreTheRealBytePositionsAndNoNameOrUserIsSentAsync` | Theory | The Encapsulated offsets match the bytes for RESPMOD and REQMOD, and no file name, user or client address is sent. |
| `TheExtraHeaderIsSentOnlyWhenSetAsync`                                    | Theory | The configured header is sent only when it is set.                                                                 |
| `ResponseHeadersBeyondTheCapAreNotCleanAsync`                             | Fact   | Response headers beyond 16 KiB are not clean.                                                                      |
| `TheProbeAsksForTheOptionsOfTheServiceAsync`                              | Fact   | The probe sends OPTIONS and accepts 200.                                                                           |

### UploadScanTransportSecurityTests

`Jube.Test.UploadScan.UploadScanTransportSecurityTests` — 4 tests. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                       |
|------------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `ACertificateTrustedThroughTheCertificateAuthorityFileIsAcceptedAsync` | Fact | A certificate trusted through the configured authority file is accepted.       |
| `AnUntrustedCertificateOrAWrongNameFailsClosedAsync`                   | Fact | An untrusted certificate or a wrong name refuses the upload and sends nothing. |
| `AServerThatSpeaksPlainTextFailsClosedAsync`                           | Fact | A scanner that does not speak TLS when TLS is on refuses the upload.           |
| `TheClientCertificateIsPresentedForMutualAuthenticationAsync`          | Fact | The client certificate is presented.                                           |

### UploadScanSettingsReaderTests

`Jube.Test.UploadScan.UploadScanSettingsReaderTests` — 5 tests. Category: Unit.

| Test                                                 | Kind   | Verifies                                                                    |
|------------------------------------------------------|--------|-----------------------------------------------------------------------------|
| `ScanningIsOffUnlessSwitchedOnWithTrue`              | Theory | Scanning is off unless the switch is True.                                  |
| `TheDefaultsApplyWhereOnlyTheHostIsGiven`            | Fact   | The documented defaults apply.                                              |
| `TheIcapProviderHasItsOwnPort`                       | Fact   | The ICAP provider defaults to port 1344.                                    |
| `ASettingThatCannotBeUsedLeavesScanningOnAndInvalid` | Theory | An unusable setting leaves scanning on and invalid, so uploads are refused. |
| `AMissingCertificateFileIsInvalid`                   | Theory | A certificate file that does not exist is invalid.                          |

### UploadScanGateTests

`Jube.Test.UploadScan.UploadScanGateTests` — 12 tests. Category: Unit.

| Test                                                                 | Kind   | Verifies                                                                                                                  |
|----------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------|
| `WhenOffNeitherTheStreamNorTheScannerIsTouchedAsync`                 | Fact   | With scanning off nothing is read, contacted, logged or recorded.                                                         |
| `ContentOverTheLimitIsRefusedWithoutAConnectionAsync`                | Fact   | Content over the limit is refused without contacting the scanner.                                                         |
| `AStreamLongerThanDeclaredIsRefusedAsync`                            | Fact   | A stream longer than declared is refused and rewound.                                                                     |
| `EveryOutcomeThatIsNotCleanThrowsAndWritesOneEventAsync`             | Theory | Every outcome other than clean refuses and writes one event with the hash of the content.                                 |
| `CleanWritesNothingAndLeavesTheStreamWhereItWasAsync`                | Fact   | A clean verdict records nothing and leaves the stream in place.                                                           |
| `AScannerThatThrowsOrSettingsThatAreInvalidRefuseAsUnavailableAsync` | Fact   | A scanner failure or invalid settings refuse as unavailable.                                                              |
| `ARecordThatCannotBeWrittenStillRefusesAsync`                        | Fact   | A refusal stands when its record cannot be written.                                                                       |
| `CancellationByTheCallerIsNotARefusalAsync`                          | Fact   | Cancellation by the caller surfaces as cancellation and records nothing.                                                  |
| `TheConcurrencyLimitHoldsAndWaitingCountsAgainstTheTimeoutAsync`     | Fact   | The concurrency limit holds and the wait for a slot counts against the timeout.                                           |
| `NeitherTheAuditLineNorTheEventCarriesTheFileNameAsync`              | Fact   | Neither the audit line nor the event carries the file name, and the name of the threat is stripped of control characters. |
| `TheExtraHeaderValueIsNeverLoggedOrRecordedAsync`                    | Fact   | The header value is never logged.                                                                                         |
| `TheProbeRecordsOnlyAFailureAndDoesNothingWhenOffAsync`              | Fact   | The probe does nothing while scanning is off and records only a failure.                                                  |

### SanctionFileScanTests

`Jube.Test.UploadScan.SanctionFileScanTests` — 2 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                                  |
|----------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `AClearedFileIsHandedBackAtItsStartAndARefusedOneIsLeftInPlaceAsync` | Fact | A cleared sanctions file is read from its start and a refused one stays where it is.      |
| `ADownloadIsRefusedBeforeItCanBeReadAsync`                           | Fact | A downloaded list is refused before it is parsed, and is untouched while scanning is off. |

### UploadScanEventStoreTests

`Jube.Test.UploadScan.UploadScanEventStoreTests` — 1 test. Category: Service. Collection: Database.

| Test                                                         | Kind | Verifies                                                                    |
|--------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `ARefusalIsStoredThroughTheWriterOnAConnectionOfItsOwnAsync` | Fact | A refusal is stored even when the transaction of the caller is rolled back. |

### ComposeUploadScanConventionTests

`Jube.Test.Convention.ComposeUploadScanConventionTests` — 2 tests. Category: Convention.

| Test                                                                 | Kind | Verifies                                                                                       |
|----------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `EveryUploadScanSettingIsPassedThroughAComposeVariableOfTheSameName` | Fact | Every upload scan setting can be set by a Compose variable, and none is named after a product. |
| `TheScannerIsNamedOnlyInItsOwnServiceBlockAndNothingDependsOnIt`     | Fact | The default Compose file names the scanner product only in its own service block.              |

### HostConfigurationReloadOffTests

`Jube.Test.Infrastructure.HostConfiguration.HostConfigurationReloadOffTests` — 1 test. Category: Unit.

| Test                                    | Kind | Verifies                                                                                                                                      |
|-----------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------|
| `ATestHostDoesNotWatchItsSettingsFiles` | Fact | A host built in the tests does not watch its settings files, so the hosts of a parallel run do not exhaust the inotify instances of the user. |
