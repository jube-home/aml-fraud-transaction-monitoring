---
layout: default
title: Real-Time Engine
nav_order: 10
parent: Testing
grand_parent: Developers
---

# Real-Time Engine

Tests of the real-time model invocation engine: payload extraction, abstraction rules, TTL counters, activation and the
supporting engine plumbing.

## General

### ContainerResourceLimitReaderTests

`Jube.Test.Engine.ContainerResourceLimitReaderTests` — 1 test. Category: Unit.

| Test                                            | Kind | Verifies                                              |
|-------------------------------------------------|------|-------------------------------------------------------|
| `ReadNeverThrowsAndLeavesUnavailableFieldsNull` | Fact | Read never throws and leaves unavailable fields null. |

## Case risk

### DotNetRuntimeMetricSamplerTests

`Jube.Test.Engine.BackgroundTasks.DotNetRuntimeMetricSamplerTests` — 1 test. Category: Unit.

| Test                                               | Kind | Verifies                                                                                            |
|----------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `BusyWorkerThreadsAreTheMaximumLessThoseAvailable` | Fact | The sampled count of busy worker threads is the maximum less those available and is never negative. |

### ApplicationLogEntryStarterTests

`Jube.Test.Engine.BackgroundTasks.ApplicationLogEntryStarterTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                              | Kind   | Verifies                                                                                                 |
|-------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------|
| `EntriesLongerThanTheirColumnsAreCutToFitAndStillWrittenAsync`    | Fact   | An entry longer than its columns is cut to the column limits and still written.                          |
| `FitCutsToTheLimitWithoutSplittingACharacter`                     | Theory | A value is cut to the limit without splitting a character, and a shorter or null value is left as it is. |
| `EntriesCapturedAfterTheLastFlushAreFlushedWhenTheHostStopsAsync` | Fact   | Log entries captured after the last flush are written by a final flush when the host stops.              |

### ManageCountersStarterTests

`Jube.Test.Engine.BackgroundTasks.ManageCountersStarterTests` — 3 tests. Category: Unit.

| Test                                                              | Kind | Verifies                                                                                    |
|-------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `ClearFrequencyCountersDrainsTheJournalWhenThereIsNoWindow`       | Fact | With a zero window the response elevation journal is emptied and its count returns to zero. |
| `ClearFrequencyCountersRemovesOnlyTheEntriesOlderThanTheWindow`   | Fact | Journal entries older than the window are removed and entries inside it are kept.           |
| `ClearFrequencyCountersLeavesTheResponseElevationLimitQueueAlone` | Fact | Draining the journal does not change the queue the response elevation limit counts.         |

### CaseSearchTextTests

`Jube.Test.CaseRisk.CaseSearchTextTests` — 12 tests.
Category: Unit.

| Test                                                                            | Kind   | Verifies                                                                                                                                     |
|---------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------|
| `PlainTextStaysAFreeTextSearchOfTheCaseKeyValue`                                | Fact   | Plain text stays a free text search of the case key value.                                                                                   |
| `AColonMakesAContainsTermAndAnEqualsSignMakesAnExactOne`                        | Fact   | A colon makes a contains term and an equals sign makes an exact one.                                                                         |
| `ATermAndFreeTextCanBeMixedInAnyOrder`                                          | Fact   | A term and free text can be mixed in any order.                                                                                              |
| `AQuotedValueKeepsItsSpacesAndTheQuotesAreDropped`                              | Fact   | A quoted value keeps its spaces and the quotes are dropped.                                                                                  |
| `ATermWithoutAFieldOrAValueIsOnlyText`                                          | Theory | A term without a field or a value is only text.                                                                                              |
| `OnlyTheFirstTermsCountAndTheRestFallBackToText`                                | Fact   | Only the first terms count and the rest fall back to text.                                                                                   |
| `WildcardsInAValueAreEscapedAndAValueIsCappedInLength`                          | Fact   | Wildcards in a value are escaped and a value is capped in length.                                                                            |
| `TheConditionNeverCarriesTheFieldOrTheValueAsSqlText`                           | Fact   | The condition never carries the field or the value as SQL text.                                                                              |
| `AnExactTermOnANumberOrABooleanAlsoMatchesTheNumberOrBooleanStoredInThePayload` | Fact   | An exact term on a number or a boolean also matches the number or boolean stored in the payload.                                             |
| `AFieldNameTakesTheCapitalsOfTheWorkflowFieldAndAnUnknownOneIsLeftAsTyped`      | Fact   | A field name takes the capitals of the workflow field and an unknown one is left as typed.                                                   |
| `AWordOfAnUnknownFieldIsAlsoMatchedWholeAgainstTheCaseKeyValue`                 | Theory | A word whose field is not a known field, such as an IPv6 address, a MAC address or ID:123, is also matched whole against the case key value. |
| `AKnownFieldTermIsNotAlsoMatchedAsLiteralText`                                  | Fact   | A term whose field is a known field is not also matched as literal text.                                                                     |

### CaseRiskCalculatorTests

`Jube.Test.CaseRisk.CaseRiskCalculatorTests` — 22 tests.
Category: Unit.

| Test                                                                                  | Kind   | Verifies                                                                                         |
|---------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------|
| `TheWorkedExampleOfSpecSection4511ReproducesLikelihoodImpactAndPriority`              | Fact   | The worked example of spec section 4511 reproduces likelihood impact and priority.               |
| `ContributionsSumExactlyToTheLogOddsDistanceFromTheBaseRate`                          | Fact   | Contributions sum exactly to the log odds distance from the base rate.                           |
| `NegativeEvidenceLowersTheLikelihoodBelowTheBaseRate`                                 | Fact   | Negative evidence lowers the likelihood below the base rate.                                     |
| `TheStrongestEvidenceInAGroupCountsInFullByMagnitudeEvenWhenItIsNegative`             | Fact   | The strongest evidence in a group counts in full by magnitude even when it is negative.          |
| `IndependentEvidenceAddsWhileSharedEvidenceIsDiscounted`                              | Fact   | Independent evidence adds while shared evidence is discounted.                                   |
| `EvidenceBehindFewClosedCasesIsShrunkTowardsTheBaseRate`                              | Fact   | Evidence behind few closed cases is shrunk towards the base rate.                                |
| `EvidenceWithNoClosedCasesBehindItIsIgnored`                                          | Fact   | Evidence with no closed cases behind it is ignored.                                              |
| `ARatingWhoseCasesWereConfirmedMoreOftenRaisesTheLikelihoodAndAnAbsentOneDoesNothing` | Fact   | Entity rating evidence raises the likelihood and its absence does nothing.                       |
| `ARatingWithNoClosedCasesBehindTheTierIsIgnored`                                      | Fact   | A rating tier with no closed cases behind it is ignored.                                         |
| `TheRatingOverlapsTheKeyHistorySoOnlyTheStrongerCountsInFull`                         | Fact   | Rating and key history share a group, so only the stronger counts in full.                       |
| `OldEvidenceDecaysByItsHalfLife`                                                      | Fact   | Old evidence decays by its half life.                                                            |
| `TheBaseRateIsShrunkTowardsThePriorUntilEnoughCasesHaveClosed`                        | Fact   | The base rate is shrunk towards the prior until enough cases have closed.                        |
| `TheBandsFollowTheDocumentedThresholds`                                               | Theory | The bands follow the documented thresholds.                                                      |
| `TheProbabilityNeverReachesCertaintyEitherWay`                                        | Fact   | The probability never reaches certainty either way.                                              |
| `ImpactIsTheLargerOfTypologyAndMoneyPlusAtMostOneUpliftEachCappedAtSevere`            | Theory | Impact is the larger of typology and money plus at most one uplift each capped at severe.        |
| `ImpactNeverDependsOnTheLikelihood`                                                   | Fact   | Impact never depends on the likelihood.                                                          |
| `PriorityScalesExpectedHarmLogarithmicallyToZeroToOneHundred`                         | Theory | Priority scales expected harm logarithmically to zero to one hundred.                            |
| `LaneOneBeatsEverythingAndKeepsTheHoldDeadline`                                       | Fact   | Lane one beats everything and keeps the hold deadline.                                           |
| `AMandatoryReasonPlacesTheCaseInLaneTwo`                                              | Fact   | A mandatory reason places the case in lane two.                                                  |
| `ADiaryMovesTheCaseIntoLaneThreeWithinTheThresholdAndAnOverdueOneNeverDropsBack`      | Theory | A diary moves the case into lane three within the threshold and an overdue one never drops back. |
| `NoDeadlineMeansTheStandardLaneWithNoDate`                                            | Fact   | No deadline means the standard lane with no date.                                                |
| `ALaneNeverChangesTheLikelihoodOrTheImpact`                                           | Fact   | A lane never changes the likelihood or the impact.                                               |

### CaseSimilarityCalculatorTests

`Jube.Test.CaseRisk.CaseSimilarityCalculatorTests` — 10 tests.
Category: Unit.

| Test                                                                   | Kind   | Verifies                                                                              |
|------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------|
| `TheWorkedExampleScoresEachKindAndTheWhole`                            | Fact   | The worked example scores each kind and the whole.                                    |
| `ARuleOnHalfOfAllCasesAloneNeverMakesTwoCasesSimilar`                  | Fact   | A rule on half of all cases alone never makes two cases similar.                      |
| `AValueOnlyOneCaseCarriesWeighsNothingAndDoesNotDiluteTheScore`        | Fact   | A value only one case carries weighs nothing and does not dilute the score.           |
| `AKindOnlyOneCaseHasIsLeftOutOfTheMean`                                | Fact   | A kind only one case has is left out of the mean.                                     |
| `CasesWithNothingInCommonScoreZero`                                    | Fact   | Cases with nothing in common score zero.                                              |
| `AmountsFallIntoHalfDecadeBands`                                       | Theory | Amounts fall into half decade bands.                                                  |
| `NegativeAmountsBandBySizeWithTheirSign`                               | Fact   | Negative amounts band by size with their sign.                                        |
| `AScoreBetweenZeroAndOneFallsIntoAQuarterAndAnythingElseIntoASizeBand` | Theory | A score between zero and one falls into a quarter and anything else into a size band. |
| `AMeasureBecomesItsSumMeanAndMaximumBands`                             | Fact   | A measure becomes its sum mean and maximum bands.                                     |
| `AFieldWithMoreDistinctValuesThanTheCapContributesNothing`             | Fact   | A field with more distinct values than the cap contributes nothing.                   |

### CaseSimilarityEvaluationTests

`Jube.Test.CaseRisk.CaseSimilarityEvaluationTests` — 3 tests.
Category: Unit.

A leave-one-out harness: each closed case is predicted from the confirmed share of the similar cases closed before it
was created, and the area under the curve is compared with a baseline that only asks whether two cases share a rule.
The world is synthetic and seeded, so the numbers show that the method separates outcomes, not how it performs on a
tenant's own cases.

| Test                                                                                       | Kind | Verifies                                                                                                  |
|--------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------|
| `OnAWorldWithOneConfirmedTypologyTheVectorSeparatesOutcomesBetterThanSharingTheCommonRule` | Fact | On a world with one confirmed typology the vector separates outcomes better than sharing the common rule. |
| `OnlyCasesClosedBeforeTheTargetWasCreatedMayPredictIt`                                     | Fact | Only cases closed before the target was created may predict it.                                           |
| `TheAreaUnderTheCurveIsOneForAPerfectRankingAndAHalfForTies`                               | Fact | The area under the curve is one for a perfect ranking and a half for ties.                                |

### CaseValueReaderTests

`Jube.Test.CaseRisk.CaseValueReaderTests` — 2 tests.
Category: Unit.

| Test                                                         | Kind   | Verifies                                                                 |
|--------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `AValueIsFoundWhateverTheCaseAndWhetherANumberOrNumericText` | Theory | A value is found whatever the case and whether a number or numeric text. |
| `NothingUsableGivesNoValueAndNeverThrows`                    | Theory | Nothing usable gives no value and never throws.                          |

### CaseEscalationSweepTests

`Jube.Test.CaseEscalation.CaseEscalationSweepTests` — 10 tests.
Category: Service. Collection: Database.

| Test                                                                                  | Kind | Verifies                                                                                          |
|---------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `ACaseThatHasStayedInAStatusLongEnoughMovesOnAndTheRecordShowsWhyAsync`               | Fact | A case that has stayed in a status long enough moves on and the record shows why.                 |
| `OnlyOpenCasesInTheRuleStatusAreEverMovedAsync`                                       | Fact | Only open cases in the rule status are ever moved.                                                |
| `ReleasingTheLockIsOptionalAndOtherwiseTheAnalystKeepsTheCaseAsync`                   | Fact | Releasing the lock is optional and otherwise the analyst keeps the case.                          |
| `ACaseOlderThanTheWorkflowResolutionTargetMovesAndNoTargetMeansNoRuleAsync`           | Fact | A case older than the workflow resolution target moves and no target means no rule.               |
| `TheLanePriorityAndDeadlineTriggersReadOnlyTheLatestAssessmentAsync`                  | Fact | The lane priority and deadline triggers read only the latest assessment.                          |
| `ARuleWhoseTargetIsNotAStrongerPriorityOrNotInTheWorkflowIsSkippedAndNeverLoopsAsync` | Fact | A rule whose target is not a stronger priority or not in the workflow is skipped and never loops. |
| `TwoRulesPointingBackAtEachOtherMoveACaseOnceAndThenLeaveItAloneAsync`                | Fact | Two rules pointing back at each other move a case once and then leave it alone.                   |
| `ChainedRulesCarryACaseOnStepByStepAsync`                                             | Fact | Chained rules carry a case on step by step.                                                       |
| `AMoveIsAtomicAgainstTheCaseHavingAlreadyLeftTheStatusAsync`                          | Fact | A move is atomic against the case having already left the status.                                 |
| `TheAfterMoveCallbackRunsOncePerMovedCaseAndItsFailureNeverUndoesTheMoveAsync`        | Fact | The after move callback runs once per moved case and its failure never undoes the move.           |

### CaseStatusNotifierTests

`Jube.Test.CaseEscalation.CaseStatusNotifierTests` — 1 test.
Category: Unit.

| Test                                                                             | Kind | Verifies                                                                                          |
|----------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `ThePostBodyCarriesTheCaseItsPayloadAsContextAndTheStatusNameButNeverTheRawJson` | Fact | The post body carries the case its payload as context and the status name but never the raw json. |

### CaseTakeOverServiceTests

`Jube.Test.CaseSupervision.CaseTakeOverServiceTests` — 6 tests.
Category: Service. Collection: Database. Run as the restricted application role.

| Test                                                                                            | Kind | Verifies                                                                                                                                                                                                                        |
|-------------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TakingOverAHeldCaseAssignsItToTheCallerInOneStepAndRecordsTheJournalAndNotifiesTheHolderAsync` | Fact | A take over passes the case from the holder to the caller, writes one Case taken over event with the previous holder and the trimmed reason and no Lock broken event, notifies the holder once, and counts in the Taken column. |
| `TwoSimultaneousTakeOversHaveExactlyOneWinnerAndTheLoserGetsAConflictAsync`                     | Fact | Two take overs started together leave exactly one winner and one conflict, one event, one notification and a holder equal to the winner.                                                                                        |
| `AClosedCaseACaseNobodyHoldsYourOwnCaseOrAMissingReasonAreRefusedAndChangeNothingAsync`         | Fact | A closed case, a free case, the caller's own case, a missing, blank or oversize reason, a bad case id and an unknown case are all refused without any change, event or notification.                                            |
| `WithoutPermission18TheCallerIsRefusedWithAPlainMessageNamingThePermissionAsync`                | Fact | A caller without permission 18 is refused with a message naming Read Write Case Workflow and the case is unchanged.                                                                                                             |
| `ASupervisorOfAnotherTenantCannotTakeOverTheCaseAsync`                                          | Fact | A user of another tenant, with or without permission 18, finds no such case and nothing changes.                                                                                                                                |
| `ProcessTasksClaimedByThePreviousHolderStayTheirsAfterATakeOverAsync`                           | Fact | A process task claim of the previous holder is still theirs after the case is taken over.                                                                                                                                       |

### CaseSupervisionServiceTests

`Jube.Test.CaseSupervision.CaseSupervisionServiceTests` — 18 tests.
Category: Service. Collection: Database.

| Test                                                                                          | Kind    | Verifies                                                                                                     |
|-----------------------------------------------------------------------------------------------|---------|--------------------------------------------------------------------------------------------------------------|
| `TheWorkloadShowsEachAnalystsHoldsTakesPeeksAndClosuresAndTheCasesNobodyHoldsAsync`           | Fact    | The workload shows each analysts holds takes peeks and closures and the cases nobody holds.                  |
| `AnAnalystWhoseRoleLacksTheCasePermissionIsNeverListedOrAssignedAsync`                        | Fact    | An analyst whose role lacks the case permission is never listed or assigned.                                 |
| `OnlyAnalystsWhoCanSeeTheWorkflowAndHoldTheCasePermissionAreListedAsync`                      | Fact    | Only analysts who can see the workflow and hold the case permission are listed.                              |
| `SupervisionNeedsThePermissionAndAWorkflowTheCallersRoleIsGrantedAsync`                       | Fact    | Supervision needs the permission and a workflow the callers role is granted.                                 |
| `StuckLocksAreOpenCasesLockedAndIdleLongEnoughLongestFirstWithTheirRiskAsync`                 | Fact    | Stuck locks are open cases locked and idle long enough longest first with their risk.                        |
| `BreakingALockReleasesItAndRecordsWhoAndWhyAndOnlyForAnOpenLockedCaseAsync`                   | Fact    | Breaking a lock releases it and records who and why and only for an open locked case.                        |
| `ReassigningLocksTheCaseToAnAnalystWhoCanSeeItAndRecordsTheHandoverAsync`                     | Fact    | Reassigning locks the case to an analyst who can see it and records the handover.                            |
| `ACaseCannotBeHandedToSomeoneWhoCouldNotSeeItOrWhenItIsNotOpenAsync`                          | Fact    | A case cannot be handed to someone who could not see it or when it is not open.                              |
| `AWorkloadPeriodThatIsBackwardsOrLongerThanAYearIsRefusedAsync`                               | Fact    | A workload period that is backwards or longer than a year is refused and exactly 366 days is accepted.       |
| `ASupervisorWhoseRoleLacksTheStatusOfACaseCannotBreakOrReassignItsLockAsync`                  | Fact    | A supervisor whose role lacks the status of a case cannot break or reassign its lock and nothing is written. |
| `PlacingALegalHoldRecordsTheReasonTheUserAndTheDateAndLiftingItKeepsWhoLiftedItAsync`         | Fact    | Placing a legal hold records the reason, user and date, and lifting it keeps who lifted it.                  |
| `ALegalHoldNeedsAReasonAndALimitedOneAsync`                                                   | Fact    | A legal hold needs a reason of at most 500 characters and a valid case.                                      |
| `ALegalHoldCanBePlacedOnAClosedCaseAsync`                                                     | Fact    | A legal hold can be placed on a closed case.                                                                 |
| `ALegalHoldIsRefusedWithoutTheSupervisionPermissionAndForACaseTheUserCannotSeeAsync`          | Fact    | A legal hold is refused without the supervision permission and for a case the user cannot see.               |
| `PlacingAndLiftingAHoldWritesTimelineEventsAndTheStateCanBeReadAsync`                         | Service | Placing and lifting a legal hold writes the two timeline events and the hold state can be read.              |
| `AHoldOnACaseWithAFiledReportIsLiftedOnlyBySomeoneWhoMayApproveFilingsWhateverItsReasonAsync` | Fact    | A hold on a case with a filed report is lifted only by someone who may approve filings, whatever its reason. |
| `AWindowEndingWithinThirtyDaysOfTheFirstRepresentableDateIsARefusalNotAServerErrorAsync`      | Fact    | A window ending within thirty days of the first representable date is a refusal not a server error.          |
| `APreCancelledTokenStopsStuckLocksWithOperationCancelledAsync`                                | Fact    | A pre cancelled token stops the StuckLocks read with operation cancelled.                                    |

### CaseDiaryLaneTests

`Jube.Test.CaseRisk.CaseDiaryLaneTests` — 4 tests.
Category: Unit.

| Test                                                                               | Kind   | Verifies                                                                                          |
|------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------|
| `APaymentHoldPutsTheCaseInTheLiveMoneyLaneAndBreachesAtItsDeadline`                | Fact   | A payment hold puts the case in the live money lane and breaches at its deadline.                 |
| `ARegulatoryDeadlinePutsTheCaseInTheMandatoryLaneWhateverTheDistanceToIt`          | Fact   | A regulatory deadline puts the case in the mandatory lane whatever the distance to it.            |
| `ReviewAndCustomerResponseDiariesRankByHowNearTheyAreAndNameThemselvesInTheReason` | Theory | Review and customer response diaries rank by how near they are and name themselves in the reason. |
| `ADiaryThatIsOffOrHasNoDateNeverChangesTheLane`                                    | Theory | A diary that is off or has no date never changes the lane.                                        |

### CaseDiaryServiceTests

`Jube.Test.CaseDiary.CaseDiaryServiceTests` — 8 tests.
Category: Service. Collection: Database.

| Test                                                                                              | Kind | Verifies                                                                                                                                                        |
|---------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `SettingADiaryRecordsItsTypeAndDateAskForAFreshRankingAndLogsWhoDidItAsync`                       | Fact | Setting a diary records its type and date ask for a fresh ranking and logs who did it.                                                                          |
| `ChangingOnlyTheTypeOrOnlyTheDateLogsOnlyWhatChangedAndSettingTheSameAgainLogsNothingAsync`       | Fact | Changing only the type or only the date logs only what changed and setting the same again logs nothing.                                                         |
| `ClearingTurnsTheDiaryOffReturnsTheTypeToReviewAndLogsWhatWasClearedAsync`                        | Fact | Clearing turns the diary off returns the type to review and logs what was cleared.                                                                              |
| `OnlyAnOpenCaseTheCallerCanSeeCarriesATypedDiaryWhoeverHoldsItAsync`                              | Fact | Only an open case the caller can see carries a typed diary, whoever holds it, and setting and clearing on a held case records the caller and leaves the holder. |
| `TheRequestIsValidatedAndTheCallerMustHoldTheCasePermissionAsync`                                 | Fact | The request is validated and the caller must hold the case permission.                                                                                          |
| `ARegulatoryDeadlineAndAPaymentHoldRankTheCaseInTheirLanesAtTheNextSweepWithTheRightTriggerAsync` | Fact | A regulatory deadline and a payment hold rank the case in their lanes at the next sweep with the right trigger.                                                 |
| `OnlyCasesWhoseDiaryExpiryChangesTheirStatusAreHandedToTheExpiryAutomationAsync`                  | Fact | Only cases whose diary expiry changes their status are handed to the expiry automation.                                                                         |
| `TheExpiryUpdateOnlyChangesACaseThatIsStillInTheStatusItWasReadInAsync`                           | Fact | The expiry update only changes a case that is still in the status it was read in.                                                                               |

### QaSamplerTests

`Jube.Test.CaseRisk.QaSamplerTests` — 7 tests.
Category: Unit.

| Test                                                                        | Kind   | Verifies                                                                                  |
|-----------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------|
| `TheDrawIsStableForACaseAndAlwaysInsideZeroAndOne`                          | Fact   | The draw is stable for a case and always inside zero and one.                             |
| `ThePickedShareTracksTheConfiguredRate`                                     | Theory | The picked share tracks the configured rate.                                              |
| `ARateOfNothingNeverPicksAndAWholeRateAlwaysDoes`                           | Fact   | A rate of nothing never picks and a whole rate always does.                               |
| `OnlyLowPriorityStandardCasesAreEligible`                                   | Theory | Only low priority standard cases are eligible.                                            |
| `TheReportCountsPickedOpenClosedAndDecidedCasesAndTheirConfirmedShare`      | Fact   | The report counts picked open closed and decided cases and their confirmed share.         |
| `TheReportIsEnoughOnceTenSampledCasesHaveAnOutcomeAndSaysNothingBeforeThat` | Fact   | The report is enough once ten sampled cases have an outcome and says nothing before that. |
| `TheSampleRateOverrideMustBeBetweenZeroAndAHalf`                            | Theory | The sample rate override must be between zero and a half.                                 |

### CaseQaSamplingTests

`Jube.Test.CaseQa.CaseQaSamplingTests` — 4 tests.
Category: Service. Collection: Database.

| Test                                                                                       | Kind | Verifies                                                                                               |
|--------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `AnEligibleCaseIsDecidedOnceAndAPickedOneIsRecordedWithAnEventAsync`                       | Fact | An eligible case is decided once and a picked one is recorded with an event.                           |
| `OnlyLowPriorityStandardCasesAreEverDecidedAndANilRateLeavesThemUndecidedAsync`            | Fact | Only low priority standard cases are ever decided and a nil rate leaves them undecided.                |
| `APickedCaseIsOrderedAheadOfOrdinaryStandardCasesButBehindUrgentOnesAndHasItsOwnViewAsync` | Fact | A picked case is ordered ahead of ordinary standard cases but behind urgent ones and has its own view. |
| `TheAnalyticsReportCountsPickedCasesAndTheirOutcomesSeparatelyFromEveryoneElseAsync`       | Fact | The analytics report counts picked cases and their outcomes separately from everyone else.             |

### CaseRiskSweepTests

`Jube.Test.CaseRisk.CaseRiskSweepTests` — 15 tests.
Category: Service. Collection: Database.

| Test                                                                                      | Kind | Verifies                                                                                          |
|-------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `OutcomeCountsOnlyUseClosedCasesInStatusesMarkedConfirmedOrNotConfirmedAsync`             | Fact | Outcome counts only use closed cases in statuses marked confirmed or not confirmed.               |
| `KeyHistoryCountsEarlierClosedOutcomesOnTheSameKeyAndNeverTheCaseItselfAsync`             | Fact | Key history counts earlier closed outcomes on the same key and never the case itself.             |
| `AnOpenCaseWithNoHistoryGetsAColdStartAssessmentFromThePriorsAsync`                       | Fact | An open case with no history gets a cold start assessment from the priors.                        |
| `ARuleThatHasBeenRightBeforeRaisesTheLikelihoodAndOneThatHasNotLowersItAsync`             | Fact | A rule that has been right before raises the likelihood and one that has not lowers it.           |
| `AKeyWhoseEarlierCasesWereAllFalsePositivesLowersTheLikelihoodAsync`                      | Fact | A key whose earlier cases were all false positives lowers the likelihood.                         |
| `TheMoneyInThePayloadAndTheWorkflowTypologyDecideTheImpactAsync`                          | Fact | The money in the payload and the workflow typology decide the impact.                             |
| `ADiaryWithinTwoDaysPutsTheCaseInTheDeadlineLaneAndAnOverdueOneIsMarkedBreachedAsync`     | Fact | A diary within two days puts the case in the deadline lane and an overdue one is marked breached. |
| `ClosedAndSuspendBypassCasesAreNeverAssessedAndRecentlyCheckedOnesAreSkippedAsync`        | Fact | Closed and suspend bypass cases are never assessed and recently checked ones are skipped.         |
| `AnUnchangedCaseIsCheckedAgainWithoutWritingAnotherAssessmentButAChangeIsRecordedAsync`   | Fact | An unchanged case is checked again without writing another assessment but a change is recorded.   |
| `ACaseThatWasChangedAndSoHasNoCheckDateIsPickedUpFirstAsync`                              | Fact | A case that was changed and so has no check date is picked up first.                              |
| `ABatchLimitLeavesTheRestForTheNextSweepAsync`                                            | Fact | A batch limit leaves the rest for the next sweep.                                                 |
| `TheDeploymentDefaultsAreTheSpecDefaults`                                                 | Fact | The deployment defaults are the spec defaults.                                                    |
| `AWorkflowsOwnRankingSettingsDecideItsCasesAndOnlyItsCasesAsync`                          | Fact | A workflows own ranking settings decide its cases and only its cases.                             |
| `ChangingAWorkflowsRankingSettingsReassessesItsOpenCasesUnderTheModelChangedTriggerAsync` | Fact | Changing a workflows ranking settings reassesses its open cases under the model changed trigger.  |
| `ChangingTheTypologySeverityOrTheValueFieldReassessesTooAsync`                            | Fact | Changing the typology severity or the value field reassesses too.                                 |

### ServiceLevelCalculatorTests

`Jube.Test.CaseRisk.ServiceLevelCalculatorTests` — 7 tests.
Category: Unit.

| Test                                                                            | Kind   | Verifies                                                                                        |
|---------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `NoTargetsMeansNoTargetAndNoMeasures`                                           | Fact   | No targets means no target and no measures.                                                     |
| `AnUnreachedTargetMovesFromOnTrackToAtRiskAtEightyPercentToBreachedAtTheTarget` | Theory | An unreached target moves from on track to at risk at eighty percent to breached at the target. |
| `ATargetReachedInTimeIsMetAndOneReachedLateStaysBreachedForever`                | Fact   | A target reached in time is met and one reached late stays breached forever.                    |
| `TheWorstDimensionDecidesTheOverallStateAndTheMostElapsedBreaksATie`            | Fact   | The worst dimension decides the overall state and the most elapsed breaks a tie.                |
| `ACaseClosedWithoutEverBeingViewedOrOwnedIsNotJudgedOnThoseTargetsAfterClosure` | Fact   | A case closed without ever being viewed or owned is not judged on those targets after closure.  |
| `StatusDwellRunsFromTheMomentOfEntryAndStopsOnceTheCaseIsClosed`                | Fact   | Status dwell runs from the moment of entry and stops once the case is closed.                   |
| `ZeroOrNegativeTargetsAreTreatedAsNoTarget`                                     | Fact   | Zero or negative targets are treated as no target.                                              |

### CaseSearchServiceTests

`Jube.Test.CaseRisk.CaseSearchServiceTests` — 31 tests.
Category: Service. Collection: Database.

| Test                                                                                      | Kind   | Verifies                                                                                                                         |
|-------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------|
| `AFindCanPinTheCaseKeyAndAnyPayloadFieldAndEveryTermMustMatchAsync`                       | Fact   | A find can pin the case key and any payload field with Key:value or Key=value and every term must match.                         |
| `AKeyValueThatContainsAColonOrAnEqualsSignIsStillFoundAsLiteralTextAsync`                 | Fact   | A key value containing a colon or an equals sign, such as an IPv6 address, a MAC address or ID:123, is still found by typing it. |
| `ASignedOutOrTenantlessUserIsRefusedAndOneWithoutThePermissionIsForbiddenAsync`           | Fact   | A signed out or tenantless user is refused and one without the permission is forbidden.                                          |
| `TheTriageOrderPutsLiveMoneyFirstThenReturnedCasesThenLaneAndPriorityAsync`               | Fact   | The triage order puts live money first then returned cases then lane and priority.                                               |
| `EverySortOrdersTheListByItsOwnKeyAsync`                                                  | Theory | Every sort orders the list by its own key.                                                                                       |
| `PagingKeepsTheTotalAndNeverRepeatsOrSkipsACaseAsync`                                     | Fact   | Paging keeps the total and never repeats or skips a case.                                                                        |
| `ASavedSearchCanFilterOnTheTypeOfTheDiaryAsync`                                           | Fact   | A saved search can filter on the type of the diary.                                                                              |
| `ARowSaysWhatItsDiaryIsForAsync`                                                          | Fact   | A row says what its diary is for.                                                                                                |
| `ARowCarriesTheRiskTheTopDriverTheValueTheStatusAndTheLockAsync`                          | Fact   | A row carries the risk the top driver the value the status and the lock.                                                         |
| `AnUnassessedCaseSaysSoAndIsNeverMistakenForALaneOneCaseAsync`                            | Fact   | An unassessed case says so and is never mistaken for a lane one case.                                                            |
| `TheLatestAssessmentIsCopiedOntoTheCaseSoTheQueueOrdersFromAnIndexAsync`                  | Fact   | The latest assessment is copied onto the case (lane, priority, likelihood, sequence) so the queue orders from an index.          |
| `OnlyTheLatestAssessmentOfACaseDecidesItsLaneAndItsPlaceInTheUrgentViewAsync`             | Fact   | Only the latest assessment of a case decides its lane and its place in the urgent view.                                          |
| `AttentionNeedsTheCallerToHaveLookedOrHoldTheCaseAndNamesEachReasonAsync`                 | Fact   | Attention needs the caller to have looked or hold the case and names each reason.                                                |
| `TheReturnedViewHoldsExactlyTheCasesTheListFlagsAsNeedingTheCallerAsync`                  | Fact   | The returned view holds exactly the cases the list flags as needing the caller.                                                  |
| `TheMineFreeAndAllViewsFollowTheLockAndTheClosedStatusAsync`                              | Fact   | The mine free and all views follow the lock and the closed status.                                                               |
| `TheOverdueViewAndEachRowShowTheServiceLevelsTheWorkflowAndStatusSetAsync`                | Fact   | The overdue view and each row show the service levels the workflow and status set.                                               |
| `CountsListEveryViewTheWorkflowFiltersAndTheSavedSearchesAndFlagAFailingOneAsync`         | Fact   | Counts list every view the workflow filters and the saved searches and flag a failing one.                                       |
| `ASavedSearchRunsThroughTheSameCompilerAndNeverShowsMoreThanTheCallerMaySeeAsync`         | Fact   | A saved search runs through the same compiler and never shows more than the caller may see.                                      |
| `AWorkflowTheCallersRoleIsNotGrantedAndAnotherTenantsWorkflowAreNotFoundAsync`            | Fact   | A workflow the callers role is not granted and another tenants workflow are not found.                                           |
| `OnlyOneWayOfChoosingTheCasesIsAllowedAndAnUnknownSavedSearchOrSessionIsNotFoundAsync`    | Fact   | Only one way of choosing the cases is allowed and an unknown saved search or session is not found.                               |
| `TheRiskMatrixCountsCasesByLikelihoodAndImpactAndUnassessedCasesUnderZeroAsync`           | Fact   | The risk matrix counts cases by likelihood and impact and unassessed cases under zero.                                           |
| `SkimLocksTheTopCaseRecordsTheLookAndOffersTheNextOnesAsync`                              | Fact   | Skim locks the top case records the look and offers the next ones.                                                               |
| `SkimTakesAReturnedCaseBeforeAHigherPriorityStandardOneAsync`                             | Fact   | Skim takes a returned case before a higher priority standard one.                                                                |
| `TwoPeopleSkimmingAtOnceNeverTakeTheSameCaseAsync`                                        | Fact   | Two people skimming at once never take the same case.                                                                            |
| `AnotherUsersLookAtACaseNeverCreatesAttentionOrDuplicatesTheRowForTheCallerAsync`         | Fact   | Another users look at a case never creates attention or duplicates the row for the caller.                                       |
| `TheWorkflowChoicesAreOnlyTheActiveOnesTheCallersRoleIsGrantedInTheirTenantAsync`         | Fact   | The workflow choices are only the active ones the callers role is granted in their tenant.                                       |
| `AHostileSkipIsClampedAndNeverOverflowsTheQueryAsync`                                     | Fact   | A hostile skip is clamped and never overflows the query.                                                                         |
| `AFindByCaseKeyValueNarrowsEveryViewIgnoresCaseTreatsWildcardsAsTextAndStillPagesAsync`   | Fact   | A find by case key value looks across open and closed cases, ignores case, treats wildcards as text and still pages.             |
| `AFindNeverReachesACaseOfAnotherTenantOrAWorkflowTheRoleIsNotGrantedAsync`                | Fact   | A find never reaches a case of another tenant or a workflow the role is not granted.                                             |
| `ASavedSearchOnAFieldThatDoesNotExistIsRefusedAsAnInvalidSearchAndNeverAServerErrorAsync` | Fact   | A saved search on a field that does not exist is refused as an invalid search.                                                   |
| `APreCancelledTokenStopsWorkflowsWithOperationCancelledAsync`                             | Fact   | A pre cancelled token stops the Workflows read with operation cancelled.                                                         |

### CaseSearchColumnsTests

`Jube.Test.CaseRisk.CaseSearchColumnsTests` — 11 tests.
Category: Service. Collection: Database.

| Test                                                                                             | Kind   | Verifies                                                                                                                                                   |
|--------------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AFilterThatStoresColumnsReturnsThemInStoredOrderWithoutWhatEveryListAlreadyShowsAsync`          | Fact   | A filter that stores columns returns them in the stored order, typed, without the case key, its value, the case id, the status, the lock and who holds it. |
| `TheFilterSortAppliesRuleByRuleIncludingAColumnLeftOutAndPagesStablyAcrossTwoPagesAsync`         | Fact   | The filter sort applies rule by rule, including a column the list leaves out, and pages stably with the case id as the last tiebreak.                      |
| `TheFilterSortKeepsEachRuleInItsDirectionAndTheLaterRuleBreaksTheTiesAsync`                      | Fact   | The filter sort keeps each rule in its direction and a later rule breaks the ties of an earlier one.                                                       |
| `AnExplicitSortOverridesTheFilterSortAndTheColumnsStayAsync`                                     | Theory | An explicit sort replaces the filter sort while the filter's columns stay.                                                                                 |
| `AFilterWithoutColumnsListsAsBeforeAndAskingForTheFilterSortGivesTheTriageOrderAsync`            | Fact   | A filter without columns lists as before and asking for the filter sort gives the triage order.                                                            |
| `AnUnknownOrNoLongerAvailableFieldAnUnsortedRuleOrJsonOfTheWrongShapeIsSkippedNeverAnErrorAsync` | Fact   | An unknown or no longer available field, a rule that is not ASC or DESC and stored JSON of the wrong shape are skipped, never an error.                    |
| `AHostileStoredColumnCannotInjectSqlAndOnlyEverReachesTheQueryThroughTheAllowListAsync`          | Fact   | A hostile stored column cannot inject SQL and only reaches the query through the allow-list.                                                               |
| `AHostileRuleTypeOnAStoredColumnIsIgnoredAndNeverFailsTheListAsync`                              | Fact   | A hostile rule type on a stored column is ignored and never fails the list.                                                                                |
| `APayloadFieldTheModelOffersIsAColumnTypedByItsDataTypeAndOrdersByItsValueAsync`                 | Fact   | A payload field the model offers is a column typed by its data type and orders by its value.                                                               |
| `AWorkflowFilterAnAdministratorDefinedStoresColumnsAndSortsLikeASavedSearchAsync`                | Fact   | A workflow filter an administrator defined stores columns and sorts like a saved search.                                                                   |
| `ColumnsNeverWidenWhatTheCallerMaySeeAndAnotherWorkflowOrUserIsStillRefusedAsync`                | Fact   | Columns never widen what the caller may see and another workflow or user is still refused.                                                                 |

### CaseSummaryServiceTests

`Jube.Test.CaseRisk.CaseSummaryServiceTests` — 9 tests.
Category: Service. Collection: Database.

| Test                                                                                      | Kind   | Verifies                                                                                                              |
|-------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------|
| `APeekReturnsTheWholePictureOfACaseAndRecordsTheLookWithoutTakingTheLockAsync`            | Fact   | A peek returns the whole picture of a case and records the look without taking the lock.                              |
| `ASecondPeekShowsOnlyWhatOthersChangedSinceTheFirstAndHowThePriorityMovedAsync`           | Fact   | A second peek shows only what others changed since the first and how the priority moved.                              |
| `ACaseTheCallerCannotSeeIsNotFoundAndNothingIsRecordedAsync`                              | Fact   | A case the caller cannot see is not found and nothing is recorded.                                                    |
| `ASignedOutUserIsRefusedAndOneWithoutThePermissionIsForbiddenAsync`                       | Fact   | A signed out user is refused and one without the permission is forbidden.                                             |
| `OpeningACaseInFullAlsoCountsAsLookingAtItAsync`                                          | Fact   | Opening a case in full also counts as looking at it.                                                                  |
| `TheWaterfallChartsTheEvidenceWithoutRecordingALookAndRefusesWhatTheCallerCannotSeeAsync` | Fact   | The waterfall charts the evidence without recording a look and refuses what the caller cannot see.                    |
| `TheWaterfallOfAnAssessmentWithNoEvidenceIsARefusalNotAServerErrorAsync`                  | Theory | The waterfall of an assessment with no evidence is a refusal not a server error.                                      |
| `APreCancelledTokenStopsGetWithOperationCancelledAsync`                                   | Fact   | A pre cancelled token stops the Get read with operation cancelled.                                                    |
| `APeekIsRecordedOnceForRepeatsAndRefreshesButNeverSkippedForAFirstLookAsync`              | Fact   | A peek is recorded once across repeats and refreshes, and a first look is recorded even when it arrives as a refresh. |

### CaseRiskSettingsResolverTests

`Jube.Test.CaseRisk.CaseRiskSettingsResolverTests` — 14 tests.
Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                       |
|-----------------------------------------------------------------------|--------|--------------------------------------------------------------------------------|
| `NoOverridesLeavesTheEnvironmentDefaultsUntouched`                    | Fact   | No overrides leaves the environment defaults untouched.                        |
| `AnOverrideReplacesOnlyTheSettingItNamesAndTheRestKeepTheDefaults`    | Fact   | An override replaces only the setting it names and the rest keep the defaults. |
| `AListThatCannotBeReadFallsBackToTheDefaultAndNeverThrows`            | Theory | A list that cannot be read falls back to the default and never throws.         |
| `ValidOverridesHaveNoProblems`                                        | Fact   | Valid overrides have no problems.                                              |
| `KappaMustBeAboveZeroAndNoMoreThanOne`                                | Theory | Kappa must be above zero and no more than one.                                 |
| `RhoMustBeBetweenZeroAndOne`                                          | Theory | Rho must be between zero and one.                                              |
| `PriorStrengthMustBeAboveZeroAndNoMoreThanTenThousand`                | Theory | Prior strength must be above zero and no more than ten thousand.               |
| `BaseRatePriorMustStayAwayFromCertainty`                              | Theory | Base rate prior must stay away from certainty.                                 |
| `TheDeadlineWindowMustBeBetweenZeroAndAYear`                          | Theory | The deadline window must be between zero and a year.                           |
| `TheKeyHistoryHalfLifeMustBeAboveZeroAndNoMoreThanTenYears`           | Theory | The key history half life must be above zero and no more than ten years.       |
| `ImpactWeightsMustBeFivePositiveStrictlyIncreasingNumbers`            | Theory | Impact weights must be five positive strictly increasing numbers.              |
| `MoneyBandsMustBeFourPositiveStrictlyIncreasingNumbers`               | Theory | Money bands must be four positive strictly increasing numbers.                 |
| `EveryProblemIsReportedAtOnce`                                        | Fact   | Every problem is reported at once.                                             |
| `TheOverriddenSettingsChangeTheLikelihoodTheWholeCalculationProduces` | Fact   | The overridden settings change the likelihood the whole calculation produces.  |

### CaseAnalyticsDistributionTests

`Jube.Test.CaseRisk.CaseAnalyticsDistributionTests` — 10 tests.
Category: Unit.

| Test                                                                           | Kind   | Verifies                                                                                      |
|--------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `PercentilesInterpolateBetweenTheSortedValuesLikeAStatisticsPackage`           | Fact   | Percentiles interpolate between the sorted values like a statistics package.                  |
| `AnEmptyOrSingleValueDistributionNeverThrows`                                  | Fact   | An empty or single value distribution never throws.                                           |
| `TheHistogramAssignsEveryValueToExactlyOneBucketAndLabelsTheEdges`             | Fact   | The histogram assigns every value to exactly one bucket and labels the edges.                 |
| `MinutesAreShownInTheUnitThatReadsBest`                                        | Theory | Minutes are shown in the unit that reads best.                                                |
| `CycleTimesMeasureFromCreationAndCountWhatWasNeverViewedOrOwned`               | Fact   | Cycle times measure from creation and count what was never viewed or owned.                   |
| `ACaseViewedBeforeItWasCreatedNeverProducesANegativeCycleTime`                 | Fact   | A case viewed before it was created never produces a negative cycle time.                     |
| `FlowCountsOpenedClosedAndTheBacklogAtTheEndOfEachDay`                         | Fact   | Flow counts opened closed and the backlog at the end of each day.                             |
| `DwellSharesTheTimeBetweenStatusesAndCountsBreachesAgainstTheTarget`           | Fact   | Dwell shares the time between statuses and counts breaches against the target.                |
| `AgingBucketsOnlyTheOpenCasesByAgeAndLaneAndListsTheOldest`                    | Fact   | Aging buckets only the open cases by age and lane and lists the oldest.                       |
| `ACaseClosedExactlyAtMidnightBelongsToTheNewDayAndLeavesTheBacklogThatEvening` | Fact   | A case closed exactly at midnight belongs to the new day and leaves the backlog that evening. |

### ChecklistSlaCalculatorTests

`Jube.Test.CaseRisk.ChecklistSlaCalculatorTests` — 9 tests.
Category: Unit.

| Test                                                                                | Kind | Verifies                                                                                            |
|-------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `ShownCompletedWithinLateOpenAndBreachedAreCountedPerItem`                          | Fact | Shown completed within late open and breached are counted per item.                                 |
| `MedianAndNinetiethPercentileMinutesRunFromFirstShownToCompletion`                  | Fact | Median and ninetieth percentile minutes run from first shown to completion.                         |
| `AttainmentIsTheShareOfTimedCompletionsWithinTheSla`                                | Fact | Attainment is the share of timed completions within the sla.                                        |
| `TheTargetIsTheSlaOfTheMostRecentlyShownInstance`                                   | Fact | The target is the sla of the most recently shown instance.                                          |
| `AnItemWithNoSlaCountsAsCompletedOnlyAndIsNeverBreached`                            | Fact | An item with no sla counts as completed only and is never breached.                                 |
| `AnOpenItemWithARecordedBreachIsBreachedEvenBeforeItsDueDateIsComparedWithTheClock` | Fact | An open item with arecorded breach is breached even before its due date is compared with the clock. |
| `HiddenItemsAreNeverOpenOrBreached`                                                 | Fact | Hidden items are never open or breached.                                                            |
| `TheWorstItemsComeFirstAndTheTotalsAddUp`                                           | Fact | The worst items come first and the totals add up.                                                   |
| `NoFactsGiveAnEmptyReportWithNoAttainment`                                          | Fact | No facts give an empty report with no attainment.                                                   |

### CaseEventValueGuardTests

`Jube.Test.CaseEvents.CaseEventValueGuardTests` — 3 tests.
Category: Unit.

| Test                                                           | Kind   | Verifies                                                                 |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `CanonicalValuesAreAccepted`                                   | Theory | Canonical values are accepted.                                           |
| `NamesCultureDatesAndValuesOnTheWrongSideAreRefused`           | Theory | Names culture dates and values on the wrong side are refused.            |
| `EnsureCanonicalThrowsAnExplanationThatNamesTheTypeAndTheSide` | Fact   | Ensure canonical throws an explanation that names the type and the side. |

### CaseRiskRecheckTriggerTests

`Jube.Test.CaseRisk.CaseRiskRecheckTriggerTests` — 12 tests.
Category: Service. Collection: Database.

| Test                                                                                      | Kind | Verifies                                                                                           |
|-------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------|
| `TheQueryMarksOnlyTheNamedOpenCasesAndNeverAClosedOneAsync`                               | Fact | The query marks only the named open cases and never a closed one.                                  |
| `TheQueryWithNoCasesDoesNothingAsync`                                                     | Fact | The query with no cases does nothing.                                                              |
| `AttachingAnActivationToAnExistingCaseMarksItActivationAttachedAndLeavesOthersAsync`      | Fact | Attaching an activation to an existing case marks it activation attached and leaves others.        |
| `ThePaymentHoldDecisionMarksOnlyTheOpenCaseOfTheHoldAsync`                                | Fact | The payment hold decision marks only the open case of the hold.                                    |
| `ClosingACaseMarksTheOtherOpenCasesOnTheSameKeyLinkedKeyChangedButNotItselfAsync`         | Fact | Closing a case marks the other open cases on the same key linked key changed but not itself.       |
| `AnUpdateThatDoesNotCloseTheCaseMarksNothingAsync`                                        | Fact | An update that does not close the case marks nothing.                                              |
| `RecordingAFindingMarksTheNotesOpenCaseFindingRecordedAndNoOtherCaseAsync`                | Fact | Recording a finding marks the notes open case finding recorded and no other case.                  |
| `ChangingTheTypologySeverityMarksTheOpenCasesOfTheWorkflowTypologyChangedAsync`           | Fact | Changing the typology severity marks the open cases of the workflow typology changed.              |
| `AnotherRiskInputChangeMarksTheOpenCasesModelChangedAndAnIrrelevantEditMarksNothingAsync` | Fact | Another risk input change marks the open cases model changed and an irrelevant edit marks nothing. |
| `GraphNodesThatMovedMarkOnlyTheOpenCasesOnThoseNodesNeighbourTaggedAsync`                 | Fact | Graph nodes that moved mark only the open cases on those nodes neighbour tagged.                   |
| `GraphNodesOfAnotherTenantMarkNoCasesAsync`                                               | Fact | Graph nodes of another tenant mark no cases.                                                       |
| `TheEventRepositoryRefusesANonCanonicalStatusNameAndAcceptsAGuidAsync`                    | Fact | The event repository refuses a non canonical status name and accepts a guid.                       |

### CaseChecklistReadModelTests

`Jube.Test.CaseRisk.CaseChecklistReadModelTests` — 8 tests.
Category: Service. Collection: Database.

| Test                                                                                    | Kind | Verifies                                                                                          |
|-----------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `ThePeekReportsRequiredDoneOpenBreachedAndTheNextDueDateAndNeverCountsHiddenItemsAsync` | Fact | The peek reports required done open breached and the next due date and never counts hidden items. |
| `ACaseNeverReconciledReportsZerosAndACompleteChecklistAsync`                            | Fact | Acase never reconciled reports zeros and acomplete checklist.                                     |
| `AClosedCaseReportsZerosEvenWhenItStillHoldsShownItemsAsync`                            | Fact | Aclosed case reports zeros even when it still holds shown items.                                  |
| `EachRowCarriesItsOpenAndBreachedCountsAndOnlyTheStatusItIsInCountsAsync`               | Fact | Each row carries its open and breached counts and only the status it is in counts.                |
| `TheChecklistViewsListOnlyOpenCasesWithOpenOrBreachedItemsInTheCurrentStatusAsync`      | Fact | The checklist views list only open cases with open or breached items in the current status.       |
| `TheChecklistViewsStayInsideTheWorkflowAndTheRolesOfTheCallerAsync`                     | Fact | The checklist views stay inside the workflow and the roles of the caller.                         |
| `PagingTheBreachedViewVisitsEveryCaseOnceAndTheTotalStaysTheSameAsync`                  | Fact | Paging the breached view visits every case once and the total stays the same.                     |
| `TheAnalyticsSectionCountsItemsFirstShownInThePeriodForTheWorkflowOnlyAsync`            | Fact | The analytics section counts items first shown in the period for the workflow only.               |

### CaseAnalyticsQualityTests

`Jube.Test.CaseRisk.CaseAnalyticsQualityTests` — 8 tests.
Category: Unit.

| Test                                                                        | Kind | Verifies                                                                                  |
|-----------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `RulesAreRankedByTheEffortTheirFalsePositivesCostAndShowTheirPrecision`     | Fact | Rules are ranked by the effort their false positives cost and show their precision.       |
| `ARuleWithNoDecidedCasesHasNoPrecisionRatherThanZero`                       | Fact | A rule with no decided cases has no precision rather than zero.                           |
| `APerfectOrderingFindsEveryConfirmedCaseFirstAndABackwardsOneFindsThemLast` | Fact | A perfect ordering finds every confirmed case first and a backwards one finds them last.  |
| `ThePriorityOrderingIsComparedWithWorkingTheOldestFirstAndTiesCountHalf`    | Fact | The priority ordering is compared with working the oldest first and ties count half.      |
| `TheRankingIsOnlyCalledSufficientWithEnoughOutcomesOfBothKinds`             | Fact | The ranking is only called sufficient with enough outcomes of both kinds.                 |
| `OnlyClosedCasesWithAnOutcomeAreScoredAndOpenOrUndecidedOnesAreLeftOut`     | Fact | Only closed cases with an outcome are scored and open or undecided ones are left out.     |
| `CalibrationComparesPredictedWithObservedAndScoresTheBrierAndExpectedError` | Fact | Calibration compares predicted with observed and scores the brier and expected error.     |
| `ALikelihoodOfExactlyOneFallsInTheTopBinAndNothingIsDroppedFromCalibration` | Fact | A likelihood of exactly one falls in the top bin and nothing is dropped from calibration. |

### MyDayCalculatorTests

`Jube.Test.CaseRisk.MyDayCalculatorTests` — 7 tests.
Category: Unit.

| Test                                                                      | Kind | Verifies                                                                                |
|---------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `OnlyTheCallersOwnClosuresAreCountedAndTheDaysRunOldestToNewest`          | Fact | Only the callers own closures are counted and the days run oldest to newest.            |
| `TheStreakCountsConsecutiveDaysThatMetTheGoalAndStopsAtTheFirstMiss`      | Fact | The streak counts consecutive days that met the goal and stops at the first miss.       |
| `ADayThatHasNotYetMetTheGoalDoesNotBreakTheStreakFromYesterday`           | Fact | A day that has not yet met the goal does not break the streak from yesterday.           |
| `WithNoGoalAStreakIsARunOfDaysWithAtLeastOneClosure`                      | Fact | With no goal a streak is a run of days with at least one closure.                       |
| `ATypicalDayIsTheMedianOfTheThirteenDaysBeforeTodayAndNeverIncludesToday` | Fact | A typical day is the median of the thirteen days before today and never includes today. |
| `AQuietUserHasNoStreakAndZeroEverywhereRatherThanNothing`                 | Fact | A quiet user has no streak and zero everywhere rather than nothing.                     |
| `AGoalOfZeroOrLessIsTreatedAsOneSoANilDayNeverCountsAsMet`                | Fact | A goal of zero or less is treated as one so a nil day never counts as met.              |

### RobustStatisticsTests

`Jube.Test.CaseRisk.Journal.RobustStatisticsTests` — 8 tests.
Category: Unit.

| Test                                                                | Kind | Verifies                                                                      |
|---------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `TheFitIsTheMedianAndTheScaledMedianAbsoluteDeviation`              | Fact | The fit is the median and the scaled median absolute deviation.               |
| `AZScoreIsTheDistanceInScalesFromTheMedianAndIsClamped`             | Fact | AZ score is the distance in scales from the median and is clamped.            |
| `FewerThanFiveValuesCannotBeJudgedAndNonFiniteValuesAreIgnored`     | Fact | Fewer than five values cannot be judged and non finite values are ignored.    |
| `AConstantHistoryJudgesAnyDeviationAsTheLargestPossible`            | Fact | A constant history judges any deviation as the largest possible.              |
| `WhenTheMedianDeviationIsZeroTheInterquartileRangeProvidesTheScale` | Fact | When the median deviation is zero the interquartile range provides the scale. |
| `AnEmptyFitHasNoCountAndNoMedian`                                   | Fact | An empty fit has no count and no median.                                      |
| `QuantilesInterpolateAndHandleOneValue`                             | Fact | Quantiles interpolate and handle one value.                                   |
| `ConfidenceStartsAtTwentyValues`                                    | Fact | Confidence starts at twenty values.                                           |

### NotableCalculatorTests

`Jube.Test.CaseRisk.Journal.NotableCalculatorTests` — 6 tests.
Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                     |
|--------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `OnlyTheValueFarFromItsOwnNormalIsNotableAndItNamesTheField`                   | Fact | Only the value far from its own normal is notable and it names the field.                    |
| `ARaisedThresholdLeavesFewerRowsAndALowerOneMore`                              | Fact | A raised threshold leaves fewer rows and a lower one more.                                   |
| `TheWorstRowsComeFirstAndTheLimitCapsThem`                                     | Fact | The worst rows come first and the limit caps them.                                           |
| `FewerThanTwentyValuesAreFlaggedAsLowConfidenceAndFewerThanFiveAreNeverJudged` | Fact | Fewer than twenty values are flagged as low confidence and fewer than five are never judged. |
| `EachFieldKeepsItsOwnNorm`                                                     | Fact | Each field keeps its own norm.                                                               |
| `AFieldWithNoValuesHasAFiniteNormSoTheReportCanBeWrittenAsJson`                | Fact | A field with no values has a finite norm so the report can be written as json.               |

### ProgressionCalculatorTests

`Jube.Test.CaseRisk.Journal.ProgressionCalculatorTests` — 6 tests.
Category: Unit.

| Test                                                          | Kind   | Verifies                                                                  |
|---------------------------------------------------------------|--------|---------------------------------------------------------------------------|
| `TheBucketFollowsTheSpanOfTheHistory`                         | Theory | The bucket follows the span of the history.                               |
| `EachBucketHoldsTheMedianAndTheCountOfItsTransactions`        | Fact   | Each bucket holds the median and the count of its transactions.           |
| `TheChangeIsTheLatestAgainstTheMedianOfTheBucketsBefore`      | Fact   | The change is the latest against the median of the buckets before.        |
| `ANarrowDailyHistoryHasNoPreviousAndAZeroPreviousHasNoChange` | Fact   | A narrow daily history has no previous and a zero previous has no change. |
| `TooManyBucketsWidenToWeeksAndAFieldWithNoValuesIsSkipped`    | Fact   | Too many buckets widen to weeks and a field with no values is skipped.    |
| `WeeksStartOnMondayAndNothingGivesAnEmptyReport`              | Fact   | Weeks start on monday and nothing gives an empty report.                  |

### DistributionCalculatorTests

`Jube.Test.CaseRisk.Journal.DistributionCalculatorTests` — 8 tests.
Category: Unit.

| Test                                                                  | Kind | Verifies                                                                           |
|-----------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `EveryValueLandsInExactlyOneBinAndTheBinsStayWithinTheirLimits`       | Fact | Every value lands in exactly one bin and the bins stay within their limits.        |
| `FewValuesStillGetTheMinimumNumberOfBins`                             | Fact | Few values still get the minimum number of bins.                                   |
| `ATightClusterWithOneExtremeNeverMakesMoreThanTheMaximumNumberOfBins` | Fact | A tight cluster with one extreme never makes more than the maximum number of bins. |
| `AConstantFieldIsOneBinRatherThanADivisionByZero`                     | Fact | A constant field is one bin rather than a division by zero.                        |
| `TheBoxUsesTukeyFencesAndCountsTheOutliers`                           | Fact | The box uses tukey fences and counts the outliers.                                 |
| `TheLatestValueIsRankedAgainstTheWholeHistory`                        | Fact | The latest value is ranked against the whole history.                              |
| `AFieldWithNoValuesProducesNoReport`                                  | Fact | A field with no values produces no report.                                         |
| `TheMeanAndTheEdgesComeFromTheSortedValues`                           | Fact | The mean and the edges come from the sorted values.                                |

### VelocityCalculatorTests

`Jube.Test.CaseRisk.Journal.VelocityCalculatorTests` — 4 tests.
Category: Unit.

| Test                                                         | Kind | Verifies                                                                   |
|--------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `TheGridCountsTransactionsByWeekdayFromMondayAndHour`        | Fact | The grid counts transactions by weekday from monday and hour.              |
| `TheBusiestHourIsFoundAgainstTheTypicalOne`                  | Fact | The busiest hour is found against the typical one.                         |
| `EachOfTheThreeWindowsIsReportedAndNothingGivesNoBursts`     | Fact | Each of the three windows is reported and nothing gives no bursts.         |
| `TheWindowIsHalfOpenSoAnEventExactlyOneWindowLaterIsNotInIt` | Fact | The window is half open so an event exactly one window later is not in it. |

### GapCalculatorTests

`Jube.Test.CaseRisk.Journal.GapCalculatorTests` — 4 tests.
Category: Unit.

| Test                                                       | Kind | Verifies                                                              |
|------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `EveryGapLandsInOneBinAndTheLabelsReadInTheUnitThatFits`   | Fact | Every gap lands in one bin and the labels read in the unit that fits. |
| `TheLongestDormancyIsFoundWithWhatHappenedInTheDayAfterIt` | Fact | The longest dormancy is found with what happened in the day after it. |
| `AGapExactlyOnAnEdgeBelongsToTheBinThatStartsThere`        | Fact | A gap exactly on an edge belongs to the bin that starts there.        |
| `TheMedianGapIsInHoursAndOneEventHasNoGaps`                | Fact | The median gap is in hours and one event has no gaps.                 |

### NoveltyCalculatorTests

`Jube.Test.CaseRisk.Journal.NoveltyCalculatorTests` — 4 tests.
Category: Unit.

| Test                                                               | Kind | Verifies                                                                          |
|--------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `AFirstSeenValueAfterTheWarmUpIsFlaggedOnItsRowAndNothingBeforeIt` | Fact | A first seen value after the warm up is flagged on its row and nothing before it. |
| `TheFirstFewTransactionsAreNeverNovelBecauseThereIsNoHistoryYet`   | Fact | The first few transactions are never novel because there is no history yet.       |
| `OnlyValuesFirstSeenInTheLastWeekAreListedAsRecentNewestFirst`     | Fact | Only values first seen in the last week are listed as recent newest first.        |
| `BlankAndMissingValuesAreIgnored`                                  | Fact | Blank and missing values are ignored.                                             |

### CounterpartyCalculatorTests

`Jube.Test.CaseRisk.Journal.CounterpartyCalculatorTests` — 4 tests.
Category: Unit.

| Test                                                                      | Kind | Verifies                                                                                |
|---------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `TheTopComeFirstWithTheirShareAndTheConcentrationIsTheSumOfSquaredShares` | Fact | The top come first with their share and the concentration is the sum of squared shares. |
| `AnAmountFieldTotalsTheMoneyPerCounterpartyAndAbsentOneLeavesItOut`       | Fact | An amount field totals the money per counterparty and absent one leaves it out.         |
| `ACounterpartyFirstSeenInTheLastThirtyDaysIsNew`                          | Fact | A counterparty first seen in the last thirty days is new.                               |
| `OnlyTenAreListedAndAFieldWithNothingInItIsOmitted`                       | Fact | Only ten are listed and a field with nothing in it is omitted.                          |

### CorrelationCalculatorTests

`Jube.Test.CaseRisk.Journal.CorrelationCalculatorTests` — 5 tests.
Category: Unit.

| Test                                               | Kind | Verifies                                                     |
|----------------------------------------------------|------|--------------------------------------------------------------|
| `APerfectLineIsOneAndIsListedAsStrong`             | Fact | A perfect line is one and is listed as strong.               |
| `ANegativeRelationshipKeepsItsSign`                | Fact | A negative relationship keeps its sign.                      |
| `AConstantFieldAndFieldsWithTooFewPairsAreLeftOut` | Fact | A constant field and fields with too few pairs are left out. |
| `UnrelatedNoiseIsNotStrong`                        | Fact | Unrelated noise is not strong.                               |
| `PearsonNeedsTenPairsAndVarianceOnBothSides`       | Fact | Pearson needs ten pairs and variance on both sides.          |

### DriftCalculatorTests

`Jube.Test.CaseRisk.Journal.DriftCalculatorTests` — 4 tests.
Category: Unit.

| Test                                                                   | Kind | Verifies                                                                          |
|------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `AShiftedRecentHalfIsFlaggedWithTheDirectionOfTheShift`                | Fact | A shifted recent half is flagged with the direction of the shift.                 |
| `TheSameDistributionInBothHalvesIsNotFlagged`                          | Fact | The same distribution in both halves is not flagged.                              |
| `FewerThanFortyTransactionsOrTwentyPerSideGivesNoJudgement`            | Fact | Fewer than forty transactions or twenty per side gives no judgement.              |
| `TheKolmogorovDistanceIsZeroForIdenticalSamplesAndOneForSeparatedOnes` | Fact | The kolmogorov distance is zero for identical samples and one for separated ones. |

### PeerDistributionCalculatorTests

`Jube.Test.CaseRisk.Journal.PeerDistributionCalculatorTests` — 4 tests.
Category: Unit.

| Test                                                    | Kind | Verifies                                                           |
|---------------------------------------------------------|------|--------------------------------------------------------------------|
| `BuildsTheDistributionOfKeyMediansAndCountsKeysAndRows` | Fact | Builds the distribution of key medians and counts keys and rows.   |
| `NeedsAtLeastTwentyKeysThatHaveValues`                  | Fact | Needs at least twenty keys that have values.                       |
| `IgnoresValuesThatAreNotNumbers`                        | Fact | Ignores values that are not numbers.                               |
| `KeepsASingleBinWhenEveryKeyIsTheSameAndAScaleOfZero`   | Fact | Keeps a single bin when every key is the same and a scale of zero. |

### PeerComparisonCalculatorTests

`Jube.Test.CaseRisk.Journal.PeerComparisonCalculatorTests` — 8 tests.
Category: Unit.

| Test                                                    | Kind | Verifies                                                           |
|---------------------------------------------------------|------|--------------------------------------------------------------------|
| `AKeyAtThePeerMedianIsTypicalAtTheMiddlePercentile`     | Fact | A key at the peer median is typical at the middle percentile.      |
| `AKeyFarAboveOrBelowThePeersIsMarkedAndClampedAtFive`   | Fact | A key far above or below the peers is marked and clamped at five.  |
| `TheThresholdDecidesWhenAKeyStandsOut`                  | Fact | The threshold decides when a key stands out.                       |
| `TheKeyIsComparedByItsMedianAndFewRowsAreLowConfidence` | Fact | The key is compared by its median and few rows are low confidence. |
| `NothingToCompareGivesNoComparison`                     | Fact | Nothing to compare gives no comparison.                            |
| `TooFewPeerKeysAreNotJudged`                            | Fact | Too few peer keys are not judged.                                  |
| `ThePercentileInterpolatesWithinABinAndStopsAtTheEnds`  | Fact | The percentile interpolates within a bin and stops at the ends.    |
| `ABinOfNoWidthCountsOnceTheValueIsPastIt`               | Fact | A bin of no width counts once the value is past it.                |

### JournalSummaryCalculatorTests

`Jube.Test.CaseRisk.Journal.JournalSummaryCalculatorTests` — 3 tests.
Category: Unit.

| Test                                              | Kind | Verifies                                                   |
|---------------------------------------------------|------|------------------------------------------------------------|
| `TheStripCountsTheSpanTheDaysAndTheActivations`   | Fact | The strip counts the span the days and the activations.    |
| `EachMeasureGetsItsTotalsAndTheLatestValueByTime` | Fact | Each measure gets its totals and the latest value by time. |
| `NothingGivesAnEmptySummary`                      | Fact | Nothing gives an empty summary.                            |

### CaseAnalyticsOperationsTests

`Jube.Test.CaseRisk.CaseAnalyticsOperationsTests` — 7 tests.
Category: Unit.

| Test                                                                    | Kind | Verifies                                                                             |
|-------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `ServiceLevelAttainmentCountsMetBreachedAndInFlightByDimension`         | Fact | Service level attainment counts met breached and in flight by dimension.             |
| `TheWatchListHoldsOnlyOpenCasesStillMissingATargetWorstFirst`           | Fact | The watch list holds only open cases still missing a target worst first.             |
| `WeeklyAttainmentGroupsByTheMondayOfTheWeekTheCaseWasCreated`           | Fact | Weekly attainment groups by the monday of the week the case was created.             |
| `TheRhythmCountsArrivalsByWeekdayAndHourAndFindsTheBusiestSlot`         | Fact | The rhythm counts arrivals by weekday and hour and finds the busiest slot.           |
| `WorkloadShowsTheCallersOwnFiguresAndOnlyShowsATeamOfThreeOrMore`       | Fact | Workload shows the callers own figures and only shows a team of three or more.       |
| `HandoffsAndReopensAreBucketedAndPingPongCasesAreListedWorstFirst`      | Fact | Handoffs and reopens are bucketed and ping pong cases are listed worst first.        |
| `OpenCasesAreCountedOncePerStateBreachedBeforeAtRiskAndClosedOnesNever` | Fact | Open cases are counted once per state breached before at risk and closed ones never. |

### CaseAnalyticsChartRendererTests

`Jube.Test.CaseRisk.CaseAnalyticsChartRendererTests` — 5 tests.
Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                                  |
|---------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------|
| `EveryChartRendersAnSvgWithItsTitleInBothThemes`                          | Theory | Every chart renders an svg with its title in both themes.                                 |
| `TheChartNamesTheRulesAndStatusesNotTheirGuids`                           | Fact   | The chart names the rules and statuses not their guids.                                   |
| `AChartWithNothingBehindItSaysSoInsteadOfDrawingAnEmptyFrame`             | Theory | A chart with nothing behind it says so instead of drawing an empty frame.                 |
| `TheUnsureGainsAndCalibrationChartsSayTheyRestOnTooFewCases`              | Fact   | The unsure gains and calibration charts say they rest on too few cases.                   |
| `TheRiskMatrixPutsTheMostLikelyAtTheTopAndSaysHowManyCasesAreNotAssessed` | Fact   | The risk matrix puts the most likely at the top and says how many cases are not assessed. |

### CaseAnalyticsServiceTests

`Jube.Test.CaseRisk.CaseAnalyticsServiceTests` — 6 tests.
Category: Service. Collection: Database.

| Test                                                                         | Kind | Verifies                                                                              |
|------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `AStatusThatWasDeletedAndRecreatedWithTheSameGuidDoesNotBreakTheReportAsync` | Fact | A status that was deleted and recreated with the same guid does not break the report. |
| `TheWholeReportIsBuiltFromTheCasesTheirEventsStaysAndAssessmentsAsync`       | Fact | The whole report is built from the cases their events stays and assessments.          |
| `ThePeriodIsValidatedAndTheDefaultIsTheLastThirtyDaysAsync`                  | Fact | The period is validated and the default is the last thirty days.                      |
| `CasesOutsideThePeriodAreLeftOutExceptThoseStillOpenAsync`                   | Fact | Cases outside the period are left out except those still open.                        |
| `OnlyCasesTheCallerMaySeeAreCountedAndAWorkflowTheyLackIsNotFoundAsync`      | Fact | Only cases the caller may see are counted and a workflow they lack is not found.      |
| `ASignedOutUserIsRefusedAndOneWithoutThePermissionIsForbiddenAsync`          | Fact | A signed out user is refused and one without the permission is forbidden.             |

### AbstractionCalculationsExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.AbstractionCalculationsExtensionsTests` — 15 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                    |
|-----------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `TheRuleResultIsStoredUnderTheCalculationNameAsync`                               | Fact | The rule result is stored under the calculation name.                                       |
| `TheRuleDelegateReceivesEveryUpstreamSourceAsync`                                 | Fact | The rule delegate receives every upstream source.                                           |
| `ALaterCalculationCanReadAnEarlierOneInTheSameInvocationAsync`                    | Fact | A later calculation can read an earlier one in the same invocation.                         |
| `CalculationsRunInTheOrderTheyAreConfiguredAsync`                                 | Fact | Calculations run in the order they are configured.                                          |
| `AFiniteNegativeResultIsStoredUnchangedAsync`                                     | Fact | A finite negative result is stored unchanged.                                               |
| `AnUndefinedResultIsStoredAsReturnedSoARuleThatWantsZeroUsesZeroIfUndefinedAsync` | Fact | An undefined result is stored as returned so a rule that wants zero uses zero if undefined. |
| `ReportTableAddsAnArchiveKeyWithProcessingTypeSixAsync`                           | Fact | Report table adds an archive key with processing type six.                                  |
| `WithoutReportTableNoArchiveKeyIsAddedAsync`                                      | Fact | Without report table no archive key is added.                                               |
| `AnExceptionThrownByTheRuleDelegateIsCaughtAndTheCalculationIsSkippedAsync`       | Fact | An exception thrown by the rule delegate is caught and the calculation is skipped.          |
| `AnEntryWithNoCompiledDelegateIsSkippedWithoutThrowingAsync`                      | Fact | An entry with no compiled delegate is skipped without throwing.                             |
| `WhenSampledTheStageTimingRecordsOneItemPerCalculationAsync`                      | Fact | When sampled the stage timing records one item per calculation.                             |
| `WhenNotSampledNoStageTimingIsBuiltButBusinessLogicStillRunsAsync`                | Fact | When not sampled no stage timing is built but business logic still runs.                    |
| `WithNoCalculationsConfiguredNothingThrowsAndTheDictionaryStaysEmptyAsync`        | Fact | With no calculations configured nothing throws and the dictionary stays empty.              |
| `AnEventMethodCanReplaceTheValueOfAnAbstractionCalculationAsync`                  | Fact | An event method can replace the value of an abstraction calculation.                        |
| `AnEventMethodCanSupplyTheValueSoThatTheAbstractionCalculationIsNotRunAsync`      | Fact | An event method can supply the value so that the abstraction calculation is not run.        |

### ActivationRuleActivationWatcherExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ActivationRuleActivationWatcherExtensionsTests` — 19 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                                                                                                   |
|-----------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `DoesNothingWhenTheRuleIsNotFlaggedForTheWatcherAsync`                            | Fact | Does nothing when the rule is not flagged for the watcher.                                                                                                                 |
| `DoesNothingWhenSuppressedAsync`                                                  | Fact | Does nothing when suppressed.                                                                                                                                              |
| `DoesNothingWhenThisIsAReprocessingRunAsync`                                      | Fact | Does nothing when this is a reprocessing run.                                                                                                                              |
| `DoesNothingWhenTheModelHasActivationWatcherDisabledAsync`                        | Fact | Does nothing when the model has activation watcher disabled.                                                                                                               |
| `DoesNothingWhenTheWatchCountHasReachedTheThresholdAsync`                         | Fact | Does nothing when the watch count has reached the threshold.                                                                                                               |
| `DoesNothingWhenTheRandomSampleDrawFailsAsync`                                    | Fact | Does nothing when the random sample draw fails.                                                                                                                            |
| `PersistsToTheWatcherQueueWithFieldsCopiedFromTheRuleWhenPersistIsAllowedAsync`   | Fact | Persists to the watcher queue with fields copied from the rule when persist is allowed.                                                                                    |
| `DoesNotPersistToTheWatcherQueueWhenPersistIsDisallowedAsync`                     | Fact | Does not persist to the watcher queue when persist is disallowed.                                                                                                          |
| `UsesTheResponseElevationKeyValueFromThePayloadWhenPresentAsync`                  | Fact | Uses the response elevation key value from the payload when present.                                                                                                       |
| `FallsBackToMissingForTheKeyValueWhenThePayloadDoesNotHaveItAsync`                | Fact | Falls back to missing for the key value when the payload does not have it.                                                                                                 |
| `PublishesToRespAndIncrementsTheCounterWhenStreamingIsEnabledAsync`               | Fact | Publishes to redis and increments the counter when streaming is enabled.                                                                                                   |
| `DoesNotPublishToRespOrIncrementTheCounterWhenStreamingIsDisabledAsync`           | Fact | Does not publish to redis or increment the counter when streaming is disabled.                                                                                             |
| `ARespFailureIsSwallowedInsideTheCacheRepositorySoTheCounterStillIncrementsAsync` | Fact | A redis failure is swallowed inside the cache repository so the counter still increments.                                                                                  |
| `CarriesTheEntitysPreviousLocationOntoTheNextRecordedActivationAsync`             | Fact | Carries the entitys previous location onto the next recorded activation.                                                                                                   |
| `EveryRuleMatchingOneTransactionCarriesTheSamePreviousLocationAsync`              | Fact | Where two rules match one transaction both activations carry the location the entity was at before that transaction, and neither takes the other as the previous location. |
| `RemembersTheLocationEvenWhenTheSampleDeclinesToRecordTheActivationAsync`         | Fact | Remembers the location even when the sample declines to record the activation.                                                                                             |
| `KeepsEntitiesApartAndIgnoresAnActivationWithNoLocationOrNoKeyValueAsync`         | Fact | Keeps entities apart and ignores an activation with no location or no key value.                                                                                           |
| `AnEventMethodCanAlterTheActivationWatcherDispatchAsync`                          | Fact | An event method can alter the activation watcher dispatch.                                                                                                                 |
| `AnEventMethodCanVetoTheActivationWatcherDispatchAsync`                           | Fact | An event method can veto the activation watcher dispatch.                                                                                                                  |

### ActivationRuleActivationWatcherGeolocationTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ActivationRuleActivationWatcherGeolocationTests` — 5 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                               |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `GetLatitudeReadsFromTheXPathFlaggedWithDataTypeSix`                        | Fact | Get latitude reads from the x path flagged with data type six.                         |
| `GetLongitudeReadsFromTheXPathFlaggedWithDataTypeSeven`                     | Fact | Get longitude reads from the x path flagged with data type seven.                      |
| `GetLongitudeFallsBackToTheInlineScriptPropertyFlaggedLongitudeNotLatitude` | Fact | Get longitude falls back to the inline script property flagged longitude not latitude. |
| `GetLongitudeDoesNotMatchAPropertyFlaggedLatitudeOnly`                      | Fact | Get longitude does not match a property flagged latitude only.                         |
| `GetLatitudeAndGetLongitudeDefaultToZeroWhenNothingIsConfigured`            | Fact | Get latitude and get longitude default to zero when nothing is configured.             |

### ActivationRuleCreateCaseObjectExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ActivationRuleCreateCaseObjectExtensionsTests` — 15 tests. Category: Unit.

| Test                                                                           | Kind   | Verifies                                                                            |
|--------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------|
| `ReturnsNullWhenCaseWorkflowIsDisabledAsync`                                   | Fact   | Returns null when case workflow is disabled.                                        |
| `ReturnsNullWhenSuppressedAsync`                                               | Fact   | Returns null when suppressed.                                                       |
| `ReturnsNullWhenThisIsAReprocessingRunAsync`                                   | Fact   | Returns null when this is a reprocessing run.                                       |
| `StillCreatesACaseOnAnOrdinaryRunAfterTheReprocessingGuardAsync`               | Fact   | Still creates a case on an ordinary run after the reprocessing guard.               |
| `PopulatesTenantAndCaseWorkflowIdentifiersFromTheRuleAsync`                    | Fact   | Populates tenant and case workflow identifiers from the rule.                       |
| `SelectsSuspendBypassAndComputesTheDateForEachIntervalAsync`                   | Theory | Selects suspend bypass and computes the date for each interval.                     |
| `DoesNotSetASuspendBypassDateForAnUnrecognisedIntervalAsync`                   | Fact   | Does not set a suspend bypass date for an unrecognised interval.                    |
| `OpensImmediatelyWhenTheBypassSampleDrawFailsAsync`                            | Fact   | Opens immediately when the bypass sample draw fails.                                |
| `UsesTheRulesCaseKeyAndPayloadValueWhenTheCaseKeyIsPresentAsync`               | Fact   | Uses the rules case key and payload value when the case key is present.             |
| `FallsBackToTheEntityInstanceEntryIdWhenTheCaseKeyIsNullAsync`                 | Fact   | Falls back to the entity instance entry id when the case key is null.               |
| `FallsBackToTheEntityInstanceEntryIdWhenTheCaseKeyIsNotInThePayloadAsync`      | Fact   | Falls back to the entity instance entry id when the case key is not in the payload. |
| `SkipsTheIdempotencyCacheEntirelyWhenActivationRuleIdempotencyIsDisabledAsync` | Fact   | Skips the idempotency cache entirely when activation rule idempotency is disabled.  |
| `ReturnsNullWhenIdempotencyIsEnabledAndTheClaimHasAlreadyBeenTakenAsync`       | Fact   | Returns null when idempotency is enabled and the claim has already been taken.      |
| `CreatesTheCaseWhenIdempotencyIsEnabledAndTheClaimSucceedsAsync`               | Fact   | Creates the case when idempotency is enabled and the claim succeeds.                |
| `DifferentActivationRulesClaimIndependentIdempotencySlotsForTheSameEntryAsync` | Fact   | Different activation rules claim independent idempotency slots for the same entry.  |

### ThresholdBreachExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ThresholdBreachExtensionsTests` — 4 tests. Category: Unit.

| Test                                                                | Kind   | Verifies                                                                                                                                                              |
|---------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AModelWithNoScoresLeavesThePayloadWithoutABreachFacet`             | Fact   | A model with no monitoring thresholds leaves the payload with no threshold breach element.                                                                            |
| `AScoreAtOrAboveItsThresholdBreachesAndBelowDoesNot`                | Theory | A score at or above its threshold breaches, and one below does not.                                                                                                   |
| `EachKindOfScoreIsReadFromItsOwnFacetAndAScoreNotComputedIsLeftOut` | Fact   | Exhaustive, Advanced Analytics and HTTP Adaptation scores are each read from their own element, and a score not computed or a suppressed HTTP Adaptation is left out. |
| `TwoScoresOfOneNameBreachWhenEitherDoes`                            | Fact   | Two scores of one name breach when either does.                                                                                                                       |

### MonitoringThresholdDerivationTests

`Jube.Test.Engine.EntityAnalysisModelManager.MonitoringThresholdDerivationTests` — 3 tests. Category: Unit.

| Test                                                  | Kind | Verifies                                                                               |
|-------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `EachModelOfEachSourceHasOneEntryUnderItsPayloadName` | Fact | Each model of each score source has one threshold entry under its name in the payload. |
| `AModelWithNoThresholdBreachesAtAHalf`                | Fact | A model with no threshold breaches at 0.5.                                             |
| `NoModelsGiveNoThresholds`                            | Fact | No models give no thresholds.                                                          |

### ActivationRuleProcessExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ActivationRuleProcessExtensionsTests` — 16 tests. Category: Unit.

| Test                                                                                       | Kind   | Verifies                                                                                                                    |
|--------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------|
| `AMatchingRuleWithAProcessQueuesOneProcessCarryingTheRuleModelEntryAndFinalElevationAsync` | Fact   | A matching rule with a process queues one process carrying the rule, the model, the entry and the final response elevation. |
| `AForcedRuleQueuesAProcessMarkedAsForcedAsync`                                             | Fact   | A forced rule queues a process marked as forced.                                                                            |
| `TheFinalElevationIsTheHighestAcrossAllRulesNotTheElevationAtTheTimeOfTheMatchAsync`       | Fact   | The final elevation is the highest across all rules, not the elevation at the time of the match.                            |
| `ARuleWithoutTheSwitchOrWithABlankKeyQueuesNothingAsync`                                   | Theory | A rule without the switch or with a blank key queues nothing.                                                               |
| `AShadowRuleNeverQueuesAProcessAsync`                                                      | Fact   | A shadow rule never queues a process.                                                                                       |
| `ASuppressedRuleQueuesNothingAsync`                                                        | Fact   | A suppressed rule queues nothing.                                                                                           |
| `AReprocessingRunQueuesNothingAsync`                                                       | Fact   | A reprocessing run queues nothing.                                                                                          |
| `ADisabledProcessAppSettingQueuesNothingAsync`                                             | Theory | A disabled or empty Enable Process app setting queues nothing.                                                              |
| `ASecondInvokeOfTheSameEntryFailsTheIdempotencyClaimAndQueuesNothingMoreAsync`             | Fact   | A second invoke of the same entry fails the idempotency claim and queues nothing more.                                      |
| `AClaimedIdempotencyEntryQueuesNothingEvenForTheFirstInvokeInThisProcessAsync`             | Fact   | An idempotency entry already claimed queues nothing, even for the first invoke in this process.                             |
| `TheAmqpBranchPublishesTheProcessToTheJubeProcessesQueueAsync`                             | Fact   | The AMQP branch publishes the process to the jubeProcesses queue instead of queueing it in memory.                          |
| `AFailureQueueingAProcessIsLoggedAndNeverBreaksTheInvokeAsync`                             | Fact   | A failure queueing a process is logged and never breaks the invoke.                                                         |
| `AnEventMethodCanVetoTheProcessOfAnActivationRuleAsync`                                    | Fact   | An event method can veto the process of an activation rule.                                                                 |
| `AnEventMethodThatDoesNotVetoLeavesTheProcessQueuedAsync`                                  | Fact   | An event method that does not veto leaves the process queued.                                                               |
| `AReleasedClaimLetsARetryOfTheSameEntryQueueItsProcessAgainAsync`                          | Fact   | A released claim lets a retry of the same entry queue its process again.                                                    |
| `WithoutActivationRuleIdempotencyNothingIsClaimedAsync`                                    | Fact   | Without activation rule idempotency nothing is claimed.                                                                     |

### ActivationRuleTtlCounterExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ActivationRuleTtlCounterExtensionsTests` — 19 tests. Category: Unit.

| Test                                                                                     | Kind   | Verifies                                                                                                |
|------------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------|
| `DoesNothingWhenTheRuleHasTtlCounterDisabledAsync`                                       | Fact   | Does nothing when the rule has ttl counter disabled.                                                    |
| `DoesNothingWhenThisIsAReprocessingRunAsync`                                             | Fact   | Does nothing when this is a reprocessing run.                                                           |
| `DoesNothingWhenNoModelMatchesTheTargetModelGuidAsync`                                   | Fact   | Does nothing when no model matches the target model guid.                                               |
| `DoesNothingWhenTheModelHasNoCounterMatchingTheCounterGuidAsync`                         | Fact   | Does nothing when the model has no counter matching the counter guid.                                   |
| `DoesNothingWhenThePayloadHasNoValueForTheCountersDataNameAsync`                         | Fact   | Does nothing when the payload has no value for the counters data name.                                  |
| `DoesNothingWhenTheTargetModelHasTtlCounterStorageDisabledAsync`                         | Fact   | Does nothing when the target model has ttl counter storage disabled.                                    |
| `IncrementsByOneAndAddsANewEntryWhenSumIsNotEnabledAndTheCounterHasNoExistingValueAsync` | Fact   | Increments by one and adds a new entry when sum is not enabled and the counter has no existing value.   |
| `AccumulatesTheExistingInMemoryCounterValueWhenIncrementedTwiceAsync`                    | Fact   | Accumulates the existing in memory counter value when incremented twice.                                |
| `SumsThePayloadValueWhenEnableSumIsSetOnTheCounterAsync`                                 | Fact   | Sums the payload value when enable sum is set on the counter.                                           |
| `WritesAnUpsertEntryToTheCacheWhenTheCounterDoesNotLiveForeverAsync`                     | Fact   | Writes an upsert entry to the cache when the counter does not live forever.                             |
| `DoesNotWriteAnUpsertEntryWhenTheCounterLivesForeverAsync`                               | Fact   | Does not write an upsert entry when the counter lives forever.                                          |
| `SkipsTheIdempotencyCacheEntirelyWhenActivationRuleIdempotencyIsDisabledAsync`           | Fact   | Skips the idempotency cache entirely when activation rule idempotency is disabled.                      |
| `DoesNotIncrementWhenIdempotencyIsEnabledAndTheClaimHasAlreadyBeenTakenAsync`            | Fact   | Does not increment when idempotency is enabled and the claim has already been taken.                    |
| `ClaimsIdempotencyUnderTheCounterKeyWithTheEntryGuidAsTheMemberAsync`                    | Fact   | Idempotency claim is keyed by counter guid with the entry guid as set member, so cleanup can remove it. |
| `DoesNotIncrementOrClaimIdempotencyForANegativeOrNonFiniteSumValueAsync`                 | Theory | A negative or non-finite sum value is neither counted nor claimed.                                      |
| `IncrementsTheCounterUnderTheTargetModelGuidSoTheOwningModelReadsItAsync`                | Fact   | The live counter is keyed by the target model guid.                                                     |
| `StillIncrementsTheInMemoryCounterWhenTheBackgroundCacheWriteFailsAsync`                 | Fact   | Still increments the in memory counter when the background cache write fails.                           |
| `AnEventMethodCanChangeTheAmountATtlCounterIsIncrementedByAsync`                         | Fact   | An event method can change the amount a ttl counter is incremented by.                                  |
| `AnEventMethodCanVetoTheIncrementOfATtlCounterAsync`                                     | Fact   | An event method can veto the increment of a ttl counter.                                                |

### ActivationRulesHelperExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ActivationRulesHelperExtensionsTests` — 47 tests. Category: Unit.

| Test                                                                                           | Kind   | Verifies                                                                                                      |
|------------------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------|
| `ActivationRuleGetOverridesDoesNotLetAModelLevelForceReachARuleThatIsNotEnabledForForce`       | Fact   | A model level Force does not reach a rule without Enable Force.                                               |
| `ActivationRuleGetOverridesDoesNotLetAModelLevelOverrideReachARuleBoundToAnotherOverrideKey`   | Fact   | A model level override does not reach a rule bound to another Override Key.                                   |
| `ActivationRuleGetOverridesDoesNotLetAModelLevelOverrideReachARuleThatIsNotEnabledForOverride` | Fact   | A model level override does not reach a rule without Enable Override.                                         |
| `ActivationRuleFinishResponseElevationIncrementsCounterWhenElevationIsPositive`                | Fact   | Activation rule finish response elevation increments counter when elevation is positive.                      |
| `ActivationRuleFinishResponseElevationDoesNotIncrementCounterWhenElevationIsZeroOrNegative`    | Theory | Activation rule finish response elevation does not increment counter when elevation is zero or negative.      |
| `ActivationRuleResponseElevationAddToCountersIncrementsAndJournalsWhenElevationIsPositive`     | Fact   | Activation rule response elevation add to counters increments and journals when elevation is positive.        |
| `ActivationRuleResponseElevationAddToCountersDoesNothingWhenElevationIsZero`                   | Fact   | Activation rule response elevation add to counters does nothing when elevation is zero.                       |
| `CheckSuppressedResponseElevationIsFalseWhenTheLimitIsNotEnabled`                              | Fact   | With the limit switched off the suppression check is false whatever the queue holds.                          |
| `CheckSuppressedResponseElevationIsFalseWhileTheQueueIsUnderTheThreshold`                      | Fact   | The suppression check is false while the queue is under the threshold.                                        |
| `CheckSuppressedResponseElevationIsTrueOnceTheQueueReachesTheThreshold`                        | Fact   | The suppression check is true once the queue reaches the threshold.                                           |
| `CheckSuppressedResponseElevationDoesNotReadTheFrequencyLimitStatistic`                        | Fact   | The suppression check does not read the frequency limit statistic.                                            |
| `CheckSuppressedResponseElevationIsTrueForEveryTransactionWhenTheThresholdIsZero`              | Fact   | A threshold of zero makes the suppression check true for every transaction.                                   |
| `UpdateContextStateWithActivationRulesOutcomeSetsAllThreeFieldsOnThePayload`                   | Fact   | Update context state with activation rules outcome sets all three fields on the payload.                      |
| `UpdateContextStateWithActivationRulesOutcomeAllowsANullPrevailingId`                          | Fact   | Update context state with activation rules outcome allows a null prevailing id.                               |
| `ProcessResponseElevationDoesNothingWhenSuppressed`                                            | Fact   | Process response elevation does nothing when suppressed.                                                      |
| `ProcessResponseElevationDoesNothingWhenResponseElevationIsDisabledOnTheRule`                  | Fact   | Process response elevation does nothing when response elevation is disabled on the rule.                      |
| `ProcessResponseElevationDoesNothingWhenTheRulesElevationDoesNotExceedTheCurrentHighWaterMark` | Fact   | Process response elevation does nothing when the rules elevation does not exceed the current high water mark. |
| `ProcessResponseElevationRaisesTheHighWaterMarkAndCarriesTheValueForwardWithinAllLimits`       | Fact   | Process response elevation raises the high water mark and carries the value forward within all limits.        |
| `ProcessResponseElevationTruncatesToTheModelsMaxResponseElevationAndIncrementsThatCounter`     | Fact   | Process response elevation truncates to the models max response elevation and increments that counter.        |
| `ProcessResponseElevationTruncatedByTheGatewayCountsOnlyTheGatewayCounter`             | Fact   | Process response elevation truncates to the gateways response elevation limit and increments that counter.    |
| `ProcessResponseElevationCopiesContentRedirectAndColoursFromTheRule`                           | Fact   | Process response elevation copies content redirect and colours from the rule.                                 |
| `ProcessResponseElevationDoesNotAddToTheResponseElevationLimitQueue`                           | Fact   | Processing the elevation of a rule adds nothing to the limit queue.                                           |
| `ActivationRuleResponseElevationAddToCountersAddsOneLimitEntryWhenTheLimitIsEnabled`           | Fact   | An elevated transaction adds one entry to the limit queue when the limit is enabled.                          |
| `ActivationRuleResponseElevationAddToCountersAddsNoLimitEntryWhenTheLimitIsNotEnabled`         | Fact   | An elevated transaction adds no limit entry when the limit is not enabled.                                    |
| `ActivationRuleResponseElevationAddToCountersAddsNoLimitEntryWhenElevationIsZero`              | Fact   | A transaction with no elevation adds no limit entry.                                                          |
| `ActivationRuleCountsAndArchiveHighWatermarkDoesNothingWhenSuppressed`                         | Fact   | Activation rule counts and archive high watermark does nothing when suppressed.                               |
| `ActivationRuleCountsAndArchiveHighWatermarkIncrementsCountAndSetsPrevailingWhenVisible`       | Fact   | Activation rule counts and archive high watermark increments count and sets prevailing when visible.          |
| `ActivationRuleCountsAndArchiveHighWatermarkDoesNotIncrementCountWhenNotVisible`               | Fact   | Activation rule counts and archive high watermark does not increment count when not visible.                  |
| `ActivationRuleCountsAndArchiveHighWatermarkAccumulatesAcrossMultipleVisibleRules`             | Fact   | Activation rule counts and archive high watermark accumulates across multiple visible rules.                  |
| `ActivationRuleGetOverridesIgnoresARuleThatIsNotEnabledForOverride`                            | Fact   | Activation rule get overrides ignores a rule that is not enabled for override.                                |
| `ActivationRuleGetOverridesIgnoresAForceOnARuleThatIsNotEnabledForForce`                       | Fact   | Activation rule get overrides ignores a force on a rule that is not enabled for force.                        |
| `ActivationRuleGetOverridesStillSuppressesARuleThatIsNotEnabledForForce`                       | Fact   | Activation rule get overrides still suppresses a rule that is not enabled for force.                          |
| `ActivationRuleGetOverridesIgnoresARuleBoundToADifferentOverrideKey`                           | Fact   | Activation rule get overrides ignores a rule bound to a different override key.                               |
| `ActivationRuleGetOverridesHonoursARuleBoundToItsOwnOverrideKey`                               | Fact   | Activation rule get overrides honours a rule bound to its own override key.                                   |
| `ActivationRuleGetOverridesIgnoresARuleTheModelDoesNotHave`                                    | Fact   | Activation rule get overrides ignores a rule the model does not have.                                         |
| `ActivationRuleGetOverridesReturnsNoOverridesWhenNoOverrideXPathsAreConfigured`                | Fact   | Activation rule get overrides returns no overrides when no override x paths are configured.                   |
| `ActivationRuleGetOverridesReturnsNoOverridesWhenTheOverrideKeyIsNotInThePayload`              | Fact   | Activation rule get overrides returns no overrides when the override key is not in the payload.               |
| `ActivationRuleGetOverridesSuppressesAllActivationRulesWhenTheValueIsOverridden`               | Fact   | Activation rule get overrides suppresses all activation rules when the value is overridden.                   |
| `ActivationRuleGetOverridesStaysSuppressedWhenALaterKeyIsNotSuppressed`                        | Fact   | Activation rule get overrides stays suppressed when a later key is not suppressed.                            |
| `ActivationRuleGetOverridesIsSuppressedWhenOnlyALaterKeyIsSuppressed`                          | Fact   | Activation rule get overrides is suppressed when only a later key is suppressed.                              |
| `ActivationRuleGetOverridesIsNotSuppressedWhenNoKeyIsSuppressed`                               | Fact   | Activation rule get overrides is not suppressed when no key is suppressed.                                    |
| `ActivationRuleGetOverridesUnionsActivationRuleOverridesAcrossKeys`                            | Fact   | Activation rule get overrides unions activation rule overrides across keys.                                   |
| `ActivationRuleGetOverridesLetsForceWinOverSuppressAcrossKeys`                                 | Fact   | Activation rule get overrides lets force win over suppress across keys.                                       |
| `ActivationRuleGetOverridesLetsForceWinOverAnAllActivationRulesSuppress`                       | Fact   | Activation rule get overrides lets force win over an all activation rules suppress.                           |
| `ActivationRuleGetOverridesFallsBackToTheAllActivationRulesOverride`                           | Fact   | Activation rule get overrides falls back to the all activation rules override.                                |
| `ActivationRuleGetOverridesIgnoresXPathsThatDoNotHaveOverrideEnabled`                          | Fact   | Activation rule get overrides ignores x paths that do not have override enabled.                              |
| `ActivationRuleGetOverridesDoesNotThrowWhenDependenciesHaveNotSynchronised`                    | Fact   | Activation rule get overrides does not throw when dependencies have not synchronised.                         |

### DictionaryKvpExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.DictionaryKvpExtensionsTests` — 8 tests. Category: Unit.

| Test                                                                         | Kind | Verifies                                                                                 |
|------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `ResolvesTheConfiguredValueFromThePayloadIntoTheDictionaryCache`             | Fact | Resolves the configured value from the payload into the dictionary cache.                |
| `FieldNamesAreMatchedAgainstDataNameNotTheDictionarysOwnName`                | Fact | Field names are matched against data name not the dictionarys own name.                  |
| `AKeyNotPresentInTheLookupTableResolvesToZero`                               | Fact | A key not present in the lookup table resolves to zero.                                  |
| `AFieldMissingFromThePayloadResolvesToZero`                                  | Fact | A field missing from the payload resolves to zero.                                       |
| `DoesNotOverwriteAnAlreadyResolvedValueForTheSameDictionaryName`             | Fact | Does not overwrite an already resolved value for the same dictionary name.               |
| `MultipleDictionariesMappedToTheSameFieldAreAllResolvedIndependently`        | Fact | Multiple dictionaries mapped to the same field are all resolved independently.           |
| `ADictionaryMappedToADifferentFieldIsUnaffectedByAnUnrelatedFieldResolution` | Fact | A dictionary mapped to a different field is unaffected by an unrelated field resolution. |
| `WithNoKvpDictionariesConfiguredNothingThrowsAndTheDictionaryStaysEmpty`     | Fact | With no kvp dictionaries configured nothing throws and the dictionary stays empty.       |

### EntityAnalysisModelInvokeSamplingTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvokeSamplingTests` — 8 tests. Category: Unit.

| Test                                                                                         | Kind | Verifies                                                                                                     |
|----------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------|
| `WhenEnableSamplingIsOffEveryInvocationIsSampledRegardlessOfTheRandomDraw`                   | Fact | When enable sampling is off every invocation is sampled regardless of the random draw.                       |
| `WhenEnableSamplingIsOnAndTheDrawIsBelowThePercentageThresholdItIsSampled`                   | Fact | When enable sampling is on and the draw is below the percentage threshold it is sampled.                     |
| `WhenEnableSamplingIsOnAndTheDrawIsAboveThePercentageThresholdItIsNotSampled`                | Fact | When enable sampling is on and the draw is above the percentage threshold it is not sampled.                 |
| `WhenEnableSamplingIsOnAndSamplePercentageIsZeroNoDrawEverPasses`                            | Fact | When enable sampling is on and sample percentage is zero no draw ever passes.                                |
| `WhenEnableSamplingIsOnAndSamplePercentageIsOneHundredEveryDrawPasses`                       | Fact | When enable sampling is on and sample percentage is one hundred every draw passes.                           |
| `IsSampledOnThePayloadAlwaysMirrorsContextLogSampledExactly`                                 | Fact | Is sampled on the payload always mirrors context log sampled exactly.                                        |
| `WhenEnableLogsInfoIsOffEveryInvocationIsSampledEvenWithAStaleLowSamplePercentageConfigured` | Fact | When enable logs info is off every invocation is sampled even with a stale low sample percentage configured. |
| `WhenEnableLogsInfoIsOnSamplingStillThrottlesAsBefore`                                       | Fact | When enable logs info is on sampling still throttles as before.                                              |

### ExecuteAbstractionRulesWithoutSearchKeysExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ExecuteAbstractionRulesWithoutSearchKeysExtensionsTests` — 12 tests.
Category: Unit.

| Test                                                                        | Kind | Verifies                                                                            |
|-----------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `ARuleThatMatchesAddsOneToTheAbstractionDictionaryAsync`                    | Fact | A rule that matches adds one to the abstraction dictionary.                         |
| `ARuleThatDoesNotMatchAddsZeroToTheAbstractionDictionaryAsync`              | Fact | A rule that does not match adds zero to the abstraction dictionary.                 |
| `ARuleFlaggedAsSearchIsSkippedEntirelyByThisExtensionAsync`                 | Fact | A rule flagged as search is skipped entirely by this extension.                     |
| `MultipleNonSearchRulesAllRunIndependentlyAsync`                            | Fact | Multiple non search rules all run independently.                                    |
| `AnExceptionThrownByARuleIsCaughtAndSubsequentRulesStillRunAsync`           | Fact | An exception thrown by a rule is caught and subsequent rules still run.             |
| `AReportTableRuleAddsAnArchiveKeyWithTheAbstractionValueAsync`              | Fact | A report table rule adds an archive key with the abstraction value.                 |
| `ARuleWithoutReportTableDoesNotAddAnArchiveKeyAsync`                        | Fact | A rule without report table does not add an archive key.                            |
| `WhenSampledTheStageTimingRecordsOneItemPerNonSearchRuleAsync`              | Fact | When sampled the stage timing records one item per non search rule.                 |
| `WhenNotSampledNoStageTimingIsBuiltButBusinessLogicStillRunsAsync`          | Fact | When not sampled no stage timing is built but business logic still runs.            |
| `WithNoRulesConfiguredNothingThrowsAndAbstractionStaysEmptyAsync`           | Fact | With no rules configured nothing throws and abstraction stays empty.                |
| `AnEventMethodCanReplaceTheValueOfAnAbstractionRuleAsync`                   | Fact | An event method can replace the value of an abstraction rule.                       |
| `AnEventMethodCanSupplyTheValueSoThatTheAbstractionRuleIsNotEvaluatedAsync` | Fact | An event method can supply the value so that the abstraction rule is not evaluated. |

### ExecuteCacheEntriesExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ExecuteCacheEntriesExtensionsTests` — 16 tests. Category: Unit.

| Test                                                                                                    | Kind | Verifies                                                                                                                   |
|---------------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------|
| `InsertOrReplaceCacheEntriesQueuesNothingWhenCacheIsDisabled`                                           | Fact | Insert or replace cache entries queues nothing when cache is disabled.                                                     |
| `InsertOrReplaceCacheEntriesQueuesAnInsertAndWritesToPayloadWhenNotReprocessingAsync`                   | Fact | Insert or replace cache entries queues an insert and writes to payload when not reprocessing.                              |
| `ExecuteCacheDbStorageWritesNothingWhenReprocessingAsync`                                               | Fact | Execute cache db storage writes nothing when reprocessing.                                                                 |
| `ParseToReducedInternedPayloadAlwaysIncludesTheReferenceDateAtIndexMinusOne`                            | Fact | Parse to reduced interned payload always includes the reference date at index minus one.                                   |
| `ParseToReducedInternedPayloadExcludesAnInlineScriptAttributeWithNoCacheIndexId`                        | Fact | Parse to reduced interned payload excludes an inline script attribute with no cache index id.                              |
| `ParseToReducedInternedPayloadExcludesAnInlineScriptAttributeWhosePayloadKeyIsMissing`                  | Fact | Parse to reduced interned payload excludes an inline script attribute whose payload key is missing.                        |
| `ParseToReducedInternedPayloadIncludesACachedRequestXPathValueWhenCacheIsTrueAndPayloadHasIt`           | Fact | Parse to reduced interned payload includes a cached request x path value when cache is true and payload has it.            |
| `ParseToReducedInternedPayloadExcludesARequestXPathWithCacheFalse`                                      | Fact | Parse to reduced interned payload excludes a request x path with cache false.                                              |
| `ParseToReducedInternedPayloadExcludesAPayloadEntryNotConfiguredForCachingAtAll`                        | Fact | Parse to reduced interned payload excludes a payload entry not configured for caching at all.                              |
| `UpsertCachePayloadLatestWritesTheMatchingPayloadValueForEachSearchKeyAsync`                            | Fact | Upsert cache payload latest writes the matching payload value for each search key.                                         |
| `UpsertCachePayloadLatestStillQueuesAnUpsertWithAnEmptyValueWhenThePayloadHasNoMatchAsync`              | Fact | Upsert cache payload latest still queues an upsert with an empty value when the payload has no match.                      |
| `UpsertCachePayloadLatestHandlesMultipleSearchKeysIndependentlyAsync`                                   | Fact | Upsert cache payload latest handles multiple search keys independently.                                                    |
| `ExecuteCacheDbStorageRecordsStageTimingWhenLogSampledIsTrue`                                           | Fact | Execute cache db storage records stage timing when log sampled is true.                                                    |
| `ExecuteCacheDbStorageDoesNotRecordStageTimingWhenLogSampledIsFalse`                                    | Fact | Execute cache db storage does not record stage timing when log sampled is false.                                           |
| `ExecuteCacheDbStorageQueuesBothPayloadAndPayloadLatestWrites`                                          | Fact | Execute cache db storage queues both payload and payload latest writes.                                                    |
| `ParseToReducedInternedPayloadIncludesAnInlineScriptAttributeValueWhenCacheIndexIdIsSetAndPayloadHasIt` | Fact | Parse to reduced interned payload includes an inline script attribute value when cache index id is set and payload has it. |

### ExhaustiveAdaptationsExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ExhaustiveAdaptationsExtensionsTests` — 18 tests. Category: Unit.

| Test                                                                                           | Kind   | Verifies                                                                                                |
|------------------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------|
| `AddsTheRecalledScoreToTheExhaustiveAdaptationDictionaryUnderTheModelsNameAsync`               | Fact   | Adds the recalled score to the exhaustive adaptation dictionary under the models name.                  |
| `PayloadValuesAreExtractedAndPassedThroughTheNetworkWithZScoreAppliedAsync`                    | Fact   | Payload values are extracted and passed through the network with z score applied.                       |
| `EachNonPayloadProcessingTypeIsExtractedFromItsOwnDictionaryAndRecalledCorrectlyAsync`         | Theory | Each non payload processing type is extracted from its own dictionary and recalled correctly.           |
| `AnUnrecognisedProcessingTypeFallsBackToAbstractionAsync`                                      | Fact   | An unrecognised processing type falls back to abstraction.                                              |
| `AnAbstractionCalculationTrainedAsProcessingTypeSevenIsReadFromTheCalculationsNotTheMeanAsync` | Fact   | An abstraction calculation trained as processing type seven is read from the calculations not the mean. |
| `AnAbstractionRuleTrainedAsProcessingTypeSevenStillReadsTheAbstractionDictionaryAsync`         | Fact   | An abstraction rule trained as processing type seven still reads the abstraction dictionary.            |
| `AMissingValueFallsBackToTheVariablesConfiguredMeanAsync`                                      | Fact   | A missing value falls back to the variables configured mean.                                            |
| `ANameContainingADotUsesOnlyTheSegmentAfterTheFirstDotAsTheLookupKeyAsync`                     | Fact   | A name containing a dot uses only the segment after the first dot as the lookup key.                    |
| `NormalisationTypeTwoAppliesTheZScoreFormulaBeforeRecallAsync`                                 | Fact   | Normalisation type two applies the z score formula before recall.                                       |
| `AnExceptionDuringOneModelsRecallIsCaughtAndSubsequentModelsStillRunAsync`                     | Fact   | An exception during one models recall is caught and subsequent models still run.                        |
| `WhenSampledTheStageTimingRecordsOneItemPerModelAsync`                                         | Fact   | When sampled the stage timing records one item per model.                                               |
| `WhenNotSampledNoStageTimingIsBuiltButBusinessLogicStillRunsAsync`                             | Fact   | When not sampled no stage timing is built but business logic still runs.                                |
| `WithNoModelsConfiguredNothingThrowsAndTheDictionaryStaysEmptyAsync`                           | Fact   | With no models configured nothing throws and the dictionary stays empty.                                |
| `TheExplainabilityDetailCarriesTheSameValueAsTheScoreAndReconstructsTheRawOutputAsync`         | Fact   | The explainability detail carries the same value as the score and reconstructs the raw output.          |
| `AnUncalibratedModelReportsNotCalibratedAndAScoreSpaceContributionAsync`                       | Fact   | An uncalibrated model reports not calibrated and a score space contribution.                            |
| `ContributionSourceIsMappedFromTheVariablesProcessingTypeIdAsync`                              | Fact   | Contribution source is mapped from the variables processing type id.                                    |
| `AnEventMethodCanReplaceTheScoreOfAnExhaustiveModelAsync`                                      | Fact   | An event method can replace the score of an exhaustive model.                                           |
| `AnEventMethodCanSupplyTheScoreSoThatTheExhaustiveModelIsNotRecalledAsync`                     | Fact   | An event method can supply the score so that the exhaustive model is not recalled.                      |

### GatewayRulesExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.GatewayRulesExtensionsTests` — 16 tests. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                |
|--------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `ARuleThatMatchesSetsMatchedGatewayRuleAndTheResponseElevationLimitAsync`      | Fact | A rule that matches sets matched gateway rule and the response elevation limit.         |
| `ARuleThatDoesNotMatchLeavesMatchedGatewayRuleFalseAsync`                      | Fact | A rule that does not match leaves matched gateway rule false.                           |
| `ARuleIsSkippedEntirelyWhenTheRandomGatewaySampleIsAtOrAboveItsThresholdAsync` | Fact | A rule is skipped entirely when the random gateway sample is at or above its threshold. |
| `ARuleRunsWhenTheRandomGatewaySampleIsBelowItsThresholdAsync`                  | Fact | A rule runs when the random gateway sample is below its threshold.                      |
| `TheFirstMatchingRuleStopsEvaluationOfSubsequentRulesAsync`                    | Fact | The first matching rule stops evaluation of subsequent rules.                           |
| `ARuleThatDoesNotMatchAllowsTheNextRuleToStillBeEvaluatedAsync`                | Fact | A rule that does not match allows the next rule to still be evaluated.                  |
| `AnExceptionThrownByARuleIsCaughtAndSubsequentRulesStillRunAsync`              | Fact | An exception thrown by a rule is caught and subsequent rules still run.                 |
| `EvaluationCounterIncrementsForEveryRuleTestedRegardlessOfMatchAsync`          | Fact | Evaluation counter increments for every rule tested regardless of match.                |
| `ActivationCounterOnlyIncrementsWhenTheRuleActuallyMatchesAsync`               | Fact | Activation counter only increments when the rule actually matches.                      |
| `ModelInvokeGatewayCounterIncrementsOnTheModelWhenARuleMatchesAsync`           | Fact | Model invoke gateway counter increments on the model when a rule matches.               |
| `WhenSampledTheGatewayStageTimingIsPopulatedWithOneItemPerRuleTestedAsync`     | Fact | When sampled the gateway stage timing is populated with one item per rule tested.       |
| `WhenNotSampledNoStageTimingIsBuiltAtAllAsync`                                 | Fact | When not sampled no stage timing is built at all.                                       |
| `WithNoRulesConfiguredAtAllNothingMatchesAndNoExceptionIsThrownAsync`          | Fact | With no rules configured at all nothing matches and no exception is thrown.             |
| `AnEventMethodCanVetoAGatewayRuleThatMatchedAsync`                             | Fact | An event method can veto a gateway rule that matched.                                   |
| `AnEventMethodCanMatchAGatewayRuleThatDidNotAsync`                             | Fact | An event method can match a gateway rule that did not.                                  |
| `AnEventMethodCanSupplyTheOutcomeSoThatTheGatewayRuleIsNotEvaluatedAsync`      | Fact | An event method can supply the outcome so that the gateway rule is not evaluated.       |

### InlineFunctionsExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.InlineFunctionsExtensionsTests` — 15 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                               |
|---------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `AStringResultIsAddedToThePayloadAsync`                                         | Fact | A string result is added to the payload.                                               |
| `AnIntegerResultIsAddedToThePayloadAsync`                                       | Fact | An integer result is added to the payload.                                             |
| `ADoubleResultIsAddedToThePayloadAsync`                                         | Fact | A double result is added to the payload.                                               |
| `ABooleanResultIsAddedToThePayloadAsync`                                        | Fact | A boolean result is added to the payload.                                              |
| `ANullStringResultIsAddedToThePayloadAsNullRatherThanThrowingAsync`             | Fact | A null string result is added to the payload as null rather than throwing.             |
| `DoesNotOverwriteAnExistingPayloadValueWithTheSameNameAsync`                    | Fact | Does not overwrite an existing payload value with the same name.                       |
| `ReportTableAddsAStringArchiveKeyWithProcessingTypeThreeAsync`                  | Fact | Report table adds a string archive key with processing type three.                     |
| `ReportTableAddsADoubleArchiveKeyWithTheNumericValueAsync`                      | Fact | Report table adds a double archive key with the numeric value.                         |
| `WithoutReportTableNoArchiveKeyIsAddedAsync`                                    | Fact | Without report table no archive key is added.                                          |
| `AnExceptionThrownByTheRuleDelegateIsCaughtAndSubsequentFunctionsStillRunAsync` | Fact | An exception thrown by the rule delegate is caught and subsequent functions still run. |
| `WhenSampledTheStageTimingRecordsOneItemPerFunctionAsync`                       | Fact | When sampled the stage timing records one item per function.                           |
| `WhenNotSampledNoStageTimingIsBuiltButBusinessLogicStillRunsAsync`              | Fact | When not sampled no stage timing is built but business logic still runs.               |
| `WithNoFunctionsConfiguredNothingThrowsAndThePayloadStaysUntouchedAsync`        | Fact | With no functions configured nothing throws and the payload stays untouched.           |
| `AnEventMethodCanReplaceTheResultOfAnInlineFunctionAsync`                       | Fact | An event method can replace the result of an inline function.                          |
| `AnEventMethodCanSupplyTheResultSoThatTheInlineFunctionIsNotRunAsync`           | Fact | An event method can supply the result so that the inline function is not run.          |

### InlineScriptsExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.InlineScriptsExtensionsTests` — 15 tests. Category: Unit.

| Test                                                                                      | Kind | Verifies                                                                                         |
|-------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `AScriptWithNoPayloadEventIsNeverInvokedAsync`                                            | Fact | A script with no payload event is never invoked.                                                 |
| `AStringPropertyIsAddedToThePayloadAsync`                                                 | Fact | A string property is added to the payload.                                                       |
| `AnIntPropertyIsAddedToThePayloadAsync`                                                   | Fact | An int property is added to the payload.                                                         |
| `ADoublePropertyIsAddedToThePayloadAsync`                                                 | Fact | A double property is added to the payload.                                                       |
| `ANullPropertyValueIsSkippedAsync`                                                        | Fact | A null property value is skipped.                                                                |
| `AnUnsupportedPropertyTypeIsSkippedAsync`                                                 | Fact | An unsupported property type is skipped.                                                         |
| `ReportTableAddsAnArchiveKeyWithProcessingTypeOneAsync`                                   | Fact | Report table adds an archive key with processing type one.                                       |
| `WithoutReportTableNoArchiveKeyIsAddedAsync`                                              | Fact | Without report table no archive key is added.                                                    |
| `WhenExecuteAsyncDelegateReturnsFalsePropertiesAreNotProcessedAsync`                      | Fact | When execute async delegate returns false properties are not processed.                          |
| `AnExceptionThrownByTheExecuteDelegateIsCaughtAndSubsequentScriptsStillRunAsync`          | Fact | An exception thrown by the execute delegate is caught and subsequent scripts still run.          |
| `WhenTheExecuteDelegateThrowsPropertiesAreNotPopulatedFromThePossiblyBrokenInstanceAsync` | Fact | When the execute delegate throws properties are not populated from the possibly broken instance. |
| `WhenSampledTheStageTimingRecordsOneItemPerPayloadScriptAsync`                            | Fact | When sampled the stage timing records one item per payload script.                               |
| `WhenNotSampledNoStageTimingIsBuiltButBusinessLogicStillRunsAsync`                        | Fact | When not sampled no stage timing is built but business logic still runs.                         |
| `TheResponsePayloadJObjectIsClearedAfterExecutionAsync`                                   | Fact | The response payload j object is cleared after execution.                                        |
| `WithNoScriptsConfiguredNothingThrowsAsync`                                               | Fact | With no scripts configured nothing throws.                                                       |

### InlineScriptEventDiscoveryTests

`Jube.Test.Engine.InlineScriptEvents.InlineScriptEventDiscoveryTests` — 15 tests. Category: Unit.

| Test                                               | Kind | Verifies                                                     |
|----------------------------------------------------|------|--------------------------------------------------------------|
| `AMethodDecoratedWithAnEventAttributeBecomesAHook` | Fact | A method decorated with an event attribute becomes a hook.   |
| `OneClassCanCarryManyEventMethods`                 | Fact | One class can carry many event methods.                      |
| `AMethodTakingOnlyTheContextIsAccepted`            | Fact | A method taking only the context is accepted.                |
| `AMethodTakingTheBaseEventArgumentIsAccepted`      | Fact | A method taking the base event argument is accepted.         |
| `AMethodWithTheWrongArgumentTypeIsRefused`         | Fact | A method with the wrong argument type is refused.            |
| `AMethodThatDoesNotReturnTaskOfBoolIsRefused`      | Fact | A method that does not return task of bool is refused.       |
| `AGuidThatIsNotValidIsRefused`                     | Fact | A guid that is not valid is refused.                         |
| `AStageEventBeforeParseIsRefused`                  | Fact | A stage event before parse is refused.                       |
| `AStageEventThatNamesNoStageIsRefused`             | Fact | A stage event that names no stage is refused.                |
| `AnEventWithOnePhaseIgnoresThePhaseItWasGiven`     | Fact | An event with one phase ignores the phase it was given.      |
| `TheGuidNamePriorityAndStageAreCarriedOntoTheHook` | Fact | The guid name priority and stage are carried onto the hook.  |
| `AVisualBasicMethodCanCarryAnEvent`                | Fact | A visual basic method can carry an event.                    |
| `TheExistingEventsOnExecuteAsyncAreNotHooks`       | Fact | The existing events on execute async are not hooks.          |
| `ANewEventCanSitOnExecuteAsyncBesideAnExistingOne` | Fact | A new event can sit on execute async beside an existing one. |
| `EveryEventKindHasADescriptorAndAnAttribute`       | Fact | Every event kind has a descriptor and an attribute.          |

### InlineScriptEventDispatcherTests

`Jube.Test.Engine.InlineScriptEvents.InlineScriptEventDispatcherTests` — 20 tests. Category: Unit.

| Test                                                              | Kind   | Verifies                                                                 |
|-------------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `WithNoEventMethodsTheValueIsReturnedUnchangedAsync`              | Fact   | With no event methods the value is returned unchanged.                   |
| `AMethodReturningTrueAppliesItsValueAsync`                        | Fact   | A method returning true applies its value.                               |
| `AMethodReturningFalseLeavesTheValueAndCancelAsTheyWereAsync`     | Fact   | A method returning false leaves the value and cancel as they were.       |
| `AMethodThatThrowsLeavesTheValueAndTheNextMethodStillRunsAsync`   | Fact   | A method that throws leaves the value and the next method still runs.    |
| `MethodsRunInPriorityOrderThenInTheOrderOfRegistrationAsync`      | Fact   | Methods run in priority order then in the order of registration.         |
| `AMethodNamedForAnotherItemIsNotRunAsync`                         | Fact   | A method named for another item is not run.                              |
| `AMethodWithAGuidOnlyRunsForThatGuidAsync`                        | Fact   | A method with a guid only runs for that guid.                            |
| `TheMethodIsToldWhichItemItRunsForAsync`                          | Fact   | The method is told which item it runs for.                               |
| `CancelIsCarriedToTheOutcomeAsync`                                | Fact   | Cancel is carried to the outcome.                                        |
| `PropertiesAreAddedToThePayloadOnTheRequestThreadAsync`           | Fact   | Properties are added to the payload on the request thread.               |
| `PropertiesAreNotAddedToThePayloadWhenTheMethodReturnsFalseAsync` | Fact   | Properties are not added to the payload when the method returns false.   |
| `EventsRaisedInsideTheParallelReadStagesDoNotExtractProperties`   | Theory | Events raised inside the parallel read stages do not extract properties. |
| `PropertiesAreNotAddedToThePayloadInsideAParallelReadStageAsync`  | Fact   | Properties are not added to the payload inside a parallel read stage.    |
| `TheSwitchInTheEnvironmentStopsEveryMethodAsync`                  | Fact   | The switch in the environment stops every method.                        |
| `EachMethodIsTimedOnASampledInvocationAsync`                      | Fact   | Each method is timed on a sampled invocation.                            |
| `NoTimingIsKeptOnAnInvocationThatIsNotSampledAsync`               | Fact   | No timing is kept on an invocation that is not sampled.                  |
| `AStageMethodCanSkipAStageThatMayBeSkippedAsync`                  | Fact   | A stage method can skip a stage that may be skipped.                     |
| `ARequestToSkipAStageThatCannotBeSkippedIsIgnoredAsync`           | Fact   | A request to skip a stage that cannot be skipped is ignored.             |
| `TheBagCarriesStateFromOneMethodToAnotherAsync`                   | Fact   | The bag carries state from one method to another.                        |
| `AMutationOfAReferenceValueIsTheScriptsToUndoAsync`               | Fact   | A mutation of a reference value is the scripts to undo.                  |

### InlineScriptEventPipelineTests

`Jube.Test.Engine.InlineScriptEvents.InlineScriptEventPipelineTests` — 10 tests. Category: Unit.

| Test                                                              | Kind | Verifies                                                              |
|-------------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `AnInvocationWithNoEventMethodsRunsToAResponseAsync`              | Fact | An invocation with no event methods runs to a response.               |
| `ARequestEventMethodCanReplaceTheBodyBeforeItIsParsedAsync`       | Fact | A request event method can replace the body before it is parsed.      |
| `AStageMethodRunsAfterParseAndCanChangeThePayloadAsync`           | Fact | A stage method runs after parse and can change the payload.           |
| `AStageMethodCanSkipAStageAsync`                                  | Fact | A stage method can skip a stage.                                      |
| `AStageMethodThatSkipsTheGatewayCanDecideTheMatchItselfAsync`     | Fact | A stage method that skips the gateway can decide the match itself.    |
| `EveryStageRaisesItsEventsInPipelineOrderAsync`                   | Fact | Every stage raises its events in pipeline order.                      |
| `APropertySetBeforeTheResponseIsWrittenReachesTheArchiveAsync`    | Fact | A property set before the response is written reaches the archive.    |
| `ARequestToSkipTheWritingOfTheResponseIsIgnoredAsync`             | Fact | A request to skip the writing of the response is ignored.             |
| `AnErrorEventMethodSeesTheExceptionThatStoppedTheInvocationAsync` | Fact | An error event method sees the exception that stopped the invocation. |
| `AnEventMethodThatThrowsDoesNotStopTheInvocationAsync`            | Fact | An event method that throws does not stop the invocation.             |

### IterateActivationRulesExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.IterateActivationRulesExtensionsTests` — 44 tests. Category: Unit.

| Test                                                                                        | Kind | Verifies                                                                                                                                                                                                                  |
|---------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ReturnsZeroCountAndNoCaseWhenThereAreNoActivationRulesAsync`                               | Fact | Returns zero count and no case when there are no activation rules.                                                                                                                                                        |
| `ARuleThatDoesNotMatchIsNotAddedToActivationsAndDoesNotCountAsync`                          | Fact | A rule that does not match is not added to activations and does not count.                                                                                                                                                |
| `AMatchedVisibleRuleIsAddedToActivationsAndBecomesPrevailingAsync`                          | Fact | A matched visible rule is added to activations and becomes prevailing.                                                                                                                                                    |
| `AMatchedButNotVisibleRuleIsAddedToActivationsButDoesNotCountOrBecomePrevailingAsync`       | Fact | A matched but not visible rule is added to activations but does not count or become prevailing.                                                                                                                           |
| `TheLastMatchedVisibleRuleInIterationOrderBecomesPrevailingAsync`                           | Fact | The last matched visible rule in iteration order becomes prevailing.                                                                                                                                                      |
| `ARuleThatFailsActivationSamplingIsSkippedEntirelyAsync`                                    | Fact | A rule that fails activation sampling is skipped entirely.                                                                                                                                                                |
| `AForceOverrideActivatesARuleThatWouldNotOtherwiseMatchAsync`                               | Fact | A force override activates a rule that would not otherwise match.                                                                                                                                                         |
| `AForceOverrideBypassesActivationSamplingAsync`                                             | Fact | A force override bypasses activation sampling.                                                                                                                                                                            |
| `AForceOverrideOnlyAppliesToTheRuleItIsBoundToAsync`                                        | Fact | A force override only applies to the rule it is bound to.                                                                                                                                                                 |
| `AForcedActivationIsMarkedForcedOnThePayloadAndCountedSeparatelyAsync`                      | Fact | A forced activation is marked forced on the payload and counted separately.                                                                                                                                               |
| `AGenuineMatchIsNotMarkedForcedAndDoesNotRaiseTheForcedCounterAsync`                        | Fact | A genuine match is not marked forced and does not raise the forced counter.                                                                                                                                               |
| `ARuleSuppressedAtTheModelLevelIsStillEvaluatedButNotCountedTowardsPrevailingAsync`         | Fact | A rule suppressed at the model level is still evaluated but not counted towards prevailing.                                                                                                                               |
| `ARuleSuppressedAtTheRuleLevelViaAnotherModelsOverrideListIsNotCountedAsync`                | Fact | A rule suppressed at the rule level via another models override list is not counted.                                                                                                                                      |
| `ARuleNotFlaggedForReprocessingWithNoArchivedOutcomeStaysAbsentDuringAReprocessingRunAsync` | Fact | A rule not flagged for reprocessing that has no archived outcome is not evaluated and stays absent during a reprocessing run.                                                                                             |
| `ARuleNotFlaggedForReprocessingKeepsItsArchivedActivationAndIsNotEvaluatedAsync`            | Fact | A rule not flagged for reprocessing keeps the activation the archived transaction lists for it without being evaluated, is counted and prevailing, and with no known change date keeps the archived elevation as a floor. |
| `AnUnflaggedRuleUnchangedSinceItWasArchivedContributesItsOwnElevationAsync`                 | Fact | An unflagged rule not changed since the transaction was archived contributes its own elevation and content to the recomputed response elevation.                                                                          |
| `AnArchivedActivationOfARuleNoLongerActiveIsKeptAsAFloorAsync`                              | Fact | An archived activation of a rule that is no longer active is kept, counted, restores the archived prevailing rule and keeps the archived elevation as a floor.                                                            |
| `KeptOnlyEvaluatesNoFlaggedRuleButStillKeepsTheUnflaggedOutcomeAsync`                       | Fact | With the evaluation of the rules cancelled for a replay, no flagged rule is evaluated and the outcome of an unflagged rule is still kept.                                                                                 |
| `AddsAnArchiveKeyWhenReportTableIsEnabledOnAMatchedRuleAsync`                               | Fact | Adds an archive key when report table is enabled on a matched rule.                                                                                                                                                       |
| `DoesNotAddAnArchiveKeyWhenReportTableIsDisabledAsync`                                      | Fact | Does not add an archive key when report table is disabled.                                                                                                                                                                |
| `TwoRulesSharingTheSameNameOnlyRecordTheFirstMatchAsync`                                    | Fact | Two rules sharing the same name only record the first match.                                                                                                                                                              |
| `AnInlineScriptOverrideCanFlipANonMatchingRuleToMatchedAsync`                               | Fact | An inline script override can flip a non matching rule to matched.                                                                                                                                                        |
| `AnInlineScriptThatReturnsFalseDoesNotFlipAMatchAsync`                                      | Fact | An inline script that returns false does not flip a match.                                                                                                                                                                |
| `OnlyTheFirstMatchedRuleWithCaseWorkflowEnabledCreatesACaseAsync`                           | Fact | Only the first matched rule with case workflow enabled creates a case.                                                                                                                                                    |
| `AReprocessingEligibleRuleDoesNotCreateACaseDuringAReprocessingRunAsync`                    | Fact | A reprocessing eligible rule does not create a case during a reprocessing run.                                                                                                                                            |
| `ATtlCounterIsStillIncrementedForAMatchedRuleEvenWhenSuppressedAtTheModelLevelAsync`        | Fact | A ttl counter is still incremented for a matched rule even when suppressed at the model level.                                                                                                                            |
| `ARuleThatThrowsDuringProcessingIsLoggedAndDoesNotStopSubsequentRulesAsync`                 | Fact | A rule that throws during processing is logged and does not stop subsequent rules.                                                                                                                                        |
| `EveryEvaluatedRuleGetsATimingEntryWithRuleDurationAsync`                                   | Fact | Every evaluated rule gets a timing entry with rule duration.                                                                                                                                                              |
| `AMatchedShadowRuleIsRecordedAsShadowAndNotAddedToActivationsAsync`                         | Fact | A matched shadow rule is recorded under shadow activation and not added to activations.                                                                                                                                   |
| `AMatchedShadowRuleDoesNotCountBecomePrevailingOrCreateACaseAsync`                          | Fact | A matched shadow rule does not count, become prevailing or create a case.                                                                                                                                                 |
| `AMatchedShadowRuleWithAReportTableWritesNoArchiveKeyAsync`                                 | Fact | A matched shadow rule with a report table writes no archive key.                                                                                                                                                          |
| `AShadowRuleThatDoesNotMatchRecordsNothingAsync`                                            | Fact | A shadow rule that does not match records nothing.                                                                                                                                                                        |
| `ANonShadowRuleIsNeverRecordedAsShadowAsync`                                                | Fact | A non-shadow rule is never recorded as shadow.                                                                                                                                                                            |
| `ALiveAndAShadowRuleTogetherKeepTheirOutcomesSeparateAsync`                                 | Fact | A live and a shadow rule together keep their outcomes separate.                                                                                                                                                           |
| `AnEventMethodCanVetoAnActivationRuleThatMatchedAsync`                                      | Fact | An event method can veto an activation rule that matched.                                                                                                                                                                 |
| `AnEventMethodCanSupplyTheOutcomeSoThatTheActivationRuleIsNotEvaluatedAsync`                | Fact | An event method can supply the outcome so that the activation rule is not evaluated.                                                                                                                                      |
| `AnEventMethodCanReshapeTheResponseElevationOfAnActivationRuleAsync`                        | Fact | An event method can reshape the response elevation of an activation rule.                                                                                                                                                 |
| `AnEventMethodIsOnlyCalledForTheResponseElevationOfARuleThatAppliesOneAsync`                | Fact | An event method is only called for the response elevation of a rule that applies one.                                                                                                                                     |
| `AnEventMethodCanChangeTheKeyOfTheCaseOfAnActivationRuleAsync`                              | Fact | An event method can change the key of the case of an activation rule.                                                                                                                                                     |
| `AnEventMethodCanVetoTheCaseOfAnActivationRuleAsync`                                        | Fact | An event method can veto the case of an activation rule.                                                                                                                                                                  |
| `ATransactionUnderTheResponseElevationLimitIsElevatedAndCountedAsync`                       | Fact | A transaction under the response elevation limit is elevated and counted.                                                                                                                                                 |
| `ATransactionAtTheResponseElevationLimitHasItsActivationsWithheldAsync`                     | Fact | A transaction at the limit has its consequences withheld and raises the limit counter.                                                                                                                                    |
| `TheResponseElevationLimitIsDecidedOnceForTheWholeTransactionAsync`                         | Fact | The response elevation limit is decided once for the whole transaction.                                                                                                                                                   |
| `ATransactionWithNoMatchedRuleAtTheLimitDoesNotRaiseTheLimitCounterAsync`                   | Fact | A transaction with no matched rule at the limit does not raise the limit counter.                                                                                                                                         |

### IdempotencyExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.IdempotencyExtensionsTests` — 9 tests. Category: Unit.

| Test                                                                            | Kind   | Verifies                                                                                 |
|---------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `TheSwitchIsOnByDefaultAndCanBeTurnedOff`                                       | Fact   | The switch is on by default and can be turned off.                                       |
| `AClaimMarksTheContextAndRecordsTheStageAsync`                                  | Fact   | A claim marks the context and records the stage.                                         |
| `ADuplicateOfAnInFlightRequestIsRefusedWithTheOriginalGuidAsync`                | Fact   | A duplicate of an in flight request is refused with the original guid.                   |
| `ADuplicateOfACompletedRequestCarriesTheOriginalResponseAsync`                  | Fact   | A duplicate of a completed request carries the original response.                        |
| `ARetryOfAFailedRequestContinuesWithTheOriginalGuidAsync`                       | Fact   | A retry of a failed request continues with the original guid.                            |
| `AReleasedRequestCanBeSentAgainAndReleasingTwiceDoesNotDisturbTheNewClaimAsync` | Fact   | A released request can be sent again and releasing twice does not disturb the new claim. |
| `ACacheFailureRefusesTheRequestRatherThanProcessingItUnprotectedAsync`          | Fact   | A cache failure refuses the request rather than processing it unprotected.               |
| `AReplayedResponseIsMarkedInItsBodyWhereTheFormatAllows`                        | Theory | A replayed response is marked in its body where the format allows.                       |
| `TheHashHelperIsUpperCaseSha256OverTextAndBytesAlike`                           | Fact   | The hash helper is upper case sha256 over text and bytes alike.                          |

### InvokeIdempotencyPipelineTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.InvokeIdempotencyPipelineTests` — 8 tests. Category: Unit.

| Test                                                                                | Kind | Verifies                                                                                    |
|-------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `TheSameBodySentTwiceIsProcessedOnceAndTheDuplicateCarriesTheOriginalResponseAsync` | Fact | The same body sent twice is processed once and the duplicate carries the original response. |
| `ADifferentBodyIsProcessedAsync`                                                    | Fact | A different body is processed.                                                              |
| `TheSameBodyIsProcessedEveryTimeWhenTheSwitchIsOffAsync`                            | Fact | The same body is processed every time when the switch is off.                               |
| `ARequestRejectedBeforeProcessingIsNotRememberedAsADuplicateAsync`                  | Fact | A request rejected before processing is not remembered as a duplicate.                      |
| `ARetryOfAnInvocationThatFailedIsProcessedUnderTheOriginalGuidAsync`                | Fact | A retry of an invocation that failed is processed under the original guid.                  |
| `ADuplicateAsynchronousRequestIsGivenTheOriginalCallbackTokenAsync`                 | Fact | A duplicate asynchronous request is given the original callback token.                      |
| `AnInvocationThatCannotQueueItsProcessFailsAndARetryQueuesItAsync`                  | Fact | An invocation that cannot queue its process fails and a retry queues it.                    |
| `TheSameBodySentTwiceWithoutAnIdempotencyKeyIsProcessedTwiceAsVersionOneDidAsync`   | Fact | The same body sent twice without an idempotency key is processed twice as version one did.  |

### InvokeEnqueueFailureTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.InvokeEnqueueFailureTests` — 6 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                        |
|-----------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `AnArchiveEnqueueToAnUnreachableServerFailsTheInvocationAsync`              | Fact | An archive enqueue to an unreachable server fails the invocation.               |
| `AnImplicitAsynchronousInvocationThatCannotQueueWithinItsTimeoutFailsAsync` | Fact | An implicit asynchronous invocation that cannot queue within its timeout fails. |
| `AnAsynchronousRequestThatCannotBeQueuedFailsAsync`                         | Fact | An asynchronous request that cannot be queued fails.                            |
| `AnAsynchronousRequestBeyondTheDepthOfItsModelIsRefusedAsync`               | Fact | An asynchronous request beyond the depth of its model is refused.               |
| `AFullQueueFailsTheInvocationAsync`                                         | Fact | A full queue fails the invocation.                                              |
| `AnActivationWatcherEnqueueFailureIsNotSwallowedByTheRuleLoopAsync`         | Fact | An activation watcher enqueue failure is not swallowed by the rule loop.        |

### PlatformHoldInvokeTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.PlatformHoldInvokeTests` — 15 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                                                             | Kind | Verifies                                                                                                                                           |
|--------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------|
| `AHeldSynchronousRequestParksAndCompletesOnReleaseWithItsArrivalReferenceDateAsync`              | Fact | A held synchronous request parks and completes on release with its arrival reference date.                                                         |
| `AHeldImplicitAsynchronousRequestGetsTheStandInThenCompletesAfterReleaseAsync`                   | Fact | A held implicit asynchronous request gets the stand in then completes after release, and its admission is released when the tracked task finishes. |
| `AHeldImplicitAsynchronousRequestReleasedWithinItsTimeoutReturnsTheNormalResponseAsync`          | Fact | A held implicit asynchronous request released within its timeout returns the normal response.                                                      |
| `TwoIdenticalHeldSynchronousRequestsAreProcessedExactlyOnceAfterReleaseAsync`                    | Fact | Two identical held synchronous requests are processed exactly once after release.                                                                  |
| `TwoIdenticalHeldImplicitAsynchronousRequestsAreProcessedOnceAndTheLateDuplicateIsObservedAsync` | Fact | Two identical held implicit asynchronous requests are processed once and the late duplicate is observed.                                           |
| `AHeldExplicitAsynchronousRequestParksThenReturnsItsCallbackTokenAfterReleaseAsync`              | Fact | A held explicit asynchronous request parks then returns its callback token after release.                                                          |
| `AnAsynchronousRequestQueuedBeforeTheHoldHoldsNoAdmissionAndWaitsForTheReleaseAsync`             | Fact | An asynchronous request queued before the hold holds no admission and waits for the release.                                                       |
| `AHoldLandingAfterAdmissionDoesNotParkTheTransactionBetweenClaimAndPipelineAsync`                | Fact | A hold landing after admission does not park the transaction between the idempotency claim and the pipeline.                                       |
| `TheInFlightCountReturnsAfterADuplicateIsRejectedAtTheClaimAsync`                                | Fact | The in flight count returns after a duplicate is rejected at the claim.                                                                            |
| `TheInFlightCountReturnsAfterTheClaimFailsBeforeThePipelineStartsAsync`                          | Fact | The in flight count returns after the claim fails before the pipeline starts.                                                                      |
| `TheInFlightCountReturnsAfterAnExplicitAsynchronousEnqueueIsRejectedAsync`                       | Fact | The in flight count returns after an explicit asynchronous enqueue is rejected.                                                                    |
| `TheInFlightCountIsRaisedDuringAnInvocationAndReturnsAfterItCompletesAsync`                      | Fact | The in flight count is raised during an invocation and returns after it completes.                                                                 |
| `TheInFlightCountReturnsAfterAnInvocationFailsInsideThePipelineAsync`                            | Fact | The in flight count returns after an invocation fails inside the pipeline.                                                                         |
| `TheInFlightCountReturnsAfterAnInvocationIsRejectedAsync`                                        | Fact | The in flight count returns after an invocation is rejected.                                                                                       |
| `WhenNotHeldARequestCompletesWithoutParkingAnythingAsync`                                        | Fact | When not held a request completes without parking anything.                                                                                        |

### ReferenceDateExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ReferenceDateExtensionsTests` — 6 tests. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                |
|--------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `FirstEverCallForAModelUpsertsSinceNoReferenceDateIsStoredYetAsync`            | Fact | First ever call for a model upserts since no reference date is stored yet.              |
| `ANewerReferenceDateOverwritesTheStoredOneAsync`                               | Fact | A newer reference date overwrites the stored one.                                       |
| `AnOlderOutOfOrderReferenceDateIsRejectedAndDoesNotOverwriteTheStoredOneAsync` | Fact | An older out of order reference date is rejected and does not overwrite the stored one. |
| `DifferentTenantsWithTheSameModelGuidDoNotCollideAsync`                        | Fact | Different tenants with the same model guid do not collide.                              |
| `AFutureReferenceDateThrowsAndDoesNotUpsertAsync`                              | Fact | A future reference date throws and does not upsert.                                     |
| `AReferenceDateEqualToTheStoredOneIsAcceptedAndUpsertedAsync`                  | Fact | A reference date equal to the stored one is accepted and upserted.                      |

### ResponseTimePipelineExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ResponseTimePipelineExtensionsTests` — 7 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                               |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `RecordResponseTimeWhenNotSampledDoesNotCreatePipelineOrEntries`            | Fact | Record response time when not sampled does not create pipeline or entries.             |
| `RecordResponseTimeWhenSampledAddsOneEntryWithTheGivenStageName`            | Fact | Record response time when sampled adds one entry with the given stage name.            |
| `RecordResponseTimeAccumulatesOneEntryPerCallAcrossStages`                  | Fact | Record response time accumulates one entry per call across stages.                     |
| `RecordResponseTimeUpdatesLastResponseTimeElapsedMicrosecondsToTheNewEntry` | Fact | Record response time updates last response time elapsed microseconds to the new entry. |
| `RecordResponseTimeClampsAllocatedBytesToZeroWhenTheDeltaWouldBeNegative`   | Fact | Record response time clamps allocated bytes to zero when the delta would be negative.  |
| `RecordResponseTimeUsesStartBytesUsedWhenNoPriorCheckpointExists`           | Fact | Record response time uses start bytes used when no prior checkpoint exists.            |
| `RecordResponseTimeNeverProducesANegativeDurationOnTheVeryFirstCall`        | Fact | Record response time never produces a negative duration on the very first call.        |

### SanctionsExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.SanctionsExtensionsTests` — 20 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                                            |
|---------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `ExecuteSanctionsAsyncWithAnExactMatchPopulatesTheSanctionResponseAsync`        | Fact | Execute sanctions async with an exact match populates the sanction response.                        |
| `ExecuteSanctionsAsyncWithNoMatchDoesNotPopulateTheSanctionResponseAsync`       | Fact | Execute sanctions async with no match does not populate the sanction response.                      |
| `ExecuteSanctionsAsyncWhenPayloadIsMissingTheConfiguredFieldSkipsTheCheckAsync` | Fact | Execute sanctions async when payload is missing the configured field skips the check.               |
| `ExecuteSanctionsAsyncDispatchesToTheConfiguredAggregationTypeAsync`            | Fact | Execute sanctions async dispatches to the configured aggregation type.                              |
| `ExecuteSanctionsAsyncEvaluatesEveryConfiguredCheckIndependentlyAsync`          | Fact | Execute sanctions async evaluates every configured check independently.                             |
| `ExecuteSanctionsAsyncRecordsPerCheckTaskPerformanceWhenLogSampledAsync`        | Fact | Execute sanctions async records per check task performance when log sampled.                        |
| `ExecuteSanctionsAsyncOnCacheMissWritesTheComputedValueIntoCacheAsync`          | Fact | Execute sanctions async on cache miss writes the computed value into cache.                         |
| `ExecuteSanctionsAsyncOnANoMatchDoesNotWriteAnythingToCacheAsync`               | Fact | Execute sanctions async on a no match does not write anything to cache.                             |
| `ExecuteSanctionsAsyncOnAFreshNonExpiredCacheHitDoesNotRecomputeAsync`          | Fact | Execute sanctions async on a fresh non expired cache hit does not recompute.                        |
| `ExecuteSanctionsAsyncTwoChecksWithTheSameDistanceDoNotShareACachedResultAsync` | Fact | Two checks with the same distance but a different name or aggregation do not share a cached result. |
| `ExecuteSanctionsAsyncOnAnExpiredCacheHitRecomputesFromLiveEntriesAsync`        | Fact | Execute sanctions async on an expired cache hit recomputes from live entries.                       |
| `ExecuteSanctionsAsyncOnANonExpiredCachedNullValueStillRecomputesAsync`         | Fact | Execute sanctions async on a non expired cached null value still recomputes.                        |
| `ExecuteSanctionsAsyncCacheKeyIsScopedByDistanceThresholdAsync`                 | Fact | Execute sanctions async cache key is scoped by distance threshold.                                  |
| `ExecuteSanctionsAsyncRecordsTheMatchedEntriesClosestFirstAndCapsThemAsync`     | Fact | The matched entries are recorded closest first and capped at the configured maximum.                |
| `ExecuteSanctionsAsyncRecordsNoMatchDetailWhenThereIsNoMatchAsync`              | Fact | No match detail is recorded when there is no match.                                                 |
| `ExecuteSanctionsAsyncRecordsNoMatchDetailWhenTheSettingIsZeroAsync`            | Fact | No match detail is recorded when the setting is zero, though the aggregate still is.                |
| `ExecuteSanctionsAsyncRestoresTheMatchDetailFromACachedResultAsync`             | Fact | The match detail is restored from a cached result.                                                  |
| `AnEventMethodCanClearASanctionsMatchAsync`                                     | Fact | An event method can clear a sanctions match.                                                        |
| `AnEventMethodCanReplaceTheDistanceOfASanctionsMatchAsync`                      | Fact | An event method can replace the distance of a sanctions match.                                      |
| `AnEventMethodCanSupplyTheDistanceSoThatTheSanctionsCheckIsNotRunAsync`         | Fact | An event method can supply the distance so that the sanctions check is not run.                     |

### SnapshotPinningTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.SnapshotPinningTests` — 2 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                              |
|---------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `AnInvocationContextKeepsThePinnedGenerationWhenTheModelPublishesANewOne` | Fact | An invocation context keeps the pinned generation when the model publishes a new one. |
| `AContextWithoutAPinnedSnapshotFollowsTheModelsCurrentOne`                | Fact | A context without a pinned snapshot follows the models current one.                   |

### TtlCounterExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.TtlCounterExtensionsTests` — 16 tests. Category: Unit.

| Test                                                                            | Kind   | Verifies                                                                                    |
|---------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------|
| `ApplyTtlCounterIntervalSubtractsTheGivenUnitFromReferenceDate`                 | Theory | Apply ttl counter interval subtracts the given unit from reference date.                    |
| `ApplyTtlCounterIntervalSubtractsMonthsForM`                                    | Fact   | Apply ttl counter interval subtracts months for m.                                          |
| `ApplyTtlCounterIntervalSubtractsYearsForY`                                     | Fact   | Apply ttl counter interval subtracts years for y.                                           |
| `ApplyTtlCounterIntervalWithAVerySmallValueSupportsVeryShortLivedCounters`      | Fact   | Apply ttl counter interval with a very small value supports very short lived counters.      |
| `ApplyTtlCounterIntervalWithZeroValueReturnsReferenceDateUnchanged`             | Fact   | Apply ttl counter interval with zero value returns reference date unchanged.                |
| `ApplyTtlCounterIntervalWithAnUnrecognisedIntervalLeavesReferenceDateUnchanged` | Fact   | Apply ttl counter interval with an unrecognised interval leaves reference date unchanged.   |
| `ApplyTtlCounterIntervalWithANegativeValuePushesTheWindowIntoTheFutureInstead`  | Fact   | Apply ttl counter interval with a negative value pushes the window into the future instead. |
| `FiveSecondWindowIncludesEntriesAtBothInclusiveBoundariesAsync`                 | Fact   | Five second window includes entries at both inclusive boundaries.                           |
| `FiveSecondWindowExcludesEntriesJustOutsideEitherBoundaryAsync`                 | Fact   | Five second window excludes entries just outside either boundary.                           |
| `OneMinuteWindowIncludesEntriesInsideAndExcludesJustOutsideAsync`               | Fact   | One minute window includes entries inside and excludes just outside.                        |
| `ZeroLengthWindowOnlyIncludesAnEntryExactlyAtReferenceDateAsync`                | Fact   | Zero length window only includes an entry exactly at reference date.                        |
| `DifferentDataValuesForTheSameCounterDoNotCollideAsync`                         | Fact   | Different data values for the same counter do not collide.                                  |
| `DoesNothingWhenModelLevelEnableTtlCounterIsFalseAsync`                         | Fact   | Does nothing when model level enable ttl counter is false.                                  |
| `DoesNothingWhenThePayloadHasNoValueForTheCountersDataNameAsync`                | Fact   | Does nothing when the payload has no value for the counters data name.                      |
| `AnEventMethodCanReplaceTheValueOfATtlCounterAsync`                             | Fact   | An event method can replace the value of a ttl counter.                                     |
| `AnEventMethodCanSupplyTheValueSoThatTheTtlCounterIsNotReadAsync`               | Fact   | An event method can supply the value so that the ttl counter is not read.                   |

### WaitTasksExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.WaitTasksExtensionsTests` — 13 tests. Category: Unit.

| Test                                                                                                | Kind   | Verifies                                                                                                     |
|-----------------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------|
| `WaitReadTasksAsyncWithNoPendingTasksLeavesAnEmptyReadStatsBlockAsync`                              | Fact   | Wait read tasks async with no pending tasks leaves an empty read stats block.                                |
| `WaitReadTasksAsyncRecordsSanctionsAsyncComputeTimeAndMemoryAsync`                                  | Fact   | Wait read tasks async records sanctions async compute time and memory.                                       |
| `WaitReadTasksAsyncSkipsAFaultedTaskWithoutThrowingAsync`                                           | Fact   | Wait read tasks async skips a faulted task without throwing.                                                 |
| `WaitReadTasksAsyncWhenSampledRecordsTheJoinReadTasksStageDurationAsync`                            | Fact   | Wait read tasks async when sampled records the join read tasks stage duration.                               |
| `WaitReadTasksAsyncWhenNotSampledDoesNotRecordAnyStageAsync`                                        | Fact   | Wait read tasks async when not sampled does not record any stage.                                            |
| `WaitWriteTasksAsyncWithNoPendingTasksLeavesAnEmptyWriteStatsBlockAsync`                            | Fact   | Wait write tasks async with no pending tasks leaves an empty write stats block.                              |
| `WaitWriteTasksAsyncRecordsEachRecognisedWriteTaskTypeAsync`                                        | Theory | Wait write tasks async records each recognised write task type.                                              |
| `WaitWriteTasksAsyncSkipsAFaultedTaskWithoutThrowingAsync`                                          | Fact   | Wait write tasks async skips a faulted task without throwing.                                                |
| `WaitWriteTasksAsyncIgnoresATaskTypeItDoesNotRecogniseAsync`                                        | Fact   | Wait write tasks async ignores a task type it does not recognise.                                            |
| `WaitWriteTasksAsyncWhenSampledRecordsTheJoinWriteTasksStageDurationAsync`                          | Fact   | Wait write tasks async when sampled records the join write tasks stage duration.                             |
| `WaitWriteTasksAsyncWhenNotSampledDoesNotRecordAnyStageAsync`                                       | Fact   | Wait write tasks async when not sampled does not record any stage.                                           |
| `WaitWriteTasksAsyncRecordsMultipleDistinctWriteTaskTypesIndependentlyAsync`                        | Fact   | Wait write tasks async records multiple distinct write task types independently.                             |
| `WaitReadTasksAsyncRecordsTtlCountersAsyncAndAbstractionRulesWithSearchKeysAsyncIndependentlyAsync` | Fact   | Wait read tasks async records ttl counters async and abstraction rules with search keys async independently. |

## Entity analysis model invoke context extensions abstraction rules with search keys

### EntityAnalysisModelAbstractionRuleExecutionUtilityTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ContextExtensions.AbstractionRulesWithSearchKeys.EntityAnalysisModelAbstractionRuleExecutionUtilityTests` — 8 tests. Category: Unit.

| Test                                                                                 | Kind | Verifies                                                                                     |
|--------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `MatchesAreTheDocumentsTheRuleAcceptsInFetchOrderWithTheCurrentTransactionLastAsync` | Fact | Matches are the documents the rule accepts in fetch order with the current transaction last. |
| `MatchesOutsideTheRuleWindowAreDroppedAfterMatchingAsync`                            | Fact | Matches outside the rule window are dropped after matching.                                  |
| `TheSearchKeyTtlShortensTheWindowWhenItIsTighterThanTheRuleIntervalAsync`            | Fact | The search key ttl shortens the window when it is tighter than the rule interval.            |
| `RulesSharingALogicHashEvaluateEachDocumentOnceAndStillApplyTheirOwnWindowsAsync`    | Fact | Rules sharing a logic hash evaluate each document once and still apply their own windows.    |
| `RulesForAnotherSearchKeyOrWithoutSearchAreNotEvaluatedAsync`                        | Fact | Rules for another search key or without search are not evaluated.                            |
| `ARuleThatThrowsLeavesNoEntryAndDoesNotStopTheOtherRulesAsync`                       | Fact | A rule that throws leaves no entry and does not stop the other rules.                        |
| `SortedSetKeysWithNoPayloadAreSkippedAsync`                                          | Fact | Sorted set keys with no payload are skipped.                                                 |
| `ARuleWithNoMatchesStillRecordsAnEmptyEntryAsync`                                    | Fact | A rule with no matches still records an empty entry.                                         |

### AbstractionRuleVariableScanTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ContextExtensions.AbstractionRulesWithSearchKeys.AbstractionRuleVariableScanTests` — 6 tests. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                            |
|------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `AScanVariableStartsAfreshForEveryScanOfTheSameCompiledRule`           | Fact | A scan variable starts afresh for every scan of the same compiled rule.             |
| `ScansRunningAtTheSameTimeDoNotShareTheirVariables`                    | Fact | Scans running at the same time do not share their variables.                        |
| `ARuleTestedOneTransactionAtATimeStartsItsScanVariablesAfreshEachTime` | Fact | A rule tested one transaction at a time starts its scan variables afresh each time. |
| `ARuleCalledWithoutACursorStillRunsAndKeepsNothingBetweenCalls`        | Fact | A rule called without a cursor still runs and keeps nothing between calls.          |
| `TheScanStateIsHeldByTheCursorAndReleasedWhenTheNextScanBegins`        | Fact | The scan state is held by the cursor and released when the next scan begins.        |
| `ARuleWithOnlyRecordVariablesKeepsNoScanState`                         | Fact | A rule with only record variables keeps no scan state.                              |

### EntityAnalysisModelAbstractionRuleAggregatorUtilityTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ContextExtensions.AbstractionRulesWithSearchKeys.EntityAnalysisModelAbstractionRuleAggregatorUtilityTests` — 58 tests. Category: Unit.

| Test                                                                                                      | Kind   | Verifies                                                                                                                   |
|-----------------------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------|
| `AggregateReturnsZeroWhenNoMatchesWereRecordedForTheAbstractionRule`                                      | Fact   | Aggregate returns zero when no matches were recorded for the abstraction rule.                                             |
| `AggregateReturnsTheCursorResultCarriedByTheScanForTheCursorResultFunction`                               | Fact   | Aggregate returns the cursor result carried by the scan for the cursor result function.                                    |
| `AggregateReturnsZeroForTheCursorResultFunctionWhenTheMatchesDidNotComeFromACursorScan`                   | Fact   | Aggregate returns zero for the cursor result function when the matches did not come from a cursor scan.                    |
| `AggregateReturnsZeroWhenTheMatchedListForTheRuleIsPresentButEmpty`                                       | Fact   | Aggregate returns zero when the matched list for the rule is present but empty.                                            |
| `AggregateThrowsInsteadOfDegradingToZeroWhenTheAbstractionRuleItselfIsNull`                               | Fact   | Aggregate throws instead of degrading to zero when the abstraction rule itself is null.                                    |
| `ResolveSkipAndFetchIgnoresTheOffsetConfigurationEntirelyWhenOffsetIsDisabled`                            | Theory | Resolve skip and fetch ignores the offset configuration entirely when offset is disabled.                                  |
| `ResolveSkipAndFetchAppliesTheConfiguredOffsetTypeWhenOffsetIsEnabled`                                    | Theory | Resolve skip and fetch applies the configured offset type when offset is enabled.                                          |
| `OffsetFirstSelectsTheRecordAtThePositionGivenByTheOffsetValue`                                           | Fact   | Offset first selects the record at the position given by the offset value.                                                 |
| `OffsetLastCountsBackwardsFromTheMostRecentRecord`                                                        | Fact   | Offset last counts backwards from the most recent record.                                                                  |
| `OffsetSkipFirstSumsEverythingExceptTheOldestRecords`                                                     | Fact   | Offset skip first sums everything except the oldest records.                                                               |
| `OffsetTakeLastSumsOnlyTheMostRecentRecords`                                                              | Fact   | Offset take last sums only the most recent records.                                                                        |
| `OffsetSkipFirstBeyondTheAvailableRecordsYieldsAnEmptyRangeRatherThanThrowing`                            | Fact   | Offset skip first beyond the available records yields an empty range rather than throwing.                                 |
| `OffsetTakeLastBeyondTheAvailableRecordsFallsBackToEverything`                                            | Fact   | Offset take last beyond the available records falls back to everything.                                                    |
| `AggregateCountReturnsTheNumberOfDocumentsAfterOffsetReduction`                                           | Fact   | Aggregate count returns the number of documents after offset reduction.                                                    |
| `AggregateCountReturnsZeroForAnEmptyDocumentList`                                                         | Fact   | Aggregate count returns zero for an empty document list.                                                                   |
| `AggregateDistinctCountCountsUniqueValuesForTheSearchFunctionKey`                                         | Fact   | Aggregate distinct count counts unique values for the search function key.                                                 |
| `AggregateDistinctCountMatchesTheSearchFunctionKeyCaseInsensitively`                                      | Fact   | Aggregate distinct count matches the search function key case insensitively.                                               |
| `AggregateDistinctCountTreatsValuesDifferingOnlyByCaseAsTheSameDistinctEntry`                             | Fact   | Aggregate distinct count treats values differing only by case as the same distinct entry.                                  |
| `AggregateDistinctCountSkipsDocumentsThatDoNotHaveTheSearchFunctionKeyAtAll`                              | Fact   | Aggregate distinct count skips documents that do not have the search function key at all.                                  |
| `AggregateSameCountCountsDocumentsMatchingTheCurrentPayloadValue`                                         | Fact   | Aggregate same count counts documents matching the current payload value.                                                  |
| `AggregateSameCountComparesCaseInsensitively`                                                             | Fact   | Aggregate same count compares case insensitively.                                                                          |
| `AggregateSameCountDoesNotCountDocumentsThatLackTheSearchFunctionKey`                                     | Fact   | Aggregate same count does not count documents that lack the search function key.                                           |
| `AggregateRawReturnsTheDoubleValueOfTheSearchFunctionKeyOnTheLastDocument`                                | Fact   | Aggregate raw returns the double value of the search function key on the last document.                                    |
| `AggregateRawReturnsZeroWhenTheLastDocumentDoesNotHaveTheSearchFunctionKey`                               | Fact   | Aggregate raw returns zero when the last document does not have the search function key.                                   |
| `AggregateRawReturnsZeroRatherThanThrowingWhenTheDocumentListIsEmpty`                                     | Fact   | Aggregate raw returns zero rather than throwing when the document list is empty.                                           |
| `AggregateRawReturnsZeroWhenTheSearchFunctionKeyWasStoredAsAStringRatherThanADouble`                      | Fact   | Aggregate raw returns zero when the search function key was stored as a string rather than a double.                       |
| `RawGracefullyReturnsZeroWhenAnOffsetLeavesAnEmptyWindow`                                                 | Fact   | Raw gracefully returns zero when an offset leaves an empty window.                                                         |
| `BuildValuesArrayReadsTheSearchFunctionKeyFromEachDocumentInOrder`                                        | Fact   | Build values array reads the search function key from each document in order.                                              |
| `BuildValuesArraySubstitutesZeroRatherThanSkippingWhenADocumentLacksTheSearchFunctionKey`                 | Fact   | Build values array substitutes zero rather than skipping when a document lacks the search function key.                    |
| `BuildValuesArrayTreatsAStringTypedFieldAsZero`                                                           | Fact   | Build values array treats a string typed field as zero.                                                                    |
| `BuildValuesArrayIsEmptyWhenTheDocumentListIsEmpty`                                                       | Fact   | Build values array is empty when the document list is empty.                                                               |
| `ComputeExtremeStatisticSumsTheValues`                                                                    | Fact   | Compute extreme statistic sums the values.                                                                                 |
| `ComputeExtremeStatisticAveragesTheValues`                                                                | Fact   | Compute extreme statistic averages the values.                                                                             |
| `ComputeExtremeStatisticFindsTheMedian`                                                                   | Fact   | Compute extreme statistic finds the median.                                                                                |
| `ComputeExtremeStatisticComputesKurtosis`                                                                 | Fact   | Compute extreme statistic computes kurtosis.                                                                               |
| `ComputeExtremeStatisticComputesSkewness`                                                                 | Fact   | Compute extreme statistic computes skewness.                                                                               |
| `ComputeExtremeStatisticComputesStandardDeviation`                                                        | Fact   | Compute extreme statistic computes standard deviation.                                                                     |
| `ComputeExtremeStatisticAddsStandardDeviationToTheMean`                                                   | Fact   | Compute extreme statistic adds standard deviation to the mean.                                                             |
| `ComputeExtremeStatisticDoublesStandardDeviationBeforeAddingTheMeanForFunctionType10`                     | Fact   | Compute extreme statistic doubles standard deviation before adding the mean for function type10.                           |
| `ComputeExtremeStatisticTreatsFunctionType12IdenticallyToFunctionType10WhenCalledDirectly`                | Fact   | Compute extreme statistic treats function type12 identically to function type10 when called directly.                      |
| `FunctionType12IsInterceptedAsSameCountBeforeReachingTheExtremeStatisticSwitch`                           | Fact   | Function type12 is intercepted as same count before reaching the extreme statistic switch.                                 |
| `ComputeExtremeStatisticFindsTheMode`                                                                     | Fact   | Compute extreme statistic finds the mode.                                                                                  |
| `ComputeExtremeStatisticFindsTheMaximum`                                                                  | Fact   | Compute extreme statistic finds the maximum.                                                                               |
| `ComputeExtremeStatisticFindsTheMinimum`                                                                  | Fact   | Compute extreme statistic finds the minimum.                                                                               |
| `ComputeExtremeStatisticReturnsZeroForAnUnrecognisedFunctionType`                                         | Theory | Compute extreme statistic returns zero for an unrecognised function type.                                                  |
| `AggregateReturnsZeroWhenTheMeanOfAnEmptyRangeIsNaN`                                                      | Fact   | Aggregate returns zero when the mean of an empty range is na n.                                                            |
| `AggregateReturnsZeroWhenStandardDeviationOfASingleValueIsNaN`                                            | Fact   | Aggregate returns zero when standard deviation of a single value is na n.                                                  |
| `AggregateReturnsZeroWhenModeThrowsForAnEmptyRangeRatherThanPropagating`                                  | Fact   | Aggregate returns zero when mode throws for an empty range rather than propagating.                                        |
| `AggregateReturnsZeroWhenMaxThrowsForAnEmptyRangeRatherThanPropagating`                                   | Fact   | Aggregate returns zero when max throws for an empty range rather than propagating.                                         |
| `SinceIsZeroWhenNoOffsetIsConfiguredBecauseTheCurrentAndTestDateComeFromTheSameLastRecord`                | Fact   | Since is zero when no offset is configured because the current and test date come from the same last record.               |
| `SinceConvertsTheGapBetweenTheCurrentAndTestRecordUsingTheConfiguredIntervalType`                         | Theory | Since converts the gap between the current and test record using the configured interval type.                             |
| `SinceParsesTheSearchFunctionKeyOnBothRecordsWhenItIsPresentAndParsable`                                  | Fact   | Since parses the search function key on both records when it is present and parsable.                                      |
| `SinceDefaultsToDateTimeMinValueWhenNeitherTheSearchFunctionKeyNorCreatedDateArePresent`                  | Fact   | Since defaults to date time min value when neither the search function key nor created date are present.                   |
| `SinceReturnsZeroWhenTheFullMatchesListIsEmpty`                                                           | Fact   | Since returns zero when the full matches list is empty.                                                                    |
| `SinceReturnsZeroForAnEmptyOffsetWindowWithoutLoggingAnError`                                             | Fact   | Since returns zero for an empty offset window without logging an error.                                                    |
| `SanitizeNumericResultZeroesOutNonFiniteValues`                                                           | Theory | Sanitize numeric result zeroes out non finite values.                                                                      |
| `SanitizeNumericResultLeavesFiniteValuesUnchanged`                                                        | Fact   | Sanitize numeric result leaves finite values unchanged.                                                                    |
| `AggregateSameCountTreatsAMissingPayloadFieldAsTheLiteralStringNoneWhichCanAccidentallyMatchHistoricData` | Fact   | Aggregate same count treats a missing payload field as the literal string none which can accidentally match historic data. |

## Entity analysis model invoke extraction

### ArchiveKeyExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction.ArchiveKeyExtensionsTests` — 11 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                             |
|---------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------|
| `WhenReportTableIsFalseNoArchiveKeyIsAdded`                               | Fact   | When report table is false no archive key is added.                                  |
| `EveryArchiveKeyStartsAtVersionOne`                                       | Fact   | Every archive key starts at version one.                                             |
| `ATypedPayloadValueIsFiledUnderTheColumnOfItsType`                        | Fact   | A typed payload value is filed under the column of its type.                         |
| `AStringValueProducesAnArchiveKeyWithTheKeyValueStringPopulated`          | Fact   | A string value produces an archive key with the key value string populated.          |
| `AnIntValueProducesAnArchiveKeyWithTheKeyValueIntegerPopulated`           | Fact   | An int value produces an archive key with the key value integer populated.           |
| `AFloatValueProducesAnArchiveKeyWithTheKeyValueFloatPopulated`            | Fact   | A float value produces an archive key with the key value float populated.            |
| `ADateValueProducesAnArchiveKeyWithTheKeyValueDatePopulated`              | Fact   | A date value produces an archive key with the key value date populated.              |
| `ABoolValueProducesAnArchiveKeyWithTheKeyValueBooleanPopulatedAsAByte`    | Theory | A bool value produces an archive key with the key value boolean populated as a byte. |
| `PrecedenceFavoursStringOverAnyOtherValueWhenMultipleAreSuppliedTogether` | Fact   | Precedence favours string over any other value when multiple are supplied together.  |
| `NoValueSuppliedProducesAnArchiveKeyWithNoValueFieldsPopulated`           | Fact   | No value supplied produces an archive key with no value fields populated.            |
| `MultipleCallsAppendIndependentArchiveKeysToTheSameList`                  | Fact   | Multiple calls append independent archive keys to the same list.                     |

### EntityAnalysisModelDictionaryNoBoxingExtractorTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction.EntityAnalysisModelDictionaryNoBoxingExtractorTests` — 13 tests.
Category: Unit.

| Test                                                                                            | Kind   | Verifies                                                                                                       |
|-------------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------|
| `TheEntryAndReferenceDateAreCopiedFromTheirConfiguredFieldNames`                                | Fact   | The entry and reference date are copied from their configured field names.                                     |
| `TheReprocessingRuleInstanceIdIsCarriedOntoThePayload`                                          | Fact   | The reprocessing rule instance id is carried onto the payload.                                                 |
| `TheOriginalEntryBecomesThePayloadInstanceDirectly`                                             | Fact   | The original entry becomes the payload instance directly.                                                      |
| `AFieldAlreadyPresentInTheArchivedEntryIsLeftUntouchedAndNotOverwrittenByAnyDefault`            | Fact   | A field already present in the archived entry is left untouched and not overwritten by any default.            |
| `AStringFieldMissingFromTheArchivedEntryIsBackfilledFromTheConfiguredDefault`                   | Fact   | A string field missing from the archived entry is backfilled from the configured default.                      |
| `AnIntegerFieldMissingFromTheArchivedEntryIsBackfilledFromTheConfiguredDefault`                 | Fact   | An integer field missing from the archived entry is backfilled from the configured default.                    |
| `AnIntegerFieldWithANonNumericDefaultIsNotAddedRatherThanCorruptingThePayloadWithAZero`         | Fact   | An integer field with a non numeric default is not added rather than corrupting the payload with a zero.       |
| `AFloatLatitudeOrLongitudeFieldMissingFromTheArchivedEntryIsBackfilledFromTheConfiguredDefault` | Theory | A float latitude or longitude field missing from the archived entry is backfilled from the configured default. |
| `ABooleanFieldMissingFromTheArchivedEntryIsBackfilledFromTheConfiguredDefault`                  | Theory | A boolean field missing from the archived entry is backfilled from the configured default.                     |
| `ADateFieldMissingFromTheArchivedEntryIsNotGivenADefaultDerivedFromNow`                         | Fact   | A date field missing from the archived entry is not given a default derived from the time of the replay.       |
| `AFieldMissingFromTheArchivedEntryWithNoConfiguredDefaultIsNotAddedToThePayload`                | Fact   | A field missing from the archived entry with no configured default is not added to the payload.                |
| `AnUnrecognisedDataTypeIdFallsBackToStringHandlingForTheDefault`                                | Fact   | An unrecognised data type id falls back to string handling for the default.                                    |
| `TheReturnedContextCarriesTheModelAndAvailableModels`                                           | Fact   | The returned context carries the model and available models.                                                   |

### EntityAnalysisModelInstanceEntryPayloadHelpersTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction.EntityAnalysisModelInstanceEntryPayloadHelpersTests` — 6 tests.
Category: Unit.

| Test                                                        | Kind | Verifies                                                            |
|-------------------------------------------------------------|------|---------------------------------------------------------------------|
| `IdentifyingModelMetadataIsCopiedOntoThePayload`            | Fact | Identifying model metadata is copied onto the payload.              |
| `WithNoGuidSuppliedANewGuidIsGenerated`                     | Fact | With no guid supplied a new guid is generated.                      |
| `ASuppliedGuidIsUsedInsteadOfGeneratingANewOne`             | Fact | A supplied guid is used instead of generating a new one.            |
| `EveryPooledCollectionIsInitialisedAndEmpty`                | Fact | Every pooled collection is initialised and empty.                   |
| `InvokeTaskPerformanceAndCreatedDateAreAlwaysPopulated`     | Fact | Invoke task performance and created date are always populated.      |
| `TwoCallsForTheSameModelProduceIndependentPayloadInstances` | Fact | Two calls for the same model produce independent payload instances. |

### EntityAnalysisModelJsonExtractorTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction.EntityAnalysisModelJsonExtractorTests` — 22 tests. Category:
Unit.

| Test                                                                                          | Kind   | Verifies                                                                                                        |
|-----------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------|
| `TheEntryIsExtractedViaEntryXPathAndAddedToThePayloadUnderEntryName`                          | Fact   | The entry is extracted via entry x path and added to the payload under entry name.                              |
| `TheReferenceDateIsExtractedViaReferenceDateXPathAndAddedToThePayload`                        | Fact   | The reference date is extracted via reference date x path and added to the payload.                             |
| `WhenReferenceDateLocationTypeIsNowTheCurrentUtcTimeIsUsedInstead`                            | Fact   | When reference date location type is now the current utc time is used instead.                                  |
| `AFieldAlreadyPresentInThePayloadFromEntryOrReferenceDateExtractionIsNotReprocessedAsAnXPath` | Fact   | A field already present in the payload from entry or reference date extraction is not reprocessed as an x path. |
| `AStringFieldIsExtractedAndAddedToThePayload`                                                 | Fact   | A string field is extracted and added to the payload.                                                           |
| `AFloatFieldIsExtractedAsADoubleAndReportedToTheArchiveKeys`                                  | Fact   | A float field is extracted as a double and reported to the archive keys.                                        |
| `LatitudeAndLongitudeDataTypesAreExtractedAsDoublesLikeAFloat`                                | Theory | Latitude and longitude data types are extracted as doubles like a float.                                        |
| `AnIntegerFieldIsExtractedAndReported`                                                        | Fact   | An integer field is extracted and reported.                                                                     |
| `AnIntegerFieldThatFailsToParseIsSkippedWithoutThrowing`                                      | Fact   | An integer field that fails to parse is skipped without throwing.                                               |
| `ADoubleFieldThatFailsToParseIsSkippedWithoutThrowing`                                        | Fact   | A double field that fails to parse is skipped without throwing.                                                 |
| `ABooleanFieldIsParsedCaseInsensitively`                                                      | Theory | A boolean field is parsed case insensitively.                                                                   |
| `ADateFieldIsParsedAndReported`                                                               | Fact   | A date field is parsed and reported.                                                                            |
| `AnUnrecognisedDataTypeIdFallsBackToStringHandling`                                           | Fact   | An unrecognised data type id falls back to string handling.                                                     |
| `AMissingFieldWithADefaultValueFallsBackToTheDefault`                                         | Fact   | A missing field with a default value falls back to the default.                                                 |
| `AMissingFieldWithNoDefaultValueIsNotAddedToThePayload`                                       | Fact   | A missing field with no default value is not added to the payload.                                              |
| `AMissingDateFieldWithADefaultUsesTheDefaultAsADaysOffsetFromNow`                             | Fact   | A missing date field with a default uses the default as a days offset from now.                                 |
| `DeterministicEncryptionProducesTheSameCipherTextForTheSamePlainText`                         | Fact   | Deterministic encryption produces the same cipher text for the same plain text.                                 |
| `RandomEncryptionProducesDifferentCipherTextOnEachExtraction`                                 | Fact   | Random encryption produces different cipher text on each extraction.                                            |
| `AStringFieldResolvesAConfiguredKvpDictionaryValueIntoTheDictionaryCache`                     | Fact   | A string field resolves a configured kvp dictionary value into the dictionary cache.                            |
| `AnEmptyInputStreamProducesANullJObjectAndDoesNotThrow`                                       | Fact   | An empty input stream produces a null j object and does not throw.                                              |
| `MalformedJsonPropagatesAJsonReaderException`                                                 | Fact   | Malformed json propagates a json reader exception.                                                              |
| `TheReturnedContextCarriesTheModelAvailableModelsAndAsyncFlag`                                | Fact   | The returned context carries the model available models and async flag.                                         |

## Entity analysis model invoke models payload entity analysis model instance entry payload logs

### FastPathRequestReaderTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction.FastPathRequestReaderTests` — 25 tests. Category:
Unit.

| Test                                                                                               | Kind   | Verifies                                                                                                           |
|----------------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------|
| `EveryCuratedPathAgreesWithNewtonsoftUnderEveryCulture`                                            | Theory | Every curated path agrees with newtonsoft under every culture.                                                     |
| `TheReaderAnswersEveryLeafShapeIncludingBigNumbersAndNegativeZeroBecauseItUsesNewtonsoftsOwnLexer` | Fact   | The reader answers every leaf shape including big numbers and negative zero because it uses newtonsofts own lexer. |
| `ContainerValuesAreDeferredToTheDomBecauseTheirTextIsFormattedJson`                                | Fact   | Container values are deferred to the dom because their text is formatted json.                                     |
| `PathsOutsideThePlanAreDeferredToTheDom`                                                           | Fact   | Paths outside the plan are deferred to the dom.                                                                    |
| `APlanIsOnlyBuiltFromSimpleDottedAndIndexedPaths`                                                  | Fact   | A plan is only built from simple dotted and indexed paths.                                                         |
| `APlanIsRefusedWhenAnObjectWouldNeedMoreThan63TrackedChildren`                                     | Fact   | A plan is refused when an object would need more than 63 tracked children.                                         |
| `AModelWithOnlySimplePathsGetsAPlan`                                                               | Fact   | A model with only simple paths gets a plan.                                                                        |
| `AModelWithAnyNonSimplePathGetsNoPlan`                                                             | Theory | A model with any non simple path gets no plan.                                                                     |
| `LeniencyIsIdenticalBecauseItIsTheSameParser`                                                      | Theory | Leniency is identical because it is the same parser.                                                               |
| `DocumentsThatAreNotAWellFormedObjectNeverProduceAReader`                                          | Theory | Documents that are not a well formed object never produce a reader.                                                |
| `ADuplicatedKeyOnATrackedPathNeverProducesAReaderBecauseTheDomIsLastWins`                          | Theory | A duplicated key on a tracked path never produces a reader because the dom is last wins.                           |
| `ADuplicatedKeyThatNoPathTracksIsIrrelevantAndStillAgrees`                                         | Fact   | A duplicated key that no path tracks is irrelevant and still agrees.                                               |
| `NestingDepthIsPolicedByTheSameReaderAndNeverOverrunsTheStack`                                     | Theory | Nesting depth is policed by the same reader and never overruns the stack.                                          |
| `SeededFuzzOfRandomDocumentsAndPathsNeverDisagreesWithNewtonsoft`                                  | Fact   | Seeded fuzz of random documents and paths never disagrees with newtonsoft.                                         |
| `SeededFuzzOfRawTextWithDuplicateKeysCommentsAndStrayWhitespaceNeverDisagreesWithNewtonsoft`       | Fact   | Seeded fuzz of raw text with duplicate keys comments and stray whitespace never disagrees with newtonsoft.         |
| `RandomDoubleBitPatternsRenderIdenticallyToNewtonsoft`                                             | Fact   | Random double bit patterns render identically to newtonsoft.                                                       |
| `RandomIntegersAcrossTheInt64BoundaryRenderIdenticallyToNewtonsoft`                                | Fact   | Random integers across the int 64 boundary render identically to newtonsoft.                                       |
| `TheAccessorSelectsExactlyAsTheOldPathDidIncludingDefaultFallbackAndUnplannedPaths`                | Fact   | The accessor selects exactly as the old path did including default fallback and unplanned paths.                   |
| `TheAccessorReferenceDateMatchesTheOldPathForEveryValueShape`                                      | Fact   | The accessor reference date matches the old path for every value shape.                                            |
| `TheAccessorEntryValueMatchesTheOldPath`                                                           | Fact   | The accessor entry value matches the old path.                                                                     |
| `TheLazyJObjectIsEquivalentToAnEagerParseAndIsOnlyBuiltOnDemand`                                   | Fact   | The lazy j object is equivalent to an eager parse and is only built on demand.                                     |
| `WithoutAPlanTheAccessorParsesEagerlyExactlyAsBefore`                                              | Fact   | Without a plan the accessor parses eagerly exactly as before.                                                      |
| `DocumentsWithADuplicatedTrackedKeyFallBackToTheDomAndStillAnswerLastWins`                         | Fact   | Documents with a duplicated tracked key fall back to the dom and still answer last wins.                           |
| `MalformedDocumentsStillThrowFromCreateAsBefore`                                                   | Fact   | Malformed documents still throw from create as before.                                                             |
| `AnEmptyStreamYieldsANullJObjectAndNullSelections`                                                 | Fact   | An empty stream yields a null j object and null selections.                                                        |

### EntityAnalysisModelJsonExtractorFastPathParityTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction.EntityAnalysisModelJsonExtractorFastPathParityTests` — 10 tests.
Category:
Unit.

| Test                                                                               | Kind   | Verifies                                                                                          |
|------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------|
| `FastPathWithDirectCastsProducesExactlyTheSamePayloadAndArchiveKeysAsTheEagerPath` | Theory | Fast path with direct casts produces exactly the same payload and archive keys as the eager path. |
| `EveryLiteralInEveryFieldTypeMatchesTheEagerPathExhaustively`                      | Fact   | Every literal in every field type matches the eager path exhaustively.                            |
| `AComplexPathInTheModelMeansEagerParsingAndNoPlan`                                 | Fact   | A complex path in the model means eager parsing and no plan.                                      |
| `OnlySimplePathsGiveAPlanCoveringEveryRequestEntryAndReferenceDatePath`            | Fact   | Only simple paths give a plan covering every request entry and reference date path.               |
| `TheDirectCastsAreActuallyTakenForTheCommonTypedTokens`                            | Fact   | The direct casts are actually taken for the common typed tokens.                                  |
| `ShapesThatAreNotAnExactInt32FallBackToTheStringRoute`                             | Theory | Shapes that are not an exact int 32 fall back to the string route.                                |
| `ShapesThatAreNotAnExactFiniteDoubleFallBackToTheStringRoute`                      | Theory | Shapes that are not an exact finite double fall back to the string route.                         |
| `OnlyABooleanTokenIsCastDirectlyToABoolean`                                        | Theory | Only a boolean token is cast directly to a boolean.                                               |
| `DoubleCastsEqualTheStringRouteBitForBitAcrossEveryInstalledCulture`               | Fact   | Double casts equal the string route bit for bit across every installed culture.                   |
| `Int32CastsEqualTheStringRouteAcrossEveryInstalledCulture`                         | Fact   | Int 32 casts equal the string route across every installed culture.                               |

### JsonNulCharacterTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction.JsonNulCharacterTests` — 6 tests. Category: Unit.

| Test                                               | Kind   | Verifies                                                                                                                                                                          |
|----------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AnEscapedNulIsFound`                              | Theory | The escape of the NUL character is found in a value, in a name, after an escaped backslash and before a following digit.                                                          |
| `ARawNulByteIsFound`                               | Fact   | A raw NUL byte in a UTF-8 body is found.                                                                                                                                          |
| `TextThatOnlyLooksLikeANulIsNot`                   | Theory | An escaped backslash before u0000, another escape and plain text u0000 are not taken for a NUL.                                                                                   |
| `AUtf16BodyIsJudgedByItsCharactersNotItsZeroBytes` | Fact   | A UTF-16 body with a byte order mark is judged by its decoded characters, so its zero bytes are not taken for a NUL.                                                              |
| `TheInvokeReaderRefusesABodyHoldingANul`           | Fact   | The invoke reader refuses a body holding a NUL as malformed JSON, because Postgres cannot store the character and the archive would refuse the transaction after it was answered. |
| `TheInboundQueueRefusesABodyHoldingANul`           | Fact   | The inbound queue refuses a body holding a NUL as not valid JSON and accepts the same body without it.                                                                            |

### RequestXmlAccessorTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction.RequestXmlAccessorTests` — 59 tests. Category: Unit.

| Test                                                                                            | Kind   | Verifies                                                                                                                      |
|-------------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------|
| `AnExplicitXPathSelectsTheValueOfTheFirstMatchingNode`                                          | Theory | An explicit x path selects the value of the first matching node.                                                              |
| `AnXPathThatMatchesNothingSelectsNull`                                                          | Theory | An x path that matches nothing selects null.                                                                                  |
| `AnElementThatIsPresentButEmptySelectsAnEmptyStringAndNotNull`                                  | Theory | An element that is present but empty selects an empty string and not null.                                                    |
| `ExpressionsThatDoNotReturnANodeAreEvaluatedAndRenderedInTheInvariantCulture`                   | Theory | Expressions that do not return a node are evaluated and rendered in the invariant culture.                                    |
| `SelectReturnsTheDefaultWithTheFallbackFlagWhenNothingMatches`                                  | Fact   | Select returns the default with the fallback flag when nothing matches.                                                       |
| `SelectDoesNotFallBackToTheDefaultWhenTheNodeIsPresentAndEmpty`                                 | Fact   | Select does not fall back to the default when the node is present and empty.                                                  |
| `SelectReturnsNullWithNoFallbackWhenNothingMatchesAndThereIsNoDefault`                          | Fact   | Select returns null with no fallback when nothing matches and there is no default.                                            |
| `AnInvalidXPathIsReportedAsAnErrorOnSelectAndNeverThrows`                                       | Theory | An invalid x path is reported as an error on select and never throws.                                                         |
| `AnInvalidXPathWithADefaultFallsBackToTheDefaultAndKeepsTheError`                               | Fact   | An invalid x path with a default falls back to the default and keeps the error.                                               |
| `AnUnregisteredNamespacePrefixIsAnInvalidPathAndAPathWithoutPrefixNowMatchesANamespacedElement` | Fact   | An unregistered namespace prefix is an invalid path and a path without prefix now matches a namespaced element.               |
| `ALocalNamePathSelectsANamespacedElementWithoutAnyPrefixBeingRegistered`                        | Theory | A local name path selects a namespaced element without any prefix being registered.                                           |
| `ADefaultNamespaceIsMatchedByLocalNameAndByAnUnprefixedName`                                    | Fact   | A default namespace is matched by local name and by an unprefixed name.                                                       |
| `APlainPathSelectsFromAnIso20022MessageThatDeclaresADefaultNamespace`                           | Theory | A plain path selects from an ISO 20022 message that declares a default namespace.                                             |
| `MixedPrefixedNamespacesAreAddressedByLocalName`                                                | Theory | Mixed prefixed namespaces are addressed by local name.                                                                        |
| `AttributesInAnyNamespaceAreAddressedByLocalNameAndDeclarationsAreHidden`                       | Fact   | Attributes in any namespace are addressed by local name and the namespace declarations are hidden.                            |
| `APrefixedPathIsStillAnErrorBecauseNoPrefixMapExists`                                           | Fact   | A prefixed path is still an error because no prefix map exists.                                                               |
| `ADocumentWithNoNamespaceIsUnchanged`                                                           | Fact   | A document with no namespace is unchanged.                                                                                    |
| `TheSameLocalNameInTwoNamespacesSelectsTheFirstInDocumentOrder`                                 | Fact   | The same local name in two namespaces selects the first in document order.                                                    |
| `NamespaceUriIsEmptyBecauseNamespacesAreNotKept`                                                | Fact   | The namespace-uri function returns an empty string because namespaces are not kept.                                           |
| `TheXmlNamespaceAttributesAreKeptAsTheyWere`                                                    | Fact   | The xml namespace attributes are kept as they were.                                                                           |
| `ADoctypeIsStillRefusedOnANamespacedMessage`                                                    | Fact   | A doctype is still refused on a namespaced message.                                                                           |
| `AnExternalEntityOnANamespacedMessageIsStillRefusedAndNothingIsRead`                            | Fact   | An external entity on a namespaced message is still refused and nothing is read.                                              |
| `ABillionLaughsOnANamespacedMessageIsStillRefusedQuickly`                                       | Fact   | A billion laughs on a namespaced message is still refused quickly.                                                            |
| `ANamespaceAwareMalformedDocumentStillThrowsAnXmlException`                                     | Fact   | A namespace aware malformed document still throws an XML exception.                                                           |
| `ExtractingFromAPacs008MessageIsTimedAgainstTheOldLoaderAndTheRatioReported`                    | Fact   | Extracting from a pacs.008 message is timed against the old loader and the ratio reported.                                    |
| `TheTypedFastPathMembersAlwaysDeclineSoTheCallerFallsBackToTheStringRoute`                      | Fact   | The typed fast path members always decline so the caller falls back to the string route.                                      |
| `AnEmptyStreamYieldsNullSelectionsAndNoDocument`                                                | Fact   | An empty stream yields null selections and no document.                                                                       |
| `ABlankPathSelectsNull`                                                                         | Theory | A blank path selects null.                                                                                                    |
| `MalformedDocumentsThrowAnXmlExceptionFromCreate`                                               | Theory | Malformed documents throw an xml exception from create.                                                                       |
| `ADoctypeIsRefusedSoNoEntityOrExternalSubsetIsEverProcessed`                                    | Fact   | A doctype is refused so no entity or external subset is ever processed.                                                       |
| `AnExternalEntityReadingALocalFileIsRefusedAndNothingIsRead`                                    | Fact   | An external entity reading a local file is refused and nothing is read.                                                       |
| `AnExternalEntityReachingOutToTheNetworkIsRefusedBeforeAnyConnectionIsMade`                     | Fact   | An external entity reaching out to the network is refused before any connection is made.                                      |
| `ABillionLaughsDocumentIsRefusedWithoutExpandingAnything`                                       | Fact   | A billion laughs document is refused without expanding anything.                                                              |
| `TheFiveBuiltInEntitiesAndNumericCharacterReferencesAreDecoded`                                 | Fact   | The five built in entities and numeric character references are decoded.                                                      |
| `CdataIsReturnedAsTextAndCommentsAndProcessingInstructionsAreIgnored`                           | Fact   | Cdata is returned as text and comments and processing instructions are ignored.                                               |
| `MixedContentIsConcatenatedInDocumentOrder`                                                     | Fact   | Mixed content is concatenated in document order.                                                                              |
| `AUtf8ByteOrderMarkIsHonouredAndNotPartOfTheValue`                                              | Fact   | A utf 8 byte order mark is honoured and not part of the value.                                                                |
| `AUtf16DocumentWithAByteOrderMarkIsDecoded`                                                     | Fact   | A utf 16 document with a byte order mark is decoded.                                                                          |
| `ADeclaredLatinOneEncodingIsHonoured`                                                           | Fact   | A declared latin one encoding is honoured.                                                                                    |
| `SurrogatePairsAndRightToLeftTextSurviveIntact`                                                 | Fact   | Surrogate pairs and right to left text survive intact.                                                                        |
| `ElementNamesAreCaseSensitive`                                                                  | Fact   | Element names are case sensitive.                                                                                             |
| `TheFirstOfSeveralMatchingNodesIsReturnedInDocumentOrder`                                       | Fact   | The first of several matching nodes is returned in document order.                                                            |
| `ADeeplyNestedDocumentIsParsedAndQueriedWithoutExhaustingTheStack`                              | Fact   | A deeply nested document is parsed and queried without exhausting the stack.                                                  |
| `AWideDocumentWithTenThousandSiblingsIsQueriedByPosition`                                       | Fact   | A wide document with ten thousand siblings is queried by position.                                                            |
| `TheSameExpressionUsedFromManyThreadsAtOnceAlwaysGivesTheSameAnswer`                            | Fact   | The same expression used from many threads at once always gives the same answer.                                              |
| `MoreDistinctExpressionsThanTheCacheHoldsAreStillEvaluatedCorrectly`                            | Fact   | More distinct expressions than the cache holds are still evaluated correctly.                                                 |
| `ReferenceDateFromTheBodyIsParsedAndReturnedInUtc`                                              | Fact   | Reference date from the body is parsed and returned in utc.                                                                   |
| `ReferenceDateFromTheClockIgnoresTheBody`                                                       | Fact   | Reference date from the clock ignores the body.                                                                               |
| `ReferenceDateFallsBackToNowWhenMissingBlankOrUnparseable`                                      | Theory | Reference date falls back to now when missing blank or unparseable.                                                           |
| `ReferenceDateTreatsAnOffsetlessValueAsUniversalUnlessLocalIsAssumed`                           | Fact   | Reference date treats an offsetless value as universal unless local is assumed.                                               |
| `ReferenceDateWithAnEmptyStreamIsNow`                                                           | Fact   | Reference date with an empty stream is now.                                                                                   |
| `AttachingTheDocumentDefersTheXmlDocumentAndLeavesTheJObjectNull`                               | Fact   | Attaching the document defers the xml document and leaves the j object null.                                                  |
| `TheAttachedXmlDocumentIsTheOneTheExtractionReadSoScriptsSeeTheSameInput`                       | Fact   | The attached xml document is the one the extraction read so scripts see the same input.                                       |
| `ClearingTheXmlDocumentLeavesTheAccessorUsableAndTheDocumentCollectable`                        | Fact   | Clearing the xml document leaves the accessor usable and the document collectable.                                            |
| `AnEmptyStreamAttachesANullDocument`                                                            | Fact   | An empty stream attaches a null document.                                                                                     |
| `TheParsedDocumentCarriesNoDocumentTypeSoThereIsNothingForALaterScriptToResolve`                | Fact   | The parsed document carries no document type so there is nothing for a later script to resolve.                               |
| `TheAccessorImplementsTheSharedInterfaceSoTheExtractorCanUseEitherFormat`                       | Fact   | The accessor implements the shared interface so the extractor can use either format.                                          |
| `AMalformedVersionInTheDeclarationIsRefusedAsMalformedXml`                                      | Theory | A version in the XML declaration that is not 1.x is refused as malformed XML, so the transaction is answered 400 and not 500. |
| `ARepeatedParseOfTheSameBytesGivesIndependentDocuments`                                         | Fact   | A repeated parse of the same bytes gives independent documents.                                                               |

### EntityAnalysisModelXmlExtractorParityTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction.EntityAnalysisModelXmlExtractorParityTests` — 16 tests. Category: Unit.

| Test                                                                                          | Kind   | Verifies                                                                                                        |
|-----------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------|
| `EveryTextInEveryFieldTypeGivesTheSamePayloadArchiveKeysEntryAndReferenceDateAsTheJsonFormat` | Fact   | Every text in every field type gives the same payload archive keys entry and reference date as the json format. |
| `EveryFieldTakingADifferentTextAtTheSameTimeStillMatchesTheJsonFormat`                        | Fact   | Every field taking a different text at the same time still matches the json format.                             |
| `AbsentFieldsTakeTheirDefaultsExactlyAsInTheJsonFormat`                                       | Fact   | Absent fields take their defaults exactly as in the json format.                                                |
| `ANumberWrittenWithoutQuotesInJsonMatchesTheSameTextInXml`                                    | Fact   | A number written without quotes in json matches the same text in xml.                                           |
| `TheXmlFormatIsCultureInvariantForNumbersAndDates`                                            | Theory | The xml format is culture invariant for numbers and dates.                                                      |
| `TheEntryIdentifierIsReadFromTheConfiguredXPath`                                              | Fact   | The entry identifier is read from the configured x path.                                                        |
| `ANewDocumentIsAttachedForXmlAndNeverAJObject`                                                | Fact   | A new document is attached for xml and never aj object.                                                         |
| `AJsonModelNeverCarriesAnXmlDocument`                                                         | Fact   | A json model never carries an xml document.                                                                     |
| `ReferenceDateFromTheClockIgnoresTheBodyInXml`                                                | Fact   | Reference date from the clock ignores the body in xml.                                                          |
| `AnInvalidXPathOnOneFieldLeavesTheOtherFieldsExtracted`                                       | Fact   | An invalid x path on one field leaves the other fields extracted.                                               |
| `AMalformedXmlBodyThrowsAnXmlExceptionFromTheExtractor`                                       | Fact   | A malformed xml body throws an xml exception from the extractor.                                                |
| `AJsonBodySentToAnXmlModelIsRefusedAsMalformedXml`                                            | Fact   | A json body sent to an xml model is refused as malformed xml.                                                   |
| `AnXmlBodySentToAJsonModelIsRefusedAsMalformedJson`                                           | Fact   | An xml body sent to a json model is refused as malformed json.                                                  |
| `ADoctypeBodyIsRefusedByTheExtractorForAnXmlModel`                                            | Fact   | A doctype body is refused by the extractor for an xml model.                                                    |
| `TheFactoryChoosesTheAccessorFromTheModelFormat`                                              | Fact   | The factory chooses the accessor from the model format.                                                         |
| `TheDefaultFormatOfAModelIsJson`                                                              | Fact   | The default format of a model is json.                                                                          |

### ResponseTranscoderTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Response.ResponseTranscoderTests` — 38 tests. Category: Unit.

| Test                                                                            | Kind   | Verifies                                                                                     |
|---------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------|
| `AnObjectBecomesChildElementsUnderTheResponseRootInPropertyOrder`               | Fact   | An object becomes child elements under the response root in property order.                  |
| `NestedObjectsNestAsElements`                                                   | Fact   | Nested objects nest as elements.                                                             |
| `AnArrayPropertyBecomesRepeatedSiblingElementsOfTheSameName`                    | Fact   | An array property becomes repeated sibling elements of the same name.                        |
| `AnArrayOfObjectsBecomesRepeatedObjectElements`                                 | Fact   | An array of objects becomes repeated object elements.                                        |
| `ASingleElementArrayIsIndistinguishableFromTheScalarByDesign`                   | Fact   | A single element array is indistinguishable from the scalar by design.                       |
| `AnEmptyArrayWritesNoElementAtAll`                                              | Fact   | An empty array writes no element at all.                                                     |
| `ANullArrayItemIsAnEmptyElementSoPositionIsKept`                                | Fact   | A null array item is an empty element so position is kept.                                   |
| `ANestedArrayInsideAnArrayWritesItsItemsAsRepeatedElementsOfTheOuterName`       | Fact   | A nested array inside an array writes its items as repeated elements of the outer name.      |
| `ANullPropertyIsOmittedAndSoReadsBackAsMissing`                                 | Fact   | A null property is omitted and so reads back as missing.                                     |
| `AnEmptyStringIsAPresentEmptyElementWhichIsDifferentFromOmitted`                | Fact   | An empty string is a present empty element which is different from omitted.                  |
| `AnEmptyObjectIsAnEmptyElement`                                                 | Fact   | An empty object is an empty element.                                                         |
| `AnEmptyRootObjectIsAnEmptyResponse`                                            | Fact   | An empty root object is an empty response.                                                   |
| `ARootArrayWrapsItsItemsInItemElements`                                         | Fact   | A root array wraps its items in item elements.                                               |
| `ARootScalarIsTheTextOfTheResponseElementSoTheErrorShapeMirrorsTheJson`         | Theory | A root scalar is the text of the response element so the error shape mirrors the json.       |
| `ARootNullIsAnEmptyResponse`                                                    | Fact   | A root null is an empty response.                                                            |
| `NumbersKeepTheirPrecisionAndAreWrittenInTheInvariantCulture`                   | Theory | Numbers keep their precision and are written in the invariant culture.                       |
| `BooleansAreLowerCase`                                                          | Fact   | Booleans are lower case.                                                                     |
| `DateLikeStringsAreCopiedVerbatimAndNeverReformatted`                           | Fact   | Date like strings are copied verbatim and never reformatted.                                 |
| `TextIsEscapedSoTheResultIsWellFormed`                                          | Fact   | Text is escaped so the result is well formed.                                                |
| `InvalidXmlControlCharactersAreReplacedSoTheOutputIsStillParseable`             | Fact   | Invalid xml control characters are replaced so the output is still parseable.                |
| `TabNewlineAndCarriageReturnAreKeptBecauseTheyAreLegalInXml`                    | Fact   | Tab newline and carriage return are kept because they are legal in xml.                      |
| `SurrogatePairsAreKeptAndALoneSurrogateIsReplaced`                              | Fact   | Surrogate pairs are kept and a lone surrogate is replaced.                                   |
| `TextWithNothingToReplaceIsReturnedAsTheSameInstance`                           | Fact   | Text with nothing to replace is returned as the same instance.                               |
| `PropertyNamesAreEncodedIntoLegalElementNames`                                  | Theory | Property names are encoded into legal element names.                                         |
| `AnEncodedElementNameCanBeDecodedBackToTheOriginalProperty`                     | Fact   | An encoded element name can be decoded back to the original property.                        |
| `HostilePropertyNamesStillProduceAWellFormedDocument`                           | Fact   | Hostile property names still produce a well formed document.                                 |
| `TheDocumentCarriesAnXmlDeclarationAndNoByteOrderMark`                          | Fact   | The document carries an xml declaration and no byte order mark.                              |
| `TheOutputIsUtf8AndRoundTripsNonAsciiText`                                      | Fact   | The output is utf 8 and round trips non ascii text.                                          |
| `NullOrEmptyInputIsReturnedUnchangedSoAnEmptyResponseStaysEmpty`                | Fact   | Null or empty input is returned unchanged so an empty response stays empty.                  |
| `MalformedJsonInputThrowsAJsonExceptionAndIsNeverSwallowed`                     | Fact   | Malformed json input throws a json exception and is never swallowed.                         |
| `ValueToXmlWritesAPlainStringAsTheTextOfTheResponseElement`                     | Fact   | Value to xml writes a plain string as the text of the response element.                      |
| `ValueToXmlOfNullIsAnEmptyResponse`                                             | Fact   | Value to xml of null is an empty response.                                                   |
| `ValueToXmlOfAnObjectMatchesTranscodingItsJson`                                 | Fact   | Value to xml of an object matches transcoding its json.                                      |
| `AFullPlatformShapedResponseTranscodesAndKeepsEveryValue`                       | Fact   | A full platform shaped response transcodes and keeps every value.                            |
| `ALargeResponseOfFiftyThousandElementsTranscodesToWellFormedXml`                | Fact   | A large response of fifty thousand elements transcodes to well formed xml.                   |
| `AResponseNestedWithinTheReaderDepthLimitTranscodes`                            | Fact   | A response nested within the reader depth limit transcodes.                                  |
| `AResponseNestedBeyondTheReaderDepthLimitIsRefusedInsteadOfOverflowingTheStack` | Fact   | A response nested beyond the reader depth limit is refused instead of overflowing the stack. |
| `TheContentTypeConstantsAreTheStandardMediaTypes`                               | Fact   | The content type constants are the standard media types.                                     |

### ResponseFinaliserTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Response.ResponseFinaliserTests` — 18 tests. Category: Unit.

| Test                                                                                               | Kind   | Verifies                                                                                                             |
|----------------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------|
| `AJsonModelKeepsThePlatformJsonByteForByteAndTheJsonContentType`                                   | Fact   | A json model keeps the platform json byte for byte and the json content type.                                        |
| `AnXmlModelTranscodesThePlatformJsonAndSetsTheXmlContentType`                                      | Fact   | An xml model transcodes the platform json and sets the xml content type.                                             |
| `TheArchiveJsonIsNeverTouchedWhateverTheFormat`                                                    | Fact   | The archive json is never touched whatever the format.                                                               |
| `ThePlatformResponseJsonIsNeverTouchedWhateverTheFormat`                                           | Fact   | The platform response json is never touched whatever the format.                                                     |
| `AnEmptyResponseFallsBackToTheArchiveJsonAsTheOtherChannelsDo`                                     | Theory | An empty response falls back to the archive json as the other channels do.                                           |
| `ResolveReturnsTheAppliedBodyAndItsContentType`                                                    | Fact   | Resolve returns the applied body and its content type.                                                               |
| `ResolveAppliesLazilyWhenNothingHasBeenAppliedYet`                                                 | Fact   | Resolve applies lazily when nothing has been applied yet.                                                            |
| `ResolveUsesTheImplicitAsyncTimeoutBodyWhenTheInvocationTimedOut`                                  | Fact   | Resolve uses the implicit async timeout body when the invocation timed out.                                          |
| `ResolveTranscodesTheTimeoutJsonWhenOnlyTheJsonWasStored`                                          | Fact   | Resolve transcodes the timeout json when only the json was stored.                                                   |
| `AJsonTimeoutResponseStaysJson`                                                                    | Fact   | A json timeout response stays json.                                                                                  |
| `ALaterBackgroundCompletionCannotChangeAnAlreadyTakenTimeoutBody`                                  | Fact   | A later background completion cannot change an already taken timeout body.                                           |
| `TheDefaultContentTypeFollowsTheModelFormat`                                                       | Theory | The default content type follows the model format.                                                                   |
| `ToWireOfAJsonModelReturnsTheSameInstance`                                                         | Fact   | To wire of a json model returns the same instance.                                                                   |
| `ToWireOfNullIsNullForEitherFormat`                                                                | Fact   | To wire of null is null for either format.                                                                           |
| `TheAsynchronousCallbackTokenResponseIsTranscodedLikeAnyOther`                                     | Fact   | The asynchronous callback token response is transcoded like any other.                                               |
| `ApplyCalledTwiceGivesTheSameBodyAndNeverDoubleTranscodes`                                         | Fact   | Apply called twice gives the same body and never double transcodes.                                                  |
| `TheCompletedResponseIsPublishedEvenWhenTheCallerWasAnsweredWithTheTimeoutPlaceholder`             | Fact   | The completed response is published even when the caller was answered with the timeout placeholder.                  |
| `TheCompletedResponseOfAnXmlModelKeepsItsXmlFormWhenTheCallerWasAnsweredWithTheTimeoutPlaceholder` | Fact   | The completed response of an xml model keeps its xml form when the caller was answered with the timeout placeholder. |

### ResponseScriptRunnerTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Response.ResponseScriptRunnerTests` — 29 tests. Category: Unit. Collection: WallClock.

| Test                                                                                      | Kind   | Verifies                                                                                             |
|-------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `AScriptThatSetsABodyAndContentTypeReplacesThePlatformResponseAsync`                      | Fact   | A script that sets a body and content type replaces the platform response.                           |
| `AScriptThatSetsNoContentTypeGetsTheDefaultOfTheModelFormatAsync`                         | Fact   | A script that sets no content type gets the default of the model format.                             |
| `AScriptSeesThePlatformResponseAsAJObjectWhileItRunsAndItIsClearedAfterwardsAsync`        | Fact   | A script sees the platform response as aj object while it runs and it is cleared afterwards.         |
| `AScriptCanReshapeThePlatformResponseAndSerialiseItAsync`                                 | Fact   | A script can reshape the platform response and serialise it.                                         |
| `AResponseScriptKeepsTheFormatAnXmlModelSeesInTheContextAsync`                            | Fact   | A response script keeps the format an xml model sees in the context.                                 |
| `AScriptThatReturnsFalseLeavesThePlatformResponseAsync`                                   | Fact   | A script that returns false leaves the platform response.                                            |
| `AScriptThatThrowsLeavesThePlatformResponseAndIsLoggedAsAnErrorAsync`                     | Fact   | A script that throws leaves the platform response and is logged as an error.                         |
| `AScriptThatSetsNothingLeavesThePlatformResponseAsync`                                    | Fact   | A script that sets nothing leaves the platform response.                                             |
| `AScriptThatSetsAnEmptyBodyLeavesThePlatformResponseAsync`                                | Fact   | A script that sets an empty body leaves the platform response.                                       |
| `AScriptThatSetsABodyOverTheLimitLeavesThePlatformResponseAsync`                          | Fact   | A script that sets a body over the limit leaves the platform response.                               |
| `AScriptThatSetsABodyExactlyAtTheLimitIsUsedAsync`                                        | Fact   | A script that sets a body exactly at the limit is used.                                              |
| `AnInvalidContentTypeLeavesThePlatformResponseAndNeverReachesAHeaderAsync`                | Theory | An invalid content type leaves the platform response and never reaches a header.                     |
| `ValidContentTypesWithParametersAreUsedExactlyAsGivenAsync`                               | Theory | Valid content types with parameters are used exactly as given.                                       |
| `AScriptThatRunsLongerThanTheTimeoutIsAbandonedAndThePlatformResponseIsSentAsync`         | Fact   | A script that runs longer than the timeout is abandoned and the platform response is sent.           |
| `TheTimeoutComesFromTheEnvironmentSettingWhenOneIsGivenAsync`                             | Fact   | The timeout comes from the environment setting when one is given.                                    |
| `OnlyTheFirstOfSeveralResponseScriptsIsUsedInRegistrationOrderAsync`                      | Fact   | Only the first of several response scripts is used in registration order.                            |
| `PayloadScriptsAreNeverRunByTheResponseHookAsync`                                         | Fact   | Payload scripts are never run by the response hook.                                                  |
| `ResponseScriptsAreNeverRunByThePayloadEventAsync`                                        | Fact   | Response scripts are never run by the payload event.                                                 |
| `TheArchiveAndThePlatformResponseJsonAreNeverTouchedByAResponseScriptAsync`               | Fact   | The archive and the platform response json are never touched by a response script.                   |
| `TheScriptedBodyIsWhatEveryChannelReadsThroughResolveAsync`                               | Fact   | The scripted body is what every channel reads through resolve.                                       |
| `TheImplicitAsynchronousTimeoutResponseIsNotChangedByAScriptAsync`                        | Fact   | The implicit asynchronous timeout response is not changed by a script.                               |
| `WithNoResponseScriptTheResultIsExactlyTheApplyResultAsync`                               | Fact   | With no response script the result is exactly the apply result.                                      |
| `AScriptThatWritesTheBodyAsBytesIsUsedByteForByteAsync`                                   | Fact   | A script that writes the body as bytes is used byte for byte.                                        |
| `AScriptThatWritesNonAsciiTextProducesUtf8Async`                                          | Fact   | A script that writes non ascii text produces utf 8.                                                  |
| `TheScriptCanReadThePayloadOfTheInvocationAsWellAsTheResponseAsync`                       | Fact   | The script can read the payload of the invocation as well as the response.                           |
| `AResponseScriptThatRunsAfterAFailedOneInAnEarlierInvocationStartsFromACleanContextAsync` | Fact   | A response script that runs after a failed one in an earlier invocation starts from a clean context. |
| `ManyConcurrentInvocationsEachGetTheirOwnScriptedBodyAsync`                               | Fact   | Many concurrent invocations each get their own scripted body.                                        |
| `TryAcceptAppliesTheDefaultContentTypeOnlyWhenNoneWasSet`                                 | Theory | Try accept applies the default content type only when none was set.                                  |
| `TryAcceptRefusesANullBodyWithAReason`                                                    | Fact   | Try accept refuses a null body with a reason.                                                        |

### ResponseInlineScriptCompilationTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Response.ResponseInlineScriptCompilationTests` — 10 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                           |
|-------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `TheResponseEventAttributeIsRegisteredAsAResponseEventWithItsArguments` | Fact | The response event attribute is registered as a response event with its arguments. |
| `AMethodCanCarryThePayloadAndTheResponseEventTogether`                  | Fact | A method can carry the payload and the response event together.                    |
| `AFixedShapeJsonResponseCanBeBuiltFromThePlatformResponseAsync`         | Fact | A fixed shape json response can be built from the platform response.               |
| `ASoapEnvelopeCanBeBuiltWithXDocumentForAnXmlModelAsync`                | Fact | A soap envelope can be built with x document for an xml model.                     |
| `AScriptCanReadThePayloadTheEngineBuiltAsync`                           | Fact | A script can read the payload the engine built.                                    |
| `AScriptThatUsesTheResponseFormatCanServeBothFormatsFromOneScriptAsync` | Fact | A script that uses the response format can serve both formats from one script.     |
| `ACompiledScriptThatThrowsLeavesThePlatformResponseAsync`               | Fact | A compiled script that throws leaves the platform response.                        |
| `AVisualBasicResponseScriptIsRunAndUsedAsync`                           | Fact | A visual basic response script is run and used.                                    |
| `TheEngineReferenceListIncludesTheXmlAssembliesAScriptNeeds`            | Fact | The engine reference list includes the xml assemblies a script needs.              |
| `ManyInvocationsOfOneCompiledScriptEachGetTheirOwnBodyAsync`            | Fact | Many invocations of one compiled script each get their own body.                   |

### InlineScriptsXmlDocumentTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.InlineScriptsXmlDocumentTests` — 10 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                                  |
|---------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `TheXmlDocumentIsClearedAfterInlineScriptsSoItCanBeCollectedAsync`              | Fact | The xml document is cleared after inline scripts so it can be collected.                  |
| `ADeferredXmlDocumentIsClearedWithoutEverBeingParsedWhenNothingAskedForItAsync` | Fact | A deferred xml document is cleared without ever being parsed when nothing asked for it.   |
| `BothDocumentsAreClearedTogetherAsync`                                          | Fact | Both documents are cleared together.                                                      |
| `AScriptSeesTheXmlDocumentWhileItRunsAndTheJObjectIsNullForAnXmlRequestAsync`   | Fact | A script sees the xml document while it runs and the j object is null for an xml request. |
| `AScriptInfersTheFormatFromWhichDocumentIsNotNullAsync`                         | Fact | A script infers the format from which document is not null.                               |
| `AScriptThatThrowsStillLeavesTheXmlDocumentClearedAsync`                        | Fact | A script that throws still leaves the xml document cleared.                               |
| `SettingTheXmlDocumentDropsAnyPendingDeferral`                                  | Fact | Setting the xml document drops any pending deferral.                                      |
| `ADeferredXmlDocumentIsParsedOnceOnFirstUseAndThenCached`                       | Fact | A deferred xml document is parsed once on first use and then cached.                      |
| `TheXmlDocumentIsNeverWrittenIntoTheArchiveJson`                                | Fact | The xml document is never written into the archive json.                                  |
| `ReadingTheDeferredJsonAndXmlFromManyThreadsAtOnceNeverFindsTheSourceGone`      | Fact | Reading the deferred json and xml from many threads at once never finds the source gone.  |

### EntityAnalysisModelRecordMapperPayloadFormatTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Utilities.EntityAnalysisModelRecordMapperPayloadFormatTests` — 3 tests. Category: Unit.

| Test                                                           | Kind   | Verifies                                                                   |
|----------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `TheStoredValueMapsToAFormatAndAnythingUnknownIsTreatedAsJson` | Theory | The stored value maps to a format and anything unknown is treated as json. |
| `RemappingAChangedRecordMovesTheModelFromJsonToXmlAndBack`     | Fact   | Remapping a changed record moves the model from json to xml and back.      |
| `TheEnumValuesAreTheStoredColumnValues`                        | Fact   | The enum values are the stored column values.                              |

### InlineScriptXmlDocumentCompilationTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions.InlineScriptXmlDocumentCompilationTests` — 6 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                              |
|---------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `AScriptThatUsesTheXmlDocumentCompilesWithTheReferencesTheEngineSupplies` | Fact | A script that uses the xml document compiles with the references the engine supplies. |
| `ACompiledScriptReadsTheXmlDocumentOfAnXmlRequestAsync`                   | Fact | A compiled script reads the xml document of an xml request.                           |
| `ACompiledScriptReadsTheJObjectOfAJsonRequestAsync`                       | Fact | A compiled script reads the j object of a json request.                               |
| `ACompiledScriptSeesNeitherDocumentWhenTheBodyWasEmptyAsync`              | Fact | A compiled script sees neither document when the body was empty.                      |
| `ADeferredXmlDocumentIsParsedOnlyWhenTheCompiledScriptAsksForItAsync`     | Fact | A deferred xml document is parsed only when the compiled script asks for it.          |
| `TheXmlDocumentIsGoneOnceTheCompiledScriptHasRunAsync`                    | Fact | The xml document is gone once the compiled script has run.                            |

### InvocationLogTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.Logs.InvocationLogTests` — 4 tests. Category: Unit.

| Test                                                            | Kind   | Verifies                                                                   |
|-----------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `AddEntryAppendsToEntries`                                      | Fact   | Add entry appends to entries.                                              |
| `EveryAddedEntryIsPresentInTheSerialisedOutput`                 | Fact   | Every added entry is present in the serialised output.                     |
| `AnEmptyLogStillSerialisesTheAnchorDateWithAnEmptyEntriesArray` | Fact   | An empty log still serialises the anchor date with an empty entries array. |
| `NoPropertyOnTheInvocationLogModelIsNonPublic`                  | Theory | No property on the invocation log model is non public.                     |

## Entity analysis model invoke simulation

### AbstractionAggregationSimulatorTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Simulation.AbstractionAggregationSimulatorTests` — 6 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                      |
|---------------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `CountsTheMatchingTransactionsInsideTheWindowIncludingTheCurrentOneAsync` | Fact | Counts the matching transactions inside the window including the current one. |
| `SumsTheFunctionKeyOverTheMatchesInTheWindowAsync`                        | Fact | Sums the function key over the matches in the window.                         |
| `ASearchKeyWithAShorterTtlShortensTheWindowAndSaysSoAsync`                | Fact | A search key with a shorter ttl shortens the window and says so.              |
| `ARuleThatThrowsIsReportedAsync`                                          | Fact | A rule that throws is reported.                                               |
| `EngineDefaultsApplyWhenTheRecordLeavesFieldsUnset`                       | Fact | Engine defaults apply when the record leaves fields unset.                    |
| `CachedPayloadsDecodeByIndexWithTheReferenceDateAtMinusOne`               | Fact | Cached payloads decode by index with the reference date at minus one.         |

### AbstractionCursorSimulationTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Simulation.AbstractionCursorSimulationTests` — 27 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                                 |
|---------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `TheThirdAndFifthTransactionAreSelectedByPositionAsync`                         | Fact | The third and fifth transaction are selected by position.                                |
| `DescendingOrderCountsPositionsFromTheMostRecentTransactionAsync`               | Fact | Descending order counts positions from the most recent transaction.                      |
| `TheThirdAndFifthMatchingTransactionAreSelectedWithAScanVariableAsync`          | Fact | The third and fifth matching transaction are selected with a scan variable.              |
| `AScanVariableCountsFromTheMostRecentTransactionUnderDescendingOrderAsync`      | Fact | A scan variable counts from the most recent transaction under descending order.          |
| `ARunningTotalInAScanVariableEndsTheScanAtItsLimitAsync`                        | Fact | A running total in a scan variable ends the scan at its limit.                           |
| `ATextScanVariableRemembersThePreviousTransactionAsync`                         | Fact | A text scan variable remembers the previous transaction.                                 |
| `AScanVariableStartsFromItsLiteralAsync`                                        | Fact | A scan variable starts from its literal.                                                 |
| `ARecordVariableStartsAfreshForEveryTransactionAsync`                           | Fact | A record variable starts afresh for every transaction.                                   |
| `AScanVariableFeedsTheCursorResultAsync`                                        | Fact | A scan variable feeds the cursor result.                                                 |
| `ExitForAfterSettingMatchedAcceptsTheRecordAndEndsTheScanAsync`                 | Fact | Exit for after setting matched accepts the record and ends the scan.                     |
| `ExitForWithoutMatchedEndsTheScanWithoutAcceptingTheRecordAsync`                | Fact | Exit for without matched ends the scan without accepting the record.                     |
| `ContinueForSkipsTheRecordAndCarriesOnAsync`                                    | Fact | Continue for skips the record and carries on.                                            |
| `ReturnStillAnswersForTheRecordWithoutEndingTheScanAsync`                       | Fact | Return still answers for the record without ending the scan.                             |
| `PositionAndSizeDescribeTheRulesWindowNotTheWholeFetchAsync`                    | Fact | Position and size describe the rules window not the whole fetch.                         |
| `FirstLastAndCurrentAreKnownToTheCursorAsync`                                   | Fact | First last and current are known to the cursor.                                          |
| `MatchesCountsTheRecordsAcceptedSoFarAsync`                                     | Fact | Matches counts the records accepted so far.                                              |
| `ARuleWithoutTheCursorKeepsItsMatchesAndOnlyChangesOrderWhenDescendingAsync`    | Fact | A rule without the cursor keeps its matches and only changes order when descending.      |
| `AnExceptionInOneRecordIsLoggedAndTheScanCarriesOnAsync`                        | Fact | An exception in one record is logged and the scan carries on.                            |
| `ACatalogueFunctionAggregatesTheMatchesWithItsDefaultParametersAsync`           | Fact | A catalogue function aggregates the matches with its default parameters.                 |
| `ACatalogueFunctionTakesItsStaticParametersFromTheRuleAsync`                    | Fact | A catalogue function takes its static parameters from the rule.                          |
| `AnOrderSensitiveFunctionFollowsTheIterationOrderAsync`                         | Fact | An order sensitive function follows the iteration order.                                 |
| `TheCursorAndACatalogueFunctionComposeAsync`                                    | Fact | The cursor and a catalogue function compose.                                             |
| `AFunctionThatCannotBeComputedAggregatesToZeroAsync`                            | Fact | A function that cannot be computed aggregates to zero.                                   |
| `ARuleReturnsItsOwnAggregationThroughTheCursorResultAsync`                      | Fact | A rule returns its own aggregation through the cursor result.                            |
| `TheCursorResultStopsGrowingWhenTheScanIsEndedAndFollowsTheIterationOrderAsync` | Fact | The cursor result stops growing when the scan is ended and follows the iteration order.  |
| `TheCursorResultIsZeroWhenTheRuleNeverSetsItAndIgnoresWhichRecordsMatchedAsync` | Fact | The cursor result is zero when the rule never sets it and ignores which records matched. |
| `TheParseResultSaysWhetherTheRuleUsesTheCursor`                                 | Fact | The parse result says whether the rule uses the cursor.                                  |

### InlineScriptRunnerTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Simulation.InlineScriptRunnerTests` — 4 tests. Category: Unit. Collection: WallClock.

| Test                                                       | Kind | Verifies                                                      |
|------------------------------------------------------------|------|---------------------------------------------------------------|
| `TheScriptReadsThePayloadAndItsPropertiesAreReturnedAsync` | Fact | The script reads the payload and its properties are returned. |
| `AScriptThatReturnsFalseContributesNothingAsync`           | Fact | A script that returns false contributes nothing.              |
| `AScriptThatThrowsIsReportedAsync`                         | Fact | A script that throws is reported.                             |
| `AScriptThatDoesNotCompileReportsItsErrorsAsync`           | Fact | A script that does not compile reports its errors.            |

### InvocationContextBuilderTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Simulation.InvocationContextBuilderTests` — 9 tests. Category: Unit.

| Test                                                           | Kind   | Verifies                                                               |
|----------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `RequestJsonFieldsAreExtractedTypedWithTheEnginesDefaults`     | Fact   | Request json fields are extracted typed with the engines defaults.     |
| `OnlyExtractionIsComputedFromRequestJsonAndStorageIsExcluded`  | Fact   | Only extraction is computed from request json and storage is excluded. |
| `TheReferenceDateComesFromTheClockWhenTheModelSaysSo`          | Fact   | The reference date comes from the clock when the model says so.        |
| `ABlankContextCarriesOnlyTheDefaults`                          | Fact   | A blank context carries only the defaults.                             |
| `AnArchivedTransactionReadsBackThroughTheEnginesOwnSerializer` | Fact   | An archived transaction reads back through the engines own serializer. |
| `TheArchiveStoresDictionaryValuesUnderDictionaryNotKvp`        | Fact   | The archive stores dictionary values under dictionary not kvp.         |
| `AnOverlaySetsTypedValuesAndReportsUnknownNamesAndBadValues`   | Fact   | An overlay sets typed values and reports unknown names and bad values. |
| `TextConvertsByCompletionDataType`                             | Theory | Text converts by completion data type.                                 |
| `ValuesFormatInvariantly`                                      | Fact   | Values format invariantly.                                             |

### RuleBacktestTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Simulation.RuleBacktestTests` — 8 tests. Category: Unit.

| Test                                                               | Kind   | Verifies                                                                 |
|--------------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `EachOutcomeIsTheCellOfTheConfusionMatrix`                         | Theory | Each outcome is the cell of the confusion matrix.                        |
| `AnActivationRuleIsCountedAgainstATagClassFromArchivedValuesAsync` | Fact   | An activation rule is counted against a tag class from archived values.  |
| `TheClassCanCombineTagsAndValuesAsync`                             | Fact   | The class can combine tags and values.                                   |
| `TheFilterRunsAsAReprocessingRuleAndOnlyKeptRowsAreEvaluatedAsync` | Fact   | The filter runs as a reprocessing rule and only kept rows are evaluated. |
| `WithoutAClassOnlyFiringIsCountedAndPagesAccumulateAsync`          | Fact   | Without a class only firing is counted and pages accumulate.             |
| `SamplesAreCappedButCountsAreNotAsync`                             | Fact   | Samples are capped but counts are not.                                   |
| `ARuntimeErrorCountsAsNotFiredAsTheEngineTreatsItAsync`            | Fact   | A runtime error counts as not fired as the engine treats it.             |
| `AnExplanationGivesTheOutcomeAndTheValuesReadAsync`                | Fact   | An explanation gives the outcome and the values read.                    |

### RuleRunnerTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Simulation.RuleRunnerTests` — 7 tests. Category: Unit. Collection: WallClock.

| Test                                                                 | Kind   | Verifies                                                               |
|----------------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `AGatewayRuleRunsAgainstTheContextAsync`                             | Theory | A gateway rule runs against the context.                               |
| `AReprocessingRuleUsesTheReprocessingDelegateAsync`                  | Fact   | A reprocessing rule uses the reprocessing delegate.                    |
| `AnAbstractionRuleCompilesAsTheEnginesAbstractionRuleClassAsync`     | Fact   | An abstraction rule compiles as the engines abstraction rule class.    |
| `AnActivationRuleSeesCountersAbstractionsAndEarlierActivationsAsync` | Fact   | An activation rule sees counters abstractions and earlier activations. |
| `AnAbstractionCalculationReturnsItsNumberAsync`                      | Fact   | An abstraction calculation returns its number.                         |
| `AnInlineFunctionReturnsItsValueAsync`                               | Fact   | An inline function returns its value.                                  |
| `ARuntimeErrorIsReportedRatherThanSwallowedAsync`                    | Fact   | A runtime error is reported rather than swallowed.                     |

### TimeWindowTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.Simulation.TimeWindowTests` — 6 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                          |
|-----------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `ATtlCounterWindowIsTheEnginesOwnArithmetic`                          | Theory | A ttl counter window is the engines own arithmetic.                               |
| `AnAbstractionRuleWindowIsTheEnginesVisualBasicDateAdd`               | Theory | An abstraction rule window is the engines visual basic date add.                  |
| `TheAbstractionWindowIsShortenedBySearchKeyTtlExactlyAsTheEngineDoes` | Fact   | The abstraction window is shortened by search key ttl exactly as the engine does. |
| `ACalendarWindowAlsoOffersWeeksAndMeansYearsByY`                      | Fact   | A calendar window also offers weeks and means years by y.                         |
| `AnIntervalTheEntityDoesNotAllowIsRefused`                            | Theory | An interval the entity does not allow is refused.                                 |
| `EveryIntervalHasAName`                                               | Fact   | Every interval has a name.                                                        |

## Entity analysis model manager background tasks task starters

### CachePruneTaskStarterIntervalTests

`Jube.Test.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.CachePruneTaskStarterIntervalTests` — 6 tests.
Category: Unit.

| Test                                                                            | Kind   | Verifies                                                                                  |
|---------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------|
| `EachRecognisedIntervalSubtractsFromReferenceDate`                              | Theory | Each recognised interval subtracts from reference date.                                   |
| `SecondsIntervalSupportsVeryShortRetentionWindows`                              | Fact   | Seconds interval supports very short retention windows.                                   |
| `UnrecognisedIntervalCharFallsBackToDays`                                       | Fact   | Unrecognised interval char falls back to days.                                            |
| `ZeroIntervalValueReturnsReferenceDateUnchanged`                                | Fact   | Zero interval value returns reference date unchanged.                                     |
| `NegativeIntervalValuePushesTheThresholdIntoTheFutureRiskingDeletingEverything` | Fact   | Negative interval value pushes the threshold into the future risking deleting everything. |
| `NullReferenceDateReturnsNullThresholdSoTheCallerSkipsPruning`                  | Fact   | Null reference date returns null threshold so the caller skips pruning.                   |

### CachePruneTaskStarterPostgresBackedTests

`Jube.Test.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.CachePruneTaskStarterPostgresBackedTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                              | Kind | Verifies                                                                                                    |
|---------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------|
| `PruneModelAsyncDeletesOnlyWhatsExpiredAcrossPayloadAndPayloadLatestAndAuditsBothToPostgresAsync` | Fact | Prune model async deletes only whats expired across payload and payload latest and audits both to postgres. |

### CachePruneTaskStarterTests

`Jube.Test.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.CachePruneTaskStarterTests` — 4 tests.
Category: Unit.

| Test                                                                                 | Kind | Verifies                                                                                            |
|--------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `PruneModelDoesNothingWhenNoReferenceDateIsStoredForTheModelAsync`                   | Fact | Prune model does nothing when no reference date is stored for the model.                            |
| `PruneModelLooksUpTheReferenceDateUsingTheModelsOwnTenantAndGuidAsync`               | Fact | Prune model looks up the reference date using the models own tenant and guid.                       |
| `GetDeletionLimitOrDefaultIfNullUsesTheShippedDefaultOfOneThousandWhenNotOverridden` | Fact | Get deletion limit or default if null uses the shipped default of one thousand when not overridden. |
| `GetDeletionLimitOrDefaultIfNullUsesTheConfiguredOverrideWhenSet`                    | Fact | Get deletion limit or default if null uses the configured override when set.                        |

### EntityAnalysisModelSyncWatermarkQueryPostgresBackedTests

`Jube.Test.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.EntityAnalysisModelSyncWatermarkQueryPostgresBackedTests` — 8 tests. Category: Service. Collection: Database.

| Test                                                                                         | Kind | Verifies                                                                                                 |
|----------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------|
| `TheWatermarkQueryTranslatesAndRunsAgainstPostgresAsync`                                     | Fact | The watermark query translates and runs against postgres.                                                |
| `ATenantWithNoRowsAtAllProducesAZeroWatermarkRatherThanFailingAsync`                         | Fact | A tenant with no rows at all produces a zero watermark rather than failing.                              |
| `TheSameDatabaseStateProducesAnEqualWatermarkSoTheEngineDoesNotRebuildAsync`                 | Fact | The same database state produces an equal watermark so the engine does not rebuild.                      |
| `AnApiKeyIssuedToAnActiveUserWithATenantRoleMovesTheWatermarkSoTheEngineResynchronisesAsync` | Fact | An api key issued to an active user with a tenant role moves the watermark so the engine resynchronises. |
| `AUserJoiningChangingOrLeavingARoleAllocatedToAModelChangesTheWatermarkAsync`                | Fact | A user joining, changing or leaving a role allocated to a model changes the watermark.                   |
| `OneUserReplacingAnotherBetweenTwoReadsChangesTheWatermarkAsync`                             | Fact | One user replacing another between two reads changes the watermark.                                      |
| `SoftDeletingAnApiKeyHolderOfADeactivatedRoleChangesTheWatermarkAsync`                       | Fact | Soft deleting an API key holder of a deactivated role changes the watermark.                             |
| `AListedUserGainingOrLosingAnApiKeyChangesTheWatermarkAsync`                                 | Fact | A listed user gaining or losing an API key changes the watermark.                                        |

### LruJournalPruneTaskStarterTests

`Jube.Test.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.LruJournalPruneTaskStarterTests` — 7 tests.
Category: Unit.

| Test                                                     | Kind   | Verifies                                                           |
|----------------------------------------------------------|--------|--------------------------------------------------------------------|
| `MinutesIntervalReturnsATimeSpanInMinutes`               | Fact   | Minutes interval returns a time span in minutes.                   |
| `HoursIntervalReturnsATimeSpanInHours`                   | Fact   | Hours interval returns a time span in hours.                       |
| `AnyOtherIntervalIncludingDIsTreatedAsDays`              | Theory | Any other interval including d is treated as days.                 |
| `AVerySmallValueSupportsAShortMaxAgeWindow`              | Fact   | A very small value supports a short max age window.                |
| `ZeroValueReturnsAZeroLengthTimeSpan`                    | Fact   | Zero value returns a zero length time span.                        |
| `ANonNumericOrMissingValueDefaultsToOne`                 | Theory | A non numeric or missing value defaults to one.                    |
| `ANegativeValueProducesANegativeTimeSpanWithNoGuardRail` | Fact   | A negative value produces a negative time span with no guard rail. |

### TtlCounterAdministrationCacheServiceTests

`Jube.Test.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.TtlCounterAdministrationCacheServiceTests` — 6
tests. Category: Unit.

| Test                                                             | Kind   | Verifies                                                                 |
|------------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `EachRecognisedIntervalSubtractsFromReferenceDate`               | Theory | Each recognised interval subtracts from reference date.                  |
| `SecondsIntervalSupportsVeryShortLivedCounters`                  | Fact   | Seconds interval supports very short lived counters.                     |
| `UnrecognisedIntervalFallsBackToDays`                            | Fact   | Unrecognised interval falls back to days.                                |
| `ZeroIntervalValueReturnsReferenceDateUnchanged`                 | Fact   | Zero interval value returns reference date unchanged.                    |
| `NegativeIntervalValuePushesTheWindowIntoTheFutureInstead`       | Fact   | Negative interval value pushes the window into the future instead.       |
| `AnOverflowingIntervalIsCaughtAndReturnsReferenceDateUnadjusted` | Fact   | An overflowing interval is caught and returns reference date unadjusted. |

### TtlCounterAdministrationTaskStarterTests

`Jube.Test.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.TtlCounterAdministrationTaskStarterTests` — 5
tests. Category: Unit.

| Test                                                                                    | Kind | Verifies                                                                                        |
|-----------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------|
| `ProcessTtlCounterDeprecationDecrementsTheCounterByTheExpiredEntrysValueAsync`          | Fact | Process ttl counter deprecation decrements the counter by the expired entrys value.             |
| `ProcessTtlCounterDeprecationDeletesTheExpiredCounterEntryAsync`                        | Fact | Process ttl counter deprecation deletes the expired counter entry.                              |
| `ProcessTtlCounterDeprecationRecordsTheRemovalBatchEntryUsingDataValueNotDataNameAsync` | Fact | Process ttl counter deprecation records the removal batch entry using data value not data name. |
| `ADecrementFailureDoesNotPreventTheEntryFromStillBeingDeletedAsync`                     | Fact | A decrement failure does not prevent the entry from still being deleted.                        |
| `MultipleExpiredEntriesProcessedInSequenceDoNotCrossContaminateBatchEntriesAsync`       | Fact | Multiple expired entries processed in sequence do not cross contaminate batch entries.          |

## Entity analysis model manager backtest

### BacktestHeartbeatTests

`Jube.Test.Engine.EntityAnalysisModelManager.Backtest.BacktestHeartbeatTests` — 8 tests. Category: Service. Collection:
Database.

| Test                                                              | Kind   | Verifies                                                                   |
|-------------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `TheIntervalIsAQuarterOfTheStaleWindowBetweenOneAndTenSeconds`    | Theory | The interval is a quarter of the stale window between one and ten seconds. |
| `APageLongerThanTheStaleWindowNoLongerFailsARunningInstanceAsync` | Fact   | A page longer than the stale window no longer fails a running instance.    |
| `AnInstanceWhoseHeartbeatHasStoppedIsStillRecoveredAsync`         | Fact   | An instance whose heartbeat has stopped is still recovered.                |
| `ReportedProgressIsWrittenOnTheNextBeatAsync`                     | Fact   | Reported progress is written on the next beat.                             |
| `AStopOrARecoveryIsSeenWithinABeatEvenMidPageAsync`               | Theory | A stop or a recovery is seen within a beat even mid page.                  |
| `APageRecordsProgressAndCarriesOnUntilAStopIsSeenAsync`           | Fact   | A page records progress and carries on until a stop is seen.               |
| `ADisposedHeartbeatWritesNothingMoreAsync`                        | Fact   | A disposed heartbeat writes nothing more.                                  |
| `AFailedBeatIsRetriedRatherThanEndingTheHeartbeatAsync`           | Fact   | A failed beat is retried rather than ending the heartbeat.                 |

## Entity analysis model manager entity analysis model context extensions

### InlineScriptCompilationExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions.InlineScriptCompilationExtensionsTests` — 17 tests. Category: Unit.

| Test                                                                                             | Kind   | Verifies                                                                                                 |
|--------------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------|
| `AValidCSharpScriptCompilesWithoutErrorsAndLocatesTheInterfaceImplementation`                    | Fact   | A valid c sharp script compiles without errors and locates the interface implementation.                 |
| `ASyntaxOrSemanticErrorProducesCompileErrorsAndNoInterfaceImplementation`                        | Fact   | A syntax or semantic error produces compile errors and no interface implementation.                      |
| `TheActivatorDelegateCreatesANewInstanceOfTheCompiledType`                                       | Fact   | The activator delegate creates a new instance of the compiled type.                                      |
| `TheExecuteAsyncDelegateInvokesTheCompiledMethodAndReturnsItsResultAsync`                        | Fact   | The execute async delegate invokes the compiled method and returns its result.                           |
| `ReportTableResponsePayloadAndCacheIndexAttributesAreReflectedOntoThePropertyAttribute`          | Fact   | Report table response payload and cache index attributes are reflected onto the property attribute.      |
| `SearchKeyAttributeSubFieldsAreCapturedOntoTheDistinctSearchKey`                                 | Fact   | Search key attribute sub fields are captured onto the distinct search key.                               |
| `SearchKeyDecoratedPropertyIsAlsoAddedAsAModelGroupingKey`                                       | Fact   | Search key decorated property is also added as a model grouping key.                                     |
| `LatitudeAndLongitudeAttributesAreReflectedIndependentlyOfEachOther`                             | Fact   | Latitude and longitude attributes are reflected independently of each other.                             |
| `APropertyWithNoAttributesHasEveryDecorationFlagFalseAndNoSearchKey`                             | Fact   | A property with no attributes has every decoration flag false and no search key.                         |
| `EventAttributesOnExecuteAsyncArePopulatedAndOrderedByPriority`                                  | Fact   | Event attributes on execute async are populated and ordered by priority.                                 |
| `RunningTheCompiledScriptThroughReflectInlineScriptHelperPopulatesThePayloadAndArchiveKeysAsync` | Fact   | Running the compiled script through reflect inline script helper populates the payload and archive keys. |
| `ABooleanPropertyIsAddedToThePayloadAsABooleanAndArchivedAsABooleanKeyAsync`                     | Fact   | A boolean property is added to the payload as a boolean and archived as a boolean key.                   |
| `DeclaredDependenciesAreSplitOnSemicolonOrCommaAndTrimmed`                                       | Theory | Declared dependencies are split on semicolon or comma and trimmed.                                       |
| `NoDeclaredDependenciesAddsNothingBeyondTheLoadedAssembliesAndCryptography`                      | Theory | No declared dependencies adds nothing beyond the loaded assemblies and cryptography.                     |
| `RunningTheCompiledScriptThroughExecuteInlineScriptsAsyncEndToEndPopulatesThePayloadAsync`       | Fact   | Running the compiled script through execute inline scripts async end to end populates the payload.       |
| `TheSystemWideDemonstrationVisualBasicScriptCompilesAndProducesASixDigitOtpAsync`                | Fact   | The system wide demonstration visual basic script compiles and produces a six digit otp.                 |
| `CompilingTheSameCodeTwiceProducesIndependentDelegatesThatStillBehaveIdentically`                | Fact   | Compiling the same code twice produces independent delegates that still behave identically.              |

### InlineScriptLoadTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions.InlineScriptLoadTests` — 21 tests. Category: Unit.

| Test                                                                               | Kind   | Verifies                                                                                    |
|------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------|
| `ANewRecordIsCompiledAddedOnceAndReportedAsCompiled`                               | Fact   | A new record is compiled, added once and reported as compiled.                              |
| `AnUnchangedRecordKeepsTheLoadedInstanceAndIsReportedAsUnchanged`                  | Fact   | An unchanged record keeps the loaded instance and is reported as unchanged.                 |
| `AnUnchangedRecordStillTakesTheLatestNameAndCreatedDate`                           | Fact   | An unchanged record still takes the latest name and created date.                           |
| `ChangedCodeReplacesTheLoadedScriptInPlaceWithTheNewAttributes`                    | Fact   | Changed code replaces the loaded script in place with the new attributes.                   |
| `ChangedCodeIsPickedUpWhenTheCreatedDateHasNotMoved`                               | Fact   | Changed code is picked up when the created date has not moved.                              |
| `ChangedCodeWithASearchKeyDoesNotAccumulateGroupingKeys`                           | Fact   | Changed code with a search key does not accumulate grouping keys.                           |
| `CodeRevertedToAnAlreadyCompiledVersionIsConfiguredInFullFromTheAssemblyCache`     | Fact   | Code reverted to an already compiled version is configured in full from the assembly cache. |
| `TwoRecordsSharingTheSameCodeAreBothLoadedFromOneCompiledAssembly`                 | Fact   | Two records sharing the same code are both loaded from one compiled assembly.               |
| `ACompileErrorIsReportedAndLeavesThePreviouslyLoadedScriptInPlace`                 | Fact   | A compile error is reported and leaves the previously loaded script in place.               |
| `ACompileErrorOnANewRecordLoadsNothing`                                            | Fact   | A compile error on a new record loads nothing.                                              |
| `CodeWithNoClassImplementingTheInterfaceIsReportedAndLoadsNothing`                 | Fact   | Code with no class implementing the interface is reported and loads nothing.                |
| `ANullLanguageIsLoadedAsVisualBasic`                                               | Fact   | A null language is loaded as visual basic.                                                  |
| `TheDeclaredDependencyIsCarriedOntoTheLoadedScript`                                | Fact   | The declared dependency is carried onto the loaded script.                                  |
| `HasChangedComparesCodeDependenciesAndLanguage`                                    | Theory | Has changed compares code, dependencies and language.                                       |
| `ConfiguringTheSameInstanceTwiceDoesNotDuplicatePropertiesOrGroupingKeys`          | Fact   | Configuring the same instance twice does not duplicate properties or grouping keys.         |
| `APropertyDecoratedWithResponsePayloadIsWrittenToTheResponsePayloadAsync`          | Fact   | A property decorated with response payload is written to the response payload.              |
| `APropertyWithoutResponsePayloadIsLeftOutOfTheResponsePayloadAsync`                | Fact   | A property without response payload is left out of the response payload.                    |
| `AddingResponsePayloadToALoadedScriptPutsThePropertyInTheResponseAfterReloadAsync` | Fact   | Adding response payload to a loaded script puts the property in the response after reload.  |
| `AddingResponsePayloadToTheVisualBasicDemonstrationScriptReturnsTheOtpAsync`       | Fact   | Adding response payload to the visual basic demonstration script returns the otp.           |
| `AScriptReturningFalseLeavesItsPropertiesOutOfTheResponsePayloadAsync`             | Fact   | A script returning false leaves its properties out of the response payload.                 |
| `EverySupportedPropertyTypeIsWrittenToTheResponsePayloadWithItsOwnJsonTypeAsync`   | Fact   | Every supported property type is written to the response payload with its own json type.    |

## Entity analysis model manager entity analysis model context models

### SnapshotsTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Models.SnapshotsTests` — 7 tests. Category:
Unit.

| Test                                                             | Kind | Verifies                                                                    |
|------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `OneBuilderIsHandedOutPerModelForTheWholeCycle`                  | Fact | One builder is handed out per model for the whole cycle.                    |
| `EachModelGetsItsOwnBuilder`                                     | Fact | Each model gets its own builder.                                            |
| `NothingReachesAModelUntilTheCyclePublishes`                     | Fact | Nothing reaches a model until the cycle publishes.                          |
| `EveryModelTouchedInTheCycleIsPublishedTogether`                 | Fact | Every model touched in the cycle is published together.                     |
| `AModelNotTouchedInTheCycleKeepsItsSnapshot`                     | Fact | A model not touched in the cycle keeps its snapshot.                        |
| `PublishingClearsTheCycleSoTheNextOneStartsFromWhatWasPublished` | Fact | Publishing clears the cycle so the next one starts from what was published. |
| `PublishingTwiceWithoutAnotherCycleDoesNotAdvanceTheGeneration`  | Fact | Publishing twice without another cycle does not advance the generation.     |

## Model synchronisation

### ModelSynchronisationSignalTests

`Jube.Test.Engine.ModelSynchronisation.ModelSynchronisationSignalTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                    | Kind | Verifies                                                         |
|---------------------------------------------------------|------|------------------------------------------------------------------|
| `NotifyWithNoRegisteredSignalDoesNothing`               | Fact | Notify with no registered signal does nothing.                   |
| `NotifyPassesTheTenantAndThePhaseToTheRegisteredSignal` | Fact | Notify passes the tenant and the phase to the registered signal. |
| `AThrowingSignalNeverReachesTheEngine`                  | Fact | A throwing signal never reaches the engine.                      |

## Entity analysis model manager entity analysis model context utilities

### EntityAnalysisModelRecordMapperTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Utilities.EntityAnalysisModelRecordMapperTests` — 31 tests. Category: Unit.

| Test                                                                                           | Kind   | Verifies                                                                                                    |
|------------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------|
| `NameNullOnTheRecordDefaultsToAnEmptyString`                                                   | Fact   | Name null on the record defaults to an empty string.                                                        |
| `NameWithSpacesHasSpacesReplacedWithUnderscores`                                               | Fact   | Name with spaces has spaces replaced with underscores.                                                      |
| `EntryXPathNullOnTheRecordDefaultsToAnEmptyString`                                             | Fact   | Entry x path null on the record defaults to an empty string.                                                |
| `EntryXPathIsCopiedVerbatimWhenPresent`                                                        | Fact   | Entry x path is copied verbatim when present.                                                               |
| `ReferenceDateXPathNullOnTheRecordDefaultsToAnEmptyString`                                     | Fact   | Reference date x path null on the record defaults to an empty string.                                       |
| `ReferenceDateXPathIsCopiedVerbatimWhenPresent`                                                | Fact   | Reference date x path is copied verbatim when present.                                                      |
| `EntryNameNullOnTheRecordDefaultsToAnEmptyString`                                              | Fact   | Entry name null on the record defaults to an empty string.                                                  |
| `EntryNameIsCopiedVerbatimWhenPresent`                                                         | Fact   | Entry name is copied verbatim when present.                                                                 |
| `ReferenceDateNameNullOnTheRecordDefaultsToAnEmptyString`                                      | Fact   | Reference date name null on the record defaults to an empty string.                                         |
| `ReferenceDateNameIsCopiedVerbatimWhenPresent`                                                 | Fact   | Reference date name is copied verbatim when present.                                                        |
| `BooleanFlagIsTrueOnlyWhenTheRecordValueIsExactlyOne`                                          | Theory | Boolean flag is true only when the record value is exactly one.                                             |
| `CharFieldFallsBackToItsDocumentedDefaultWhenNull`                                             | Theory | Char field falls back to its documented default when null.                                                  |
| `IntFieldFallsBackToItsDocumentedDefaultWhenNull`                                              | Theory | Int field falls back to its documented default when null.                                                   |
| `DoubleFieldFallsBackToItsDocumentedDefaultWhenNull`                                           | Theory | Double field falls back to its documented default when null.                                                |
| `ImplicitAsyncTimeoutMillisecondsPassesThroughIncludingNull`                                   | Fact   | Implicit async timeout milliseconds passes through including null.                                          |
| `LogsWarnThresholdMillisecondsPassesThroughIncludingNull`                                      | Fact   | Logs warn threshold milliseconds passes through including null.                                             |
| `SamplePercentagePassesThroughIncludingNull`                                                   | Fact   | Sample percentage passes through including null.                                                            |
| `GuidIsAssignedWhenTheRecordGuidIsNotEmpty`                                                    | Fact   | Guid is assigned when the record guid is not empty.                                                         |
| `GuidIsLeftUnchangedWhenTheRecordGuidIsEmpty`                                                  | Fact   | Guid is left unchanged when the record guid is empty.                                                       |
| `TenantRegistryIdIsAssignedWhenPresent`                                                        | Fact   | Tenant registry id is assigned when present.                                                                |
| `TenantRegistryIdIsLeftUnchangedWhenTheRecordValueIsNull`                                      | Fact   | Tenant registry id is left unchanged when the record value is null.                                         |
| `TenantRegistryIdBeingNullIsLoggedAsAnErrorNotJustADebugMessage`                               | Fact   | Tenant registry id being null is logged as an error not just a debug message.                               |
| `MaxActivationWatcherValueResetsToZeroWhenTheRecordValueIsNull`                                | Fact   | Max activation watcher value resets to zero when the record value is null.                                  |
| `MaxActivationWatcherValueIsReplacedNotAccumulatedAcrossRepeatedSyncs`                         | Fact   | Max activation watcher value is replaced not accumulated across repeated syncs.                             |
| `MaxActivationWatcherValueTracksTheLatestDatabaseValueAcrossSyncsRatherThanTheFirst`           | Fact   | Max activation watcher value tracks the latest database value across syncs rather than the first.           |
| `FullyPopulatedRecordMapsEveryFieldOntoItsCorrespondingContextProperty`                        | Fact   | Fully populated record maps every field onto its corresponding context property.                            |
| `CreateEntityAnalysisModelWiresIdentityFromRecordAndContext`                                   | Fact   | Create entity analysis model wires identity from record and context.                                        |
| `CreateEntityAnalysisModelWiresSharedServicesByReference`                                      | Fact   | Create entity analysis model wires shared services by reference.                                            |
| `CreateEntityAnalysisModelWiresSharedContextCollectionsByReferenceSoLaterUpdatesArePropagated` | Fact   | Create entity analysis model wires shared context collections by reference so later updates are propagated. |
| `CreateEntityAnalysisModelStartsOnAnEmptySnapshotThatTheModelOwns`                             | Fact   | Create entity analysis model starts on an empty snapshot that the model owns.                               |
| `CreateEntityAnalysisModelReturnsAFreshInstanceForEachCall`                                    | Fact   | Create entity analysis model returns a fresh instance for each call.                                        |

### SyncWatermarkDecisionTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Utilities.SyncWatermarkDecisionTests` — 12
tests. Category: Unit.

| Test                                                                  | Kind | Verifies                                                                           |
|-----------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `TheFirstCycleForATenantAlwaysSynchronises`                           | Fact | The first cycle for a tenant always synchronises.                                  |
| `AnUnreadableWatermarkFallsBackToSynchronising`                       | Fact | An unreadable watermark falls back to synchronising.                               |
| `AnUnchangedWatermarkDoesNotSynchronise`                              | Fact | An unchanged watermark does not synchronise.                                       |
| `AnApprovalSynchronisesBecauseApprovalIsWhatMakesAChangeEffective`    | Fact | An approval synchronises because approval is what makes a change effective.        |
| `ANewOverrideSynchronises`                                            | Fact | A new override synchronises.                                                       |
| `AnOverrideDeletedWithoutChangingTheHighestIdStillSynchronises`       | Fact | An override deleted without changing the highest id still synchronises.            |
| `APromotedExhaustiveModelSynchronises`                                | Fact | A promoted exhaustive model synchronises.                                          |
| `AnExpiryStillInTheFutureDoesNotSynchronise`                          | Fact | An expiry still in the future does not synchronise.                                |
| `AnExpiryThatHasPassedSynchronisesEvenThoughNothingWasWritten`        | Fact | An expiry that has passed synchronises even though nothing was written.            |
| `AnExpiryFallingDueExactlyNowSynchronises`                            | Fact | An expiry falling due exactly now synchronises.                                    |
| `NoExpiryAtAllDoesNotSynchronise`                                     | Fact | No expiry at all does not synchronise.                                             |
| `TheExpiryThatMattersIsTheOneTheLastSynchronisationSawNotTheFreshOne` | Fact | The expiry that matters is the one the last synchronisation saw not the fresh one. |

## Entity analysis model manager entity analysis model models

### ModelSnapshotBuilderTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.ModelSnapshotBuilderTests` — 11 tests. Category:
Unit.

| Test                                                                            | Kind | Verifies                                                                                     |
|---------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `ABuilderOverNoPreviousSnapshotProducesTheFirstGeneration`                      | Fact | A builder over no previous snapshot produces the first generation.                           |
| `EachBuildIncrementsTheGenerationFromThePreviousSnapshot`                       | Fact | Each build increments the generation from the previous snapshot.                             |
| `CollectionsThatTheCycleDoesNotReplaceAreCarriedForwardByReference`             | Fact | Collections that the cycle does not replace are carried forward by reference.                |
| `ACollectionReplacedInTheCycleDoesNotAffectThePreviousSnapshot`                 | Fact | A collection replaced in the cycle does not affect the previous snapshot.                    |
| `TheSearchKeysDictionaryIsCopiedSoMidCycleAdditionsAreNotVisibleUntilPublished` | Fact | The search keys dictionary is copied so mid cycle additions are not visible until published. |
| `ActivationRuleCountersAreSharedWithTheReplacementRuleSoLateIncrementsAreKept`  | Fact | Activation rule counters are shared with the replacement rule so late increments are kept.   |
| `GatewayRuleCountersAreSharedWithTheReplacementRuleSoLateIncrementsAreKept`     | Fact | Gateway rule counters are shared with the replacement rule so late increments are kept.      |
| `ARuleThatIsNewInThisGenerationKeepsItsOwnCounters`                             | Fact | A rule that is new in this generation keeps its own counters.                                |
| `CountersAreNotDisturbedWhenTheCycleDidNotReplaceTheRules`                      | Fact | Counters are not disturbed when the cycle did not replace the rules.                         |
| `ARuleThatAppearsTwiceInTheOutgoingGenerationDoesNotFailTheCarryForward`        | Fact | A rule that appears twice in the outgoing generation does not fail the carry forward.        |
| `BuildCarriesEveryCollectionOntoTheSnapshot`                                    | Fact | Build carries every collection onto the snapshot.                                            |

### ModelSnapshotCutoverTests

`Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.ModelSnapshotCutoverTests` — 4 tests. Category:
Unit.

| Test                                                                | Kind | Verifies                                                                 |
|---------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `AModelStartsOnAnEmptyFirstSnapshot`                                | Fact | A model starts on an empty first snapshot.                               |
| `PublishingReplacesTheWholeSnapshotInOneStep`                       | Fact | Publishing replaces the whole snapshot in one step.                      |
| `AReaderHoldingASnapshotNeverObservesAMixtureOfTwoGenerationsAsync` | Fact | A reader holding a snapshot never observes a mixture of two generations. |
| `EveryGenerationAReaderObservesIsOneThatWasActuallyPublishedAsync`  | Fact | Every generation a reader observes is one that was actually published.   |

## Reprocessing replay response elevation

### PartialResponseHoldTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.PartialResponseHoldTests` — 4 tests. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                                                      |
|------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------|
| `APartialResponseSaysThePaymentIsHeld`                                 | Fact | The partial response of a held payment carries the state, range name, elevation and stamped date of the hold. |
| `APartialResponseOfADeclineSaysDeclined`                               | Fact | The partial response of a declined payment says Declined.                                                     |
| `APartialResponseCarriesNoRangeConfigurationOrDispatchDetailOfTheHold` | Fact | The partial response carries no range id, bounds, legs or decision of the hold.                               |
| `APartialResponseWithNoHoldCarriesNoHoldMember`                        | Fact | A response with no hold carries no hold member.                                                               |

### ResponseElevationRangeExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelInvoke.ResponseElevationRangeExtensionsTests` — 7 tests. Category: Unit.

| Test                                                               | Kind   | Verifies                                                                                                          |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------|
| `AReplayNamesTheElevationButStampsNoHoldAndDispatchesNothingAsync` | Fact   | A replay names the elevation but stamps no hold and dispatches nothing.                                           |
| `AnEventMethodCanVetoTheActionsOfAResponseElevationRangeAsync`     | Fact   | An event method can veto the actions of a response elevation range.                                               |
| `AnEventMethodCanVetoAHoldWhileItsNotificationIsStillSentAsync`    | Fact   | An event method can veto a hold while its notification is still sent.                                             |
| `AnEventMethodCanRerouteANotificationAsync`                        | Fact   | An event method can reroute a notification.                                                                       |
| `AnEventMethodCanVetoANotificationAsync`                           | Fact   | An event method can veto a notification.                                                                          |
| `TheOutcomeIsExclusiveAndARangeWithBothFlagsIsADeclineAsync`       | Theory | A range with both flags stamps Decline, a range that only holds stamps Hold and a range with neither stamps None. |
| `AReplayAndAVetoedHoldLeaveTheOutcomeNoneAsync`                    | Fact   | A replay and a vetoed hold leave the response elevation outcome None.                                             |

## Entity analysis model manager reprocessing

### ReprocessingDateRangeTests

`Jube.Test.Engine.EntityAnalysisModelManager.Reprocessing.ReprocessingDateRangeTests` — 6 tests. Category: Unit.

| Test                                                             | Kind   | Verifies                                                                         |
|------------------------------------------------------------------|--------|----------------------------------------------------------------------------------|
| `TheStartIsTheLastReferenceDateLessTheInterval`                  | Theory | The start is the last reference date less the interval.                          |
| `AMonthBackFromTheEndOfAMonthLandsOnTheLastDayOfTheShorterMonth` | Fact   | A month back from the end of a month lands on the last day of the shorter month. |
| `AnUnknownIntervalOrANegativeValueHasNoStart`                    | Theory | An unknown interval or a negative value has no start.                            |
| `AnIntervalReachingBeforeTheCalendarStartsAtTheBeginning`        | Fact   | An interval reaching before the calendar starts at the beginning.                |
| `TheSampleIsAPercentage`                                         | Theory | The sample is a percentage.                                                      |
| `OverManyDrawsTheSampledShareMatchesThePercentage`               | Theory | Over many draws the sampled share matches the percentage.                        |

### ReprocessingFailureSentencesTests

`Jube.Test.Engine.EntityAnalysisModelManager.Reprocessing.ReprocessingFailureSentencesTests` — 2 tests. Category: Unit.

| Test                                                 | Kind | Verifies                                                                          |
|------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `TheCategoriesAreNumberedOneToSix`                   | Fact | The failure category ids are 1 to 6.                                              |
| `EveryCategoryHasItsOwnSentenceThatNamesNoInternals` | Fact | Every category has its own sentence, and none names an exception or the database. |

### ReprocessingPageLimitTests

`Jube.Test.Engine.EntityAnalysisModelManager.Reprocessing.ReprocessingPageLimitTests` — 1 test (11 cases). Category:
Unit.

| Test                                    | Kind   | Verifies                                      |
|-----------------------------------------|--------|-----------------------------------------------|
| `ThePageSizeIsAlwaysPositiveAndBounded` | Theory | The page size is always positive and bounded. |

### ReprocessingTaskStarterTests

`Jube.Test.Engine.EntityAnalysisModelManager.Reprocessing.ReprocessingTaskStarterTests` — 17 tests. Category: Service.
Collection: Database.

| Test                                                                                     | Kind | Verifies                                                                                                       |
|------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `WithNothingWaitingNothingIsClaimedAsync`                                                | Fact | With nothing waiting nothing is claimed.                                                                       |
| `EveryDocumentInTheWindowIsProcessedExactlyOnceAcrossPagesAndTiesAsync`                  | Fact | Every document in the window is processed exactly once across pages and ties.                                  |
| `TheReprocessedArchiveCarriesTheNewModelOutputAndKeepsItsCreatedDateAsync`               | Fact | The reprocessed archive carries the new model output, keeps its created date and sets the last rewritten date. |
| `OnlyDocumentsWithinTheIntervalOfTheLatestAreProcessedAsync`                             | Fact | Only documents within the interval of the latest are processed.                                                |
| `DocumentsArchivedAfterTheRunStartedAreNotProcessedAsync`                                | Fact | Documents archived after the run started are not processed.                                                    |
| `ASampleOfNothingProcessesButMatchesNothingAsync`                                        | Fact | A sample of nothing processes but matches nothing.                                                             |
| `AHalfSampleIsAPercentageNotAFractionAsync`                                              | Fact | A half sample is a percentage not a fraction.                                                                  |
| `ARuleThatDoesNotParseFailsTheInstanceAndDoesNotBlockTheNextAsync`                       | Fact | A rule that does not parse fails the instance and does not block the next.                                     |
| `AModelWithNoArchiveCompletesAtOnceAsync`                                                | Fact | A model with no archive completes at once.                                                                     |
| `DeletingTheInstanceDuringTheRunStopsItAndLeavesItDeletedAsync`                          | Fact | Deleting the instance during the run stops it and leaves it deleted.                                           |
| `ReprocessingLeavesTheCacheExactlyAsLiveTrafficLeftItAsync`                              | Fact | Reprocessing leaves the cache exactly as live traffic left it.                                                 |
| `TwoStartersNeverClaimTheSameInstanceAsync`                                              | Fact | Two starters never claim the same instance.                                                                    |
| `ACancelledRunIsRequeuedAndTheRerunProcessesEveryDocumentExactlyOnceAsync`               | Fact | A cancelled run is requeued and the rerun processes every document exactly once.                               |
| `AnInstanceAbandonedByACrashedProcessIsReclaimedOnlyOnceItsHeartbeatIsStaleAsync`        | Fact | An instance abandoned by a crashed process is reclaimed only once its heartbeat is stale.                      |
| `AQueuedInstanceOfADeletedOrInactiveRuleIsNeverClaimedAsync`                             | Fact | A queued instance of a deleted or inactive rule is never claimed.                                              |
| `ACompletedRunKeepsTheRuleTheSampleTheWindowAndTheTotalsItUsedAfterTheRuleIsEditedAsync` | Fact | A completed run keeps the rule the sample the window and the totals it used after the rule is edited.          |
| `AFailedRunStoresItsFailureCategoryAndTheRuleItTriedAsync`                               | Fact | A failed run stores its failure category and the rule it tried.                                                |

### PlatformHoldReprocessingTests

`Jube.Test.Engine.EntityAnalysisModelManager.Reprocessing.PlatformHoldReprocessingTests` — 2 tests. Category: Service. Collection: PlatformHoldGate.

| Test                                                                                | Kind | Verifies                                                                                    |
|-------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `AReprocessingRunStartedWhileHeldParksBeforeItsFirstPageAndCompletesOnReleaseAsync` | Fact | A reprocessing run started while held parks before its first page and completes on release. |
| `AReprocessingRunParksBetweenDocumentsWhenTheHoldLandsMidRunAsync`                  | Fact | A reprocessing run parks between documents when the hold lands mid run.                     |

## Integrity

### PlatformHoldModelSyncTests

`Jube.Test.Engine.EntityAnalysisModelManager.PlatformHoldModelSyncTests` — 3 tests. Category: Service. Collection: PlatformHoldGate.

| Test                                                                                  | Kind | Verifies                                                                                                                                                                                                                                    |
|---------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AHeldNodeParksAtTheTopOfTheLoopAndReadsNoScheduleWhileHeldAsync`                     | Fact | A held node parks at the top of the model synchronisation loop before any schedule read: with the schedule table locked, no session blocks on it while held, and synchronisation resumes on release.                                        |
| `AHoldLandingMidPassLetsThePassReachItsPublishThenParksAndResumesWithoutAnErrorAsync` | Fact | A hold that lands while a synchronisation pass is inside a phase lets the pass reach its publish, then the loop parks before the writes that follow, resumes on release, is still alive afterwards and writes no synchronisation error row. |
| `AHeldLoopStartsNoPassAndResumesWhenReleasedAsync`                                    | Fact | A held model synchronisation loop parks at its first safe point, starts no pass while held and synchronises a pending schedule once released.                                                                                               |

### PlatformHoldShutdownEngineTests

`Jube.Test.Engine.EntityAnalysisModelManager.PlatformHoldShutdownEngineTests` — 2 tests. Category: Service. Collection: PlatformHoldGate.

| Test                                                                          | Kind | Verifies                                                                                                                                                                    |
|-------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `StoppingAnEngineWhileHeldEndsEveryParkedLoopAndWritesNothingToTheStoreAsync` | Fact | Stopping a real engine while the platform is held ends every parked loop, logs that the drain was skipped and does not retire the node, so nothing is written to the store. |
| `StoppingAnEngineWhenNotHeldStillRetiresTheNodeAsync`                         | Fact | Stopping a real engine when the platform is not held still retires the node and logs no skipped drain.                                                                      |

### PostgresConnectionStringSwitchEngineTests

`Jube.Test.Engine.PostgresConnectionStringSwitchEngineTests` — 1 test. Category: Service. Collection: PlatformHoldGate.

| Test                                                                                     | Kind | Verifies                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          |
|------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ARunningEngineTakesANewPostgresConnectionStringFromTheNextConnectionWithNoRestartAsync` | Fact | With a real engine on one database, holds the platform, waits for quiescence, copies the database, sets the connection string overrides through the refresh and sees the process adopt the second database, the pools cleared once, the override set carried forward at its version, the held row and node row read from the second database, then releases there and sees later archive rows land in the second database only and a synchronisation pass read a schedule that exists only there. |

### RespConnectionStringSwitchEngineTests

`Jube.Test.Engine.RespConnectionStringSwitchEngineTests` — 1 test. Category: Service. Collection: PlatformHoldGate.

| Test                                                                 | Kind | Verifies                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                |
|----------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ARunningEngineMovesToANewRespServerWithItsHistoryAndNoRestartAsync` | Fact | With a real engine on one RESP server and a second RESP server as the target (skipped unless both are configured), builds a counter over three transactions, holds the platform, waits for quiescence, copies every key by type, sets the connection string override through the refresh and sees the cache reconnect, parks an invocation while held, releases it and sees the counter and abstraction continue from the copied history, new keys on the second server only, the write ahead log flushed there, an explicit asynchronous callback delivered and a callback and an API key event published by another node on the second server arrive. |

### RespConnectionHolderConventionTests

`Jube.Test.Convention.RespConnectionHolderConventionTests` — 5 tests. Category: Convention.

| Test                                                                                 | Kind | Verifies                                                                                                                                   |
|--------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------|
| `NoClassStoresAMultiplexerDatabaseOrSubscriberAtConstructionExceptTheClassifiedOnes` | Fact | No production class stores a multiplexer, database or subscriber handed to its constructor except the classified ones, each with a reason. |
| `NoStoresTheConnectionExemptionIsStale`                                              | Fact | No exemption for storing the connection is stale.                                                                                          |
| `EveryPlaceThatOpensAMultiplexerIsClassified`                                        | Fact | Every place that opens a multiplexer is classified with a reason.                                                                          |
| `NoConnectSiteExemptionIsStale`                                                      | Fact | No exemption for opening a multiplexer is stale.                                                                                           |
| `TheHolderIsTheOnlyTypeThatSwapsTheConnectionAndOnlyCacheServiceCallsIt`             | Fact | The holder is the only type that swaps the connection and only the cache service calls it.                                                 |

### PostgresConnectionStringCaptureConventionTests

`Jube.Test.Convention.PostgresConnectionStringCaptureConventionTests` — 6 tests. Category: Convention.

| Test                                                                                          | Kind | Verifies                                                                                                                                    |
|-----------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------|
| `TheHoldersOfALongLivedPostgresConnectionStringNoLongerDeclareAStringForIt`                   | Fact | The long lived holders of a Postgres connection string no longer declare a string for it.                                                   |
| `TheExemptDeclarationsAreExactlyTheCountedOnesAndNoMore`                                      | Fact | The exempt declarations are exactly the counted ones and no more.                                                                           |
| `TheReportConnectionStringOfTheEngineContextsIsNotAStoredString`                              | Fact | The report connection string of the engine contexts is not a stored string.                                                                 |
| `TheSchemaSnapshotCacheHoldsAProviderNotAString`                                              | Fact | The schema snapshot cache holds a provider and not a string.                                                                                |
| `NoBackgroundJobOrStartupPassesTheCurrentConnectionStringToALongLivedConstructor`             | Fact | No background job or startup passes the current connection string to a long lived constructor, except the classified per run constructions. |
| `NoEngineStarterOrBackgroundJobSnapshotsTheConnectionStringIntoALocalThatALoopOrClosureKeeps` | Fact | No engine starter or background job snapshots the connection string into a local that a loop or closure keeps.                              |

### EngineInstanceLivenessTests

`Jube.Test.Engine.Integrity.EngineInstanceLivenessTests` — 3 tests. Category: Unit.

| Test                                             | Kind   | Verifies                                                 |
|--------------------------------------------------|--------|----------------------------------------------------------|
| `TheToleranceIsTwoMinutesAndTheRetentionOneHour` | Fact   | The tolerance is two minutes and the retention one hour. |
| `TheCutoffIsTheToleranceBeforeNow`               | Fact   | The cutoff is the tolerance before now.                  |
| `AHeartbeatIsLiveOnlyWithinTheTolerance`         | Theory | A heartbeat is live only within the tolerance.           |

### InlineScriptPropertyCacheTests

`Jube.Test.Engine.Integrity.InlineScriptPropertyCacheTests` — 3 tests. Category: Unit.

| Test                                                                         | Kind | Verifies                                                                                 |
|------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `ASecondCaptureOfTheSameScriptReturnsTheParsedPropertiesWithoutParsingAgain` | Fact | A second capture of the same script returns the parsed properties without parsing again. |
| `AChangedScriptIsParsedAgain`                                                | Fact | A changed script is parsed again.                                                        |
| `TheSameTextInTheOtherLanguageIsNotMistakenForTheCachedParse`                | Fact | The same text in the other language is not mistaken for the cached parse.                |

### ModelIntegrityRulesTests

`Jube.Test.Engine.Integrity.ModelIntegrityRulesTests` — 12 tests. Category: Unit.

| Test                                                                  | Kind | Verifies                                                                        |
|-----------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `DependencyFindingsSeparateBrokenActiveEntitiesFromInactiveOnes`      | Fact | Dependency findings separate broken active entities from inactive ones.         |
| `OnlyActiveEntitiesTheEngineFailedToCompileAreErrors`                 | Fact | Only active entities the engine failed to compile are errors.                   |
| `ConfigurationFindingsCoverTheModelTtlCountersAndSearchWindows`       | Fact | Configuration findings cover the model ttl counters and search windows.         |
| `WithoutAnEngineOnlyTheNodesAreChecked`                               | Fact | Without an engine only the nodes are checked.                                   |
| `TheEnginesLoadedEntitiesAreComparedWithTheActiveOnes`                | Fact | The engines loaded entities are compared with the active ones.                  |
| `ALiveInstanceWithNoStateForTheModelHasNotLoadedIt`                   | Fact | A live instance with no state for the model has not loaded it.                  |
| `EveryFindingCarriesAMessageKeyWhoseResourceTakesExactlyItsArguments` | Fact | Every finding carries a message key whose resource takes exactly its arguments. |
| `AnInactiveModelIsNotExpectedToBeLoaded`                              | Fact | An inactive model is not expected to be loaded.                                 |
| `TheSnapshotRecordsWhatTheEngineModelHasLoadedAndWhetherItStarted`    | Fact | The snapshot records what the engine model has loaded and whether it started.   |
| `TheGraphDrawsUsesToTheUsedWithMissingNamesAsTheirOwnNodes`           | Fact | The graph draws uses to the used with missing names as their own nodes.         |
| `AFocusKeepsOnlyTheNeighbourhoodWithinTheRadius`                      | Fact | A focus keeps only the neighbourhood within the radius.                         |
| `ABigGraphKeepsTheMostConnectedNodesAndSaysSo`                        | Fact | A big graph keeps the most connected nodes and says so.                         |

## Metrics

### EtcdApiResponseTests

`Jube.Test.Engine.Metrics.EtcdApiResponseTests` — 7 tests. Category: Unit.

| Test                                                       | Kind   | Verifies                                                            |
|------------------------------------------------------------|--------|---------------------------------------------------------------------|
| `AMissingCredentialIsRejectedRatherThanReadAsAPayload`     | Fact   | A missing credential is rejected rather than read as a payload.     |
| `AnInvalidTokenIsRejectedRatherThanReadAsAPayload`         | Fact   | An invalid token is rejected rather than read as a payload.         |
| `AnAuthenticatedMaintenanceStatusIsRead`                   | Fact   | An authenticated maintenance status is read.                        |
| `AnErrorEnvelopeReturnedWithASuccessStatusIsStillRejected` | Fact   | An error envelope returned with a success status is still rejected. |
| `AnEmptyBodyIsRejected`                                    | Theory | An empty body is rejected.                                          |
| `ABodyThatIsNotAJsonObjectIsRejected`                      | Theory | A body that is not a json object is rejected.                       |
| `AServerErrorWithNoEtcdEnvelopeStillReportsItsStatus`      | Fact   | A server error with no etcd envelope still reports its status.      |

## Override

### OverrideModelSyncTests

`Jube.Test.Engine.Override.OverrideModelSyncTests` — 14 tests. Category: Service. Collection: Database.

| Test                                                                 | Kind | Verifies                                                                                                    |
|----------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------|
| `SyncKeepsEverySuppressedValueHeldAgainstOneKeyAsync`                | Fact | Sync keeps every suppressed value held against one key.                                                     |
| `SyncKeepsSuppressedValuesAcrossSeveralKeysAsync`                    | Fact | Sync keeps suppressed values across several keys.                                                           |
| `SyncKeepsEveryActivationRuleHeldAgainstOneValueAsync`               | Fact | Sync keeps every activation rule held against one value.                                                    |
| `SyncKeepsEveryValueHeldAgainstOneActivationRuleKeyAsync`            | Fact | Sync keeps every value held against one activation rule key.                                                |
| `SyncMergesModelAndActivationRuleOverridesOntoOneValueAsync`         | Fact | Sync merges model and activation rule overrides onto one value.                                             |
| `SyncCarriesTheForceOverrideKindAsync`                               | Fact | Sync carries the force override kind.                                                                       |
| `SyncLetsForceWinWhereBothKindsAreHeldForOneActivationRuleAsync`     | Fact | Sync lets force win where both kinds are held for one activation rule.                                      |
| `SyncSkipsExpiredAndDeletedOverridesAsync`                           | Fact | Sync skips expired and deleted overrides.                                                                   |
| `SyncReplacesThePreviousOverridesRatherThanAccumulatingAsync`        | Fact | Sync replaces the previous overrides rather than accumulating.                                              |
| `SyncIgnoresAForceOverrideThatHasNeverBeenApprovedAsync`             | Fact | Sync ignores a Force override that has never been approved, and keeps a Suppress override.                  |
| `SyncIgnoresARejectedForceOverrideAsync`                             | Fact | Sync ignores a rejected Force override at both the model and the rule level.                                |
| `SyncAppliesAnApprovedForceOverrideAsync`                            | Fact | Sync applies an approved Force override.                                                                    |
| `SyncKeepsTheApprovedVersionLiveWhileAnEditOrARemovalIsPendingAsync` | Fact | Sync keeps the approved version live while a removal is pending, and drops it once the removal is approved. |
| `SyncStillSkipsAnApprovedForceOverrideThatHasExpiredAsync`           | Fact | Sync still skips an approved Force override that has expired.                                               |

## Sanctions

### LevenshteinDistanceTests

`Jube.Test.Engine.Sanctions.LevenshteinDistanceTests` — 39 tests. Category: Unit.

| Test                                                                                        | Kind   | Verifies                                                                                                   |
|---------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------|
| `CheckMultipartStringWithNullOrBlankInputReturnsNoMatches`                                  | Theory | Check multipart string with null or blank input returns no matches.                                        |
| `CheckMultipartStringReturnsMatchesInAscendingEntryIdOrderWhateverTheInsertionOrder`        | Fact   | Matches come back in ascending entry id order, so First and Last aggregation is deterministic.             |
| `CheckMultipartStringWithNoSanctionEntriesReturnsNoMatches`                                 | Fact   | Check multipart string with no sanction entries returns no matches.                                        |
| `CheckMultipartStringWhereEveryInputTokenIsAStopTokenReturnsNoMatches`                      | Fact   | Check multipart string where every input token is a stop token returns no matches.                         |
| `CheckMultipartStringWithEntryThatHasNoUsableTokensIsSkipped`                               | Fact   | Check multipart string with entry that has no usable tokens is skipped.                                    |
| `CheckMultipartStringWithExactMatchReturnsZeroDistance`                                     | Fact   | Check multipart string with exact match returns zero distance.                                             |
| `CheckMultipartStringWithExactMatchIsCaseInsensitive`                                       | Fact   | Check multipart string with exact match is case insensitive.                                               |
| `CheckMultipartStringNormalizesDiacriticsBeforeComparing`                                   | Fact   | Check multipart string normalizes diacritics before comparing.                                             |
| `CheckMultipartStringStripsPunctuationBeforeComparing`                                      | Fact   | Check multipart string strips punctuation before comparing.                                                |
| `CheckMultipartStringWithOneCharacterEditWithinThresholdMatches`                            | Fact   | Check multipart string with one character edit within threshold matches.                                   |
| `CheckMultipartStringWithEditDistanceBeyondMaxDistanceIsRejected`                           | Fact   | Check multipart string with edit distance beyond max distance is rejected.                                 |
| `CheckMultipartStringWithEditDistanceExactlyAtMaxDistanceMatches`                           | Fact   | Check multipart string with edit distance exactly at max distance matches.                                 |
| `CheckMultipartStringWithCompletelyUnrelatedNameIsRejected`                                 | Fact   | Check multipart string with completely unrelated name is rejected.                                         |
| `CheckMultipartStringIgnoresConfiguredHonorificsOnBothSides`                                | Fact   | Check multipart string ignores configured honorifics on both sides.                                        |
| `CheckMultipartStringSingleCharacterTokensAreAlwaysIgnoredRegardlessOfStopTokens`           | Fact   | Check multipart string single character tokens are always ignored regardless of stop tokens.               |
| `CheckMultipartStringWithCoverageRatioBelowHalfIsRejected`                                  | Fact   | Check multipart string with coverage ratio below half is rejected.                                         |
| `CheckMultipartStringWithCoverageRatioExactlyAtHalfIsAccepted`                              | Fact   | Check multipart string with coverage ratio exactly at half is accepted.                                    |
| `CheckMultipartStringWithNoMaxCoverageRatioConfiguredStillRejectsAMuchLongerInputByDefault` | Fact   | Check multipart string with no max coverage ratio configured still rejects a much longer input by default. |
| `CheckMultipartStringWithMaxCoverageRatioExplicitlyRaisedAllowsTheLongerInputThrough`       | Fact   | Check multipart string with max coverage ratio explicitly raised allows the longer input through.          |
| `CheckMultipartStringWithMaxCoverageRatioRejectsMuchLongerInputThanEntry`                   | Fact   | Check multipart string with max coverage ratio rejects much longer input than entry.                       |
| `CheckMultipartStringWithMaxCoverageRatioAllowsInputWithinTheConfiguredRatio`               | Fact   | Check multipart string with max coverage ratio allows input within the configured ratio.                   |
| `CheckMultipartStringWithMaxDistanceRatioRejectsProportionallyLargeEditOnShortToken`        | Fact   | Check multipart string with max distance ratio rejects proportionally large edit on short token.           |
| `CheckMultipartStringWithMaxDistanceRatioStillAllowsProportionallySmallEditOnLongToken`     | Fact   | Check multipart string with max distance ratio still allows proportionally small edit on long token.       |
| `CheckMultipartStringWithMaxDistanceRatioNeverAllowsBelowOneCharacterOfSlack`               | Fact   | Check multipart string with max distance ratio never allows below one character of slack.                  |
| `CheckMultipartStringDoesNotLetTwoInputTokensClaimTheSameEntryToken`                        | Fact   | Check multipart string does not let two input tokens claim the same entry token.                           |
| `CheckMultipartStringReturnsWorstNotBestPairDistanceAcrossMultipleTokens`                   | Fact   | Check multipart string returns worst not best pair distance across multiple tokens.                        |
| `CheckMultipartStringCombinesTokensFromMultipleElementValuesForOneEntry`                    | Fact   | Check multipart string combines tokens from multiple element values for one entry.                         |
| `CheckMultipartStringReturnsOnlyEntriesThatMatchFromALargerSet`                             | Fact   | Check multipart string returns only entries that match from a larger set.                                  |
| `CheckMultipartStringAcrossManyEntriesIsThreadSafeAndDeterministicInResultSet`              | Fact   | Check multipart string across many entries is thread safe and deterministic in result set.                 |
| `CheckMultipartStringEntryWithFewerTokensThanInputIgnoresInputsExtraDistinguishingToken`    | Fact   | Check multipart string entry with fewer tokens than input ignores inputs extra distinguishing token.       |
| `DefaultMaxDistanceRatioConstantMatchesTheDocumentedServerWideDefault`                      | Fact   | Default max distance ratio constant matches the documented server wide default.                            |
| `DefaultMaxCoverageRatioConstantMatchesTheDocumentedServerWideDefault`                      | Fact   | Default max coverage ratio constant matches the documented server wide default.                            |
| `DefaultConstructorAppliesTheDocumentedMaxDistanceRatioAutomatically`                       | Fact   | Default constructor applies the documented max distance ratio automatically.                               |
| `ParseNullableDistanceRatioWithUnparsableInputReturnsNull`                                  | Theory | Parse nullable distance ratio with unparsable input returns null.                                          |
| `ParseNullableDistanceRatioParsesAValidValue`                                               | Fact   | Parse nullable distance ratio parses a valid value.                                                        |
| `ParseNullableDistanceRatioClampsToUnitInterval`                                            | Theory | Parse nullable distance ratio clamps to unit interval.                                                     |
| `ParseNullableCoverageRatioWithUnparsableInputReturnsNull`                                  | Theory | Parse nullable coverage ratio with unparsable input returns null.                                          |
| `ParseNullableCoverageRatioParsesAValidValue`                                               | Fact   | Parse nullable coverage ratio parses a valid value.                                                        |
| `ParseNullableCoverageRatioClampsNegativeToZeroButHasNoUpperBound`                          | Fact   | Parse nullable coverage ratio clamps negative to zero but has no upper bound.                              |

### SanctionAggregationCalculatorTests

`Jube.Test.Engine.Sanctions.SanctionAggregationCalculatorTests` — 37 tests. Category: Unit.

| Test                                                                                     | Kind   | Verifies                                                                                            |
|------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `CalculateSumWithEmptyCollectionReturnsNull`                                             | Fact   | Calculate sum with empty collection returns null.                                                   |
| `CalculateSumAddsAllDistances`                                                           | Fact   | Calculate sum adds all distances.                                                                   |
| `CalculateSumWithSingleZeroDistanceReturnsZeroNotNull`                                   | Fact   | Calculate sum with single zero distance returns zero not null.                                      |
| `CalculateCountWithEmptyCollectionReturnsNull`                                           | Fact   | Calculate count with empty collection returns null.                                                 |
| `CalculateCountReturnsNumberOfMatches`                                                   | Fact   | Calculate count returns number of matches.                                                          |
| `CalculateMaxWithEmptyCollectionReturnsNull`                                             | Fact   | Calculate max with empty collection returns null.                                                   |
| `CalculateMaxReturnsWorstMatch`                                                          | Fact   | Calculate max returns worst match.                                                                  |
| `CalculateMinWithEmptyCollectionReturnsNull`                                             | Fact   | Calculate min with empty collection returns null.                                                   |
| `CalculateMinReturnsBestMatch`                                                           | Fact   | Calculate min returns best match.                                                                   |
| `CalculateFirstWithEmptyCollectionReturnsNull`                                           | Fact   | Calculate first with empty collection returns null.                                                 |
| `CalculateFirstReturnsElementAtIndexZeroRegardlessOfValue`                               | Fact   | Calculate first returns element at index zero regardless of value.                                  |
| `CalculateLastWithEmptyCollectionReturnsNull`                                            | Fact   | Calculate last with empty collection returns null.                                                  |
| `CalculateLastReturnsFinalElementRegardlessOfValue`                                      | Fact   | Calculate last returns final element regardless of value.                                           |
| `CalculateFirstAndLastAreSameElementForSingleMatch`                                      | Fact   | Calculate first and last are same element for single match.                                         |
| `CalculateAverageWithEmptyCollectionReturnsNull`                                         | Fact   | Calculate average with empty collection returns null.                                               |
| `CalculateAverageDividesSumByCount`                                                      | Fact   | Calculate average divides sum by count.                                                             |
| `CalculateAverageWithAllZeroDistancesReturnsZeroNotNull`                                 | Fact   | Calculate average with all zero distances returns zero not null.                                    |
| `CalculateAverageWithNonIntegerResultIsNotTruncated`                                     | Fact   | Calculate average with non integer result is not truncated.                                         |
| `CalculateDispatchesToTheCorrectAggregationForEachKnownTypeId`                           | Theory | Calculate dispatches to the correct aggregation for each known type id.                             |
| `CalculateWithUnknownAggregationTypeIdFallsBackToAverage`                                | Fact   | Calculate with unknown aggregation type id falls back to average.                                   |
| `CalculateWithZeroAggregationTypeIdFallsBackToAverage`                                   | Fact   | Calculate with zero aggregation type id falls back to average.                                      |
| `CalculateWithConfidenceTypeIdDispatchesToConfidence`                                    | Fact   | Calculate with confidence type id dispatches to confidence.                                         |
| `CalculateConfidenceWithEmptyCollectionReturnsNull`                                      | Fact   | Calculate confidence with empty collection returns null.                                            |
| `CalculateConfidenceWithSingleMatchIsPureClosenessOfThatDistance`                        | Fact   | Calculate confidence with single match is pure closeness of that distance.                          |
| `CalculateConfidenceWithSingleExactMatchIsOne`                                           | Fact   | Calculate confidence with single exact match is one.                                                |
| `CalculateConfidenceWithTwoIdenticalDistancesShortCircuitsOnZeroStdDevToCloseness`       | Fact   | Calculate confidence with two identical distances short circuits on zero std dev to closeness.      |
| `CalculateConfidenceWithExactlyTwoDistinctDistancesIsFiniteNotNaN`                       | Fact   | Calculate confidence with exactly two distinct distances is finite not na n.                        |
| `CalculateConfidenceWithTwoDistinctDistancesIsSymmetricUnderReordering`                  | Fact   | Calculate confidence with two distinct distances is symmetric under reordering.                     |
| `CalculateConfidenceWithTwoDistinctDistancesWidelySeparatedIsHigherThanCloselySeparated` | Fact   | Calculate confidence with two distinct distances widely separated is higher than closely separated. |
| `CalculateConfidenceWithThreeMatchesUsesSkewAdjustedReliability`                         | Fact   | Calculate confidence with three matches uses skew adjusted reliability.                             |
| `CalculateConfidenceWithFiveEvenlySpacedMatches`                                         | Fact   | Calculate confidence with five evenly spaced matches.                                               |
| `CalculateConfidenceWithTwoNearDuplicatesAndOneOutlierIsLowerThanIsolatedMatch`          | Fact   | Calculate confidence with two near duplicates and one outlier is lower than isolated match.         |
| `CalculateConfidenceWithManyFarMatchesAndOneExactMatchIsHigh`                            | Fact   | Calculate confidence with many far matches and one exact match is high.                             |
| `CalculateConfidenceIsRoundedToFourDecimalPlaces`                                        | Fact   | Calculate confidence is rounded to four decimal places.                                             |
| `CalculateConfidenceNeverExceedsOne`                                                     | Fact   | Calculate confidence never exceeds one.                                                             |
| `CalculateConfidenceIsNeverNegative`                                                     | Fact   | Calculate confidence is never negative.                                                             |
| `CalculateConfidenceIsNeverNaNAcrossASweepOfClusterSizes`                                | Fact   | Calculate confidence is never na n across a sweep of cluster sizes.                                 |

### SanctionEntryFileImporterReconciliationTests

`Jube.Test.Engine.Sanctions.SanctionEntryFileImporterReconciliationTests` — 9 tests. Category: Service. Collection:
Database.

| Test                                                                                 | Kind | Verifies                                                                                       |
|--------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `AReconcileThatWouldDelistMostOfALargeSourceIsRefusedAsync`                          | Fact | Reconciliation that would delist more than half of 100 or more entries is skipped.             |
| `AReconcileWithinTheSafetyLimitStillDelistsTheMissingRowsOfALargeSourceAsync`        | Fact | A smaller removal on a large source still applies.                                             |
| `ReloadingTheIdenticalFileASecondTimeLeavesEveryRowUnchangedAsync`                   | Fact | Reloading the identical file a second time leaves every row unchanged.                         |
| `AReloadWhoseFileNoLongerContainsARowSoftDeletesOnlyThatRowAsync`                    | Fact | A reload whose file no longer contains a row soft deletes only that row.                       |
| `ARowThatReappearsInALaterFileAfterBeingRemovedIsRevivedNotDuplicatedAsync`          | Fact | A row that reappears in a later file after being removed is revived not duplicated.            |
| `ReconcileRemovedAsyncWithEmptyHashesDoesNotWipeOutTheWholeSourceAsync`              | Fact | Reconcile removed async with empty hashes does not wipe out the whole source.                  |
| `ReconcileRemovedAsyncWithEmptyHashesLogsAtWarnNotInfoAsync`                         | Fact | Reconcile removed async with empty hashes logs at warn not info.                               |
| `ReconcileRemovedAsyncNeverTouchesRowsBelongingToAnotherSourceAsync`                 | Fact | Reconcile removed async never touches rows belonging to another source.                        |
| `WhenEveryRowInASourceIsGenuinelyGoneReconcileRemovedAsyncSoftDeletesAllOfThemAsync` | Fact | When every row in a source is genuinely gone reconcile removed async soft deletes all of them. |

### SanctionEntryFileImporterSdnIntegrationTests

`Jube.Test.Engine.Sanctions.SanctionEntryFileImporterSdnIntegrationTests` — 12 tests. Category: Service. Collection:
SanctionsSdnLoad.

| Test                                                                       | Kind   | Verifies                                                                              |
|----------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------|
| `TheLoadParsedEveryRowAndRejectedExactlyTheOneKnownMalformedTrailingLine`  | Fact   | The load parsed every row and rejected exactly the one known malformed trailing line. |
| `OnItsFirstEverLoadEveryPersistedRowWasAFreshInsertNotARevivalOrNoOp`      | Fact   | On its first ever load every persisted row was a fresh insert not a revival or no op. |
| `EveryHashParsedFromTheFileIsUnique`                                       | Fact   | Every hash parsed from the file is unique.                                            |
| `ThePersistedRowCountForTheSourceExactlyMatchesTheInsertedCountAsync`      | Fact   | The persisted row count for the source exactly matches the inserted count.            |
| `EveryPersistedRowHasANonEmptyHashElementValueAndReferenceAsync`           | Fact   | Every persisted row has a non empty hash element value and reference.                 |
| `NoTwoPersistedRowsShareTheSameHashAsync`                                  | Fact   | No two persisted rows share the same hash.                                            |
| `KnownRealSdnEntriesArePersistedWithTheirExactNameAsync`                   | Theory | Known real sdn entries are persisted with their exact name.                           |
| `AnEntryWithAnEmbeddedCommaInItsQuotedNameIsNotTruncatedAtTheCommaAsync`   | Fact   | An entry with an embedded comma in its quoted name is not truncated at the comma.     |
| `ThePayloadColumnRetainsTheFullOriginalRawRowAsync`                        | Fact   | The payload column retains the full original raw row.                                 |
| `TheImportAuditRowRecordsCountsThatAgreeWithWhatWasActuallyPersistedAsync` | Fact   | The import audit row records counts that agree with what was actually persisted.      |
| `TheRejectionAuditRowMatchesTheOneKnownMalformedTrailingLineAsync`         | Fact   | The rejection audit row matches the one known malformed trailing line.                |
| `GetAsyncAcrossAllSourcesStillIncludesOurIsolatedSourcesRowsAsync`         | Fact   | Get async across all sources still includes our isolated sources rows.                |

### SanctionStopTokenSynchroniserTests

`Jube.Test.Engine.Sanctions.SanctionStopTokenSynchroniserTests` — 5 tests. Category: Unit.

| Test                                             | Kind | Verifies                                                    |
|--------------------------------------------------|------|-------------------------------------------------------------|
| `SynchroniseAddsNewTokensWithTheirCategory`      | Fact | Synchronise adds new tokens with their category.            |
| `SynchroniseRemovesTokensThatAreNoLongerLive`    | Fact | Synchronise removes tokens that are no longer in the table. |
| `SynchroniseUpdatesTheCategoryOfAnExistingToken` | Fact | Synchronise updates the category of an existing token.      |
| `SynchroniseWithNoLiveTokensEmptiesTheSet`       | Fact | Synchronise with no live tokens empties the set.            |
| `SynchroniseIgnoresBlankTokens`                  | Fact | Synchronise ignores blank tokens.                           |

### SanctionTextFoldingTests

`Jube.Test.Engine.Sanctions.SanctionTextFoldingTests` — 13 tests. Category: Unit.

| Test                                                                                  | Kind   | Verifies                                                                                                            |
|---------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------|
| `FoldCollapsesCompatibilityFormsFormatCharactersAndWhitespace`                        | Theory | Full-width letters, soft hyphen, zero-width space, bidi controls, tabs and ligatures fold to plain lower-case text. |
| `FoldRemovesArabicShortVowelMarksFromBothSides`                                       | Fact   | Arabic with and without short vowels folds to the same text.                                                        |
| `FoldKeepsGeorgianAndCyrillicLettersIntactAndLowersCyrillic`                          | Fact   | Georgian is untouched and Cyrillic is lower-cased.                                                                  |
| `AFullWidthQueryMatchesAnAsciiEntryAtDistanceZero`                                    | Fact   | A full-width query matches an ASCII entry at distance 0.                                                            |
| `AQueryPaddedWithZeroWidthSpacesStillMatchesAtDistanceZero`                           | Fact   | Zero-width padding does not evade matching.                                                                         |
| `NormalizeElementValueAppliesTheSameFolding`                                          | Fact   | The loader-side normaliser uses the same folding.                                                                   |
| `CachedEntryTokensGiveTheSameMatchesAsFreshEntriesAndAreRefreshedWhenTheValueChanges` | Fact   | Cached entry tokens give the same matches as fresh entries and are refreshed when the value changes.                |
| `FoldingIsIdempotent`                                                                 | Fact   | Folding is idempotent.                                                                                              |
| `ACyrillicLookalikeSpellingInTheListIsFoundByTheLatinQueryBecauseTheLoaderFoldsIt`    | Fact   | A cyrillic lookalike spelling in the list is found by the latin query because the loader folds it.                  |
| `ACyrillicLookalikeSpellingOfAListedLatinNameIsFoundAtDistanceZero`                   | Fact   | A cyrillic lookalike spelling of a listed latin name is found at distance zero.                                     |
| `IsMixedScriptFlagsLatinWordsContainingCyrillicOrGreekLetters`                        | Theory | Is mixed script flags latin words containing cyrillic or greek letters.                                             |
| `FoldLeavesLegitimateNonLatinNamesUncorrupted`                                        | Theory | Fold leaves legitimate non latin names uncorrupted.                                                                 |
| `FoldMapsLookalikeCyrillicAndGreekLettersToLatinWhenTheWholeWordCanBeRead`            | Theory | Fold maps lookalike cyrillic and greek letters to latin when the whole word can be read.                            |

### SanctionEntryFileImporterIntegrityTests

`Jube.Test.Engine.Sanctions.SanctionEntryFileImporterIntegrityTests` — 2 tests. Category: Unit.

| Test                                                     | Kind | Verifies                                                                                   |
|----------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `AFileThatEndsInAReadFaultIsReportedAsNotCompletedAsync` | Fact | A read fault part way through is reported as not completed, so reconciliation can skip it. |
| `AFileReadToTheEndIsReportedAsCompletedAsync`            | Fact | A normal file is reported as completed.                                                    |

### SanctionEntryFileImporterTests

`Jube.Test.Engine.Sanctions.SanctionEntryFileImporterTests` — 34 tests. Category: Unit.

| Test                                                                                 | Kind   | Verifies                                                                                                                                              |
|--------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ImportAsyncParsesASimpleRowIntoARecordAsync`                                        | Fact   | Import async parses a simple row into a record.                                                                                                       |
| `ImportAsyncSkipsTheConfiguredNumberOfHeaderRowsAsync`                               | Fact   | Import async skips the configured number of header rows.                                                                                              |
| `ImportAsyncWithSkipGreaterThanRowCountProducesNoRecordsAndNoRejectionsAsync`        | Fact   | Import async with skip greater than row count produces no records and no rejections.                                                                  |
| `ImportAsyncHandlesFieldsWithEmbeddedCommasViaQuotingAsync`                          | Fact   | Import async handles fields with embedded commas via quoting.                                                                                         |
| `ImportAsyncCombinesMultipleColumnsWhenMultiPartStringIndexListsSeveralIndicesAsync` | Fact   | Import async combines multiple columns when multi part string index lists several indices.                                                            |
| `ImportAsyncFallsBackToColumnZeroWhenAMultiPartIndexTokenIsNotANumberAsync`          | Fact   | Import async falls back to column zero when a multi part index token is not a number.                                                                 |
| `ImportAsyncCapturesTheFullRawRowAsThePayloadAsync`                                  | Fact   | Import async captures the full raw row as the payload.                                                                                                |
| `ImportAsyncRejectsRowsWithOnlyOneFieldAsInsufficientAsync`                          | Fact   | Import async rejects rows with only one field as insufficient.                                                                                        |
| `ImportAsyncRejectsEveryDataRowWhenReferenceIndexIsNotConfiguredAsync`               | Fact   | Import async rejects every data row when reference index is not configured.                                                                           |
| `ImportAsyncRejectsARowThatThrowsDuringBuildAsParseErrorAndContinuesAsync`           | Fact   | Import async rejects a row that throws during build as parse error and continues.                                                                     |
| `ImportAsyncEmptyFileProducesNoRecordsNoRejectionsAndEmptyHashesAsync`               | Fact   | Import async empty file produces no records no rejections and empty hashes.                                                                           |
| `ImportAsyncWithNullOnRejectedCallbackSwallowsRejectionsWithoutThrowingAsync`        | Fact   | Import async with null on rejected callback swallows rejections without throwing.                                                                     |
| `ImportAsyncProducesTheSameHashForTheSameSourceElementAndReferenceAsync`             | Fact   | Import async produces the same hash for the same source element and reference.                                                                        |
| `ImportAsyncProducesADifferentHashForADifferentSourceAsync`                          | Fact   | Import async produces a different hash for a different source.                                                                                        |
| `ImportAsyncProducesADifferentHashForADifferentReferenceAsync`                       | Fact   | Import async produces a different hash for a different reference.                                                                                     |
| `ImportAsyncHashMatchesTheDocumentedMd5OfSourceIdPlusElementPlusReferenceAsync`      | Fact   | Import async hash matches the documented md5 of source id plus element plus reference.                                                                |
| `ImportAsyncResultHashesContainsOnlySuccessfullyParsedRowsAsync`                     | Fact   | Import async result hashes contains only successfully parsed rows.                                                                                    |
| `NormalizeElementValueLowercasesStripsDiacriticsAndSpacesPunctuation`                | Theory | Normalize element value lowercases, strips diacritics and spaces punctuation.                                                                         |
| `NormalizeElementValueSplitsHyphenExactlyAsMatchTimeTokenizationDoes`                | Fact   | Normalize element value splits a hyphen exactly as match-time tokenization does.                                                                      |
| `ListEntryAndScreenedNameMatchAtDistanceZeroWhateverPunctuationEachSideUses`         | Theory | A list entry and a screened name match at distance zero whatever punctuation each side uses (hyphens, dots, commas, apostrophes).                     |
| `ImportAsyncParsesTheUkSanctionsListLayoutUsingTheCorrectedSourceMappingAsync`       | Fact   | Import async parses the UK sanctions list layout (report date line, header, name columns 4-9, unique id reference) with the corrected source mapping. |
| `ImportAsyncParsesTheOfacAlternateNamesLayoutUsingTheCorrectedSourceMappingAsync`    | Fact   | Import async parses the OFAC alternate names layout (comma delimited, name column 3, entity number reference) with the corrected source mapping.      |
| `ImportAsyncRejectsTheOfacAlternateNamesLayoutUnderTheOriginalSemicolonMappingAsync` | Fact   | The original semicolon mapping rejects every alternate names row, which is why the source loaded nothing.                                             |
| `ImportAsyncParsesTheEntireRealSdnFileAndReportsConsistentCountsAsync`               | Fact   | Import async parses the entire real sdn file and reports consistent counts.                                                                           |
| `ImportAsyncParsesSpecificKnownSdnRowsCorrectlyAsync`                                | Theory | Import async parses specific known sdn rows correctly.                                                                                                |
| `ImportAsyncOnTheRealSdnFileProducesNormalizedTokensThatStillMatchAtQueryTimeAsync`  | Fact   | Import async on the real sdn file produces normalized tokens that still match at query time.                                                          |
| `ImportAsyncLoadsEachAliasAsItsOwnEntryWithTheSameReferenceAsync`                    | Fact   | Each alias is loaded as its own entry with the same reference as the entity.                                                                          |
| `ImportAsyncSkipsRowsWhoseFilterColumnIsNotAnAcceptedValueAsync`                     | Fact   | Rows whose filter column is not an accepted value are skipped and not counted as rejected.                                                            |
| `ImportAsyncComparesTheFilterIgnoringCaseAndSpacesAsync`                             | Fact   | The filter is compared ignoring case and spaces.                                                                                                      |
| `ImportAsyncAliasHashesAreStableAndDifferFromThePrimaryAsync`                        | Fact   | Alias hashes are stable between loads and differ from the primary name.                                                                               |
| `ImportAsyncWithAnAliasColumnButNoSeparatorSplitsOnSemicolonsAsync`                  | Fact   | An alias column with no separator splits on semicolons.                                                                                               |
| `ImportAsyncAliasedEntriesStillMatchAtQueryTimeAsync`                                | Fact   | An aliased entry matches an alias typed at query time.                                                                                                |
| `ImportAsyncLoadsEachNameOfAUsRestrictedPartiesFileWithTheSeededColumnsAsync`        | Fact   | A US Restricted Parties file loads every name with the seeded column settings.                                                                        |
| `TheUsRestrictedPartiesSourceIsSeededSwitchedOnAndOnlyWhenAbsent`                    | Fact   | The source is seeded switched on and only when absent.                                                                                                |

### SanctionsChangePollConfigurationTests

`Jube.Test.Engine.Sanctions.SanctionsChangePollConfigurationTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                         | Kind   | Verifies                                                                                |
|------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------|
| `TheIntervalFallsBackToTheDefault_WhenItIsMissingGarbageZeroOrNegative`      | Theory | The interval falls back to the default when it is missing garbage zero or negative.     |
| `WhenTheFlagIsFalse_NothingIsPolled_AndANewImportIsNotNoticedAsync`          | Fact   | When the flag is false nothing is polled and a new import is not noticed.               |
| `WhenTheFlagIsNotSet_TheDefaultPollsAndPicksUpANewImportAsync`               | Fact   | When the flag is not set the default polls and picks up a new import.                   |
| `AZeroNegativeOrGarbageInterval_FallsBackToTheDefault_AndDoesNotSpinAsync`   | Theory | A zero negative or garbage interval falls back to the default and does not spin.        |
| `AnIntervalAtOrAboveTheWait_IsOneSliceThatStillChecksAtTheEndOfTheWaitAsync` | Fact   | An interval at or above the wait is one slice that still checks at the end of the wait. |

### SanctionsChangePollTests

`Jube.Test.Engine.Sanctions.SanctionsChangePollTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                          | Kind | Verifies                                                                           |
|-------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `ANewImport_BecomesVisibleInTheCache_WithoutWaitingForTheLoaderIntervalAsync` | Fact | A new import becomes visible in the cache without waiting for the loader interval. |
| `EntriesRemovedByALaterImport_LeaveTheCacheAsync`                             | Fact | Entries removed by a later import leave the cache.                                 |
| `WhenNothingHasBeenImported_TheCacheIsNotReloadedAsync`                       | Fact | When nothing has been imported the cache is not reloaded.                          |
| `AFailingFingerprintQuery_DoesNotEndTheLoop_AndTheNextPollRecoversAsync`      | Fact | A failing fingerprint query does not end the loop and the next poll recovers.      |
| `ACancellation_EndsTheLoopPromptlyAsync`                                      | Fact | A cancellation ends the loop promptly.                                             |

## Ttl counter

### SanctionsTaskStarterFailureFilterTests

`Jube.Test.Engine.Sanctions.SanctionsTaskStarterFailureFilterTests` — 3 tests.
Category: Unit.

| Test                                                                       | Kind | Verifies                                                                                 |
|----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `ADownloadThatTimedOutIsAFailureOfThatListWhileTheNodeIsNotStopping`       | Fact | A download that timed out is a failure of that list while the node is not stopping.      |
| `ACancellationRaisedBecauseTheNodeIsStoppingIsNotAFailureAndEndsTheLoader` | Fact | A cancellation raised because the node is stopping is not a failure and ends the loader. |
| `AnyOtherExceptionIsAFailureWhetherOrNotTheNodeIsStopping`                 | Fact | Any other exception is a failure whether or not the node is stopping.                    |

### TtlCounterDeprecationTimingTests

`Jube.Test.Engine.TtlCounter.TtlCounterDeprecationTimingTests` — 13 tests. Category: Service. Collection: Database.

| Test                                                                                        | Kind   | Verifies                                                                                             |
|---------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `OnlineAggregationCountExcludesAnEntryOnceItAgesPastTheIntervalAsync`                       | Fact   | Online aggregation count excludes an entry once it ages past the interval.                           |
| `OnlineAggregationSumExcludesEntriesOnceTheyAgePastTheIntervalAsync`                        | Fact   | Online aggregation sum excludes entries once they age past the interval.                             |
| `OnlineAggregationIncludesOnlyTheEntryStillWithinTheWindowWhenAnOlderOneHasAgedOutAsync`    | Fact   | Online aggregation includes only the entry still within the window when an older one has aged out.   |
| `OnlineAggregationIncludesAnEntryExactlyOnTheWindowsLowerBoundaryAsync`                     | Fact   | Online aggregation includes an entry exactly on the windows lower boundary.                          |
| `OnlineAggregationDoesNotCrossContaminateBetweenDifferentDataValuesAsync`                   | Fact   | Online aggregation does not cross contaminate between different data values.                         |
| `BatchAdministrationDecrementsAndRemovesAnExpiredCountCounterWithinAShortRealDelayAsync`    | Fact   | Batch administration decrements and removes an expired count counter within a short real delay.      |
| `BatchAdministrationDecrementsAndRemovesAnExpiredSumCounterWithinAShortRealDelayAsync`      | Fact   | Batch administration decrements and removes an expired sum counter within a short real delay.        |
| `BatchAdministrationDoesNotPruneACounterWellBeforeItsLongerIntervalHasElapsedAsync`         | Fact   | Batch administration does not prune a counter well before its longer interval has elapsed.           |
| `BatchAdministrationNeverPrunesALiveForeverCounterAsync`                                    | Fact   | Batch administration never prunes a live forever counter.                                            |
| `BatchAdministrationPrunesAZeroIntervalCounterOnAnEarlyCycleAsync`                          | Fact   | Batch administration prunes a zero interval counter on an early cycle.                               |
| `BatchAdministrationHandlesMultipleCountersOnTheSameModelIndependentlyAsync`                | Fact   | Batch administration handles multiple counters on the same model independently.                      |
| `BatchAdministrationNeverTouchesAModelThatIsNotStartedAsync`                                | Fact   | Batch administration never touches a model that is not started.                                      |
| `BatchAdministrationWindsBackEveryIntervalUnitAndValueOnceTheReferenceDateJumpsPastItAsync` | Theory | Batch administration winds back every interval unit and value once the reference date jumps past it. |

### TtlCounterModelSyncTests

`Jube.Test.Engine.TtlCounter.TtlCounterModelSyncTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                  |
|-----------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `SyncPopulatesTheInMemoryCounterFromARealRowIncludingNullFieldDefaultsAsync`      | Fact | Sync populates the in memory counter from a real row including null field defaults.       |
| `SyncSkipsAnInactiveCounterDefinitionAsync`                                       | Fact | Sync skips an inactive counter definition.                                                |
| `ASyncedCounterIsPickedUpByTheRealAdministrationLoopAndDeprecatesOnScheduleAsync` | Fact | A synced counter is picked up by the real administration loop and deprecates on schedule. |

### ModelsInScopeExtensionsTests

`Jube.Test.Engine.EntityAnalysisModelManager.SynchronisationScope.ModelsInScopeExtensionsTests` — 4 tests. Category:
Unit.

| Test                                                       | Kind | Verifies                                                               |
|------------------------------------------------------------|------|------------------------------------------------------------------------|
| `WithNoScopeEveryActiveModelIsInScope`                     | Fact | With no scope every active model is in scope.                          |
| `AScopeKeepsOnlyTheModelsItNames`                          | Fact | A scope keeps only the models it names.                                |
| `AScopeNamingAModelThatIsNotLoadedYetStillAdmitsItsRecord` | Fact | A scope naming a model that is not loaded yet still admits its record. |
| `AnEmptyScopeSelectsNothing`                               | Fact | An empty scope selects nothing.                                        |

## Graph recall

### GraphEntityTests

`Jube.Test.Engine.GraphRecall.GraphEntityTests` — 4 tests. Category: Unit.

| Test                                                                                   | Kind | Verifies                                                                                          |
|----------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `AFreshEntityCarriesTypedDefaultsWithDistancesBeyondTheCap`                            | Fact | A fresh entity carries typed defaults with every distance at the cap plus one and Known false.    |
| `TagsTrackTheNearestAndPatternsAreMembershipByName`                                    | Fact | Tags track the nearest tag and distance; patterns are membership by kind name.                    |
| `TheMemberCatalogueReadsWritesAndNamesEveryScalar`                                     | Fact | The member catalogue reads, writes, types and names every scalar member including the edge facts. |
| `TheArchiveConverterWritesCamelCaseMembersAndSkipsEntitiesNotFlaggedForTheReportTable` | Fact | The archive converter writes camelCase members and skips entities whose ReportTable is off.       |

### GraphRecallEvaluatorTests

`Jube.Test.Engine.GraphRecall.GraphRecallEvaluatorTests` — 8 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                                            |
|----------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `EveryConfiguredEntityIsWrittenOnceWithItsConfiguredFlags`           | Fact | Every configured entity is written once with its configured ResponsePayload and ReportTable.        |
| `KnownNodesSurfaceTheirFeaturesTagsPatternsAndEdgeFacts`             | Fact | Known nodes surface their features, tags, patterns and the edge facts to the counterpart.           |
| `TheRegistryGuidScopesEdgeFactsAndRelaxation`                        | Fact | The registry guid scopes which edge definitions count for edge facts and relaxation.                |
| `AnUnknownCounterpartInheritsTheKnownDistancePlusOneAndStaysUnknown` | Fact | An unknown counterpart inherits the known distance plus one in the relaxed value and stays unknown. |
| `RelaxationNeverPassesThroughAHubAndNeedsBothValuesPresent`          | Fact | Relaxation never passes through a hub and needs both payload values present.                        |
| `WithoutASnapshotEveryEntityCarriesItsTypedDefaults`                 | Fact | Without a snapshot every entity carries its typed defaults.                                         |
| `HashedKeysResolveTheSameNodesAsStringKeys`                          | Fact | Hashed keys resolve the same nodes as string keys.                                                  |
| `ThePlanKeepsActiveNamedRowsOnceAndResolvesCounterpartsByName`       | Fact | The plan keeps active named rows once and resolves counterparts by name, never to itself.           |

### GraphRecallEvaluatorEdgeCaseTests

`Jube.Test.Engine.GraphRecall.GraphRecallEvaluatorEdgeCaseTests` — 8 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                           |
|----------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `ATaggedEntityDoesNotBridgeToItselfButBridgesToTheOtherTaggedEntity` | Fact | BridgesToTagged counts only the other entities of the transaction.                 |
| `ATagMoreThanTwoHopsAwayDoesNotCountAsTaggedNearby`                  | Fact | A tag three hops away does not count as nearby.                                    |
| `AnAbsentValueNeverBridgesEvenWhenTheOtherEntityIsTagged`            | Fact | An absent value never bridges and stays unknown.                                   |
| `EveryPatternKindBitMapsToItsNamedMembershipAndOnlyThat`             | Fact | Each of the ten pattern kind bits maps to its own named pattern.                   |
| `AnOutOfRangeStoredDistanceIsClampedToBeyond`                        | Fact | Stored distances above the cap or negative read as one beyond the cap.             |
| `ShortValueArraysLeaveTheMissingEntitiesAbsent`                      | Fact | A values array shorter than the plan leaves the rest absent with typed defaults.   |
| `TheCacheKeepsOneSnapshotPerTenantAndNeverFallsBackToAnother`        | Fact | The cache holds one snapshot per tenant and never answers with another tenant's.   |
| `ASnapshotNeverResolvesANodeAnotherTenantsBuilderHolds`              | Fact | A builder refuses edges to nodes it does not hold, so snapshots never mix tenants. |

### GraphRecallNodeKeyResolverTests

`Jube.Test.Engine.GraphRecall.GraphRecallNodeKeyResolverTests` — 8 tests. Category: Unit.

| Test                                                 | Kind | Verifies                                                        |
|------------------------------------------------------|------|-----------------------------------------------------------------|
| `TheToFieldOfASameNodeEdgeResolvesToTheFromNode`     | Fact | The To field of a same node edge resolves to the From node.     |
| `AFromFieldResolvesToTheNodeItIsFiledUnder`          | Fact | A From field resolves to the node it is filed under.            |
| `AnEdgeOfAnotherModelIsIgnored`                      | Fact | An edge of another model is ignored.                            |
| `AnEdgeWithNoModelApplies`                           | Fact | An edge naming no model applies to every model.                 |
| `TheRegistryChosenScopesTheEdges`                    | Fact | A chosen registry scopes the edges read.                        |
| `TwoDifferentAnswersFallBackToTheField`              | Fact | Two different answers fall back to the field name.              |
| `NoEdgeNamingTheFieldFallsBackToTheField`            | Fact | A field no edge names keeps its own name.                       |
| `ThePlanUsesTheInferredNodeOnlyWhereTheRowNamesNone` | Fact | The plan infers the node only where the row states no node key. |

### GraphRecallTaskStarterTests

`Jube.Test.Engine.GraphRecall.GraphRecallTaskStarterTests` — 14 test cases. Category: Unit.

| Test                                                                            | Kind   | Verifies                             |
|---------------------------------------------------------------------------------|--------|--------------------------------------|
| `TheStartupFlagIsSetOnlyWhenNothingFailedOrAtLeastOneTenantLoaded`              | Theory | The first-cycle flag rule.           |
| `AFailedCycleRetriesAfterAtMostThirtySecondsAndNeverLaterThanTheConfiguredWait` | Theory | The retry wait after a failed cycle. |
| `TheLoaderWaitFallsBackToFifteenMinutesForAnythingButAPositiveInteger`          | Theory | The loader wait setting parse.       |

### GraphRecallSnapshotTests

`Jube.Test.Engine.GraphRecall.GraphRecallSnapshotTests` — 7 tests. Category: Unit.

| Test                                                               | Kind   | Verifies                                                                                                          |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------|
| `TheIndexFindsAddedValuesAndMissesEverythingElse`                  | Theory | The index finds added values and misses everything else, hashed or not.                                           |
| `TheHashIsDeterministicAndSeparatesNearbyValues`                   | Fact   | The hash is deterministic and separates nearby values.                                                            |
| `TheBuilderHonoursTheNodeCapAndOnlyCarriesEdgesBetweenLoadedNodes` | Fact   | The builder honours the node cap, carries edges between loaded nodes only and merges a pair's edges per registry. |
| `TheSnapshotKnowsWhichNodeKeysAnActiveDefinitionConnects`          | Fact   | The snapshot knows which node keys an active definition connects, per registry or any.                            |
| `TheBuilderCollectsTheDistinctTagsOfItsNodes`                      | Fact   | The builder collects the distinct tags of its nodes.                                                              |
| `ARowMapsToANodeWithUnknownDistancesAndParsedTags`                 | Fact   | A row maps to a node with unknown distances and parsed tags.                                                      |
| `TheEdgeCapIsIndependentOfTheNodeCapAndIsReportedSeparately`       | Fact   | The edge cap is independent of the node cap and is reported separately.                                           |

### GraphRecallRuleTests

`Jube.Test.Engine.GraphRecall.GraphRecallRuleTests` — 9 tests. Category: Unit.

| Test                                                                          | Kind   | Verifies                                                                                             |
|-------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `AnActivationRuleReadsAScalarMemberOfTheEntityAsync`                          | Theory | `Graph.AccountId.DistanceToConfirmed <= 2` rewrites to the typed object and evaluates.               |
| `AnActivationRuleReadsATagProximityThroughTheMethodMemberAsync`               | Theory | `Graph.AccountId.Tag("Mule").Distance <= 1` passes the method member through and evaluates.          |
| `PatternMembershipEdgeFactsAndAnUnknownTagAllEvaluateAsync`                   | Fact   | Pattern membership, nested edge facts and an unknown tag all evaluate.                               |
| `AnEntityTheModelHasButDidNotEvaluateReadsAsNothingAndTheRuleStaysFalseAsync` | Fact   | An entity the model has but did not evaluate reads as Nothing through `?.` and the rule stays false. |
| `TwoMembersOfTheSameEntityOnOneLineAreEachRewrittenWhole`                     | Fact   | Two members of the same entity on one line are each rewritten whole, longest name first.             |
| `AnEntityTheModelDoesNotHaveIsReportedAsAnErrorSpan`                          | Fact   | An entity the model does not have is reported as an error span.                                      |
| `AMemberTheEntityDoesNotHaveIsReportedAsAnErrorSpan`                          | Fact   | A member the entity does not have is reported as an error span.                                      |
| `AGraphReferenceIsNeverDanglingInTheDependencyGraph`                          | Fact   | A Graph reference is never dangling in the dependency graph.                                         |
| `TheVocabularyDocumentsTheGraphObjectAndItsMethods`                           | Fact   | The vocabulary documents the Graph object, its members, tag proximity, edge facts and methods.       |

### SvirfdRuleTests

`Jube.Test.Engine.Svirfd.SvirfdRuleTests` — 7 tests. Category: Unit.

| Test                                              | Kind   | Verifies                                           |
|---------------------------------------------------|--------|----------------------------------------------------|
| `RulesReadTheAddressTypeAndANullScoreFiresNeitherWayAsync` | Theory | Gateway, Abstraction and Activation rules read the address type, and a null score matches neither way. |
| `ActivationRulesReadTheRecordAsync`               | Theory | Activation Rules Read The Record.                  |
| `AMissingRecordReadsAsNothingAndNeverThrowsAsync` | Fact   | AMissing Record Reads As Nothing And Never Throws. |
| `GatewayAndAbstractionRulesReadTheRecordAsync`    | Theory | Gateway And Abstraction Rules Read The Record.     |
| `InlineFunctionsReadTheRecordAsync`               | Fact   | Inline Functions Read The Record.                  |
| `UnknownEntitiesAndMembersAreErrorSpans`          | Fact   | Unknown Entities And Members Are Error Spans.      |
| `TheVocabularyAndTokensCarryTheCatalogue`         | Fact   | The Vocabulary And Tokens Carry The Catalogue.     |

### SvirfdArchiveSerialisationTests

`Jube.Test.Engine.Svirfd.SvirfdArchiveSerialisationTests` — 3 tests. Category: Unit.

| Test                                                                | Kind | Verifies                                                                  |
|---------------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `ARecordArchivedBeforeAddressTypesOpensWithoutOneAsync` | Fact | A record archived without address types opens, holds none and shows no drift on them. |
| `TheAddressTypeSurvivesTheQueueAsync` | Fact | The address type block is carried through the message queue serialisation. |
| `TheArchiveWritesOnlyTheReportTableRecordsAsCamelCaseWireJsonAsync` | Fact | The Archive Writes Only The Report Table Records As Camel Case Wire Json. |

### SvirfdPlanTests

`Jube.Test.Engine.Svirfd.SvirfdPlanTests` — 2 tests. Category: Unit.

| Test                                                      | Kind | Verifies                                                                   |
|-----------------------------------------------------------|------|----------------------------------------------------------------------------|
| `ThePlanAllowsRemoteLookupsByDefault`                     | Fact | A plan allows remote lookups unless told otherwise.                        |
| `ThePlanCarriesTheTenantsSwitchWithoutChangingTheEntries` | Fact | The tenant switch is carried by the plan and leaves the entries unchanged. |

### SvirfdInvokeTests

`Jube.Test.Engine.Svirfd.SvirfdInvokeTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                            | Kind | Verifies                                                                                 |
|---------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `TheEntryIsLookedUpOnEveryInvocationAndSurfacedInTheResponseAndTheArchiveAsync` | Fact | The Entry Is Looked Up On Every Invocation And Surfaced In The Response And The Archive. |
| `ATenantWithRemoteLookupsSwitchedOffStillGetsLocalLookupsAsync`                 | Fact | A tenant with the switch off still gets the local lookup during invocation after a sync. |

### GraphRecallLoaderTests

`Jube.Test.Engine.GraphRecall.GraphRecallLoaderTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                                      | Kind | Verifies                                                                                                            |
|-------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------|
| `TheLoaderBuildsTheSeededTenantSnapshotAndAConfiguredEntityRuleCompilesAndEvaluatesAsync` | Fact | The loader builds the seeded tenant snapshot and a rule over configured entities compiles and evaluates against it. |
| `TheLoaderReportsLoadTimeAndBytesPerNodeForEveryActiveTenantAsync`                        | Fact | The loader reports load time and bytes per node for every active tenant.                                            |
| `EdgesOfADeactivatedRegistryAreNotLoadedAsync`                                            | Fact | Edges of a deactivated registry are not loaded.                                                                     |
| `TheEdgeCapStopsEdgesWithoutTruncatingNodesAsync`                                         | Fact | The edge cap stops edges without truncating nodes.                                                                  |
| `ASnapshotHoldsOnlyItsOwnTenantsNodesAndATenantWithNothingLoadsEmptyAsync`                | Fact | A snapshot holds only its own tenants nodes and a tenant with nothing loads empty.                                  |
| `TheLoaderReportsTruncationWhenTheNodeCapIsReachedAsync`                                  | Fact | The loader reports truncation when the node cap is reached.                                                         |

### GraphRecallInvokeTests

`Jube.Test.Engine.GraphRecall.GraphRecallInvokeTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                      | Kind | Verifies                                                                                                                                                                                                                                    |
|-------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheResponseCarriesTheResponsePayloadEntityAndTheArchiveCarriesTheReportTableEntityAsync` | Fact | A real invocation of a scaffolded model with two approved entities returns the Response Payload entity under `Graph` in the response JSON and writes the Report Table entity under `graph` in the archive JSON, each absent from the other. |

## Connection leak guards

Each test gives the code under test a connection string with its own unique Npgsql pool and a small maximum pool size,
runs the code, then rents every slot of that pool at once. A connection that was rented and never returned makes one of
those opens time out, which fails the test naming the scenario.

### EngineHostConnectionLeakTests

`Jube.Test.ConnectionLeak.EngineHostConnectionLeakTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                            | Kind | Verifies                                                                                                  |
|-------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------|
| `AnEngineHostThatHasRunItsBackgroundTasksAndIsDisposedLeavesEveryPooledConnectionReturnedAsync` | Fact | A started, running and disposed engine host leaves every pooled connection returned to its isolated pool. |

### PostgresSamplerConnectionLeakTests

`Jube.Test.ConnectionLeak.PostgresSamplerConnectionLeakTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                  | Kind | Verifies                                                                                      |
|-----------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `SamplingMetricsOnSeveralLiveSamplersNeverPinsAPooledConnectionAsync` | Fact | Several live metric samplers share one idle pooled connection and pin none.                   |
| `SamplingTheLogOnSeveralLiveSamplersNeverPinsAPooledConnectionAsync`  | Fact | Several live log samplers share one idle pooled connection and pin none.                      |
| `TheNumberOfServerConnectionsDoesNotGrowWithTheNumberOfTicksAsync`    | Fact | Server connections under the isolated application name stay flat however many ticks have run. |

### InfrastructureHealthMetricsStarterConnectionLeakTests

`Jube.Test.ConnectionLeak.InfrastructureHealthMetricsStarterConnectionLeakTests` — 1 test. Category: Service.
Collection: Database.

| Test                                                                                        | Kind | Verifies                                                                                                          |
|---------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------|
| `AStartedAndCancelledStarterDisposesItsSamplersAndLeavesEveryPooledConnectionReturnedAsync` | Fact | A started and cancelled starter exits cleanly, disposes its samplers and leaves every pooled connection returned. |

### CachePayloadRepositoryConnectionLeakTests

`Jube.Test.ConnectionLeak.CachePayloadRepositoryConnectionLeakTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                | Kind | Verifies                                                                                  |
|---------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `CreatingTheLocalCacheInstanceReturnsItsConnectionToThePoolAsync`   | Fact | Creating the local cache instance returns its connection to the pool.                     |
| `FillingPreferringTheReplicaReturnsItsConnectionToThePoolAsync`     | Fact | Filling from the replica returns its connection to the pool.                              |
| `OnceTheTokenIsCancelledTheRepositoryTouchesTheDatabaseNoMoreAsync` | Fact | After the token is cancelled no connection reappears under the isolated application name. |
| `DisposingTheRepositoryTwiceIsSafeAndStopsItsTimerAsync`            | Fact | Disposing the repository twice is safe and leaves every pooled connection returned.       |

### HeldConnectionTests

`Jube.Test.ConnectionLeak.HeldConnectionTests` — 7 tests. Category: Service. Collection: Database.

| Test                                                                                                     | Kind | Verifies                                                                                                                                                                            |
|----------------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheProcessWorkerPollLoopOnlyStopsWhenTheHostIsStoppingNotOnAnyOtherCancellationAsync`                   | Fact | A cancellation that is not the host stopping is logged and the process worker polls again; only a cancellation with the host token cancelled ends the loop.                         |
| `TheGuardScopeClosesTheConnectionWhenTheRollbackThatEndsTheGuardTransactionFailsAsync`                   | Fact | When the backend is killed and the ROLLBACK that ends the read only guard transaction fails, the scope closes the connection instead of leaving it reusable inside the transaction. |
| `TheGuardScopeLeavesTheConnectionOpenWhenTheRollbackSucceedsAsync`                                       | Fact | When the ROLLBACK succeeds the scope leaves the connection open for reuse.                                                                                                          |
| `TheNarrativeAdvisoryLockIsReleasedOnDisposeEvenWhenTheCallersTokenHasAlreadyBeenCancelledAsync`         | Fact | The narrative advisory lock is held against another session and is released on dispose even though the caller's token was cancelled first.                                          |
| `TheGraphJobUnlockWorksWithTheNoneTokenAfterTheCallersTokenIsCancelledWhereACancelledTokenWouldNotAsync` | Fact | The graph advisory unlock with the none token releases the lock after the caller is cancelled, where an unlock with the cancelled token throws and leaves the lock held.            |
| `EveryGraphJobUnlocksWithTheNoneTokenAndNeverWithItsOwnToken`                                            | Fact | Every graph job passes the none token to the advisory unlock in its finally block.                                                                                                  |
| `AContextThatHasBeenClosedReturnsItsConnectionToThePoolAndReopensForTheNextQueryAsync`                   | Fact | A closed context frees its only pooled connection for another user and reopens on demand, which the narrative, triage and supervisor releases across slow work depend on.           |

### TaggingStarterConnectionLeakTests

`Jube.Test.ConnectionLeak.TaggingStarterConnectionLeakTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                       | Kind | Verifies                                                                                |
|----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `ProcessingManyTagsOpensAContextPerTagAndNeverHoldsAPooledConnectionAsync` | Fact | Processing many tags opens a context per tag and holds no pooled connection afterwards. |

### ShortLivedContextConnectionLeakTests

`Jube.Test.ConnectionLeak.ShortLivedContextConnectionLeakTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                             | Kind | Verifies                                                        |
|------------------------------------------------------------------|------|-----------------------------------------------------------------|
| `ReadingTheHttpHeadersManyTimesNeverHoldsAPooledConnectionAsync` | Fact | Reading the HTTP headers repeatedly holds no pooled connection. |
| `TheRenameLatestCountMigrationNeverHoldsAPooledConnectionAsync`  | Fact | The rename latest count migration holds no pooled connection.   |

### NoAsParametersConventionTests

`Jube.Test.Convention.NoAsParametersConventionTests` — 1 test. Category: Convention.

| Test                                             | Kind | Verifies                                                                                                                                    |
|--------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------|
| `NothingInTheAppBindsAnEndpointWithAsParameters` | Fact | No source file under Jube.App uses the AsParameters attribute: an endpoint takes a JSON or MessagePack body, or explicit scalar parameters. |

### DecisionGateConflictArmConventionTests

`Jube.Test.Convention.DecisionGateConflictArmConventionTests` — 1 test.
Category: Convention.

| Test                                                                             | Kind | Verifies                                                                                      |
|----------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `EveryEndpointThatAnswersAPendingDecisionAlsoAnswersAConflictTheGateRaisesAs409` | Fact | Every endpoint that answers a pending decision also answers a conflict the gate raises as409. |

### TestClassCategoryConventionTests

`Jube.Test.Convention.TestClassCategoryConventionTests` — 1 test. Category: Convention.

| Test                                                                        | Kind | Verifies                                                                                                                                                    |
|-----------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryTestClassCarriesACategoryTraitSoTheContinuousIntegrationFilterRunsIt` | Fact | Every concrete test class, or every one of its tests, carries a Category trait, on itself or a base class, because a workflow filter runs only by Category. |

### ToolResultProvenanceConventionTests

`Jube.Test.Convention.ToolResultProvenanceConventionTests` — 6 tests. Category: Convention.

| Test                                                            | Kind   | Verifies                                                                    |
|-----------------------------------------------------------------|--------|-----------------------------------------------------------------------------|
| `EveryToolNameHasOneResultProvenanceAcrossAllAgents`            | Fact   | A tool name declares the same result provenance wherever an agent holds it. |
| `TheToolsAgentDefinitionsLeavesScreenedAreExactlyTheListedOnes` | Fact   | The agent tools whose results are screened are exactly the listed ones.     |
| `EveryDataReadingToolIsDeclaredPlatformData`                    | Fact   | Every SQL, cached table, demo data and script tool is platform data.        |
| `EveryFunctionToolIsCallerSupplied`                             | Fact   | Every function and rule extension tool is caller supplied.                  |
| `EveryAdvancedAnalyticsToolIsPlatformData`                      | Fact   | Every advanced analytics computation and training tool is platform data.    |
| `EveryCatalogueToolIsPlatformData`                              | Fact   | A service catalogue read and write are both bound as platform data.         |

### MasterRouteContractConventionTests

`Jube.Test.Convention.MasterRouteContractConventionTests` — 3 tests. Category: Convention.

| Test                                                                  | Kind   | Verifies                                                                                                                                                                                                           |
|-----------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ARouteThatMasterShipsIsStillMappedUnderItsOriginalSpelling`          | Theory | Each ByCasesWorkflow route that master ships is still mapped under its original spelling, in the ten endpoint groups that carry them.                                                                              |
| `ARouteSpellingMasterShippedIsStillServedAlongsideItsReplacement`     | Theory | Each Redis metric route, each AdvancedAnalytics route group, the UserRegistry ByEntityAnalysisModelGuid route and the datasource command execution route that master ships is still mapped beside its replacement. |
| `NoRouteOfTheRestoredGroupsUsesTheMisspeltFormThatMasterNeverShipped` | Fact   | No route of those groups uses the ByCaseWorkflow form that master never shipped.                                                                                                                                   |

### EngineStartupGatingTests

`Jube.Test.Engine.EngineStartupGatingTests` — 1 test. Category: Unit.

| Test                                                                       | Kind   | Verifies                                                                                                                                        |
|----------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------|
| `EachAmqpConsumerIsGatedOnTheSettingThatNamesItAndNotOnTheCallbackSetting` | Theory | The notification, webhook and process consumers are gated on EnableNotification, EnableNotification and EnableProcess, never on EnableCallback. |

### ComposeEngineStartOrderConventionTests

`Jube.Test.Convention.ComposeEngineStartOrderConventionTests` — 1 test. Category: Convention.

| Test                                                                                         | Kind | Verifies                                                                                                         |
|----------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------|
| `TheProcessEngineWaitsForPostgresAndNotForJubeAndPostgresCreatesItsSchemaOnAFreshVolume`     | Fact | The process engine waits for postgres and not for jube and postgres creates its schema on a fresh volume.        |
| `JubeIsGivenTheWholeOfItsFirstMigrationToBecomeHealthy`                                      | Fact | Jube is given the whole of its first migration to become healthy.                                                |

### NullTenantEscapeConventionTests

`Jube.Test.Convention.NullTenantEscapeConventionTests` — 3 tests. Category: Convention.

| Test                                                                | Kind | Verifies                                                                                                            |
|---------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------|
| `OnlyTheNamedSystemModeRepositoriesLetAMissingTenantSeeEveryTenant` | Fact | Only the repositories named on the system-mode allow list widen a query to every tenant when the tenant is missing. |
| `EveryNamedSystemModeRepositoryStillCarriesTheEscape`               | Fact | Every allow list entry still carries the escape, so the list stays exact.                                           |
| `NoRowLevelEscapeLetsARowWithNoTenantMatchEveryCaller`              | Fact | No query matches a row with no tenant by testing the row's tenant for a missing value.                              |

### DecisionEvaluationConventionTests

`Jube.Test.Convention.DecisionEvaluationConventionTests` — 1 test. Category: Convention.

| Test                                                                             | Kind | Verifies                                                                                                       |
|----------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `OnlyTheDecisionEvaluatorEvaluatesADecisionOnTheEngineSoEveryEvaluationIsLogged` | Fact | Only the decision evaluator calls the engine to evaluate a decision, so every standalone evaluation is logged. |

### SoftDeletedGuidTwinConventionTests

`Jube.Test.Convention.SoftDeletedGuidTwinConventionTests` — 2 tests. Category: Convention.

| Test                                                         | Kind | Verifies                                                                |
|--------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `EveryByDesignExemptionPointsAtARealFileAndStatesItsReason`  | Fact | Every by design exemption points at a real file and states its reason.  |
| `EveryGuidJoinOrLookupOnASoftDeletedTableAlsoFiltersDeleted` | Fact | Every guid join or lookup on a soft deleted table also filters deleted. |

### ProcessConfigurationSoftDeleteConventionTests

`Jube.Test.Convention.ProcessConfigurationSoftDeleteConventionTests` — 3 tests. Category: Convention.

| Test                                                                               | Kind | Verifies                                                                                                                                                                                                                                                                                                                     |
|------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryByDesignExemptionPointsAtARealFileAndStatesItsReason`                        | Fact | Every by design exemption points at a real file and states its reason.                                                                                                                                                                                                                                                       |
| `EveryTableTheConventionNamesCarriesTheSoftDeleteColumns`                          | Fact | Each named table carries Deleted, DeletedDate and DeletedUser: the process configuration and task tables, and the approval history, archive keys, case links, saved case search filters, case similarity components, graph node tags, Advanced Analytics cache, datasource series, engine snapshots and node status entries. |
| `LogicallyDeletedTablesAreNeverDeletedPhysicallyAndAlwaysReadWithTheDeletedFilter` | Fact | None of those tables is deleted from physically, in LINQ or raw SQL, and every read of one filters Deleted, because the application database role has no DELETE grant and a logically deleted row must not be read as live.                                                                                                  |

### NoPhysicalDeleteByApplicationRoleConventionTests

`Jube.Test.Convention.NoPhysicalDeleteByApplicationRoleConventionTests` — 3 tests. Category: Convention.

| Test                                                                                 | Kind | Verifies                                                                                                                                                                                                                                                                               |
|--------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ApplicationCodeNeverDeletesPhysicallyOutsideTheDocumentedErasureAndRetentionCode`   | Fact | No production code issues a LINQ DeleteAsync or Delete or a raw DELETE FROM or TRUNCATE, comments aside, except the files on the documented list of erasure and retention purge code. The inbound queue and the Postgres backed Resp cache are no longer on it: they delete logically. |
| `EveryDocumentedExemptionIsARealFileThatStillDeletesAndStatesItsReason`              | Fact | Each exemption names a file that exists, still deletes and states why, so a stale exemption is removed.                                                                                                                                                                                |
| `NeitherTheRestrictedRoleHarnessNorTheClusterScriptGrantsDeleteToTheApplicationRole` | Fact | The restricted role script used by the tests, `Jube.Cluster/database.sh` and `CreateUsers.sql` grant DELETE to the application role on no table at all.                                                                                                                                |

### ContainerImageBuildConventionTests

`Jube.Test.Convention.ContainerImageBuildConventionTests` — 3 tests. Category: Unit.

| Test                                                                                               | Kind | Verifies                                                                                                                                                                                                                                           |
|----------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheImageBuildContextLetsEverythingTheChunkerScansThrough`                                         | Fact | Every file the corpus chunker scans (code, markdown, YAML, the cluster folder) is let through by `Jube.App/Dockerfile.dockerignore`, so the image build chunks the same files at the same paths as a developer build and computes the same hashes. |
| `TheImageBuildContextCarriesTheCorpusAndTheOtherDockerfilesContextsDoNot`                          | Fact | The `Jube.App` build context carries the committed corpus, while the root `.dockerignore` used by the other Dockerfiles still leaves out the corpus and `docs/`.                                                                                   |
| `TheDockerfileRestoresFromAPatternThatCannotRotAndShipsTheCorpusAsItsOwnLayerBeforeTheApplication` | Fact | The restore layer copies every project file by pattern rather than a hand kept list, the two strict build arguments exist, and the corpus is copied into `/app/Rag/Corpus` as its own owned layer ahead of the published application.              |

### AskJoobySettingDirectReadConventionTests

`Jube.Test.Convention.AskJoobySettingDirectReadConventionTests` — 2 tests. Category: Convention.

| Test                                                                       | Kind | Verifies                                                                               |
|----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `NoCodeReadsAnAskJoobySettingDirectlyFromTheEnvironmentOutsideTheResolver` | Fact | No code reads an ask jooby setting directly from the environment outside the resolver. |
| `TheScanIsLookingAtRealSources`                                            | Fact | The scan is looking at real sources.                                                   |

### DataLayerSchemaConventionTests

`Jube.Test.Convention.DataLayerSchemaConventionTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                                                                    |
|-----------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryMappedPocoTableAndColumnExistsInTheMigratedSchemaAsync`                     | Fact | Every table and column mapped by a Jube.Data poco exists in the migrated schema.                                                            |
| `EveryQuotedIdentifierInAnSqlLiteralOfTheDataLayerExistsInTheMigratedSchemaAsync` | Fact | Every quoted identifier in a raw SQL literal of Jube.Data names a table or column of the migrated schema or an alias the same file defines. |

### NullTenantRepositoryTests

`Jube.Test.Service.Repository.NullTenant.NullTenantRepositoryTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                              | Kind | Verifies                                                                                                      |
|-------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------|
| `ARepositoryWithNoTenantListsNoSynchronisationSchedulesAsync`     | Fact | A synchronisation schedule repository built with no tenant lists no rows, including a row that has no tenant. |
| `AUserWithNoTenantMembershipListsNoSynchronisationSchedulesAsync` | Fact | A user who belongs to no tenant lists no synchronisation schedules, including a row that has no tenant.       |
| `ARepositoryWithNoTenantListsNoCaseWorkflowFormEntriesAsync`      | Fact | A case workflow form entry repository built with no tenant lists no entries.                                  |

### SqlSchemaSnapshotInvalidationTests

`Jube.Test.Reporting.Check.SqlSchemaSnapshotInvalidationTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                             | Kind | Verifies                                                                                                                |
|------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------|
| `ASchemaChangeEventDropsTheCachedSnapshotSoANewTableIsSeenAsync` | Fact | A schema change event drops the cached schema snapshot, so a table created after the snapshot is seen by the next read. |
| `AnUnrelatedChangeEventLeavesTheCachedSnapshotAloneAsync`        | Fact | A change event from another area leaves the cached schema snapshot in place.                                            |
| `AnnouncingASchemaChangeInvalidatesThisNodeAndTellsTheBusAsync`  | Fact | Announcing a schema change invalidates this node at once and publishes one schema change event naming the actor.        |

### ParameterTokenRewriterTests

`Jube.Test.Reporting.ParameterTokenRewriterTests` — 15 tests. Category: Unit.

| Test                                                      | Kind   | Verifies                                                            |
|-----------------------------------------------------------|--------|---------------------------------------------------------------------|
| `ABlockCommentIsLeftAlone`                                | Fact   | A block comment is left alone.                                      |
| `ADollarQuotedStringIsLeftAlone`                          | Fact   | A dollar quoted string is left alone.                               |
| `ALineCommentIsLeftAlone`                                 | Fact   | A line comment is left alone.                                       |
| `ALongerTokenSharingThePrefixIsLeftAlone`                 | Fact   | A longer token sharing the prefix is left alone.                    |
| `AReferenceIsReplaced`                                    | Fact   | A reference is replaced.                                            |
| `AStringLiteralIsLeftAlone`                               | Fact   | A string literal is left alone.                                     |
| `ATextThatDoesNotParseIsRefused`                          | Fact   | A text that does not parse is refused.                              |
| `EveryOccurrenceIsReplacedAndTheRestOfTheTextIsUntouched` | Fact   | Every occurrence is replaced and the rest of the text is untouched. |
| `IsReferableHoldsForEveryTokenAndNothingElse`             | Theory | Is referable holds for every token and nothing else.                |
| `MentionsMatchesTheTokenTextWithoutRegardToCase`          | Fact   | Mentions matches the token text without regard to case.             |
| `NoOccurrenceLeavesTheTextAsItWas`                        | Fact   | No occurrence leaves the text as it was.                            |
| `PositionalParametersMixedWithNamedOnesAreRefused`        | Fact   | Positional parameters mixed with named ones are refused.            |
| `ReferencesListsOnlyRealParametersInOrder`                | Fact   | References lists only real parameters in order.                     |
| `TheSubstitutionPatternFindsUnicodeTokens`                | Fact   | The substitution pattern finds unicode tokens.                      |
| `UnicodeTokensAreRewritten`                               | Fact   | Unicode tokens are rewritten.                                       |

### DtoValidationSchemaConventionTests

`Jube.Test.Convention.DtoValidationSchemaConventionTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                               | Kind | Verifies                                                                                                                                                                                                           |
|------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryBoundedStringColumnHasAMatchingMaximumLengthRuleOnItsDtoValidatorAsync`      | Fact | Every string property of a validated DTO whose table column has a length limit carries a maximum length rule no looser than the column, so an overlong string is refused by our validator and not by the database. |
| `EveryUniqueNameIndexHasADuplicatePreCheckOnItsDtoValidatorAsync`                  | Fact | Every table with a unique name index has a duplicate pre-check on the validator of its DTO.                                                                                                                        |
| `EveryForeignKeyPropertyOfAValidatedDtoIsCheckedOrNamedAsGuardedByTheServiceAsync` | Fact | Every foreign key property of a validated DTO has an existence rule on the validator or is named on the list of keys the service guards.                                                                           |

### FormCarrierConventionTests

`Jube.Test.Convention.FormCarrierConventionTests` — 4 tests. Category: Convention.

| Test                                                              | Kind | Verifies                                                                                                                                                                  |
|-------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `NothingInTheAppBindsAnEndpointParameterFromAForm`                | Fact | No source file under Jube.App uses the FromForm attribute: data reaches an endpoint as a JSON or MessagePack body, a route segment or, hardly ever, a query string.       |
| `EveryUseOfAFormOrFileCarrierIsOnTheAllowListOfFileOnlyEndpoints` | Fact | Every use of IFormFile, IFormCollection, ReadFormAsync, HasFormContentType or MultipartReader under Jube.App is in a file named on the allow list of file-only endpoints. |
| `EveryAllowListEntryStillUsesAFormOrFileCarrierAndStatesWhy`      | Fact | Every allow list entry still uses a form or file carrier and carries a reason.                                                                                            |
| `NoAllowListedEndpointReadsAScalarFromTheForm`                    | Fact | No allow-listed endpoint reads a scalar field from the form.                                                                                                              |

### DescriptionCoverageTests

`Jube.Test.Convention.DescriptionCoverageTests` — 7 tests. Category: Unit.

| Test                                                                                  | Kind | Verifies                                                                                                                                                                                              |
|---------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryConfigurableAreaCarriesAPersistedDescriptionOnItsLiveAndVersionPocosOrIsListed` | Fact | Every configurable area carries a Description form field backed by a persisted column on its live poco and on its version poco, or is named on the not yet covered list or the not configurable list. |
| `NoAreaIsOnBothTheNotYetCoveredListAndTheNotConfigurableList`                         | Fact | No area is on both the not yet covered list and the not configurable list.                                                                                                                            |
| `EveryNotYetCoveredAreaIsARealAreaThatStillLacksAPersistedDescription`                | Fact | Every not yet covered area is a real area that still lacks a persisted Description, so a covered area must come off the list.                                                                         |
| `EveryNotConfigurableEntryIsARealAreaThatStatesWhyAndCarriesNoDescription`            | Fact | Every not configurable entry is a real area that states why and carries no Description.                                                                                                               |
| `EveryAreaWithADescriptionFormFieldHasADescriptionColumnOnItsPoco`                    | Fact | Every area with a Description form field has a Description column on its poco, so the field is never silently discarded on save.                                                                      |
| `EveryRepositoryThatListsItsUpdatedColumnsExplicitlyAlsoSetsTheDescription`           | Fact | Every repository of a covered area that lists its updated columns one by one also sets the Description.                                                                                               |
| `EveryRepositoryThatBuildsItsVersionRowByHandCopiesTheDescription`                    | Fact | Every repository of a covered area that builds its version row field by field copies the Description.                                                                                                 |

### FormFieldsArePersistedTests

`Jube.Test.Convention.FormFieldsArePersistedTests` — 2 tests. Category: Unit.

| Test                                                                       | Kind | Verifies                                                                                                                                                                     |
|----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryFormFieldOfAnAreaWithAPocoIsAColumnOnThePocoOrNamedWithAReason`      | Fact | Every form field of an area with a poco is a column on the poco, under its own name or with an Id or Json suffix, or is named with a reason on the known not persisted list. |
| `EveryKnownNotPersistedEntryNamesAFormFieldThatIsStillMissingAndStatesWhy` | Fact | Every known not persisted entry names a form field that is still missing a column and states why.                                                                            |

### VersionPocoMirrorsLivePocoTests

`Jube.Test.Convention.VersionPocoMirrorsLivePocoTests` — 3 tests. Category: Unit.

| Test                                                                               | Kind | Verifies                                                                                                                                                    |
|------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryColumnOfALivePocoWithAVersionPocoExistsOnTheVersionPocoOrIsNamedWithAReason` | Fact | Every column of a live poco that has a version poco exists on the version poco or is named with a reason, so version history never silently drops a column. |
| `EveryAllowListEntryStatesAReasonAndEveryNonSnapshotPairIsARealPair`               | Fact | Every column and pair allow list entry states a reason and every non snapshot pair names a real version table.                                              |
| `EveryKnownNotMirroredEntryIsStillMissingFromTheVersionPocoAndStatesWhy`           | Fact | Every known not mirrored entry is still missing from the version poco and states why.                                                                       |

### BackgroundJobInstrumentationConventionTests

`Jube.Test.Convention.BackgroundJobInstrumentationConventionTests` — 4 tests. Category: Convention.

| Test                                                            | Kind | Verifies                                                                                                                                                                                                               |
|-----------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryTaskStarterThatLoopsStartsARunPerCycle`                   | Fact | Every task starter that contains a loop registers a background job and starts a run, so each pass round the loop is visible and not only whether the task is alive.                                                    |
| `EveryPlainBackgroundJobIsRegisteredAndStartedFromTheStartList` | Fact | Every class that runs the background job loop is a singleton started from the start list in Startup under the name it runs under, the start list holds nothing else and it runs only once the application has started. |
| `TheLoopLeavesStartedAndEndedToWhoeverStartedTheJob`            | Fact | The background job loop and the plain jobs never record a worker starting or ending, so the task coordinator counts each job once.                                                                                     |
| `NoUnreviewedFireAndForgetTaskExistsInProductionCode`           | Fact | Every Task.Run, Task.Factory.StartNew, new Thread and new Timer in production code is on the reviewed allow-list with its file and count, and no allow-list entry is stale.                                            |

### NoHostedServiceConventionTests

`Jube.Test.Convention.NoHostedServiceConventionTests` — 3 tests. Category: Convention.

| Test                                            | Kind   | Verifies                                                                               |
|-------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `NoJubeTypeIsAHostedService`                    | Fact   | No type in the Jube assemblies is a framework hosted service.                          |
| `NoJubeSourceDeclaresOrRegistersAHostedService` | Fact   | No Jube source outside the tests declares or registers a framework hosted service.     |
| `TheSourceScanSeesEveryShapeOfAHostedService`   | Theory | The source scan sees every way of declaring or registering a framework hosted service. |

### PlatformHoldCoverageConventionTests

`Jube.Test.Convention.PlatformHoldCoverageConventionTests` — 12 tests. Category: Convention.

| Test                                                                      | Kind   | Verifies                                                                                                                                                                |
|---------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryBackgroundSourceWaitsAtTheGateOrIsClassified`                       | Fact   | Every source file that runs background work waits at the platform hold gate or is classified as request scoped, in memory only or exempt.                               |
| `TheClassificationHasNoStaleEntries`                                      | Fact   | The classification has no entry for a file that no longer matches or that now waits.                                                                                    |
| `EveryClassificationStatesItsReason`                                      | Fact   | Every classification states its reason.                                                                                                                                 |
| `NothingIsDeferred`                                                       | Fact   | No classification is deferred: every item is covered by the gate or exempt with a written reason.                                                                       |
| `JubeMonitoringIsExemptBecauseItReadsTheHoldRowItself`                    | Fact   | The monitoring process is exempt because it reads the live hold row itself before opening its connection each interval, and does not reference the application project. |
| `EveryDrainOnStopSkipsItsStoreWorkWhileHeld`                              | Theory | Every drain on stop, final flush and node retirement consults the shutdown helper so it skips its store work while the platform is held.                                |
| `ServerSentEventStreamsEndCleanlyWhileHeldBeforeTouchingAStore`           | Theory | Both server sent event streams end cleanly while held at the heartbeat or recheck point before touching a store.                                                        |
| `TheClientBuildAssetMiddlewareFallsThroughWhileHeldBeforeReadingTheStore` | Fact   | The client build asset middleware falls through while held before it reads the store.                                                                                   |
| `TheTokenCheckSeesThroughAnAliasOfNone`                                   | Theory | The token check sees through a variable that aliases the none token or a default token.                                                                                 |
| `TheBackgroundJobLoopWaitsBeforeEveryRun`                                 | Fact   | The background job loop waits before every run.                                                                                                                         |
| `TheGateIsNeverWaitedOnWithNoCancellationToken`                           | Fact   | The gate is never waited on with no cancellation token, whether written out or held in a variable.                                                                      |
| `EveryStaleSweepTreatsARowAsNotStaleUntilOneWindowAfterTheRelease`        | Theory | Every stale sweep treats a row as not stale until one window after the release.                                                                                         |

### NoTransactionalConcurrentQueueTests

`Jube.Test.Convention.NoTransactionalConcurrentQueueTests` — 1 test. Category: Unit.

| Test                                            | Kind | Verifies                                                |
|-------------------------------------------------|------|---------------------------------------------------------|
| `TransactionalWorkIsNeverHeldInAnInMemoryQueue` | Fact | Transactional work is never held in an in memory queue. |

### GridSortParityConventionTests

`Jube.Test.Convention.GridSortParityConventionTests` — 2 tests. Category: Convention.

| Test | Kind | Verifies |
|------|------|----------|
| `EveryColumnAGridOffersToSortByAndItsDefaultSortIsAColumnItsListSortsBy` | Fact | For every grid, each column marked sortable and the default sort are names the sort switch of its list accepts, so the grid never sends a sort the list refuses. |
| `AHiddenColumnIsNeverOfferedAsASort` | Fact | A column a grid hides is not offered as a sort. |

### NoDirectoryClientConventionTests

`Jube.Test.Convention.NoDirectoryClientConventionTests` — 1 test. Category: Convention.

| Test | Kind | Verifies |
|------|------|----------|
| `NoProjectReferencesADirectoryClientAndNoSourceUsesOne` | Fact | No project file references a directory client and no source of a Jube project uses one, so the application makes no LDAP query for a parameter to reach. |

### AcceptedScanFindingsDocumentedConventionTests

`Jube.Test.Convention.AcceptedScanFindingsDocumentedConventionTests` — 4 tests. Category: Convention.

| Test | Kind | Verifies |
|------|------|----------|
| `EveryAcceptedFindingHasASectionOnThePage` | Fact | Every entry of the accepted scan findings file has its address on the Accepted and False Positive Scan Findings page. |
| `ThePageHasNoSectionWithoutAnAcceptedFinding` | Fact | The page has exactly as many sections as the file has entries. |
| `EveryAcceptedCodeQlFindingIsOnThePage` | Fact | Every accepted CodeQL finding has its file pattern on the same page. |
| `EveryAcceptedFindingNamesADateItIsReviewedBy` | Fact | Every entry carries a valid date by which it is reviewed again. |

### BackgroundJobRegistryConventionTests

`Jube.Test.Convention.BackgroundJobRegistryConventionTests` — 3 tests. Category: Convention.

| Test                                                            | Kind | Verifies                                                                                                                                                                          |
|-----------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `NoProductionCodeReachesTheJobAndQueueRegistriesThroughStatics` | Fact | No production file calls the job or queue registry through a static member: the registries are instances passed through the engine services, the host container or a constructor. |
| `NoProductionTypeHoldsAJobInAStaticField`                       | Fact | No production type keeps a background job in a static field, so a job always belongs to the registry that registered it.                                                          |
| `TheSqlStateReaderIsAnOptionOfTheRegistryAndNotASettableStatic` | Fact | The SQL state reader is an option given to the registry when it is built and not a settable static of the error classifier.                                                       |

### DbContextLeakShapeConventionTests

`Jube.Test.Convention.DbContextLeakShapeConventionTests` — 2 tests. Category: Unit.

| Test                                                           | Kind | Verifies                                                                                                    |
|----------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------|
| `NoTestReadsTheConnectionStringOffAContextThatIsNeverDisposed` | Fact | No test source reads the connection string off a context obtained inline and never disposed.                |
| `NoTestChainsAMemberOffAContextItNeverDisposes`                | Fact | No test source chains a member off a context obtained and used in one expression without a using statement. |

### AuthorSqlPreflightConventionTests

`Jube.Test.Convention.AuthorSqlPreflightConventionTests` — 1 test. Category: Convention.

| Test                                                                           | Kind | Verifies                                                                                    |
|--------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `EveryCodePathThatSendsAuthorSqlToTheDatabaseChecksItBeforeOpeningAConnection` | Fact | Every code path that sends author sql to the database checks it before opening aconnection. |

### CaseServiceLevelSweepTests

`Jube.Test.CaseServiceLevel.CaseServiceLevelSweepTests` — 7 tests. Category: Service.

| Test                                                                     | Kind | Verifies                                                                                                   |
|--------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------|
| `AResolutionBreachIsRecordedOnceAndNotifiesTheHolderAtHighPriorityAsync` | Fact | A resolution breach is recorded once however many sweeps see it, and notifies the holder at high priority. |
| `ACaseInsideItsTargetIsNotSweptAsync`                                    | Fact | A case inside its target is not swept.                                                                     |
| `AClosedCaseIsNotSweptAsync`                                             | Fact | A closed case is not swept.                                                                                |
| `AnUnheldCaseNotifiesTheSupervisorsOfItsWorkflowAsync`                   | Fact | An unheld case notifies the supervisors of its workflow.                                                   |
| `AUserWithoutTheWorkflowRoleIsNotNotifiedAsync`                          | Fact | A user without the workflow role is not notified.                                                          |
| `AFirstViewBreachIsRaisedUntilTheCaseHasBeenLookedAtAsync`               | Fact | A first view breach is raised until the case has been looked at.                                           |
| `AStatusDwellBreachIsRaisedWhenTheCaseHasStayedInAStatusTooLongAsync`    | Fact | A status dwell breach is raised when the case has stayed in a status too long.                             |

### PurgeCoverageTests

`Jube.Test.Retention.PurgeCoverageTests` — 13 tests. Category: Service. Collection: Database.

| Test                                                                                                      | Kind   | Verifies                                                                                                                                                            |
|-----------------------------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheFamilyStatementDeletesEveryChildBeforeTheParentInOneStatementAndTakesOnlyAChunkAtATime`               | Fact   | The family purge statement selects one chunk of parent ids, deletes each child table first and the parent last in one statement.                                    |
| `AFamilyPurgeRemovesOldParentsWithTheirChildrenInChunksAndKeepsRecentOnesAsync`                           | Fact   | Old removal batches go with their entries and response times in chunks of two, the recent one stays whole, and the Purge job records the rows deleted as its items. |
| `OperationalLogsAndFinishedQueueHistoryAreRemovedWhenOldAndKeptWhenRecentAndTheJobRecordsTheRowsAsync`    | Fact   | Old query logs and synchronisation errors and only the old Done process outbox rows are removed; dead, pending, processing and recent rows stay.                    |
| `OperationalLogRetentionOfZeroTurnsTheLogGroupOffAndItsRowsStayAsync`                                     | Fact   | A retention of zero starts no purge job for the log group and removes nothing.                                                                                      |
| `AuditAndBusinessRecordTablesAreKeptForEverWhenEveryRetentionIsZeroWhateverTheirAgeAsync`                 | Fact   | With every retention set to zero, old audit and business records are never deleted and no purge job even starts for them.                                           |
| `AuditAndBusinessRecordTablesAreRemovedOnceTheirRetentionIsSetAndOnlyWhenOldEnoughAsync`                  | Fact   | Setting a positive retention enables the purge: old rows go, recent rows stay, and an old notification that is neither resolved nor dismissed is never removed.     |
| `ARetentionThatIsZeroNegativeOrNotANumberKeepsEverythingAsync`                                            | Theory | A retention that is zero, negative, not a number or empty keeps everything.                                                                                         |
| `AnEmptyRetentionIsAbsentAndTakesTheDefaultOfSixYearsAsync`                                               | Fact   | An empty retention is treated as absent, so the six year default applies.                                                                                           |
| `AParentChildFamilyOfAnOldRunIsRemovedWithItsCallsAndARunWithALiveChildRunIsLeftAsync`                    | Fact   | An old Ask Jooby run goes with its tool call, while an old parent of a live child run stays so no foreign key is violated.                                          |
| `CaseKeyJournalUndoRowsOfAnOldFinishedJobAreRemovedAndTheJobRowAndRecentJobsStayAsync`                    | Fact   | The undo rows of an old finished case key journal job are removed while the job row and a recent job's rows stay.                                                   |
| `TaskEmailAndTaskCompletionFollowTheProcessPeriodAndAnUnacknowledgedCompletionIsKeptAsync`                | Fact   | Old task emails and acknowledged task completions go under the process record period, a recent one stays, and a completion never acknowledged is kept.              |
| `RescreenHitsAndRunsAndDriftObservationsFollowTheOperationalPeriodAndKeepWhatTheNextPassNeedsAsync`       | Fact   | Old rescreen hits go under the operational period, the run holding the highest watermark and the newest observation of each drift score stay however old.           |
| `GatewayRuleCounterHistoryUploadScanEventsAndCaseSearchExecutionsAreRemovedWhenOldAndKeptWhenRecentAsync` | Fact   | Old gateway rule counter history, upload scan events and case search executions are deleted under their periods and recent rows are kept.                           |
| `EveryPurgeDateIndexAndTheForeignKeyIndexesTheMigrationsAddExistAndAreValidAsync`                         | Fact   | Every purge date column and every listed foreign key leads a valid index, and no ImportId or Exhaustive search foreign key is left without a non partial index.     |

### RetentionBaselineTests

`Jube.Test.Retention.RetentionBaselineTests` — 13 tests. Category: Service. Collection: Database.

| Test                                                                                                    | Kind | Verifies                                                                                                                                                                                                                                                                                                                                                                                           |
|---------------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryChangedDefaultIsWhatTheCodeUsesWhenTheSettingIsAbsent`                                            | Fact | With no retention setting present, the purge starter reads 2190 days for case history, security events, process records, Ask Jooby messages, notifications, activation watcher, rule counter history and model activity, 365 for WAF attacks and Ask Jooby telemetry runs, 2190 for evidential runs, 90 for case key journal undo rows and 30 for operational logs; a zero reads as keep for ever. |
| `TheStarterLogsOneInfoLineListingEveryRetentionSettingAndItsEffectiveValueAsync`                        | Fact | The starter writes one Info line at start-up naming every retention setting with its effective value and no connection string.                                                                                                                                                                                                                                                                     |
| `CaseHistoryIsDeletedOnlyForACaseClosedLongAgoAndKeptForOpenReopenedRecentlyClosedAndHeldCasesAsync`    | Fact | All five case history tables of a case closed longer ago than the period are deleted; those of an open case, a reopened case, a recently closed case, a closed case with no closure date and a case under legal hold are kept, and no case row is removed.                                                                                                                                         |
| `ACaseHistoryRetentionOfZeroDeletesNothingAndStartsNoJobAsync`                                          | Fact | A case history retention of zero deletes nothing and starts no purge job.                                                                                                                                                                                                                                                                                                                          |
| `EvidentialRunsAreKeptUnderTheLongSettingAndTelemetryUnderTheShortOneAndAParentFollowsItsChildrenAsync` | Fact | The run of a conversation recorded by a narrative or a triage recommendation survives the telemetry period and goes beyond the evidential period; unreferenced runs, a three level parent chain and a run with no conversation go leaf first with their calls; a recent run stays.                                                                                                                 |
| `RoutingAndGuardRejectionRowsFollowTheEvidentialRuleThroughTheirConversationAsync`                      | Fact | Routing and guard rejection rows of an evidential conversation stay, those of other conversations or none go, and a recent one stays.                                                                                                                                                                                                                                                              |
| `TheEvidentialSettingOfZeroKeepsEvidentialRunsForEverWhileTelemetryStillGoesAsync`                      | Fact | An evidential retention of zero keeps the runs of evidential conversations for ever while telemetry is still purged.                                                                                                                                                                                                                                                                               |
| `LegalHoldKeepsEvidentialRunsAndMessagesAndNotificationsAndProcessRecordsHoweverOldAsync`               | Fact | A case under legal hold keeps its case history, the evidential runs and messages of conversations tied to it by a narrative or a triage recommendation, its resolved notifications and its process emissions, while the same rows of a released case go.                                                                                                                                           |
| `TheTablesTheBranchAddedFollowTheirCaseAndProcessPeriodsAndANeverHeldCaseAsync`                         | Fact | A workflow dispatch goes only with a closed case past the period and not held, a finished step or an ended instance of a held case is kept, and a step never finished or an instance still running is never purged.                                                                                                                                                                                |
| `ReleasingTheHoldLetsThePurgeProceedAsync`                                                              | Fact | Case history of a held case is kept by a purge and deleted by the next purge once the hold is released.                                                                                                                                                                                                                                                                                            |
| `SecurityEventRetentionNoLongerTouchesWafAttackAndWafAttackRetentionDoesAsync`                          | Fact | The security event retention deletes logins but leaves WAF attacks, and the WAF attack retention deletes them.                                                                                                                                                                                                                                                                                     |
| `AnUnresolvedOldNotificationIsKeptAndAResolvedOrDismissedOldOneIsDeletedAsync`                          | Fact | An old notification that is neither resolved nor dismissed is kept, and an old resolved or dismissed one is deleted.                                                                                                                                                                                                                                                                               |
| `ActivationWatcherAndRuleCounterHistoryHaveSettingsOfTheirOwnAsync`                                     | Fact | The model activity history retention no longer deletes the activation watcher, and the activation watcher retention does.                                                                                                                                                                                                                                                                          |

### CacheHashRetentionAdvisoryTests

`Jube.Test.Retention.CacheHashRetentionAdvisoryTests` — 2 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                                 |
|---------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `TheAdvisoryAppliesOnlyWhenTheOffloadIsOnAndThePurgeIsNotDeletingForReal` | Theory | The advisory applies only when the offload is on and the purge is not deleting for real. |
| `ItWarnsOnceAtStartUpWhenItAppliesAndSaysNothingWhenItDoesNot`            | Fact   | It warns once at start up when it applies and says nothing when it does not.             |

### RetentionPurgeTests

`Jube.Test.Retention.RetentionPurgeTests` — 12 tests. Category: Service.

| Test                                                                                      | Kind   | Verifies                                                                                                                                                                                            |
|-------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `OldArchivedTransactionsAreRemovedWithTheirKeysAndTagsAsync`                              | Fact   | Old archived transactions are removed with their keys and tags.                                                                                                                                     |
| `InboundQueueRowsOfADeletedOrMissingModelOrLogicallyClosedAreRemovedAndLiveOnesKeptAsync` | Fact   | The purge removes inbound queue rows whose model is deleted or missing and rows logically closed (Completed or Deleted), counts them in a dry run without removing, and keeps rows of a live model. |
| `RecentArchivedTransactionsAreKeptAsync`                                                  | Fact   | Recent archived transactions are kept.                                                                                                                                                              |
| `ATransactionAnOpenOrSuspendedCaseWasRaisedFromIsKeptWhateverItsAgeAsync`                 | Theory | A transaction an open or suspended case was raised from is kept whatever its age.                                                                                                                   |
| `ATransactionACaseUnderLegalHoldWasRaisedFromIsKeptEvenWhenTheCaseIsClosedAsync`          | Fact   | A transaction a case under legal hold was raised from is kept even when the case is closed.                                                                                                         |
| `ATransactionAClosedCaseWithNoHoldWasRaisedFromIsRemovedAndTheCaseSurvivesAsync`          | Fact   | A transaction a closed case with no hold was raised from is removed and the case survives.                                                                                                          |
| `ADryRunCountsWhatItWouldRemoveAndRemovesNothingAsync`                                    | Fact   | A dry run counts what it would remove and removes nothing.                                                                                                                                          |
| `ZeroDaysKeepsEverythingAsync`                                                            | Fact   | Zero days keeps everything.                                                                                                                                                                         |
| `ABacklogLargerThanTheChunkIsRemovedInSeveralChunksAsync`                                 | Fact   | A backlog larger than the chunk is removed in several chunks.                                                                                                                                       |
| `ExpiredAskJoobyMemoryAndCacheAreRemovedAndLiveOnesKeptAsync`                             | Fact   | Expired AskJooby memory and cache are removed and live ones kept.                                                                                                                                   |
| `LogicallyDeletedCacheHashFieldsAreRemovedInChunksAndLiveOnesKeptAsync`                   | Fact   | The purge removes the cache hash fields the application marked deleted, in chunks, counts them in a dry run without removing, and keeps live fields.                                                |
| `ExpiredAskJoobyRowsAndOrphanedQueueRowsAreRemovedInSeveralChunksAndLiveOnesKeptAsync`    | Fact   | Expired Ask Jooby memory and cache rows and orphaned queue rows are removed in chunks of two, and live rows are kept.                                                                               |

### SanctionExemptionSetTests

`Jube.Test.Engine.Sanctions.SanctionExemptionSetTests` — 8 tests. Category: Service. Collection: Database.

| Test                                                                           | Kind   | Verifies                                                                                   |
|--------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `SpellingVariantsOfTheSameNameShareAKey`                                       | Theory | Spelling variants of the same name share a key.                                            |
| `DifferentNamesHaveDifferentKeys`                                              | Fact   | Different names have different keys.                                                       |
| `AnApprovedExemptionAppliesToThatNameEntryAndTenantOnly`                       | Fact   | An approved exemption applies to that name entry and tenant only.                          |
| `AnExemptionStopsApplyingOnceItHasExpired`                                     | Fact   | An exemption stops applying once it has expired.                                           |
| `ReplacingTheSetForgetsWhatIsNoLongerApproved`                                 | Fact   | Replacing the set forgets what is no longer approved.                                      |
| `TheFingerprintIsZeroWithNoExemptionsAndChangesWhenTheTenantsExemptionsChange` | Fact   | The fingerprint is zero with no exemptions and changes when the tenants exemptions change. |
| `TheFingerprintDoesNotDependOnTheOrderTheExemptionsArriveIn`                   | Fact   | The fingerprint does not depend on the order the exemptions arrive in.                     |
| `OnlyExemptionsInForceAreLoadedSoTheFingerprintChangesOnceOneLapses`           | Fact   | Only exemptions in force are loaded so the fingerprint changes once one lapses.            |

### SanctionExemptionEngineTests

`Jube.Test.Engine.Sanctions.SanctionExemptionEngineTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                 | Kind | Verifies                                                                  |
|----------------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `AnExemptedEntryIsLeftOutOfTheMatchesAndTheAggregateAsync`           | Fact | An exempted entry is left out of the matches and the aggregate.           |
| `WhenEveryMatchIsExemptedThereIsNoSanctionResultAsync`               | Fact | When every match is exempted there is no sanction result.                 |
| `AnExemptionForAnotherTenantChangesNothingAsync`                     | Fact | An exemption for another tenant changes nothing.                          |
| `ApprovingAnExemptionStopsAResultCachedBeforeItFromBeingServedAsync` | Fact | Approving an exemption stops a result cached before it from being served. |

### SanctionRescreenTests

`Jube.Test.Engine.Sanctions.SanctionRescreenTests` — 9 tests. Category: Service.

| Test                                                                           | Kind | Verifies                                                                             |
|--------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `ARecentlyScreenedNameThatMatchesAChangedEntryIsRecordedAsAHitAsync`           | Fact | A recently screened name that matches a changed entry is recorded as a hit.          |
| `AnEntryThatDidNotChangeIsNotRescreenedAsync`                                  | Fact | An entry that did not change is not rescreened.                                      |
| `RunningAgainRecordsNoDuplicateHitAsync`                                       | Fact | Running again records no duplicate hit.                                              |
| `ANameOutsideTheWindowIsNotRescreenedAsync`                                    | Fact | A name outside the window is not rescreened.                                         |
| `AnApprovedExemptionKeepsTheNameFromBeingReportedAsync`                        | Fact | An approved exemption keeps the name from being reported.                            |
| `TheNumberOfNamesRescreenedForACheckIsCappedAsync`                             | Fact | The number of names rescreened for a check is capped.                                |
| `NothingIsScreenedWhenNoEntryChangedAsync`                                     | Fact | Nothing is screened when no entry changed.                                           |
| `AHitNotifiesTheHoldersOfTheSanctionsPermissionOncePerRunAsync`                | Fact | A hit notifies the holders of the sanctions permission once per run.                 |
| `UpsertingWithAnImportStampsInsertedAndRevivedEntriesButNotUnchangedOnesAsync` | Fact | Upserting with an import stamps inserted and revived entries but not unchanged ones. |

### CaseDigestTests

`Jube.Test.CaseDigest.CaseDigestTests` — 6 tests. Category: Service.

| Test                                                                | Kind   | Verifies                                                                 |
|---------------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `ASupervisorGetsOneNotificationPerWorkflowWithTheCountsAsync`       | Fact   | A supervisor gets one notification per workflow with the counts.         |
| `RunningTheDigestAgainTheSameDaySendsNothingMoreAsync`              | Fact   | Running the digest again the same day sends nothing more.                |
| `EmailIsOnlySentWhenSwitchedOnAndCarriesCountsButNoCaseKeysAsync`   | Fact   | Email is only sent when switched on and carries counts but no case keys. |
| `AWorkflowWithNothingOpenAndNothingClosedRecentlyGetsNoDigestAsync` | Fact   | A workflow with nothing open and nothing closed recently gets no digest. |
| `TheScheduleIsDueOnlyInTheHourOnTheChosenDays`                      | Theory | The schedule is due only in the hour on the chosen days.                 |
| `TheScheduleDoesNotRunTwiceInOneDay`                                | Fact   | The schedule does not run twice in one day.                              |

### PopulationStabilityTests

`Jube.Test.ModelDrift.PopulationStabilityTests` — 12 tests. Category: Unit.

| Test                                                   | Kind | Verifies                                                                                              |
|--------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `IdenticalDistributionsHaveNoDrift`                    | Unit | Identical windows give a PSI of zero.                                                                 |
| `ShiftedDistributionIsSignificant`                     | Unit | A large shift crosses the significant threshold and status 3.                                         |
| `SlightlyShiftedDistributionIsModerateOrStable`        | Unit | A tiny shift is not significant.                                                                      |
| `BinaryScoresOfTheSameMatchRateHaveNoDrift`            | Unit | Two windows of 1 and 0 scores with the same match rate give a PSI of zero.                            |
| `ARuleThatStartsMatchingWhereItNeverDidIsSignificant`  | Unit | A rule that never matched in the baseline and matches in the recent window is significant and finite. |
| `ARuleThatStopsMatchingIsSignificant`                  | Unit | A rule that matched in the baseline and stops is significant.                                         |
| `ABinaryScoreThatMatchesNearlyAlwaysIsNotLostInOneBin` | Unit | A rule matching nearly every transaction is not collapsed into one bin.                               |
| `AMatchRateRisingFromATenthToAQuarterIsModerate`       | Unit | A match rate of a tenth rising to a quarter is moderate.                                              |
| `PsiIsNeverNegativeAndIsFinite`                        | Unit | Unequal window sizes still give a finite non-negative PSI.                                            |
| `ConstantBaselineDoesNotThrow`                         | Unit | A constant baseline collapses to one cut point without failing.                                       |
| `EmptyWindowIsRefused`                                 | Unit | An empty window throws.                                                                               |
| `StatusFollowsThresholds`                              | Unit | Boundaries 0.1 and 0.25 map to moderate and significant.                                              |

### ModelDriftJobTests

`Jube.Test.ModelDrift.ModelDriftJobTests` — 5 tests. Category: Service.

| Test                                                             | Kind    | Verifies                                                                                       |
|------------------------------------------------------------------|---------|------------------------------------------------------------------------------------------------|
| `StableScoreIsRecordedWithoutNotificationAsync`                  | Service | A stable score is recorded with counts and no notification.                                    |
| `SignificantDriftIsRecordedAndNotifiedOncePerDayAsync`           | Service | A significant score is recorded each run but notified once per recipient per day (dedupe key). |
| `ARuleThatStopsMatchingDriftsAsAScoreOfOneAndZeroAsync`          | Service | An active rule that stops matching is recorded as source 5 with significant drift.             |
| `ARuleThatMatchedNothingInEitherWindowIsNotRecordedAsDriftAsync` | Service | A rule that matched nothing in either window is not recorded.                                  |
| `ThinWindowsAreSkippedAsync`                                     | Service | A window under the minimum sample is not checked.                                              |

### InboundQueueUnitTests

`Jube.Test.InboundQueue.InboundQueueUnitTests` — 3 tests. Category: Unit.

| Test                                                    | Kind | Verifies                                                                         |
|---------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `TheBackoffDoublesFromFiveSecondsAndStopsAtFiveMinutes` | Unit | The retry delay starts at 5 seconds, doubles per attempt and stops at 5 minutes. |
| `OnlyWellFormedJsonIsAccepted`                          | Unit | Only well-formed JSON bodies are accepted for the queue.                         |
| `DeeplyNestedJsonIsRefused`                             | Unit | JSON nested deeper than 64 levels is refused.                                    |
| `TheBackoffDoublesFromFiveSecondsAndStopsAtFiveMinutes` | Unit | The retry delay starts at 5 seconds, doubles per attempt and stops at 5 minutes. |
| `OnlyWellFormedJsonIsAccepted`                          | Unit | Only well-formed JSON bodies are accepted for the queue.                         |
| `DeeplyNestedJsonIsRefused`                             | Unit | JSON nested deeper than 64 levels is refused.                                    |

### InboundQueueConsumerTests

`Jube.Test.InboundQueue.InboundQueueConsumerTests` — 12 tests. Category: Service.

| Test                                                                              | Kind    | Verifies                                                                                                                                                                         |
|-----------------------------------------------------------------------------------|---------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ProcessedRowsAreLogicallyCompletedAndEachPayloadReachesTheModelAsync`            | Service | Processed rows are marked Completed with an emptied payload and every payload reaches the model.                                                                                 |
| `AClaimedBatchIsHandedBackInIdOrderWhateverTheDatabaseReturnsFirstAsync`          | Service | A claimed batch is handed back in id order, because the claiming statement returns its updated rows in whatever order the plan produces.                                         |
| `AClaimNeverTakesMoreRowsThanTheBatchAndTakesThemOldestFirstAsync`                | Service | A claim never takes more rows than the batch, because the rows to take are chosen once and not again for each row updated, and two claims in turn take the oldest rows in order. |
| `TwoNodesRunningTogetherProcessEveryRowExactlyOnceAsync`                          | Service | Two nodes claiming concurrently process every row exactly once.                                                                                                                  |
| `AFailureIsRetriedLaterWithAGrowingDelayThenKilledAtTheMaximumAsync`              | Service | A failure is retried later with a delay and marked dead at the maximum attempts.                                                                                                 |
| `AnExceptionRecordsOnlyItsTypeNeverItsMessageAsync`                               | Service | A failure records only the exception type, never its message.                                                                                                                    |
| `AnUnknownOrUnstartedModelIsRetriedNotLostAsync`                                  | Service | A model that is unknown or not started is retried, not lost.                                                                                                                     |
| `NothingIsClaimedUntilTheModelsHaveLoadedAsync`                                   | Service | Nothing is claimed before the models have loaded.                                                                                                                                |
| `ARowClaimedByADeadNodeIsTakenAgainOnlyAfterItsClaimExpiresAsync`                 | Service | The row of a crashed node is reclaimed only after its claim expires.                                                                                                             |
| `RowsAreClaimedOldestFirstAndInBatchesAsync`                                      | Service | Rows are claimed oldest first in batches.                                                                                                                                        |
| `CancellationReleasesWhatWasNotStartedSoNothingWaitsForTheClaimToExpireAsync`     | Service | Cancellation releases unstarted rows at once.                                                                                                                                    |
| `ANodeThatLostTheClaimOfARowCannotCompleteOrReleaseItAfterAnotherNodeTookItAsync` | Fact    | A node that lost the claim of a row cannot complete or release it after another node took it.                                                                                    |

### InboundQueueSafeErrorTests

`Jube.Test.InboundQueue.InboundQueueSafeErrorTests` — 4 tests. Category: Unit.

| Test                                                | Kind   | Verifies                                                   |
|-----------------------------------------------------|--------|------------------------------------------------------------|
| `AKnownReasonCodePassesThrough`                     | Theory | A known reason code passes through.                        |
| `AnExceptionReasonNeverReturnsTheExceptionTypeName` | Theory | An exception reason never returns the exception type name. |
| `AnyOtherStoredTextIsReturnedAsFailed`              | Theory | Any other stored text is returned as failed.               |
| `NothingStoredStaysNothing`                         | Fact   | Nothing stored stays nothing.                              |

### InboundQueueServiceTests

`Jube.Test.InboundQueue.InboundQueueServiceTests` — 5 tests. Category: Service.

| Test                                                                         | Kind    | Verifies                                                                                                                                         |
|------------------------------------------------------------------------------|---------|--------------------------------------------------------------------------------------------------------------------------------------------------|
| `AUserOfTheModelEnqueuesAndGetsTheRowIdBackAsync`                            | Service | A user of the model enqueues and gets 202 with the row id.                                                                                       |
| `RefusalsAreTheSameAsForTheLiveInvokeRouteAsync`                             | Service | Disabled, bad guid, unknown model, empty, oversized, malformed and anonymous requests are refused and nothing is stored.                         |
| `AUserWithoutARoleOnTheModelOrFromAnotherTenantCannotEnqueueAsync`           | Service | A user whose role is not allocated to the model is forbidden, and so is another tenant.                                                          |
| `AFullQueueAnswersTooManyRequestsAsync`                                      | Service | A full queue answers 429.                                                                                                                        |
| `DepthDeadListRequeueAndDeleteNeedTheModelPermissionAndStayInTheTenantAsync` | Service | Depth, dead list, requeue and delete need the model permission and stay inside the tenant; delete marks the row Deleted with an emptied payload. |

### AmqpInboundConsumerPlatformHoldTests

`Jube.Test.InboundQueue.AmqpInboundConsumerPlatformHoldTests` — 5 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                                               | Kind | Verifies                                                                                                                                 |
|------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------|
| `StartingWhileHeldDoesNotConsumeUntilTheReleaseAsync`                              | Fact | A consumer started while the platform is held does not consume until the release.                                                        |
| `AHoldCancelsTheConsumerAndTheReleaseConsumesAgainLeavingMessagesInTheBrokerAsync` | Fact | A hold cancels the consumer and the release consumes again with a new consumer.                                                          |
| `StoppingWhileHeldDoesNotWaitForHandlersParkedAtTheGateAsync`                      | Fact | Stopping while held does not wait for handlers parked at the gate and leaves their messages unacknowledged, and they proceed on release. |
| `StoppingWhenNotHeldStillWaitsForAnInFlightHandlerAsync`                           | Fact | Stopping when not held still waits for an in-flight handler.                                                                             |
| `StoppingCancelsTheConsumerOnceAndLaterHoldsDoNotConsumeAgainAsync`                | Fact | Stopping cancels the consumer once and later holds do not consume again.                                                                 |

### AmqpInboundConsumerTests

`Jube.Test.InboundQueue.AmqpInboundConsumerTests` — 8 tests. Category: Service.

| Test                                                            | Kind    | Verifies                                                                                                   |
|-----------------------------------------------------------------|---------|------------------------------------------------------------------------------------------------------------|
| `EveryMessageIsAcknowledgedOnlyAfterItWasProcessedAsync`        | Service | Messages are acknowledged after processing and the queue empties. Needs JubeTestRabbitMq (an amqp:// uri). |
| `AMessageBeingProcessedWhenTheNodeDiesIsDeliveredAgainAsync`    | Service | A message in flight when the connection dies is redelivered, so it was not acknowledged early.             |
| `AFailedMessageIsTriedOnceMoreThenDroppedNotLoopedForeverAsync` | Service | A failing message is retried once and then dropped.                                                        |
| `MessagesArrivingBeforeTheModelsHaveLoadedAreKeptNotLostAsync`  | Service | Messages before the models load are requeued and processed once they have.                                 |
| `AtMostThePrefetchIsHeldUnacknowledgedAtOnceAsync`              | Service | No more than the prefetch is held unacknowledged.                                                          |
| `AMessageWithoutAUsableModelHeaderIsDroppedAsync`               | Service | A message with no usable model header is dropped.                                                          |
| `AnUnknownModelIsRetriedOnceThenDroppedAsync`                   | Service | An unknown model is retried once and then dropped.                                                         |
| `StoppingWaitsForTheMessagesInFlightAndStopsDeliveryAsync`      | Service | Stopping waits for in-flight messages and cancels the consumer.                                            |

### SanctionMatchAlgorithmTests

`Jube.Test.Engine.Sanctions.SanctionMatchAlgorithmTests` — 10 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                                                      |
|-----------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `WithoutOptionsTheMatcherBehavesExactlyAsItAlwaysDid`           | Unit | No options and default options give the original Levenshtein results.                         |
| `JaroWinklerAcceptsAPartOnlyAtOrAboveTheMinimumSimilarity`      | Unit | A part is accepted by Jaro-Winkler only at or above the minimum similarity.                   |
| `JaroWinklerStillHonoursTheMaximumEditDistance`                 | Unit | The check's maximum edit distance still caps a Jaro-Winkler match.                            |
| `JaroWinklerRewardsAMatchingPrefixWhereEditDistanceDoesNot`     | Unit | A shared prefix keeps a Jaro-Winkler match that edit distance would lose.                     |
| `TokenSetIgnoresTheOrderOfTheParts`                             | Unit | Token set matches the same parts in a different order.                                        |
| `TokenSetLowersTheScoreForEveryPartLeftUnmatched`               | Unit | Extra unmatched parts lower the token set score, so a lower minimum is needed.                |
| `TokenSetRejectsUnrelatedNamesAndEmptyInput`                    | Unit | Unrelated names and empty input never match.                                                  |
| `TransliterationLetsACyrillicNameMatchItsLatinSpellingBothWays` | Unit | Transliteration matches Cyrillic and Latin spellings both ways; without it they do not match. |
| `TransliterationDoesNotChangeLatinMatches`                      | Unit | Transliteration leaves Latin matches unchanged.                                               |
| `ALatinTokenViewIsCachedAndRefreshedWhenTheValueChanges`        | Unit | The Latin token view is cached and refreshed when the entry value changes.                    |

### SanctionMatchBenchmarkTests

`Jube.Test.Engine.Sanctions.SanctionMatchBenchmarkTests` — 1 test. Category: Unit.

| Test                                                 | Kind | Verifies                                                                                                            |
|------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------|
| `EachAlgorithmIsMeasuredAgainstTheSameLabelledPairs` | Unit | Reports precision and recall of each algorithm on 24 labelled name pairs; a stricter threshold never raises recall. |

### SanctionSearchMatchOptionsTests

`Jube.Test.Engine.Sanctions.SanctionSearchMatchOptionsTests` — 2 tests. Category: Unit.

| Test                                                      | Kind | Verifies                                                                                  |
|-----------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `ARequestWithoutTheMatchingOptionsKeepsTheEngineDefaults` | Fact | A manual search naming none of the matching options is matched with the engine defaults.  |
| `TheMatchingOptionsOfTheRequestReachTheEngine`            | Fact | The match algorithm, minimum similarity and transliteration of a search reach the engine. |

### AmqpConcurrencyLimiterTests

`Jube.Test.Engine.BackgroundTasks.AmqpConcurrencyLimiterTests` — 4 tests. Category: Unit.

| Test                                                                | Kind   | Verifies                                                                        |
|---------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `NoMoreThanTheLimitRunAtOnceAndEveryMessageStillRunsAsync`          | Fact   | No more than the limit run at once and every message still runs.                |
| `TheSlotIsReleasedWhenTheWorkThrowsAsync`                           | Fact   | The slot is released when the work throws.                                      |
| `AMessageWaitingForASlotIsDroppedQuietlyWhenTheHostStopsAsync`      | Fact   | A message waiting for a slot is dropped quietly when the host stops.            |
| `TheLimitComesFromAmqpPrefetchAndAnUnusableValueFallsBackWithAWarn` | Theory | The limit comes from AmqpPrefetch and an unusable value falls back with a warn. |

### InterlockedSumTests

`Jube.Test.Engine.Helpers.InterlockedSumTests` — 2 tests. Category: Unit.

The lock free addition to a running total.

| Test                            | Kind | Verifies                                                  |
|---------------------------------|------|-----------------------------------------------------------|
| `AddsToTheTotal`                | Fact | A value is added to the total held.                       |
| `LosesNoAdditionUnderContention` | Fact | Additions made from many threads at once are all counted. |

### ThrottledLoggerTests

`Jube.Test.Engine.Helpers.ThrottledLoggerTests` — 3 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                                  |
|-----------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `TheFirstLineIsWrittenAndRepeatsInsideTheIntervalAreSuppressed` | Fact | The first line is written and repeats inside the interval are suppressed. |
| `TheNextLineAfterTheIntervalCountsWhatWasSuppressed`            | Fact | The next line after the interval counts what was suppressed.              |
| `DifferentKeysAreThrottledIndependently`                        | Fact | Different keys are throttled independently.                               |

### DispatchProcessHelpersLoggingTests

`Jube.Test.Engine.Helpers.DispatchProcessHelpersLoggingTests` — 1 test. Category: Unit.

| Test                                                          | Kind | Verifies                                                            |
|---------------------------------------------------------------|------|---------------------------------------------------------------------|
| `AFailedDispatchIsLoggedAtErrorEvenWhenInfoLoggingIsOffAsync` | Fact | A failed dispatch is logged at error even when info logging is off. |

### DispatchNotificationHelpersTests

`Jube.Test.Engine.Helpers.DispatchNotificationHelpersTests` — 2 tests.
Category: Unit. Collection: DispatchNotificationHelpers.

| Test                                                               | Kind | Verifies                                                                   |
|--------------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `AMessageThatTimesOutIsReportedAsFailedAndDoesNotEndTheRelayAsync` | Fact | A message that times out is reported as failed and does not end the relay. |
| `AStopRequestedWhileAMessageIsInFlightStillEndsTheRelayAsync`      | Fact | A stop requested while a message is in flight still ends the relay.        |

### PruneLoopFailureTests

`Jube.Test.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.PruneLoopFailureTests` — 3 tests. Category: Unit.

| Test                                                                          | Kind | Verifies                                                                              |
|-------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `TheCachePruneLoopLogsAFailingCycleAndRunsTheNextOneAsync`                    | Fact | The cache prune loop logs a failing cycle and runs the next one.                      |
| `TheLruJournalPruneLoopLogsAFailingCycleAndRunsTheNextOneAsync`               | Fact | The Lru journal prune loop logs a failing cycle and runs the next one.                |
| `TheLruJournalPruneRemovesExpiredMembersOfTheJournalKeyedByTheModelGuidAsync` | Fact | The lru journal prune removes expired members of the journal keyed by the model guid. |

## Case risk learning, entity rating and model monitoring

### OutcomeCoverageTests

`Jube.Test.CaseRisk.OutcomeCoverageTests` — 2 tests. Category: Unit.

| Test                                           | Kind   | Verifies                                                                                             |
|------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `ReportsWhatTheStatusesAreMissing`             | Theory | A workflow with no confirmed or no not confirmed status reports the gap, and one with both does not. |
| `AnEmptySettingIsShownWithTheEnvironmentValue` | Fact   | Each ranking setting is shown with the value in force and whether it is the environment default.     |

### EntityRiskSuggesterTests

`Jube.Test.CaseRisk.EntityRiskSuggesterTests` — 2 tests. Category: Unit.

| Test                                    | Kind   | Verifies                                                                                   |
|-----------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `SuggestsTheHighestTierAnyFactorGives`  | Theory | The suggested tier and factors for each kind of evidence, and none where nothing is known. |
| `TheTierIdsAreThoseOfTheEntityRiskTier` | Fact   | The suggested tier ids match the entity risk tiers.                                        |

### ModelScoreEvidenceTests

`Jube.Test.CaseRisk.ModelScoreEvidenceTests` — 7 tests. Category: Unit.

| Test                                                                 | Kind   | Verifies                                                                                                      |
|----------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------|
| `ReadsEveryKindOfScoreFromTheCreatingTransaction`                    | Fact   | Exhaustive, Advanced Analytics, HTTP Adaptation and response elevation scores are read from the case payload. |
| `ACaseWithNoScoresReadsAsNone`                                       | Theory | An empty or unreadable payload has no scores.                                                                 |
| `BandsDivideTheScoresIntoQuartersAndOneRepeatedValueHasNoCuts`       | Fact   | Score bands are quarters of the closed cases, and a constant score has none.                                  |
| `EvidenceCountsTheClosedCasesOfTheSameBandInOneOverlapGroup`         | Fact   | Model score evidence counts the same band and all of it shares one overlap group.                             |
| `ACaseWithNoActivationsReadsAsNoFiredRules`                          | Theory | An empty, unreadable or malformed payload has no fired rules.                                                 |
| `TheFiredRulesAreTheNamesOfTheActivationsOfTheCreatingTransaction`   | Fact   | The fired rules are the names of the activations archived with the creating transaction.                      |
| `SignificantDriftSinceTheStatementTriggersAReviewUntilANewStatement` | Fact   | Drift since the statement gives Review triggered, Overdue takes precedence, and a newer statement clears it.  |

### SeededDashboardOutcomeDefinitionTests

`Jube.Test.Migrations.SeededDashboardOutcomeDefinitionTests` — 1 test. Category: Unit.

| Test                                            | Kind | Verifies                                                                                        |
|-------------------------------------------------|------|-------------------------------------------------------------------------------------------------|
| `NoSeedScriptDecidesAnOutcomeFromAClosedReason` | Fact | No seed script writes a dashboard that decides confirmed or not confirmed from a closed reason. |

Hand-written Vitest rows: `caseRisk/__tests__/CaseRiskSummaryCard.spec.ts` verifies the warning for a missing outcome
and the value in force of each ranking setting; `entityRisk/__tests__/EntityRiskPage.spec.ts` verifies that no score is
offered or sent with a proposal.

### VersionOneMarkupTests

`Jube.Test.Migrations.VersionOneMarkupTests` — 2 tests. Category: Unit.

| Test                                           | Kind   | Verifies                                             |
|------------------------------------------------|--------|------------------------------------------------------|
| `MarkupTheCurrentDialectAcceptsIsLeftUnmarked` | Theory | Markup the current dialect accepts is left unmarked. |
| `MarkupTheCurrentDialectRefusesIsVersionOne`   | Theory | Markup the current dialect refuses is version one.   |

### MigrationAdvisoryLockServiceTests

`Jube.Test.Migrations.Upgrade.MigrationAdvisoryLockServiceTests` — 3 tests. Category: Service.

| Test                                                                        | Kind | Verifies                                                                           |
|-----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `ASecondMigratorWaitsUntilTheFirstReleasesTheLockAsync`                     | Fact | A second migrator waits until the first releases the lock.                         |
| `AWaitingMigratorHoldsNoSnapshotSoTheFirstCanBuildAnIndexConcurrentlyAsync` | Fact | A waiting migrator holds no snapshot so the first can build an index concurrently. |
| `TheMigratedTestDatabaseHoldsTheNewestVersionAndPassesThePreflightAsync`    | Fact | The migrated test database holds the newest version and passes the preflight.      |

### UpgradeRuleScriptCompilerTests

`Jube.Test.Migrations.Upgrade.UpgradeRuleScriptCompilerTests` — 4 tests. Category: Unit.

| Test                                                                        | Kind   | Verifies                                                                                   |
|-----------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `AScriptDeclaringANameTheVersionTwoWrapperTakesIsListedWithItsRuleAndModel` | Theory | A script declaring a name the version two wrapper takes is listed with its rule and model. |
| `AScriptOfAModelWithNoEnvironmentIsCompiledAgainstAnEmptyOne`               | Fact   | A script of a model with no environment is compiled against an empty one.                  |
| `AScriptThatCompilesWithTheVersionTwoWrapperIsNotListed`                    | Fact   | A script that compiles with the version two wrapper is not listed.                         |
| `AnEmptyScriptIsNotCompiled`                                                | Fact   | An empty script is not compiled.                                                           |

### UpgradePreflightTests

`Jube.Test.Migrations.Upgrade.UpgradePreflightTests` — 3 tests. Category: Unit.

| Test                                            | Kind | Verifies                                         |
|-------------------------------------------------|------|--------------------------------------------------|
| `APassingPreflightReturnsItsNoticesAsync`       | Fact | A passing preflight returns its notices.         |
| `ARefusedPreflightStopsTheMigratingNodeAsync`   | Fact | A refused preflight stops the migrating node.    |
| `TheCommandLineVerbNeedsAConnectionStringAsync` | Fact | The command line verb needs a connection string. |

### UpgradePreflightEvaluatorTests

`Jube.Test.Migrations.Upgrade.UpgradePreflightEvaluatorTests` — 8 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                               |
|---------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `AHealthyVersionOneDatabaseIsNotRefused`                                  | Fact   | A healthy version one database is not refused.                                         |
| `AMissingExtensionIsRefused`                                              | Theory | A missing extension is refused.                                                        |
| `APermissionIdTakenUnderAnotherNameIsRefused`                             | Fact   | A permission id taken under another name is refused.                                   |
| `APermissionIdTakenUnderTheSameNameIsRefusedBecauseTheInsertWouldCollide` | Fact   | A permission id taken under the same name is refused because the insert would collide. |
| `AServerBelowPostgres16IsRefused`                                         | Theory | A server below postgres16 is refused.                                                  |
| `TakenPermissionIdsAreNotCheckedOnceVersionTwoHasRun`                     | Fact   | Taken permission ids are not checked once version two has run.                         |
| `TheExpectedPermissionsAreExactlyTheIdsTheMigrationInserts`               | Fact   | The expected permissions are exactly the ids the migration inserts.                    |
| `TheInformationIsPrintedWithoutRefusing`                                  | Fact   | The information is printed without refusing.                                           |

### SchemaCurrentWaitTests

`Jube.Test.Migrations.Upgrade.SchemaCurrentWaitTests` — 4 tests. Category: Unit.

| Test                                                                  | Kind | Verifies                                                                     |
|-----------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `ACurrentSchemaDoesNotWaitOrWarnAsync`                                | Fact | A current schema does not wait or warn.                                      |
| `AReadFailureKeepsWaitingAsync`                                       | Fact | A read failure keeps waiting.                                                |
| `AShutdownStopsTheWaitAsync`                                          | Fact | A shutdown stops the wait.                                                   |
| `TheWaitEndsWhenVersionInfoReachesTheVersionAndWarnsOnceAMinuteAsync` | Fact | The wait ends when version info reaches the version and warns once a minute. |

### MigrationVersionsTests

`Jube.Test.Migrations.Upgrade.MigrationVersionsTests` — 3 tests. Category: Unit.

| Test                                                         | Kind | Verifies                                                              |
|--------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `AnAssemblyWithNoMigrationsDeclaresNothing`                  | Fact | An assembly with no migrations declares nothing.                      |
| `TheHighestDeclaredVersionIsTheNewestMigrationOfTheAssembly` | Fact | The highest declared version is the newest migration of the assembly. |
| `VersionTwoIsTheDatabaseMigration`                           | Fact | Version two is the database migration.                                |

### MigrationAdvisoryLockTests

`Jube.Test.Migrations.Upgrade.MigrationAdvisoryLockTests` — 1 test. Category: Unit.

| Test                                 | Kind | Verifies                                    |
|--------------------------------------|------|---------------------------------------------|
| `TheLockKeyIsFixedAndSpellsJubeMigr` | Fact | The lock key is fixed and spells jube migr. |

### RuleLanguageSeedTests

`Jube.Test.Migrations.RuleLanguageSeedTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                              | Kind   | Verifies                                                                 |
|-------------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `ARenamedAndALogicallyDeletedSeedAreLeftAsThePersonLeftThemAsync` | Fact   | A renamed and a logically deleted seed are left as the person left them. |
| `EverySeededRuleExistsOnceApprovedInactiveAndCompilesAsync`       | Theory | Every seeded rule exists once approved inactive and compiles.            |
| `RunningTheSeedsAgainAddsNothingAndChangesNoRowAsync`             | Fact   | Running the seeds again adds nothing and changes no row.                 |

## Durable RESP queues

### OtherQueueWorkTests

`Jube.Test.Engine.Queues.OtherQueueWorkTests` — 8 tests. Category: Service. Collection: Database.

| Test                                                                                   | Kind | Verifies                                                                                          |
|----------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `AWebhookWaitsOutAnEndpointThatIsDownAndIsDeliveredOnceWithTheSameIdempotencyKeyAsync` | Fact | A webhook waits out an endpoint that is down and is delivered once with the same idempotency key. |
| `AWebhookRefusedByTheOutboundPolicyIsAcknowledgedAndNotRetriedAsync`                   | Fact | A webhook refused by the outbound policy is acknowledged and not retried.                         |
| `ATextMessageTheProviderCannotTakeIsRetriedAndThenSentOnceAsync`                       | Fact | A text message the provider cannot take is retried and then sent once.                            |
| `AnEmailTheMailServerCannotTakeIsAFailureAndStaysQueuedAsync`                          | Fact | An email the mail server cannot take is a failure and stays queued.                               |
| `AProcessTheDatabaseRefusesForAWhileIsRetriedAndWrittenOnceAsync`                      | Fact | A process the database refuses for a while is retried and written once.                           |
| `AWatcherRowWaitsOutADatabaseThatIsDownAndIsWrittenOnceAsync`                          | Fact | A watcher row waits out a database that is down and is written once.                              |
| `AWatcherRowTheDatabaseRejectsIsDeadLetteredAndTheRestOfTheBatchIsWrittenAsync`        | Fact | A watcher row the database rejects is dead lettered and the rest of the batch is written.         |
| `ATagWaitsForItsArchiveRowAndIsThenAppliedAsync`                                       | Fact | A tag waits for its archive row and is then applied.                                              |

### AsyncInvokeQueueWorkTests

`Jube.Test.Engine.Queues.Asynchronous.AsyncInvokeQueueWorkTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                               | Kind | Verifies                                                                                                                                                                       |
|--------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AMessageOfADeletedModelIsDeadLetteredAsync`                       | Fact | A message of a deleted model is dead lettered.                                                                                                                                 |
| `AGeneralFailureOfTheInvocationIsNotRetriedAndIsDeadLetteredAsync` | Fact | A general failure of the invocation before it is archived is not retried: the message is dead lettered as processing failed, an error is logged and the batch is acknowledged. |
| `AMessageOfAModelNotLoadedHereIsKeptForLaterAsync`                 | Fact | A message of a model not loaded here is kept for later.                                                                                                                        |
| `OnlyStartedAndDeletedModelsAreOfferedToTheConsumer`               | Fact | Only started and deleted models are offered to the consumer.                                                                                                                   |

### AsyncInvokeTwoHostTests

`Jube.Test.Engine.Queues.Asynchronous.AsyncInvokeTwoHostTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                    | Kind | Verifies                                                                                          |
|-----------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `AnInvocationQueuedByOneHostIsProcessedByAnotherAndAnswersAsTheSynchronousOneDoesAsync` | Fact | An invocation queued by one host is processed by another and answers as the synchronous one does. |

### PermanentDestinationFailureTests

`Jube.Test.Engine.Queues.PermanentDestinationFailureTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                       | Kind   | Verifies                                                                        |
|----------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `AWebhookTheEndpointCanNeverAcceptIsDeadLetteredAsync`                     | Theory | A webhook the endpoint can never accept is dead lettered.                       |
| `AWebhookThatMayYetSucceedStaysQueuedAsync`                                | Theory | A webhook that may yet succeed stays queued.                                    |
| `ANotificationWithAnInvalidDestinationIsDeadLetteredWithoutBeingSentAsync` | Theory | A notification with an invalid destination is dead lettered without being sent. |
| `OnlyADestinationThatCannotBeAPhoneNumberIsInvalid`                        | Theory | Only a destination that cannot be a phone number is invalid.                    |
| `AnEmailWithNoSmtpSettingsIsDeadLetteredAndRecordsAFailedHoldLegAsync`     | Fact   | An email with no SMTP settings is dead lettered and records a failed hold leg.  |

### RespMessageQueueFailureTests

`Jube.Test.Engine.Queues.RespMessageQueueFailureTests` — 5 tests. Category: Unit.

| Test                                                   | Kind   | Verifies                                                                                 |
|--------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `APermanentSmtpRejectionIsADestinationRejection`       | Theory | A permanent SMTP rejection, such as an unavailable mailbox, is a destination rejection.  |
| `ATemporarySmtpFailureIsRetried`                       | Theory | A temporary SMTP failure, such as a busy mailbox or a service not available, is retried. |
| `APermanentSmsGatewayRejectionIsADestinationRejection` | Theory | A client error from the SMS gateway other than 408 or 429 is a destination rejection.    |
| `ATemporarySmsGatewayFailureIsRetried`                 | Theory | A timeout, rate limit or server error from the SMS gateway is retried.                   |
| `AnSmsGatewayThatCannotBeReachedIsRetried`             | Fact   | An SMS gateway that cannot be reached is retried.                                        |

### HoldLegQueueWorkTests

`Jube.Test.Engine.Queues.HoldLegQueueWorkTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                         | Kind | Verifies                                                                              |
|------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `AWebHookOutcomeOfAHeldPaymentIsRecordedOnceAfterADatabaseOutageAsync`       | Fact | A web hook outcome of a held payment is recorded once after a database outage.        |
| `ARejectedDestinationOfAHeldPaymentQueuesItsLegForTheModelOfTheMessageAsync` | Fact | A rejected destination of a held payment queues its leg for the model of the message. |
| `ALegDeliveredTwiceIsRecordedOnceAndVersionsTheArchiveOnceAsync`             | Fact | A leg delivered twice is recorded once and versions the archive once.                 |
| `ALegWaitsForItsArchiveRowAsync`                                             | Fact | A leg waits for its archive row.                                                      |
| `ALegStillWithoutAnArchiveRowAfterTheWindowIsDeadLetteredAsync`              | Fact | A leg still without an archive row after the window is dead lettered.                 |

### TagQueueWorkTests

`Jube.Test.Engine.Queues.TagQueueWorkTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                  | Kind | Verifies                                                                                                                                                          |
|-----------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ATagWithNoArchiveRowDoesNotBlockTheTagsBehindItAsync`                | Fact | A tag with no archive row does not block the tags behind it.                                                                                                      |
| `ATagStillWithoutAnArchiveRowAfterTheWindowIsDeadLetteredAsync`       | Fact | A tag still without an archive row after the window is dead lettered.                                                                                             |
| `ADatabaseOutageDoesNotDeadLetterATagHoweverOldAsync`                 | Fact | A database outage does not dead letter a tag however old.                                                                                                         |
| `AnOldTagWaitsWhileItsTenantsArchiveQueuesStillHoldTransactionsAsync` | Fact | A tag older than the window keeps waiting while the archive queues of its tenant hold a transaction, queued or in hand, and is dead lettered once they are empty. |

### QueueFailurePathTests

`Jube.Test.Engine.Queues.QueueFailurePathTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                  | Kind | Verifies                                                                      |
|-----------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `AnUnreadableCaseMessageIsDeadLetteredAndAcknowledgedAsync`           | Fact | An unreadable case message is dead lettered and acknowledged.                 |
| `AnUnreadableArchiveMessageIsDeadLetteredAndAcknowledgedAsync`        | Fact | An unreadable archive message is dead lettered and acknowledged.              |
| `ACaseTheDatabaseCanNeverAcceptIsDeadLetteredAndTheQueueMovesOnAsync` | Fact | A case the database can never accept is dead lettered and the queue moves on. |

### RespMessageQueueRelayTests

`Jube.Test.Engine.Helpers.RespMessageQueueRelayTests` — 7 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                                | Kind | Verifies                                                                                                                       |
|---------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------|
| `EveryItemIsDeliveredOnceAndAcknowledgedAsync`                      | Fact | Every item is delivered once and acknowledged.                                                                                 |
| `AFailingOwnerBacksOffWithoutDelayingTheOtherOwnersOfTheQueueAsync` | Fact | A failing owner of a queue is skipped until its own backoff is due while the other owners of the queue carry on without delay. |
| `WorkThatFailsAndThenSucceedsLosesNothingAndKeepsTheOrderAsync`     | Fact | Work that fails and then succeeds loses nothing and keeps the order.                                                           |
| `AStopLetsTheBatchInHandFinishAndAcknowledgesItAsync`               | Fact | A stop lets the batch in hand finish and acknowledges it.                                                                      |
| `AStopWhoseDrainTimeRunsOutReturnsTheBatchToTheHeadAsync`           | Fact | A stop whose drain time runs out returns the batch to the head.                                                                |
| `AHoldEngagedWhileTheLoopIsIdleParksItBeforeItTakesAnythingAsync`   | Fact | A hold engaged while the loop is idle parks it before it takes anything.                                                       |
| `UnreadableBodiesAreHandedOverBeforeTheBatchIsAcknowledgedAsync`    | Fact | Unreadable bodies are handed over before the batch is acknowledged.                                                            |

### RespMessageQueueSerializationTests

`Jube.Test.Engine.Helpers.RespMessageQueueSerialization.RespMessageQueueSerializationTests` — 13 tests. Category: Unit.

| Test                                                                                   | Kind   | Verifies                                                                                             |
|----------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `EveryReachableTypeAndPropertyIsDecorated`                                             | Fact   | Every reachable type and property is decorated.                                                      |
| `TheKeysOfAQueuedTypeAreOnlyEverAppended`                                              | Theory | The keys of a queued type are only ever appended.                                                    |
| `APayloadPopulatedInEveryMemberBuildsByteIdenticalArchiveJsonAfterTheRoundTrip`        | Theory | A payload populated in every member builds byte identical archive JSON after the round trip.         |
| `AnEmptyPayloadBuildsByteIdenticalArchiveJsonAfterTheRoundTrip`                        | Fact   | An empty payload builds byte identical archive JSON after the round trip.                            |
| `SeveralEntriesInEveryDictionaryKeepEveryValueAlthoughAPooledDictionaryHasItsOwnOrder` | Fact   | Several entries in every dictionary keep every value although a pooled dictionary has its own order. |
| `EveryQueuedMemberComesBackIncludingThoseTheArchiveJsonLeavesOut`                      | Fact   | Every queued member comes back including those the archive JSON leaves out.                          |
| `ThePayloadDictionaryKeepsItsOrderAndTheStoredTypeOfEveryValue`                        | Fact   | The payload dictionary keeps its order and the stored type of every value.                           |
| `AnEmptyPayloadDictionaryComesBackAbleToGrow`                                          | Fact   | An empty payload dictionary comes back able to grow.                                                 |
| `TheKindAndTicksOfADateSurvive`                                                        | Theory | The kind and ticks of a date survive.                                                                |
| `TheSmallMessagesComeBackEqual`                                                        | Fact   | The small messages come back equal.                                                                  |
| `AnAppendedKeyReadsOldBytesAndAnOldReaderReadsNewBytes`                                | Fact   | An appended key reads old bytes and an old reader reads new bytes.                                   |
| `AMessageThatIsNotAPayloadFailsAsASerialisationError`                                  | Fact   | A message that is not a payload fails as a serialisation error.                                      |
| `TheMembersTheArchiveReadsDespiteBeingLeftOutOfItsJsonAreQueued`                       | Fact   | The members the archive reads despite being left out of its JSON are queued.                         |

### ArchiveGoldenTests

`Jube.Test.Engine.Archiving.ArchiveGoldenTests` — 1 test. Category: Service. Collection: Database.

| Test                                                            | Kind | Verifies                                                             |
|-----------------------------------------------------------------|------|----------------------------------------------------------------------|
| `TheArchivedRowsAndResponsesAreWhatTheyWereBeforeTheQueueAsync` | Fact | The archived rows and responses are what they were before the queue. |

### ArchiveQueueWorkTests

`Jube.Test.Engine.Archiving.ArchiveQueueWorkTests` — 11 tests. Category: Service. Collection: Database.

| Test                                                                                               | Kind | Verifies                                                                                                     |
|----------------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------|
| `ABatchIsArchivedInOneTransactionWithBothDatesAndItsCasesAreQueuedAsync`                           | Fact | A batch is archived in one transaction with both dates and its cases are queued.                             |
| `ABatchRedeliveredAfterItsCommitArchivesNothingTwiceDeadLettersNothingAndQueuesTheCasesAgainAsync` | Fact | A batch redelivered after its commit archives nothing twice dead letters nothing and queues the cases again. |
| `ABatchWithOneAlreadyArchivedTransactionArchivesTheRestAsync`                                      | Fact | A batch with one already archived transaction archives the rest.                                             |
| `ABatchHoldingTheSameTransactionTwiceArchivesItOnceAsync`                                          | Fact | A batch holding the same transaction twice archives it once.                                                 |
| `ABatchWithAValueTheDatabaseRejectsGoesWholeToTheDeadLetterTableAndLaterBatchesArchiveAsync`       | Fact | A batch with a value the database rejects goes whole to the dead letter table and later batches archive.     |
| `ATransientFailureBetweenTheTwoCopiesCommitsNothingAndTheRetryArchivesAllAsync`                    | Fact | A transient failure between the two copies commits nothing and the retry archives all.                       |
| `AHostKilledBetweenTheCommitAndTheAcknowledgementLeavesEveryTransactionArchivedExactlyOnceAsync`   | Fact | A host killed between the commit and the acknowledgement leaves every transaction archived exactly once.     |
| `ASecondHostDrainsWhatTheFirstQueuedIncludingADeactivatedAndADeletedModelAsync`                    | Fact | A second host drains what the first queued including a deactivated and a deleted model.                      |
| `AFullQueueFailsTheInvocationAndQueuesNothingAsync`                                                | Fact | A full queue fails the invocation and queues nothing.                                                        |
| `ATransactionHoldingTheSameKeyTwiceArchivesOneKeyRowWithTheLastValueAsync`                         | Fact | A transaction carrying the same archive key twice writes one key row with the last value.                    |
| `ARedeliveredBatchLosesNoKeysAndWritesNoneTwiceAsync`                                              | Fact | A batch delivered again after its commit loses no archive keys and writes none twice.                        |

### ArchiveGraphQueueTests

`Jube.Test.Engine.Archiving.ArchiveGraphQueueTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                  | Kind | Verifies                                                                      |
|-----------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `TheGraphQueueJobKeepsRunningWhereThereIsNoEngineAsync`               | Fact | The graph queue job keeps running where there is no engine.                   |
| `AnArchivedBatchIsQueuedOnceForTheGraphAndTheGraphJobConsumesItAsync` | Fact | An archived batch is queued once for the graph and the graph job consumes it. |

### ArchiveQueueDatabaseOutageTests

`Jube.Test.Engine.Archiving.ArchiveQueueDatabaseOutageTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                  |
|-----------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `InvocationsSucceedWhileTheDatabaseIsDownAndAllAreArchivedOnceWhenItReturnsAsync` | Fact | Invocations succeed while the database is down and all are archived once when it returns. |

### DatabaseOutageRecoveryTests

`Jube.Test.Engine.Outage.DatabaseOutageRecoveryTests` — 1 test. Category: Service. Collection: Database.

A database outage and recovery in one pass. A real engine runs a scaffolded model in its own tenant, and the invoke
endpoints are served with the real authentication handler and a real `X-API-KEY`. The application reaches Postgres only
through a TCP proxy held by the test, so cutting the proxy fails pooled and new connections while the database server
itself keeps running. Invocations and a tag are accepted after the held authentication answer has expired. When the
database returns, an archive consumer is abandoned with one batch committed but not acknowledged and one batch not yet
written, the queue sweep returns both, and a new archiver drains the queue. Every accepted transaction must have exactly
one archive row, one case, one SMS, one web hook and both hold legs recorded as sent, the tag must be applied once, and
no message of the tenant may be dead lettered.

It does not cover a stop of the Postgres server, an outage of the cache, a restart of the application process, email
notifications, AMQP dispatch, sign-in by token, or throughput.

| Test                                                                                | Kind | Verifies                                                                                                    |
|-------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------|
| `ApiKeyInvocationsAcceptedWhileTheDatabaseIsUnreachableAreAllAccountedForOnceAsync` | Fact | API key invocations accepted while the database is unreachable are all accounted for once after it returns. |

### DatabaseOutageAuthenticationTests

`Jube.Test.Engine.Outage.DatabaseOutageAuthenticationTests` — 3 tests. Category: Service. Collection: Database.

The authentication of the invoke endpoints against a real engine and the real handler, with the state of a user held for
an hour so that only an announcement can change it. The application reaches Postgres through the same proxy as the
outage and recovery test. The announcements are published on the real Resp connection, as another node would publish
them.

| Test                                                                                      | Kind | Verifies                                                                                                                                                         |
|-------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ATokenIsRefusedOnInvokeWhileTheDatabaseIsUnreachableAsync`                               | Fact | A token is admitted on the invoke endpoint while the database is reachable and refused while it is unreachable.                                                  |
| `AnApiKeyUserBlockedAndAnnouncedByAnotherNodeIsRefusedAndAdmittedAgainWhenUnblockedAsync` | Fact | A user blocked in the database stays admitted until the block is announced by another node, is then refused, and is admitted again when unblocked and announced. |
| `AnApiKeyUserWhoseStateIsNotHeldIsRefusedWhileTheDatabaseIsUnreachableAsync`              | Fact | An API key user whose state has been dropped is refused while the database is unreachable and admitted again when it returns.                                    |

### PayloadMigrationAbstractionEngineTests

`Jube.Test.Engine.PayloadMigrationAbstractionEngineTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                  | Kind | Verifies                                                                     |
|-----------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `APayloadCachedBeforeTheMoveIsCountedByAnAbstractionRuleAfterItAsync` | Fact | A payload cached before the move is counted by an abstraction rule after it. |

### RespMessageQueuePlatformHoldDrainTests

`Jube.Test.Engine.Helpers.RespMessageQueuePlatformHoldDrainTests` — 1 test. Category: Service. Collection: PlatformHoldGate.

| Test                                                             | Kind   | Verifies                                                               |
|------------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `AHeldConsumerReportsNothingInFlightAndStaysSoWithABacklogAsync` | Theory | A held consumer reports nothing in flight and stays so with a backlog. |

### ManageCountersQueueBalanceTests

`Jube.Test.Engine.BackgroundTasks.ManageCountersQueueBalanceTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                         | Kind | Verifies                                                                            |
|------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `TheBalanceRecordsTheDepthOfEachOfTheArchiveAndActivationWatcherQueuesAsync` | Fact | The balance records the depth of each of the archive and activation watcher queues. |
