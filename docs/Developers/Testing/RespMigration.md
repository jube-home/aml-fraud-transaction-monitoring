---
layout: default
title: RESP Key Migration
nav_order: 33
parent: Testing
grand_parent: Developers
---

# RESP Key Migration

The tests of the RESP key migration in Jube.CLI, described in Concepts, CLI RESP Key Migration. The service tests need
two RESP servers, so they are skipped unless both `JubeTestRespConnectionString` and
`JubeTestRespTargetConnectionString` are set, and they run in the `RespMigration` collection so that they take turns.
They use database 9 of each server, which the engine tests do not use, give every test its own key prefix,
`ZzRespMigrate:`, and remove only the keys they created, by name. Nothing is ever flushed.

## General

### RespMigrationArgumentsTests

`Jube.Test.CommandLine.RespMigrationArgumentsTests` — 6 tests. Category: Unit.

| Test                                                                                | Kind | Verifies                                                                                                                          |
|-------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------|
| `TheFunctionsSetTheirOptionAndReportHowManyParametersTheyConsume`                   | Fact | Every RESP function sets its option and reports the number of parameters it consumes, so the loop of the command line skips them. |
| `TheExistingFunctionsAreNotRespFunctions`                                           | Fact | The connection string and password reset functions that already existed are not claimed by the RESP functions.                    |
| `AMissingOrNonNumericParameterIsRefusedByName`                                      | Fact | A missing parameter or one that is not a whole number is refused with a message that names it.                                    |
| `OptionsAreValidatedBeforeAnythingIsConnected`                                      | Fact | Options are validated before any connection, so a missing connection string or a batch size of zero is refused.                   |
| `TheKeyspaceDigestDoesNotDependOnTheOrderItemsAreAddedInAndDoesNotCancelDuplicates` | Fact | The keyspace digest is the same for any order of the same keys, and a key added twice does not cancel itself out.                 |
| `KeyNamesAreRenderedWithControlCharactersAndBinaryEscaped`                          | Fact | Key names are rendered for the screen with control characters and binary bytes escaped.                                           |

### RespMigrationCopyTests

`Jube.Test.CommandLine.RespMigrationCopyTests` — 13 tests. Category: Service. Collection: RespMigration.

| Test                                                                      | Kind | Verifies                                                                                                                                                       |
|---------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryTypeRoundTripsWithBinaryAndEmptyValuesAsync`                        | Fact | A string, hash, set, sorted set and list round trip, including binary values and names, empty values, exact scores and an ordered list with repeated elements. |
| `CollectionsLargerThanThePageSizeAreCopiedWholeAsync`                     | Fact | A hash, set, sorted set and list of 1003 members are copied whole when the page size is 7, so the incremental reads cross many pages.                          |
| `AStringLargerThanTheStringPageIsCopiedByRangeAsync`                      | Fact | A string larger than the string page is read and written in ranges, byte for byte, with its expiry.                                                            |
| `TimeToLiveIsCarriedAndPersistentKeysStayPersistentAsync`                 | Fact | The remaining time to live is carried for every type, and a key without one stays without one.                                                                 |
| `AKeyThatHasAlreadyExpiredOnTheSourceIsNotCreatedWithoutExpiryAsync`      | Fact | A key that expired on the source is not created on the target at all, and a key that has not expired is.                                                       |
| `AKeyOfAnUnsupportedTypeFailsTheRunByNameAndTheOthersAreStillCopiedAsync` | Fact | A stream is reported by name, fails the run with a non-zero exit, and does not stop the other keys being copied.                                               |
| `ANonEmptyTargetIsRefusedWithTheKeyCountAndNothingIsWrittenAsync`         | Fact | A target that holds keys is refused with the count, and nothing is written to it.                                                                              |
| `OverwriteReplacesAKeyWholeAndNeverMergesAsync`                           | Fact | With overwrite a key on both sides is replaced whole, including one of another type, nothing is merged, and a key only on the target is left and reported.     |
| `TheSourceIsOnlyReadAndIsLeftExactlyAsItWasAsync`                         | Fact | The source keys, their content and their expiry are identical after the copy.                                                                                  |
| `ASourceAndTargetThatAreTheSameDatabaseAreRefusedAsync`                   | Fact | A source and a target that are the same server and database are refused before anything is read or written, even with overwrite.                               |
| `ManyMixedKeysAcrossManyBatchesAreCopiedAndVerifiedAsync`                 | Fact | 3000 mixed keys across many batches are all copied, identical, and verified.                                                                                   |
| `VerificationAfterTheCopyCanBeSwitchedOffAsync`                           | Fact | The verify at the end of the copy can be switched off, and the output says so.                                                                                 |
| `TheOutputNeverContainsTheConnectionStringsOrAPasswordAsync`              | Fact | A failed connection names the side and the exception, and never prints any part of the connection string or the password.                                      |

### RespMigrationVerifyTests

`Jube.Test.CommandLine.RespMigrationVerifyTests` — 15 tests. Category: Service. Collection: RespMigration.

| Test                                                                            | Kind | Verifies                                                                                                            |
|---------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------|
| `AFaithfulCopyPassesAndPrintsEqualKeyspaceDigestsAndCountsByTypeAsync`          | Fact | A faithful copy passes, the counts by type are printed for both sides, and the two keyspace digests are equal.      |
| `TheKeyspaceDigestIsTheSameOnEveryRunAndDiffersWhenContentDiffersAsync`         | Fact | The keyspace digest is the same on every run, and the target digest changes when a value on the target changes.     |
| `VerifyOnlyReadsAndLeavesBothSidesExactlyAsTheyWereAsync`                       | Fact | Verify writes nothing to either side, even when it finds differences.                                               |
| `AKeyMissingFromTheTargetIsReportedByNameAsync`                                 | Fact | A key missing from the target fails the verify and is named.                                                        |
| `AKeyOnlyOnTheTargetIsReportedByNameAsync`                                      | Fact | A key only on the target fails the verify and is named.                                                             |
| `AChangedValueInAStringAHashAndASetIsEachReportedAsDifferentContentAsync`       | Fact | A changed string, hash value and set member are each reported as different content.                                 |
| `AScoreThatDiffersByOneBitIsReportedAsDifferentContentAsync`                    | Fact | A sorted set score that differs by one bit is reported as different content.                                        |
| `AReorderedListWithTheSameElementsIsReportedAsDifferentContentAsync`            | Fact | A list with the same elements in another order is reported as different content.                                    |
| `AKeyOfAnotherTypeOnTheTargetIsReportedAsDifferentTypeAsync`                    | Fact | A key of another type on the target is reported as a different type, naming both.                                   |
| `ALostExpiryAndAnInventedExpiryAreReportedAsDifferentTimeToLiveAsync`           | Fact | A key that lost its expiry, and one that gained an expiry the source does not have, are reported.                   |
| `AnExpiryFarFromTheSourceFailsAndOneWithinTheToleranceDoesNotAsync`             | Fact | A remaining time to live within the tolerance passes, one further away fails, and widening the tolerance passes it. |
| `AKeyAboutToExpireOnTheSourceAndGoneFromTheTargetIsExpiredAndNotAMismatchAsync` | Fact | A key that is about to expire on the source and is gone from the target is counted as expired, not as missing.      |
| `OnScreenMismatchesAreCappedAndTheReportFileHoldsEveryOneAsync`                 | Fact | The screen lists no more than the cap and the report file holds every mismatch and the summary.                     |
| `AKeyOfAnUnsupportedTypeOnTheSourceFailsTheVerifyByNameAsync`                   | Fact | A key of an unsupported type on the source fails the verify and is named.                                           |
| `AnEmptySourceAndTargetPassWithZeroKeysAsync`                                   | Fact | An empty source and an empty target pass with zero keys.                                                            |
