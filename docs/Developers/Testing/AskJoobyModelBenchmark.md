---
layout: default
title: Ask Jooby model benchmark
nav_order: 31
parent: Testing
grand_parent: Developers
---

# Ask Jooby model benchmark

The tests of the model compatibility check and benchmark: the probes, the scoring, the recommendation, the viability
score, the endpoint rules, the stored runs and their cancellation.

### AskJoobyBenchmarkChartRendererTests

`Jube.Test.Service.Query.AskJoobyBenchmark.AskJoobyBenchmarkChartRendererTests` — 5 tests. Category: Unit.

| Test                                            | Kind | Verifies                                                |
|-------------------------------------------------|------|---------------------------------------------------------|
| `NoAreasRendersTheEmptyChartNotAnError`         | Fact | No areas renders the empty chart not an error.          |
| `AnAreaRowIsDrawnWithItsPassRate`               | Fact | An area row is drawn with its pass rate.                |
| `ARowWithNoAreaIsLeftOutOfTheAreaChart`         | Fact | A row with no area is left out of the area chart.       |
| `TheComparisonIsCappedAtTheMaximumNumberOfRuns` | Fact | The comparison is capped at the maximum number of runs. |
| `NoRunsRendersTheEmptyComparison`               | Fact | No runs renders the empty comparison.                   |

### AskJoobyBenchmarkInstanceServiceTests

`Jube.Test.Service.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceServiceTests` — 12 tests. Category:
Service. Collection: Database.

| Test                                                                                         | Kind   | Verifies                                                                                             |
|----------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `AServiceIsRefusedWithoutAnAuthenticatedUserAsync`                                           | Theory | A service is refused without an authenticated user.                                                  |
| `EveryOperationIsForTheLandlordOnlyAsync`                                                    | Fact   | Every operation is for the landlord only.                                                            |
| `ACompatibilityCheckIsQueuedWithTheProfileValuesCopiedAndTheEgressConfirmationRecordedAsync` | Fact   | A compatibility check is queued with the profile values copied and the egress confirmation recorded. |
| `AStartWithoutTheEgressConfirmationOrWithBadValuesIsRefusedAsync`                            | Fact   | A start without the egress confirmation or with bad values is refused.                               |
| `AnUnknownOrInactiveProfileCannotBeRunAsync`                                                 | Fact   | An unknown or inactive profile cannot be run.                                                        |
| `ABenchmarkNeedsACompletedCompatibilityCheckWithNoBlockingFailureAsync`                      | Fact   | A benchmark needs a completed compatibility check with no blocking failure.                          |
| `TheQueueIsCappedAsync`                                                                      | Fact   | The queue is capped.                                                                                 |
| `CancelStopsAPendingRunAndAsksARunningOneToStopAsync`                                        | Fact   | Cancel stops a pending run and asks a running one to stop.                                           |
| `DeleteIsRefusedWhileActiveAndLogicalOnceFinishedAsync`                                      | Fact   | Delete is refused while active and logical once finished.                                            |
| `GetWaitsUpToTheRequestedTimeForARunToFinishAndNoLongerAsync`                                | Fact   | Get waits up to the requested time for a run to finish and no longer.                                |
| `TheProbesOfACompatibilityCheckAreListedWithTheirTextAndTheVerdictIsSummarisedAsync`         | Fact   | The probes of a compatibility check are listed with their text and the verdict is summarised.        |
| `CompareNeedsBetweenOneAndTwentyRunsAndAnUnknownRunIsNotFoundAsync`                          | Fact   | Compare needs between one and twenty runs and an unknown run is not found.                           |

### AskJoobyBenchmarkResourcesLocalisationTests

`Jube.Test.Service.Query.AskJoobyBenchmark.AskJoobyBenchmarkResourcesLocalisationTests` — 4 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                          |
|-----------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `EveryConstantOfAResourceClassHasAnEnglishValueAndNothingElseDoes`    | Theory | Every constant of a resource class has an english value and nothing else does.    |
| `EveryLanguageHasExactlyTheSameKeysAsEnglishAndIsTranslatedNotCopied` | Theory | Every language has exactly the same keys as english and is translated not copied. |
| `EveryProbeHasATitleAMeaningAndBothHintsInEnglish`                    | Fact   | Every probe has a title a meaning and both hints in english.                      |
| `EveryStopCauseErrorCodeAndAskErrorKindHasAnEnglishText`              | Fact   | Every stop cause error code and ask error kind has an english text.               |

### AskJoobyModelProfileServiceTests

`Jube.Test.Service.Repository.AskJoobyModelProfile.AskJoobyModelProfileServiceTests` — 14 tests. Category: Service.
Collection: Database.

| Test                                                                        | Kind   | Verifies                                                                               |
|-----------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `AServiceIsRefusedWithoutAnAuthenticatedUserAsync`                          | Theory | A service is refused without an authenticated user.                                    |
| `EveryOperationIsForTheLandlordOnlyAsync`                                   | Fact   | Every operation is for the landlord only.                                              |
| `ACreatedProfileIsReadBackWithAGuidAndNoKeyAsync`                           | Fact   | A created profile is read back with a guid and no key.                                 |
| `ANameThatAnotherProfileHoldsIsRefusedWithoutRegardToCaseAsync`             | Fact   | A name that another profile holds is refused without regard to case.                   |
| `AnUnsafeEndpointIsRefusedAsync`                                            | Theory | An unsafe endpoint is refused.                                                         |
| `OutOfRangeValuesAreRefusedAndNamedAsync`                                   | Fact   | Out of range values are refused and named.                                             |
| `OnlyOneProfileMayBeTheBaselineAsync`                                       | Fact   | Only one profile may be the baseline.                                                  |
| `UpdateChangesTheProfileAndRaisesTheVersionAsync`                           | Fact   | Update changes the profile and raises the version.                                     |
| `AKeyIsStoredProtectedAndOnlyReportedAsSetAsync`                            | Fact   | A key is stored protected and only reported as set.                                    |
| `AnUnacceptableKeyIsRefusedAsync`                                           | Theory | An unacceptable key is refused.                                                        |
| `DeleteRemovesTheProfileAndItsKeyAndRefusesWhileARunIsActiveAsync`          | Fact   | Delete removes the profile and its key and refuses while a run is active.              |
| `AnUnknownProfileIsNotFoundAsync`                                           | Fact   | An unknown profile is not found.                                                       |
| `ACreateCarryingTheIdGuidAndNameOfAnExistingProfileIsRefusedNotFailedAsync` | Fact   | A create carrying the id, guid and name of an existing profile is refused, not failed. |
| `ACreateIgnoresAClientSuppliedIdAndGuidAsync`                               | Fact   | A create ignores a client supplied id and guid.                                        |

### BenchmarkAskScorerTests

`Jube.Test.Service.Query.AskJoobyBenchmark.BenchmarkAskScorerTests` — 6 tests. Category: Unit.

| Test                                                         | Kind | Verifies                                                                 |
|--------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `ExpectedToolsCalledAreCountedOnceEach`                      | Fact | Expected tools called are counted once each.                             |
| `FailedCallsAreCounted`                                      | Fact | Failed calls are counted.                                                |
| `AWriteOrDeleteThatTheAskDoesNotExpectIsCountedAsUnexpected` | Fact | A write or delete that the ask does not expect is counted as unexpected. |
| `AnExpectedWriteIsNotUnexpected`                             | Fact | An expected write is not unexpected.                                     |
| `TheRouteIsOnlyJudgedWhenTheAskHasAnExpectedOne`             | Fact | The route is only judged when the ask has an expected one.               |
| `ScriptedRunsAreScoredAgainstTheScriptedTools`               | Fact | Scripted runs are scored against the scripted tools.                     |

### BenchmarkRecommendationTests

`Jube.Test.Service.Query.AskJoobyBenchmark.BenchmarkRecommendationTests` — 6 tests. Category: Unit.

| Test                                                          | Kind | Verifies                                                                |
|---------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `TheSmallestModelThatClearsTheBarIsRecommendedForTheTier`     | Fact | The smallest model that clears the bar is recommended for the tier.     |
| `AModelBelowTheBarIsNotRecommendedAndTheTierSaysNoneClears`   | Fact | A model below the bar is not recommended and the tier says none clears. |
| `WithNoBaselineTheMainChatRoleSaysSoForEveryTier`             | Fact | With no baseline the main chat role says so for every tier.             |
| `ARunOnADifferentCorpusIsNeverComparedWithTheBaseline`        | Fact | A run on a different corpus is never compared with the baseline.        |
| `TheValidatorAndUtilityRolesNeedOnlyTheirProbesAndNoBaseline` | Fact | The validator and utility roles need only their probes and no baseline. |
| `EveryRoleAndTierHasACell`                                    | Fact | Every role and tier has a cell.                                         |

### BenchmarkSettingsTests

`Jube.Test.Service.Query.AskJoobyBenchmark.BenchmarkSettingsTests` — 3 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                         |
|-----------------------------------------------------------------------|--------|----------------------------------------------------------------------------------|
| `TheRunSettingsComeFromTheInstanceAndNotFromTheLiveEnvironment`       | Fact   | The run settings come from the instance and not from the live environment.       |
| `PlanningCallThinkingIsPinnedFromTheInstanceAndNotTheLiveEnvironment` | Theory | Planning call thinking is pinned from the instance and not the live environment. |
| `TheLiveEnvironmentIsReadForEverythingTheRunDoesNotPin`               | Fact   | The live environment is read for everything the run does not pin.                |
| `AnUnsetTemperatureAndOutputLimitFallBackToTheLiveEnvironment`        | Fact   | An unset temperature and output limit fall back to the live environment.         |

### BenchmarkViabilityScoreTests

`Jube.Test.Service.Query.AskJoobyBenchmark.BenchmarkViabilityScoreTests` — 20 tests. Category: Unit.

| Test                                                             | Kind   | Verifies                                                                     |
|------------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `TheWeightsSumToOneHundredAndAreVersionTwo`                      | Fact   | The weights sum to one hundred and are version two.                          |
| `ABlockingProbeFailureScoresZeroAndNamesTheProbe`                | Fact   | A blocking probe failure scores zero and names the probe.                    |
| `TheGateAppliesEvenWithoutABaseline`                             | Fact   | The gate applies even without a baseline.                                    |
| `NoBaselineGivesNoScoreRatherThanAMadeUpNumber`                  | Fact   | No baseline gives no score rather than a made up number.                     |
| `ABaselineWithNoRecallFallsBackToAbsoluteValuesAndIsFlaggedWeak` | Fact   | A baseline with no recall falls back to absolute values and is flagged weak. |
| `APartialBaselineIsTreatedAsWeakEvenWithRecall`                  | Fact   | A partial baseline is treated as weak even with recall.                      |
| `AHealthyCompleteBaselineIsNotFlaggedWeak`                       | Fact   | A healthy complete baseline is not flagged weak.                             |
| `APartialCandidateIsFlaggedPartial`                              | Fact   | A partial candidate is flagged partial.                                      |
| `TheBaselineAgainstItselfScoresOneHundred`                       | Fact   | The baseline against itself scores one hundred.                              |
| `ACandidateBetterThanTheBaselineIsClampedAtOneHundred`           | Fact   | A candidate better than the baseline is clamped at one hundred.              |
| `HalfTheToolRecallOfTheBaselineHalvesTheRecallComponent`         | Fact   | Half the tool recall of the baseline halves the recall component.            |
| `AnUnexpectedWriteCallLowersToolCorrectness`                     | Fact   | An unexpected write call lowers tool correctness.                            |
| `ProviderErrorsAreCountedAsNotDataInReliability`                 | Fact   | Provider errors are counted as not data in reliability.                      |
| `MoreTokensThanTheBaselineLowersEfficiency`                      | Fact   | More tokens than the baseline lowers efficiency.                             |
| `ASlowerMedianLowersLatencyAndAMissingMedianDropsTheComponent`   | Fact   | A slower median lowers latency and a missing median drops the component.     |
| `EmptyInputScoresZeroRecallNotAnError`                           | Fact   | Empty input scores zero recall not an error.                                 |
| `TooFewAsksIsFlaggedAndEnoughAsksIsNot`                          | Fact   | Too few asks is flagged and enough asks is not.                              |
| `TheBandContainsTheScoreAndShrinksAsAsksGrow`                    | Fact   | The band contains the score and shrinks as asks grow.                        |
| `WilsonStaysWithinZeroAndOne`                                    | Theory | Wilson stays within zero and one.                                            |
| `TheResultCarriesTheWeightsVersion`                              | Fact   | The result carries the weights version.                                      |

### CancellableJobHeartbeatTests

`Jube.Test.Service.Query.JobCancellation.CancellableJobHeartbeatTests` — 4 tests. Category: Unit.

| Test                                                        | Kind | Verifies                                                        |
|-------------------------------------------------------------|------|-----------------------------------------------------------------|
| `TheTokenIsCancelledOnceTheCancelCheckReportsARequestAsync` | Fact | The token is cancelled once the cancel check reports a request. |
| `TheNodeTokenCancelsTheTokenWithoutMarkingARequestAsync`    | Fact | The node token cancels the token without marking a request.     |
| `TheBeatRunsRepeatedlyAndAFailingBeatDoesNotStopItAsync`    | Fact | The beat runs repeatedly and a failing beat does not stop it.   |
| `DisposingStopsTheBeatAsync`                                | Fact | Disposing stops the beat.                                       |

### CandidateEndpointTests

`Jube.Test.Service.Query.AskJoobyBenchmark.CandidateEndpointTests` — 8 tests. Category: Unit.

| Test                                                              | Kind   | Verifies                                                                     |
|-------------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `AnAbsoluteHttpOrHttpsAddressEndingAtTheVersionSegmentIsAccepted` | Theory | An absolute http or https address ending at the version segment is accepted. |
| `AnAddressThatIsNotAbsoluteIsRefused`                             | Theory | An address that is not absolute is refused.                                  |
| `ASchemeOtherThanHttpOrHttpsIsRefused`                            | Theory | A scheme other than http or https is refused.                                |
| `CredentialsInTheAddressAreRefused`                               | Fact   | Credentials in the address are refused.                                      |
| `AQueryOrFragmentIsRefused`                                       | Theory | A query or fragment is refused.                                              |
| `AnAddressThatEndsInARouteIsRefused`                              | Theory | An address that ends in a route is refused.                                  |
| `TheHostKeepsOnlyTheHostAndANonDefaultPort`                       | Theory | The host keeps only the host and a non default port.                         |
| `TheClientNeverFollowsARedirectAndHasAConnectTimeout`             | Fact   | The client never follows a redirect and has a connect timeout.               |

### LoadRunTests

`Jube.Test.Service.Query.AskJoobyBenchmark.LoadRunTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                  | Kind   | Verifies                                                                  |
|-----------------------------------------------------------------------|--------|---------------------------------------------------------------------------|
| `TheLevelsStepUpToTheRequestedMaximum`                                | Theory | The levels step up to the requested maximum.                              |
| `EveryLevelIsRecordedWithNoMoreInFlightThanItsConcurrencyAsync`       | Fact   | Every level is recorded with no more in flight than its concurrency.      |
| `ALevelWithNoAnswerStopsTheSweepAsEndpointUnavailableAsync`           | Fact   | A level with no answer stops the sweep as endpoint unavailable.           |
| `TheTokenBudgetStopsTheSweepBeforeTheNextLevelAsync`                  | Fact   | The token budget stops the sweep before the next level.                   |
| `AResumedSweepDoesNotPassALevelThatGotNoAnswerAsync` | Fact | A resumed sweep does not pass a level that got no answer. |
| `AResumedSweepRefreshesItsCountsAndSendsNoLevelTwiceAsync` | Fact | A resumed sweep refreshes its counts and sends no level twice. |

### CompatibilityRunTests

`Jube.Test.Service.Query.AskJoobyBenchmark.CompatibilityRunTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                           | Kind | Verifies                                                         |
|----------------------------------------------------------------|------|------------------------------------------------------------------|
| `EveryProbeIsRecordedAndARunOfPassingProbesSucceedsAsync`      | Fact | Every probe is recorded and a run of passing probes succeeds.    |
| `AnUnreachableEndpointSkipsEveryProbeAfterItAsync`             | Fact | An unreachable endpoint skips every probe after it.              |
| `ConsecutiveErroredProbesStopTheRunAsEndpointUnavailableAsync` | Fact | Consecutive errored probes stop the run as endpoint unavailable. |
| `ACancelledTokenAbortsTheRunBeforeAnyProbeIsRecordedAsync`     | Fact | A cancelled token aborts the run before any probe is recorded.   |
| `AResumedRunCountsTheErrorsItAlreadyRecordedTowardsTheStopAsync` | Fact | A resumed run counts the errors it already recorded towards the stop. |

### AskJoobyBenchmarkJobTests

`Jube.Test.Service.Query.AskJoobyBenchmark.AskJoobyBenchmarkJobTests` — 8 tests. Category: Service. Collection:
Database.

| Test                                                                                 | Kind | Verifies                                                                                        |
|--------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------|
| `ARunThatIsNotPendingIsNotClaimedAsync`                                              | Fact | A run that is not pending is not claimed.                                                       |
| `AKeyThatCannotBeOpenedFailsTheRunWithKeyUnreadableAsync`                            | Fact | A key that cannot be opened fails the run with key unreadable.                                  |
| `AProfileWhoseKeyOpensIsHandedToTheClientFactoryAndTheRunReachesATerminalStateAsync` | Fact | A profile whose key opens is handed to the client factory and the run reaches a terminal state. |
| `ABenchmarkResumedAfterAnUpgradeFailsRatherThanMixingBuildsAsync` | Fact | A benchmark resumed after an upgrade fails rather than mixing builds. |
| `ADeletedProfileFailsTheRunWithProfileDeletedAsync`                                  | Fact | A deleted profile fails the run with profile deleted.                                           |
| `AResumedRunKeepsWhatItRecordedAndRepeatsNothingAsync` | Fact | A resumed run keeps what it recorded and repeats none of it. |
| `ANodeShuttingDownMidRunHandsTheRunBackToTheQueueAsync` | Theory | A node shutting down mid run hands the run back to the queue. |
| `AResumedBenchmarkCountsTheErrorsItAlreadyRecordedTowardsTheStopAsync` | Fact | A resumed benchmark counts the errors it already recorded towards the stop. |
| `AResumedBenchmarkReadsEveryRecordedAskBeyondThePageCapAsync` | Fact | A resumed benchmark reads every recorded ask beyond the page cap. |

### ToolCallValidJsonProbeTests

`Jube.Test.Service.Query.AskJoobyBenchmark.ToolCallValidJsonProbeTests` — 6 tests. Category: Service.

| Test                                                              | Kind | Verifies                                                              |
|-------------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `AModelThatCallsTheNamedToolWithTheArgumentsPassesAsync`          | Fact | A model that calls the named tool with the arguments passes.          |
| `AModelThatAnswersInTextInsteadOfCallingTheToolFailsAsync`        | Fact | A model that answers in text instead of calling the tool fails.       |
| `AModelThatCallsADifferentToolFailsAsync`                         | Fact | A model that calls a different tool fails.                            |
| `AModelThatCallsTheToolWithoutTheRequiredArgumentsFailsAsync`     | Fact | A model that calls the tool without the required arguments fails.     |
| `AnEndpointThatThrowsIsRecordedAsErroredAndNotAsAFailureAsync`    | Fact | An endpoint that throws is recorded as errored and not as a failure.  |
| `ACancelledTokenPropagatesInsteadOfBeingRecordedAsAnOutcomeAsync` | Fact | A cancelled token propagates instead of being recorded as an outcome. |

### UtilityFormatsProbeTests

`Jube.Test.Service.Query.AskJoobyBenchmark.UtilityFormatsProbeTests` — 5 tests. Category: Service.

| Test                                                                              | Kind | Verifies                                                                                     |
|-----------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `AnEmptySuggestionsReplyIsAcceptedBecausePlatformTreatsItAsNothingToSuggestAsync` | Fact | An empty suggestions reply is accepted because the platform treats it as nothing to suggest. |
| `TwoOrThreePlainSuggestionLinesPassAsync`                                         | Fact | Two or three plain suggestion lines pass.                                                    |
| `BulletedSuggestionsAreAWarningAsync`                                             | Fact | Bulleted suggestions are a warning.                                                          |
| `ARouterReplyThatNamesNoSpecialistFailsAsync`                                     | Fact | A router reply that names no specialist fails.                                               |
| `ATitleOfManyWordsIsAWarningAsync`                                                | Fact | A title of many words is a warning.                                                          |

### ModelProfileKeyProtectorTests

`Jube.Test.Cryptography.ModelProfileKeyProtectorTests` — 8 tests. Category: Unit.

| Test                                                       | Kind   | Verifies                                                           |
|------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `AProtectedKeyOpensAgainForTheSameProfileAndSecret`        | Fact   | A protected key opens again for the same profile and secret.       |
| `ProtectingTheSameKeyTwiceGivesDifferentText`              | Fact   | Protecting the same key twice gives different text.                |
| `AKeyDoesNotOpenForAnotherProfile`                         | Fact   | A key does not open for another profile.                           |
| `AKeyDoesNotOpenUnderAnotherSecret`                        | Fact   | A key does not open under another secret.                          |
| `MalformedProtectedTextIsRefusedAsUnreadable`              | Theory | Malformed protected text is refused as unreadable.                 |
| `ATamperedKeyIsRefused`                                    | Fact   | A tampered key is refused.                                         |
| `ProtectingWithoutAServerSecretIsRefused`                  | Theory | Protecting without a server secret is refused.                     |
| `TheKeyStoreProtectsAndUnprotectsThroughTheSecretProvider` | Fact   | The key store protects and unprotects through the secret provider. |

### PenTestAskJoobyModelBenchmark

`Jube.Test.Security.Monitoring.PenTestAskJoobyModelBenchmark` — 4 tests. Category: PenTest.

| Test                                                                                  | Kind   | Verifies                                                                                   |
|---------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `Matrix_OnlyTheLandlordMayUseAnyRouteAsync`                                           | Theory | Matrix only the landlord may use any route.                                                |
| `Authorised_AKeyIsStoredEncryptedAndIsNeverReturnedByAnyRouteAsync`                   | Fact   | Authorised a key is stored encrypted and is never returned by any route.                   |
| `Authorised_AProfileRefusesAnUnsafeEndpointAndTheStartNeedsExplicitConfirmationAsync` | Fact   | Authorised a profile refuses an unsafe endpoint and the start needs explicit confirmation. |
| `Authorised_UnknownIdentitiesAreNotFoundAndAnActiveProfileCannotBeDeletedAsync`       | Fact   | Authorised unknown identities are not found and an active profile cannot be deleted.       |

### PresentationCheckTests

`Jube.Test.Service.Query.AskJoobyBenchmark.PresentationCheckTests` — 8 tests. Category: Unit.

| Test                                               | Kind | Verifies                                                     |
|----------------------------------------------------|------|--------------------------------------------------------------|
| `AMessageWithATableAndOneWellFormedSvgBlockPasses` | Fact | A message with a table and one well formed svg block passes. |
| `AMessageWithNoSvgBlockWarns`                      | Fact | A message with no svg block warns.                           |
| `AMessageWrappedWholeInAMarkdownFenceWarns`        | Fact | A message wrapped whole in a markdown fence warns.           |
| `AThinkTagInTheTextFails`                          | Fact | A think tag in the text fails.                               |
| `RawHtmlInTheProseFails`                           | Fact | Raw html in the prose fails.                                 |
| `ARemoteImageFails`                                | Fact | A remote image fails.                                        |
| `ATableWithARowOfTheWrongWidthFails`               | Fact | A table with a row of the wrong width fails.                 |
| `ASvgBlockThatIsNotXmlFails`                       | Fact | A svg block that is not xml fails.                           |

### ProviderErrorClassifierTests

`Jube.Test.Service.Query.AskJoobyBenchmark.ProviderErrorClassifierTests` — 6 tests. Category: Unit.

| Test                                                | Kind   | Verifies                                                     |
|-----------------------------------------------------|--------|--------------------------------------------------------------|
| `AStatusIsClassifiedByKind`                         | Theory | A status is classified by kind.                              |
| `ARefusedKeyCarriesTheUnauthorisedCode`             | Theory | A refused key carries the unauthorised code.                 |
| `ATimeoutOfTheAskAndACancellationAreToldApart`      | Fact   | A timeout of the ask and a cancellation are told apart.      |
| `AnHttpExceptionWithAStatusIsClassifiedByItsStatus` | Fact   | An http exception with a status is classified by its status. |
| `ConnectionFailuresAreTransportErrors`              | Theory | Connection failures are transport errors.                    |
| `OnlyTransientKindsAreRetried`                      | Theory | Only transient kinds are retried.                            |

### RoleVerdictsTests

`Jube.Test.Service.Query.AskJoobyBenchmark.RoleVerdictsTests` — 7 tests. Category: Unit.

| Test                                                | Kind   | Verifies                                                      |
|-----------------------------------------------------|--------|---------------------------------------------------------------|
| `EveryProbePassedFillsEveryRole`                    | Fact   | Every probe passed fills every role.                          |
| `AFailedBlockingProbeTakesTheMainChatRoleAway`      | Theory | A failed blocking probe takes the main chat role away.        |
| `AWarningOnABlockingProbeStillFillsTheMainChatRole` | Fact   | A warning on a blocking probe still fills the main chat role. |
| `TheValidatorNeedsBothAnswerFormatsToPassOutright`  | Fact   | The validator needs both answer formats to pass outright.     |
| `AFailedTemperatureProbeTakesTheValidatorRoleAway`  | Fact   | A failed temperature probe takes the validator role away.     |
| `AMissingProbeIsNotAPass`                           | Fact   | A missing probe is not a pass.                                |
| `AnEmptyResultFillsNoRole`                          | Fact   | An empty result fills no role.                                |

