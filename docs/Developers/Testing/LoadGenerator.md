---
layout: default
title: Load Generator
nav_order: 48
parent: Testing
grand_parent: Developers
---

# Load Generator

The tests of `Jube.LoadTest`, the fixed-rate load generator that the soak and the knee search drive. None of them uses a
network or a wall clock: the scheduler and the dispatcher are driven by a manual clock and a scripted sender, so they
run in milliseconds and cannot flake. The scheduler is a stopwatch schedule (request `n` is due at `n / rate` seconds),
so the rate is not quantised to whole milliseconds, and every request writes a row to the response sample whatever its
outcome.

## General

### OutcomeClassifierTests

`Jube.Test.LoadTest.OutcomeClassifierTests` — 5 tests. Category: Unit.

| Test                                                         | Kind | Verifies                                                                                                       |
|--------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `StatusesAreClassifiedAsOkDuplicateOrHttpWithTheCode`        | Fact | A 2xx is ok, a 409 or a replayed answer is a duplicate, and any other status is `http_` and its code.          |
| `ARefusedConnectionIsRefusedWhateverWrapsIt`                 | Fact | A refused connection is `refused` however deep in the exception chain the socket error sits.                   |
| `AnHttpClientTimeoutIsATimeout`                              | Fact | A client time-out, and any cancellation, is `timeout`.                                                         |
| `AResetOrAbortedConnectionIsReset`                           | Fact | A reset or aborted connection, or an I/O failure mid-response, is `reset`.                                     |
| `AnythingElseIsOtherAndNeverCarriesTheExceptionText`         | Fact | An unclassified failure is `other` and the row carries the label only, never the text of the exception.        |

### RateSchedulerTests

`Jube.Test.LoadTest.RateSchedulerTests` — 5 tests. Category: Unit.

| Test                                                         | Kind | Verifies                                                                                                       |
|--------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `ThreeHundredASecondDispatchesNineThousandInThirtySecondsAsync`   | Fact | At 300 a second the scheduler dispatches 9,000 plus or minus 9 in 30 seconds, and 300 in every whole second.   |
| `AnOversleepingTimerDoesNotLoseOrBunchRequestsAsync`              | Fact | A timer that wakes a millisecond late loses nothing, sends nothing early and is never more than that late.     |
| `AStallIsCaughtUpAndTheWholeScheduleStillRunsAsync`               | Fact | After a half second stall every request is still dispatched, once, in order.                                   |
| `ACancelledRunDispatchesNothingAsync`                        | Fact | A cancelled run throws and dispatches nothing.                                                                 |
| `TheDueTimeOfRequestNIsNOverTheRate`                         | Fact | Request `n` is due at `n / rate` seconds, with no rounding to a millisecond.                                   |

### RequestDispatcherTests

`Jube.Test.LoadTest.RequestDispatcherTests` — 2 tests. Category: Unit.

| Test                                                         | Kind | Verifies                                                                                                       |
|--------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `ARowIsWrittenForEveryDispatchedRequestWhateverItsOutcomeAsync`   | Fact | Rows written equal requests dispatched, with every outcome kind, unique identities, endpoint, phase and lag.   |
| `SamplingThinsTheSuccessesAndNeverTheFailuresAsync`               | Fact | With the success sample rate at zero only the failures are written, and every failure is.                      |

### ResponseSampleCsvTests

`Jube.Test.LoadTest.ResponseSampleCsvTests` — 3 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                                                                    |
|-----------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------|
| `TheFiveOriginalColumnsKeepTheirPlaceAndTheNewOnesFollow`       | Fact | The original five columns keep their position and the new columns are appended after them.                  |
| `ARowHasAUtcTimestampAndOneFieldPerColumn`                      | Fact | The timestamp is UTC with a trailing Z and a row has exactly as many fields as the header.                  |
| `AFieldWithACommaIsQuotedSoTheColumnsDoNotShift`                | Fact | A label containing a comma is quoted, so the columns after it do not shift.                                 |
