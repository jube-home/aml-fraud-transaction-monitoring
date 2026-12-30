---
layout: default
title: Service Queries
nav_order: 14
parent: Testing
grand_parent: Developers
---

# Service Queries

Tests of the query services, one per reporting or page query, covering execution, shaping and tenancy isolation of each
query.

## Case by case key value

### CaseByCaseKeyValueServiceTests

`Jube.Test.Service.Query.CaseByCaseKeyValue.CaseByCaseKeyValueServiceTests` — 26 tests. Category: Service. Collection:
Database.

| Test                                                                            | Kind   | Verifies                                                                                   |
|---------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                      | Theory | Create with null or blank user name throws not authenticated.                              |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                       | Fact   | Create with user having no tenant throws not authenticated.                                |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                              | Fact   | Create with unknown user throws not authenticated.                                         |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                             | Fact   | Get async throws forbidden when permission missing.                                        |
| `ForbiddenUserCannotSeeExistingMatchingCaseAsync`                               | Fact   | Forbidden user cannot see existing matching case.                                          |
| `GetAsyncMapsEveryFieldOfTheSeededCaseAsync`                                    | Fact   | Get async maps every field of the seeded case.                                             |
| `GetAsyncMapsNullableColumnsToLegacyDefaultsAsync`                              | Fact   | Get async maps nullable columns to legacy defaults.                                        |
| `GetAsyncReturnsMultipleMatchesNewestIdFirstAsync`                              | Fact   | Get async returns multiple matches newest id first.                                        |
| `GetAsyncReturnsEmptyListWhenNothingMatchesAsync`                               | Fact   | Get async returns empty list when nothing matches.                                         |
| `GetAsyncRequiresBothKeyAndValueToMatchAsync`                                   | Fact   | Get async requires both key and value to match.                                            |
| `TenantBCaseIsInvisibleToTenantAAndViceVersaAsync`                              | Fact   | Tenant b case is invisible to tenant a and vice versa.                                     |
| `TenantBCaseIsInvisibleToTenantAEvenWhenTenantARoleIsGrantedOnTheWorkflowAsync` | Fact   | Tenant b case is invisible to tenant a even when tenant a role is granted on the workflow. |
| `CaseIsHiddenWhenCallersRoleHasNoWorkflowRoleAsync`                             | Fact   | Case is hidden when callers role has no workflow role.                                     |
| `CaseIsHiddenWhenCallersRoleHasNoStatusRoleAsync`                               | Fact   | Case is hidden when callers role has no status role.                                       |
| `CaseIsVisibleToEachRoleGrantedOnBothWorkflowAndStatusAsync`                    | Fact   | Case is visible to each role granted on both workflow and status.                          |
| `CaseIsHiddenWhenWorkflowIsSoftDeletedAsync`                                    | Fact   | Case is hidden when workflow is soft deleted.                                              |
| `CaseIsHiddenWhenStatusIsSoftDeletedAsync`                                      | Fact   | Case is hidden when status is soft deleted.                                                |
| `CaseIsHiddenWhenWorkflowRoleIsSoftDeletedAsync`                                | Fact   | Case is hidden when workflow role is soft deleted.                                         |
| `CaseIsHiddenWhenStatusRoleIsSoftDeletedAsync`                                  | Fact   | Case is hidden when status role is soft deleted.                                           |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                 | Fact   | Pre cancelled token throws operation canceled.                                             |
| `PermissionDeniedLogsWarnNotErrorAsync`                                         | Fact   | Permission denied logs warn not error.                                                     |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`                  | Fact   | Failure logs error with exception attached and still propagates.                           |
| `AuditLogGetsExactlyOneLineAsync`                                               | Fact   | Audit log gets exactly one line.                                                           |
| `ReadsAndFailuresPublishNothingAsync`                                           | Fact   | Reads and failures publish nothing.                                                        |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`                           | Fact   | Catalogue registers unique pascal case no underscore names.                                |
| `PermissionDeniedMessageResolvesForFrenchCultureAsync`                          | Fact   | Permission denied message resolves for french culture.                                     |

## Case by id

### CaseByIdMapperTests

`Jube.Test.Service.Query.CaseById.CaseByIdMapperTests` — 2 tests. Category: Unit.

| Test                                                  | Kind | Verifies                                                       |
|-------------------------------------------------------|------|----------------------------------------------------------------|
| `AStoredXssPayloadInFormattedPayloadIsSanitisedOnMap` | Fact | A stored xss payload in formatted payload is sanitised on map. |
| `FormattedPayloadNameIsNotAltered`                    | Fact | Formatted payload name is not altered.                         |

### CaseByIdServiceTests

`Jube.Test.Service.Query.CaseById.CaseByIdServiceTests` — 24 tests. Category: Service. Collection: Database.

| Test                                                                                                       | Kind   | Verifies                                                                                                                   |
|------------------------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                                                 | Theory | Create with null or blank user name throws not authenticated.                                                              |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                                                  | Fact   | Create with user having no tenant throws not authenticated.                                                                |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                                         | Fact   | Create with unknown user throws not authenticated.                                                                         |
| `GetThrowsForbiddenWhenPermissionMissingAndWritesNoEventAsync`                                             | Fact   | Get throws forbidden when permission missing and writes no event.                                                          |
| `GetReturnsFullyMappedCaseAsync`                                                                           | Fact   | Get returns fully mapped case.                                                                                             |
| `AnActivationRuleFieldFlaggedAsAnArchiveKeyReadsAsTrueWhereTheRuleActivatedAndIsOmittedWhereItDidNotAsync` | Fact   | An activation rule field flagged as an Archive Key reads as true where the rule activated and is omitted where it did not. |
| `GetListsOnlyActivationsMarkedVisibleByABooleanOrTheOlderIntegerFlagAsync`                                 | Fact   | Get lists only activations marked visible by a boolean or the older integer flag.                                          |
| `GetRecordsExactlyOneCaseViewedEventAsync`                                                                 | Fact   | Get records exactly one case viewed event.                                                                                 |
| `GetWithNoXPathsReturnsEmptyFormattedPayloadAsync`                                                         | Fact   | Get with no x paths returns empty formatted payload.                                                                       |
| `GetUnknownCaseThrowsNotFoundWritesNoEventAndLogsWarnNotErrorAsync`                                        | Fact   | Get unknown case throws not found writes no event and logs warn not error.                                                 |
| `TenantBCannotSeeTenantACaseAndViceVersaAsync`                                                             | Fact   | Tenant b cannot see tenant a case and vice versa.                                                                          |
| `CaseWhoseWorkflowIsNotGrantedToCallersRoleIsNotFoundAsync`                                                | Fact   | Case whose workflow is not granted to callers role is not found.                                                           |
| `CaseWhoseStatusIsNotGrantedToCallersRoleIsNotFoundAsync`                                                  | Fact   | Case whose status is not granted to callers role is not found.                                                             |
| `CaseInDeletedWorkflowIsNotFoundAsync`                                                                     | Fact   | Case in deleted workflow is not found.                                                                                     |
| `XPathNotGrantedToCallersRoleIsOmittedFromFormattedPayloadAsync`                                           | Fact   | X path not granted to callers role is omitted from formatted payload.                                                      |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                                            | Fact   | Pre cancelled token throws operation canceled.                                                                             |
| `PermissionDeniedLogsWarnNotErrorAsync`                                                                    | Fact   | Permission denied logs warn not error.                                                                                     |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`                                             | Fact   | Failure logs error with exception attached and still propagates.                                                           |
| `AuditLogGetsExactlyOneLineAsync`                                                                          | Fact   | Audit log gets exactly one line.                                                                                           |
| `ReadsAndFailuresPublishNothingAsync`                                                                      | Fact   | Reads and failures publish nothing.                                                                                        |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`                                                      | Fact   | Catalogue registers unique pascal case no underscore names.                                                                |
| `PermissionDeniedMessageResolvesForFrenchCultureAsync`                                                     | Fact   | Permission denied message resolves for french culture.                                                                     |
| `RefreshAndImmediateRepeatRecordNothingMoreAsync`                                                          | Fact   | An immediate repeat and a refresh after a first view record no further event.                                              |
| `RefreshCannotHideAFirstLookAsync`                                                                         | Fact   | A first look requested as a refresh is still recorded as a view.                                                           |

## Case by session case search compile

### CaseChecklistReconcilePlanTests

`Jube.Test.Service.Query.CaseChecklist.CaseChecklistReconcilePlanTests` — 20 tests. Category: Unit.

| Test                                                                   | Kind   | Verifies                                                                          |
|------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `ANewItemThatIsShownIsInsertedWithItsClockAndDueDate`                  | Fact   | A new item that is shown is inserted with its clock and due date.                 |
| `ANewItemWithoutAnSlaHasNoDueDate`                                     | Fact   | A new item without an sla has no due date.                                        |
| `ANewItemThatIsNotShownCreatesNothing`                                 | Theory | A new item that is not shown creates nothing.                                     |
| `AShownItemWhoseConditionFailsIsHidden`                                | Fact   | A shown item whose condition fails is hidden.                                     |
| `AShownItemWhoseConditionPassesOrFailsToEvaluateIsLeftAlone`           | Theory | A shown item whose condition passes or fails to evaluate is left alone.           |
| `AHiddenItemWhoseConditionPassesIsShownAgainWithoutRestartingTheClock` | Fact   | A hidden item whose condition passes is shown again without restarting the clock. |
| `AHiddenItemStaysHiddenUnlessItsConditionPasses`                       | Theory | A hidden item stays hidden unless its condition passes.                           |
| `ADoneItemIsNeverChanged`                                              | Theory | A done item is never changed.                                                     |
| `ADoneItemWhoseDefinitionHasGoneIsNeverChanged`                        | Fact   | A done item whose definition has gone is never changed.                           |
| `AShownItemWhoseDefinitionIsNoLongerInForceIsHidden`                   | Fact   | A shown item whose definition is no longer in force is hidden.                    |
| `ARowOfAnotherStatusIsIgnored`                                         | Fact   | A row of another status is ignored.                                               |
| `AnAlreadyHiddenOrphanIsLeftAlone`                                     | Fact   | An already hidden orphan is left alone.                                           |
| `ASteadyStateProducesNoOperationsAtAll`                                | Fact   | A steady state produces no operations at all.                                     |
| `ADefinitionListedTwiceIsPlannedOnce`                                  | Fact   | A definition listed twice is planned once.                                        |
| `AnOpenItemWithoutAnSlaHasNoSlaState`                                  | Fact   | An open item without an sla has no sla state.                                     |
| `AnOpenItemBeforeItsDueDateIsOnTrackWithTheMinutesLeft`                | Fact   | An open item before its due date is on track with the minutes left.               |
| `AnOpenItemPastItsDueDateIsBreachedWithNegativeMinutes`                | Fact   | An open item past its due date is breached with negative minutes.                 |
| `ADoneItemIsCompletedOnTimeOrLateAgainstItsDueDate`                    | Fact   | A done item is completed on time or late against its due date.                    |
| `TheRollUpCountsOnlyTheCurrentStatusAndIgnoresHiddenItems`             | Fact   | The roll up counts only the current status and ignores hidden items.              |
| `ACaseWithNothingOpenIsComplete`                                       | Fact   | A case with nothing open is complete.                                             |

### CaseChecklistReconcilerTests

`Jube.Test.Service.Query.CaseChecklist.CaseChecklistReconcilerTests` — 13 tests. Category: Service. Collection:
Database.

| Test                                                                               | Kind | Verifies                                                                                      |
|------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `OnlyTheItemsWhoseConditionsPassAreShownAndEachIsAuditedOnceOnTheTimelineAsync`    | Fact | Only the items whose conditions pass are shown and each is audited once on the timeline.      |
| `AnotherReconcileWithNothingChangedWritesNothingAsync`                             | Fact | Another reconcile with nothing changed writes nothing.                                        |
| `AHighValueCaseAlsoShowsTheCustomerContactItemAsync`                               | Fact | A high value case also shows the customer contact item.                                       |
| `TheRelatedCasesItemFollowsASecondCaseOnTheKeyAndKeepsItsClockWhenShownAgainAsync` | Fact | The related cases item follows a second case on the key and keeps its clock when shown again. |
| `ATickedItemStaysVisibleAndTickedWhenItsConditionStopsPassingAsync`                | Fact | A ticked item stays visible and ticked when its condition stops passing.                      |
| `AClosedCaseIsLeftAloneAsync`                                                      | Fact | A closed case is left alone.                                                                  |
| `AStatusWithNoChecklistsShowsNothingAsync`                                         | Fact | A status with no checklists shows nothing.                                                    |
| `AFailingShowConditionKeepsTheStateAndCreatesNothingAsync`                         | Fact | A failing show condition keeps the state and creates nothing.                                 |
| `TwoReconcilesAtOnceDoNotDuplicateItemsAsync`                                      | Fact | Two reconciles at once do not duplicate items.                                                |
| `TheServiceReturnsTheChecklistWithSlaPositionAsTimePassesAsync`                    | Fact | The service returns the checklist with sla position as time passes.                           |
| `AnotherTenantCannotReadTheChecklistOfACaseAsync`                                  | Fact | Another tenant cannot read the checklist of a case.                                           |
| `AnUnknownCaseIsNotFoundAsync`                                                     | Fact | An unknown case is not found.                                                                 |
| `AnAnonymousCallerIsNotAuthenticatedAsync`                                         | Fact | An anonymous caller is not authenticated.                                                     |

### CaseChecklistCheckTests

`Jube.Test.Service.Query.CaseChecklist.CaseChecklistCheckTests` — 12 tests. Category: Service. Collection: Database.

| Test                                                                               | Kind | Verifies                                                                                  |
|------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `CheckingAnItemWithNoValidationTicksItAndWritesOneAuditAndOneTimelineEventAsync`   | Fact | Checking an item with no validation ticks it and writes one audit and one timeline event. |
| `AFailingValidationReturnsItsMessageAuditsTheRefusalAndLeavesNoTimelineEventAsync` | Fact | A failing validation returns its message audits the refusal and leaves no timeline event. |
| `APassingValidationTicksTheItemOnceAsync`                                          | Fact | A passing validation ticks the item once.                                                 |
| `AValidationConditionThatErrorsCountsAsARefusalNotAnErrorAsync`                    | Fact | A validation condition that errors counts as a refusal not an error.                      |
| `OnlyTheHolderOfTheCaseCanCheckOrUncheckAsync`                                     | Fact | Only the holder of the case can check or uncheck.                                         |
| `UncheckingPutsTheItemBackToShownWithItsClockUnchangedAndAuditsItAsync`            | Fact | Unchecking puts the item back to shown with its clock unchanged and audits it.            |
| `CheckingATickedItemOrUncheckingAnUntickedOneIsAConflictAndWritesNothingAsync`     | Fact | Checking a ticked item or unchecking an unticked one is a conflict and writes nothing.    |
| `UncheckingAnItemWhoseShowConditionNoLongerPassesHidesItAsync`                     | Fact | Unchecking an item whose show condition no longer passes hides it.                        |
| `AClosedCaseCannotBeCheckedAsync`                                                  | Fact | A closed case cannot be checked.                                                          |
| `AnItemOfAnotherCaseIsNotFoundAsync`                                               | Fact | An item of another case is not found.                                                     |
| `AnotherTenantCanNeitherCheckNorUncheckNorOverrideAsync`                           | Fact | Another tenant can neither check nor uncheck nor override.                                |
| `AnAnonymousCallerCannotCheckAsync`                                                | Fact | An anonymous caller cannot check.                                                         |

### CaseChecklistEnableFlagTests

`Jube.Test.Service.Query.CaseChecklist.CaseChecklistEnableFlagTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                                  | Kind | Verifies                                                                                        |
|---------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------|
| `ASwitchedOffShowConditionShowsTheItemWithoutRunningItsSqlAsync`                      | Fact | A switched off show condition shows the item without running its sql.                           |
| `ASwitchedOnShowConditionRunsItsSqlAndKeepsAFailingItemOffAsync`                      | Fact | A switched on show condition runs its sql and keeps a failing item off.                         |
| `SwitchingTheShowConditionOffReShowsAHiddenItemAndSwitchingItOnEvaluatesItAgainAsync` | Fact | Switching the show condition off re-shows a hidden item and switching it on evaluates it again. |
| `ASwitchedOffValidationLetsTheItemBeTickedWithoutRunningItsSqlAsync`                  | Fact | A switched off validation lets the item be ticked without running its sql.                      |
| `ASwitchedOnValidationRunsItsSqlAndRefusesTheTickWithTheMessageAsync`                 | Fact | A switched on validation runs its sql and refuses the tick with the message.                    |

### CaseChecklistHistoryTests

`Jube.Test.Service.Query.CaseChecklist.CaseChecklistHistoryTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                      | Kind | Verifies                                                                         |
|---------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `TheHistoryListsTheAuditNewestFirstWithItemNamesAndActorsAsync`           | Fact | The history lists the audit newest first with item names and actors.             |
| `TheHistoryIncludesGateEntriesThatAreNotAboutOneItemAsync`                | Fact | The history includes gate entries that are not about one item.                   |
| `TheSnapshotCarriesTheOpenOverrideUntilTheStatusChangesAsync`             | Fact | The snapshot carries the open override until the status changes.                 |
| `TheHistoryIsCappedAtTwoHundredEntriesAsync`                              | Fact | The history is capped at two hundred entries.                                    |
| `AnotherTenantAnUnknownCaseAndAnAnonymousCallerCannotReadTheHistoryAsync` | Fact | Another tenant, an unknown case and an anonymous caller cannot read the history. |

### CaseChecklistGateTests

`Jube.Test.Service.Query.CaseChecklist.CaseChecklistGateTests` — 15 tests. Category: Service. Collection: Database.

| Test                                                                                       | Kind | Verifies                                                                                              |
|--------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `AStatusMoveWithShownItemsOpenIsRefusedAndTheRefusalIsAuditedOutsideTheRefusedUpdateAsync` | Fact | A status move with shown items open is refused and the refusal is audited outside the refused update. |
| `ClosingWithShownItemsOpenIsRefusedAsync`                                                  | Fact | Closing with shown items open is refused.                                                             |
| `TheMoveIsAllowedOnceEveryShownItemIsTickedAndHiddenOnesDoNotCountAsync`                   | Fact | The move is allowed once every shown item is ticked and hidden ones do not count.                     |
| `AStatusWithNoChecklistsIsNotGatedAsync`                                                   | Fact | A status with no checklists is not gated.                                                             |
| `EditsThatDoNotMoveOrCloseTheCaseAreNotGatedAsync`                                         | Fact | Edits that do not move or close the case are not gated.                                               |
| `ReopeningAClosedCaseIsNotGatedEvenWithOpenRowsAsync`                                      | Fact | Reopening a closed case is not gated even with open rows.                                             |
| `TheHolderOfTheCaseCannotOverrideItsGateEvenWithThePermissionAsync`                        | Fact | The holder of the case cannot override its gate even with the permission.                             |
| `AnOverrideNeedsAReasonOfSensibleLengthAndSomethingOpenAsync`                              | Fact | An override needs a reason of sensible length and something open.                                     |
| `AGrantIsConsumedByTheHoldersMoveAndTheNextMoveIsGatedAgainAsync`                          | Fact | A grant is consumed by the holders move and the next move is gated again.                             |
| `AGrantIsDeadOnceTheCaseHasEnteredAnotherStatusEvenIfItComesBackAsync`                     | Fact | A grant is dead once the case has entered another status even if it comes back.                       |
| `TheUserWhoGrantedAnOverrideCannotBeTheOneWhoUsesItAsync`                                  | Fact | The user who granted an override cannot be the one who uses it.                                       |
| `AutomationMovesTheCaseWithItemsOpenAndRecordsTheBypassAsync`                              | Fact | Automation moves the case with items open and records the bypass.                                     |
| `AutomationMovingACaseWithNothingOpenRecordsNoBypassAsync`                                 | Fact | Automation moving a case with nothing open records no bypass.                                         |
| `AFailureRecordingTheBypassNeverStopsTheAutomatedMoveAsync`                                | Fact | A failure recording the bypass never stops the automated move.                                        |
| `AutomationThatLostTheRaceMovesNothingAndRecordsNoBypassAsync`                             | Fact | Automation that lost the race moves nothing and records no bypass.                                    |

### CaseChecklistOverridePermissionTests

`Jube.Test.Service.Query.CaseChecklist.CaseChecklistOverridePermissionTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                                            | Kind | Verifies                                                                              |
|---------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `AUserWithoutPermissionSeventyOneCannotOverrideTheGateAsync`                    | Fact | A user without permission seventy one cannot override the gate.                       |
| `ASupervisorWithPermissionSeventyOneRecordsTheOverrideAgainstTheirOwnNameAsync` | Fact | A supervisor with permission seventy one records the override against their own name. |

### CaseChecklistStaleFlagTests

`Jube.Test.Service.Query.CaseChecklist.CaseChecklistStaleFlagTests` — 8 tests. Category: Service. Collection: Database.

| Test                                                                   | Kind | Verifies                                                                   |
|------------------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `ADecideEventMarksTheCaseStaleAsync`                                   | Fact | A decide event marks the case stale.                                       |
| `EveryChecklistEventTypeLeavesTheCaseNotStaleAsync`                    | Fact | Every checklist event type leaves the case not stale.                      |
| `TheNeighbouringEventTypesStillMarkTheCaseStaleAsync`                  | Fact | The neighbouring event types still mark the case stale.                    |
| `ABulkInsertAcrossTwoCasesMarksBothAndNoOtherCaseAsync`                | Fact | A bulk insert across two cases marks both and no other case.               |
| `ABatchOfOnlyChecklistEventsMarksNothingEvenAcrossCasesAsync`          | Fact | A batch of only checklist events marks nothing even across cases.          |
| `AnEventWithNoCaseIsStoredAndMarksNothingAsync`                        | Fact | An event with no case is stored and marks nothing.                         |
| `ReconcilingWritesItsOwnTimelineEventsWithoutLeavingTheCaseStaleAsync` | Fact | Reconciling writes its own timeline events without leaving the case stale. |
| `ADecideActionThroughTheCaseServiceMarksTheCaseStaleAsync`             | Fact | A decide action through the case service marks the case stale.             |

### CaseChecklistReconcileTriggerTests

`Jube.Test.Service.Query.CaseChecklist.CaseChecklistReconcileTriggerTests` — 15 tests. Category: Service. Collection:
Database.

| Test                                                                  | Kind | Verifies                                                                     |
|-----------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `ACaseThatHasNeverBeenReconciledIsReconciledOnTheFirstReadAsync`      | Fact | A case that has never been reconciled is reconciled on the first read.       |
| `AFreshCaseThatIsNotStaleRunsNoShowConditionAndWritesNothingAsync`    | Fact | A fresh case that is not stale runs no show condition and writes nothing.    |
| `AStaleCaseIsReconciledEvenWhenItWasReconciledAMomentAgoAsync`        | Fact | A stale case is reconciled even when it was reconciled a moment ago.         |
| `ACaseNotStaleIsReconciledOnceItIsOlderThanTheMaximumAgeAsync`        | Fact | A case not stale is reconciled once it is older than the maximum age.        |
| `AMaximumAgeOfZeroReconcilesOnEveryReadAsync`                         | Fact | A maximum age of zero reconciles on every read.                              |
| `AnEventArrivingWhileTheShowConditionsRunLeavesTheCaseStaleAsync`     | Fact | An event arriving while the show conditions run leaves the case stale.       |
| `ReadingAFreshCaseThroughTheServiceLeavesItsReconciledDateAloneAsync` | Fact | Reading a fresh case through the service leaves its reconciled date alone.   |
| `ReadingAStaleCaseThroughTheServiceReconcilesItAsync`                 | Fact | Reading a stale case through the service reconciles it.                      |
| `TheMaximumAgeSettingOfZeroMakesTheServiceReconcileOnEveryReadAsync`  | Fact | The maximum age setting of zero makes the service reconcile on every read.   |
| `TheMaximumAgeDefaultsToSixtySecondsAndIgnoresAnUnreadableSetting`    | Fact | The maximum age defaults to sixty seconds and ignores an unreadable setting. |
| `ClaimingACaseShowsItsItemsWithoutAnyoneReadingTheChecklistAsync`     | Fact | Claiming a case shows its items without anyone reading the checklist.        |
| `MovingTheStatusReconcilesAgainstTheNewStatusAsync`                   | Fact | Moving the status reconciles against the new status.                         |
| `AFailingReconcileAfterTheSaveDoesNotFailOrUndoTheUpdateAsync`        | Fact | A failing reconcile after the save does not fail or undo the update.         |
| `AnUpdateThatNeitherClaimsNorMovesTheCaseDoesNotReconcileAsync`       | Fact | An update that neither claims nor moves the case does not reconcile.         |
| `ChangeEventsArePublishedForReadsTicksUnticksAndTheClaimHookAsync`    | Fact | Change events are published for reads ticks unticks and the claim hook.      |

### CaseChecklistSlaBreachTests

`Jube.Test.Service.Query.CaseChecklist.CaseChecklistSlaBreachTests` — 14 tests. Category: Service. Collection: Database.

| Test                                                                          | Kind | Verifies                                                                                |
|-------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `AnOpenItemPastItsDueTimeIsRecordedOnceWithAnAuditRowAndATimelineEventAsync`  | Fact | An open item past its due time is recorded once with an audit row and a timeline event. |
| `ReadingAgainAfterTheBreachWritesNothingMoreAsync`                            | Fact | Reading again after the breach writes nothing more.                                     |
| `NothingIsRecordedBeforeTheDueTimeAsync`                                      | Fact | Nothing is recorded before the due time.                                                |
| `AnItemWithNoSlaIsNeverRecordedHoweverLongItStaysOpenAsync`                   | Fact | An item with no sla is never recorded however long it stays open.                       |
| `ADoneItemIsNeverRecordedAsBreachedLaterAsync`                                | Fact | A done item is never recorded as breached later.                                        |
| `ACaseClosedUnderneathNeverHasABreachRecordedAsync`                           | Fact | A case closed underneath never has a breach recorded.                                   |
| `AHiddenItemIsNeverRecordedAsBreachedAsync`                                   | Fact | A hidden item is never recorded as breached.                                            |
| `TickingAnItemAfterItFellDueRecordsTheBreachOnceAndTheItemCompletesLateAsync` | Fact | Ticking an item after it fell due records the breach once and the item completes late.  |
| `ACompletedLateItemWithNoBreachYetIsRecordedOnceByTheCompletionPathAsync`     | Fact | A completed late item with no breach yet is recorded once by the completion path.       |
| `ACompletionBeforeTheDueTimeIsNotABreachAsync`                                | Fact | A completion before the due time is not a breach.                                       |
| `ConcurrentCallersRecordTheBreachExactlyOnceAsync`                            | Fact | Concurrent callers record the breach exactly once.                                      |
| `ASweepPassRespectsTheBatchSizeAndEveryBreachIsRecordedOnceAcrossPassesAsync` | Fact | A sweep pass respects the batch size and every breach is recorded once across passes.   |
| `TheSweepIsEnabledByDefaultAndSwitchedOffByItsKey`                            | Fact | The sweep is enabled by default and switched off by its key.                            |
| `AFailingOrMissingSweepNeverThrowsIntoTheEngineAsync`                         | Fact | A failing or missing sweep never throws into the engine.                                |

### CaseBySessionCaseSearchCompileServiceTests

`Jube.Test.Service.Query.CaseBySessionCaseSearchCompile.CaseBySessionCaseSearchCompileServiceTests` — 21 tests.
Category: Service. Collection: Database.

| Test                                                                                | Kind   | Verifies                                                                                      |
|-------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                          | Theory | Create with null or blank user name throws not authenticated.                                 |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                           | Fact   | Create with user having no tenant throws not authenticated.                                   |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                  | Fact   | Create with unknown user throws not authenticated.                                            |
| `GetWithoutPermissionThrowsForbiddenAndChangesNothingAsync`                         | Fact   | Get without permission throws forbidden and changes nothing.                                  |
| `GetReturnsTheCaseWithEveryFieldMappedAsync`                                        | Fact   | Get returns the case with every field mapped.                                                 |
| `GetRecordsACaseEventLocksTheRetrievedCaseAndRecordsAnExecutionAsync`               | Fact   | Get records a case event locks the retrieved case and records an execution.                   |
| `GetReturnsACaseAlreadyLockedToTheCallerAsync`                                      | Fact   | Get returns a case already locked to the caller.                                              |
| `GetRecordsTheResponseTimeAsTotalMillisecondsAsync`                                 | Fact   | Get records the response time as total milliseconds.                                          |
| `GetThrowsNotFoundWhenTheCaseIsLockedToAnotherUserAndStillRecordsTheExecutionAsync` | Fact   | Get throws not found when the case is locked to another user and still records the execution. |
| `GetThrowsNotFoundWhenNoCaseMatchesAsync`                                           | Fact   | Get throws not found when no case matches.                                                    |
| `GetWithUnknownGuidFailsAsTheLegacyNullReferenceOutcomeAndLogsErrorAsync`           | Fact   | Get with unknown guid fails as the legacy null reference outcome and logs error.              |
| `SameTenantUserCannotConsumeAnotherUsersCompiledSearchAsync`                        | Fact   | Same tenant user cannot consume another users compiled search.                                |
| `RepositoryGetByGuidIsScopedToTheOwningUserAsync`                                   | Fact   | Repository get by guid is scoped to the owning user.                                          |
| `TenantBUserCannotRetrieveOrLockATenantACaseThroughATenantACompiledSearchAsync`     | Fact   | Tenant b user cannot retrieve or lock a tenant a case through a tenant a compiled search.     |
| `TenantAUserCannotRetrieveOrLockATenantBCaseThroughATenantBCompiledSearchAsync`     | Fact   | Tenant a user cannot retrieve or lock a tenant b case through a tenant b compiled search.     |
| `EachTenantRetrievesOnlyItsOwnCaseAsync`                                            | Fact   | Each tenant retrieves only its own case.                                                      |
| `UserWithoutTheWorkflowRoleCannotRetrieveTheCaseAsync`                              | Fact   | User without the workflow role cannot retrieve the case.                                      |
| `PreCancelledTokenThrowsOperationCanceledAndChangesNothingAsync`                    | Fact   | Pre cancelled token throws operation canceled and changes nothing.                            |
| `SuccessEmitsOneAuditLineOneSpanAndNoChangeEventAsync`                              | Fact   | Success emits one audit line one span and no change event.                                    |
| `ForbiddenAndNotFoundPublishNothingAndAuditTheirOutcomeAsync`                       | Fact   | Forbidden and not found publish nothing and audit their outcome.                              |
| `ToolIsDeclaredOnTheServiceMethodAndPublishedByTheCatalogue`                        | Fact   | Tool is declared on the service method and published by the catalogue.                        |

## Case event by case key value

### CaseEventByCaseKeyValueServiceTests

`Jube.Test.Service.Query.CaseEventByCaseKeyValue.CaseEventByCaseKeyValueServiceTests` — 22 tests. Category: Service.
Collection: Database.

| Test                                                                              | Kind   | Verifies                                                                                     |
|-----------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                        | Theory | Create with null or blank user name throws not authenticated.                                |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                         | Fact   | Create with user having no tenant throws not authenticated.                                  |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                | Fact   | Create with unknown user throws not authenticated.                                           |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                               | Fact   | Get async throws forbidden when permission missing.                                          |
| `GetAsyncReturnsSeededEventsNewestFirstWithExactMappingAsync`                     | Fact   | Get async returns seeded events newest first with exact mapping.                             |
| `EventTypeIdIsMappedToDisplayNameAsync`                                           | Theory | Event type id is mapped to display name.                                                     |
| `GetAsyncReturnsEmptyListForUnknownKeyValueAsync`                                 | Fact   | Get async returns empty list for unknown key value.                                          |
| `GetAsyncDoesNotReturnEventsOfAnotherCaseKeyValueAsync`                           | Fact   | Get async does not return events of another case key value.                                  |
| `TenantBCaseIsInvisibleToTenantAUserEvenWhenTenantARoleIsGrantedItsWorkflowAsync` | Fact   | Tenant b case is invisible to tenant a user even when tenant a role is granted its workflow. |
| `SameKeyValueInTwoTenantsReturnsOnlyEachUsersOwnTenantEventsAsync`                | Fact   | Same key value in two tenants returns only each users own tenant events.                     |
| `CaseIsInvisibleWhenUsersRoleIsNotGrantedTheWorkflowAsync`                        | Fact   | Case is invisible when users role is not granted the workflow.                               |
| `CaseIsInvisibleWhenUsersRoleIsNotGrantedTheStatusAsync`                          | Fact   | Case is invisible when users role is not granted the status.                                 |
| `CaseIsInvisibleWhenWorkflowIsSoftDeletedAsync`                                   | Fact   | Case is invisible when workflow is soft deleted.                                             |
| `CaseIsInvisibleWhenStatusIsSoftDeletedAsync`                                     | Fact   | Case is invisible when status is soft deleted.                                               |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                   | Fact   | Pre cancelled token throws operation canceled.                                               |
| `PermissionDeniedLogsWarnNotErrorAsync`                                           | Fact   | Permission denied logs warn not error.                                                       |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`                    | Fact   | Failure logs error with exception attached and still propagates.                             |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                                         | Fact   | Each call emits one span with outcome tag.                                                   |
| `AuditLogGetsExactlyOneLineAsync`                                                 | Fact   | Audit log gets exactly one line.                                                             |
| `ReadsAndFailuresPublishNothingAsync`                                             | Fact   | Reads and failures publish nothing.                                                          |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`                             | Fact   | Catalogue registers unique pascal case no underscore names.                                  |
| `PermissionDeniedMessageResolvesForFrenchCultureAsync`                            | Fact   | Permission denied message resolves for french culture.                                       |

## Case journal

### CaseKeyJournalAnalyticsServiceTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalAnalyticsServiceTests` — 14 tests.
Category: Service. Collection: Database.

| Test                                                                        | Kind | Verifies                                                                           |
|-----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `AnUnusualTransactionStandsOutAgainstTheKeysOwnNormalAndNamesTheFieldAsync` | Fact | An unusual transaction stands out against the keys own normal and names the field. |
| `AKeyIsComparedWithItsPeersFieldByFieldAsync`                               | Fact | A key is compared with its peers field by field.                                   |
| `ThePeersAreTheKeysSegmentWhenItHasOneAndAllKeysWhenItDoesNotAsync`         | Fact | The peers are the keys segment when it has one and all keys when it does not.      |
| `TheMostUnusualPeerComparisonComesFirstAsync`                               | Fact | The most unusual peer comparison comes first.                                      |
| `PeersWithNothingToCompareSayWhyAsync`                                      | Fact | Peers with nothing to compare say why.                                             |
| `ThePeerRepositoryUpdatesInPlaceAndKeepsSegmentsApartAsync`                 | Fact | The peer repository updates in place and keeps segments apart.                     |
| `OnlyTheRequestedSectionsAreComputedAsync`                                  | Fact | Only the requested sections are computed.                                          |
| `FeaturesAndModelScoresAreAnalysedAsMeasuresAlongsideThePayloadAsync`       | Fact | Features and model scores are analysed as measures alongside the payload.          |
| `ACounterpartyRoleBuildsAProfileAndAFirstSeenValueIsNovelAsync`             | Fact | A counterparty role builds a profile and a first seen value is novel.              |
| `APayloadFieldTheCallersRolesCannotSeeIsNeverAnalysedAsync`                 | Fact | A payload field the callers roles cannot see is never analysed.                    |
| `TheFieldsListNarrowsTheMeasuresAndTheLimitTruncatesAsync`                  | Fact | The fields list narrows the measures and the limit truncates.                      |
| `ABadSectionIsRefusedAsync`                                                 | Fact | A bad section is refused.                                                          |
| `ThePermissionTheWorkflowAndTheKeyAreCheckedAsync`                          | Fact | The permission the workflow and the key are checked.                               |
| `AKeyWithNoTransactionsGivesAnEmptyButWellFormedReportAsync`                | Fact | A key with no transactions gives an empty but well formed report.                  |

### JournalLanePayloadScanTests

`Jube.Test.Service.Query.CaseKeyJournal.JournalLanePayloadScanTests` — 8 tests. Category: Unit.

| Test                                                                    | Kind   | Verifies                                                                                   |
|-------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `ACaseKeyThatIsAFieldButNotAnArchiveKeyFallsBackToTheJsonScanOfItsPath` | Fact   | A case key that is a field but not an archive key falls back to the json scan of its path. |
| `ACaseKeyTheModelDoesNotKnowIsScannedInThePayloadByNameAsVersionOneDid` | Fact   | A case key the model does not know is scanned in the payload by name as version one did.   |
| `ANestedFieldThatIsNotAnArchiveKeyIsScannedInThePayloadByTheKey`        | Fact   | A nested field that is not an archive key is scanned in the payload by the key.            |
| `ARangeLaneOnAFieldThatIsNotAnArchiveKeyIsNotScanned`                   | Fact   | A range lane on a field that is not an archive key is not scanned.                         |
| `AnArchiveKeyCaseKeyTakesTheIndexedLane`                                | Fact   | An archive key case key takes the indexed lane.                                            |
| `AnArchiveKeyThatCannotBeReadStillFailsRatherThanScanning`              | Theory | An archive key that cannot be read still fails rather than scanning.                       |
| `TheScanStatementReadsTheStoredJsonByPathWithEveryValueBound`           | Fact   | The scan statement reads the stored json by path with every value bound.                   |
| `TheScanUsesVersionOnePageSize`                                         | Theory | The scan uses version one page size.                                                       |

### CaseKeyJournalChartRendererTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalChartRendererTests` — 3 tests.
Category: Unit.

| Test                                                         | Kind   | Verifies                                                                 |
|--------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `EveryChartDrawsAnSvgInBothThemes`                           | Theory | Every chart draws an svg in both themes.                                 |
| `WithNothingToDrawTheChartSaysSoRatherThanDrawingAnEmptyOne` | Theory | With nothing to draw the chart says so rather than drawing an empty one. |
| `EachChartKindMapsToTheSectionItNeeds`                       | Fact   | Each chart kind maps to the section it needs.                            |

### FirstResponderCatalogueLocalisationTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderCatalogueLocalisationTests` — 2 tests. Category: Unit.

| Test                                                                       | Kind   | Verifies                                                                                 |
|----------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `TheEnglishFileHoldsATitleAndAMeaningForEveryCatalogueCheckAndNothingElse` | Fact   | The english file holds a title and a meaning for every catalogue check and nothing else. |
| `EveryLanguageHasExactlyTheSameKeysAsEnglishAndIsTranslatedNotCopied`      | Theory | Every language has exactly the same keys as english and is translated not copied.        |

### FirstResponderIndexCoverageTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderIndexCoverageTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                        | Kind   | Verifies                                                          |
|-------------------------------------------------------------|--------|-------------------------------------------------------------------|
| `EverySampledTableOfTheHandWrittenSourcesIsListed`          | Fact   | Every sampled table of the hand written sources is listed.        |
| `EveryWindowedReadIsServedByAnIndexLedByItsTimeColumnAsync` | Theory | Every windowed read is served by an index led by its time column. |

### FirstResponderSourceEvaluatorTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderSourceEvaluatorTests` — 6 tests. Category: Unit.

| Test                                                                | Kind | Verifies                                                                 |
|---------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `EveryCheckObservedIsReturnedWhetherItMatchedOrNotAsync`            | Fact | Every check observed is returned whether it matched or not.              |
| `AnObservationForACheckTheSourceDoesNotDeclareIsSkippedAsync`       | Fact | An observation for a check the source does not declare is skipped.       |
| `ASourceThatThrowsYieldsItsFailedCheckMatchedWithoutTimingOutAsync` | Fact | A source that throws yields its failed check matched without timing out. |
| `ASourceThatOutrunsItsTimeoutFailsAsTimedOutAsync`                  | Fact | A source that outruns its timeout fails as timed out.                    |
| `CancellationByTheCallerIsNotTreatedAsAFailedSourceAsync`           | Fact | Cancellation by the caller is not treated as a failed source.            |
| `AnOverrideDecidesTheMatchAndAMutedCheckNeverMatchesAsync`          | Fact | An override decides the match and a muted check never matches.           |

### FirstResponderThresholdSetTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderThresholdSetTests` — 6 tests. Category: Unit.

| Test                                                               | Kind | Verifies                                                                                             |
|--------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `AnEmptySetResolvesEveryCheckToItsDefaultAndHasNoHash`             | Fact | An empty set resolves every check to its default and has no hash.                                    |
| `AnOverrideReplacesTheDefaultAndIsMarkedAsAnOverride`              | Fact | An override replaces the default and is marked as an override.                                       |
| `AMutedOverrideWithNoValueIsInactiveAndKeepsTheDefaultAsItsSource` | Fact | A muted override with no value is inactive, keeps the default and reports the default as its source. |
| `AFailedCheckCanBeMutedButItsFixedValueIsNeverReplaced`            | Fact | A failed check can be muted but its fixed value is never replaced.                                   |
| `AKeyTheCatalogueNoLongerKnowsIsIgnoredAndLeavesTheHashAlone`      | Fact | A key the catalogue no longer knows is ignored and leaves the hash alone.                            |
| `TheHashDependsOnTheOverridesNotOnTheirOrder`                      | Fact | The hash depends on the overrides not on their order.                                                |

### HealthGateTests

`Jube.Test.Service.Query.Health.HealthGateTests` — 10 tests. Category: Service. Collection: Database.

| Test                                                                             | Kind | Verifies                                                                                |
|----------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `EveryCheckIsReportedWithItsStatusAndOnlyABreachedAlertSetsBreachAsync`          | Fact | Every check is reported with its status and only a breached alert sets breach.          |
| `AFailedOrTimedOutSourceIsReportedAndNeverABreachAsync`                          | Fact | A failed or timed out source is reported and never a breach.                            |
| `TheOverallDeadlineReportsTheSourcesStillRunningAsTimedOutAndAnswersAnywayAsync` | Fact | The overall deadline reports the sources still running as timed out and answers anyway. |
| `NoMoreSourcesRunAtOnceThanThereAreSlotsAsync`                                   | Fact | No more sources run at once than there are slots.                                       |
| `IdenticalRequestsInFlightShareOneEvaluationAsync`                               | Fact | Identical requests in flight share one evaluation.                                      |
| `AFinishedEvaluationIsReusedWhileCachedAndNeverWhenTheCacheIsOffAsync`           | Fact | A finished evaluation is reused while cached and never when the cache is off.           |
| `ADifferentRequestThatCannotEnterInTimeIsRefusedAsync`                           | Fact | A different request that cannot enter in time is refused.                               |
| `OneWaiterGivingUpDoesNotCancelTheEvaluationForTheOthersAsync`                   | Fact | One waiter giving up does not cancel the evaluation for the others.                     |
| `AFamilyFilterReadsOnlyTheSourcesAndChecksOfThoseFamiliesAsync`                  | Fact | A family filter reads only the sources and checks of those families.                    |
| `AnOverrideOrASwitchedOffCheckDecidesTheStatusAndBreachAsync`                    | Fact | An override or a switched off check decides the status and breach.                      |

### HealthResourceLocalisationTests

`Jube.Test.Service.Query.Health.HealthResourceLocalisationTests` — 2 tests. Category: Unit.

| Test                                                                 | Kind   | Verifies                                                                        |
|----------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `TheEnglishFileHoldsExactlyTheKeysTheResourceClassNames`             | Fact   | The english file holds exactly the keys the resource class names.               |
| `EveryLanguageHasTheSameKeysAndPlaceholdersAsEnglishAndIsTranslated` | Theory | Every language has the same keys and placeholders as english and is translated. |

### HealthServiceTests

`Jube.Test.Service.Query.Health.HealthServiceTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                   | Kind | Verifies                                                                      |
|------------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `OnlyTheLandlordMayReadTheHealthThroughTheToolAsync`                   | Fact | Only the landlord may read the health through the tool.                       |
| `AnInvalidRequestIsRefusedBeforeAnythingIsReadAsync`                   | Fact | An invalid request is refused before anything is read.                        |
| `SubjectsAreWithheldWhenTheNodeDoesNotReportThemAndNothingIsKeptAsync` | Fact | Subjects are withheld when the node does not report them and nothing is kept. |
| `ABusyGateIsRefusedWithARetryAsync`                                    | Fact | A busy gate is refused with a retry.                                          |

### JournalActivationCardsTests

`Jube.Test.Service.Query.CaseKeyJournal.JournalActivationCardsTests` — 9 tests.
Category: Unit.

| Test                                                                         | Kind   | Verifies                                                                                 |
|------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `ARuleAndAModelAreAnchoredOnTheLatestRowTheyFiredOn`                         | Fact   | A rule and a model are anchored on the latest row they fired on.                         |
| `AModelThatNeverActivatedGetsNoCardAndAHiddenRuleNeverAppears`               | Fact   | A model that never activated gets no card and a hidden rule never appears.               |
| `ACalibratedProbabilityCarriesItsBandAndTheRateObservedInItsReliabilityBand` | Fact   | A calibrated probability carries its band and the rate observed in its reliability band. |
| `AScoreThatIsNotCalibratedIsNeverGivenABandOrCalledAProbability`             | Fact   | A score that is not calibrated is never given a band or called a probability.            |
| `TheBandWordFollowsTheCalibratedProbability`                                 | Theory | The band word follows the calibrated probability.                                        |
| `TheFourLargestDriversAreKeptAndANegativeOneIsNeverDroppedForAPositive`      | Fact   | The four largest drivers are kept and a negative one is never dropped for a positive.    |
| `AnInputTheCallersRolesCannotSeeIsNeverNamedAsADriver`                       | Fact   | An input the callers roles cannot see is never named as a driver.                        |
| `ARuleReadsItsInputsFromTheAnchorAndNeverNamesAHiddenPayloadField`           | Fact   | A rule reads its inputs from the anchor and never names a hidden payload field.          |
| `AForcedActivationIsMarkedForcedOnTheAnchor`                                 | Fact   | A forced activation is marked forced on the anchor.                                      |

### JournalTransactionReaderTests

`Jube.Test.Service.Query.CaseKeyJournal.JournalTransactionReaderTests` — 17 tests.
Category: Unit.

| Test                                                                   | Kind   | Verifies                                                                           |
|------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------|
| `EveryModelSourceIsReadAndTheValueComesFromItsDetailWhenThereIsOne`    | Fact   | Every model source is read and the value comes from its detail when there is one.  |
| `TheModelTheResultAndTheNarrativeAreCarriedAsArchived`                 | Fact   | The model the result and the narrative are carried as archived.                    |
| `CalibrationKeepsItsBandsInOrder`                                      | Fact   | Calibration keeps its bands in order.                                              |
| `ContributionsAreSignedByTheirDirectionAndExactnessIsKept`             | Fact   | Contributions are signed by their direction and exactness is kept.                 |
| `APayloadInputTheCallerCannotSeeIsHiddenAndNeverNamedOrCounted`        | Fact   | A payload input the caller cannot see is hidden and never named or counted.        |
| `AFeatureOrAbstractionInputIsNeverHiddenWhateverTheXPathsAre`          | Fact   | A feature or abstraction input is never hidden whatever the x paths are.           |
| `TheDecisionPathIsInOrderAndHidesTheNodesOnInputsTheCallerCannotSee`   | Fact   | The decision path is in order and hides the nodes on inputs the caller cannot see. |
| `VisibilityIsNotCaseSensitive`                                         | Fact   | Visibility is not case sensitive.                                                  |
| `TheNamesAnXPathMakesVisibleIncludeItsLastPathSegment`                 | Fact   | The names AX path makes visible include its last path segment.                     |
| `ValuesCarryTheirGroupAndAnHttpAdaptationIsReadByItsValue`             | Fact   | Values carry their group and an http adaptation is read by its value.              |
| `GraphAndSvirfdRecordsAreFlattenedIntoDottedValuesUnderTheirOwnGroups` | Fact   | Graph and svirfd records are flattened into dotted values under their own groups.  |
| `OnlyVisibleActivationsAreListedWithTheirForcedFlag`                   | Fact   | Only visible activations are listed with their forced flag.                        |
| `KeysAreTheDrillAndIdentifierXPathsWithTheirValues`                    | Fact   | Keys are the drill and identifier x paths with their values.                       |
| `TheSignedContributionAppliesTheDirectionToTheMagnitude`               | Theory | The signed contribution applies the direction to the magnitude.                    |
| `NoWeightIsNoSignedContribution`                                       | Fact   | No weight is no signed contribution.                                               |
| `AnAdaptationWithNoDetailStillHasItsValueAndNothingElse`               | Fact   | An adaptation with no detail still has its value and nothing else.                 |
| `GarbageInTheArchiveIsToleratedRatherThanFailing`                      | Fact   | Garbage in the archive is tolerated rather than failing.                           |

### CaseKeyJournalTransactionChartRendererTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalTransactionChartRendererTests` — 9 tests.
Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                          |
|-----------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `ContributionsDrawAsAWaterfallWhenExactAndAsBarsWhenRelative`         | Theory | Contributions draw as a waterfall when exact and as bars when relative.           |
| `HiddenInputsAreNeverDrawnAndTheChartSaysHowManyWereHidden`           | Fact   | Hidden inputs are never drawn and the chart says how many were hidden.            |
| `OnlyTheLargestFifteenInputsAreDrawn`                                 | Fact   | Only the largest fifteen inputs are drawn.                                        |
| `CalibrationDrawsTheReliabilityCurveInBothThemes`                     | Fact   | Calibration draws the reliability curve in both themes.                           |
| `WithNothingToDrawTheChartSaysSo`                                     | Theory | With nothing to draw the chart says so.                                           |
| `TheGaugeNamesTheModelAndSaysProbabilityOnlyWhenTheScoreIsCalibrated` | Fact   | The gauge names the model and says probability only when the score is calibrated. |
| `TheDriversChartKeepsTheNegativeInputAndGroupsTheRest`                | Theory | The drivers chart keeps the negative input and groups the rest.                   |
| `AHiddenInputIsNeverDrawnEvenIfSomethingLeftAFigureOnIt`              | Fact   | A hidden input is never drawn even if something left a figure on it.              |
| `AContributionOfOnlyHiddenInputsHasNothingToDraw`                     | Fact   | A contribution of only hidden inputs has nothing to draw.                         |

### CaseKeyJournalBindingTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalBindingTests` — 6 tests.
Category: Unit.

| Test                                                                    | Kind   | Verifies                                                                          |
|-------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `TheRowsRequestBindsFromABodyWithOnlyTheWorkflowTheKeyAndTheValueAsync` | Theory | The rows request binds from a body with only the workflow, the key and the value. |
| `OmittedOptionsOfTheRowsRequestStayNullSoTheServiceDefaultsApplyAsync`  | Fact   | Omitted options of the rows request stay null so the service defaults apply.      |
| `TheTransactionRequestBindsFromTheWorkflowAndTheIdAsync`                | Fact   | The transaction request binds from the workflow and the id.                       |
| `AWronglyTypedTransactionRequestIsRefusedAtTheBoundaryAsync`            | Theory | A wrongly typed transaction request is refused at the boundary.                   |
| `AWronglyTypedRowsOptionIsRefusedAtTheBoundaryAsync`                    | Theory | A wrongly typed rows option is refused at the boundary.                           |
| `EveryOptionOfTheRowsRequestIsOptionalOnTheWire`                        | Fact   | Every option of the rows request is optional on the wire.                         |

### CaseSimilarityVectorReaderTests

`Jube.Test.Service.Query.CaseSimilarity.CaseSimilarityVectorReaderTests` — 11 tests.
Category: Unit.

| Test                                                                        | Kind   | Verifies                                                                                 |
|-----------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `EveryRuleThatFiredOnAnyTransactionIsAComponentAndAHiddenOneIsNot`          | Fact   | Every rule that fired on any transaction is a component and a hidden one is not.         |
| `AnArchiveKeyTextFieldIsAnEntityAndAnyOtherTextFieldIsACategory`            | Fact   | An archive key text field is an entity and any other text field is a category.           |
| `AWholeNumberThatIsAnArchiveKeyIsAnEntityNotAMeasure`                       | Fact   | A whole number that is an archive key is an entity not a measure.                        |
| `ANumberIsAggregatedAcrossEveryTransaction`                                 | Fact   | A number is aggregated across every transaction.                                         |
| `DatesAndCoordinatesAndEmptyValuesContributeNothing`                        | Fact   | Dates and coordinates and empty values contribute nothing.                               |
| `AFieldThatDiffersOnEveryTransactionIsLeftOut`                              | Fact   | A field that differs on every transaction is left out.                                   |
| `AModelScoreIsItsHighestAcrossTransactionsAndFeaturesComeFromTheLatestOnly` | Fact   | A model score is its highest across transactions and features come from the latest only. |
| `TheVectorIsCappedAndOverlongComponentsAreDropped`                          | Fact   | The vector is capped and overlong components are dropped.                                |
| `TheHashIsStableDiffersByFieldAndBySecretAndNeverContainsTheValue`          | Fact   | The hash is stable differs by field and by secret and never contains the value.          |
| `TheHashingKeyIsItsOwnSettingAndAnEmptyOrUnresolvedOneCountsAsNotSet`       | Theory | The hashing key is its own setting and an empty or unresolved one counts as not set.     |
| `AReasonNamesTheRuleOrFieldAndNeverItsValue`                                | Theory | A reason names the rule or field and never its value.                                    |

### CaseSimilarityJobTests

`Jube.Test.Service.Query.CaseSimilarity.CaseSimilarityJobTests` — 7 tests.
Category: Service. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                    |
|-----------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `TheVectorIsBuiltFromEveryTransactionOnTheKeyWithNoConfigurationAsync`            | Fact | The vector is built from every transaction on the key with no configuration.                |
| `ARebuildFollowsNewTransactionsAndTagsAndKeepsTheFrequenciesEqualToARecountAsync` | Fact | A rebuild follows new transactions and tags and keeps the frequencies equal to a recount.   |
| `AnOpenCaseIsDueAgainOnlyOnceItsLastCheckIsOldAsync`                              | Fact | An open case is due again only once its last check is old.                                  |
| `AClosedCaseIsRebuiltOnceAfterItClosesAndThenLeftAsItStoodAsync`                  | Fact | A closed case is rebuilt once after it closes and then left as it stood.                    |
| `ACaseWhoseWorkflowIsGoneIsStampedWithAnEmptyVectorSoItNeverBlocksTheSweepAsync`  | Fact | A case whose workflow is gone is stamped with an empty vector so it never blocks the sweep. |
| `BuildingAVectorWritesNothingElseAboutTheCaseAsync`                               | Fact | Building a vector writes nothing else about the case.                                       |
| `WithoutAHashingKeyNoVectorIsBuiltAndTheCaseStaysDueAsync`                        | Fact | Without a hashing key no vector is built and the case stays due.                            |

### CaseSimilarityServiceTests

`Jube.Test.Service.Query.CaseSimilarity.CaseSimilarityServiceTests` — 7 tests.
Category: Service. Collection: Database.

| Test                                                                               | Kind | Verifies                                                                                    |
|------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `SimilarCasesAreRankedCountedByOutcomeAndExplainedByTheFactsTheyShareAsync`        | Fact | Similar cases are ranked counted by outcome and explained by the facts they share.          |
| `AFactEveryCaseCarriesNeverMakesTwoCasesSimilarAsync`                              | Fact | A fact every case carries never makes two cases similar.                                    |
| `TooFewClosedSimilarCasesAreCountedButNotEnoughToJudgeAsync`                       | Fact | Too few closed similar cases are counted but not enough to judge.                           |
| `ACaseTheSweepHasNotReachedSaysSoAndListsNothingAsync`                             | Fact | A case the sweep has not reached says so and lists nothing.                                 |
| `SimilarCasesInAStatusOrWorkflowTheCallerCannotSeeAreNeitherListedNorCountedAsync` | Fact | Similar cases in a status or workflow the caller cannot see are neither listed nor counted. |
| `ReadingNeedsThePermissionAndTheCaseMustBeVisibleToTheCallerAsync`                 | Fact | Reading needs the permission and the case must be visible to the caller.                    |
| `APreCancelledTokenStopsGetWithOperationCancelledAsync`                            | Fact | A pre cancelled token stops the Get read with operation cancelled.                          |

### CaseKeyJournalPeerJobTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalPeerJobTests` — 9 tests.
Category: Service. Collection: Database.

| Test                                                                            | Kind | Verifies                                                                                |
|---------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `RebuildsThePeerDistributionOfEachMeasureFromTheArchiveAsync`                   | Fact | Rebuilds the peer distribution of each measure from the archive.                        |
| `SegmentsGetTheirOwnDistributionAndSmallOnesGetNoneAsync`                       | Fact | Segments get their own distribution and small ones get none.                            |
| `FewerThanTwentyKeysBuildNothingAsync`                                          | Fact | Fewer than twenty keys build nothing.                                                   |
| `OnlyTheNewestRowsUpToTheCapAreReadAsync`                                       | Fact | Only the newest rows up to the cap are read.                                            |
| `PagesThroughTheArchiveWhenTheSampleIsLargerThanOnePageAsync`                   | Fact | Pages through the archive when the sample is larger than one page.                      |
| `TransactionsOutsideTheWindowAreLeftOutAsync`                                   | Fact | Transactions outside the window are left out.                                           |
| `ARecentRebuildIsLeftAloneAndAnOldOneIsReplacedInPlaceAsync`                    | Fact | A recent rebuild is left alone and an old one is replaced in place.                     |
| `ADistributionThatNoLongerQualifiesIsSoftDeletedAndRevivedWhenItDoesAgainAsync` | Fact | A distribution that no longer qualifies is soft deleted and revived when it does again. |
| `TheRunWalksEveryWorkflowWithACaseKeyAndCountsWhatItDidAsync`                   | Fact | The run walks every workflow with a case key and counts what it did.                    |

### CaseKeyJournalPeerAccumulatorTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalPeerAccumulatorTests` — 6 tests.
Category: Unit.

| Test                                                         | Kind   | Verifies                                                               |
|--------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `BuildsOneDistributionPerMeasureFromTheMedianOfEachKey`      | Fact   | Builds one distribution per measure from the median of each key.       |
| `NothingIsBuiltForFewerThanTwentyKeys`                       | Fact   | Nothing is built for fewer than twenty keys.                           |
| `KeysAreCountedOnceWhateverTheirRows`                        | Fact   | Keys are counted once whatever their rows.                             |
| `EachSegmentGetsItsOwnDistributionTakenFromTheKeysNewestRow` | Fact   | Each segment gets its own distribution taken from the keys newest row. |
| `IdentifiersAndCategoriesAreNotMeasures`                     | Fact   | Identifiers and categories are not measures.                           |
| `RowsWithoutAKeyOrReadableJsonAreIgnored`                    | Theory | Rows without a key or readable json are ignored.                       |

### CaseKeyJournalPinServiceTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalPinServiceTests` — 7 tests.
Category: Service. Collection: Database.

| Test                                                                          | Kind | Verifies                                                                             |
|-------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `PinningAndUnpinningIsSharedAndListedMostRecentFirstAsync`                    | Fact | Pinning and unpinning is shared and listed most recent first.                        |
| `AWorkflowRowThatWasReplacedWithAnotherModelPinsTheLiveRowsTransactionsAsync` | Fact | A workflow row that was replaced with another model pins the live rows transactions. |
| `OnlyTransactionsOfTheWorkflowsModelCanBePinnedAsync`                         | Fact | Only transactions of the workflows model can be pinned.                              |
| `ACaseHoldsNoMoreThanFiftyPinsAsync`                                          | Fact | A case holds no more than fifty pins.                                                |
| `TheTransactionListIsValidatedAsync`                                          | Fact | The transaction list is validated.                                                   |
| `ACaseLockedToAnotherUserCannotBeChangedButMyOwnLockCanAsync`                 | Fact | A case locked to another user cannot be changed but my own lock can.                 |
| `ThePermissionTheWorkflowRolesAndTheTenantAreCheckedAsync`                    | Fact | The permission the workflow roles and the tenant are checked.                        |

### CaseKeyJournalTagJobTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalTagJobTests` — 24 tests.
Category: Service. Collection: Database.

| Test                                                                        | Kind | Verifies                                                                              |
|-----------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `PreviewCountsTheTransactionsOfTheViewAsync`                                | Fact | Preview counts the transactions of the view.                                          |
| `ASubmittedJobTagsEveryMatchingTransactionAndReportsItsProgressAsync`       | Fact | A submitted job tags every matching transaction and reports its progress.             |
| `AJobAddsAndRemovesAndLeavesRowsThatAlreadyHaveTheTagAloneAsync`            | Fact | A job adds and removes and leaves rows that already have the tag alone.               |
| `UndoPutsEveryChangedTransactionBackAndCanOnlyBeAskedForOnceAsync`          | Fact | Undo puts every changed transaction back and can only be asked for once.              |
| `ACaseLockedToAnotherUserIsLeftAloneAndCountedAsync`                        | Fact | A case locked to another user is left alone and counted.                              |
| `AQueuedJobCanBeCancelledAndANeverRunJobIsNotPickedUpAsync`                 | Fact | A queued job can be cancelled and a never run job is not picked up.                   |
| `ARunningJobStopsAtTheEndOfTheBatchWhenCancelledAndCanStillBeUndoneAsync`   | Fact | A running job stops at the end of the batch when cancelled and can still be undone.   |
| `AJobWhoseTagIsNoLongerAllowedFailsWithWhyAsync`                            | Fact | A job whose tag is no longer allowed fails with why.                                  |
| `ARunningJobThatStoppedReportingIsTakenUpAgainAsync`                        | Fact | A running job that stopped reporting is taken up again.                               |
| `TheViewIsValidatedAndTooManyOrNoMatchesAreRefusedAsync`                    | Fact | The view is validated and too many or no matches are refused.                         |
| `MergedKeysAndTheWindowAndActivationsDecideWhichTransactionsMatchAsync`     | Fact | Merged keys and the window and activations decide which transactions match.           |
| `PreviewPagesThroughMoreMatchesThanOnePageHoldsAsync`                       | Fact | Preview pages through more matches than one page holds.                               |
| `AStoppedOrFailedJobCannotBeUndoneAndACancelledUndoCanBeAskedForAgainAsync` | Fact | A stopped or failed job cannot be undone and a cancelled undo can be asked for again. |
| `AnUndoCountsTheTransactionsItLeftAloneBecauseTheirCaseIsLockedAsync`       | Fact | An undo counts the transactions it left alone because their case is locked.           |
| `ARunningJobIsStoppedByTheServiceAtTheNextBatchAsync`                       | Fact | A running job is stopped by the service at the next batch.                            |
| `TheMatcherStopsReadingOnceMoreThanTheMaximumMatchAsync`                    | Fact | The matcher stops reading once more than the maximum match.                           |
| `AFilterOnTheArchiveDecidesWhichTransactionsAreCountedAndTaggedAsync`       | Fact | A filter on the archive decides which transactions are counted and tagged.            |
| `AFieldWhoseStoredValueCannotBeReadAsItsTypeIsRefusedAsync`                 | Fact | A field whose stored value cannot be read as its type is refused.                     |
| `TheFilterAppliesToEveryLaneAsync`                                          | Fact | The filter applies to every lane.                                                     |
| `AFilterThatIsNotValidIsRefusedAsync`                                       | Fact | A filter that is not valid is refused.                                                |
| `OnlyTheCallersOwnJobsAreVisibleAndTheListIsNewestFirstAsync`               | Fact | Only the callers own jobs are visible and the list is newest first.                   |
| `ThePermissionTheWorkflowRolesAndTheTenantAreCheckedAsync`                  | Fact | The permission the workflow roles and the tenant are checked.                         |
| `OneUserCanHaveOnlyAFewJobsQueuedOnAWorkflowAtOnceAsync`                    | Fact | One user can have only a few jobs queued on a workflow at once.                       |
| `AGetThatWaitsAnswersWhenTheJobEndsAndOtherwiseReturnsItStillQueuedAsync`   | Fact | A get that waits answers when the job ends and otherwise returns it still queued.     |

### CaseKeyJournalTagServiceTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalTagServiceTests` — 14 tests.
Category: Service. Collection: Database.

| Test                                                                            | Kind | Verifies                                                                              |
|---------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `OptionsListOnlyTheActiveTagsOfTheWorkflowsModelAlphabeticallyAsync`            | Fact | Options list only the active tags of the workflows model alphabetically.              |
| `AddingAndRemovingChangesEverySelectedTransactionAndReportsBeforeAndAfterAsync` | Fact | Adding and removing changes every selected transaction and reports before and after.  |
| `TheTagsAreRecordedInTheArchiveTagTableAsync`                                   | Fact | The tags are recorded in the archive tag table.                                       |
| `ATransactionThatAlreadyHasTheTagIsLeftUntouchedAsync`                          | Fact | A transaction that already has the tag is left untouched.                             |
| `RestoringThePreviousSetsUndoesATaggingAsync`                                   | Fact | Restoring the previous sets undoes a tagging.                                         |
| `ATransactionOfAnotherModelIsSkippedAndNeverChangedAsync`                       | Fact | A transaction of another model is skipped and never changed.                          |
| `ACaseLockedToAnotherUserIsLeftAloneWhileMyOwnLockAndNoLockAreTaggedAsync`      | Fact | A case locked to another user is left alone while my own lock and no lock are tagged. |
| `AWorkflowRowThatWasReplacedWithAnotherModelTagsTheLiveRowsTransactionsAsync`   | Fact | A workflow row that was replaced with another model tags the live rows transactions.  |
| `ATagTheModelDoesNotAllowIsRefusedAndNothingChangesAsync`                       | Fact | A tag the model does not allow is refused and nothing changes.                        |
| `TheRequestIsValidatedAsync`                                                    | Fact | The request is validated.                                                             |
| `TheRestoreRequestIsValidatedAsync`                                             | Fact | The restore request is validated.                                                     |
| `ThePermissionTheWorkflowRolesAndTheTenantAreCheckedAsync`                      | Fact | The permission the workflow roles and the tenant are checked.                         |
| `ANullNameSetOrTransactionListIsRefusedRatherThanFailingAsync`                  | Fact | A null name set or transaction list is refused rather than failing.                   |
| `ARestoreCanOnlyWriteATagNameTheModelHasDefinedAsync`                           | Fact | A restore can only write a tag name the model has defined.                            |

### CaseKeyJournalTransactionServiceTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalTransactionServiceTests` — 17 tests.
Category: Service. Collection: Database.

| Test                                                                            | Kind | Verifies                                                                                |
|---------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `OpensATransactionWithItsActivationsFeaturesKeysAndModelJourneyAsync`           | Fact | Opens a transaction with its activations features keys and model journey.               |
| `TheJourneyNeverNamesAPayloadInputTheCallersRolesCannotSeeAsync`                | Fact | The journey never names a payload input the callers roles cannot see.                   |
| `ThePayloadIsOnlyTheFieldsTheCallersRolesMaySeeAsync`                           | Fact | The payload is only the fields the callers roles may see.                               |
| `ATransactionOfAnotherModelIsNotFoundEvenWithItsRealIdAsync`                    | Fact | A transaction of another model is not found even with its real id.                      |
| `AnUnknownTransactionAndABadIdAreRefusedAsync`                                  | Fact | An unknown transaction and a bad id are refused.                                        |
| `ThePermissionAndTheWorkflowRolesAreCheckedAsync`                               | Fact | The permission and the workflow roles are checked.                                      |
| `TheQueryNeverReturnsAnotherTenantsTransactionEvenForTheirModelAndIdAsync`      | Fact | The query never returns another tenants transaction even for their model and id.        |
| `AnotherTenantsUserNeverGetsATransactionAsync`                                  | Fact | Another tenants user never gets a transaction.                                          |
| `AroundListsTheSameDaysTransactionsThatShareAKeyAndNothingElseAsync`            | Fact | Around lists the same days transactions that share a key and nothing else.              |
| `AroundCapsEachGroupAndSaysSoAsync`                                             | Fact | Around caps each group and says so.                                                     |
| `AroundIsRefusedWithoutThePermissionOrAnotherTenantsTransactionAsync`           | Fact | Around is refused without the permission or another tenants transaction.                |
| `TheActivationsOfAJournalViewAreOneCardEachAnchoredOnTheLatestTransactionAsync` | Fact | The activations of a journal view are one card each anchored on the latest transaction. |
| `TheActivationsNeverNameAPayloadInputTheCallersRolesCannotSeeAsync`             | Fact | The activations never name a payload input the callers roles cannot see.                |
| `TheActivationsAreRefusedForAWorkflowOrUserWithoutAccessAsync`                  | Fact | The activations are refused for a workflow or user without access.                      |
| `TheActivationsFollowTheJournalWindowAndActivationsOnlyScopeAsync`              | Fact | The activations follow the journal window and activations only scope.                   |
| `WhatFiredOnOneTransactionIsItsRulesAndTheModelsThatCrossedTheirThresholdAsync` | Fact | What fired on one transaction is its rules and the models that crossed their threshold. |
| `WhatFiredOnATransactionIsRefusedForAWorkflowTheCallerCannotSeeAsync`           | Fact | What fired on a transaction is refused for a workflow the caller cannot see.            |

### CaseKeyJournalReplayServiceTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalReplayServiceTests` — 8 tests.
Category: Service. Collection: Database.

| Test                                                                           | Kind | Verifies                                                                                |
|--------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `AReplayIsOnlySettingsSharedOnTheCaseAndListedNewestFirstAsync`                | Fact | A replay is only settings shared on the case and listed newest first.                   |
| `ADeletedReplayIsNoLongerOfferedAndTheRowIsKeptAsync`                          | Fact | A deleted replay is no longer offered and the row is kept.                              |
| `TheReplaySettingsAreValidatedAndACaseHoldsNoMoreThanTenAsync`                 | Fact | The replay settings are validated and a case holds no more than ten.                    |
| `ACaseLockedToAnotherUserCannotHaveReplaysSavedOrDeletedButMyOwnLockCanAsync`  | Fact | A case locked to another user cannot have replays saved or deleted but my own lock can. |
| `TheSummaryWorksTheSavedSettingsOutAgainFromTheArchiveAsync`                   | Fact | The summary works the saved settings out again from the archive.                        |
| `TheLensAndShowingEverythingAreSavedWithTheViewAsync`                          | Fact | The lens and showing everything are saved with the view.                                |
| `ThePermissionTheWorkflowRolesAndTheTenantAreCheckedAsync`                     | Fact | The permission the workflow roles and the tenant are checked.                           |
| `TheSpeedAndDistanceLimitsAreSavedWithTheReplayAndUsedWhenItIsSummarisedAsync` | Fact | The speed and distance limits are saved with the replay and used when it is summarised. |

### CaseKeyJournalServiceTests

`Jube.Test.Service.Query.CaseKeyJournal.CaseKeyJournalServiceTests` — 34 tests.
Category: Service. Collection: Database.

| Test                                                                               | Kind   | Verifies                                                                                                                                                                                                                                |
|------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ReturnsOnlyTheKeysTransactionsOfTheWorkflowsModelNewestFirstAsync`                | Fact   | Returns only the keys transactions of the workflows model newest first.                                                                                                                                                                 |
| `AWorkflowRowThatWasReplacedWithAnotherModelReadsTheLiveRowsTransactionsAsync`     | Fact   | A workflow row that was replaced with another model reads the live rows transactions.                                                                                                                                                   |
| `MergedKeysShareOneTimelineAndEachRowSaysWhichLanesItBelongsToAsync`               | Fact   | Merged keys share one timeline and each row says which lanes it belongs to.                                                                                                                                                             |
| `ANumericKeyCanBeMergedAsARangeAndATextKeyOnlyByEqualityAsync`                     | Fact   | A numeric key can be merged as a range (at least, between) through the typed archive key column, while a text key only matches by equality and an unknown key, an unreadable value or an unknown operator are refused with their codes. |
| `AKeyThatIsNotAnArchiveKeyIsOpenedAsAScanOfThePayloadAsync`                        | Fact   | A key whose model field is not flagged Archive Key is opened as a scan of the payload and finds the transactions holding the value.                                                                                                     |
| `MergeNeedsMatchingKeysAndValuesWithAtMostThreeExtraAsync`                         | Fact   | Merge needs matching keys and values with at most three extra.                                                                                                                                                                          |
| `TheJournalSaysWhichColumnsLocateATransactionOnlyWhenTheCallerCanSeeThemAsync`     | Fact   | The journal says which columns locate a transaction only when the caller can see them.                                                                                                                                                  |
| `TheTrackPutsTransactionsInTimeOrderAndMarksTheMovementThatCouldNotHappenAsync`    | Fact   | The track puts transactions in time order and marks the movement that could not happen.                                                                                                                                                 |
| `TheTrackUsesTheSpeedAndDistanceLimitsItIsGivenAndRefusesSillyOnesAsync`           | Fact   | The track uses the speed and distance limits it is given and refuses silly ones.                                                                                                                                                        |
| `TheFilterIsAppliedInTheArchiveBeforeTheLimitAndTheUnfilteredTotalIsReportedAsync` | Fact   | The filter is applied in the archive before the limit and the unfiltered total is reported.                                                                                                                                             |
| `TheJournalOffersThePayloadFieldsSetAsDrillFieldsAsKeysAsync`                      | Fact   | The journal offers the payload fields set as drill fields as keys.                                                                                                                                                                      |
| `APinnedTransactionIsHeldToTheFilterTooAsync`                                      | Fact   | A pinned transaction is held to the filter too.                                                                                                                                                                                         |
| `TheTrackCanReturnEveryTransactionWithTheFilteredOnesPickedOutAsync`               | Fact   | The track can return every transaction with the filtered ones picked out.                                                                                                                                                               |
| `TheTrackAppliesTheFilterAndCanReturnOnlyTheSummaryAsync`                          | Fact   | The track applies the filter and can return only the summary.                                                                                                                                                                           |
| `EachMergedKeyIsItsOwnTrailAndMovementIsOnlyCountedWithinATrailAsync`              | Fact   | Each merged key is its own trail and movement is only counted within a trail.                                                                                                                                                           |
| `TheTrackHasNothingToDrawWhenTheCallerCannotSeeTheLocationColumnsAsync`            | Fact   | The track has nothing to draw when the caller cannot see the location columns.                                                                                                                                                          |
| `TheTrackRefusesAViewThatIsNotValidAndAWorkflowTheCallerCannotSeeAsync`            | Fact   | The track refuses a view that is not valid and a workflow the caller cannot see.                                                                                                                                                        |
| `TheBoldLineMarksRowsSharingTheCasesValueInEveryLensAsync`                         | Fact   | The bold line marks rows sharing the cases value in every lens.                                                                                                                                                                         |
| `PinnedTransactionsComeFirstEvenOutsideTheWindowAndAreMarkedAsync`                 | Fact   | Pinned transactions come first even outside the window and are marked.                                                                                                                                                                  |
| `PayloadColumnsAreOnlyTheXPathsTheCallersRolesMaySeeAsync`                         | Fact   | Payload columns are only the x paths the callers roles may see.                                                                                                                                                                         |
| `AConfiguredRoleIsReturnedAsConfiguredAsync`                                       | Fact   | A configured role is returned as configured.                                                                                                                                                                                            |
| `EachLensReturnsItsOwnColumnsAndTheBaseColumnsAsync`                               | Theory | Each lens returns its own columns and the base columns.                                                                                                                                                                                 |
| `HiddenActivationsAreNeverNamedAndTheLensCountsSayWhatHasContentAsync`             | Fact   | Hidden activations are never named and the lens counts say what has content.                                                                                                                                                            |
| `ANumericKeyIsFoundWhenTheValueIsAskedForAsTextAsync`                              | Fact   | A numeric key is found when the value is asked for as text.                                                                                                                                                                             |
| `TheLimitTruncatesTheNewestFirstAndSaysSoAsync`                                    | Fact   | The limit truncates the newest first and says so.                                                                                                                                                                                       |
| `TheWindowTheElevationAndActivationsOnlyAllNarrowTheRowsAsync`                     | Fact   | The window the elevation and activations only all narrow the rows.                                                                                                                                                                      |
| `TagsComeBackAsAPlainListAsync`                                                    | Fact   | Tags come back as a plain list.                                                                                                                                                                                                         |
| `ABadKeyOrValueIsRefusedAsync`                                                     | Theory | A bad key or value is refused.                                                                                                                                                                                                          |
| `ABadLensOrLimitIsRefusedAsync`                                                    | Theory | A bad lens or limit is refused.                                                                                                                                                                                                         |
| `AReversedOrOversizedWindowIsRefusedAsync`                                         | Fact   | A reversed or oversized window is refused.                                                                                                                                                                                              |
| `ARoleWithoutThePermissionIsRefusedAsync`                                          | Fact   | A role without the permission is refused.                                                                                                                                                                                               |
| `AWorkflowTheCallerHasNoRoleOnIsNotFoundAndAnUnknownOneTooAsync`                   | Fact   | A workflow the caller has no role on is not found and an unknown one too.                                                                                                                                                               |
| `TheQueryNeverReturnsAnotherTenantsTransactionsEvenWhenAskedForTheirModelAsync`    | Fact   | The query never returns another tenants transactions even when asked for their model.                                                                                                                                                   |
| `ANullRequestIsRefusedAndAnUnauthenticatedCallerNeverGetsAServiceAsync`            | Fact   | A null request is refused and an unauthenticated caller never gets a service.                                                                                                                                                           |

### FieldRoleInferenceTests

`Jube.Test.Service.Query.CaseKeyJournal.FieldRoleInferenceTests` — 6 tests.
Category: Unit.

| Test                                                                | Kind   | Verifies                                                                        |
|---------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `AConfiguredRoleAlwaysWinsAndIsNotCalledInferred`                   | Fact   | A configured role always wins and is not called inferred.                       |
| `TheTypeAndTheDrillFlagDecideWhenNothingIsConfigured`               | Theory | The type and the drill flag decide when nothing is configured.                  |
| `AFewRepeatedStringsAreACategoryAndManyDistinctOnesAreAnIdentifier` | Fact   | A few repeated strings are a category and many distinct ones are an identifier. |
| `WithFewRowsALowNumberOfDistinctValuesIsStillACategory`             | Fact   | With few rows a low number of distinct values is still a category.              |
| `TooManyDistinctValuesIsNeverACategoryEvenWithFewRows`              | Fact   | Too many distinct values is never a category even with few rows.                |
| `AColumnWithNoValuesIsLeftAsACategoryRatherThanFailing`             | Fact   | A column with no values is left as a category rather than failing.              |

### ArchiveFilterTests

`Jube.Test.Service.Query.CaseKeyJournal.ArchiveFilterTests` — 10 tests.
Category: Unit.

| Test                                               | Kind   | Verifies                                                  |
|----------------------------------------------------|--------|-----------------------------------------------------------|
| `AFilterWithNoRulesIsNoFilter`                     | Fact   | A filter with no rules is no filter.                      |
| `NestedGroupsBecomeParameterisedSqlInOrder`        | Fact   | Nested groups become parameterised SQL in order.          |
| `EveryOperatorMapsToItsSql`                        | Theory | Every operator maps to its SQL.                           |
| `ValuesAreConvertedToTheTypeOfTheField`            | Fact   | Values are converted to the type of the field.            |
| `AValueNeverReachesTheSql`                         | Fact   | A value never reaches the SQL.                            |
| `AFilterThatIsNotValidIsRefused`                   | Theory | A filter that is not valid is refused.                    |
| `AShapeThatIsNotAFilterIsRefused`                  | Theory | A shape that is not a filter is refused.                  |
| `AFilterThatIsTooBigIsRefused`                     | Fact   | A filter that is too big is refused.                      |
| `ThePersistedTextKeepsOnlyWhatTheServerUnderstood` | Fact   | The persisted text keeps only what the server understood. |
| `OnlyFieldsThatCanBeFilteredAreOffered`            | Fact   | Only fields that can be filtered are offered.             |

### JournalLocationTests

`Jube.Test.Service.Query.CaseKeyJournal.JournalLocationTests` — 2 tests.
Category: Unit.

| Test                                                      | Kind | Verifies                                                           |
|-----------------------------------------------------------|------|--------------------------------------------------------------------|
| `TheColumnsAreFoundByTheFieldsTheModelUses`               | Fact | The columns are found by the fields the model uses.                |
| `NoLocationIsReportedUnlessBothColumnsAreVisibleAndNamed` | Fact | No location is reported unless both columns are visible and named. |

### JournalTravelTests

`Jube.Test.Service.Query.CaseKeyJournal.JournalTravelTests` — 10 tests.
Category: Unit.

| Test                                                      | Kind   | Verifies                                                             |
|-----------------------------------------------------------|--------|----------------------------------------------------------------------|
| `TheDistanceBetweenTwoCitiesIsRight`                      | Fact   | The distance between two cities is right.                            |
| `OnlyARealPositionIsLocated`                              | Theory | Only a real position is located.                                     |
| `NoLocatedTransactionsMeansNoMovement`                    | Fact   | No located transactions means no movement.                           |
| `ALegIsImpossibleOnlyWhenItIsFarEnoughAndTooFast`         | Fact   | A leg is impossible only when it is far enough and too fast.         |
| `OnlySensibleLimitsAreAccepted`                           | Theory | Only sensible limits are accepted.                                   |
| `TheLimitsDecideWhichLegsAreImpossible`                   | Fact   | The limits decide which legs are impossible.                         |
| `TheSameInstantAtTwoPlacesIsImpossibleWithNoSpeedToName`  | Fact   | The same instant at two places is impossible with no speed to name.  |
| `ALegUnderTheMinimumDistanceIsNeverImpossibleHoweverFast` | Fact   | A leg under the minimum distance is never impossible however fast.   |
| `EachLaneIsItsOwnTrailAndTheOrderOfArrivalDoesNotMatter`  | Fact   | Each lane is its own trail and the order of arrival does not matter. |
| `OnlyTheFiveWorstLegsAreKeptFastestFirst`                 | Fact   | Only the five worst legs are kept fastest first.                     |

### JournalLensReaderTests

`Jube.Test.Service.Query.CaseKeyJournal.JournalLensReaderTests` — 17 tests.
Category: Unit.

| Test                                                                        | Kind   | Verifies                                                                                                 |
|-----------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------|
| `OnlyVisibleActivationsAreNamedAndAForcedOneSaysSo`                         | Fact   | Only visible activations are named and a forced one says so.                                             |
| `FeaturesGatherEveryFacetTheRulesSawWithTheirTypes`                         | Fact   | Features gather every facet the rules saw with their types.                                              |
| `TheGraphFacetFlattensEachEntityIntoDottedScalarsAndLeavesNestedObjectsOut` | Fact   | The graph facet flattens each entity into dotted scalar keys and leaves nested edge and tag objects out. |
| `ModelsAndSanctionsKeepTheirOwnFacets`                                      | Fact   | Models and sanctions keep their own facets.                                                              |
| `PayloadReadsOnlyTheXPathsItIsGivenAndLeavesObjectsOut`                     | Fact   | Payload reads only the x paths it is given and leaves objects out.                                       |
| `PayloadCarriesTheConfiguredRoleAndDrill`                                   | Fact   | Payload carries the configured role and drill.                                                           |
| `APayloadReadNoLongerCarriesFormatting`                                     | Fact   | A payload read no longer carries formatting.                                                             |
| `AMatchingPatternFormatsTheCellAndSaysWhichPatternDidIt`                    | Fact   | A matching pattern formats the cell and says which pattern did it.                                       |
| `APatternThatDoesNotMatchOrIsBrokenFormatsNothing`                          | Fact   | A pattern that does not match or is broken formats nothing.                                              |
| `TheBoldLineMatchesOnlyWhenTheRowSharesTheCaseValue`                        | Fact   | The bold line matches only when the row shares the case value.                                           |
| `TheBoldLineComparesNumbersAndBooleansAsText`                               | Fact   | The bold line compares numbers and booleans as text.                                                     |
| `TheReferenceIsTakenFromTheCaseOnlyForBoldLineXPaths`                       | Fact   | The reference is taken from the case only for bold line x paths.                                         |
| `PresenceSaysWhichLensesHaveAnythingToShow`                                 | Fact   | Presence says which lenses have anything to show.                                                        |
| `OnlyTheFiveLensesAreAccepted`                                              | Theory | Only the five lenses are accepted.                                                                       |
| `BaseDoesNotThrowWhenResponseElevationOrHoldIsNotAnObject`                  | Theory | The base read does not throw when response elevation or hold is not an object.                           |
| `BaseReadsResponseElevationNameAndHoldStateFromObjects`                     | Fact   | The base read takes the response elevation name and hold state from their objects.                       |
| `TheSanctionsLensListsTheMatchedEntriesOfEachCheck`                         | Fact   | The sanctions lens lists the matched entries of each check.                                              |

### CaseJournalServiceTests

`Jube.Test.Service.Query.CaseJournal.CaseJournalServiceTests` — 25 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind   | Verifies                                                                                        |
|--------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                           | Theory | Create with null or blank user name throws not authenticated.                                   |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                            | Fact   | Create with user having no tenant throws not authenticated.                                     |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                   | Fact   | Create with unknown user throws not authenticated.                                              |
| `GetThrowsForbiddenWhenPermissionMissingAsync`                                       | Fact   | Get throws forbidden when permission missing.                                                   |
| `ForbiddenDoesNotTouchArchiveDataAsync`                                              | Fact   | Forbidden does not touch archive data.                                                          |
| `GetReturnsSeededArchiveRowFieldByFieldAsync`                                        | Fact   | Get returns seeded archive row field by field.                                                  |
| `GetReturnsNewestFirstAndHonoursLimitAsync`                                          | Fact   | Get returns newest first and honours limit.                                                     |
| `GetReturnsEmptyRowsButFixedSchemaWhenNothingMatchesAsync`                           | Fact   | Get returns empty rows but fixed schema when nothing matches.                                   |
| `ActivationsOnlyAndResponseElevationFiltersApplyAsync`                               | Fact   | Activations only and response elevation filters apply.                                          |
| `DrillNameAndValueMustBothMatchAsync`                                                | Fact   | Drill name and value must both match.                                                           |
| `TenantBArchiveIsInvisibleToTenantAAndViceVersaAsync`                                | Fact   | Tenant b archive is invisible to tenant a and vice versa.                                       |
| `TenantBWorkflowXPathColumnsAreNotExposedToTenantAAsync`                             | Fact   | Tenant b workflow x path columns are not exposed to tenant a.                                   |
| `PermittedXPathBecomesTypedColumnAsync`                                              | Fact   | Permitted x path becomes typed column.                                                          |
| `XPathWithoutRoleGrantIsExcludedAsync`                                               | Fact   | X path without role grant is excluded.                                                          |
| `XPathOfWorkflowWithoutWorkflowRoleGrantIsExcludedAsync`                             | Fact   | X path of workflow without workflow role grant is excluded.                                     |
| `BoldLineAndCellFormatAreEmittedWhenXPathMatchesAsync`                               | Fact   | Bold line and cell format are emitted when x path matches.                                      |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                      | Fact   | Pre cancelled token throws operation canceled.                                                  |
| `PermissionDeniedLogsWarnNotErrorAsync`                                              | Fact   | Permission denied logs warn not error.                                                          |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`                       | Fact   | Failure logs error with exception attached and still propagates.                                |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                                            | Fact   | Each call emits one span with outcome tag.                                                      |
| `EachCallRecordsOneDurationMeasurementAsync`                                         | Fact   | Each call records one duration measurement.                                                     |
| `AuditLogGetsExactlyOneLineAsync`                                                    | Fact   | Audit log gets exactly one line.                                                                |
| `ReadsAndFailuresPublishNothingAsync`                                                | Fact   | Reads and failures publish nothing.                                                             |
| `CatalogueDescriptorHasUniquePascalCaseNoUnderscoreNameAndOperationAttributeMatches` | Fact   | Catalogue descriptor has unique pascal case no underscore name and operation attribute matches. |
| `PermissionDeniedMessageResolvesForFrenchCultureAsync`                               | Fact   | Permission denied message resolves for french culture.                                          |

## Case note by case key value

### CaseNoteByCaseKeyValueServiceTests

`Jube.Test.Service.Query.CaseNoteByCaseKeyValue.CaseNoteByCaseKeyValueServiceTests` — 24 tests. Category: Service.
Collection: Database.

| Test                                                                      | Kind   | Verifies                                                                             |
|---------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                | Theory | Create with null or blank user name throws not authenticated.                        |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                        | Fact   | Create with unknown user throws not authenticated.                                   |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                 | Fact   | Create with user having no tenant throws not authenticated.                          |
| `GetWithoutPermissionThrowsForbiddenWithCodeAndSpecsAsync`                | Fact   | Get without permission throws forbidden with code and specs.                         |
| `ForbiddenLogsWarnNotErrorAsync`                                          | Fact   | Forbidden logs warn not error.                                                       |
| `GetReturnsSeededNotesMappedFieldByFieldNewestFirstAsync`                 | Fact   | Get returns seeded notes mapped field by field newest first.                         |
| `NotesStoredBeforeTheSanitiserFixAreSanitisedOnReadAsync`                 | Theory | Notes stored before the sanitiser fix are sanitised on read.                         |
| `PlainNotesAreReturnedUnchangedAsync`                                     | Fact   | Plain notes are returned unchanged.                                                  |
| `PriorityIdIsConvertedToTextAsync`                                        | Theory | Priority id is converted to text.                                                    |
| `GetReturnsEmptyWhenNoCaseMatchesKeyValueAsync`                           | Fact   | Get returns empty when no case matches key value.                                    |
| `GetOnlyReturnsNotesForTheMatchingCaseAsync`                              | Fact   | Get only returns notes for the matching case.                                        |
| `TenantBNotesAreInvisibleToTenantAAndViceVersaAsync`                      | Fact   | Tenant b notes are invisible to tenant a and vice versa.                             |
| `TenantAUserCannotSeeTenantBNotesEvenWhenRoleGrantIsForATenantAUserAsync` | Fact   | Tenant a user cannot see tenant b notes even when role grant is for a tenant a user. |
| `UserWithoutTheGrantedRoleSeesNothingAsync`                               | Fact   | User without the granted role sees nothing.                                          |
| `MissingRoleGrantOnAnyOfWorkflowStatusOrActionHidesNotesAsync`            | Theory | Missing role grant on any of workflow status or action hides notes.                  |
| `DeletedWorkflowRoleGrantHidesNotesAsync`                                 | Fact   | Deleted workflow role grant hides notes.                                             |
| `DeletedWorkflowHidesNotesAsync`                                          | Fact   | Deleted workflow hides notes.                                                        |
| `DeletedStatusHidesNotesAsync`                                            | Fact   | Deleted status hides notes.                                                          |
| `PreCancelledTokenThrowsOperationCanceledAndAuditsCancelledAsync`         | Fact   | Pre cancelled token throws operation canceled and audits cancelled.                  |
| `FailureLogsErrorWithExceptionAndPropagatesAsync`                         | Fact   | Failure logs error with exception and propagates.                                    |
| `ExactlyOneAuditRecordPerCallAsync`                                       | Fact   | Exactly one audit record per call.                                                   |
| `ForbiddenCallIsAuditedOnceWithForbiddenOutcomeAsync`                     | Fact   | Forbidden call is audited once with forbidden outcome.                               |
| `ReadsPublishNoChangeEventAsync`                                          | Fact   | Reads publish no change event.                                                       |
| `CatalogueRegistersUniqueToolName`                                        | Fact   | Catalogue registers unique tool name.                                                |

## Case workflow display execution

### CaseWorkflowDisplayExecutionServiceTests

`Jube.Test.Service.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionServiceTests` — 42 tests. Category:
Service. Collection: Database.

| Test                                                                                   | Kind   | Verifies                                                                                           |
|----------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                             | Theory | Create with null or blank user name throws not authenticated.                                      |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                              | Fact   | Create with user having no tenant throws not authenticated.                                        |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                     | Fact   | Create with unknown user throws not authenticated.                                                 |
| `ExecuteThrowsForbiddenWhenPermissionMissingAsync`                                     | Fact   | Execute throws forbidden when permission missing.                                                  |
| `ExecuteReplacesPayloadTokensAndRendersUnknownOnesEmptyAsync`                          | Fact   | Execute replaces payload tokens and renders unknown ones empty.                                    |
| `ExecuteReadsTheCaseRootAndRendersAFieldReadOnlyAsync`                                 | Fact   | Execute reads the case root and renders a field read only.                                         |
| `ExecuteWithATemplateThatDoesNotCompileThrowsTemplateInvalidAsync`                     | Fact   | Execute with a template that does not compile throws template invalid.                             |
| `RenderFormFillsTheValuesAndNamesTheFieldsShownAsync`                                  | Fact   | Render form fills the values and names the fields shown.                                           |
| `RenderFormForAFormNotGrantedToCallersRoleThrowsNotFoundAsync`                         | Fact   | Render form for a form not granted to callers role throws not found.                               |
| `RenderFormWithoutPermissionThrowsForbiddenAsync`                                      | Fact   | Render form without permission throws forbidden.                                                   |
| `RenderFormEntriesDrawsEachEntryReadOnlyWithItsValuesAndTheValuesItHasNoFieldForAsync` | Fact   | Render form entries draws each entry read only with its values and the values it has no field for. |
| `RenderFormEntriesListsTheNewestEntryFirstAsync`                                       | Fact   | Render form entries lists the newest entry first.                                                  |
| `RenderFormEntriesReportsATemplateThatNoLongerCompilesAndStillListsTheValuesAsync`     | Fact   | Render form entries reports a template that no longer compiles and still lists the values.         |
| `RenderFormEntriesSkipsAnEntryOfAFormTheCallersRoleDoesNotHoldAsync`                   | Fact   | Render form entries skips an entry of a form the callers role does not hold.                       |
| `RenderFormEntriesWithoutPermissionThrowsForbiddenAsync`                               | Fact   | Render form entries without permission throws forbidden.                                           |
| `ExecuteDrawsADisplayFromTheRowsOfItsSqlAsync`                                         | Fact   | Execute draws a display from the rows of its sql.                                                  |
| `ExecuteRefusesTheEarlierRootsInADisplayThatHasSqlAsync`                               | Fact   | Execute refuses the earlier roots in a display that has sql.                                       |
| `ExecuteReportsADisplaySqlThatFailsAsTemplateInvalidAsync`                             | Fact   | Execute reports a display sql that fails as template invalid.                                      |
| `RenderFormDrawsAFormFromTheRowsOfItsSqlAsync`                                         | Fact   | Render form draws a form from the rows of its sql.                                                 |
| `RenderFormEntriesDrawsAnEntryFromItsSnapshotWhateverTheFormBecomesAsync`              | Fact   | Render form entries draws an entry from its snapshot whatever the form becomes.                    |
| `ListDispatchesReturnsTheCaseKeysCallsNewestFirstAsync`                                | Fact   | List dispatches returns the case keys calls newest first.                                          |
| `TestSqlRunsForTheCaseAndReturnsTheColumnsAndRowsAsync`                                | Fact   | Test sql runs for the case and returns the columns and rows.                                       |
| `TestSqlRefusesBlockedTablesUnknownParametersAndWritesWithoutRaisingAsync`             | Fact   | Test sql refuses blocked tables unknown parameters and writes without raising.                     |
| `TestSqlNeedsTheSqlAuthoringPermissionAsync`                                           | Fact   | Test sql needs the sql authoring permission.                                                       |
| `TestSqlForACaseOutsideTheCallersTenantThrowsNotFoundAsync`                            | Fact   | Test sql for a case outside the callers tenant throws not found.                                   |
| `ExecuteUnknownCaseThrowsNotFoundAndLogsWarnNotErrorAsync`                             | Fact   | Execute unknown case throws not found and logs warn not error.                                     |
| `ExecuteUnknownDisplayThrowsNotFoundAsync`                                             | Fact   | Execute unknown display throws not found.                                                          |
| `ExecuteWithSoftDeletedStatusThrowsNotFoundAsync`                                      | Fact   | Execute with soft deleted status throws not found.                                                 |
| `TenantBCannotRenderTenantACaseOrDisplayAndViceVersaAsync`                             | Fact   | Tenant b cannot render tenant a case or display and vice versa.                                    |
| `CaseWhoseWorkflowIsNotGrantedToCallersRoleIsNotFoundAsync`                            | Fact   | Case whose workflow is not granted to callers role is not found.                                   |
| `CaseWhoseStatusIsNotGrantedToCallersRoleIsNotFoundAsync`                              | Fact   | Case whose status is not granted to callers role is not found.                                     |
| `DisplayNotGrantedToCallersRoleIsNotFoundAsync`                                        | Fact   | Display not granted to callers role is not found.                                                  |
| `InactiveOrDeletedDisplayIsNotFoundAsync`                                              | Theory | Inactive or deleted display is not found.                                                          |
| `CaseInDeletedWorkflowIsNotFoundAsync`                                                 | Fact   | Case in deleted workflow is not found.                                                             |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                        | Fact   | Pre cancelled token throws operation canceled.                                                     |
| `PermissionDeniedLogsWarnNotErrorAsync`                                                | Fact   | Permission denied logs warn not error.                                                             |
| `AuditLogGetsExactlyOneLineAsync`                                                      | Fact   | Audit log gets exactly one line.                                                                   |
| `ReadsAndFailuresPublishNothingAsync`                                                  | Fact   | Reads and failures publish nothing.                                                                |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`                                  | Fact   | Catalogue registers unique pascal case no underscore names.                                        |
| `PermissionDeniedMessageResolvesForFrenchCultureAsync`                                 | Fact   | Permission denied message resolves for french culture.                                             |
| `DisplayOfAnotherWorkflowIsNotFoundForTheCaseEvenWhenTheCallerHoldsEveryRoleAsync`     | Fact   | A display of another workflow is not found for the case even when the caller holds every role.     |
| `TheSeededExampleDisplayRendersOnceTheDialectMigrationHasReplacedItsInlineStyleAsync`  | Fact   | The seeded example display renders once the dialect migration has replaced its inline style.       |

## Case workflow form entry by case key value

### CaseWorkflowFormEntryByCaseKeyValueServiceTests

`Jube.Test.Service.Query.CaseWorkflowFormEntryByCaseKeyValue.CaseWorkflowFormEntryByCaseKeyValueServiceTests` — 23
tests. Category: Service. Collection: Database.

| Test                                                                                     | Kind   | Verifies                                                                                              |
|------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                               | Theory | Create with null or blank user name throws not authenticated.                                         |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                                | Fact   | Create with user having no tenant throws not authenticated.                                           |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                       | Fact   | Create with unknown user throws not authenticated.                                                    |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                                      | Fact   | Get async throws forbidden when permission missing.                                                   |
| `ForbiddenUserNeverReachesTheQueryEvenWhenMatchingDataExistsAsync`                       | Fact   | Forbidden user never reaches the query even when matching data exists.                                |
| `GetAsyncReturnsExactlyMappedRowForMatchingCaseKeyValueAsync`                            | Fact   | Get async returns exactly mapped row for matching case key value.                                     |
| `GetAsyncReturnsEmptyListWhenNothingMatchesAsync`                                        | Fact   | Get async returns empty list when nothing matches.                                                    |
| `GetAsyncDoesNotReturnRowsForADifferentKeyOrValueAsync`                                  | Fact   | Get async does not return rows for a different key or value.                                          |
| `GetAsyncOrdersByCaseIdDescendingAsync`                                                  | Fact   | Get async orders by case id descending.                                                               |
| `TenantBDataIsInvisibleToTenantAAsync`                                                   | Fact   | Tenant b data is invisible to tenant a.                                                               |
| `TenantBDataIsInvisibleToTenantAEvenWhenTenantAUsersRoleIsGrantedOnTenantBWorkflowAsync` | Fact   | Tenant b data is invisible to tenant a even when tenant a users role is granted on tenant b workflow. |
| `TenantADataIsInvisibleToTenantBAsync`                                                   | Fact   | Tenant a data is invisible to tenant b.                                                               |
| `EachTenantSeesOnlyItsOwnRowsForTheSameKeyAndValueAsync`                                 | Fact   | Each tenant sees only its own rows for the same key and value.                                        |
| `RowIsHiddenWhenCallersRoleHoldsNoCaseWorkflowRoleAsync`                                 | Fact   | Row is hidden when callers role holds no case workflow role.                                          |
| `RowIsHiddenWhenCallersRoleHoldsNoCaseWorkflowStatusRoleAsync`                           | Fact   | Row is hidden when callers role holds no case workflow status role.                                   |
| `RowIsHiddenWhenWorkflowRoleBelongsToAnotherRoleInTheSameTenantAsync`                    | Fact   | Row is hidden when workflow role belongs to another role in the same tenant.                          |
| `RowIsHiddenWhenWorkflowStatusOrModelIsSoftDeletedAsync`                                 | Theory | Row is hidden when workflow status or model is soft deleted.                                          |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                          | Fact   | Pre cancelled token throws operation canceled.                                                        |
| `PermissionDeniedLogsWarnNotErrorAsync`                                                  | Fact   | Permission denied logs warn not error.                                                                |
| `AuditLogGetsExactlyOneLineAsync`                                                        | Fact   | Audit log gets exactly one line.                                                                      |
| `ReadsAndFailuresPublishNothingAsync`                                                    | Fact   | Reads and failures publish nothing.                                                                   |
| `CatalogueRegistersUniqueToolName`                                                       | Fact   | Catalogue registers unique tool name.                                                                 |
| `GetAsyncHidesAnEntryWhoseFormTheCallersRolesHoldNoGrantOnAsync`                         | Fact   | Get hides an entry whose form the callers roles hold no grant on.                                     |

## Case workflow macro execution

### CaseWorkflowMacroExecutionServiceTests

`Jube.Test.Service.Query.CaseWorkflowMacroExecution.CaseWorkflowMacroExecutionServiceTests` — 24 tests. Category:
Service. Collection: Database.

| Test                                                                           | Kind   | Verifies                                                                               |
|--------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                     | Theory | Create with null or blank user name throws not authenticated.                          |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                      | Fact   | Create with user having no tenant throws not authenticated.                            |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                             | Fact   | Create with unknown user throws not authenticated.                                     |
| `ExecuteWithoutPermissionThrowsForbiddenAndCallsNothingAsync`                  | Fact   | Execute without permission throws forbidden and calls nothing.                         |
| `ExecutePostsTheCaseStatusAndPayloadToTheHttpEndpointAndEchoesTheRequestAsync` | Fact   | Execute posts the case status and payload to the http endpoint and echoes the request. |
| `ExecuteWithGetEndpointTypeIssuesAGetWithNoBodyAsync`                          | Fact   | Execute with get endpoint type issues a get with no body.                              |
| `ExecuteWithNothingEnabledSucceedsAndCallsNothingAsync`                        | Fact   | Execute with nothing enabled succeeds and calls nothing.                               |
| `ExecuteDoesNotModifyTheCaseMacroOrStatusAsync`                                | Fact   | Execute does not modify the case macro or status.                                      |
| `ExecuteUnknownCaseOrMacroThrowsNotFoundAsync`                                 | Fact   | Execute unknown case or macro throws not found.                                        |
| `ExecuteInactiveMacroThrowsNotFoundAsync`                                      | Fact   | Execute inactive macro throws not found.                                               |
| `ExecuteAcrossTenantsBehavesAsNotFoundInBothDirectionsAsync`                   | Fact   | Execute across tenants behaves as not found in both directions.                        |
| `ExecuteRequiresTheCallersRoleOnTheWorkflowStatusAndMacroAsync`                | Fact   | Execute requires the callers role on the workflow status and macro.                    |
| `ExecuteEndpointFailureIsSwallowedAsLegacyAsync`                               | Fact   | Execute endpoint failure is swallowed as legacy.                                       |
| `ExecuteInSqlModePostsTheRowsAndAuditsTheCallAsync`                            | Fact   | Execute in sql mode posts the rows and audits the call.                                |
| `ExecuteInSqlModeRefusesAnEndpointWhoseHostComesFromTheRowsAsync`              | Fact   | Execute in sql mode refuses an endpoint whose host comes from the rows.                |
| `ExecuteInSqlModeRefusesEveryChannelWhenTheSqlFailsAsync`                      | Fact   | Execute in sql mode refuses every channel when the sql fails.                          |
| `ExecuteInSqlModeRefusesAnEmailDestinationThatIsNotAnAddressAsync`             | Fact   | Execute in sql mode refuses an email destination that is not an address.               |
| `ExecuteInPayloadModeAuditsTheEarlierCallAsync`                                | Fact   | Execute in payload mode audits the earlier call.                                       |
| `ExecuteAuditsAFailedCallWithoutRaisingAsync`                                  | Fact   | Execute audits a failed call without raising.                                          |
| `PreCancelledTokenThrowsOperationCanceledAndCallsNothingAsync`                 | Fact   | Pre cancelled token throws operation canceled and calls nothing.                       |
| `SuccessEmitsOneAuditLineOneSpanAndNoChangeEventAsync`                         | Fact   | Success emits one audit line one span and no change event.                             |
| `ForbiddenAndNotFoundPublishNothingAndAuditTheirOutcomeAsync`                  | Fact   | Forbidden and not found publish nothing and audit their outcome.                       |
| `ToolIsDeclaredOnTheServiceMethodAndPublishedByTheCatalogue`                   | Fact   | Tool is declared on the service method and published by the catalogue.                 |
| `ExecuteMacroOfAnotherWorkflowThrowsNotFoundAndCallsNothingAsync`              | Fact   | A macro of another workflow throws not found and calls nothing.                        |

### CaseHoldServiceTests

`Jube.Test.Service.Query.CaseHold.CaseHoldServiceTests` — 27 tests. Category: Service. Collection: Database.

| Test                                                                                         | Kind   | Verifies                                                                                               |
|----------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                                   | Theory | Create with null or blank user name throws not authenticated.                                          |
| `CreateWithAUserWithoutATenantThrowsNotAuthenticatedAsync`                                   | Fact   | Create with a user without a tenant throws not authenticated.                                          |
| `ListGivesTheHoldsOfTheCaseWithTheRangeTheDeadlineAndTheMessagesAsync`                       | Fact   | List gives the holds of the case with the range the deadline and the messages.                         |
| `ListIncludesOtherTransactionsWithTheSameKeyAndLeavesOutOtherKeysAsync`                      | Fact   | List includes other transactions with the same key and leaves out other keys.                          |
| `ListWithoutThePermissionOrForACaseOfAnotherTenantIsRefusedAsync`                            | Fact   | List without the permission or for a case of another tenant is refused.                                |
| `ReleaseCallsTheHookWithTheCredentialAndOnA200RecordsReleasedWithItsDecisionAndVersionAsync` | Fact   | Release calls the hook with the credential and on A200 records released with its decision and version. |
| `AnAnswerOtherThanExactly200LeavesThePaymentHeldAndRecordsTheFailedAttemptAsync`             | Theory | An answer other than exactly200 leaves the payment held and records the failed attempt.                |
| `ASecondReleaseOfTheSamePaymentIsRefusedAndTheHookIsNotCalledAgainAsync`                     | Fact   | A second release of the same payment is refused and the hook is not called again.                      |
| `TwoReleasesAtOnceCallTheHookExactlyOnceAsync`                                               | Fact   | Two releases at once call the hook exactly once.                                                       |
| `ReleaseWithoutThePermissionIsRefusedAndNothingIsCalledAsync`                                | Fact   | Release without the permission is refused and nothing is called.                                       |
| `ReleaseWithNoHandlingHookIsRefusedAndNothingChangesAsync`                                   | Fact   | Release with no handling hook is refused and nothing changes.                                          |
| `TheHookWhoseSourceFieldMatchesThePayloadHandlesItAndAnInactiveHookDoesNotAsync`             | Fact   | The hook whose source field matches the payload handles it and an inactive hook does not.              |
| `AHookWhoseAddressIsNotLiteralIsRefusedAndRecordedWithoutCallingAnythingAsync`               | Fact   | A hook whose address is not literal is refused and recorded without calling anything.                  |
| `AHookWhoseCredentialVariableIsNotSetIsNotCalledAsync`                                       | Fact   | A hook whose credential variable is not set is not called.                                             |
| `ACredentialVariableWithoutTheHookPrefixIsNeverReadAsync`                                    | Fact   | A credential variable without the hook prefix is never read.                                           |
| `ACredentialVariableScopedToAnotherTenantIsNeverReadAsync`                                   | Fact   | A credential variable scoped to another tenant is never read.                                          |
| `RefuseCallsTheRefuseUrlWhenTheHookHasOneAndRecordsRefusedAsync`                             | Fact   | Refuse calls the refuse url when the hook has one and records refused.                                 |
| `RefuseWithoutARefuseUrlOrAnyHookIsRecordedWithoutCallingAnythingAsync`                      | Fact   | Refuse without a refuse url or any hook is recorded without calling anything.                          |
| `ADeclinedPaymentCanNeverBeReleasedOrRefusedAsync`                                           | Fact   | A declined payment can never be released or refused.                                                   |
| `ADecisionWithoutAReasonIsInvalidAndNothingIsCalledAsync`                                    | Theory | A decision without a reason is invalid and nothing is called.                                          |
| `ACaseLockedByAnotherUserCannotHaveItsPaymentReleasedAsync`                                  | Fact   | A case locked by another user cannot have its payment released.                                        |
| `ATransactionThatIsNotOnTheCaseCannotBeReleasedThroughItAsync`                               | Fact   | A transaction that is not on the case cannot be released through it.                                   |
| `ACustomBodyIsRenderedWithEveryValueEscapedForJsonAsync`                                     | Fact   | A custom body is rendered with every value escaped for json.                                           |
| `AGetHookCallsTheUrlWithoutABodyAsync`                                                       | Fact   | A get hook calls the url without a body.                                                               |
| `TheToolCatalogueDeclaresTheThreeOperationsWithTheirPermissions`                             | Fact   | The tool catalogue declares the three operations with their permissions.                               |
| `ACaseLockedByAUserWhoseNameDiffersOnlyInCaseIsStillLockedAgainstTheCallerAsync`             | Fact   | A case locked by a user whose name differs only in case is still locked against the caller.            |
| `APreCancelledTokenStopsListWithOperationCancelledAsync`                                     | Fact   | A pre cancelled token stops the List read with operation cancelled.                                    |

## Completions

### CompletionSqlPathEscapingTests

`Jube.Test.Service.Query.Completions.CompletionSqlPathEscapingTests` — 6 tests. Category: Unit.

| Test                                                      | Kind   | Verifies                                                            |
|-----------------------------------------------------------|--------|---------------------------------------------------------------------|
| `SqlLiteralDoublesSingleQuotes`                           | Theory | Sql literal doubles single quotes.                                  |
| `SqlLiteralPassesNullThrough`                             | Fact   | Sql literal passes null through.                                    |
| `SqlJsonStringLiteralRoundTripsToTheOriginalName`         | Theory | Sql json string literal round trips to the original name.           |
| `AnUnescapedHostileNameBreaksOutOfTheLiteral`             | Fact   | An unescaped hostile name breaks out of the literal.                |
| `AnEscapedHostileNameStaysOneSelectOverOneLiteral`        | Fact   | An escaped hostile name stays one select over one literal.          |
| `AnEscapedHostileTagNameStaysOneSelectOverOneJsonLiteral` | Fact   | An escaped hostile tag name stays one select over one json literal. |

### CompletionsServiceTests

`Jube.Test.Service.Query.Completions.CompletionsServiceTests` — 23 tests. Category: Service. Collection: Database.

| Test                                                                                | Kind   | Verifies                                                                                   |
|-------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                          | Theory | Create with null or blank user name throws not authenticated.                              |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                           | Fact   | Create with user having no tenant throws not authenticated.                                |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                  | Fact   | Create with unknown user throws not authenticated.                                         |
| `EveryOperationThrowsForbiddenWithItsOwnSpecsWhenPermissionMissingAsync`            | Fact   | Every operation throws forbidden with its own specs when permission missing.               |
| `GetByExhaustiveInstanceDatasetReturnsCompletionsForEveryColumnAsync`               | Fact   | Get by exhaustive instance dataset returns completions for every column.                   |
| `GetByExhaustiveInstanceDatasetThrowsNotFoundForUnconfirmedOrForeignOrMissingAsync` | Fact   | Get by exhaustive instance dataset throws not found for unconfirmed or foreign or missing. |
| `GetByCaseWorkflowIdReturnsMappedCompletionsAsync`                                  | Fact   | Get by case workflow id returns mapped completions.                                        |
| `GetByCaseWorkflowGuidIncludingDeletedReturnsMappedCompletionsAsync`                | Fact   | Get by case workflow guid including deleted returns mapped completions.                    |
| `GetByCaseWorkflowIdIncludingDeletedReturnsMappedCompletionsAsync`                  | Fact   | Get by case workflow id including deleted returns mapped completions.                      |
| `GetByEntityAnalysisModelIdReturnsMappedCompletionsAsync`                           | Fact   | Get by entity analysis model id returns mapped completions.                                |
| `GetByEntityAnalysisModelIdParseTypeIdReturnsMappedCompletionsAsync`                | Fact   | Get by entity analysis model id parse type id returns mapped completions.                  |
| `ParseTypeIdZeroOrLessReturnsEmptyAsync`                                            | Fact   | Parse type id zero or less returns empty.                                                  |
| `ModelWithNoXPathsReturnsEmptyListAsync`                                            | Fact   | Model with no x paths returns empty list.                                                  |
| `UnknownCaseWorkflowThrowsCaseWorkflowNotFoundOnEveryWorkflowRouteAsync`            | Fact   | Unknown case workflow throws case workflow not found on every workflow route.              |
| `DeletedWorkflowIsHiddenByIdButVisibleIncludingDeletedAsync`                        | Fact   | Deleted workflow is hidden by id but visible including deleted.                            |
| `TenantBCannotSeeTenantACompletionsAndViceVersaAsync`                               | Fact   | Tenant b cannot see tenant a completions and vice versa.                                   |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                     | Fact   | Pre cancelled token throws operation canceled.                                             |
| `PermissionDeniedLogsWarnNotErrorAsync`                                             | Fact   | Permission denied logs warn not error.                                                     |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`                      | Fact   | Failure logs error with exception attached and still propagates.                           |
| `AuditLogGetsExactlyOneLinePerCallAsync`                                            | Fact   | Audit log gets exactly one line per call.                                                  |
| `ReadsAndFailuresPublishNothingAsync`                                               | Fact   | Reads and failures publish nothing.                                                        |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`                               | Fact   | Catalogue registers unique pascal case no underscore names.                                |
| `PermissionDeniedMessageResolvesForFrenchCultureAsync`                              | Fact   | Permission denied message resolves for french culture.                                     |

## Entity analysis model activation rule override query

### EntityAnalysisModelActivationRuleOverrideQueryServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelActivationRuleOverrideQuery.EntityAnalysisModelActivationRuleOverrideQueryServiceTests` — 22 tests. Category: Service. Collection: Database.

| Test                                                       | Kind   | Verifies                                                      |
|------------------------------------------------------------|--------|---------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync` | Theory | Create with null or blank user name throws not authenticated. |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`  | Fact   | Create with user having no tenant throws not authenticated.   |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`         | Fact   | Create with unknown user throws not authenticated.            |
| `GetThrowsForbiddenWhenPermissionMissingAsync`             | Fact   | Get throws forbidden when permission missing.                 |
| `GetReturnsSuppressedRuleWithExactFieldMappingAsync`       | Fact   | Get returns suppressed rule with exact field mapping.         |
| `GetReturnsRuleUnsuppressedWhenNoOverrideRowExistsAsync`   | Fact   | Get returns rule unsuppressed when no override row exists.    |
| `GetOverrideWithNoExpiryIsActiveWithNullExpiryAsync`       | Fact   | Get override with no expiry is active with null expiry.       |
| `GetIgnoresExpiredOverrideAsync`                           | Fact   | Get ignores expired override.                                 |
| `GetIgnoresDeletedOverrideAsync`                           | Fact   | Get ignores deleted override.                                 |
| `GetIgnoresOverrideForADifferentKeyValueAsync`             | Fact   | Get ignores override for a different key value.               |
| `GetReturnsEmptyForUnknownModelGuidAsync`                  | Fact   | Get returns empty for unknown model guid.                     |
| `GetReturnsEmptyForNullKeyAndValueAsync`                   | Fact   | Get returns empty for null key and value.                     |
| `GetReturnsEmptyWhenKeyIsNotAnOverrideEnabledXpathAsync`   | Fact   | Get returns empty when key is not an override enabled xpath.  |
| `GetReturnsEmptyWhenRuleHasOverrideDisabledAsync`          | Fact   | Get returns empty when rule has override disabled.            |
| `TenantBDataIsInvisibleToTenantAAsync`                     | Fact   | Tenant b data is invisible to tenant a.                       |
| `TenantADataIsInvisibleToTenantBAsync`                     | Fact   | Tenant a data is invisible to tenant b.                       |
| `EachTenantSeesOnlyItsOwnModelWhenBothExistAsync`          | Fact   | Each tenant sees only its own model when both exist.          |
| `PreCancelledTokenThrowsOperationCanceledAsync`            | Fact   | Pre cancelled token throws operation canceled.                |
| `PermissionDeniedLogsWarnNotErrorAsync`                    | Fact   | Permission denied logs warn not error.                        |
| `AuditLogGetsExactlyOneLineAsync`                          | Fact   | Audit log gets exactly one line.                              |
| `ReadsAndFailuresPublishNothingAsync`                      | Fact   | Reads and failures publish nothing.                           |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`      | Fact   | Catalogue registers unique pascal case no underscore names.   |

## Entity analysis model backtest

### EntityAnalysisModelBacktestServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestServiceTests` — 24 tests. Category:
Service. Collection: Database.

| Test                                                                              | Kind    | Verifies                                                                                                                                                                |
|-----------------------------------------------------------------------------------|---------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AnActivationRuleIsCountedAgainstATagClassOfArchivedTransactionsAsync`            | Fact    | An activation rule is counted against a tag class of archived transactions.                                                                                             |
| `ADeletedTagNoLongerCountsAsync`                                                  | Fact    | A deleted tag no longer counts.                                                                                                                                         |
| `TheFilterBuilderChoosesTheTransactionsAsync`                                     | Fact    | The filter builder chooses the transactions.                                                                                                                            |
| `TheRangeAndLimitChooseTheNewestTransactionsInRangeAsync`                         | Fact    | The range and limit choose the newest transactions in range.                                                                                                            |
| `WithoutAClassOnlyFiringIsCountedAsync`                                           | Fact    | Without a class only firing is counted.                                                                                                                                 |
| `AReprocessingRuleRunsAsAGatewayRuleInReprocessingModeAsync`                      | Fact    | A reprocessing rule runs as a gateway rule in reprocessing mode.                                                                                                        |
| `AnInvalidRequestComesBackAsErrorsWithTheirPartAsync`                             | Fact    | An invalid request comes back as errors with their part.                                                                                                                |
| `TheMessagesOfAnInvalidRequestComeFromTheResourcesInTheCallersLanguageAsync`      | Fact    | The messages of an invalid request come from the resources in the callers language.                                                                                     |
| `AModelWithTheMostUncompletedBacktestsRefusesAnotherUntilOneIsStoppedAsync`       | Fact    | A model with the most uncompleted backtests refuses another until one is stopped.                                                                                       |
| `TheRefusalOfAnotherBacktestIsWordedByTheResourcesInTheCallersLanguageAsync`      | Fact    | The refusal of another backtest is worded by the resources in the callers language.                                                                                     |
| `TheFieldsIncludeTheModelsTagsForTheClassOnlyAsync`                               | Fact    | The fields include the models tags for the class only.                                                                                                                  |
| `ASubmittedBacktestIsListedAndCanBeStoppedBeforeItStartsAsync`                    | Fact    | A submitted backtest is listed and can be stopped before it starts.                                                                                                     |
| `ABacktestThreadRunsASubmittedBacktestToTheSameCountsAsync`                       | Fact    | A backtest thread runs a submitted backtest to the same counts.                                                                                                         |
| `WithAReportConnectionTheArchiveIsReadThroughItAndTheCountsAreTheSameAsync`       | Fact    | With a report connection the archive is read through it and the counts are the same.                                                                                    |
| `TheArchiveIsReadOnlyThroughTheReportConnectionWhenOneIsSetAsync`                 | Fact    | The archive is read only through the report connection when one is set.                                                                                                 |
| `ABacktestThreadReadsTheArchiveThroughTheReportConnectionAsync`                   | Fact    | A backtest thread reads the archive through the report connection.                                                                                                      |
| `AnExplanationSaysWhyATransactionWasCountedAsync`                                 | Fact    | An explanation says why a transaction was counted.                                                                                                                      |
| `AnotherTenantsModelIsNotFoundAndNoPermissionIsForbiddenAsync`                    | Fact    | Another tenants model is not found and no permission is forbidden.                                                                                                      |
| `EveryOperationIsCatalogued`                                                      | Fact    | Every operation is catalogued.                                                                                                                                          |
| `ATuningSweepReturnsOneConfusionMatrixPerCandidateThresholdAsync`                 | Service | Each distinct candidate threshold gets its own confusion matrix with precision and recall.                                                                              |
| `ATuningSweepRefusesAMissingPlaceholderBadCandidatesAndTooManyAsync`              | Service | A missing placeholder, a non-numeric candidate, no candidates and more than 12 are refused with codes.                                                                  |
| `AResultThatWaitsAnswersWhenTheBacktestEndsAndOtherwiseSaysItIsStillPendingAsync` | Fact    | A result that waits answers when the backtest ends and otherwise says it is still pending.                                                                              |
| `EveryChartIsDrawnFromTheStoredResultOfTheCallersOwnBacktestAsync`                | Fact    | The funnel, confusion matrix, rates and tags charts are drawn from the result stored against the caller's own backtest, with its tags and rates.                        |
| `AChartIsNotDrawnWithoutAResultADrawableFigureThePermissionOrTheTenantAsync`      | Fact    | A backtest without a result, a confusion matrix without a class and another tenant's backtest are not found, and a caller without the backtest permission is forbidden. |

## Entity analysis model dependency

### EntityAnalysisModelDependencyServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelDependency.EntityAnalysisModelDependencyServiceTests` — 6 tests. Category:
Service. Collection: Database.

| Test                                                            | Kind | Verifies                                                           |
|-----------------------------------------------------------------|------|--------------------------------------------------------------------|
| `AFieldsDependentsIncludeWhatUsesItThroughAnotherEntityAsync`   | Fact | A fields dependents include what uses it through another entity.   |
| `AnEntityNothingUsesHasNoDependentsAndCanBeDeletedAsync`        | Fact | An entity nothing uses has no dependents and can be deleted.       |
| `AnActivationRulesDependenciesResolveToTheEntitiesItNamesAsync` | Fact | An activation rules dependencies resolve to the entities it names. |
| `IssuesFindDanglingNamesAndUnusedEntitiesAsync`                 | Fact | Issues find dangling names and unused entities.                    |
| `AnUnknownKindOrIdComesBackAsAnErrorAsync`                      | Fact | An unknown kind or id comes back as an error.                      |
| `AnotherTenantsModelIsNotFoundAndNoPermissionIsForbiddenAsync`  | Fact | Another tenants model is not found and no permission is forbidden. |

## Entity analysis model history simulation

### EntityAnalysisModelHistorySimulationServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelHistorySimulation.EntityAnalysisModelHistorySimulationServiceTests` — 5
tests. Category: Service. Collection: Database.

| Test                                                                       | Kind   | Verifies                                                                                |
|----------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------|
| `ASearchKeyStoredAsATokenFindsAFieldTypedWithASpaceAndARawOneDoesNotAsync` | Fact   | A search key stored as a token finds a field typed with a space and a raw one does not. |
| `TheAggregationOverCachedHistoryMatchesTheEngineAsync`                     | Theory | The aggregation over cached history matches the engine.                                 |
| `WithoutACacheTheSimulationSaysWhyAsync`                                   | Fact   | Without a cache the simulation says why.                                                |
| `ARuleThatDoesNotSearchAndAnUnsetSearchKeyAreRefusedAsync`                 | Fact   | A rule that does not search and an unset search key are refused.                        |
| `ATtlCounterIsReadForTheContextsDataValueAsync`                            | Fact   | A ttl counter is read for the contexts data value.                                      |
| `TheCatalogueListsTheHistoryOperations`                                    | Fact   | The catalogue lists the history operations.                                             |

## Entity analysis model integrity

### EntityAnalysisModelIntegrityServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityServiceTests` — 10 tests. Category:
Service. Collection: Database.

| Test                                                           | Kind | Verifies                                                           |
|----------------------------------------------------------------|------|--------------------------------------------------------------------|
| `TheCheckFindsTheModelsProblemsErrorsFirstAsync`               | Fact | The check finds the models problems errors first.                  |
| `ARecordedSnapshotIsComparedWithTheActiveEntitiesAsync`        | Fact | A recorded snapshot is compared with the active entities.          |
| `UpsertingASnapshotReplacesTheInstancesPreviousOneAsync`       | Fact | Upserting a snapshot replaces the instances previous one.          |
| `AnInProcessEngineIsPreferredToItsOwnSnapshotAsync`            | Fact | An in process engine is preferred to its own snapshot.             |
| `TheGraphCanBeCentredOnAnEntityAsync`                          | Fact | The graph can be centred on an entity.                             |
| `ModelsListTheTenantsModelsAsync`                              | Fact | Models list the tenants models.                                    |
| `AnotherTenantsModelIsNotFoundAndNoPermissionIsForbiddenAsync` | Fact | Another tenants model is not found and no permission is forbidden. |
| `TitlesAndMessagesAreLocalisedWithTheirArgumentsAsync`         | Fact | Titles and messages are localised with their arguments.            |
| `ASoftDeletedModelIsNotFoundByEveryOperationAsync`             | Fact | A soft deleted model is not found by every operation.              |
| `EveryCodeHasADescription`                                     | Fact | Every code has a description.                                      |

## Entity analysis model invocation context

### EntityAnalysisModelInvocationContextServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelInvocationContext.EntityAnalysisModelInvocationContextServiceTests` — 8
tests. Category: Service. Collection: Database.

| Test                                                            | Kind | Verifies                                                            |
|-----------------------------------------------------------------|------|---------------------------------------------------------------------|
| `ABlankContextListsEveryRuleNameWithOnlyDefaultsAsync`          | Fact | A blank context lists every rule name with only defaults.           |
| `RequestJsonIsExtractedWithTheModelsEntryAndReferenceDateAsync` | Fact | Request json is extracted with the models entry and reference date. |
| `UnreadableRequestJsonIsRefusedAsync`                           | Fact | Unreadable request json is refused.                                 |
| `AnArchivedTransactionIsReadBackWithItsValuesAsync`             | Fact | An archived transaction is read back with its values.               |
| `AnotherTenantsArchiveOrAnotherModelsArchiveIsNotFoundAsync`    | Fact | Another tenants archive or another models archive is not found.     |
| `AnOverlayRoundTripsTheContextAndReportsBadNamesAsync`          | Fact | An overlay round trips the context and reports bad names.           |
| `PermissionsFollowTheirPurposeAsync`                            | Fact | Permissions follow their purpose.                                   |
| `TheCatalogueListsTheFourContextOperations`                     | Fact | The catalogue lists the four context operations.                    |

## Entity analysis model override query

### EntityAnalysisModelOverrideQueryServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelOverrideQuery.EntityAnalysisModelOverrideQueryServiceTests` — 29 tests.
Category: Service. Collection: Database.

| Test                                                                      | Kind   | Verifies                                                                          |
|---------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `ValuesListsAValueHeldOnlyByAnActivationRuleOverrideAsync`                | Fact   | Values lists a value held only by an activation rule override.                    |
| `ValuesListsAValueOncePerModelWhenSeveralActivationRulesOverrideItAsync`  | Fact   | Values lists a value once per model when several activation rules override it.    |
| `ValuesReportsForceWhereAnyOverrideOnTheValueIsForceAsync`                | Fact   | Values reports force where any override on the value is force.                    |
| `ValuesExcludesDeletedAndExpiredActivationRuleOverridesAsync`             | Fact   | Values excludes deleted and expired activation rule overrides.                    |
| `KeysListsAnOverrideEnabledKeyThatHoldsNothingYetAsync`                   | Fact   | Keys lists an override enabled key that holds nothing yet.                        |
| `KeysAggregatesValuesOverridesForcedAndRulesAcrossBothTablesAsync`        | Fact   | Keys aggregates values overrides forced and rules across both tables.             |
| `KeysExcludesDeletedAndExpiredOverridesFromItsCountsAsync`                | Fact   | Keys excludes deleted and expired overrides from its counts.                      |
| `KeysNeverReportsAnotherTenantsOverridesAsync`                            | Fact   | Keys never reports another tenants overrides.                                     |
| `KeysReportsTheEarliestExpiryAndTheLatestCreationAsync`                   | Fact   | Keys reports the earliest expiry and the latest creation.                         |
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                | Theory | Create with null or blank user name throws not authenticated.                     |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                 | Fact   | Create with user having no tenant throws not authenticated.                       |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                        | Fact   | Create with unknown user throws not authenticated.                                |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                       | Fact   | Get async throws forbidden when permission missing.                               |
| `GetAsyncMapsSuppressedModelFieldByFieldAsync`                            | Fact   | Get async maps suppressed model field by field.                                   |
| `GetAsyncReportsOverrideWithNullExpiryAsync`                              | Fact   | Get async reports override with null expiry.                                      |
| `GetAsyncReturnsModelWithoutOverrideWhenNoneMatchesAsync`                 | Fact   | Get async returns model without override when none matches.                       |
| `GetAsyncExpiredOrDeletedOverridesAreNotActiveAsync`                      | Fact   | Get async expired or deleted overrides are not active.                            |
| `GetAsyncExcludesDeletedModelsDeletedXpathsAndOverrideDisabledAsync`      | Fact   | Get async excludes deleted models deleted xpaths and override disabled.           |
| `GetAsyncReturnsEmptyWhenNoModelSupportsTheKeyAsync`                      | Fact   | Get async returns empty when no model supports the key.                           |
| `TenantBDataIsInvisibleToTenantAAndViceVersaAsync`                        | Fact   | Tenant b data is invisible to tenant a and vice versa.                            |
| `OverrideOnOtherTenantsModelDoesNotLeakIntoOwnModelAsync`                 | Fact   | Override on other tenants model does not leak into own model.                     |
| `PreCancelledTokenThrowsOperationCanceledAsync`                           | Fact   | Pre cancelled token throws operation canceled.                                    |
| `PermissionDeniedLogsWarnNotErrorAsync`                                   | Fact   | Permission denied logs warn not error.                                            |
| `AuditLogGetsExactlyOneLineAsync`                                         | Fact   | Audit log gets exactly one line.                                                  |
| `ReadsAndFailuresPublishNothingAsync`                                     | Fact   | Reads and failures publish nothing.                                               |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`                     | Fact   | Catalogue registers unique pascal case no underscore names.                       |
| `ValuesListsEachOverrideOnceWhereAModelGuidIsSharedWithADeletedTwinAsync` | Fact   | Values lists each override once where a model guid is shared with a deleted twin. |
| `ValuesExcludesOverridesOfDeletedModelsAsync`                             | Fact   | Values excludes overrides of deleted models.                                      |
| `ValuesKeepsTheSameValueOnceForEachModelThatOverridesItAsync`             | Fact   | Values keeps the same value once for each model that overrides it.                |

## Entity analysis model invoke example

### EntityAnalysisModelInvokeExampleServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelInvokeExample.EntityAnalysisModelInvokeExampleServiceTests` — 13 tests. Category: Service.
Collection: Database.

| Test                                                              | Kind   | Verifies                                                              |
|-------------------------------------------------------------------|--------|-----------------------------------------------------------------------|
| `CreateWithNoUserThrowsNotAuthenticatedAsync`                     | Theory | Create with no user throws not authenticated.                         |
| `EveryOperationIsForbiddenWithoutPermission97Async`               | Fact   | Every operation is forbidden without permission97.                    |
| `AnotherTenantsADeletedAndAnUnknownModelAreNotFoundAsync`         | Fact   | Another tenants a deleted and an unknown model are not found.         |
| `TheJsonExampleHoldsTheActiveRequestXPathsAndDirectSettingsAsync` | Fact   | The JSON example holds the active request XPaths and direct settings. |
| `TheXmlModelGivesAnXmlExampleAsync`                               | Fact   | The XML model gives an XML example.                                   |
| `RelayingWhileTheProxyIsOffIsNotFoundAndSendsNothingAsync`        | Fact   | Relaying while the proxy is off is not found and sends nothing.       |
| `TheProxyWithNoUsableStubSaysItIsNotConfiguredAsync`              | Theory | The proxy with no usable stub says it is not configured.              |
| `TheRelayPostsTheBodyToTheStubWithOnlyTheAllowedHeadersAsync`     | Fact   | The relay posts the body to the stub with only the allowed headers.   |
| `TheAsyncRelayAddsAsyncAndSendsTheSessionTokenAsBearerAsync`      | Fact   | The async relay adds async and sends the session token as bearer.     |
| `TheCallbackRelayGetsTheEntryWithATenSecondTimeoutAsync`          | Fact   | The callback relay gets the entry with a ten second timeout.          |
| `ARequestThatCannotBeSentAsAHeaderOrHasNoBodyIsRefusedAsync`      | Theory | A request that cannot be sent as a header or has no body is refused.  |
| `PreCancelledTokenThrowsOperationCanceledAndSendsNothingAsync`    | Fact   | A pre-cancelled token throws and sends nothing.                       |
| `Permission97ExistsAndEveryAdministratorRoleHoldsItAsync`         | Fact   | Permission97 exists and every administrator role holds it.            |

### InvokeExampleBuilderTests

`Jube.Test.Service.Query.EntityAnalysisModelInvokeExample.InvokeExampleBuilderTests` — 10 tests. Category: Unit.

| Test                                                        | Kind   | Verifies                                                                  |
|-------------------------------------------------------------|--------|---------------------------------------------------------------------------|
| `TheEntryIdAndReferenceDateArePlacedAtTheirPaths`           | Fact   | The entry id and reference date are placed at their paths.                |
| `TheDefaultValueIsUsedWhereSetAndASensibleValueOtherwise`   | Theory | The default value is used where set and a sensible value otherwise.       |
| `NestedQuotedAndIndexedJsonPathsAreBuiltBackIntoADocument`  | Fact   | Nested quoted and indexed JSON paths are built back into a document.      |
| `AJsonPathThatCannotBeTurnedBackIsListedAsCouldNotPlace`    | Theory | A JSON path that cannot be turned back is listed as could not place.      |
| `APathThroughAValueIsCouldNotPlaceAndTheSamePathTwiceIsNot` | Fact   | A path through a value is could not place and the same path twice is not. |
| `TheXmlExampleResolvesEveryPathTheWayTheEngineReadsIt`      | Fact   | The XML example resolves every path the way the engine reads it.          |
| `AnAttributeListedAfterItsElementsValueIsStillPlaced`       | Fact   | An attribute listed after its element's value is still placed.            |
| `AnXPathThatCannotBeTurnedBackIsListedAsCouldNotPlace`      | Theory | An XPath that cannot be turned back is listed as could not place.         |
| `AnExampleLargerThanTheLimitIsWrittenCompactly`             | Fact   | An example larger than the limit is written compactly.                    |
| `AModelWithNoPathsStillGivesADocument`                      | Fact   | A model with no paths still gives a document.                             |

### InvokeExampleRelayTests

`Jube.Test.Service.Query.EntityAnalysisModelInvokeExample.InvokeExampleRelayTests` — 5 tests. Category: Unit.

| Test                                                     | Kind | Verifies                                                    |
|----------------------------------------------------------|------|-------------------------------------------------------------|
| `TheStatusHeadersAndBodyAreReturnedWithoutCookiesAsync`  | Fact | The status headers and body are returned without cookies.   |
| `AResponseOverTheCapIsCutShortAndSaysSoAsync`            | Fact | A response over the cap is cut short and says so.           |
| `AnAddressThatDoesNotAnswerInTimeIsATimeOutAsync`        | Fact | An address that does not answer in time is a time out.      |
| `AnUnreachableAddressSaysSoWithoutTheExceptionTextAsync` | Fact | An unreachable address says so without the exception text.  |
| `ACancellationByTheCallerIsNotReportedAsATimeOutAsync`   | Fact | A cancellation by the caller is not reported as a time out. |

### InvokeExamplePathTests

`Jube.Test.Service.Query.EntityAnalysisModelInvokeExample.InvokeExamplePathTests` — 6 tests. Category: Unit.

| Test                                               | Kind   | Verifies                                                     |
|----------------------------------------------------|--------|--------------------------------------------------------------|
| `AJsonPathIsReadAsItsNamedSteps`                   | Theory | A JSON path is read as its named steps.                      |
| `AJsonIndexIsAStepOfItsOwn`                        | Fact   | A JSON index is a step of its own.                           |
| `AJsonPathThatCannotBeWrittenIsRefused`            | Theory | A JSON path that cannot be written is refused.               |
| `TheArrayIndexAndStepLimitsAreInclusive`           | Fact   | The array index and step limits are inclusive.               |
| `AnXPathIsReadAsElementsIndexesAndAFinalAttribute` | Fact   | An XPath is read as elements, indexes and a final attribute. |
| `AnXPathThatCannotBeWrittenIsRefused`              | Theory | An XPath that cannot be written is refused.                  |

### EntityAnalysisModelInvokeExampleRelayRequestDtoValidatorTests

`Jube.Test.Validations.EntityAnalysisModelInvokeExampleRelayRequestDtoValidatorTests` — 5 tests. Category: Unit.

| Test                                           | Kind   | Verifies                                           |
|------------------------------------------------|--------|----------------------------------------------------|
| `ABodyWithNoKeyOrAPrintableKeyIsAcceptedAsync` | Theory | A body with no key or a printable key is accepted. |
| `AnEmptyBodyIsRequiredAsync`                   | Fact   | An empty body is refused.                          |
| `TheBodyLimitIsCountedInBytesAsync`            | Fact   | The body limit is counted in bytes.                |
| `AKeyThatCannotBeAHeaderValueIsRefusedAsync`   | Theory | A key that cannot be a header value is refused.    |
| `TheKeyLengthLimitIsInclusiveAsync`            | Fact   | The key length limit is inclusive.                 |

## Entity analysis model sample

### EntityAnalysisModelSampleServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelSample.EntityAnalysisModelSampleServiceTests` — 34 tests. Category: Service.
Collection: Database.

| Test                                                                                       | Kind   | Verifies                                                                                                |
|--------------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                                 | Theory | Create with null or blank user name throws not authenticated.                                           |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                                  | Fact   | Create with user having no tenant throws not authenticated.                                             |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                         | Fact   | Create with unknown user throws not authenticated.                                                      |
| `ExecuteThrowsForbiddenWhenPermissionMissingAndWritesNoAuditRowAsync`                      | Fact   | Execute throws forbidden when permission missing and writes no audit row.                               |
| `ExecuteThrowsForbiddenForUserWithoutAnyPermissionAsync`                                   | Fact   | Execute throws forbidden for user without any permission.                                               |
| `PermissionDeniedLogsWarnNotErrorAsync`                                                    | Fact   | Permission denied logs warn not error.                                                                  |
| `PermissionIsCheckedBeforeValidationAsync`                                                 | Fact   | Permission is checked before validation.                                                                |
| `ExecuteThrowsDtoValidationExceptionWithLegacyMessagesAndWritesNoAuditRowAsync`            | Theory | Execute throws dto validation exception with legacy messages and writes no audit row.                   |
| `SampleBoundariesZeroAndOneAreValidAsync`                                                  | Fact   | Sample boundaries zero and one are valid.                                                               |
| `ExecuteThrowsNotFoundForUnknownModelGuidAsync`                                            | Fact   | Execute throws not found for unknown model guid.                                                        |
| `ExecuteThrowsNotFoundForSoftDeletedModelAsync`                                            | Fact   | Execute throws not found for soft deleted model.                                                        |
| `TenantBCannotSampleTenantAModelAndViceVersaAndNoAuditRowIsWrittenAsync`                   | Fact   | Tenant b cannot sample tenant a model and vice versa and no audit row is written.                       |
| `CsvContainsHeaderAndTypeCoercedRowForStringIntFloatDateBooleanAsync`                      | Fact   | Csv contains header and type coerced row for string int float date boolean.                             |
| `CsvQuotesAndEscapesEmbeddedQuotesAndCommasInStringsAsync`                                 | Fact   | Csv quotes and escapes embedded quotes and commas in strings.                                           |
| `CsvUsesLegacyDefaultsForMissingPayloadFieldsAsync`                                        | Fact   | Csv uses legacy defaults for missing payload fields.                                                    |
| `CsvFallsBackToZeroOrEmptyStringWhenCoercionFailsAndLogsInfoAsync`                         | Fact   | Csv falls back to zero or empty string when coercion fails and logs info.                               |
| `CsvTreatsBooleanFalseAsOneBecauseLegacyDoesNotInspectTheValueAsync`                       | Fact   | Csv treats boolean false as one because legacy does not inspect the value.                              |
| `CsvHandlesCurrencyAndDoubleAliasDataTypesSixAndSevenAsync`                                | Fact   | Csv handles currency and double alias data types six and seven.                                         |
| `CsvIncludesOneLinePerSampledRowAndHonoursTheDateWindowAsync`                              | Fact   | Csv includes one line per sampled row and honours the date window.                                      |
| `AFieldWhoseJsonPathIsACatastrophicRegexFilterIsCutShortAndTheCellIsTheDefaultAsync`       | Fact   | A field whose json path is a catastrophic regex filter is cut short and the cell is the default.        |
| `ASampleLargerThanTheByteLimitIsRefusedWithNoFileAndAnErrorAuditRowAsync`                  | Fact   | A sample larger than the byte limit is refused with no file and an error audit row.                     |
| `SampleZeroReturnsHeaderOnlyAsync`                                                         | Fact   | Sample zero returns header only.                                                                        |
| `CsvOnlyContainsArchiveRowsOfTheRequestedModelAsync`                                       | Fact   | Csv only contains archive rows of the requested model.                                                  |
| `FileNameFollowsSampleModelIdTimestampPatternAsync`                                        | Fact   | File name follows sample model id timestamp pattern.                                                    |
| `SuccessWritesOneExecutionLogRowWithRowCountAndParametersAsync`                            | Fact   | Success writes one execution log row with row count and parameters.                                     |
| `SuccessWithZeroRowsStillWritesAuditRowWithRowCountZeroAsync`                              | Fact   | Success with zero rows still writes audit row with row count zero.                                      |
| `FailureWritesAuditRowInErrorWithStackAndPropagatesAsync`                                  | Fact   | Failure writes audit row in error with stack and propagates.                                            |
| `ReportConnectionStringTakesPrecedenceOverConnectionStringAsync`                           | Fact   | Report connection string takes precedence over connection string.                                       |
| `PreCancelledTokenThrowsOperationCanceledAndWritesNoAuditRowAsync`                         | Fact   | Pre cancelled token throws operation canceled and writes no audit row.                                  |
| `ExactlyOneAuditLogLineOnSuccessAsync`                                                     | Fact   | Exactly one audit log line on success.                                                                  |
| `ReadPublishesNoChangeEventOnSuccessOrFailureAsync`                                        | Fact   | Read publishes no change event on success or failure.                                                   |
| `ExecuteIsDeclaredAsAnIdempotentReadServiceOperationNamedEntityAnalysisModelSampleExecute` | Fact   | Execute is declared as an idempotent read service operation named entity analysis model sample execute. |
| `ASampleOfMoreThanOneHundredThousandRowsIsRefusedAndNeverCutShortAsync`                    | Fact   | A sample of more than one hundred thousand rows is refused and never cut short.                         |
| `ASampleOfExactlyOneHundredThousandRowsIsServedWholeAsync`                                 | Fact   | A sample of exactly one hundred thousand rows is served whole.                                          |

## Entity analysis model synchronisation node status entries

### EntityAnalysisModelSynchronisationNodeStatusEntriesServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelSynchronisationNodeStatusEntries.EntityAnalysisModelSynchronisationNodeStatusEntriesServiceTests` — 20 tests. Category: Service. Collection: Database.

| Test                                                                       | Kind   | Verifies                                                                          |
|----------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                 | Theory | Create with null or blank user name throws not authenticated.                     |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                  | Fact   | Create with user having no tenant throws not authenticated.                       |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                         | Fact   | Create with unknown user throws not authenticated.                                |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                        | Fact   | Get async throws forbidden when permission missing.                               |
| `GetAsyncMapsEveryFieldAndComputesFlagsAsync`                              | Fact   | Get async maps every field and computes flags.                                    |
| `GetAsyncExcludesEntriesWithHeartbeatOlderThanOneHourAsync`                | Fact   | Get async excludes entries with heartbeat older than one hour.                    |
| `GetAsyncListsTheNodesOfATenantThatHasNeverScheduledASynchronisationAsync` | Fact   | Get async lists the nodes of a tenant that has never scheduled a synchronisation. |
| `GetAsyncReturnsEmptyListWhenScheduleExistsButNoRecentHeartbeatsAsync`     | Fact   | Get async returns empty list when schedule exists but no recent heartbeats.       |
| `TenantsOnlySeeTheirOwnNodeStatusEntriesAsync`                             | Fact   | Tenants only see their own node status entries.                                   |
| `ScheduleOfAnotherTenantDoesNotInfluencePendingFlagAsync`                  | Fact   | Schedule of another tenant does not influence pending flag.                       |
| `PreCancelledTokenThrowsOperationCanceledAsync`                            | Fact   | Pre cancelled token throws operation canceled.                                    |
| `PermissionDeniedLogsWarnNotErrorAsync`                                    | Fact   | Permission denied logs warn not error.                                            |
| `WithGatesDisabledHappyPathRecordsNothingAsync`                            | Fact   | With gates disabled happy path records nothing.                                   |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`             | Fact   | Failure logs error with exception attached and still propagates.                  |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                                  | Fact   | Each call emits one span with outcome tag.                                        |
| `EachCallRecordsOneDurationMeasurementAsync`                               | Fact   | Each call records one duration measurement.                                       |
| `AuditLogGetsExactlyOneLineAsync`                                          | Fact   | Audit log gets exactly one line.                                                  |
| `ReadsAndFailuresPublishNothingAsync`                                      | Fact   | Reads and failures publish nothing.                                               |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`                      | Fact   | Catalogue registers unique pascal case no underscore names.                       |
| `PermissionDeniedMessageResolvesForFrenchCultureAsync`                     | Fact   | Permission denied message resolves for french culture.                            |

## Entity analysis model time window

### EntityAnalysisModelTimeWindowServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelTimeWindow.EntityAnalysisModelTimeWindowServiceTests` — 7 tests. Category:
Service. Collection: Database.

| Test                                                          | Kind | Verifies                                                          |
|---------------------------------------------------------------|------|-------------------------------------------------------------------|
| `ACalendarWindowEndsAtTheReferenceDateAsync`                  | Fact | A calendar window ends at the reference date.                     |
| `ADateWithoutAKindIsTakenAsUtcAsync`                          | Fact | A date without a kind is taken as utc.                            |
| `AnAbstractionRuleWindowIsShortenedToTheSearchKeysTtlAsync`   | Fact | An abstraction rule window is shortened to the search keys ttl.   |
| `TtlCounterWindowsFollowTheCountersSettingsAsync`             | Fact | Ttl counter windows follow the counters settings.                 |
| `InvalidInputComesBackAsErrorsAsync`                          | Fact | Invalid input comes back as errors.                               |
| `TheIntervalsListEveryKindAsync`                              | Fact | The intervals list every kind.                                    |
| `AnotherTenantsRuleIsNotFoundAndNoPermissionIsForbiddenAsync` | Fact | Another tenants rule is not found and no permission is forbidden. |

## Entity analysis potential multi part string names

### EntityAnalysisPotentialMultiPartStringNamesServiceTests

`Jube.Test.Service.Query.EntityAnalysisPotentialMultiPartStringNames.EntityAnalysisPotentialMultiPartStringNamesServiceTests` — 20 tests. Category: Service. Collection: Database.

| Test                                                                                | Kind   | Verifies                                                                                  |
|-------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                          | Theory | Create with null or blank user name throws not authenticated.                             |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                           | Fact   | Create with user having no tenant throws not authenticated.                               |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                  | Fact   | Create with unknown user throws not authenticated.                                        |
| `BothOverloadsThrowForbiddenWhenPermissionMissingAsync`                             | Fact   | Both overloads throw forbidden when permission missing.                                   |
| `AnyOneOfTheFourPermissionsIsSufficientAsync`                                       | Theory | Any one of the four permissions is sufficient.                                            |
| `UnrelatedPermissionAloneIsForbiddenAsync`                                          | Fact   | Unrelated permission alone is forbidden.                                                  |
| `ReturnsStringXpathsAndStringInlineFunctionsSortedAndDistinctForBothOverloadsAsync` | Fact   | Returns string xpaths and string inline functions sorted and distinct for both overloads. |
| `InactiveXpathsAndFunctionsAreNotListedAndReactivationListsThemAgainAsync`          | Fact   | Inactive xpaths and functions are not listed and reactivation lists them again.           |
| `ExcludesNonStringDeletedAndOtherModelRowsAsync`                                    | Fact   | Excludes non string deleted and other model rows.                                         |
| `EmptyResultForModelWithNoRowsAndForUnknownModelAsync`                              | Fact   | Empty result for model with no rows and for unknown model.                                |
| `TenantBModelIsInvisibleToTenantAAndViceVersaForBothOverloadsAsync`                 | Fact   | Tenant b model is invisible to tenant a and vice versa for both overloads.                |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                     | Fact   | Pre cancelled token throws operation canceled.                                            |
| `PermissionDeniedLogsWarnNotErrorAsync`                                             | Fact   | Permission denied logs warn not error.                                                    |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`                      | Fact   | Failure logs error with exception attached and still propagates.                          |
| `EachCallEmitsOneSpanWithOutcomeTagAndExactlyOneAuditLineAsync`                     | Fact   | Each call emits one span with outcome tag and exactly one audit line.                     |
| `ReadsAndFailuresPublishNothingAsync`                                               | Fact   | Reads and failures publish nothing.                                                       |
| `CatalogueRegistersBothUniqueToolNames`                                             | Fact   | Catalogue registers both unique tool names.                                               |
| `TheStringPropertiesOfAnActiveInlineScriptAreListedForBothOverloadsAsync`           | Fact   | The string properties of an active inline script are listed for both overloads.           |
| `ThePropertiesOfAnInactiveInlineScriptAreNotListedAsync`                            | Fact   | The properties of an inactive inline script are not listed.                               |
| `TheStringPropertiesOfAVisualBasicInlineScriptAreListedAsync`                       | Fact   | The string properties of a visual basic inline script are listed.                         |

### ArchiveKeyFieldInlineScriptTests

`Jube.Test.Service.Query.ArchiveKeyFields.ArchiveKeyFieldInlineScriptTests` — 7 tests. Category: Service. Collection: Database.

| Test                                                                             | Kind | Verifies                                                                                  |
|----------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `APropertyOfAnInlineScriptDecoratedWithReportTableIsAnArchiveKeyAsync`           | Fact | A property of an inline script decorated with report table is an archive key.             |
| `EachPropertyOfAnInlineScriptIsAFieldOfItsOwnAsync`                              | Fact | Each property of an inline script is a field of its own.                                  |
| `ACaseKeyOnAReportTablePropertyOfAnInlineScriptResolvesAsync`                    | Fact | A case key on a report table property of an inline script resolves.                       |
| `ACaseKeyOnAPropertyWithoutReportTableIsNotAnArchiveKeyAsync`                    | Fact | A case key on a property without report table is not an archive key.                      |
| `ARequestXPathOfTheSameNameIsTheFieldAndThePropertyIsNotListedTwiceAsync`        | Fact | A request x path of the same name is the field and the property is not listed twice.      |
| `ACaseKeyOnAnInlineFunctionWithReportTableResolvesAsync`                         | Fact | A case key on an inline function with report table resolves.                              |
| `AKeyIsResolvedAcrossTheTenantForAnInlineScriptPropertyAndAnInlineFunctionAsync` | Fact | A key is resolved across the tenant for an inline script property and an inline function. |

## Entity analysis request x path inline script names by string integer float data type

### EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeServiceTests

`Jube.Test.Service.Query.EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataType.EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeServiceTests` — 19 tests. Category: Service. Collection: Database.

| Test                                                                              | Kind   | Verifies                                                                                |
|-----------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                        | Theory | Create with null or blank user name throws not authenticated.                           |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                         | Fact   | Create with user having no tenant throws not authenticated.                             |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                | Fact   | Create with unknown user throws not authenticated.                                      |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                               | Fact   | Get async throws forbidden when permission missing.                                     |
| `AnyOneOfTheFourPermissionsSufficesAsync`                                         | Theory | Any one of the four permissions suffices.                                               |
| `UnrelatedPermissionAloneIsForbiddenAsync`                                        | Fact   | Unrelated permission alone is forbidden.                                                |
| `GetAsyncReturnsXpathsScriptPropertiesAndFunctionsMappedFieldByFieldAsync`        | Fact   | Get async returns xpaths script properties and functions mapped field by field.         |
| `InactiveXpathsScriptsAndFunctionsAreNotListedAndReactivationListsThemAgainAsync` | Fact   | Inactive xpaths scripts and functions are not listed and reactivation lists them again. |
| `GetAsyncReturnsEmptyForModelWithNoFieldsAsync`                                   | Fact   | Get async returns empty for model with no fields.                                       |
| `GetAsyncReturnsEmptyForUnknownModelAsync`                                        | Fact   | Get async returns empty for unknown model.                                              |
| `TenantBDataIsInvisibleToTenantAAndViceVersaAsync`                                | Fact   | Tenant b data is invisible to tenant a and vice versa.                                  |
| `OtherTenantInlineFunctionsDoNotLeakThroughTheUnscopedDataQueryAsync`             | Fact   | Other tenant inline functions do not leak through the unscoped data query.              |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                   | Fact   | Pre cancelled token throws operation canceled.                                          |
| `PermissionDeniedLogsWarnNotErrorAsync`                                           | Fact   | Permission denied logs warn not error.                                                  |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`                    | Fact   | Failure logs error with exception attached and still propagates.                        |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                                         | Fact   | Each call emits one span with outcome tag.                                              |
| `AuditLogGetsExactlyOneLineAsync`                                                 | Fact   | Audit log gets exactly one line.                                                        |
| `ReadsAndFailuresPublishNothingAsync`                                             | Fact   | Reads and failures publish nothing.                                                     |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`                             | Fact   | Catalogue registers unique pascal case no underscore names.                             |

## Entity version history

### EntityVersionHistoryQueryServiceTests

`Jube.Test.Service.Query.EntityVersionHistory.EntityVersionHistoryQueryServiceTests` — 9 tests. Category: Service.
Collection: Database.

| Test                                                                    | Kind   | Verifies                                                                  |
|-------------------------------------------------------------------------|--------|---------------------------------------------------------------------------|
| `TenantRegistry_IdDateRangeAndLatestBehaveCorrectlyAsync`               | Fact   | Tenant registry id date range and latest behave correctly.                |
| `TenantRegistry_NullOrBlankUserNameThrowsNotAuthenticatedAsync`         | Theory | Tenant registry null or blank user name throws not authenticated.         |
| `TenantRegistry_UnknownUserThrowsNotAuthenticatedAsync`                 | Fact   | Tenant registry unknown user throws not authenticated.                    |
| `TenantRegistry_NonLandlordUserIsForbiddenRegardlessOfParentIdAsync`    | Fact   | Tenant registry non landlord user is forbidden regardless of parent id.   |
| `CaseWorkflowStatus_ParentScopingNeverLeaksAnotherParentsVersionsAsync` | Fact   | Case workflow status parent scoping never leaks another parents versions. |
| `CaseWorkflowStatus_NullOrBlankUserNameThrowsNotAuthenticatedAsync`     | Theory | Case workflow status null or blank user name throws not authenticated.    |
| `CaseWorkflowStatus_UnknownUserThrowsNotAuthenticatedAsync`             | Fact   | Case workflow status unknown user throws not authenticated.               |
| `CaseWorkflowStatus_UserWithoutPermissionIsForbiddenAsync`              | Fact   | Case workflow status user without permission is forbidden.                |
| `CaseWorkflowStatus_UserInTenantBCannotReadTenantARowsAsync`            | Fact   | Case workflow status user in tenant b cannot read tenant a rows.          |

### ChecklistVersionHistoryTests

`Jube.Test.Service.Query.EntityVersionHistory.ChecklistVersionHistoryTests` — 7 tests. Category: Service. Collection:
Database.

| Test                                                            | Kind   | Verifies                                                                                                                                     |
|-----------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------|
| `ChecklistHistoryNeverLeaksAnotherChecklistsVersionsAsync`      | Fact   | Each checklist sees only its own earlier states, the latest is the most recent one, and a version can be fetched by id.                      |
| `ChecklistHistoryOfAnotherTenantIsEmptyAsync`                   | Fact   | A user in another tenant gets no versions, no latest, no version by id, and nothing for a date range.                                        |
| `ChecklistHistoryRequiresPermissionNineteenAsync`               | Fact   | A user without permission 19 is refused the checklist history.                                                                               |
| `ItemHistoryHidesBothSqlFieldsWithoutPermissionSixtySevenAsync` | Fact   | Without permission 67 every item history read returns null for ShowSql and ValidateSql, keeps the other fields; with 67 the SQL is returned. |
| `ItemHistoryOfAnotherTenantIsEmptyAsync`                        | Fact   | A user in another tenant gets no item versions, no latest, and no version by id.                                                             |
| `BothHistoryServicesRefuseABlankUserAsync`                      | Theory | A null, empty or whitespace user name is not authenticated for both the checklist and the item history services.                             |
| `BothHistoryServicesRefuseAnUnknownUserAsync`                   | Fact   | A user that resolves to no tenant is not authenticated for both services.                                                                    |

### EntityAnalysisModelReleaseHookVersionHistoryServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelReleaseHookVersionHistory.EntityAnalysisModelReleaseHookVersionHistoryServiceTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                    |
|-----------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `EveryUpdateLeavesTheEarlierStateAsAVersionOldestFirstAndTheLatestIsTheLastAsync` | Fact | Every update leaves the earlier state as a version oldest first and the latest is the last. |
| `WithoutPermission69TheHistoryIsRefusedAsync`                                     | Fact | Without permission69 the history is refused.                                                |
| `AnotherTenantSeesNoVersionsAndCannotFetchOneByIdAsync`                           | Fact | Another tenant sees no versions and cannot fetch one by id.                                 |
| `ABlankUserIsNotAuthenticatedAsync`                                               | Fact | A blank user is not authenticated.                                                          |
| `APreCancelledTokenStopsGetByIdWithOperationCancelledAsync`                       | Fact | A pre cancelled token stops the GetById read with operation cancelled.                      |

## Exhaustive search instance promoted trial instance confusion

### ExhaustiveSearchInstancePromotedTrialInstanceConfusionServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstancePromotedTrialInstanceConfusion.ExhaustiveSearchInstancePromotedTrialInstanceConfusionServiceTests` — 22 tests. Category: Service. Collection: Database.

| Test                                                               | Kind   | Verifies                                                               |
|--------------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`         | Theory | Create with null or blank user name throws not authenticated.          |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`          | Fact   | Create with user having no tenant throws not authenticated.            |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                 | Fact   | Create with unknown user throws not authenticated.                     |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                | Fact   | Get async throws forbidden when permission missing.                    |
| `PermissionDeniedLogsWarnNotErrorAsync`                            | Fact   | Permission denied logs warn not error.                                 |
| `GetAsyncReturnsExactFieldByFieldMappingOfTheQueryAsync`           | Fact   | Get async returns exact field by field mapping of the query.           |
| `GetAsyncAllCountsZeroReturnsZeroRatiosNotNaNAsync`                | Fact   | Get async all counts zero returns zero ratios not na n.                |
| `GetAsyncOnlyTrueNegativesHasZeroDenominatorsForPositiveSideAsync` | Fact   | Get async only true negatives has zero denominators for positive side. |
| `GetAsyncOnlyTruePositivesHasZeroDenominatorsForNegativeSideAsync` | Fact   | Get async only true positives has zero denominators for negative side. |
| `GetAsyncFalseNegativeRatiosUseFalseNegativeCountAsync`            | Fact   | Get async false negative ratios use false negative count.              |
| `GetAsyncIgnoresInactivePromotedTrialInstancesAsync`               | Fact   | Get async ignores inactive promoted trial instances.                   |
| `GetAsyncReturnsAllZeroWhenOnlyInactiveExistsAsync`                | Fact   | Get async returns all zero when only inactive exists.                  |
| `GetAsyncReturnsAllZeroForUnknownSearchInstanceAsync`              | Fact   | Get async returns all zero for unknown search instance.                |
| `TenantBCannotSeeTenantASearchInstanceAsync`                       | Fact   | Tenant b cannot see tenant a search instance.                          |
| `TenantACannotSeeTenantBSearchInstanceAsync`                       | Fact   | Tenant a cannot see tenant b search instance.                          |
| `EachTenantSeesOnlyItsOwnDataAsync`                                | Fact   | Each tenant sees only its own data.                                    |
| `PreCancelledTokenThrowsOperationCanceledAsync`                    | Fact   | Pre cancelled token throws operation canceled.                         |
| `EachCallEmitsOneSpanAndOneDurationMeasurementAsync`               | Fact   | Each call emits one span and one duration measurement.                 |
| `AuditLogGetsExactlyOneLineAsync`                                  | Fact   | Audit log gets exactly one line.                                       |
| `ReadsAndFailuresPublishNothingAsync`                              | Fact   | Reads and failures publish nothing.                                    |
| `GetAsyncDeclaresUniqueReadIdempotentServiceOperation`             | Fact   | Get async declares unique read idempotent service operation.           |
| `PermissionDeniedMessageComesFromResourcesAsync`                   | Fact   | Permission denied message comes from resources.                        |

## Exhaustive search instance promoted trial instance error histogram

### ExhaustiveSearchInstancePromotedTrialInstanceErrorHistogramServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstancePromotedTrialInstanceErrorHistogram.ExhaustiveSearchInstancePromotedTrialInstanceErrorHistogramServiceTests` — 14 tests. Category: Service. Collection: Database.

| Test                                                            | Kind   | Verifies                                                             |
|-----------------------------------------------------------------|--------|----------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`      | Theory | Create with null or blank user name throws not authenticated.        |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`       | Fact   | Create with user having no tenant throws not authenticated.          |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`              | Fact   | Create with unknown user throws not authenticated.                   |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`             | Fact   | Get async throws forbidden when permission missing.                  |
| `GetAsyncReturnsTenBinsWhoseFrequenciesSumToTheErrorCountAsync` | Fact   | Get async returns ten bins whose frequencies sum to the error count. |
| `GetAsyncMapsEveryFieldExactlyFromTheDataLayerQueryAsync`       | Fact   | Get async maps every field exactly from the data layer query.        |
| `GetAsyncUsesOnlyTheActivePromotedTrialInstanceAsync`           | Fact   | Get async uses only the active promoted trial instance.              |
| `GetAsyncForUnknownInstanceReturnsNoFrequencyAsync`             | Fact   | Get async for unknown instance returns no frequency.                 |
| `TenantBInstanceIsInvisibleToTenantAAndViceVersaAsync`          | Fact   | Tenant b instance is invisible to tenant a and vice versa.           |
| `PreCancelledTokenThrowsOperationCanceledAsync`                 | Fact   | Pre cancelled token throws operation canceled.                       |
| `PermissionDeniedLogsWarnNotErrorAsync`                         | Fact   | Permission denied logs warn not error.                               |
| `AuditLogGetsExactlyOneLineAsync`                               | Fact   | Audit log gets exactly one line.                                     |
| `ReadsAndFailuresPublishNothingAsync`                           | Fact   | Reads and failures publish nothing.                                  |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`           | Fact   | Catalogue registers unique pascal case no underscore names.          |

## Exhaustive search instance promoted trial instance learning curve

### ExhaustiveSearchInstancePromotedTrialInstanceLearningCurveServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstancePromotedTrialInstanceLearningCurve.ExhaustiveSearchInstancePromotedTrialInstanceLearningCurveServiceTests` — 17 tests. Category: Service. Collection: Database.

| Test                                                                        | Kind   | Verifies                                                                           |
|-----------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                  | Theory | Create with null or blank user name throws not authenticated.                      |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                   | Fact   | Create with user having no tenant throws not authenticated.                        |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                          | Fact   | Create with unknown user throws not authenticated.                                 |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                         | Fact   | Get async throws forbidden when permission missing.                                |
| `GetAsyncReturnsSeededCurveOrderedByIdWithRoundedScoreAndExactMappingAsync` | Fact   | Get async returns seeded curve ordered by id with rounded score and exact mapping. |
| `GetAsyncOnlyReturnsPointsOfTheRequestedSearchInstanceAsync`                | Fact   | Get async only returns points of the requested search instance.                    |
| `GetAsyncReturnsEmptyForSearchInstanceWithNoPromotedTrialsAsync`            | Fact   | Get async returns empty for search instance with no promoted trials.               |
| `GetAsyncReturnsEmptyForUnknownSearchInstanceIdAsync`                       | Fact   | Get async returns empty for unknown search instance id.                            |
| `TenantBCannotSeeTenantACurveAsync`                                         | Fact   | Tenant b cannot see tenant a curve.                                                |
| `TenantACannotSeeTenantBCurveAsync`                                         | Fact   | Tenant a cannot see tenant b curve.                                                |
| `PreCancelledTokenThrowsOperationCanceledAsync`                             | Fact   | Pre cancelled token throws operation canceled.                                     |
| `PermissionDeniedLogsWarnNotErrorAsync`                                     | Fact   | Permission denied logs warn not error.                                             |
| `FailureLogsErrorWithExceptionAttachedAndPropagatesAsync`                   | Fact   | Failure logs error with exception attached and propagates.                         |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                                   | Fact   | Each call emits one span with outcome tag.                                         |
| `AuditLogGetsExactlyOneLineAsync`                                           | Fact   | Audit log gets exactly one line.                                                   |
| `ReadsAndFailuresPublishNothingAsync`                                       | Fact   | Reads and failures publish nothing.                                                |
| `CatalogueRegistersUniqueToolName`                                          | Fact   | Catalogue registers unique tool name.                                              |

## Exhaustive search instance promoted trial instance predicted actual

### ExhaustiveSearchInstancePromotedTrialInstancePredictedActualServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstancePromotedTrialInstancePredictedActual.ExhaustiveSearchInstancePromotedTrialInstancePredictedActualServiceTests` — 18 tests. Category: Service. Collection: Database.

| Test                                                                   | Kind   | Verifies                                                                      |
|------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`             | Theory | Create with null or blank user name throws not authenticated.                 |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`              | Fact   | Create with user having no tenant throws not authenticated.                   |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                     | Fact   | Create with unknown user throws not authenticated.                            |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                    | Fact   | Get async throws forbidden when permission missing.                           |
| `GetAsyncReturnsSeededRowsMappedFieldByFieldInIdOrderAsync`            | Fact   | Get async returns seeded rows mapped field by field in id order.              |
| `GetAsyncReturnsEmptyForUnknownSearchInstanceAsync`                    | Fact   | Get async returns empty for unknown search instance.                          |
| `GetAsyncReturnsEmptyWhenPromotedTrialIsNotActiveAsync`                | Fact   | Get async returns empty when promoted trial is not active.                    |
| `GetAsyncExcludesSoftDeletedPredictedActualRowsAsync`                  | Fact   | Get async excludes soft deleted predicted actual rows.                        |
| `GetAsyncIgnoresSoftDeletedPromotedTrialAndFallsBackToTheLiveOneAsync` | Fact   | Get async ignores soft deleted promoted trial and falls back to the live one. |
| `GetAsyncOnlyReturnsRowsOfTheMostRecentlyPromotedTrialAsync`           | Fact   | Get async only returns rows of the most recently promoted trial.              |
| `TenantBCannotSeeTenantASearchInstanceAndViceVersaAsync`               | Fact   | Tenant b cannot see tenant a search instance and vice versa.                  |
| `PreCancelledTokenThrowsOperationCanceledAsync`                        | Fact   | Pre cancelled token throws operation canceled.                                |
| `PermissionDeniedLogsWarnNotErrorAsync`                                | Fact   | Permission denied logs warn not error.                                        |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`         | Fact   | Failure logs error with exception attached and still propagates.              |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                              | Fact   | Each call emits one span with outcome tag.                                    |
| `AuditLogGetsExactlyOneLineAsync`                                      | Fact   | Audit log gets exactly one line.                                              |
| `ReadsAndFailuresPublishNothingAsync`                                  | Fact   | Reads and failures publish nothing.                                           |
| `CatalogueRegistersUniqueToolName`                                     | Fact   | Catalogue registers unique tool name.                                         |

## Exhaustive search instance promoted trial instance query

### ExhaustiveSearchInstancePromotedTrialInstanceQueryServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstancePromotedTrialInstanceQuery.ExhaustiveSearchInstancePromotedTrialInstanceQueryServiceTests` — 17 tests. Category: Service. Collection: Database.

| Test                                                                   | Kind   | Verifies                                                                    |
|------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`             | Theory | Create with null or blank user name throws not authenticated.               |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`              | Fact   | Create with user having no tenant throws not authenticated.                 |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                     | Fact   | Create with unknown user throws not authenticated.                          |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                    | Fact   | Get async throws forbidden when permission missing.                         |
| `GetAsyncMapsEveryFieldExactlyAsync`                                   | Fact   | Get async maps every field exactly.                                         |
| `GetAsyncMapsInactiveAsFalseAsync`                                     | Fact   | Get async maps inactive as false.                                           |
| `GetAsyncOrdersByIdDescendingAndFiltersToRequestedSearchInstanceAsync` | Fact   | Get async orders by id descending and filters to requested search instance. |
| `GetAsyncReturnsEmptyForSearchInstanceWithNoPromotedRowsAsync`         | Fact   | Get async returns empty for search instance with no promoted rows.          |
| `GetAsyncReturnsEmptyForUnknownSearchInstanceAsync`                    | Fact   | Get async returns empty for unknown search instance.                        |
| `TenantBDataIsInvisibleToTenantAAsync`                                 | Fact   | Tenant b data is invisible to tenant a.                                     |
| `TenantADataIsInvisibleToTenantBAsync`                                 | Fact   | Tenant a data is invisible to tenant b.                                     |
| `EachTenantSeesOwnDataAsync`                                           | Fact   | Each tenant sees own data.                                                  |
| `PreCancelledTokenThrowsOperationCanceledAsync`                        | Fact   | Pre cancelled token throws operation canceled.                              |
| `PermissionDeniedLogsWarnNotErrorAsync`                                | Fact   | Permission denied logs warn not error.                                      |
| `AuditLogGetsExactlyOneLineAsync`                                      | Fact   | Audit log gets exactly one line.                                            |
| `ReadsAndFailuresPublishNothingAsync`                                  | Fact   | Reads and failures publish nothing.                                         |
| `CatalogueRegistersUniqueToolName`                                     | Fact   | Catalogue registers unique tool name.                                       |

## Exhaustive search instance promoted trial instance roc

### ExhaustiveSearchInstancePromotedTrialInstanceRocServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstancePromotedTrialInstanceRoc.ExhaustiveSearchInstancePromotedTrialInstanceRocServiceTests` — 17 tests. Category: Service. Collection: Database.

| Test                                                            | Kind   | Verifies                                                            |
|-----------------------------------------------------------------|--------|---------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`      | Theory | Create with null or blank user name throws not authenticated.       |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`       | Fact   | Create with user having no tenant throws not authenticated.         |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`              | Fact   | Create with unknown user throws not authenticated.                  |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`             | Fact   | Get async throws forbidden when permission missing.                 |
| `GetAsyncMapsRocPointsFieldByFieldOrderedByIdAsync`             | Fact   | Get async maps roc points field by field ordered by id.             |
| `GetAsyncReturnsEmptyForUnknownSearchInstanceAsync`             | Fact   | Get async returns empty for unknown search instance.                |
| `GetAsyncReturnsEmptyWhenPromotedTrialInstanceIsNotActiveAsync` | Fact   | Get async returns empty when promoted trial instance is not active. |
| `GetAsyncOnlyReturnsPointsOfThePromotedTrialInstanceAsync`      | Fact   | Get async only returns points of the promoted trial instance.       |
| `TenantBCannotSeeTenantARocPointsAsync`                         | Fact   | Tenant b cannot see tenant a roc points.                            |
| `TenantACannotSeeTenantBRocPointsAsync`                         | Fact   | Tenant a cannot see tenant b roc points.                            |
| `PreCancelledTokenThrowsOperationCanceledAsync`                 | Fact   | Pre cancelled token throws operation canceled.                      |
| `PermissionDeniedLogsWarnNotErrorAsync`                         | Fact   | Permission denied logs warn not error.                              |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`  | Fact   | Failure logs error with exception attached and still propagates.    |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                       | Fact   | Each call emits one span with outcome tag.                          |
| `AuditLogGetsExactlyOneLineAsync`                               | Fact   | Audit log gets exactly one line.                                    |
| `ReadsAndFailuresPublishNothingAsync`                           | Fact   | Reads and failures publish nothing.                                 |
| `CatalogueRegistersUniqueToolName`                              | Fact   | Catalogue registers unique tool name.                               |

## Exhaustive search instance promoted trial instance variable prescription

### ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescription.ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionServiceTests` — 22 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                         |
|----------------------------------------------------------------|--------|------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`     | Theory | Create with null or blank user name throws not authenticated.    |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`      | Fact   | Create with user having no tenant throws not authenticated.      |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`             | Fact   | Create with unknown user throws not authenticated.               |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`            | Fact   | Get async throws forbidden when permission missing.              |
| `GetAsyncMapsEveryFieldFromSeededRowsAsync`                    | Fact   | Get async maps every field from seeded rows.                     |
| `MissingPrescriptionAndSensitivityDefaultToZeroAsync`          | Fact   | Missing prescription and sensitivity default to zero.            |
| `ResultsAreOrderedBySensitivityDescendingAsync`                | Fact   | Results are ordered by sensitivity descending.                   |
| `RemovedVariablesAreExcludedButNullRemovedIsIncludedAsync`     | Fact   | Removed variables are excluded but null removed is included.     |
| `UnknownPromotedTrialInstanceReturnsEmptyAsync`                | Fact   | Unknown promoted trial instance returns empty.                   |
| `PromotedTrialInstanceWithNoVariablesReturnsEmptyAsync`        | Fact   | Promoted trial instance with no variables returns empty.         |
| `TenantBPromotedTrialInstanceIsInvisibleToTenantAAsync`        | Fact   | Tenant b promoted trial instance is invisible to tenant a.       |
| `TenantAPromotedTrialInstanceIsInvisibleToTenantBAsync`        | Fact   | Tenant a promoted trial instance is invisible to tenant b.       |
| `EachTenantSeesOnlyItsOwnPromotedTrialInstanceAsync`           | Fact   | Each tenant sees only its own promoted trial instance.           |
| `DataQueryIsTenantScopedIndependentlyOfTheServiceGuardAsync`   | Fact   | Data query is tenant scoped independently of the service guard.  |
| `ForeignTenantAttemptLogsWarnNotErrorAsync`                    | Fact   | Foreign tenant attempt logs warn not error.                      |
| `PreCancelledTokenThrowsOperationCanceledAsync`                | Fact   | Pre cancelled token throws operation canceled.                   |
| `PermissionDeniedLogsWarnNotErrorAsync`                        | Fact   | Permission denied logs warn not error.                           |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync` | Fact   | Failure logs error with exception attached and still propagates. |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                      | Fact   | Each call emits one span with outcome tag.                       |
| `AuditLogGetsExactlyOneLineAsync`                              | Fact   | Audit log gets exactly one line.                                 |
| `ReadsAndFailuresPublishNothingAsync`                          | Fact   | Reads and failures publish nothing.                              |
| `CatalogueRegistersTheUniqueToolName`                          | Fact   | Catalogue registers the unique tool name.                        |

## Exhaustive search instance promotion history

### ExhaustiveSearchInstancePromotionHistoryServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstancePromotionHistory.ExhaustiveSearchInstancePromotionHistoryServiceTests` — 18 tests. Category: Service. Collection: Database.

| Test                                                                     | Kind   | Verifies                                                                       |
|--------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`               | Theory | Create with null or blank user name throws not authenticated.                  |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                | Fact   | Create with user having no tenant throws not authenticated.                    |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                       | Fact   | Create with unknown user throws not authenticated.                             |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                      | Fact   | Get async throws forbidden when permission missing.                            |
| `GetAsyncReturnsThePromotionsInOrderWithExactMappingAndTrialCountsAsync` | Fact   | Get async returns the promotions in order with exact mapping and trial counts. |
| `GetAsyncOmitsDeletedPromotionsAndNeverReturnsTheSerialisedNetworkAsync` | Fact   | Get async omits deleted promotions and never returns the serialised network.   |
| `GetAsyncOnlyReturnsPointsOfTheRequestedSearchInstanceAsync`             | Fact   | Get async only returns points of the requested search instance.                |
| `GetAsyncReturnsEmptyForSearchInstanceWithNoPromotedTrialsAsync`         | Fact   | Get async returns empty for search instance with no promoted trials.           |
| `GetAsyncReturnsEmptyForUnknownSearchInstanceIdAsync`                    | Fact   | Get async returns empty for unknown search instance id.                        |
| `TenantBCannotSeeTenantACurveAsync`                                      | Fact   | Tenant b cannot see tenant a curve.                                            |
| `TenantACannotSeeTenantBCurveAsync`                                      | Fact   | Tenant a cannot see tenant b curve.                                            |
| `PreCancelledTokenThrowsOperationCanceledAsync`                          | Fact   | Pre cancelled token throws operation canceled.                                 |
| `PermissionDeniedLogsWarnNotErrorAsync`                                  | Fact   | Permission denied logs warn not error.                                         |
| `FailureLogsErrorWithExceptionAttachedAndPropagatesAsync`                | Fact   | Failure logs error with exception attached and propagates.                     |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                                | Fact   | Each call emits one span with outcome tag.                                     |
| `AuditLogGetsExactlyOneLineAsync`                                        | Fact   | Audit log gets exactly one line.                                               |
| `ReadsAndFailuresPublishNothingAsync`                                    | Fact   | Reads and failures publish nothing.                                            |
| `CatalogueRegistersUniqueToolName`                                       | Fact   | Catalogue registers unique tool name.                                          |

## Exhaustive search instance trial instance variable

### ExhaustiveSearchInstanceTrialInstanceVariableServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstanceTrialInstanceVariable.ExhaustiveSearchInstanceTrialInstanceVariableServiceTests` — 26 tests. Category: Service. Collection: Database.

| Test                                                             | Kind   | Verifies                                                           |
|------------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`       | Theory | Create with null or blank user name throws not authenticated.      |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`        | Fact   | Create with user having no tenant throws not authenticated.        |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`               | Fact   | Create with unknown user throws not authenticated.                 |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`              | Fact   | Get async throws forbidden when permission missing.                |
| `GetAsyncMapsEveryFieldFromSeededRowsAsync`                      | Fact   | Get async maps every field from seeded rows.                       |
| `EmptyRangeIsTrueWhenMaximumPlusMinimumIsZeroAsync`              | Fact   | Empty range is true when maximum plus minimum is zero.             |
| `NullStatisticsAndTypesMapToZeroAsync`                           | Fact   | Null statistics and types map to zero.                             |
| `ResultsAreOrderedByTrialInstanceVariableSequenceAscendingAsync` | Fact   | Results are ordered by trial instance variable sequence ascending. |
| `RemovedVariablesAreExcludedButNullRemovedIsIncludedAsync`       | Fact   | Removed variables are excluded but null removed is included.       |
| `OnlyTheActivePromotedTrialInstanceIsReturnedAsync`              | Fact   | Only the active promoted trial instance is returned.               |
| `MostRecentlyPromotedActiveTrialInstanceWinsAsync`               | Fact   | Most recently promoted active trial instance wins.                 |
| `UnknownSearchInstanceReturnsEmptyAsync`                         | Fact   | Unknown search instance returns empty.                             |
| `SearchInstanceWithNothingPromotedReturnsEmptyAsync`             | Fact   | Search instance with nothing promoted returns empty.               |
| `PromotedTrialInstanceWithNoVariablesReturnsEmptyAsync`          | Fact   | Promoted trial instance with no variables returns empty.           |
| `TenantBSearchInstanceIsInvisibleToTenantAAsync`                 | Fact   | Tenant b search instance is invisible to tenant a.                 |
| `TenantASearchInstanceIsInvisibleToTenantBAsync`                 | Fact   | Tenant a search instance is invisible to tenant b.                 |
| `EachTenantSeesOnlyItsOwnSearchInstanceAsync`                    | Fact   | Each tenant sees only its own search instance.                     |
| `DataQueryForUserWithNoTenantMatchesNothingAsync`                | Fact   | Data query for user with no tenant matches nothing.                |
| `DataQueryByTrialInstanceIdIsTenantScopedAsync`                  | Fact   | Data query by trial instance id is tenant scoped.                  |
| `PreCancelledTokenThrowsOperationCanceledAsync`                  | Fact   | Pre cancelled token throws operation canceled.                     |
| `PermissionDeniedLogsWarnNotErrorAsync`                          | Fact   | Permission denied logs warn not error.                             |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`   | Fact   | Failure logs error with exception attached and still propagates.   |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                        | Fact   | Each call emits one span with outcome tag.                         |
| `AuditLogGetsExactlyOneLineAsync`                                | Fact   | Audit log gets exactly one line.                                   |
| `ReadsAndFailuresPublishNothingAsync`                            | Fact   | Reads and failures publish nothing.                                |
| `CatalogueRegistersTheUniqueToolName`                            | Fact   | Catalogue registers the unique tool name.                          |

## Exhaustive search instance trial instance variable variance

### ExhaustiveSearchInstanceTrialInstanceVariableVarianceServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstanceTrialInstanceVariableVariance.ExhaustiveSearchInstanceTrialInstanceVariableVarianceServiceTests` — 20 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                         |
|----------------------------------------------------------------|--------|------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`     | Theory | Create with null or blank user name throws not authenticated.    |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`      | Fact   | Create with user having no tenant throws not authenticated.      |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`             | Fact   | Create with unknown user throws not authenticated.               |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`            | Fact   | Get async throws forbidden when permission missing.              |
| `GetAsyncMapsEveryFieldFromSeededRowAsync`                     | Fact   | Get async maps every field from seeded row.                      |
| `GetAsyncOrdersByCorrelationAbsRankAscendingAsync`             | Fact   | Get async orders by correlation abs rank ascending.              |
| `GetAsyncExcludesSoftDeletedCorrelationRowsAsync`              | Fact   | Get async excludes soft deleted correlation rows.                |
| `GetAsyncOnlyReturnsRowsForTheRequestedVariableAsync`          | Fact   | Get async only returns rows for the requested variable.          |
| `GetAsyncReturnsEmptyWhenVariableHasNoCorrelationsAsync`       | Fact   | Get async returns empty when variable has no correlations.       |
| `GetAsyncReturnsEmptyForUnknownVariableIdAsync`                | Fact   | Get async returns empty for unknown variable id.                 |
| `TenantBDataIsInvisibleToTenantAAsync`                         | Fact   | Tenant b data is invisible to tenant a.                          |
| `TenantADataIsInvisibleToTenantBAsync`                         | Fact   | Tenant a data is invisible to tenant b.                          |
| `EachTenantSeesItsOwnDataAsync`                                | Fact   | Each tenant sees its own data.                                   |
| `PreCancelledTokenThrowsOperationCanceledAsync`                | Fact   | Pre cancelled token throws operation canceled.                   |
| `PermissionDeniedLogsWarnNotErrorAsync`                        | Fact   | Permission denied logs warn not error.                           |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync` | Fact   | Failure logs error with exception attached and still propagates. |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                      | Fact   | Each call emits one span with outcome tag.                       |
| `AuditLogGetsExactlyOneLineIncludingReadsAsync`                | Fact   | Audit log gets exactly one line including reads.                 |
| `ReadsAndFailuresPublishNothingAsync`                          | Fact   | Reads and failures publish nothing.                              |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`          | Fact   | Catalogue registers unique pascal case no underscore names.      |

## Exhaustive search instance variable

### ExhaustiveSearchInstanceVariableServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstanceVariable.ExhaustiveSearchInstanceVariableServiceTests` — 28 tests.
Category: Service. Collection: Database.

| Test                                                                              | Kind   | Verifies                                                                               |
|-----------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                        | Theory | Create with null or blank user name throws not authenticated.                          |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                         | Fact   | Create with user having no tenant throws not authenticated.                            |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                | Fact   | Create with unknown user throws not authenticated.                                     |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`                               | Fact   | Get async throws forbidden when permission missing.                                    |
| `GetAsyncMapsEveryFieldFromSeededRowsAsync`                                       | Fact   | Get async maps every field from seeded rows.                                           |
| `NormalisationTypeMapsToDisplayNameAsync`                                         | Theory | Normalisation type maps to display name.                                               |
| `NullStatisticsMapToZeroAndVariableWithoutHistogramHasEmptyBinsAsync`             | Fact   | Null statistics map to zero and variable without histogram has empty bins.             |
| `HistogramsAreAttachedToTheirOwnVariableAsync`                                    | Fact   | Histograms are attached to their own variable.                                         |
| `OtherSearchInstancesVariablesAreNotReturnedAsync`                                | Fact   | Other search instances variables are not returned.                                     |
| `UnknownSearchInstanceReturnsEmptyAsync`                                          | Fact   | Unknown search instance returns empty.                                                 |
| `TenantBSearchInstanceIsInvisibleToTenantAAsync`                                  | Fact   | Tenant b search instance is invisible to tenant a.                                     |
| `TenantASearchInstanceIsInvisibleToTenantBAsync`                                  | Fact   | Tenant a search instance is invisible to tenant b.                                     |
| `EachTenantSeesOnlyItsOwnSearchInstanceAsync`                                     | Fact   | Each tenant sees only its own search instance.                                         |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                   | Fact   | Pre cancelled token throws operation canceled.                                         |
| `PermissionDeniedLogsWarnNotErrorAsync`                                           | Fact   | Permission denied logs warn not error.                                                 |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`                    | Fact   | Failure logs error with exception attached and still propagates.                       |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                                         | Fact   | Each call emits one span with outcome tag.                                             |
| `AuditLogGetsExactlyOneLineAsync`                                                 | Fact   | Audit log gets exactly one line.                                                       |
| `ReadsAndFailuresPublishNothingAsync`                                             | Fact   | Reads and failures publish nothing.                                                    |
| `CatalogueRegistersTheUniqueToolName`                                             | Fact   | Catalogue registers the unique tool name.                                              |
| `ReallocateAsync_PersistsThePrefixedNameAndProcessingTypeAndReturnsTheModelAsync` | Fact   | Reallocate async persists the prefixed name and processing type and returns the model. |
| `ReallocateAsync_PrefixesEveryKnownProcessingTypeAsync`                           | Theory | Reallocate async prefixes every known processing type.                                 |
| `ReallocateAsync_UnknownIdThrowsNotFoundAsync`                                    | Fact   | Reallocate async unknown id throws not found.                                          |
| `ReallocateAsync_ForeignTenantsVariableThrowsNotFoundAndIsUnchangedAsync`         | Fact   | Reallocate async foreign tenants variable throws not found and is unchanged.           |
| `ReallocateAsync_UnsafeNameThrowsValidationFailedAsync`                           | Theory | Reallocate async unsafe name throws validation failed.                                 |
| `ReallocateAsync_UnknownProcessingTypeThrowsValidationFailedAsync`                | Theory | Reallocate async unknown processing type throws validation failed.                     |
| `ReallocateAsync_ThrowsForbiddenWhenPermissionMissingAsync`                       | Fact   | Reallocate async throws forbidden when permission missing.                             |
| `ReallocateAsync_PublishesExactlyOneUpdatedChangeEventAsync`                      | Fact   | Reallocate async publishes exactly one updated change event.                           |

## Exhaustive search instance variable statistics

### ExhaustiveSearchInstanceVariableStatisticsServiceTests

`Jube.Test.Service.Query.ExhaustiveSearchInstanceVariableStatistics.ExhaustiveSearchInstanceVariableStatisticsServiceTests` — 15 tests. Category: Service. Collection: Database.

| Test                                                                                  | Kind   | Verifies                                                                                      |
|---------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                            | Theory | Create with null or blank user name throws not authenticated.                                 |
| `CreateWithTenantlessOrUnknownUserThrowsNotAuthenticatedAsync`                        | Fact   | Create with tenantless or unknown user throws not authenticated.                              |
| `PermissionMissingThrowsForbiddenForBothTheInstanceAndTheSingleVariableCallsAsync`    | Fact   | Permission missing throws forbidden for both the instance and the single variable calls.      |
| `MapsEveryHistogramAndSummaryOfTheVariableAsync`                                      | Fact   | Maps every histogram and summary of the variable.                                             |
| `SingleVariableCallReturnsOnlyThatVariableAndTheInstanceCallReturnsAllAsync`          | Fact   | Single variable call returns only that variable and the instance call returns all.            |
| `VariableFromAnotherInstanceOfTheSameTenantIsNotReturnedAsync`                        | Fact   | Variable from another instance of the same tenant is not returned.                            |
| `TenantsAreIsolatedInBothDirectionsAndForTheSingleVariableCallAsync`                  | Fact   | Tenants are isolated in both directions and for the single variable call.                     |
| `UnknownAndDeletedInstancesAndVariablesAreEmptyAsync`                                 | Fact   | Unknown and deleted instances and variables are empty.                                        |
| `SoftDeletedClassHistogramRowsAreNotReturnedAsync`                                    | Fact   | Soft deleted class histogram rows are not returned.                                           |
| `InstanceWithoutAPromotedTrialHasNoPrescriptionAndOlderInstancesHaveNoClassBinsAsync` | Fact   | Instance without a promoted trial has no prescription and older instances have no class bins. |
| `VariableNotUsedByThePromotedTrialHasNoPrescriptionAsync`                             | Fact   | Variable not used by the promoted trial has no prescription.                                  |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                       | Fact   | Pre cancelled token throws operation canceled.                                                |
| `PermissionDeniedLogsWarnNotErrorAndFailureLogsErrorAsync`                            | Fact   | Permission denied logs warn not error and failure logs error.                                 |
| `EachCallEmitsOneSpanOneAuditLineAndPublishesNothingAsync`                            | Fact   | Each call emits one span one audit line and publishes nothing.                                |
| `CatalogueRegistersTheUniqueToolName`                                                 | Fact   | Catalogue registers the unique tool name.                                                     |

## Icons

### FormModelChildTests

`Jube.Test.Service.Query.FormModel.FormModelChildTests` — 15 tests. Category: Unit.

| Test                                                                                 | Kind   | Verifies                                                                                                |
|--------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------|
| `ReleaseHooksAreACardOnTheModelAndAreApproved`                                       | Fact   | Release hooks are a card on the model, in approval order of the cards, and are approved.                |
| `TheModelOffersItsChildrenInTheGroupsTheMenuUses`                                    | Fact   | The model offers its children in the groups the menu uses.                                              |
| `TheModelDrawsItsCardsInTheOrderTheEngineRunsThem`                                   | Fact   | The model draws its cards in the order the engine runs them.                                            |
| `EveryParentNumbersItsCardsInTensWithNoDuplicateAndKeepsProcessesInItsPlace`         | Theory | Every parent numbers its cards in tens with no duplicate and keeps process bindings in place.           |
| `AReprocessingRuleHasNoChildHubAndItsInstancesListReadCreateAndDeleteButNeverUpdate` | Fact   | A reprocessing rule has no child hub, and its instances list, read, create and delete but never update. |
| `ACaseWorkflowOffersTheKindsThatSitUnderIt`                                          | Fact   | A case workflow offers the kinds that sit under it.                                                     |
| `EveryRecordThatCanHaveAProcessOffersProcessBindingsKeyedToItsGuid`                  | Theory | Every record that can have a process offers process bindings keyed to its guid.                         |
| `EveryChildIsAKnownAreaKeyedToItsParentAndListedByARouteThatExists`                  | Theory | Every child is a known area keyed to its parent and listed by a route that exists.                      |
| `TheHierarchyHasNoCycleAndNoAreaHasTwoParents`                                       | Fact   | The hierarchy has no cycle and no area has two parents.                                                 |
| `TheModelIsTheRootOfTheDeepestChainAndNoChainIsDeeperThanFiveLevels`                 | Fact   | The model is the root of the deepest chain and no chain is deeper than five levels.                     |
| `TheChildLabelsAndHubsAreTranslatedWhenARuleSaysSoAndKeepTheEnglishOtherwise`        | Fact   | The child labels and hubs are translated when a rule says so and keep the English otherwise.            |
| `ACaseEventIsACardOnTheCaseWorkflow`                                                 | Fact   | A case event is a card on the case workflow, with the process as a lookup and no scope field.           |
| `TheModelCarriesApprovalProcesses`                                                   | Fact   | The model carries an Approval processes card with a form of four fields.                                |
| `AFormCarriesItsValidators`                                                          | Fact   | A form carries its validators, listed by the form guid.                                                 |
| `AValidatorDoesNotAskWhichFormItBelongsTo`                                           | Fact   | A validator does not ask which form it belongs to.                                                      |

### FormModelParityWidgetTests

`Jube.Test.Service.Query.FormModel.FormModelParityWidgetTests` — 3 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                     |
|----------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `ARegistryParameterDefaultValueFollowsItsDataType`                   | Fact | A registry parameter default value follows its data type.                    |
| `ARegistryParameterStartsAsAString`                                  | Fact | A registry parameter starts as a string.                                     |
| `AnExhaustiveAnomalyParametersFieldOffersTheVariableReductionChoice` | Fact | An exhaustive anomaly parameters field offers the variable reduction choice. |

### FormModelChecklistTests

`Jube.Test.Service.Query.FormModel.FormModelChecklistTests` — 5 tests. Category: Unit.

| Test                                                           | Kind | Verifies                                                                     |
|----------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `AStatusOffersItsChecklistsAndAChecklistOffersItsItems`        | Fact | A status offers its checklists and a checklist offers its items.             |
| `TheConditionsOfAnItemAreCodeFieldsRevealedByTheirSwitches`    | Fact | The conditions of an item are code fields revealed by their switches.        |
| `TheShowAndValidationSwitchesAreSwitchesThatOpenTheirOwnCards` | Fact | The show and validation switches are switches that open their own cards.     |
| `ThePriorityOfAChecklistAndOfAnItemIsANumberThatOrdersTheList` | Fact | The priority of a checklist and of an item is a number that orders the list. |
| `EveryGroupAnItemFieldUsesIsDeclared`                          | Fact | Every group an item field uses is declared.                                  |

### FormModelModelChildTests

`Jube.Test.Service.Query.FormModel.FormModelModelChildTests` — 6 tests. Category: Unit.

| Test                                                                        | Kind   | Verifies                                                                                    |
|-----------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------|
| `ARequestXPathMemberThatIsNeverStoredIsNotOnTheFormAndKeepsItsWirePosition` | Theory | A request XPath member that is never stored is not on the form and keeps its wire position. |
| `ANewSvirfdEntryNeitherArchivesNorNarratesUntilAsked`                       | Theory | A new Svirfd entry neither archives nor narrates until asked.                               |
| `ActiveComesBeforeLockedOnEveryFormThatHasBoth`                             | Fact   | Active comes before Locked on every form that has both.                                     |
| `OnlineAggregationFollowsTheDecrementFieldsOfATtlCounter`                   | Fact   | Online aggregation follows the decrement fields of a TTL Counter.                           |
| `TheOffsetSwitchAndItsFieldsStandAtTheTopOfSearchAndAggregation`            | Fact   | The Offset switch and its fields stand at the top of Search and Aggregation.                |
| `DeclineAndHoldAreOneOutcomeSoBothCannotBeChosen`                           | Fact   | Decline and Hold are one outcome, so both cannot be chosen.                                 |

### FormModelEditorTests

`Jube.Test.Service.Query.FormModel.FormModelEditorTests` — 26 tests. Category: Unit.

| Test                                                                           | Kind   | Verifies                                                                                                           |
|--------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------|
| `TheDatasourceEditorStandsInForTheSixPropertiesThatMakeUpADatasourceDisplay`   | Fact   | The datasource editor stands in for the six properties that make up a datasource display.                          |
| `TheLegacyKendoDisplayPropertiesAreNoLongerFormFields`                         | Fact   | The legacy kendo display properties are no longer form fields.                                                     |
| `EveryRuleParseTypeEqualsTheParserConstantOfTheSameName`                       | Fact   | Every rule parse type equals the parser constant of the same name.                                                 |
| `TheRuleEditorsReachTheModelWithTheirParseTypeAndRoles`                        | Fact   | The rule editors reach the model with their parse type and roles.                                                  |
| `TheRuleToolsEditorSitsOnTheActivationRuleAndClaimsNoField`                    | Fact   | The rule tools editor sits on the activation rule, names its rule type through the parse type and claims no field. |
| `OnlyTheActivationRuleCarriesTheRuleToolsEditor`                               | Fact   | The activation rule is the only area that carries the rule tools editor.                                           |
| `EveryRuleToolsTypeNamesAModelEntityKindTheDependencyServiceUnderstands`       | Fact   | Every rule tools type names a model entity kind the dependency service understands.                                |
| `ACoderOnlyRuleEditorNamesOnlyTheCoderProperty`                                | Fact   | A coder only rule editor names only the coder property.                                                            |
| `TheCaseFilterEditorClaimsItsSelectAndFilterJson`                              | Fact   | The case filter editor claims its select and filter json.                                                          |
| `TheExhaustiveDatasetEditorClaimsBothDatasetIdsAndOnlyReadsTheSourceAndStatus` | Fact   | The Exhaustive dataset editor claims both dataset ids and only reads the source and status.                        |
| `TheExhaustiveFilterEditorClaimsTheFilterRulesAloneAndReadsTheDataSource`      | Fact   | The Exhaustive filter editor claims the filter rules alone and reads the data source.                              |
| `TheDataSourceAndStatusAnEditorReadsStayOrdinaryFormFields`                    | Fact   | The data source and status an editor reads stay ordinary form fields.                                              |
| `EveryEditorRegistersWithoutAFailure`                                          | Fact   | Every editor registers without a failure.                                                                          |
| `EveryClaimedFieldIsMarkedWithItsEditorAndNoFieldIsClaimedTwice`               | Theory | Every claimed field is marked with its editor and no field is claimed twice.                                       |
| `ABuilderCapableRuleTypeCarriesAllFourRolesAndACoderOnlyTypeJustTheCoder`      | Theory | A builder capable rule type carries all four roles and a coder only type just the coder.                           |
| `AnEditorIsGivenItsContextByTheParentKeyOfItsRecord`                           | Theory | An editor is given its context by the parent key of its record.                                                    |
| `TheAbstractionRuleCarriesTheParametersOfEveryCatalogueFunction`               | Fact   | The abstraction rule carries the parameters of every catalogue function.                                           |
| `OnlyTheAggregationParametersEditorCarriesParameterSets`                       | Fact   | Only the aggregation parameters editor carries parameter sets.                                                     |
| `AFieldLevelEditorAttributeNamesOnlyAComponentTheFormCannotDraw`               | Fact   | A field level editor attribute names only a component the form cannot draw.                                        |
| `EveryFieldEditorIsOneTheRendererKnows`                                        | Theory | Every field editor is one the renderer knows.                                                                      |
| `TheExhaustiveFormDrawsNoDerivedOrApiOnlyProperty`                             | Fact   | The Exhaustive form draws no server built or API only property.                                                    |
| `TheCaseWorkflowFilterFormDrawsNoFilterTokensAndKeepsItsFilterEditor`          | Fact   | The case workflow filter form draws no filter tokens and keeps its filter editor.                                  |
| `NoFieldAnEditorWritesIsReadOnlyBecauseTheFormWouldNeverSendIt`                | Theory | No property an editor writes is read only, so the form sends it.                                                   |
| `TheCaseTemplateEditorClaimsTheHtmlOfADisplayAndAForm`                         | Theory | The case template editor claims the HTML of a display and a form.                                                  |
| `TheCaseSqlCardFollowsIdentityAndLeadsWhatConsumesItsRows`                     | Theory | The case SQL card follows Identity and precedes what draws from its rows.                                          |
| `ABooleanSqlMemberIsDrawnAsASqlBoxWithAnExample`                               | Theory | A boolean SQL member is drawn as an SQL box with an example.                                                       |

### FormModelLocalisationTests

`Jube.Test.Service.Query.FormModel.FormModelLocalisationTests` — 20 tests. Category: Unit.

| Test                                                                        | Kind   | Verifies                                                                                 |
|-----------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `ATranslatedLabelReplacesTheEnglishOneWhereverTheModelShowsText`            | Fact   | A translated label replaces the English one wherever the model shows text.               |
| `AnOptionHelpAndPlaceholderAreTranslatedByTheirOwnKeys`                     | Fact   | An option, help and placeholder are translated by their own keys.                        |
| `AnUntranslatedLabelKeepsTheEnglishFromTheDto`                              | Fact   | An untranslated label keeps the English from the DTO.                                    |
| `LocalisingNeverChangesTheSharedEnglishModel`                               | Fact   | Localising never changes the shared English model.                                       |
| `TheLocalisedModelIsBuiltOncePerCultureAndKeptApartFromOtherCultures`       | Fact   | The localised model is built once per culture and kept apart from other cultures.        |
| `AnUnknownAreaHasNoLocalisedModel`                                          | Fact   | An unknown area has no localised model.                                                  |
| `TheWholeSetHoldsEveryAreaSortedOrdinallyIgnoringCase`                      | Fact   | The whole set holds every area sorted ordinally ignoring case.                           |
| `TheWholeSetIsBuiltOncePerCultureAndTheSameInstanceIsReturned`              | Fact   | The whole set is built once per culture and the same instance is returned.               |
| `TheWholeSetHasADifferentEntityTagForADifferentCulture`                     | Fact   | The whole set has a different entity tag for a different culture.                        |
| `TheWholeSetEntityTagIsAQuotedString`                                       | Fact   | The whole set entity tag is a quoted string.                                             |
| `EveryOptionKeyIsUniqueToItsSetAndMember`                                   | Fact   | Every option key names its enum set and member.                                          |
| `EveryTranslationKeyInTheResourcesNamesALabelTheModelsReallyHave`           | Theory | Every translation key in the resources names a label the models really have.             |
| `TheRealTranslationsReachTheTagModelThroughTheLocalizer`                    | Theory | The real translations reach the tag model through the localizer.                         |
| `AnEnglishRequestGetsTheEnglishLabelsBecauseNoEnglishResourceOverridesThem` | Fact   | An English request gets the English labels because no English resource overrides them.   |
| `ATranslatedDescriptionReplacesTheEnglishOneAndAMissingOneKeepsIt`          | Fact   | A translated description replaces the English one and a missing one keeps it.            |
| `EveryTranslatedTextWasMadeFromTheEnglishItNowHas`                          | Theory | Every translated description or placeholder was made from the English it now has.        |
| `TheUntranslatedTextsAreExactlyThoseInTheBaseline`                          | Theory | The untranslated descriptions and placeholders are exactly those in the baseline.        |
| `ATranslatedPlaceholderReplacesTheEnglishOneAndAFieldWithNoneStaysWithNone` | Fact   | A translated placeholder replaces the English one and a field with none stays with none. |
| `EveryRolesHintIsTranslatedInEveryCultureWithoutChangingTheSharedModel`     | Theory | Every roles hint is translated in every culture without changing the shared model.       |
| `OtherOptionsAreTranslatedLikeOptions`                                      | Fact   | Other options are translated like options.                                               |

### SignInGridLocalisationTests

`Jube.Test.Service.Query.FormModel.SignInGridLocalisationTests` — 1 test. Category: Unit.

| Test                                                              | Kind   | Verifies                                                                                                           |
|-------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------|
| `TheSignInGridsShowTheirTitleHeadingsAndSearchLabelInEveryLocale` | Theory | The sign-in and sign-out grids show their title, headings and search label in each of the nine translated locales. |

### FormModelOptionTests

`Jube.Test.Service.Query.FormModel.FormModelOptionTests` — 16 tests. Category: Unit.

| Test                                                                                  | Kind   | Verifies                                                                                               |
|---------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------|
| `EveryOptionIsInsideTheValueDomainEveryValidatorRuleAllowsWhateverItsCondition`       | Theory | Every option is inside the value domain every validator rule allows whatever its condition.            |
| `EveryNewDefaultOfAChoiceFieldIsOneOfItsOptions`                                      | Theory | Every new default of a choice field is one of its options.                                             |
| `OptionValuesAreUniqueAndEveryOptionIsLabelled`                                       | Theory | Option values are unique and every option is labelled.                                                 |
| `EveryWidgetIsInTheClosedVocabulary`                                                  | Theory | Every widget is in the closed vocabulary.                                                              |
| `EveryChoiceFieldHasOptionsOrALookup`                                                 | Theory | Every choice field has options or a lookup.                                                            |
| `EveryOptionSetRegistersWithoutAFailure`                                              | Fact   | Every option set registers without a failure.                                                          |
| `TheRealOptionsKeepTheGapsAndTheStoredLettersTheOldPagesUsed`                         | Fact   | The real options keep the gaps and the stored letters the old pages used.                              |
| `AMemberWithNoStoredTextOnATextPropertyAndAnUnknownAllowedMemberAreRecordedNotThrown` | Fact   | A member with no stored text on a text property and an unknown allowed member are recorded not thrown. |
| `ATextPropertyTakesItsValuesFromEnumMemberAndItsLabelsFromDescription`                | Fact   | A text property takes its values from enum member and its labels from description.                     |
| `TheStatusOfAReprocessingInstanceIsAChoiceSoItsListShowsTheNameAndNotTheNumber`       | Fact   | The status of a reprocessing instance is a choice, so its list shows the name and not the number.      |
| `AnAllowedSubsetKeepsOnlyTheNamedMembers`                                             | Fact   | An allowed subset keeps only the named members.                                                        |
| `AnEnumGivesNumericChoicesInValueOrderLabelledByDescriptionOrTheHumanisedName`        | Fact   | An enum gives numeric choices in value order labelled by description or the humanised name.            |
| `AnAllowedSubsetNamesTheMembersItDoesNotOfferAsOtherOptions`                          | Fact   | An allowed subset names the members it does not offer as other options.                                |
| `AFieldWithNoSubsetHasNoOtherOptions`                                                 | Fact   | A field with no subset has no other options.                                                           |
| `TheKindOfAGraphEdgeOffersThreeKindsAndNamesResolutionAndCase`                        | Fact   | The kind of a graph edge offers three kinds and names Resolution and Case.                             |
| `OptionAndOtherOptionValuesNeverOverlap`                                              | Theory | Option and other option values never overlap.                                                          |

### FormModelRelationTests

`Jube.Test.Service.Query.FormModel.FormModelRelationTests` — 17 tests. Category: Unit.

| Test                                                                             | Kind   | Verifies                                                                                          |
|----------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------|
| `EveryRelationResolvesWithoutAFailure`                                           | Fact   | Every relation resolves without a failure.                                                        |
| `AnApprovalTakesItsKindFromTheAreaNameAndItsHistoryFromTheKind`                  | Fact   | An approval takes its kind from the area name and its history from the kind.                      |
| `TheHttpAdaptationAreaIsNamedDifferentlyFromItsApprovalKindAndSaysSo`            | Fact   | The http adaptation area is named differently from its approval kind and says so.                 |
| `TheGraphRecallAreaIsNamedAfterItsApprovalKindAndCarriesItsHistory`              | Fact   | The graph recall area is named after its approval kind and carries its history.                   |
| `TheSvirfdAreaIsNamedAfterItsApprovalKindAndCarriesItsHistory`                   | Fact   | The Svirfd area is named after its approval kind and carries its history.                         |
| `RolesFollowTheAreaNameForTheEndpointAndTheParentKey`                            | Fact   | Roles follow the area name for the endpoint and the parent key.                                   |
| `ValuesNameTheValueAreaTheParentFieldTheEditableValuesAndTheParentApprovalKind`  | Fact   | Values name the value area the parent field the editable values and the parent approval kind.     |
| `NoApprovalKindIsUsedByTwoAreas`                                                 | Fact   | No approval kind is used by two areas.                                                            |
| `EveryApprovedAreaHasItsVersionHistoryAndItsRetractAndResubmitRoutes`            | Theory | Every approved area has its version history and its retract and resubmit routes.                  |
| `EveryApprovalKindWithAVersionHistoryIsMarkedForApprovalOrIsTheRowOfAValuesGrid` | Fact   | Every approval kind with a version history is marked for approval or is the row of a values grid. |
| `EveryRolesAreaHasItsRoleRoutes`                                                 | Theory | Every roles area has its role routes.                                                             |
| `EveryRolesAreaSaysWhatARoleDoesThere`                                           | Theory | Every roles area says what a role does there.                                                     |
| `EveryRoleRouteBelongsToAnAreaMarkedForRoles`                                    | Fact   | Every role route belongs to an area marked for roles.                                             |
| `EveryValuesAreaReadsAndWritesItsRowsThroughRoutesThatExist`                     | Theory | Every values area reads and writes its rows through routes that exist.                            |
| `TheCaseWorkflowVisualisationLookupListsRegistriesWithoutAParent`                | Fact   | The case workflow visualisation lookup lists registries without a parent.                         |
| `TheCaseWorkflowValueFieldIsASelectOfTheModelsNumericFields`                     | Fact   | The case workflow value field is a select of the model numeric fields.                            |
| `NoLookupWithAParentPointsAtABareRepositoryArea`                                 | Fact   | No lookup with a parent points at a bare repository area.                                         |

### RequestLocalisationTests

`Jube.Test.Service.Query.FormModel.RequestLocalisationTests` — 3 tests. Category: Unit.

| Test                                                                                           | Kind   | Verifies                                                                                                  |
|------------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------|
| `TheLanguageTheClientAsksForPicksTheResourceCultureAndAnUnsupportedOneFallsBackToEnglishAsync` | Theory | The language the client asks for picks the resource culture and an unsupported one falls back to English. |
| `TheFormattingCultureStaysEnglishWhateverTheClientAsksForAsync`                                | Theory | The formatting culture stays English whatever the client asks for.                                        |
| `NoLanguageHeaderGivesEnglishAsync`                                                            | Fact   | No language header gives English.                                                                         |

### FormModelRuleTests

`Jube.Test.Service.Query.FormModel.FormModelRuleTests` — 19 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                          |
|-----------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `NoConditionCarriesAnOperatorAmongItsValues`                          | Theory | No condition carries an operator among its values.                                |
| `EveryConditionalRequiredRuleIsDeclaredAsARequiredWhenOnTheDto`       | Theory | Every conditional required rule is declared as a required when on the dto.        |
| `EveryRegularExpressionRuleOnAFormFieldIsCarriedToTheModel`           | Theory | Every regular expression rule on a form field is carried to the model.            |
| `EverySliderAndPercentFieldHasARangeFromAValidator`                   | Theory | Every slider and percent field has a range from a validator.                      |
| `EveryValidatorOfAFormDtoBuildsWithoutItsServices`                    | Fact   | Every validator of a form dto builds without its services.                        |
| `TheTagNameIsRequiredAndLimitedToTheValidatorsLength`                 | Fact   | The tag name is required and limited to the validators length.                    |
| `ARangeFromTheValidatorsReachesTheSliderAndAnUnboundedFieldIsNotOne`  | Fact   | A range from the validators reaches the slider and an unbounded field is not one. |
| `AnIntegerFieldGetsItsExclusiveMinimumAdjustedToTheFirstAllowedValue` | Fact   | An integer field gets its exclusive minimum adjusted to the first allowed value.  |
| `AMatchesRuleOnAFieldReachesTheModelAsAPattern`                       | Fact   | A matches rule on a field reaches the model as a pattern.                         |
| `OnlyAnAnchoredWholeValuePatternWithNoDotNetOnlySyntaxIsTranslated`   | Theory | Only an anchored whole value pattern with no dot net only syntax is translated.   |
| `MergingTwoValidatorsOfTheSameDtoKeepsTheTighterLimitAndAnyRequired`  | Fact   | Merging two validators of the same dto keeps the tighter limit and any required.  |
| `TheTightestOfSeveralLimitsWins`                                      | Fact   | The tightest of several limits wins.                                              |
| `ARangeUnderAConditionIsStillCarriedBecauseItBoundsTheValueWhenUsed`  | Fact   | A range under a condition is still carried because it bounds the value when used. |
| `GreaterThanAndLessThanOrEqualGiveAMinimumAndAMaximum`                | Fact   | Greater than and less than or equal give a minimum and a maximum.                 |
| `AnExclusiveBetweenRuleMarksBothLimitsExclusive`                      | Fact   | An exclusive between rule marks both limits exclusive.                            |
| `AnInclusiveBetweenRuleGivesBothLimits`                               | Fact   | An inclusive between rule gives both limits.                                      |
| `MaximumAndMinimumLengthAreCarriedAcrossEvenUnderACondition`          | Fact   | Maximum and minimum length are carried across even under a condition.             |
| `ANotEmptyRuleUnderAConditionIsNotRequiredButIsFlaggedConditional`    | Fact   | A not empty rule under a condition is not required but is flagged conditional.    |
| `AnUnconditionalNotEmptyRuleMakesAFieldRequired`                      | Fact   | An unconditional not empty rule makes a field required.                           |

### FormModelRegistryTests

`Jube.Test.Service.Query.FormModel.FormModelRegistryTests` — 29 tests. Category: Unit.

| Test                                                                                   | Kind   | Verifies                                                                                              |
|----------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------|
| `EveryDtoWithAFormEndpointIsRegisteredUnderItsArea`                                    | Fact   | Every dto with a form endpoint is registered under its area.                                          |
| `AnAreaIsFoundWhateverTheCase`                                                         | Fact   | An area is found whatever the case.                                                                   |
| `AnUnknownAreaIsNotFound`                                                              | Fact   | An unknown area is not found.                                                                         |
| `TheModelNamesItsEndpointAndKeysInCamelCase`                                           | Fact   | The model names its endpoint and keys in camel case.                                                  |
| `AnAreaDeclaresAllOperationsUnlessItsDtoSaysOtherwise`                                 | Fact   | An area declares all operations unless its dto says otherwise.                                        |
| `NoGroupDeclaresThatItStartsCollapsed`                                                 | Fact   | No group declares that it starts collapsed.                                                           |
| `GroupsAreOrdered`                                                                     | Fact   | Groups are ordered.                                                                                   |
| `FieldsAreOrderedByGroupThenPositionAndOnlyDecoratedPropertiesAppear`                  | Fact   | Fields are ordered by group then position and only decorated properties appear.                       |
| `AFieldCarriesItsTypeWidgetDefaultAndDescription`                                      | Fact   | A field carries its type widget default and description.                                              |
| `ATypeAndItsNullabilityAreReadFromTheProperty`                                         | Theory | A type and its nullability are read from the property.                                                |
| `ALabelIsTheAttributeLabelOrTheHumanisedPropertyName`                                  | Fact   | A label is the attribute label or the humanised property name.                                        |
| `ListColumnsCarryTheirTitleOrderAndHiddenColumnsComeLast`                              | Fact   | List columns carry their title order and hidden columns come last.                                    |
| `ALookupIsDescribedWithItsSourceAndFields`                                             | Fact   | A lookup is described with its source and fields.                                                     |
| `EveryFieldNamesAGroupThatIsDeclared`                                                  | Theory | Every field names a group that is declared.                                                           |
| `NoFieldNameOrListColumnIsDuplicated`                                                  | Theory | No field name or list column is duplicated.                                                           |
| `EveryConditionAndKeyNamesAFieldOfTheSameRecord`                                       | Theory | Every condition and key names a field of the same record.                                             |
| `AConditionKeepsItsOperatorValuesAndMatchMode`                                         | Fact   | A condition keeps its operator values and match mode.                                                 |
| `NoFieldLabelShowsAnIdentifierWordTheUserHasNoUseFor`                                  | Theory | No field label shows an identifier word the user has no use for.                                      |
| `EveryFieldLabelIsUniqueWithinItsArea`                                                 | Theory | Every field label is unique within its area.                                                          |
| `NoRadioSetOffersMoreThanFourChoicesAndEverySpanIsOneOrTwo`                            | Theory | No radio set offers more than four choices and every span is one or two.                              |
| `ARadioSetWithMoreThanFourChoicesIsDrawnAsASelectAndFourOrFewerStayRadios`             | Fact   | A radio set with more than four choices is drawn as a select and four or fewer stay radios.           |
| `AFieldAskingForTwoColumnsKeepsThemAndTheDefaultIsOne`                                 | Fact   | A field asking for two columns keeps them and the default is one.                                     |
| `AProcessHookIsAFormAreaKeyedToItsCaseWorkflowScopeAndLockedWhenABindingManagesIt`     | Fact   | A process hook is a form area keyed to its Case Workflow scope and locked when a binding manages it.  |
| `AProcessHookOffersEveryCaseEventTheCatalogueDeclaresUnderTheCatalogueName`            | Fact   | A process hook offers every event the catalogue declares under the catalogue name.                    |
| `AProcessHookOffersTwoModesAndOnlyTheCompletionPoliciesAUserMayChoose`                 | Fact   | A process hook offers two modes and only the completion policies a user may choose.                   |
| `AProcessHookTakesItsRangesAndRequiredRulesFromItsValidator`                           | Fact   | A process hook takes its ranges and required rules from its validator.                                |
| `AProcessHookNeedsAMessageNameOnlyWhenItCorrelatesAndOnlyAHookThatStartsHoldsACase`    | Fact   | A process hook needs a message name only when it correlates and only a hook that starts holds a case. |
| `AProcessHookKeepsItsVariableMappingAsAFieldThePageDrawsItself`                        | Fact   | A process hook keeps its variable mapping as a field the page draws itself.                           |
| `AProcessHookListShowsNameEventAppliesToDoesProcessEnabledAndWhetherABindingManagesIt` | Fact   | A process hook list shows name event workflow does process enabled and whether a binding manages it.  |

### FormModelRouteTests

`Jube.Test.Service.Query.FormModel.FormModelRouteTests` — 6 tests. Category: Unit.

| Test                                                                           | Kind   | Verifies                                                                                          |
|--------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------|
| `EveryEndpointMapperRegistersWithoutNeedingAnyService`                         | Fact   | Every endpoint mapper registers without needing any service.                                      |
| `TheCatalogueSeesTheFormModelRoutesItself`                                     | Fact   | The catalogue sees the form model list route and no longer the per-area route.                    |
| `EveryFormAreaHasTheRoutesForTheOperationsItDeclares`                          | Theory | Every form area has the routes for the operations it declares.                                    |
| `EveryFormAreaDeclaresAtLeastOneOperation`                                     | Theory | Every form area declares at least one operation.                                                  |
| `EveryLookupSourceIsARouteThatExists`                                          | Theory | Every lookup source is a route that exists.                                                       |
| `EveryLookupWithAParentTakesItAsTheLastSegmentOfARouteAndNamesAFieldOfTheArea` | Theory | Every lookup with a parent takes it as the last segment of a route and names a field of the area. |

### GridModelRegistryTests

`Jube.Test.Service.Query.GridModel.GridModelRegistryTests` — 8 tests. Category: Unit.

| Test                                                                                   | Kind   | Verifies                                                                                                |
|----------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------|
| `EveryDecoratedGridRegistersWithoutAFailure`                                           | Fact   | Every decorated grid registers without a failure.                                                       |
| `TheArchiverStageGridCarriesItsTimeWindowStageFilterRatioAndOrder`                     | Fact   | The archiver stage grid carries its time window, stage filter, ratio and order.                         |
| `ASearchOnlyGridHasASearchBoxAndAWindow`                                               | Fact   | A search only grid has a search box and a window.                                                       |
| `ASnapshotGridHasNoWindowAndNamesItsSort`                                              | Fact   | A snapshot grid has no window and names its sort.                                                       |
| `EveryGridEndpointIsARouteThatTakesTheParametersTheGridWillSend`                       | Theory | Every grid endpoint is a route that takes the parameters the grid will send.                            |
| `EveryGridColumnHasATitleAndNoTwoColumnsShareAField`                                   | Theory | Every grid column has a title and no two columns share a field.                                         |
| `TheGridTitlesColumnsAndFiltersAreTranslatedWhenARuleSaysSoAndKeepTheEnglishOtherwise` | Fact   | The grid titles, columns and filters are translated when a rule says so and keep the English otherwise. |
| `NoGridModelCarriesWordingThatReadsAsAnErrorDisclosure`                                | Theory | No grid model carries wording that reads as an error disclosure.                                        |

### GridModelSetTests

`Jube.Test.Service.Query.GridModel.GridModelSetTests` — 14 tests. Category: Unit.

| Test                                                           | Kind   | Verifies                                                                    |
|----------------------------------------------------------------|--------|-----------------------------------------------------------------------------|
| `OnlyTheAreasPassedInAreReturned`                              | Fact   | Only the areas passed in are returned.                                      |
| `UnknownAreaNamesAreIgnored`                                   | Fact   | Unknown area names are ignored.                                             |
| `DuplicatesAndCaseVariantsCollapseToOneModelUnderItsOwnName`   | Fact   | Duplicates and case variants collapse to one model under its own name.      |
| `TheModelsAreOrderedByAreaWhateverOrderTheyWereAskedIn`        | Fact   | The models are ordered by area whatever order they were asked in.           |
| `TheSameSetAskedInAnotherOrderAndCasingHasTheSameTag`          | Fact   | The same set asked in another order and casing has the same tag.            |
| `TheTagIsSixteenHexDigitsInQuotesAndTheSameFromAFreshRegistry` | Fact   | The tag is sixteen hex digits in quotes and the same from a fresh registry. |
| `EveryDifferentAreaSetHasADifferentTag`                        | Fact   | Every different area set has a different tag.                               |
| `TheSameSetInAnotherCultureHasAnotherTag`                      | Fact   | The same set in another culture has another tag.                            |
| `ChangedWordingChangesTheTag`                                  | Fact   | Changed wording changes the tag.                                            |
| `NoPermittedAreaGivesAnEmptyListThatStillCarriesATag`          | Fact   | No permitted area gives an empty list that still carries a tag.             |
| `EachModelInTheSetIsTheOneTheSingleAreaReadGives`              | Fact   | Each model in the set is the one the single area read gives.                |
| `NoAreaIsCalledAllSoTheBatchRouteHidesNoGrid`                  | Fact   | No area is called all so the batch route hides no grid.                     |
| `EveryGridModelSurvivesAWireRoundTripUnchanged`                | Theory | Every grid model survives a wire round trip unchanged.                      |
| `TheWholeSetSurvivesACompressedWireRoundTripUnchanged`         | Fact   | The whole set survives a compressed wire round trip unchanged.              |

### IconsServiceTests

`Jube.Test.Service.Query.Icons.IconsServiceTests` — 15 tests. Category: Service. Collection: Database.

| Test                                                                        | Kind   | Verifies                                                                              |
|-----------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                  | Theory | Create with null or blank user name throws not authenticated.                         |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                   | Fact   | Create with user having no tenant throws not authenticated.                           |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                          | Fact   | Create with unknown user throws not authenticated.                                    |
| `MissingPermissionThrowsForbiddenWithCodeAndRequiredSpecificationsAsync`    | Fact   | Missing permission throws forbidden with code and required specifications.            |
| `ForbiddenDoesNotTouchTheFileSystemAsync`                                   | Fact   | Forbidden does not touch the file system.                                             |
| `ReturnsOneDtoPerFileNameInSourceOrderAsync`                                | Fact   | Returns one dto per file name in source order.                                        |
| `EmptySourceReturnsEmptyListAsync`                                          | Fact   | Empty source returns empty list.                                                      |
| `WebRootSourceListsOnlyFilesOfIconsDirectoryAsNamesAsync`                   | Fact   | Web root source lists only files of icons directory as names.                         |
| `WebRootSourceWithMissingIconsDirectoryPropagatesAndLogsErrorAsync`         | Fact   | Web root source with missing icons directory propagates and logs error.               |
| `ResultIsTheSameForTenantAAndTenantBUsersBecauseIconsAreNotTenantDataAsync` | Fact   | Result is the same for tenant a and tenant b users because icons are not tenant data. |
| `PreCancelledTokenThrowsOperationCanceledAsync`                             | Fact   | Pre cancelled token throws operation canceled.                                        |
| `PermissionDeniedLogsWarnNotErrorAsync`                                     | Fact   | Permission denied logs warn not error.                                                |
| `EachCallEmitsOneSpanWithOutcomeTagAndExactlyOneAuditLineAsync`             | Fact   | Each call emits one span with outcome tag and exactly one audit line.                 |
| `ReadsAndFailuresPublishNothingAsync`                                       | Fact   | Reads and failures publish nothing.                                                   |
| `CatalogueRegistersUniqueToolName`                                          | Fact   | Catalogue registers unique tool name.                                                 |

## Model field reflection

### ModelFieldReflectionActiveTests

`Jube.Test.Service.Query.ModelFieldReflection.ModelFieldReflectionActiveTests` — 3 tests. Category: Service. Collection:
Database.

| Test                                                                 | Kind | Verifies                                                                   |
|----------------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `EveryKindOfInactiveItemIsNotListedAndReactivationListsItAgainAsync` | Fact | Every kind of inactive item is not listed and reactivation lists it again. |
| `DeactivatingEveryKindLeavesNoConfiguredItemListedAsync`             | Fact | Deactivating every kind leaves no configured item listed.                  |
| `InactiveListsAreNotListedAndReactivationListsThemAgainAsync`        | Fact | Inactive lists are not listed and reactivation lists them again.           |

## Parser

### ParserServiceTests

`Jube.Test.Service.Query.Parser.ParserServiceTests` — 22 tests. Category: Service. Collection: Database.

| Test                                                                           | Kind   | Verifies                                                                                 |
|--------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `NullOrBlankUserIsNotAuthenticatedAsync`                                       | Theory | Null or blank user is not authenticated.                                                 |
| `UnmappedAndNoTenantUsersAreNotAuthenticatedAsync`                             | Fact   | Unmapped and no tenant users are not authenticated.                                      |
| `MissingPermissionIsForbiddenWithCodeAndSpecsAsync`                            | Fact   | Missing permission is forbidden with code and specs.                                     |
| `AnySingleSpecificationOfTheSetPermitsAsync`                                   | Theory | Any single specification of the set permits.                                             |
| `UnrelatedSpecificationDoesNotPermitAsync`                                     | Fact   | Unrelated specification does not permit.                                                 |
| `ValidRuleCompilesAsync`                                                       | Fact   | Valid rule compiles.                                                                     |
| `UnknownFieldReturnsErrorWithLocatedSpansAsync`                                | Fact   | Unknown field returns error with located spans.                                          |
| `CompilerErrorsAreReturnedWithMessageAndSpansAsync`                            | Fact   | Compiler errors are returned with message and spans.                                     |
| `EmptyRuleTextIsHandledWithoutThrowingAsync`                                   | Fact   | Empty rule text is handled without throwing.                                             |
| `NullRuleTextIsSwallowedIntoErrorResultAsync`                                  | Fact   | Null rule text is swallowed into error result.                                           |
| `ForeignTenantModelFieldsAreNotVisibleToTheParserAsync`                        | Fact   | Foreign tenant model fields are not visible to the parser.                               |
| `SameRuleCompilesForOwnerTenantButNotForeignTenantAsync`                       | Fact   | Same rule compiles for owner tenant but not foreign tenant.                              |
| `ForeignTenantInlineFunctionIsNotVisibleAsync`                                 | Fact   | Foreign tenant inline function is not visible.                                           |
| `InlineFunctionIsResolvedByTheParserAsync`                                     | Fact   | Inline function is resolved by the parser.                                               |
| `InlineScriptPublicPropertiesAreResolvedByTheParserAsync`                      | Fact   | Inline script public properties are resolved by the parser.                              |
| `HttpAndExhaustiveAdaptationsAreVisibleForActivationRulesAsync`                | Fact   | Http and exhaustive adaptations are visible for activation rules.                        |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                | Fact   | Pre cancelled token throws operation canceled.                                           |
| `AuditLogGetsExactlyOneLineAndNoChangeEventAsync`                              | Fact   | Audit log gets exactly one line and no change event.                                     |
| `ToolCatalogueListsParserParseOnce`                                            | Fact   | Tool catalogue lists parser parse once.                                                  |
| `AUserWhoParsesMoreOftenThanTheLimitIsRateLimitedWhileAnotherTenantIsNotAsync` | Fact   | A user who parses more often than the limit is rate limited while another tenant is not. |
| `ATenantsUsersShareTheTenantLimitAsync`                                        | Fact   | A tenants users share the tenant limit.                                                  |
| `TheRateLimitRefusalIsWordedByTheResourcesInTheCallersLanguageAsync`           | Fact   | The rate limit refusal is worded by the resources in the callers language.               |

### ParseRateLimiterTests

`Jube.Test.Service.Query.Parser.ParseRateLimiterTests` — 3 tests. Category: Unit.

| Test                                                           | Kind | Verifies                                                                   |
|----------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `TheCallPastTheLimitIsRefusedUntilTheWindowHasPassed`          | Fact | The call past the limit is refused until the window has passed.            |
| `KeysAreCountedSeparately`                                     | Fact | Keys are counted separately.                                               |
| `ManyDistinctKeysNeverGrowTheTableWithoutBoundOrRefuseANewKey` | Fact | Many distinct keys never grow the table without bound or refuse a new key. |

## Ready

### ReadyServiceTests

`Jube.Test.Service.Query.Ready.ReadyServiceTests` — 5 tests. Category: Service.

| Test                                                         | Kind   | Verifies                                                           |
|--------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `IsReady_MatchesLegacyDecision`                              | Theory | Is ready matches legacy decision.                                  |
| `IsReady_EngineDisabled_DoesNotConsultEngine`                | Fact   | Is ready engine disabled does not consult engine.                  |
| `IsReady_WatcherStreamDisabled_DoesNotConsultWatcherStream`  | Fact   | Is ready watcher stream disabled does not consult watcher stream.  |
| `IsReady_Stopping_ShortCircuitsBeforeEngineAndWatcherStream` | Fact   | Is ready stopping short circuits before engine and watcher stream. |
| `IsReady_EngineNotReady_ShortCircuitsBeforeWatcherStream`    | Fact   | Is ready engine not ready short circuits before watcher stream.    |

## Rule vocabulary

### RuleVocabularyServiceTests

`Jube.Test.Service.Query.RuleVocabulary.RuleVocabularyServiceTests` — 7 tests. Category: Service. Collection: Database.

| Test                                                                          | Kind | Verifies                                                                            |
|-------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `FunctionsCanBeFoundByNameAndByTheTypeTheyAreCalledOnAsync`                   | Fact | Functions can be found by name and by the type they are called on.                  |
| `PagingContinuesAfterTheLastNameAsync`                                        | Fact | Paging continues after the last name.                                               |
| `DescribeGivesEverySignatureAndIgnoresCaseAsync`                              | Fact | Describe gives every signature and ignores case.                                    |
| `TheWholeVocabularyOffersTheCursorWordsOnlyWhenAskedForAbstractionRulesAsync` | Fact | The whole vocabulary offers the cursor words only when asked for abstraction rules. |
| `TheAgentToolsOfferTheCursorWordsWhenToldTheRuleIsAnAbstractionRuleAsync`     | Fact | The agent tools offer the cursor words when told the rule is an abstraction rule.   |
| `DescribeCarriesTheDescriptionOfTheFunctionEachOverloadAndEachParameterAsync` | Fact | Describe carries the description of the function, each overload and each parameter. |
| `NoPermissionIsForbiddenAsync`                                                | Fact | No permission is forbidden.                                                         |

## Service change stream

### ServiceChangeStreamAuthorizationServiceTests

`Jube.Test.Service.Query.ServiceChangeStream.ServiceChangeStreamAuthorizationServiceTests` — 6 tests. Category: Service.
Collection: Database.

| Test                                                       | Kind   | Verifies                                                      |
|------------------------------------------------------------|--------|---------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync` | Theory | Create with null or blank user name throws not authenticated. |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`         | Fact   | Create with unknown user throws not authenticated.            |
| `TenantlessUserThrowsNotAuthenticatedAsync`                | Fact   | Tenantless user throws not authenticated.                     |
| `AUserWithNoFeaturePermissionIsStillPermittedAsync`        | Fact   | A user with no feature permission is still permitted.         |
| `PermittedUserResolvesToTheirOwnTenantAsync`               | Fact   | Permitted user resolves to their own tenant.                  |
| `DifferentTenantsResolveToDifferentTenantIdsAsync`         | Fact   | Different tenants resolve to different tenant ids.            |

## Tree children

### TreeChildrenPendingColourTests

`Jube.Test.Service.Query.TreeChildren.TreeChildrenPendingColourTests` — 5 tests. Category: Service. Collection:
Database.

| Test                                                                     | Kind | Verifies                                                                         |
|--------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `APendingRequestXPathIsOrangeForACallerWhoMayViewPendingApprovalsAsync`  | Fact | A pending request x path is orange for a caller who may view pending approvals.  |
| `ANonPendingRequestXPathKeepsItsActiveColourAsync`                       | Fact | A non pending request x path keeps its active colour.                            |
| `APendingDeletionOfARequestXPathIsOrangeAndStaysInTheTreeAsync`          | Fact | A pending deletion of a request x path is orange and stays in the tree.          |
| `AnApprovedDeletionOfARequestXPathLeavesTheTreeAsync`                    | Fact | An approved deletion of a request x path leaves the tree.                        |
| `ARejectedRequestXPathIsPurpleForACallerWhoMayViewPendingApprovalsAsync` | Fact | A rejected request x path is purple for a caller who may view pending approvals. |

### TreeChildrenServiceTests

`Jube.Test.Service.Query.TreeChildren.TreeChildrenServiceTests` — 22 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind   | Verifies                                                                                       |
|--------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------|
| `NodeTableMatchesTheLegacyRoutesKeysAndPermissionSets`                               | Fact   | Node table matches the legacy routes keys and permission sets.                                 |
| `EveryOperationHasAUniqueToolNameRegisteredInTheCatalogue`                           | Fact   | Every operation has a unique tool name registered in the catalogue.                            |
| `EndpointsExposeExactlyTheLegacyRoutesAsAuthorisedGetsWithTheLegacyParameterNames`   | Fact   | Endpoints expose exactly the legacy routes as authorised gets with the legacy parameter names. |
| `DtoJsonShapesAreUnchanged`                                                          | Fact   | Dto json shapes are unchanged.                                                                 |
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                           | Theory | Create with null or blank user name throws not authenticated.                                  |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`                            | Fact   | Create with user having no tenant throws not authenticated.                                    |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                                   | Fact   | Create with unknown user throws not authenticated.                                             |
| `EveryNodeThrowsForbiddenWithItsOwnRequiredSpecificationsWhenPermissionMissingAsync` | Theory | Every node throws forbidden with its own required specifications when permission missing.      |
| `EveryNodeIsForbiddenForARoleHoldingOnlyAnUnrelatedPermissionAsync`                  | Theory | Every node is forbidden for a role holding only an unrelated permission.                       |
| `EveryNodeIsAllowedWhenTheCallerHoldsAnyOneOfItsPermissionsAsync`                    | Theory | Every node is allowed when the caller holds any one of its permissions.                        |
| `EveryNodeReturnsSeededChildrenMappedFieldByFieldAsync`                              | Theory | Every node returns seeded children mapped field by field.                                      |
| `EveryDtoShapeIsCoveredByAtLeastOneNode`                                             | Fact   | Every dto shape is covered by at least one node.                                               |
| `ModelNodesFillTheModelIdAndListNodesFillTheModelGuidAsync`                          | Fact   | Model nodes fill the model id and list nodes fill the model guid.                              |
| `UserRegistryChildrenAreTheUsersOfTheRoleAsync`                                      | Fact   | User registry children are the users of the role.                                              |
| `UnknownOrMissingParentReturnsAnEmptyListAsync`                                      | Theory | Unknown or missing parent returns an empty list.                                               |
| `EveryNodeIsTenantIsolatedInBothDirectionsAsync`                                     | Theory | Every node is tenant isolated in both directions.                                              |
| `IdOrderedNodesReturnAscendingIdsAsync`                                              | Fact   | Id ordered nodes return ascending ids.                                                         |
| `PreCancelledTokenThrowsOperationCanceledAsync`                                      | Fact   | Pre cancelled token throws operation canceled.                                                 |
| `PermissionDeniedLogsWarnNotErrorAsync`                                              | Fact   | Permission denied logs warn not error.                                                         |
| `AuditLogGetsExactlyOneLinePerCallAsync`                                             | Fact   | Audit log gets exactly one line per call.                                                      |
| `ReadsAndFailuresPublishNothingAsync`                                                | Fact   | Reads and failures publish nothing.                                                            |
| `PermissionDeniedMessageResolvesForFrenchCultureAsync`                               | Fact   | Permission denied message resolves for french culture.                                         |

## Visualisation dashboard

### VisualisationDashboardServiceTests

`Jube.Test.Service.Query.VisualisationDashboard.VisualisationDashboardServiceTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                             | Kind   | Verifies                                                             |
|------------------------------------------------------------------|--------|----------------------------------------------------------------------|
| `GetAllReturnsEachVisibleRegistryWithItsParametersAndTilesAsync` | Fact   | Get all returns each visible registry with its parameters and tiles. |
| `GetAllLeavesOutInactiveAndDeletedRowsAsync`                     | Fact   | Get all leaves out inactive and deleted rows.                        |
| `GetAllIsScopedToTheCallersTenantAsync`                          | Fact   | Get all is scoped to the caller's tenant.                            |
| `GetAllLeavesOutARegistryNoRoleOfTheCallerIsGrantedAsync`        | Fact   | Get all leaves out a registry no role of the caller is granted.      |
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`       | Theory | Create with null or blank user name throws not authenticated.        |
| `GetAllWithoutPermissionThrowsForbiddenAsync`                    | Fact   | Get all without permission throws forbidden.                         |

## Visualisation registry datasource command execution

### VisualisationRegistryDatasourceCommandExecutionServiceTests

`Jube.Test.Service.Query.VisualisationRegistryDatasourceCommandExecution.VisualisationRegistryDatasourceCommandExecutionServiceTests` — 42 tests. Category: Service. Collection: Database.

| Test                                                                      | Kind   | Verifies                                                                      |
|---------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `MissingTextValueWithNoDefaultRunsAsAnEmptyStringAsync`                   | Fact   | Missing text value with no default runs as an empty string.                   |
| `NullOrBlankUserThrowsNotAuthenticatedAsync`                              | Theory | Null or blank user throws not authenticated.                                  |
| `UnmappedAndNoTenantUsersThrowNotAuthenticatedAsync`                      | Fact   | Unmapped and no tenant users throw not authenticated.                         |
| `MissingPermissionThrowsForbiddenWithSpecsAndCodeAndExecutesNothingAsync` | Fact   | Missing permission throws forbidden with specs and code and executes nothing. |
| `StringIsPassedThroughAsTextAsync`                                        | Fact   | String is passed through as text.                                             |
| `IntegerIsParsedToInt32Async`                                             | Fact   | Integer is parsed to int32.                                                   |
| `IntegerJsonNumberIsParsedTooAsync`                                       | Fact   | Integer json number is parsed too.                                            |
| `DoubleIsParsedToFloat8Async`                                             | Fact   | Double is parsed to float8.                                                   |
| `ByteIsParsedAsync`                                                       | Fact   | Byte is parsed.                                                               |
| `DateWithoutLocalAssumptionIsTreatedAsUtcAsync`                           | Fact   | Date without local assumption is treated as utc.                              |
| `DateWithLocalAssumptionUsesLocalOffsetAsync`                             | Fact   | Date with local assumption uses local offset.                                 |
| `DateWithExplicitOffsetIsNormalisedToUtcRegardlessOfAssumptionAsync`      | Fact   | Date with explicit offset is normalised to utc regardless of assumption.      |
| `UnparseableDateFallsBackToNowAsync`                                      | Fact   | Unparseable date falls back to now.                                           |
| `MissingValueFallsBackToDefaultPerTypeAsync`                              | Fact   | Missing value falls back to default per type.                                 |
| `MissingDateValueDefaultsToDaysAgoFromNowAsync`                           | Fact   | Missing date value defaults to days ago from now.                             |
| `UnknownDataTypeIdIsTreatedAsStringAsync`                                 | Fact   | Unknown data type id is treated as string.                                    |
| `ParameterNameSpacesBecomeUnderscoresAsync`                               | Fact   | Parameter name spaces become underscores.                                     |
| `UnparseableNumericValueThrowsFormatOrOverflowAndWritesNoLogAsync`        | Theory | Unparseable numeric value throws format or overflow and writes no log.        |
| `NullParametersThrowsArgumentNullAsync`                                   | Fact   | Null parameters throws argument null.                                         |
| `DuplicateParameterIdsThrowAsync`                                         | Fact   | Duplicate parameter ids throw.                                                |
| `ParameterWithoutIdThrowsAsync`                                           | Fact   | Parameter without id throws.                                                  |
| `ReturnsDynamicColumnsAndRowsWithRawValuesAsync`                          | Fact   | Returns dynamic columns and rows with raw values.                             |
| `EmptyResultReturnsEmptyListAndLogsZeroRecordsAsync`                      | Fact   | Empty result returns empty list and logs zero records.                        |
| `SuccessWritesExecutionLogAndParameterRowsAsync`                          | Fact   | Success writes execution log and parameter rows.                              |
| `FailingCommandIsCapturedAsErrorLoggedAndReturnsNoRowsAsync`              | Fact   | Failing command is captured as error logged and returns no rows.              |
| `NonSelectCommandIsRejectedByParserAndLoggedAsErrorAsync`                 | Fact   | Non select command is rejected by parser and logged as error.                 |
| `ParameterWithoutValueIsLoggedWithNullValueAsync`                         | Fact   | Parameter without value is logged with null value.                            |
| `EachExecutionWritesItsOwnLogRowAsync`                                    | Fact   | Each execution writes its own log row.                                        |
| `TenantBUserCannotExecuteTenantADatasourceEvenWithRoleGrantAsync`         | Fact   | Tenant b user cannot execute tenant a datasource even with role grant.        |
| `TenantAUserCannotExecuteTenantBDatasourceAsync`                          | Fact   | Tenant a user cannot execute tenant b datasource.                             |
| `ForeignTenantParameterIdsAreIgnoredForCoercionAsync`                     | Fact   | Foreign tenant parameter ids are ignored for coercion.                        |
| `DatasourceWithoutRoleGrantForUserReturnsNothingAsync`                    | Fact   | Datasource without role grant for user returns nothing.                       |
| `InactiveDatasourceReturnsNothingAsync`                                   | Fact   | Inactive datasource returns nothing.                                          |
| `PreCancelledTokenThrowsOperationCanceledAsync`                           | Fact   | Pre cancelled token throws operation canceled.                                |
| `PermissionDeniedLogsWarnNotErrorAsync`                                   | Fact   | Permission denied logs warn not error.                                        |
| `BadParameterLogsErrorWithExceptionAndPropagatesAsync`                    | Fact   | Bad parameter logs error with exception and propagates.                       |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                                 | Fact   | Each call emits one span with outcome tag.                                    |
| `EachCallRecordsOneDurationMeasurementAsync`                              | Fact   | Each call records one duration measurement.                                   |
| `AuditLogGetsExactlyOneLineAsync`                                         | Fact   | Audit log gets exactly one line.                                              |
| `ExecutionPublishesNoChangeEventAsync`                                    | Fact   | Execution publishes no change event.                                          |
| `CatalogueDescriptorHasUniqueNameAndOperationAttributeMatches`            | Fact   | Catalogue descriptor has unique name and operation attribute matches.         |
| `PermissionDeniedMessageResolvesForFrenchCultureAsync`                    | Fact   | Permission denied message resolves for french culture.                        |

### SeededVisualisationLibraryTests

`Jube.Test.Service.Query.SeededVisualisationLibrary.SeededVisualisationLibraryTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                  | Kind | Verifies                                                                             |
|-----------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `EveryDatasourceOfTheSeededLibraryRendersWithoutErrorAsync`           | Fact | Every datasource of the seeded library renders without error and within ten seconds. |
| `EveryRegistryOfTheSeededLibraryIsGrantedToTheAdministratorRoleAsync` | Fact | Every registry of the seeded library is granted to the administrator role.           |
| `NoDatasourceOfTheSeededLibraryReadsAColumnThatCarriesFileBytesAsync` | Fact | No datasource of the seeded library reads a column that carries file bytes.          |

### VisualisationRegistryDatasourceCardServiceTests

`Jube.Test.Service.Query.VisualisationRegistryDatasourceCommandExecution.VisualisationRegistryDatasourceCardServiceTests` — 23 tests. Category: Service. Collection: Database.

| Test                                                                           | Kind | Verifies                                                                                    |
|--------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `AColumnStoredAsHiddenIsLeftOutOfTheGridButStillDrawnAsync`                    | Fact | A column stored as hidden is left out of the grid but still drawn.                          |
| `ASavedChartComesBackAsAnSvgWithTheCardIdentityAndNoGridWhenTheGridIsOffAsync` | Fact | A saved chart comes back as an svg with the card identity and no grid when the grid is off. |
| `WithTheGridOnTheRowsComeAlongAndWithNoChartKindThereIsNoDisplayAsync`         | Fact | With the grid on the rows come along and with no chart kind there is no display.            |
| `StoredColumnRolesChooseTheSeriesAsync`                                        | Fact | Stored column roles choose the series.                                                      |
| `TheStylesheetIsOnlySentToACallerWhoDoesNotAlreadyHoldItsVersionAsync`         | Fact | The stylesheet is only sent to a caller who does not already hold its version.              |
| `ARegistryShownInACaseReceivesTheCaseIdAsItsIdAsync`                           | Fact | A registry shown in a case receives the case id as its id.                                  |
| `ACaseOfAnotherTenantIsNotReachableThroughTheIdAsync`                          | Fact | A case of another tenant is not reachable through the id.                                   |
| `TheDirectoryHasNoIdWhateverIsSuppliedAsync`                                   | Fact | The directory has no id whatever is supplied.                                               |
| `EveryCardIsWrittenToTheExecutionLogWithItsRowsAndParametersAsync`             | Fact | Every card is written to the execution log with its rows and parameters.                    |
| `AFailingQueryIsAnErrorCardAndIsLoggedWithItsErrorAsync`                       | Fact | A failing query is an error card and is logged with its error.                              |
| `AQueryWithNoRowsIsEmptyAsync`                                                 | Fact | A query with no rows is empty.                                                              |
| `RowsOverTheLimitAreFlaggedAndTheLogRecordsWhatWasReadAsync`                   | Fact | Rows over the limit are flagged and the log records what was read.                          |
| `AValueOverTheCellByteLimitIsAnErrorCardThatNamesTheColumnAsync`               | Fact | A value over ReportMaximumCellBytes is an error card naming the column.                     |
| `AResultOverTheTotalByteLimitIsAnErrorCardAsync`                               | Fact | A result over ReportMaximumResultBytes is an error card.                                    |
| `TheCardNeverCarriesTheSqlAsync`                                               | Fact | The card never carries the sql.                                                             |
| `ADatasourceTheCallerCannotSeeIsNotFoundAndNotLoggedAsync`                     | Fact | A datasource the caller cannot see is not found and not logged.                             |
| `AnInactiveDatasourceIsNotFoundAsync`                                          | Fact | An inactive datasource is not found.                                                        |
| `AnUnknownDatasourceIsNotFoundAsync`                                           | Fact | An unknown datasource is not found.                                                         |
| `ACallerWithoutThePermissionIsForbiddenAsync`                                  | Fact | A caller without the permission is forbidden.                                               |
| `AParameterValueOfTheWrongTypeOrOfAnotherRegistryOrTwiceIsRefusedAsync`        | Fact | A parameter value of the wrong type or of another registry or twice is refused.             |
| `AnEmptyParameterEntryIsRefusedNotACrashAsync`                                 | Fact | An empty parameter entry is refused not a crash.                                            |
| `ACardExplainsItselfInThePageLanguageAsync`                                    | Fact | A card explains itself in the page language.                                                |
| `AChartThatCannotBeDrawnIsAnErrorCardButTheGridStillComesAsync`                | Fact | A chart that cannot be drawn is an error card but the grid still comes.                     |

## Watcher stream

### WatcherStreamAuthorizationServiceTests

`Jube.Test.Service.Query.WatcherStream.WatcherStreamAuthorizationServiceTests` — 9 tests. Category: Service. Collection:
Database.

| Test                                                                | Kind   | Verifies                                                                 |
|---------------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`          | Theory | Create with null or blank user name throws not authenticated.            |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`                  | Fact   | Create with unknown user throws not authenticated.                       |
| `TenantlessUserThrowsNotAuthenticatedAsync`                         | Fact   | Tenantless user throws not authenticated.                                |
| `MissingPermissionThrowsForbiddenAsync`                             | Fact   | Missing permission throws forbidden.                                     |
| `PermittedUserResolvesToTheirOwnTenantAsync`                        | Fact   | Permitted user resolves to their own tenant.                             |
| `DifferentTenantsResolveToDifferentTenantIdsAsync`                  | Fact   | Different tenants resolve to different tenant ids.                       |
| `StillAuthorisedIsTrueForTheTenantTheStreamWasOpenedForAsync`       | Fact   | Still authorised is true for the tenant the stream was opened for.       |
| `StillAuthorisedIsFalseWhenTheUserNowResolvesToAnotherTenantAsync`  | Fact   | Still authorised is false when the user now resolves to another tenant.  |
| `StillAuthorisedIsFalseWithoutThePermissionOrForAnUnknownUserAsync` | Fact   | Still authorised is false without the permission or for an unknown user. |

## Entity analysis models synchronisation schedules by instance name

### GetEntityAnalysisModelsSynchronisationSchedulesByInstanceNameQueryTests

`Jube.Test.Service.Query.EntityAnalysisModelsSynchronisationSchedulesByInstanceName.GetEntityAnalysisModelsSynchronisationSchedulesByInstanceNameQueryTests` — 14 tests. Category: Service. Collection: Database.

| Test                                                                        | Kind | Verifies                                                                          |
|-----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `AWholeTenantRowThatIsDueIsPendingForEveryModelAsync`                       | Fact | A whole tenant row that is due is pending for every model.                        |
| `ModelRowsThatAreDueNameOnlyThoseModelsAndEachOnceAsync`                    | Fact | Model rows that are due name only those models and each once.                     |
| `AWholeTenantRowAlongsideAModelRowWidensTheSyncToEveryModelAsync`           | Fact | A whole tenant row alongside a model row widens the sync to every model.          |
| `ARowOlderThanTheNodesLastSynchronisationIsNotPendingAsync`                 | Fact | A row older than the nodes last synchronisation is not pending.                   |
| `ARowThatIsNotYetDueIsNotPendingAsync`                                      | Fact | A row that is not yet due is not pending.                                         |
| `ANodeThatHasNeverSynchronisedHonoursEveryRowThatIsDueAsync`                | Fact | A node that has never synchronised honours every row that is due.                 |
| `ConfirmingWithTheObservedDateLeavesARowScheduledDuringTheSyncPendingAsync` | Fact | Confirming with the observed date leaves a row scheduled during the sync pending. |
| `ConfirmingWithTheObservedDateHonoursEveryRowThatWasPendingAsync`           | Fact | Confirming with the observed date honours every row that was pending.             |
| `AnActiveTenantWithAModelAndNoScheduleRowIsListedAndNotPendingAsync`        | Fact | An active tenant with a model and no schedule row is listed and not pending.      |
| `ATenantWithNeitherAModelNorAScheduleRowIsNotListedAsync`                   | Fact | A tenant with neither a model nor a schedule row is not listed.                   |
| `ATenantWhoseOnlyModelIsDeletedIsNotListedAsync`                            | Fact | A tenant whose only model is deleted is not listed.                               |
| `AnInactiveTenantIsNotListedEvenWithAModelAndAScheduleRowAsync`             | Fact | An inactive tenant is not listed even with a model and a schedule row.            |
| `ADeletedTenantIsNotListedAsync`                                            | Fact | A deleted tenant is not listed.                                                   |
| `ATenantWithAScheduleRowAndNoModelIsStillListedAsync`                       | Fact | A tenant with a schedule row and no model is still listed.                        |

## Visualisation registry summary

### GetVisualisationRegistrySummaryQueryTests

`Jube.Test.Service.Query.VisualisationRegistrySummary.GetVisualisationRegistrySummaryQueryTests` — 5 tests. Category:
Service. Collection: Database.

| Test                                                                        | Kind | Verifies                                                                           |
|-----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `ARegistryWithNothingRecordedStillGetsARowOfZerosAsync`                     | Fact | A registry with nothing recorded still gets a row of zeros.                        |
| `OnlyActiveUndeletedDatasourcesAndParametersAreCountedAsync`                | Fact | Only active undeleted datasources and parameters are counted.                      |
| `ExecutionsFailuresAndAverageCoverTheWindowButTheLastRunCoversAllTimeAsync` | Fact | Executions failures and average cover the window but the last run covers all time. |
| `ARegistryWhoseOnlyRunsAreOlderThanTheWindowStillShowsWhenItLastRanAsync`   | Fact | A registry whose only runs are older than the window still shows when it last ran. |
| `NoRegistriesMeansNoQueryAsync`                                             | Fact | No registries means no query.                                                      |

## Case narrative

### CaseNarrativeTextTests

`Jube.Test.Service.Query.CaseNarrative.CaseNarrativeTextTests` — 15 tests. Category: Unit.

| Test                                                                           | Kind   | Verifies                                                                                                                                |
|--------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------|
| `CleanRemovesHeadingsRulesAndBoldAndKeepsTheWords`                             | Fact   | Clean removes headings, rules and bold and keeps the words.                                                                             |
| `CleanOfNothingIsEmpty`                                                        | Fact   | Clean of nothing is empty.                                                                                                              |
| `CommentaryAndGreetingsAreRefused`                                             | Theory | Commentary and greetings are refused.                                                                                                   |
| `FirstPersonAndTalkOfTheToolsOrTheAnalystAgentAreRefused`                      | Theory | First person text and talk of the tools or the analyst agent are refused.                                                               |
| `TheWordIInsideAnotherWordAndAnAnalystWhoReviewedTheCaseAreAccepted`           | Fact   | The letter I inside another word and an analyst who reviewed the case are accepted.                                                     |
| `LegitimateTextWithInitialsNumeralsCodesAndCommonWordsIsAccepted`              | Theory | Text with an initial, a numeral, the country code ME, a specialist firm or a plain mention of a tool is accepted.                       |
| `FirstPersonAndAgentTalkInOtherFormsIsStillRefused`                            | Theory | First person verbs and pronouns, as an AI, a specialist agent and the tool returned are still refused.                                  |
| `BulletPointsAreRefused`                                                       | Theory | Bullet points are refused.                                                                                                              |
| `ACodeBlockAndALongTextAreRefused`                                             | Fact   | A code block and a long text are refused.                                                                                               |
| `ANarrativeOverTheLengthAskedForIsAcceptedWithinTheSlippageAndRefusedBeyondIt` | Fact   | With a slippage of 0.2 a narrative of up to 420 words is accepted, and one of 421 is refused with its word count and the 350 asked for. |
| `ASlippageOfNothingEnforcesTheLengthAskedForAndAnUnreasonableOneIsHeldInRange` | Fact   | A slippage of nothing enforces 350 words exactly, and a slippage below nothing or above one is held in that range.                      |
| `ThePromptAsksForTheLengthThatTheSlippageIsMeasuredFrom`                       | Fact   | The prompt asks for the same number of words that the slippage is measured from.                                                        |
| `PlainProseThatMentionsAnAnalystIsAccepted`                                    | Fact   | Plain prose that mentions an analyst is accepted.                                                                                       |
| `EmptyTextIsRefused`                                                           | Fact   | Empty text is refused.                                                                                                                  |
| `TheRetryPromptRepeatsTheInstructionsAndNamesWhatWentWrong`                    | Fact   | The retry prompt repeats the instructions and names what went wrong.                                                                    |

### CaseNarrativeJobTests

`Jube.Test.Service.Query.CaseNarrative.CaseNarrativeJobTests` — 28 tests. Category: Service. Collection: Database.

| Test                                                                                            | Kind | Verifies                                                                                                                                                                   |
|-------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ACommentaryReplyIsRefusedAndAskedForAgainAndTheCleanAnswerIsSavedAsync`                        | Fact | A reply with a greeting or commentary is refused, asked for again with the reason, and the clean answer is saved.                                                          |
| `AReplyThatIsRefusedTwiceWritesNothingAsync`                                                    | Fact | A reply that is refused twice writes nothing.                                                                                                                              |
| `ANarrativeOverTheLengthAskedForButWithinTheSlippageIsSavedWithoutASecondTurnAsync`             | Fact | A narrative of 400 words, over the 350 asked for and within the default slippage, is saved from the first turn.                                                            |
| `TheSlippageInForceForTheTenantDecidesWhetherTheSameNarrativeIsSentBackAsync`                   | Fact | With the tenant's slippage set to nothing the same 400 word narrative is sent back with its word count, and nothing is written when the second reply is as long.           |
| `FormattingIsStrippedFromAnAcceptableAnswerBeforeItIsSavedAsync`                                | Fact | Headings, rules and bold are stripped from an acceptable answer before it is saved.                                                                                        |
| `TheCycleIsSteppedOverWhenAskJoobyIsNotAvailableAsync`                                          | Fact | The cycle is stepped over when ask jooby is not available: nothing is asked and nothing is written.                                                                        |
| `AnOpenCaseInAWorkflowThatOptedInGetsANarrativeWrittenByAskJoobyAsync`                          | Fact | An open case in a workflow that opted in gets a narrative written by ask jooby.                                                                                            |
| `ANarrativeIsNotRewrittenWhileTheFactsAreUnchangedAsync`                                        | Fact | A narrative is not rewritten while the facts are unchanged.                                                                                                                |
| `ANewAnalystNoteWritesTheNextVersionAndLeavesTheNoteAloneAsync`                                 | Fact | A new analyst note writes the next version and leaves the note alone.                                                                                                      |
| `AChangeOfStatusIsAChangeOfFactsAsync`                                                          | Fact | A change of status is a change of facts.                                                                                                                                   |
| `AWorkflowThatHasNotOptedInIsLeftAloneAsync`                                                    | Fact | A workflow that has not opted in is left alone.                                                                                                                            |
| `AClosedCaseIsLeftAloneAsync`                                                                   | Fact | A closed case is left alone.                                                                                                                                               |
| `ACaseTheJobUserHoldsNoRoleGrantForIsLeftAloneAsync`                                            | Fact | A case whose workflow status is not granted to the job user's role is left alone.                                                                                          |
| `ACaseOfAnotherTenantIsNotNarratedAsTheUserOfThisOneAsync`                                      | Fact | A case of another tenant is not narrated as the user of this one.                                                                                                          |
| `NotesOfAnotherTenantWithTheSameKeyValueAreNotCountedInTheFactsAsync`                           | Fact | A note in another tenant that shares the key value is not counted in the narrative facts, so it cannot change the facts hash.                                              |
| `NothingIsWrittenWhenNoUserIsConfiguredAsync`                                                   | Fact | Nothing is written when no user is configured.                                                                                                                             |
| `ASilentAgentWritesNothingAndTheCaseIsNotAskedAgainUntilTheBackOffPassesAsync`                  | Fact | A silent agent writes nothing and the case is not asked again on the same facts until the twenty four hour back-off has passed.                                            |
| `ABlankAnswerWritesNothingAsync`                                                                | Fact | A blank answer writes nothing.                                                                                                                                             |
| `ACaseKeyThatIsNotPlainTextNeverReachesTheAgentAsync`                                           | Fact | A case key that is not plain text never reaches the agent.                                                                                                                 |
| `ACaseAnotherNodeIsWorkingOnIsSkippedAsync`                                                     | Fact | A case another node is working on is skipped.                                                                                                                              |
| `OnlyTheConfiguredNumberOfCasesIsNarratedInACycleAsync`                                         | Fact | Only the configured number of cases is narrated in a cycle.                                                                                                                |
| `TheNarrativePromptCarriesNoPayloadTextAndAsksForBehaviourOnlyAsync`                            | Fact | The narrative prompt carries no payload text and asks for behaviour only.                                                                                                  |
| `ATurnCancelledByTheProviderIsSteppedOverAndTheCycleGoesOnToTheNextCaseAsync`                   | Fact | A turn that the model provider cancels writes nothing for that case, and the cycle goes on to narrate the next case instead of ending.                                     |
| `AStoppingHostStillEndsTheCycleAsync`                                                           | Fact | A stopping host still ends the cycle: a cancelled stopping token is thrown out of the cycle and nothing is written.                                                        |
| `AnAnswerFromATurnInWhichARunFailedWritesNoNarrativeAndTheCaseIsTriedAgainAfterTheBackOffAsync` | Fact | An answer from a turn in which a run failed, as when the provider limits the rate, writes no narrative, and the case is narrated again only after the back-off has passed. |
| `EveryAttemptCountsTowardTheCycleMaximumWhetherOrNotANarrativeIsWrittenAsync`                   | Fact | A refused or silent attempt uses up a place in the per-cycle maximum so a case the model keeps refusing cannot hold the cycle.                                             |
| `AChangeOfFactsIsAskedAgainAtOnceAndASuccessLeavesNoBackOffAsync`                               | Fact | A change of facts is asked again at once despite an earlier refusal, and a success leaves no back-off entry.                                                               |
| `ARequestedRefreshIgnoresTheBackOffAsync`                                                       | Fact | A refresh the analyst asked for is not held back by the back-off.                                                                                                          |

### AskJoobyAutomatedBudgetEvaluationTests

`Jube.Test.Service.Query.AskJoobyAutomatedBudget.AskJoobyAutomatedBudgetEvaluationTests` — 8 tests. Category: Unit.

| Test                                                              | Kind | Verifies                                                                                     |
|-------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `SpendUnderTheTokenBudgetIsNotSpent`                              | Fact | Spend one token under the daily token budget is not spent.                                   |
| `SpendThatReachesTheTokenBudgetIsSpent`                           | Fact | Spend that reaches the daily token budget is spent, and is described as used of limit.       |
| `TheDefaultMeasureIsTokensAndTheDefaultBudgetIsFiveMillion`       | Fact | With nothing set the measure is tokens and the daily budget is five million.                 |
| `CachedInputCountsAtItsWeightAsItDoesInTheTurnBudget`             | Fact | Cached input counts at the cached token weight, as it does in the turn budget.               |
| `CachedInputLargerThanTheInputIsNotAllowedToTurnTheTotalNegative` | Fact | A cached figure larger than the input is held to the input, so the total cannot go negative. |
| `WithCostAsTheMeasureTheCostBudgetDecides`                        | Fact | With cost as the measure and cost recorded, the cost budget decides whatever the tokens.     |
| `WithCostAsTheMeasureButNoCostRecordedTheTokenBudgetStillHolds`   | Fact | With cost as the measure but no cost recorded, the token budget still stops the spend.       |
| `WithCostAsTheMeasureAndNothingSpentTheCostBudgetIsReported`      | Fact | With cost as the measure and nothing spent, the cost budget is the one reported.             |

### AskJoobyAutomatedBudgetServiceTests

`Jube.Test.Service.Query.AskJoobyAutomatedBudget.AskJoobyAutomatedBudgetServiceTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                                       | Kind | Verifies                                                                                                                                             |
|--------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------|
| `SpendIsSummedForTheTenantTheOriginAndTheLastDayOnlyAsync`                                 | Fact | Tokens and cost are summed for one tenant, one kind of automated turn and the last 24 hours, leaving out other tenants, other kinds and older spend. |
| `ATenantThatHasSpentNothingReadsAsZeroAsync`                                               | Fact | A tenant with no automated turns reads as zero tokens and zero cost.                                                                                 |
| `TheNarrativeJobStartsNoTurnOnceTheDailyBudgetIsSpentAndStartsAgainWhenTheSpendIsOldAsync` | Fact | The narrative job asks Ask Jooby nothing once the daily budget is spent, and narrates the case once that spend is more than a day old.               |
| `AStartWithinTheIntervalIsSeenAndAnOlderOneIsNotAsync`                                     | Fact | An automated turn started within the interval is seen, for a user of a tenant only, and one older than the interval is not.                          |
| `TheCheckReadsTheSpendOfTheLastDayAgainstTheSettingsAsync`                                 | Fact | The budget check reads the spend of the last day and reports it spent against a budget it has reached.                                               |

### FirstResponderEvaluatorTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderEvaluatorTests` — 4 tests. Category: Unit.

| Test                                                 | Kind   | Verifies                                                       |
|------------------------------------------------------|--------|----------------------------------------------------------------|
| `AValueIsComparedWithItsThresholdTheWayTheCheckSays` | Theory | A value is compared with its threshold the way the check says. |
| `AValueThatIsNotANumberNeverMatches`                 | Fact   | A value that is not a number never matches.                    |
| `AnUnknownComparisonNeverMatches`                    | Fact   | An unknown comparison never matches.                           |
| `AShareIsAPercentageAndIsNotANumberWithoutAWhole`    | Fact   | A share is a percentage and is not a number without a whole.   |

### FirstResponderCatalogueTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderCatalogueTests` — 6 tests. Category: Unit.

| Test                                                                                        | Kind | Verifies                                                                                                        |
|---------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------|
| `EveryCheckKeyIsUniqueAndStartsWithTheNameOfItsSource`                                      | Fact | Every check key is unique and starts with the name of its source.                                               |
| `EveryCheckSaysWhatItMeansAndInWhatUnit`                                                    | Fact | Every check says what it means and in what unit.                                                                |
| `EverySourceHasAFailedCheckAndEverySourceOfSampledMetricsAFreshnessCheck`                   | Fact | Every source has a failed check and every source of sampled metrics a freshness check.                          |
| `TheHashIsTheSameForTheSameChecksInAnyOrderAndChangesWithAThreshold`                        | Fact | The hash is the same for the same checks in any order and changes with a threshold.                             |
| `ACheckIsFoundByItsKeyAndAnUnknownKeyIsNot`                                                 | Fact | A check is found by its key and an unknown key is not.                                                          |
| `FreshnessIsTheGapToTheEndOfTheWindowAndASourceNeverSampledAlertsOnlyWhenItIsAlwaysSampled` | Fact | Freshness is the gap to the end of the window and a source never sampled alerts only when it is always sampled. |

### FirstResponderCheckSourceTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderCheckSourceTests` — 7 tests. Category: Unit.

| Test                                                                                | Kind | Verifies                                                                                              |
|-------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `RuntimeValuesAreReducedPerNodeOverTheSpanOfItsSamples`                             | Fact | Runtime values are reduced per node over the span of its samples.                                     |
| `RuntimeRatesAreLeftOutWhenANodeHasOnlyOneSampleAndCpuFallsBackToTheProcessorCount` | Fact | Runtime rates are left out when a node has only one sample and cpu falls back to the processor count. |
| `BackgroundJobValuesAreTheLatestStateAndTheShareOfRunsThatFailed`                   | Fact | Background job values are the latest state and the share of runs that failed.                         |
| `QueueValuesFollowTheKindOfQueue`                                                   | Fact | Queue values follow the kind of queue.                                                                |
| `AServerIsUpWhenTheLoadBalancerSaysUpOpenOrNoCheck`                                 | Fact | A server is up when the load balancer says up open or no check.                                       |
| `ServerValuesComeFromTheLatestStatusAndTheCountersOfTheWindow`                      | Fact | Server values come from the latest status and the counters of the window.                             |
| `ReachabilityAndOverlayValuesAreSharesOfTheSamplesInTheWindow`                      | Fact | Reachability and overlay values are shares of the samples in the window.                              |

### FirstResponderAggregateTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderAggregateTests` — 10 tests. Category: Unit.

| Test                                                                          | Kind   | Verifies                                                                                      |
|-------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `TheStatementReadsOnlyTheWindowGroupsBySubjectAndReducesEachMeasureByItsKind` | Fact   | The statement reads only the window groups by subject and reduces each measure by its kind.   |
| `AnAggregateWithNoSubjectIsOneRowForThePlatformAndNoRowWhenNothingWasSampled` | Fact   | An aggregate with no subject is one row for the platform and no row when nothing was sampled. |
| `AnAggregateOfCurrentStateIsNotBoundedByTheWindowAndAnAgeIsMeasuredToItsEnd`  | Fact   | An aggregate of current state is not bounded by the window and an age is measured to its end. |
| `TheLastSampleIsTheNewestRowBeforeTheEndOfTheWindowUnderTheSameFilter`        | Fact   | The last sample is the newest row before the end of the window under the same filter.         |
| `MeasuresAreReadFromTheRowAndAMissingOrEmptyOneIsNoValue`                     | Fact   | Measures are read from the row and a missing or empty one is no value.                        |
| `EachCheckOfABindingIsObservedPerSubjectAndLeftOutWhereItHasNoValue`          | Fact   | Each check of a binding is observed per subject and left out where it has no value.           |
| `AShareIsLeftOutBelowItsMinimumWhole`                                         | Fact   | A share is left out below its minimum whole.                                                  |
| `EveryFamilyIsInTheCatalogueAndEveryAggregateSourceBindsOnlyItsOwnChecks`     | Fact   | Every family is in the catalogue and every aggregate source binds only its own checks.        |
| `TheRespChecksCoverTheOrchestratorTablesWithTheNineChecks`                    | Fact   | The RESP checks cover the orchestrator tables with the nine checks.                           |
| `AnOrchestratorCheckAlertsOnItsOwnMeasure`                                    | Theory | An orchestrator check alerts on its own measure.                                              |

### FirstResponderFamilyTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderFamilyTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                                        | Kind   | Verifies                                                                                                           |
|---------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------|
| `EveryFamilyReadsTheSchemaForAWindowThatEndsNowAndForOneInThePastAsync`                     | Theory | Every family reads the schema for a window that ends now and for one in the past.                                  |
| `TheShareOfInvocationsPastTheImplicitTimeoutAndTheSlowestAreReducedPerModelOnANodeAsync`    | Fact   | The share of invocations past the implicit timeout and the slowest are reduced per model on a node.                |
| `TheWebServersOwnRequestTimeIsReducedPerRouteAndItsQueuedConnectionsPerNodeAsync`           | Fact   | The web servers own request time is reduced per route and its queued connections per node.                         |
| `ANodeDisconnectedFromTheCacheAndDeadlocksInTheDatabaseAreReducedFromStateAndCountersAsync` | Fact   | A node disconnected from the cache and deadlocks in the database are reduced from state and counters.              |
| `AScannerThatDidNotAnswerAndRefusedUploadsAreCountedPerNodeAsync`                           | Fact   | Failed scanner probes, uploads refused unscanned and uploads rejected by the scan are counted apart for each node. |
| `ADeepStalledOrFailingMessageQueueIsReportedPerTenantModelAndQueueAsync`                    | Fact   | A deep, stalled, requeueing or dead lettering message queue is reported for each tenant, model and queue.          |

### FirstResponderHttpChecksTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderHttpChecksTests` — 5 tests. Category: Unit.

| Test                                                     | Kind   | Verifies                                                           |
|----------------------------------------------------------|--------|--------------------------------------------------------------------|
| `OnlyARouteThatHoldsAStreamOpenIsLeftOutOfTheTimings`    | Theory | Only a route that holds a stream open is left out of the timings.  |
| `TheErrorShareStillCountsEveryRequest`                   | Fact   | The error share still counts every request.                        |
| `AStreamingRouteHasNoTimingFindingAndKeepsItsErrorShare` | Fact   | A streaming route has no timing finding and keeps its error share. |
| `TheMeanIsTakenOverTheTimedRequestsAlone`                | Fact   | The mean is taken over the timed requests alone.                   |
| `ATimingCheckSaysThatStreamsAreLeftOut`                  | Theory | A timing check says that streams are left out.                     |

### FirstResponderJobTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderJobTests` — 17 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind | Verifies                                                                                       |
|--------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `NothingIsRunWhenNoReportIsPendingAsync`                                             | Fact | Nothing is run when no report is pending.                                                      |
| `AThreadPoolQueueAndCpuThrottlingOnANodeAreWrittenWithTheirValuesAndThresholdsAsync` | Fact | A thread pool queue and cpu throttling on a node are written with their values and thresholds. |
| `EachMatchCarriesItsValueInTheContrastWindowAndWhetherItMatchedThereAsync`           | Fact | Each match carries its value in the contrast window and whether it matched there.              |
| `AlertsThatDidNotMatchInTheContrastWindowAreCountedAsNewAsync`                       | Fact | Alerts that did not match in the contrast window are counted as new.                           |
| `AContrastWindowThatCannotBeReadLeavesTheMatchesWithoutAContrastAsync`               | Fact | A contrast window that cannot be read leaves the matches without a contrast.                   |
| `SamplesOutsideTheWindowAreNotReadAsync`                                             | Fact | Samples outside the window are not read.                                                       |
| `AJobThatKeepsFailingADeadOutboxRowAndAServerThatIsDownAreAllWrittenAsync`           | Fact | A job that keeps failing a dead outbox row and a server that is down are all written.          |
| `ASourceThatCannotBeReadIsWrittenAsAnAlertAndTheOthersStillRunAsync`                 | Fact | A source that cannot be read is written as an alert and the others still run.                  |
| `MatchesBeyondTheCapAreCountedAndNotWrittenAsync`                                    | Fact | Matches beyond the cap are counted and not written.                                            |
| `AnObservationOfACheckTheSourceDoesNotOwnIsIgnoredAsync`                             | Fact | An observation of a check the source does not own is ignored.                                  |
| `ARunningReportWhoseNodeWentQuietIsFailedAsStaleAndTheNextOneRunsAsync`              | Fact | A running report whose node went quiet is failed as stale and the next one runs.               |
| `APendingReportWaitsWhileAnotherIsRunningAsync`                                      | Fact | A pending report waits while another is running.                                               |
| `AStoppingHostEndsTheRunAndLeavesItToBeRecoveredAsync`                               | Fact | A stopping host ends the run and leaves it to be recovered.                                    |
| `AnOverrideDecidesWhetherACheckMatchesAndTheRunRecordsTheOverridesItUsedAsync`       | Fact | An override decides whether a check matches and the run records the overrides it used.         |
| `ARunningReportWhoseCancelIsRequestedStopsAndIsMarkedCancelledAsync`                 | Fact | A running report whose cancel is requested stops and is marked cancelled.                      |
| `APendingReportIsCancelledOutrightAndIsNeverClaimedAsync`                            | Fact | A pending report is cancelled outright and is never claimed.                                   |
| `ACancelRequestedAgainstAFinishedReportChangesNothingAsync`                          | Fact | A cancel requested against a finished report changes nothing.                                  |

### JobAwaiterTests

`Jube.Test.Service.Query.JobAwait.JobAwaiterTests` — 7 tests. Category: Unit.

| Test                                                          | Kind   | Verifies                                                                  |
|---------------------------------------------------------------|--------|---------------------------------------------------------------------------|
| `AJobThatIsAlreadyFinishedIsReturnedAfterOneReadAsync`        | Fact   | A job that is already finished is returned after one read.                |
| `AJobThatFinishesDuringTheWaitIsReturnedFinishedAsync`        | Fact   | A job that finishes during the wait is returned finished.                 |
| `AJobThatOutlastsTheWaitIsReturnedAsItStandsAsync`            | Fact   | A job that outlasts the wait is returned as it stands.                    |
| `AWaitOfNothingReadsOnceAndReturnsAsync`                      | Fact   | A wait of nothing reads once and returns.                                 |
| `ACancelledWaitThrowsAsync`                                   | Fact   | A cancelled wait throws.                                                  |
| `AWaitIsClampedBetweenNothingAndTheMaximum`                   | Theory | A wait is clamped between nothing and the maximum.                        |
| `TheLongestWaitIsShorterThanTheTimeAnAgentMayGoWithoutOutput` | Fact   | The longest wait is shorter than the time an agent may go without output. |

### SanctionEntryImportJobTests

`Jube.Test.Service.Query.SanctionEntryImportJobs.SanctionEntryImportJobTests` — 7 tests. Category: Service. Collection: Database.

| Test                                                                           | Kind | Verifies                                                                                |
|--------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `NothingIsImportedWhenNoUploadIsWaitingAsync`                                  | Fact | Nothing is imported when no upload is waiting.                                          |
| `AnUploadIsImportedWithItsCountsUnderTheUploadersNameAndItsFileIsEmptiedAsync` | Fact | An upload is imported with its counts under the uploaders name and its file is emptied. |
| `ASecondUploadRemovesTheEntriesTheNewFileNoLongerHoldsAsync`                   | Fact | A second upload removes the entries the new file no longer holds.                       |
| `AnUploadWhoseFileIsNoLongerHeldFailsWithAPlainReasonAsync`                    | Fact | An upload whose file is no longer held fails with a plain reason.                       |
| `AnUploadWaitsWhileAnotherForTheSameSourceIsBeingImportedAsync`                | Fact | An upload waits while another for the same source is being imported.                    |
| `AnUploadWhoseNodeWentQuietIsFailedAsStaleAndTheNextOneIsImportedAsync`        | Fact | An upload whose node went quiet is failed as stale and the next one is imported.        |
| `ALoadByTheSanctionsLoaderIsNeverFailedAsStaleAsync`                           | Fact | A load by the sanctions loader is never failed as stale.                                |

### CaseNarrativeFixTests

`Jube.Test.Service.Query.CaseNarrative.CaseNarrativeFixTests` — 9 tests. Category: Service. Collection: Database.

| Test                                                                         | Kind | Verifies                                                                                                                                  |
|------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------|
| `AnAnalystCanFixANarrativeAndUnfixItAndEachIsAuditedAsync`                   | Fact | An analyst can fix a narrative version and unfix it, and each is recorded as an event on the case.                                        |
| `OnlyOneVersionOfACaseIsFixedAtATimeAsync`                                   | Fact | Fixing a second version of a case unfixes the first, so only one is fixed at a time.                                                      |
| `TheJobStepsOverAFixedNarrativeEvenWhenTheFactsChangeAndResumesOnUnfixAsync` | Fact | The job asks nothing and writes nothing for a fixed narrative even when the facts change, and writes the next version once it is unfixed. |
| `TheReportUsesTheFixedNarrativeWhenThereIsOneAndTheLatestOtherwiseAsync`     | Fact | The narrative given to the report is the fixed version where there is one and the latest otherwise.                                       |
| `OnlyANarrativeCanBeFixedAndOnlyByAPersonWithTheCasePermissionAsync`         | Fact | Only a narrative can be fixed, and only by a user holding the case permission.                                                            |
| `ACaseLockedToSomeoneElseCannotHaveItsNarrativeFixedAsync`                   | Fact | A case locked to someone else cannot have its narrative fixed.                                                                            |
| `RefreshingWritesANewVersionEvenWhenTheFactsAreUnchangedAsync`               | Fact | Refreshing one case writes the next version even when the facts are unchanged.                                                            |
| `RefreshingIsRefusedForAFixedNarrativeAndWhenAskJoobyIsNotAvailableAsync`    | Fact | A refresh is refused for a fixed narrative and when Ask Jooby is not available.                                                           |
| `ARefreshRequestIsAuditedAndRefusedWhenItCannotBeQueuedAsync`                | Fact | A refresh request is recorded as an event when it can be queued and is refused, without an event, when it cannot.                         |

### AttemptBackoffTests

`Jube.Test.Service.Query.CaseNarrative.AttemptBackoffTests` — 3 tests. Category: Unit.

| Test                                                      | Kind | Verifies                                                                                               |
|-----------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `AFailureBacksTheCaseOffForADayOnTheSameFactsOnly`        | Fact | A failure backs the case off for twenty four hours on the same facts hash only, and the entry expires. |
| `ASuccessRemovesTheEntry`                                 | Fact | A success removes the back-off entry.                                                                  |
| `TheDictionaryIsBoundedAndEvictsExpiredThenOldestEntries` | Fact | The back-off dictionary is bounded and evicts expired then oldest entries.                             |

### CaseNarrativeUnitTests

`Jube.Test.Service.Query.CaseNarrative.CaseNarrativeUnitTests` — 3 tests. Category: Unit.

| Test                                                 | Kind   | Verifies                                                      |
|------------------------------------------------------|--------|---------------------------------------------------------------|
| `OnlyPlainTextKeysAreSentToTheAgent`                 | Theory | Only plain text keys are sent to the agent.                   |
| `TheFactsHashChangesWithAnyFactAndIsStableOtherwise` | Fact   | The facts hash changes with any fact and is stable otherwise. |
| `ThePageContextNamesTheCasePairAndNothingElse`       | Fact   | The page context names the case pair and nothing else.        |

## Graph

### GraphBuildJobTests

`Jube.Test.Service.Query.Graph.GraphBuildJobTests` — 11 tests.
Category: Service. Collection: Database.

| Test                                                                               | Kind | Verifies                                                                                   |
|------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `BuildsNodesEdgesAndEventsFromArchiveKeysAndIsIdempotentAsync`                     | Fact | Builds nodes edges and events from archive keys and is idempotent.                         |
| `RetractsAndRebuildsAReprocessedTransactionAsync`                                  | Fact | Retracts and rebuilds areprocessed transaction.                                            |
| `FlagsAHubAboveTheDefinitionThresholdAndReweightsEdgesAsync`                       | Fact | Flags ahub above the definition threshold and reweights edges.                             |
| `AnEdgeDefinitionAddedLaterIsBuiltFromTheTransactionsAlreadyTakenUpByAnotherAsync` | Fact | An edge definition added later is built from the transactions already taken up by another. |
| `ABuildThatFindsNothingNewStillRecordsWhenItRanAsync`                              | Fact | A build that finds nothing new still records when it ran.                                  |
| `ABuildStopsAtTheHorizonAndTakesTheLaterRowsOnceItAdvancesAsync`                   | Fact | A build stops at the horizon and takes the later rows once it advances.                    |
| `ACycleReadsOnlyWhatWasVisibleAtThePreviousCycleAsync`                             | Fact | A cycle reads only what was visible at the previous cycle.                                 |
| `TwoNodesApplyingTheSameTransactionAtOnceCountItOnceAsync`                         | Fact | Two nodes applying the same transaction at once count it once.                             |
| `ATransactionWithAnOlderKeyIdThanTheOldestByDateSampleIsStillBuiltAsync`           | Fact | A transaction whose key id is older than the oldest-by-date sample is still built.         |
| `ACycleThatRanOutOfBatchesBeforeCatchingUpIsNotCompleteAsync`                      | Fact | A build cycle that ran out of batches before catching up is not complete.                  |
| `AnEdgeDefinitionOfOneModelMakesNothingFromTheTransactionsOfAnotherAsync`          | Fact | An edge definition of one model makes nothing from the transactions of another.            |

### GraphServiceTests

`Jube.Test.Service.Query.Graph.GraphServiceTests` — 18 tests.
Category: Service. Collection: Database.

| Test                                                                                  | Kind | Verifies                                                                                                                                                           |
|---------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ReturnsTheRingAroundTheSeedWithEvidenceAndExplodeAgreesAsync`                        | Fact | Returns the ring around the seed with evidence and explode agrees.                                                                                                 |
| `RenderingAKeyValueWithNoNetworkReturnsAnEmptyPictureSayingWhyRatherThanAnErrorAsync` | Fact | Rendering a key value with no network returns an empty picture saying why rather than an error.                                                                    |
| `AMinimumAmountLeavesOutSmallPaymentsAndKeepsIdentityLinksAsync`                      | Fact | A minimum amount leaves out small payments and keeps identity links.                                                                                               |
| `RendersDeterministicallyWithPositionsAndCapturesAHashedPairOfFilesAsync`             | Fact | Renders deterministically with positions and captures a hashed pair of files.                                                                                      |
| `SavesListsOverwritesAndRemovesTheCallersOwnExplorationsAsync`                        | Fact | Saves lists overwrites and removes the callers own explorations.                                                                                                   |
| `CollapsesBeyondTheCapAndHidesRestrictedEdgesWithoutAGrantAsync`                      | Fact | Collapses beyond the cap and hides restricted edges without agrant.                                                                                                |
| `ANeighbourhoodTooLargeToDrawIsRefusedAsAValidationFailureNotAServerErrorAsync`       | Fact | A neighbourhood that is over the cap once collapsed groups are drawn is refused as a validation failure on Query with the RenderTooLarge code, not a server error. |
| `RefusesBadArgumentsUnknownRegistriesAndMissingPermissionAsync`                       | Fact | Refuses bad arguments unknown registries and missing permission.                                                                                                   |
| `TheTraversalPlanUsesTheEdgeIndexesAndNeverScansTheEdgeTableAsync`                    | Fact | The traversal plan uses the edge indexes and never scans the edge table.                                                                                           |
| `CaseNodesAreHiddenFromAViewerWithoutTheCaseWorkflowRolesAsync`                       | Fact | Case nodes, their edges and node facts are absent for a viewer without the case workflow role, and present with it.                                                |
| `APathWhoseOnlyRouteRunsThroughAHiddenCaseNodeIsNotReturnedAsync`                     | Fact | A path whose only route runs through a case node the viewer cannot open is not returned, and is with the role.                                                     |
| `FlowThroughAHiddenCaseNodeIsLeftOutOfTheTranchesAndTheTotalsAsync`                   | Fact | A money tranche into a hidden case node is excluded from tranches, graph nodes, pass-through and the sentence totals.                                              |
| `ExplodeLanesOmitAHiddenCaseNodeAsync`                                                | Fact | Explode lanes omit a hidden case node and keep the visible ones.                                                                                                   |
| `CaseCountsOnANodeFollowTheViewersCaseWorkflowRolesAsync`                             | Fact | Case counts on a node only include cases the viewer holds the workflow and status roles for.                                                                       |
| `RefusesMoreExpandedNodesThanTheCapAndIgnoresForeignNodeIdsAsync`                     | Fact | Refuses more expanded node ids than the cap and ignores unknown or foreign ids.                                                                                    |
| `NodeFactsAndEdgeEvidenceHideRestrictedEdgesFromAViewerWithoutAGrantAsync`            | Fact | Node facts omit restricted definitions and edge evidence is not found for a viewer without a registry grant.                                                       |
| `RefusesAFlowWhoseFanOutAndDepthWouldExplodeAndAnOversizedPinnedPayloadAsync`         | Fact | Refuses a flow whose fan-out raised to the depth exceeds the budget and an oversized pinned payload.                                                               |
| `AWindowEndingWithinTheFirstDaysOfTheCalendarIsARefusalNotAServerErrorAsync`          | Fact | A window ending within the first days of the calendar is a refusal not a server error.                                                                             |

### GraphAnalyticsTests

`Jube.Test.Service.Query.Graph.GraphAnalyticsTests` — 8 tests.
Category: Service. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                                        |
|-----------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------|
| `TheAnalyticsCyclesWriteCommunitiesDistancesAndPatternsTheServicesReadBackAsync`  | Fact | The analytics cycles write communities distances and patterns the services read back.                           |
| `PathsFlowAndRelevanceRankingFollowTheSeededChainAsync`                           | Fact | Paths flow and relevance ranking follow the seeded chain.                                                       |
| `TheNetworkEvidenceFamilyReportsTheCommunityRateAndStaysSilentWithoutAGraphAsync` | Fact | The network evidence family reports the community rate and stays silent without agraph.                         |
| `CaseNodesCaseTagsAndTheQueueFastPathFeedProximityToTagAsync`                     | Fact | Case nodes case tags and the queue fast path feed proximity to tag.                                             |
| `CommunityMembersOmitAHiddenCaseNodeAsync`                                        | Fact | A community's member list omits a hidden case node and keeps the other members.                                 |
| `RestrictedEdgesNeverFeedTheCachedDegreesCommunitiesOrPageRankAsync`              | Fact | With a restricted device definition, cached degree, community, component and page rank are computed without it. |
| `MarkingADefinitionRestrictedRestrictsItsExistingEdgesAtOnceAsync`                | Fact | Marking a definition restricted flips its existing edges to restricted in the same call.                        |
| `CasingAPatternIntoAnUnknownCaseIsNotFoundAndLeavesThePatternUndecidedAsync`      | Fact | Casing a pattern into a case the caller cannot open is not found and leaves the pattern state unchanged.        |

### GraphAnalyticsMapperTests

`Jube.Test.Service.Query.Graph.GraphAnalyticsMapperTests` — 2 tests. Category: Unit.

| Test                                                   | Kind | Verifies                                                        |
|--------------------------------------------------------|------|-----------------------------------------------------------------|
| `ACommunityWithARatioStatesItAgainstTheTenantRate`     | Fact | A community with a ratio states it against the tenant rate.     |
| `ACommunityWithoutARatioOmitsItRatherThanPrintingZero` | Fact | A community without a ratio omits it rather than printing zero. |

### GraphJobsTests

`Jube.Test.Service.Query.Graph.GraphJobsTests` — 14 tests.
Category: Service. Collection: Database.

| Test                                                                                     | Kind | Verifies                                                                                                 |
|------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------|
| `TheRetentionJobCreatesTheMonthlyPartitionsAheadAndNeverDropsCurrentOnesAsync`           | Fact | The retention job creates the monthly partitions ahead and never drops current ones.                     |
| `TheArchiveKeyIndexJobLeavesAValidIndexAndIsIdempotentAsync`                             | Fact | The archive key index job leaves a valid index and is idempotent.                                        |
| `ATimedOutIndexBuildDropsTheInvalidIndexAndReleasesTheAdvisoryLockAsync`                 | Fact | A timed out index build drops the invalid index and releases the advisory lock.                          |
| `AnIndexBuildWithinItsTimeoutOnAScratchTableLeavesAValidIndexAsync`                      | Fact | An index build within its timeout on a scratch table leaves a valid index.                               |
| `TheRetentionJobDeletesEventsOlderThanTheCutoffIncludingThoseInTheDefaultPartitionAsync` | Fact | The retention job deletes events older than the cutoff, including those in the default partition.        |
| `ThePartitionBoundsAreWrittenInTheInvariantCultureWhateverTheCultureOfTheHostAsync`      | Fact | The partition bounds are written in the invariant culture whatever the culture of the host.              |
| `APartitionThatCannotBeCreatedDoesNotStopTheLaterMonthsAndIsReportedAsync`               | Fact | A partition that cannot be created does not stop the later months and is reported.                       |
| `ATenantWhoseCycleFailsDoesNotStopTheTenantsAfterItAndIsReportedAsync`                   | Fact | A tenant whose cycle fails does not stop the tenants after it and is reported.                           |
| `ADistanceCycleThatFailsStillAttemptsEveryTenantAndReportsTheFailureAsync`               | Fact | A failing distance cycle still attempts every tenant, logs each failure and reports it.                  |
| `APatternCycleThatFailsStillAttemptsEveryTenantAndReportsTheFailureAsync`                | Fact | A failing pattern cycle still attempts every tenant, logs each failure and reports it.                   |
| `AHubCycleThatFailsStillAttemptsEveryTenantAndReportsTheFailureAsync`                    | Fact | A failing hubs cycle still attempts every tenant, each with an edge of its own, and reports the failure. |
| `TheHubCycleWaitsForTheWriterLockOfItsTenantBeforeItWritesAsync` | Fact | The hub cycle waits while another transaction holds the writer lock of its tenant, and completes once it is released. |
| `TheDistanceCycleWaitsForTheWriterLockOfItsTenantBeforeItWritesAsync` | Fact | The distance cycle waits while another transaction holds the writer lock of its tenant, and completes once it is released. |
| `TheCommunityCycleWaitsForTheWriterLockOfItsTenantBeforeItWritesAsync` | Fact | The community cycle waits while another transaction holds the writer lock of its tenant, and completes once it is released. |

### GraphCommunityDensityTests

`Jube.Test.Service.Query.Graph.GraphCommunityDensityTests` — 3 tests.
Category: Unit.

| Test                                                | Kind | Verifies                                                    |
|-----------------------------------------------------|------|-------------------------------------------------------------|
| `ACommunityOfFiftyThousandNodesHasAPositiveDensity` | Fact | A community of fifty thousand nodes has a positive density. |
| `ACompleteCommunityHasADensityOfOne`                | Fact | A complete community has a density of one.                  |
| `ACommunityOfOneNodeHasADensityOfZero`              | Fact | A community of one node has a density of zero.              |

### JournalBoundedJsonPathTests

`Jube.Test.Service.Query.CaseKeyJournal.JournalBoundedJsonPathTests` — 4 tests. Category: Unit.

| Test                                                               | Kind | Verifies                                                                    |
|--------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `APlainPathStillSelectsTheValue`                                   | Fact | A plain path still selects the value.                                       |
| `ACatastrophicRegexFilterSelectsNothingInsteadOfHangingOrThrowing` | Fact | A catastrophic regex filter selects nothing instead of hanging or throwing. |
| `ANullDocumentSelectsNothing`                                      | Fact | A null document selects nothing.                                            |
| `TheTransactionKeysReaderSurvivesAStoredCatastrophicPath`          | Fact | The transaction keys reader survives a stored catastrophic path.            |

### GridModelAccessTests

`Jube.Test.Service.Query.GridModel.GridModelAccessTests` — 5 tests. Category: Unit.

| Test                                                                                            | Kind   | Verifies                                                                                                        |
|-------------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------|
| `EveryGridAreaIsPinnedHereSoANewAreaForcesADecisionAboutWhoMaySeeIt`                            | Fact   | Every grid area is pinned here so a new area forces a decision about who may see it.                            |
| `EveryGridAreaResolvesToExactlyOneRealServiceSoARenamedServiceCannotSilentlyBecomeLandlordOnly` | Theory | Every grid area resolves to exactly one real service so a renamed service cannot silently become landlord only. |
| `AMonitoringAreaIsLandlordOnlyWithNoTenantPermission`                                           | Theory | A monitoring area is landlord only with no tenant permission.                                                   |
| `ALoginAuditAreaNeedsPermission35AndIsNotLandlordOnly`                                          | Theory | A login audit area needs permission35 and is not landlord only.                                                 |
| `AnUnknownAreaIsNotKnownAndFailsClosedToLandlordOnly`                                           | Fact   | An unknown area is not known and fails closed to landlord only.                                                 |

### GridModelAuthorizationServiceTests

`Jube.Test.Service.Query.GridModel.GridModelAuthorizationServiceTests` — 6 tests. Category: Service. Collection:
Database.

| Test                                                                      | Kind   | Verifies                                                                         |
|---------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------|
| `MonitoringAreasAreLandlordOnlyAndTheLoginAreasNeedTheUserPermission`     | Fact   | Monitoring areas are landlord only and the login areas need the user permission. |
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                | Theory | Create with null or blank user name throws not authenticated.                    |
| `UnknownAndTenantlessUsersThrowNotAuthenticatedAsync`                     | Fact   | Unknown and tenantless users throw not authenticated.                            |
| `AUserWithoutPermissionIsRefusedEveryAreaWithALocalisedMessageAsync`      | Fact   | A user without permission is refused every area with a localised message.        |
| `AUserHoldingPermission35SeesTheLoginAreasButNotTheLandlordOnlyOnesAsync` | Fact   | A user holding permission35 sees the login areas but not the landlord only ones. |
| `ALandlordSeesEveryAreaAsync`                                             | Fact   | A landlord sees every area.                                                      |

### CaseBulkServiceTests

`Jube.Test.Service.Query.CaseBulk.CaseBulkServiceTests` — 8 tests. Category: Service.

| Test                                                               | Kind | Verifies                                                                                   |
|--------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `CloseClosesEveryOpenCaseWithTheReasonAndNoteAsync`                | Fact | Close closes every open case with the reason and the trimmed note.                         |
| `CloseSkipsAClosedCaseAnUnknownCaseAndIgnoresDuplicatesAsync`      | Fact | Close skips a closed case and an unknown case and ignores duplicate ids.                   |
| `CloseSkipsACaseHeldByAnotherUserAndLeavesItOpenAsync`             | Fact | Close skips a case held by another user and leaves it open.                                |
| `CloseWithoutTheCasePermissionIsForbiddenAsync`                    | Fact | Close without the case permission is forbidden and changes nothing.                        |
| `CloseRefusesAnEmptyListTooManyCasesAndAnUnknownReasonAsync`       | Fact | Close refuses an empty list, more than 500 cases, an unknown reason and an over-long note. |
| `ReassignHandsEveryEligibleCaseToTheAnalystAsync`                  | Fact | Reassign hands every eligible case to the analyst.                                         |
| `ReassignSkipsAClosedCaseAnUnknownCaseAndAnIneligibleAnalystAsync` | Fact | Reassign skips a closed case, an unknown case and an ineligible analyst.                   |
| `ReassignRequiresAnAnalystAsync`                                   | Fact | Reassign requires an analyst.                                                              |

### CaseTriageAnswerTests

`Jube.Test.Service.Query.CaseTriage.CaseTriageAnswerTests` — 6 tests. Category: Unit.

| Test                                            | Kind | Verifies                                                                                                                |
|-------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------|
| `TheThreeOutcomesMapToTheirIds`                 | Unit | confirmed, notconfirmed and inconclusive map to 1, 2 and 0.                                                             |
| `JsonWrappedInProseOrFencesIsFound`             | Unit | JSON inside prose or code fences is found and empty citations dropped.                                                  |
| `UnusableAnswersAreRefused`                     | Unit | Null, empty, non-JSON, unknown outcome, missing or blank reason, non-string outcome and broken JSON all give no answer. |
| `LongTextIsClippedAndEvidenceIsCapped`          | Unit | The rationale is clipped to 4000 characters and evidence to 10 citations of 300.                                        |
| `ThePromptNamesTheCasePairAndForbidsCaseSearch` | Unit | The prompt carries the case key, case key value and case id and tells the agent never to search for the case.           |
| `TheDefinitionHashIsStableAndFullLength`        | Unit | The prompt hash is a stable 64 character SHA-256.                                                                       |

### CaseTriageJobTests

`Jube.Test.Service.Query.CaseTriage.CaseTriageJobTests` — 11 tests. Category: Service.

| Test                                                                                          | Kind    | Verifies                                                                                                                                                    |
|-----------------------------------------------------------------------------------------------|---------|-------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheCycleIsSteppedOverWhenAskJoobyIsNotAvailableAsync`                                        | Service | The cycle is stepped over when ask jooby is not available: nothing is asked and no run is stored.                                                           |
| `AnOpenCaseInAListedWorkflowGetsAPendingRecommendationWithGovernanceEvidenceAsync`            | Service | A pending run is stored with outcome, rationale, evidence, conversation id, facts hash and definition hash.                                                 |
| `AWorkflowThatIsNotListedIsNeverTriagedAsync`                                                 | Service | Unlisted or no workflows are never asked about.                                                                                                             |
| `ACaseTheJobUserHoldsNoRoleGrantForIsNeverTriagedAsync`                                       | Service | A case whose workflow status is not granted to the job user's role is never asked about, so its tools cannot come back empty.                               |
| `ARecommendationIsNotRemadeWhileTheFactsAreUnchangedAsync`                                    | Service | Unchanged facts mean one agent call.                                                                                                                        |
| `ANewNoteChangesTheFactsAndSupersedesThePendingRecommendationAsync`                           | Service | New facts make a new run and the old pending one becomes superseded.                                                                                        |
| `AnUnusableOrSilentAgentWritesNothingAsync`                                                   | Service | A reply that is not the JSON shape, or no reply, stores nothing.                                                                                            |
| `ATurnCancelledByTheProviderIsSteppedOverAndTheCycleGoesOnToTheNextCaseAsync`                 | Service | A turn that the model provider cancels stores no run for that case, and the cycle goes on to recommend for the next case instead of ending.                 |
| `AStoppingHostStillEndsTheCycleAsync`                                                         | Service | A stopping host still ends the cycle: a cancelled stopping token is thrown out of the cycle and no run is stored.                                           |
| `AnAnswerFromATurnInWhichARunFailedStoresNothingHoweverWellFormedItIsAsync`                   | Service | An answer from a turn in which a run failed stores no run and no event even when it is well formed JSON, and the case is recommended for on the next cycle. |
| `AFailedTriageIsNotAskedAgainUntilTheBackOffPassesAndEveryAttemptCountsTowardTheMaximumAsync` | Service | A failed triage attempt counts toward the per-cycle maximum and is not asked again on the same facts until the back-off has passed.                         |

### QaDisagreementSamplingTests

`Jube.Test.Service.Query.CaseTriage.QaDisagreementSamplingTests` — 1 test. Category: Unit.

| Test                                | Kind | Verifies                                                                       |
|-------------------------------------|------|--------------------------------------------------------------------------------|
| `TheRateIsMultipliedAndCappedAtOne` | Unit | The boosted rate is rate times factor, never below the base and never above 1. |

### ReplayMetricsTests

`Jube.Test.Service.Query.CaseTriage.ReplayMetricsTests` — 2 tests. Category: Unit.

| Test                                       | Kind | Verifies                                                                                |
|--------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `EveryKindOfDisagreementIsCountedOnItsOwn` | Unit | Agreed, missed risk, over-escalation, inconclusive and unusable are counted separately. |
| `NothingScoredHasNoRate`                   | Unit | With nothing scored the agreement rate is empty.                                        |

### ReplayVerdictTests

`Jube.Test.Service.Query.CaseTriage.ReplayVerdictTests` — 2 tests. Category: Unit.

| Test                                          | Kind   | Verifies                                                                                                                       |
|-----------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------|
| `EachPairOfOutcomesHasOneVerdict`             | Theory | Each pair of human and recommended outcome has exactly one verdict; an inconclusive answer on a confirmed case is missed risk. |
| `TheVerdictsOfARunAddUpToTheMetricsOfThatRun` | Unit   | The per-case verdicts of a run add up to the agreed, missed risk, over-escalation and unusable counts of its metrics.          |

### ReplayRecommendationTests

`Jube.Test.Service.Query.CaseTriage.ReplayRecommendationTests` — 7 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                                                                        |
|----------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------|
| `ARunInsideEveryThresholdSaysSoAndNothingElse`                       | Unit | A run inside every threshold yields only the within-thresholds recommendation.                                                  |
| `TooFewScoredCasesIsReportedWithTheCountAndTheMinimum`               | Unit | Fewer scored cases than the minimum is reported with the count and the minimum.                                                 |
| `ASingleMissedRiskIsReportedBecauseTheDefaultToleratesNone`          | Unit | One missed risk is reported under the default threshold of zero, with its rate.                                                 |
| `EachRateIsHeldAgainstItsOwnThresholdAndAFigureOnTheThresholdPasses` | Unit | Over-escalation, inconclusive, agreement and unusable are each held against their own threshold; a figure exactly on it passes. |
| `NothingScoredReportsTooFewAndUnusableWithoutDividingByZero`         | Unit | A run with nothing scored reports too few, and unusable answers where there were any, without dividing by zero.                 |
| `TheAuditAddsItsOwnRecommendationsBesideTheFigures`                  | Unit | Disagreements awaiting audit and cases where the audit sided with the agent each add a recommendation.                          |
| `TheThresholdsInForceAreTheOnesGiven`                                | Unit | Lenient thresholds turn a poor run into within-thresholds, so the thresholds given are the ones applied.                        |

### ReplayThresholdsTests

`Jube.Test.Service.Query.CaseTriage.ReplayThresholdsTests` — 3 tests. Category: Unit.

| Test                                         | Kind   | Verifies                                                                                   |
|----------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `WithNothingSetTheDefaultsAreInForce`        | Unit   | With no Environment Variable set the thresholds are 30, 0.1, 0, 0.2, 0.25 and 0.8.         |
| `EachEnvironmentVariableSetsItsOwnThreshold` | Unit   | Each of the six CaseTriageReplay Environment Variables sets its own threshold.             |
| `AValueThatIsNotARateFallsBackToTheDefault`  | Theory | A blank, non-numeric, negative, above-one or NaN value is ignored and the default is used. |

### CaseTriageReplayBundleTests

`Jube.Test.Service.Query.CaseTriage.CaseTriageReplayBundleTests` — 2 tests. Category: Unit.

| Test                                                        | Kind | Verifies                                                                                                      |
|-------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------|
| `TheBundleCarriesOnlyWhatItWasGivenAndNeverTheHumanOutcome` | Unit | The facts bundle holds the transactions, notes and earlier counts it was given and no outcome or closed date. |
| `LongPayloadsAndNotesAreClipped`                            | Unit | Payloads and notes are clipped to their maximum lengths.                                                      |

### CaseTriageReplayJobTests

`Jube.Test.Service.Query.CaseTriage.CaseTriageReplayJobTests` — 4 tests. Category: Service.

| Test                                                                    | Kind    | Verifies                                                                                                                                                                                  |
|-------------------------------------------------------------------------|---------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheModelSeesOnlyTheFactsFromBeforeTheCutOffAndNeverTheOutcomeAsync`    | Service | Archive rows, notes and earlier closed cases after the cut-off, and AI notes, never reach the model; the human outcome, the reason and the evidence are stored beside the recommendation. |
| `AnUnusableAnswerIsRecordedAsUnscoredAndAReplayRunsOnlyOnceAsync`       | Service | An unparseable answer is stored as unscored with no reason or evidence, a custom prompt is used, and a finished replay is not run again.                                                  |
| `AReplayWithNoWorkflowCoversOnlyTheWorkflowsTheRequesterCanAccessAsync` | Service | A replay with no workflow chosen replays only the closed cases of workflows the requester can access, never a workflow they cannot.                                                       |
| `AReplayInterruptedByACancellationIsSettledAsFailedNotLeftRunningAsync` | Fact    | A replay interrupted by a cancellation is settled as failed not left running.                                                                                                             |

### ReportBuilderTests

`Jube.Test.RegulatoryReport.ReportBuilderTests` — 15 tests. Category: Unit.

| Test                                                                         | Kind | Verifies                                                                                                    |
|------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------|
| `AGoodReportIsBuiltValidatedAndHashed`                                       | Unit | A report is built from data, validated against the schema, hashed, and carries no template markup.          |
| `AnOptionalValueThatIsMissingIsLeftOut`                                      | Unit | A missing optional value omits its element.                                                                 |
| `AMissingRequiredValueNamesTheDataPathAndTheTemplateLine`                    | Unit | A missing required value is a mapping issue naming its data path and template line, and no XML is returned. |
| `ARequiredValueInsideAListNamesTheItem`                                      | Unit | The data path of an issue inside a list names the item index.                                               |
| `AnUnknownCodeIsReportedNotGuessed`                                          | Unit | A value not in the code list is reported, never guessed.                                                    |
| `ABadNumberOrDateIsReported`                                                 | Unit | A non-number or non-date is reported once, without a second missing-value issue.                            |
| `AnEmptyRequiredListIsReported`                                              | Unit | An empty required list is reported.                                                                         |
| `HostileTextIsEscapedAndNeverBecomesMarkup`                                  | Unit | Markup in data is escaped in the output.                                                                    |
| `TheSchemaNamesTheFieldThatBreaksIt`                                         | Unit | A schema violation names the element path, line and position.                                               |
| `ExternallyProducedXmlCanBeValidatedAgainstTheProfile`                       | Unit | Validate accepts good XML, rejects wrong XML and reports malformed XML.                                     |
| `AProfileWithoutASchemaOrWithABrokenOneSaysSo`                               | Unit | No schema and an invalid schema are profile issues.                                                         |
| `ABrokenOrDoctypeTemplateIsRefusedBeforeAnythingIsRendered`                  | Unit | A malformed template or one with a DOCTYPE is refused.                                                      |
| `NoDataIsReportedNotThrown`                                                  | Unit | Null data is an issue, not an exception.                                                                    |
| `TheSameDataAlwaysGivesTheSameBytesAndHash`                                  | Unit | The output is deterministic.                                                                                |
| `ASchemaDocumentWhoseRootIsNotASchemaIsReportedAsAnIssueNotAThrownException` | Fact | A schema document whose root is not a schema is reported as an issue not a thrown exception.                |

### TemplateDirectiveTests

`Jube.Test.RegulatoryReport.TemplateDirectiveTests` — 10 tests. Category: Unit.

| Test                                                                   | Kind | Verifies                                                             |
|------------------------------------------------------------------------|------|----------------------------------------------------------------------|
| `IfIncludesTheElementOnlyWhenTheValueIsPresentAndTrue`                 | Unit | jr:if includes an element only for a present, true value.            |
| `DefaultFillsAnEmptyValueAndKeepEmptyKeepsTheElement`                  | Unit | jr:default fills an empty value and jr:keep-empty keeps the element. |
| `PruneDropsAnElementWhoseContentAllVanished`                           | Unit | jr:prune drops an element left empty.                                |
| `EachRepeatsPerItemWithRelativeAndRootPaths`                           | Unit | jr:each repeats per item with relative and root paths.               |
| `IndexedPathsAndFormatsWork`                                           | Unit | Indexed paths and trim, upper, truncate and number formats work.     |
| `FormattingIsCultureInvariant`                                         | Unit | Numbers format the same under a German culture.                      |
| `AListWhereAValueIsExpectedAndAnObjectWhereAListIsExpectedAreReported` | Unit | A list used as a value and an object used as a list are reported.    |
| `UnknownFormatsAndBadAttributeListsAreReported`                        | Unit | Unknown formats and malformed attribute lists are reported.          |
| `ATemplateNestedTooDeepIsRefused`                                      | Unit | A template nested past 64 levels is refused.                         |
| `AnEachOverTooManyItemsIsRefused`                                      | Unit | A list of over 100000 items is refused.                              |

### ReportProfileLoaderTests

`Jube.Test.RegulatoryReport.ReportProfileLoaderTests` — 3 tests. Category: Unit.

| Test                                          | Kind | Verifies                                                                  |
|-----------------------------------------------|------|---------------------------------------------------------------------------|
| `AProfileIsLoadedFromItsFolder`               | Unit | A profile loads its template, schemas and code lists from its folder.     |
| `AFileOutsideTheFolderOrAMissingOneIsRefused` | Unit | A path outside the folder, a missing file and a missing name are refused. |
| `ADirectoryWithoutAProfileIsRefused`          | Unit | A folder without profile.json is refused.                                 |

### FellegiSunterTests

`Jube.Test.Service.Query.GraphEntityResolution.FellegiSunterTests` — 5 tests. Category: Unit.

| Test                                                 | Kind | Verifies                                                                                             |
|------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `WeightsAreTheBaseTwoLogRatiosOfTheProbabilities`    | Unit | Agreement and disagreement weights are base-2 log ratios, with known answers.                        |
| `ARareValueAgreesWithMoreWeightThanACommonOne`       | Unit | Term-frequency adjustment gives a rare value more weight, by exactly the log of the frequency ratio. |
| `ThePosteriorIsThePriorOddsTimesTwoToTheTotalWeight` | Unit | Known-answer posteriors from a prior and weights.                                                    |
| `ExtremesAreClampedAndNeverNaN`                      | Unit | Extreme weights and probabilities clamp and never give NaN.                                          |
| `MoreAgreementNeverLowersTheProbability`             | Unit | Extra agreeing evidence never lowers the posterior.                                                  |

### GraphEntityComparisonTests

`Jube.Test.Service.Query.GraphEntityResolution.GraphEntityComparisonTests` — 8 tests. Category: Unit.

| Test                                                                         | Kind   | Verifies                                                                                   |
|------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `FoldingIgnoresCasePunctuationAndAccents`                                    | Unit   | Folding makes case, punctuation and accents irrelevant.                                    |
| `ValuesThatFoldTheSameAreAnExactAgreementWeightedByHowCommonTheyAre`         | Unit   | An exact agreement weighs more for a rarer value.                                          |
| `NearValuesAreAClosenessAgreementAndFarOnesAreNotACandidate`                 | Unit   | Near and reordered values are close agreements; far or empty ones are not candidates.      |
| `AShareOfEvidenceFromOneNameAloneIsNeverCertain`                             | Unit   | One name alone never reaches the certainty of a hard identifier.                           |
| `ARareValueSharedByTwoNodesOnlyIsRankedAboveACloseAgreementOfTheSameKey`     | Theory | A rare value shared by two nodes only is ranked above a close agreement of the same key.   |
| `TheTwoNodesBeingComparedAreNotCountedAsEvidenceThatTheValueIsCommon`        | Fact   | The two nodes being compared are not counted as evidence that the value is common.         |
| `ARareExactPairClearsTheDefaultMinimumPosteriorAndIsNoLongerCappedBelowHalf` | Fact   | A rare exact pair clears the default minimum posterior and is no longer capped below half. |
| `AValueSharedByManyNodesFallsBelowTheDefaultMinimumPosterior`                | Fact   | A value shared by many nodes falls below the default minimum posterior.                    |

### GraphEntityResolutionTests

`Jube.Test.Service.Query.GraphEntityResolution.GraphEntityResolutionTests` — 7 tests. Category: Service.

| Test                                                                     | Kind    | Verifies                                                                                                               |
|--------------------------------------------------------------------------|---------|------------------------------------------------------------------------------------------------------------------------|
| `TwoNodesSharingAHardIdentifierBecomeAPendingCandidateWithEvidenceAsync` | Service | A shared hard identifier makes one pending candidate with evidence, found once.                                        |
| `AHubAnOversizedClusterAndNodesOfDifferentKeysAreNotCandidatesAsync`     | Service | A hub identifier, a cluster over the maximum and nodes of different keys are not candidates.                           |
| `ConfirmingMergesTheNodesIntoOneResolvedEntityAndUndoTakesItAwayAsync`   | Service | Confirm merges the nodes into the lowest id; undo removes it.                                                          |
| `ConfirmedPairsThatChainAreOneEntityAndRejectionKeepsThemApartAsync`     | Service | Chained confirmed pairs form one entity; a rejected node stays out.                                                    |
| `HardCandidatesAreConfirmedAutomaticallyOnlyWhenSwitchedOnAsync`         | Service | Auto-confirm confirms hard candidates as System and merges them.                                                       |
| `FuzzyCandidatesComeOnlyFromTheConfiguredKeysAndNeverAutoConfirmAsync`   | Service | Fuzzy candidates appear only for configured keys and stay pending even with auto-confirm on.                           |
| `PermissionTenantUnknownAndRepeatedDecisionsAreRefusedAsync`             | Service | Forbidden without permission, not found across tenants or unknown ids, bad input refused, repeated decision conflicts. |

### SignalAnalysisTests

`Jube.Test.Service.Query.ModelGovernance.SignalAnalysisTests` — 5 tests. Category: Unit.

| Test                                                                           | Kind   | Verifies                                                                                                |
|--------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------|
| `EveryTagIsItsOwnColumnWithTheModelsVocabularyFirstAndOtherTagsFoundAfter`     | Fact   | Every tag is its own column, the tags of the model first and other tags found after.                    |
| `ARuleIsSetAgainstEveryTransactionForThePeriodAndThenEachMonthNewestFirst`     | Fact   | A rule is set against every transaction, for the period and then each month newest first.               |
| `ARuleThatFiredInThePeriodButIsNoLongerActiveIsStillShown`                     | Fact   | A rule that fired in the period but is no longer active is still shown.                                 |
| `AScoreIsSetAgainstTheTransactionsThatCarryItAndShowsItsThresholdOrTheDefault` | Theory | A score is set against the transactions that carry it, and shows its threshold or 0.5 when it has none. |
| `TheFirstRowIsAllTransactionsAndAModelWithNoneStillHasItsRulesAndScores`       | Fact   | The first row is all transactions, and a model with none still lists its rules and scores.              |

### ApprovedMonitoringThresholdsTests

`Jube.Test.Service.Query.ModelGovernance.ApprovedMonitoringThresholdsTests` — 2 tests. Category: Unit.

| Test                                                         | Kind | Verifies                                                                                     |
|--------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `TheApprovedValueWinsAndATrainedModelTakesItsInstancesValue` | Fact | Each score reads the approved threshold, and every trained model takes that of its instance. |
| `NothingApprovedOrNoApprovedValueGivesAHalf`                 | Fact | A score with nothing approved, or an approved empty threshold, reads 0.5.                    |

### ModelGovernanceReviewRecipientsTests

`Jube.Test.Service.Query.ModelGovernance.ModelGovernanceReviewRecipientsTests` — 3 tests. Category: Unit.

| Test                                                           | Kind | Verifies                                                                         |
|----------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `AnOwnerWhoIsAHolderAloneIsToldOfTheirOwnModels`               | Fact | An owner holding the model permission is alone told of their overdue models.     |
| `AModelWhoseOwnerIsNotAHolderGoesToEveryHolderOnTopOfTheirOwn` | Fact | Overdue models without an eligible owner go to every holder on top of their own. |
| `NoHoldersGivesNobodyToTell`                                   | Fact | With no holders nobody is told.                                                  |

### ModelGovernanceReviewJobTests

`Jube.Test.Service.Query.ModelGovernance.ModelGovernanceReviewJobTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                  | Kind | Verifies                                                                                                       |
|-----------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `TheOwnerIsToldOfTheirModelsAndEveryHolderOfThoseWithoutAnOwnerAsync` | Fact | The review job notifies the owner of their overdue models and every holder of those without an eligible owner. |

### ModelGovernanceServiceTests

`Jube.Test.Service.Query.ModelGovernance.ModelGovernanceServiceTests` — 10 tests. Category: Service.

| Test                                                          | Kind    | Verifies                                                                                                                                                                                                                                                                                               |
|---------------------------------------------------------------|---------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EachSaveAppendsAVersionAndTheHistoryIsKeptAsync`             | Service | Each save appends a version and the history is kept, newest first.                                                                                                                                                                                                                                     |
| `BadStatementsAndUnknownModelsAreRefusedAsync`                | Service | Blank or oversized owner, purpose and oversight, a bad tier or kind, and an unknown model are refused.                                                                                                                                                                                                 |
| `EveryVerbNeedsThePermissionAndAnotherTenantSeesNothingAsync` | Service | Every verb needs the model permission and another tenant sees nothing.                                                                                                                                                                                                                                 |
| `TheInventoryShowsEveryModelWithItsReviewStatusAsync`         | Service | The inventory lists every model with not recorded, current, due soon or overdue.                                                                                                                                                                                                                       |
| `SignalsCountWhatEachRuleFiredOnByMonthAndByEveryTagAsync`    | Service | Over the period the transactions of the model, those held and declined, and those each activation rule fired on are counted for the whole period and by month, with a count for every tag and for untagged, a transaction outside the period is left out, and the period is kept within 1 to 366 days. |
| `SignalsNeedThePermissionAndAnotherTenantSeesNothingAsync`    | Service | Rules and scores need the model permission and another tenant or an unknown model is refused.                                                                                                                                                                                                          |
| `ReviewStatusIsWorkedOutFromTheNextReviewDate`                | Unit    | The review status follows the next review date, with a 30 day due-soon window.                                                                                                                                                                                                                         |
| `AnOwnerWhoIsNotAnActiveHolderIsRefusedAsync`                 | Service | An owner who is not an active user of the tenant holding the model permission is refused and nothing is saved.                                                                                                                                                                                         |
| `TheOwnerListHoldsOnlyActiveHoldersOfTheCallersTenantAsync`   | Service | The owner list holds only the active, undeleted holders of the model permission in the tenant of the caller, in name order.                                                                                                                                                                            |
| `SavingAStatementLeavesTheThresholdOfTheScoreUntouchedAsync`  | Service | Saving the statement of a score leaves its monitoring threshold and version as they were.                                                                                                                                                                                                              |

### ExecuteSeedQueryTests

`Jube.Test.Service.Query.SeedQueries.ExecuteSeedQueryTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                 | Kind | Verifies                                                                                                                    |
|----------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------|
| `ExecuteAsyncRunsTheSeedWithThePreludeAndRecordsItsUnitRowOnceAsync` | Fact | Executing a boot-time seed through the query runs the prelude first, ends with the done call and records its unit row once. |

### GetSeedAnchorsQueryTests

`Jube.Test.Service.Query.SeedQueries.GetSeedAnchorsQueryTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                            | Kind | Verifies                                                                                                                          |
|-------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------|
| `ExecuteAsyncResolvesTheExampleModelItsWorkflowTheTenantAndTheAdministratorRoleByIdentityAsync` | Fact | The anchors query resolves the example model, its workflow, the tenant and the Administrator role by identity, never by position. |

### GraphEntityMatchReadPermissionTests

`Jube.Test.Service.Query.GraphEntityResolution.GraphEntityMatchReadPermissionTests` — 1 test. Category: Service.

| Test                                                                 | Kind | Verifies                                                                       |
|----------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `EveryPermissionThatRevealsTheEntityResolutionCardCanReadTheMatches` | Fact | Every permission that reveals the entity resolution card can read the matches. |

## Entity analysis model numeric request x path names

### EntityAnalysisModelNumericRequestXPathNamesProjectionTests

`Jube.Test.Service.Query.EntityAnalysisModelNumericRequestXPathNames.EntityAnalysisModelNumericRequestXPathNamesProjectionTests` — 2 tests. Category: Unit.

| Test                                             | Kind | Verifies                                                  |
|--------------------------------------------------|------|-----------------------------------------------------------|
| `OnlyActiveIntegerAndFloatFieldsAreListedByName` | Fact | Only active Integer and Float fields are listed, by name. |
| `TheMapperCarriesTheNameAndTheDataType`          | Fact | The mapper carries the name and the data type.            |

### EntityAnalysisModelNumericRequestXPathNamesServiceTests

`Jube.Test.Service.Query.EntityAnalysisModelNumericRequestXPathNames.EntityAnalysisModelNumericRequestXPathNamesServiceTests` — 9 tests. Category: Service. Collection: Database.

| Test                                                            | Kind   | Verifies                                                  |
|-----------------------------------------------------------------|--------|-----------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`      | Theory | A null or blank user name is not authenticated.           |
| `CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync`       | Fact   | A user with no tenant is not authenticated.               |
| `CreateWithUnknownUserThrowsNotAuthenticatedAsync`              | Fact   | An unknown user is not authenticated.                     |
| `GetAsyncThrowsForbiddenWhenPermissionMissingAsync`             | Fact   | Listing without a permission is forbidden.                |
| `AnyOneOfTheFourPermissionsSufficesAsync`                       | Theory | Any one of the four permissions suffices.                 |
| `UnrelatedPermissionAloneIsForbiddenAsync`                      | Fact   | An unrelated permission alone is forbidden.               |
| `OnlyActiveIntegerAndFloatFieldsOfTheModelAreListedByNameAsync` | Fact   | Only the numeric fields of the model are listed, by name. |
| `AnotherTenantsModelYieldsNothingAsync`                         | Fact   | The model of another tenant yields nothing.               |
| `CatalogueRegistersTheOperation`                                | Fact   | The tool catalogue registers the operation.               |

### FormModelDurationTests

`Jube.Test.Service.Query.FormModel.FormModelDurationTests` — 2 tests. Category: Unit.

| Test                                                       | Kind   | Verifies                                                         |
|------------------------------------------------------------|--------|------------------------------------------------------------------|
| `NoFormFieldIsFixedToAUnitOfTime`                          | Fact   | No editable form field is fixed to a unit of time.               |
| `EveryDurationIsARadioOfIntervalUnitsWithItsValueBesideIt` | Theory | Every duration is a radio of its units with the value beside it. |

## Payment hold

### PaymentHoldHelperTests

`Jube.Test.Service.Query.PaymentHold.PaymentHoldHelperTests` — 5 tests. Category: Unit.

| Test                                                                | Kind   | Verifies                                                                                                           |
|---------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------|
| `TheStatusOfARequestIsReadFromTheHoldAndItsApprovals`               | Theory | A request is awaiting, rejected, approved and not applied, applied or overtaken as the hold and its approvals say. |
| `ARequestOnATransactionThatNoLongerCarriesAHoldIsOvertaken`         | Fact   | A request on a transaction that no longer carries a hold is overtaken.                                             |
| `TheHookThatNamesThePayloadValueIsChosenBeforeTheCatchAll`          | Fact   | The hook that names the payload value is chosen before the catch all, and none where nothing matches.              |
| `WithNoCaseTheDefaultBodyNamesThePaymentHoldAndCarriesNoCaseMember` | Fact   | The default body of a decision outside a case names the payment hold and carries no case member.                   |
| `WithACaseTheDefaultBodyIsUnchanged`                                | Fact   | The default body of a case decision names the case hold with the case id and key.                                  |

### PaymentHoldRegistrationTests

`Jube.Test.Service.Query.PaymentHold.PaymentHoldRegistrationTests` — 4 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                                    |
|-------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `ARequestNeedsAModelAHeldTransactionAnActionAndAReason`                 | Fact | A request needs a model, a held transaction, a known action and a reason.                   |
| `AReasonOverAThousandCharactersIsRefused`                               | Fact | A reason of more than a thousand characters is refused.                                     |
| `BothNewKindsHaveAPlaceInTheApprovalOrder`                              | Fact | Release hooks and held payment requests have a place in the approval order.                 |
| `TheToolsThatCallTheBankSayThatMoneyMovesAndCarryTheApprovalPermission` | Fact | The held payment tools say what moves money and carry the request and approval permissions. |

### HoldNotificationTests

`Jube.Test.Service.Query.PaymentHold.HoldNotificationTests` — 5 tests. Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                       |
|--------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------|
| `AReleaseMessageIsComposedWithEncodedTokensAndWithoutTheReasonOrTheUser` | Fact   | A release message encodes its values and never carries the reason or the user. |
| `NothingIsComposedWhenTheNotificationIsOffOrTheActionHasNoBody`          | Fact   | Nothing is composed when the notification is off or the action has no body.    |
| `ARefusalSendsTheRefusalBody`                                            | Fact   | A refusal sends the refusal body.                                              |
| `APayloadValueCannotAddOrAlterRecipients`                                | Theory | A payload value cannot add or alter recipients.                                |
| `OnlyAddressesAndWholePayloadTokensAreAValidDestination`                 | Theory | Only addresses and whole payload tokens are a valid destination.               |

### HoldDueDateTests

`Jube.Test.Service.Query.PaymentHold.HoldDueDateTests` — 5 tests. Category: Unit.

| Test                                                         | Kind   | Verifies                                                                    |
|--------------------------------------------------------------|--------|-----------------------------------------------------------------------------|
| `NoDueDateIsStampedWithoutAPeriodInRange`                    | Theory | No due date is stamped without a period in range.                           |
| `TheDueDateIsTheStampPlusThePeriodAndSurvivesTheArchiveJson` | Fact   | The due date is the stamp plus the period and is kept on the archived hold. |
| `OnlyAHeldPaymentPastItsDueDateIsOverdue`                    | Theory | Only a held payment past its due date is overdue.                           |
| `TheHoldPeriodIsKeptOnlyOnARangeThatHolds`                   | Fact   | The hold period is kept only on a range that holds.                         |
| `TheFirstResponderReportsEachModelWithOverduePayments`       | Fact   | The First Responder reports each model with overdue payments.               |

Hand-written Vitest rows: `cases/detail/__tests__/holdDueBy.spec.ts` verifies that the case shows the earlier of the
hold period and the case diary, and names the messages sent after a decision.

## Range values (Vitest)

Vitest specs under `Jube.App/Vue/src`, run by `npm run test:unit`. These are hand-written rows.

| Spec                                              | Verifies                                                                                                                                                  |
|---------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------|
| `components/__tests__/LookupField.spec.ts`        | A lookup over ranges keeps a stored value inside its range, emits the minimum when a range is chosen, and holds a typed value whole and inside the range. |
| `components/__tests__/ChildHubs.spec.ts`          | Referenced child areas are drawn in their own card, titled by their group, and not in the pipeline card.                                                  |
| `components/__tests__/CrudPanelRolesHint.spec.ts` | The roles card of a record says what a role does for that kind of record.                                                                                 |
| `process/__tests__/recordProcessHost.spec.ts`     | On a model, Reprocessing and Approval processes are operate cards, and Response Elevation Ranges, Release Hooks and Tags are reference cards.             |

## Payment hold service

### PaymentHoldServiceTests

`Jube.Test.Service.Query.PaymentHold.PaymentHoldServiceTests` — 16 tests. Category: Service. Collection: Database.

| Test                                                                               | Kind   | Verifies                                                                                                                                     |
|------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------|
| `CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync`                         | Theory | Create with null or blank user name throws not authenticated.                                                                                |
| `CreateWithAUserWithoutATenantThrowsNotAuthenticatedAsync`                         | Fact   | Create with a user without a tenant throws not authenticated.                                                                                |
| `ListIsOldestFirstFiltersByStateAndLeavesOutTransactionsWithoutAHoldAsync`         | Fact   | List is oldest first filters by state and leaves out transactions without a hold.                                                            |
| `ListWithoutAPermissionOrForAModelOfAnotherTenantIsRefusedAsync`                   | Fact   | List without a permission or for a model of another tenant is refused.                                                                       |
| `ARequestIsStoredForApprovalAndNothingIsCalledOrMovedAsync`                        | Fact   | A request is stored for approval and nothing is called or moved.                                                                             |
| `ARequestIsRefusedWithoutThePermissionAReasonAHeldPaymentOrAHandlingHookAsync`     | Fact   | A request is refused without the permission a reason a held payment or a handling hook.                                                      |
| `TheMakerCannotApproveTheirOwnRequestButASecondUserCanAndTheHookIsCalledOnceAsync` | Fact   | The maker cannot approve their own request but a second user can and the hook is called once.                                                |
| `ALandlordMayApproveTheirOwnRequestAsync`                                          | Fact   | A landlord may approve their own request.                                                                                                    |
| `AFailedHookLeavesThePaymentHeldAndTheApprovedRequestCanBeAppliedAgainAsync`       | Fact   | A failed hook leaves the payment held and the approved request can be applied again.                                                         |
| `TwoApplicationsAtOnceCallTheHookExactlyOnceAsync`                                 | Fact   | Two applications at once call the hook exactly once.                                                                                         |
| `ARejectedRequestCallsNothingAndOnlyItsMakerCanResubmitItForAFreshApprovalAsync`   | Fact   | A rejected request calls nothing and only its maker can resubmit it for a fresh approval.                                                    |
| `OnlyTheMakerRetractsARequestAndThePaymentCanThenBeRequestedAgainAsync`            | Fact   | Only the maker retracts a request and the payment can then be requested again.                                                               |
| `ARequestOvertakenByAnotherDecisionCallsNothingAsync`                              | Fact   | A request overtaken by another decision calls nothing.                                                                                       |
| `TheGeneralApprovalServiceCannotDecideAHoldRequestAsync`                           | Fact   | The general approval service cannot decide a hold request.                                                                                   |
| `ListFiltersByKeyDueRequestAndRangeAndPagesFromTheOldestAsync`                     | Fact   | The held payment list filters by key value, due state, release request and range, and pages from the overdue and oldest first with a cursor. |
| `ListWithAFilterThatIsNotOfferedIsInvalidAsync`                                    | Theory | A state, due, request filter or limit that is not offered is refused as invalid.                                                             |

### FirstResponderEtcdChecksTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderEtcdChecksTests` — 1 test. Category: Service. Collection: Database.

| Test                                                         | Kind | Verifies                                                           |
|--------------------------------------------------------------|------|--------------------------------------------------------------------|
| `TheNoSpaceAlarmAndTheDatabaseSizeAreReadForEachMemberAsync` | Fact | The no space alarm and the database size are read for each member. |

### FirstResponderRespOrchestratorChecksTests

`Jube.Test.Service.Query.FirstResponder.FirstResponderRespOrchestratorChecksTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                    | Kind | Verifies                                                                                         |
|-----------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `TheOrchestratorAggregatesReadTheLatestStateOfEachInstanceAndTheEventsOfTheWindowAsync` | Fact | The orchestrator aggregates read the latest state of each instance and the events of the window. |
