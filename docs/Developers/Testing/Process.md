---
layout: default
title: Process Engine
nav_order: 27
parent: Testing
grand_parent: Developers
---

# Process Engine

Tests of the process foundation: the deployment guard that every process or decision definition must pass before it
can reach the Fluxnova engine, the start-up check that refuses to run the feature without it, the tenant mapping, the
adapter that speaks the engine's REST API, and the contract tests that exercise that adapter against a real engine.

The contract tests are in the ProcessContract category. They need a running engine and skip themselves unless
`JubeProcessEngineUrl` and `JubeProcessEnginePassword` are set (and optionally `JubeProcessEngineUser`); the `fluxnova`
service of `docker-compose.yml` starts a suitable one, published on `127.0.0.1:8090`.

## The scenario pages as acceptance tests

The pages under Process, Scenarios are the acceptance criteria of the process feature, and are checked three ways.
`ProcessScenarioDocsTests` and `ProcessScenarioDocsSeedTests` (category ProcessDocs, in the end to end slice of CI)
check each page against the code and a migrated database. The Playwright spec
`Jube.App/Vue/e2e/processScenarios.spec.ts` walks the numbered Walkthrough of every page against a live stack with a
real engine as the people the page names, and is left out of the default run: start a stack, wait for the demonstration
seed to start its processes, then from `Jube.App/Vue` run
`JUBE_WALK_BASE_URL=http://127.0.0.1:5001 JUBE_WALK_PASSWORD=<a new password for the four demonstration users> npm run walk`
(`JUBE_WALK_ONLY=slug,slug` limits it, `JUBE_WALK_SHOTS=1` keeps a screenshot per step). The first sign in of each
demonstration user is a forced password change, which the spec performs with the password it is given. Steps it cannot
drive generically (the Models pages, the 30 minute wait of the alert backlog, repeats of an exercise on a second case)
are listed as unautomated in `test-results/process-walk-steps/<slug>.json` together with every gap between a page and
the product.

The walk changes the seeded cases, so a second run needs the seeds back: remove the volumes of the stack and start it
again, or use the second seeded case that most pages name. The scenarios run in an order that keeps the read only ones
first.

### ProcessDefinitionGuardTests

`Jube.Test.Process.ProcessDefinitionGuardTests` — 22 tests. Category: Unit.

| Test                                                                               | Kind   | Verifies                                                                                          |
|------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------|
| `APlainProcessIsAcceptedAndCarriesItsKeyHashAndHistoryLife`                        | Fact   | APlain process is accepted and carries its key hash and history life.                             |
| `ADecisionTableIsAccepted`                                                         | Fact   | ADecision table is accepted.                                                                      |
| `EveryHostileOrUnlistedConstructIsRejectedWithItsOwnFinding`                       | Theory | Every hostile or unlisted construct is rejected with its own finding.                             |
| `ADoctypeIsRefusedBeforeAnyEntityIsExpanded`                                       | Fact   | ADoctype is refused before any entity is expanded.                                                |
| `AnExpansionBombIsRefusedWithoutBeingExpanded`                                     | Fact   | An expansion bomb is refused without being expanded.                                              |
| `MalformedXmlIsRefused`                                                            | Fact   | Malformed xml is refused.                                                                         |
| `AProcessingInstructionIsRefused`                                                  | Fact   | AProcessing instruction is refused.                                                               |
| `AnEmptyDocumentAndAWrongRootAreRefused`                                           | Fact   | An empty document and awrong root are refused.                                                    |
| `EveryProcessMustDeclareAHistoryLifeInRange`                                       | Theory | Every process must declare ahistory life in range.                                                |
| `TheFluxnovaNamespaceIsHeldToTheSameRulesAsCamunda`                                | Fact   | The fluxnova namespace is held to the same rules as camunda.                                      |
| `ExactlyOneProcessIsRequired`                                                      | Fact   | Exactly one process is required.                                                                  |
| `AProcessKeyMustBeSafe`                                                            | Theory | AProcess key must be safe.                                                                        |
| `ADefinitionNameMustBeSafe`                                                        | Theory | ADefinition name must be safe.                                                                    |
| `TheDocumentSizeElementCountAndDepthAreCapped`                                     | Fact   | The document size element count and depth are capped.                                             |
| `ADecisionTableMayNotUseAnotherExpressionLanguage`                                 | Fact   | ADecision table may not use another expression language.                                          |
| `TheNamespaceAttributeTheEngineNeedsIsRequiredSoTheAuthorHearsAtUploadNotAtDeploy` | Fact   | The namespace attribute the engine needs is required so the author hears at upload not at deploy. |
| `ADecisionMustDeclareAHistoryLifeToo`                                              | Fact   | ADecision must declare ahistory life too.                                                         |
| `AFindingCarriesTheLineAndColumnOfTheOffendingElement`                             | Fact   | AFinding carries the line and column of the offending element.                                    |
| `AUserTaskThatSaysNothingIsAWarningThatNamesItAndDoesNotRefuseTheDocument`         | Fact   | A user task that says nothing is a warning that names it and does not refuse the document.        |
| `BlankDocumentationIsNoInstructionAndRealDocumentationSilencesTheWarning`          | Fact   | Blank documentation is no instruction and real documentation silences the warning.                |
| `DocumentationOnSomeOtherElementDoesNotInstructTheUserTask`                        | Fact   | Documentation on some other element does not instruct the user task.                              |
| `EveryUndocumentedUserTaskGetsItsOwnWarningAndABlockingFindingStaysBlocking`       | Fact   | Every undocumented user task gets its own warning and a blocking finding stays blocking.          |

### ProcessGuardExpressionAndCorpusTests

`Jube.Test.Process.ProcessGuardExpressionAndCorpusTests` — 17 tests. Category: Unit.

| Test                                                                            | Kind   | Verifies                                                                                                  |
|---------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------|
| `APlainComparisonOverVariablesIsAcceptedInAFlowCondition`                       | Theory | APlain comparison over variables is accepted in aflow condition.                                          |
| `EveryGadgetShapeIsRefusedInAFlowCondition`                                     | Theory | Every gadget shape is refused in aflow condition.                                                         |
| `AnExpressionHiddenInCdataOrEntitiesIsStillSeenAndRefused`                      | Fact   | An expression hidden in cdata or entities is still seen and refused.                                      |
| `AnExpressionSplitAcrossCharacterDataPiecesOfOneElementIsStillSeenAndRefused`   | Theory | An expression split across text, cdata, comment or child pieces of one element is still seen and refused. |
| `TheCharacterDataOfAnElementIsJudgedAsOneTextWhateverPiecesItIsWrittenIn`       | Fact   | The character data of an element is judged as one text whatever pieces it is written in.                  |
| `AnExpressionInAnyOtherPositionIsRefused`                                       | Theory | An expression in any other position is refused.                                                           |
| `InputAndOutputParametersMayHoldALiteralOrAGrammarSafeExpressionButNothingElse` | Fact   | Input and output parameters hold a literal or bind a variable, and nothing else.                          |
| `ACallActivityToAnotherProcessByPlainKeyIsAcceptedAndItsKeyIsReported`          | Fact   | ACall activity to another process by plain key is accepted and its key is reported.                       |
| `AnUnsafeCallActivityIsRefused`                                                 | Theory | An unsafe call activity is refused.                                                                       |
| `ADecisionTaskNamingAnApprovedStyleKeyIsAcceptedAndItsKeyIsReported`            | Fact   | ADecision task naming an approved style key is accepted and its key is reported.                          |
| `AnUnsafeDecisionTaskIsRefused`                                                 | Theory | An unsafe decision task is refused.                                                                       |
| `AServiceTaskThatCanRaiseAModelledErrorMustHaveAnErrorBoundaryEvent`            | Fact   | AService task that can raise amodelled error must have an error boundary event.                           |
| `ANotifyTaskDoesNotNeedAnErrorBoundaryButEveryOtherFamilyDoes`                  | Fact   | ANotify task does not need an error boundary but every other family does.                                 |
| `TheTopicsADefinitionUsesAreReportedSoTheCatalogueCanCheckThem`                 | Fact   | The topics adefinition uses are reported so the catalogue can check them.                                 |
| `TheKnownDangerousConstructsAreAllRefused`                                      | Theory | The known dangerous constructs are all refused.                                                           |
| `ExternalEntityAndDoctypeVariantsNeverReachTheEngine`                           | Theory | External entity and doctype variants never reach the engine.                                              |
| `AVeryLargeOrVeryDeepDocumentIsRefusedQuickly`                                  | Fact   | AVery large or very deep document is refused quickly.                                                     |

### ConditionParserTests

`Jube.Test.Process.ConditionParserTests` — 3 tests. Category: Unit.

| Test                                                         | Kind   | Verifies                                                                                                                       |
|--------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------|
| `EveryProductionIsParsedAndPrintedFullyBracketed`            | Theory | Every production of the condition language is parsed, printed fully bracketed for the engine and reparses to the same tree.    |
| `AnythingTheGrammarDoesNotProduceIsRefused`                  | Theory | Property access, calls, indexes, symbols, delimiters, reserved names, other white space and look-alike characters are refused. |
| `TheLengthTokenAndDepthLimitsAreRefusalsAndNeverTruncations` | Fact   | The length, word and bracket depth limits refuse and never truncate.                                                           |

### DecisionCellParserTests

`Jube.Test.Process.DecisionCellParserTests` — 3 tests. Category: Unit.

| Test                                                    | Kind   | Verifies                                                                       |
|---------------------------------------------------------|--------|--------------------------------------------------------------------------------|
| `ASimpleUnaryTestIsAccepted`                            | Theory | The permitted decision table tests and ranges are accepted.                    |
| `AnythingElseInAnInputEntryIsRefused`                   | Theory | FEEL contexts, functions, paths, loops, arithmetic and delimiters are refused. |
| `AnInputExpressionIsOneVariableAndAnOutputIsOneLiteral` | Fact   | An input expression is one unreserved variable and an output is one literal.   |

### ProcessDocumentNeutralFormTests

`Jube.Test.Process.ProcessDocumentNeutralFormTests` — 13 tests. Category: Unit.

| Test                                                                                 | Kind   | Verifies                                                                                                  |
|--------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------|
| `TheEngineDocumentHoldsOnlyExpressionsTheServerPrintedAndTheStoredBytesAreUntouched` | Fact   | The engine document holds only server printed expressions and the stored bytes are unchanged.             |
| `ADelimiterIsRefusedHoweverItIsWritten`                                              | Theory | Character references, CDATA and comments do not get a delimiter past the guard, and no finding echoes it. |
| `ADelimiterIsRefusedInEveryTextAttributeAndComment`                                  | Theory | Names, documentation, attributes and comments may not hold a delimiter.                                   |
| `AConditionOutsideTheLanguageIsRefused`                                              | Theory | Undeclared, reserved, non boolean and ungrammatical conditions are refused with their codes.              |
| `ADeclaredVariableIsAcceptedFromEverySource`                                         | Fact   | Variables declared by the process, its form, its steps and the platform are accepted.                     |
| `TheVariablesOfTheProcessMustBePlainUnreservedNames`                                 | Theory | The declared variables of a process must be plain unreserved names.                                       |
| `ABindingIsOnlyEverOneDeclaredVariableName`                                          | Theory | A parameter binding is one declared name with no text.                                                    |
| `ABindingBelongsOnAParameterOnly`                                                    | Fact   | A binding on any other element is refused.                                                                |
| `ATimerIsAnIsoValue`                                                                 | Theory | Timers are ISO 8601 values only.                                                                          |
| `EveryDecisionCellOfTheEngineDocumentSaysItsLanguage`                                | Fact   | The engine copy of a decision table states FEEL on every cell.                                            |
| `ADecisionTableOutsideTheSubsetIsRefused`                                            | Theory | Cells, types and hit policies outside the subset are refused.                                             |
| `TheWriterFailsClosedOnAnExpressionItDidNotPrint`                                    | Fact   | The engine document writer refuses an expression it did not print.                                        |
| `EveryLibraryDefinitionIsInTheNeutralFormAndAccepted`                                | Fact   | Every library definition holds no delimiter and passes the guard.                                         |

### ProcessExpressionChaosTests

`Jube.Test.Process.ProcessExpressionChaosTests` — 3 tests. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                                                                    |
|--------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------|
| `TheParserAndPrinterHoldTheirPropertiesUnderChaosAsync`                        | Fact | 5,000 seeded mutations: only the refusal type escapes, an independent recogniser agrees, output has one printed expression and round trips. |
| `TheDecisionCellParserRaisesOnlyItsOwnRefusalUnderChaosAsync`                  | Fact | 5,000 seeded mutations of decision cells raise only the refusal type.                                                                       |
| `TheGuardAlwaysAnswersAndNeverLetsAnUnprintedExpressionThroughUnderChaosAsync` | Fact | 5,000 seeded documents: the guard always answers, accepted ones hold only printed expressions, refused ones yield nothing to deploy.        |

### ConditionAgreementFixtureTests

`Jube.Test.Process.ConditionAgreementFixtureTests` — 1 test. Category: Unit.

| Test                                                           | Kind | Verifies                                                                                  |
|----------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `TheServerParserAgreesWithTheVerdictsTheBrowserParserIsHeldTo` | Fact | The server parser agrees with the 200 shared inputs the browser parser is tested against. |

### ProcessVariableNamesTests

`Jube.Test.Process.ProcessVariableNamesTests` — 2 tests. Category: Unit.

| Test                                                           | Kind | Verifies                                                                                |
|----------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `ThePrefixIsTheSanitisedActivityIdThenAnUnderscoreThenTheName` | Fact | The prefix is the sanitised activity id, an underscore and the name.                    |
| `TheBrowserMirrorAgreesOverTheSharedFixture`                   | Fact | The editor's mirror of the prefix agrees with the shared fixture the server is held to. |

### ProcessElementTemplatesTests

`Jube.Test.Process.ProcessElementTemplatesTests` — 5 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                              |
|---------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `TheTemplatesCoverAgentCaseNotificationAndFormStepsInTheEditorsOwnSchema` | Fact | The templates cover agent case notification and form steps in the editors own schema. |
| `EveryServiceStepIsAnExternalTaskWhoseTopicComesFromAFixedChoiceList`     | Fact | Every service step is an external task whose topic comes from a fixed choice list.    |
| `EveryTopicATemplateCanEmitIsOneTheGuardAccepts`                          | Fact | Every topic a template can emit is one the guard accepts.                             |
| `EveryAgentTheCatalogueCanOfferProducesATopicTheGuardAccepts`             | Fact | Every agent the catalogue can offer produces a topic the guard accepts.               |
| `TheFormTemplateConstrainsTheFormKeyToTheShapeTheGuardRequires`           | Fact | The form template constrains the form key to the shape the guard requires.            |

### ProcessDefinitionServiceTests

`Jube.Test.Process.ProcessDefinitionServiceTests` — 22 tests. Category: Service.

| Test                                                                                              | Kind | Verifies                                                                                                       |
|---------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `AnAcceptedDocumentBecomesADraftAndARefusedOneIsReportedAndNeverStoredAsync`                      | Fact | An accepted document becomes adraft and arefused one is reported and never stored.                             |
| `OnlyHoldersOfThePermissionsCanAuthorApproveOrReadAsync`                                          | Fact | Only holders of the permissions can author approve or read.                                                    |
| `ADefinitionInOneTenantIsInvisibleToAnotherAsync`                                                 | Fact | ADefinition in one tenant is invisible to another.                                                             |
| `SubmittingNeedsARealRunAsUserInTheSameTenantAndRealPermissionIdsAsync`                           | Fact | Submitting needs areal run as user in the same tenant and real permission ids.                                 |
| `ASubmitterCannotNameARunAsUserWhoHoldsPermissionsTheSubmitterLacksAsync`                         | Fact | A submitter cannot name a run as user who holds permissions the submitter lacks.                               |
| `ApprovalChecksTheSubmitterAgainAndStillNeedsADifferentApproverAsync`                             | Fact | Approval checks the submitter again and still needs a different approver.                                      |
| `AVersionInstalledByTheSystemLibraryIsExemptFromTheRunAsCheckAsync`                               | Fact | A version installed by the system library is exempt from the run as check.                                     |
| `ADecisionTableNeedsNoRunAsUserAndTheMakerCannotBeTheCheckerAsync`                                | Fact | ADecision table needs no run as user and the maker cannot be the checker.                                      |
| `ApprovalDeploysTheGuardedBytesRecordsTheDeploymentAndSupersedesTheOldVersionAsync`               | Fact | Approval deploys the guarded bytes records the deployment and supersedes the old version.                      |
| `AProcessWithNoPurposeStatementIsWarnedAtUploadAndRefusedAtApprovalUntilItHasOneAsync`            | Fact | A process with no purpose statement is warned at upload and refused at approval until it has one.              |
| `APersonStepThatSaysNothingIsWarnedAtUploadAndSubmitAndRefusedAtApprovalUntilItIsDocumentedAsync` | Fact | A person step that says nothing is warned at upload and submit and refused at approval until it is documented. |
| `AnEngineFailureLeavesTheVersionPendingSoApprovalCanBeRetriedAsync`                               | Fact | An engine failure leaves the version pending so approval can be retried.                                       |
| `ADocumentTheGuardNoLongerAcceptsCannotBeApprovedAsync`                                           | Fact | ADocument the guard no longer accepts cannot be approved.                                                      |
| `ADefinitionThatCallsAnUnapprovedProcessOrDecisionCannotBeApprovedAsync`                          | Fact | ADefinition that calls an unapproved process or decision cannot be approved.                                   |
| `RejectionNeedsAReasonAndASubmitterCanRetractButNobodyElseCanAsync`                               | Fact | Rejection needs areason and asubmitter can retract but nobody else can.                                        |
| `RetiringSuspendsTheProcessInTheEngineAndMarksItsApprovedVersionRetiredAsync`                     | Fact | Deleting suspends the process in the engine and marks its approved version deleted.                            |
| `ADecisionTableCannotBeRetiredBecauseTheEngineCannotSuspendItAsync`                               | Fact | ADecision table cannot be deleted because the engine cannot suspend it.                                        |
| `AnApprovedDefinitionMissingFromTheEngineIsRedeployedFromTheCatalogueAsync`                       | Fact | An approved definition missing from the engine is redeployed from the catalogue.                               |
| `AnApprovedDefinitionAlreadyInTheEngineIsLeftAloneAsync`                                          | Fact | An approved definition already in the engine is left alone.                                                    |
| `AnApprovedDefinitionThatNoLongerPassesTheGuardIsSuspendedAndNeverRunAgainAsync`                  | Fact | An approved definition that no longer passes the guard is suspended and never run again.                       |
| `AnEngineThatIsDownLeavesEveryApprovedDefinitionApprovedAsync`                                    | Fact | An engine that is down leaves every approved definition approved.                                              |
| `ADocumentTheScanRefusesIsNeverStoredAsync`                                                       | Fact | A process document the upload scan refuses is never stored, and a cleared one is accepted.                     |

### ProcessHostTests

`Jube.Test.Process.ProcessHostTests` — 34 tests. Category: Service.

| Test                                                                                             | Kind | Verifies                                                                                                                                                                                                                                                                                                 |
|--------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `OnlyAHolderOfTheStartPermissionWhoMeetsTheProcessRequirementsCanStartAnApprovedProcessAsync`    | Fact | Only aholder of the start permission who meets the process requirements can start an approved process.                                                                                                                                                                                                   |
| `RepeatingARequestStartsNothingNewAndAStartThatMayHaveReachedTheEngineIsKeptForTheRetryAsync`    | Fact | Repeating a request starts nothing new and a start that may have reached the engine is kept for the retry.                                                                                                                                                                                               |
| `StartVariablesAreValidatedAndReservedNamesAreRefusedAsync`                                      | Fact | Start variables are validated and reserved names are refused.                                                                                                                                                                                                                                            |
| `ListingShowsOnlyInstancesTheCallerMayStartAndNeverAnotherTenantsAsync`                          | Fact | Listing shows only instances the caller may start and never another tenants.                                                                                                                                                                                                                             |
| `ListingStillWorksAndSaysUnknownWhenTheEngineCannotBeAskedAsync`                                 | Fact | Listing still works and says unknown when the engine cannot be asked.                                                                                                                                                                                                                                    |
| `AHookCanOnlyNameAnApprovedProcessAndOnlyVariablesTheEventExposesAsync`                          | Fact | AHook can only name an approved process and only variables the event exposes.                                                                                                                                                                                                                            |
| `HooksNeedTheirOwnPermissionAndNeverCrossTenantsAsync`                                           | Fact | Hooks need their own permission and never cross tenants.                                                                                                                                                                                                                                                 |
| `AnEventIsWrittenWithOnlyTheVariablesItDeclaresAndReachesTheHookAsync`                           | Fact | An event is written with only the variables it declares and reaches the hook.                                                                                                                                                                                                                            |
| `ARepeatedEventForTheSameBusinessKeyStartsOneInstanceAsync`                                      | Fact | ARepeated event for the same business key starts one instance.                                                                                                                                                                                                                                           |
| `EventsCausedByAProcessStepAreIgnoredUnlessTheHookIsReEntrantAsync`                              | Fact | Events caused by aprocess step are ignored unless the hook is re entrant.                                                                                                                                                                                                                                |
| `DisabledScopedAndOtherTenantHooksDoNotFireAsync`                                                | Fact | Disabled scoped and other tenant hooks do not fire.                                                                                                                                                                                                                                                      |
| `AnEngineOutageDefersTheEventWithoutSpendingAttemptsAndItFiresOnRecoveryAsync`                   | Fact | An engine outage defers the event without spending attempts and it fires on recovery.                                                                                                                                                                                                                    |
| `ARepeatedlyFailingEventBacksOffAndEndsDeadWithAReasonCodeAsync`                                 | Fact | ARepeatedly failing event backs off and ends dead with areason code.                                                                                                                                                                                                                                     |
| `TheStartRateAndConcurrentInstanceCapsDeferInsteadOfDroppingAsync`                               | Fact | The start rate and concurrent instance caps defer instead of dropping.                                                                                                                                                                                                                                   |
| `ACorrelatingHookDeliversTheMessageAndSkipsQuietlyWhenNothingIsWaitingAsync`                     | Fact | ACorrelating hook delivers the message and skips quietly when nothing is waiting.                                                                                                                                                                                                                        |
| `ACorrelatedMessageAndAHookStartAnnounceTheProcessChangesOnTheCaseAndAMissAnnouncesNothingAsync` | Fact | A hook that delivers a message to a waiting process, and a hook that starts one, announce the task, instance and search changes on the case's id for that tenant through the change bus, while a message that found nothing waiting announces nothing. The test runs as the restricted application role. |
| `ARowAbandonedMidProcessingIsPickedUpAgainOnceItsLeaseExpiresAsync`                              | Fact | ARow abandoned mid processing is picked up again once its lease expires.                                                                                                                                                                                                                                 |
| `TheDetailJoinsTheDiagramEngineHistoryIncidentsLedgerAndVariablesWithoutBookkeepingAsync`        | Fact | The detail joins the diagram engine history incidents ledger and variables without bookkeeping.                                                                                                                                                                                                          |
| `AnInstanceOfAProcessTheCallerMayNotStartOrOfAnotherTenantIsNotFoundAsync`                       | Fact | An instance of aprocess the caller may not start or of another tenant is not found.                                                                                                                                                                                                                      |
| `TheDetailStillReturnsWhatJubeKnowsWhenTheEngineCannotBeAskedAsync`                              | Fact | The detail still returns what jube knows when the engine cannot be asked.                                                                                                                                                                                                                                |
| `RetryNeedsPermission84AnOpenIncidentOnAFailedStepAndSetsTheEnginesRetriesAsync`                 | Fact | Retry needs permission84 an open incident on afailed step and sets the engines retries.                                                                                                                                                                                                                  |
| `AFormBoundProcessRunsOncePerSubmissionOfThatFormOnlyAndOrdinaryHooksAreUnchangedAsync`          | Fact | AForm bound process runs once per submission of that form only and ordinary hooks are unchanged.                                                                                                                                                                                                         |
| `AMacroAndAStatusStartTheirProcessesAndADisabledBindingStartsNothingAsync`                       | Fact | AMacro and astatus start their processes and adisabled binding starts nothing.                                                                                                                                                                                                                           |
| `AUseOfAnEntityCausedByAProcessStartsNothingUnlessTheBindingIsReEntrantAsync`                    | Fact | AUse of an entity caused by aprocess starts nothing unless the binding is re entrant.                                                                                                                                                                                                                    |
| `ABindingIsValidatedAgainstTheTenantsEntitiesAndApprovedProcessesAndManagesItsHookAsync`         | Fact | ABinding is validated against the tenants entities and approved processes and manages its hook.                                                                                                                                                                                                          |
| `AnEngineOutageWritesOneWarnForTheTenantAndNotOneForEveryEventAsync`                             | Fact | An engine outage writes one warn for the tenant and not one for every event.                                                                                                                                                                                                                             |
| `ACapacityDeferralWritesAWarnNamingTheReasonAsync`                                               | Fact | A capacity deferral writes a warn naming the reason.                                                                                                                                                                                                                                                     |
| `AStartTheEngineRefusedOutrightIsAbandonedSoItDoesNotBlockTheRetryAsync`                         | Fact | A start the engine refused outright is abandoned so it does not block the retry.                                                                                                                                                                                                                         |
| `TheSweeperAdoptsAnInstanceTheEngineStartedAbandonsOneItNeverSawAndLeavesRecentOnesAsync`        | Fact | The sweeper adopts an instance the engine started, abandons one it never saw and leaves recent ones.                                                                                                                                                                                                     |
| `TheSweeperLeavesAnUnconfirmedInstanceAloneWhileTheEngineCannotBeAskedAsync`                     | Fact | The sweeper leaves an unconfirmed instance alone while the engine cannot be asked.                                                                                                                                                                                                                       |
| `TheSweeperSettlesEveryUnconfirmedRowPagingUntilNoneAreLeftAsync`                                | Fact | The sweeper pages past the first hundred rows and settles every unconfirmed row.                                                                                                                                                                                                                         |
| `ABoundedSweepContinuesAfterRowsItCouldNotSettleAndWrapsWhenItHasReachedTheEndAsync`             | Fact | A bounded sweep carries on after rows it could not settle, from a cursor, and wraps at the end.                                                                                                                                                                                                          |
| `AnOutboxEventAnotherDrainerNowHoldsCannotBeSettledByTheDrainerThatLostItsLeaseAsync`            | Fact | An outbox event another drainer now holds cannot be settled by the drainer that lost its lease.                                                                                                                                                                                                          |
| `ARetryDoesNotAdoptAnEarlierInstanceOfTheSameProcessForTheSameBusinessKeyAsync`                  | Fact | A retry does not adopt an earlier instance of the same process for the same business key.                                                                                                                                                                                                                |

### GetProcessBindingEntityNameQueryTests

`Jube.Test.Process.GetProcessBindingEntityNameQueryTests` — 1 test.
Category: Service. Collection: Database.

| Test                                                    | Kind | Verifies                                                   |
|---------------------------------------------------------|------|------------------------------------------------------------|
| `AStatusWhoseNamesWereImportedAsNullStillResolvesAsync` | Fact | A status whose names were imported as null still resolves. |

### HoldBindingTests

`Jube.Test.Process.HoldBindingTests` — 3 tests. Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                          |
|--------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `TheOnlyEnabledBindingIsUsed`                                            | Fact   | The only enabled hold binding, on the release hook or the case workflow, is used. |
| `WhenBothAreEnabledTheReleaseHookProcessRunsWithTheHigherNumberOfPeople` | Theory | With both enabled the release hook process runs with the higher number of people. |
| `AReleaseHookTakesOnlyTheDecisionsToReleaseAndToRefuse`                  | Fact   | A release hook takes only the decisions to release and to refuse.                 |

### ProcessWorkerOptionsTests

`Jube.Test.Process.ProcessWorkerOptionsTests` — 2 tests.
Category: Unit.

| Test                                                                     | Kind | Verifies                                                                                 |
|--------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `EveryWorkerGetsItsOwnIdEvenWhenTwoRunOnHostsWhoseNamesShareALongPrefix` | Fact | Every worker gets its own id even when two run on hosts whose names share a long prefix. |
| `TheIdIsBuiltWithoutFailingWhateverTheLengthOfTheHostName`               | Fact | The id is built without failing whatever the length of the host name.                    |

### ProcessMonitoringTests

`Jube.Test.Process.ProcessMonitoringTests` — 8 tests. Category: Service.

| Test                                                                                      | Kind | Verifies                                                                                           |
|-------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------|
| `EveryReadNeedsPermission86AndRequeueNeeds84Async`                                        | Fact | Every read needs permission86 and requeue needs84.                                                 |
| `TheStatusJoinsEngineHealthLoadBacklogQueueStepsHooksAndDefinitionsForTheTenantOnlyAsync` | Fact | The status joins engine health load backlog queue steps hooks and definitions for the tenant only. |
| `AnUnreachableOrRefusedEngineIsReportedInWordsAndLoadIsLeftOutAsync`                      | Fact | An unreachable or refused engine is reported in words and load is left out.                        |
| `ALoadFailureLeavesTheStatusWithoutLoadRatherThanFailingAsync`                            | Fact | ALoad failure leaves the status without load rather than failing.                                  |
| `TheOutboxListFiltersByStatusIsTenantScopedAndRefusesAnUnknownStatusAsync`                | Fact | The outbox list filters by status is tenant scoped and refuses an unknown status.                  |
| `RequeueingOnlyRevivesADeadEventOfTheCallersTenantAsync`                                  | Fact | Requeueing only revives adead event of the callers tenant.                                         |
| `CountersMoveWhenWorkHappensAndTheMetricsReadBackAsync`                                   | Fact | Counters move when work happens and the metrics read back.                                         |
| `EmissionsAreCountedListedByProblemAndFoundByBusinessKeyForTheTenantOnlyAsync`            | Fact | Emissions are counted listed by problem and found by business key for the tenant only.             |

### ProcessStartFormDeclarationTests

`Jube.Test.Process.ProcessStartFormDeclarationTests` — 9 tests. Category: Unit.

| Test                                                                              | Kind   | Verifies                                                                                         |
|-----------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------|
| `TheStartFormAndItsVariablesAreReadFromThePropertiesOfTheProcess`                 | Fact   | The start form and its variables are read from the properties of the process.                    |
| `AProcessWithoutAStartFormOrWithAFormOnATaskInsteadHasNone`                       | Fact   | A process without a start form or with a form on a task instead has none.                        |
| `AFormWithoutVariablesCollectsNothingIntoTheProcess`                              | Fact   | A form without variables collects nothing into the process.                                      |
| `TheGuardAcceptsAStartFormAndItsVariables`                                        | Fact   | The guard accepts a start form and its variables.                                                |
| `TheGuardRefusesAStartFormThatIsNotAGuidAndVariablesThatBreakTheRules`            | Theory | The guard refuses a start form that is not a guid and variables that break the rules.            |
| `TheGuardRefusesMoreThanTwentyStartFormVariables`                                 | Fact   | The guard refuses more than twenty start form variables.                                         |
| `TheGuardRefusesAStartFormPropertyOnATaskBecauseItBelongsOnTheProcess`            | Fact   | The guard refuses a start form property on a task because it belongs on the process.             |
| `ThePlatformHealthReviewAsksForItsRecipientsOnItsStartFormAndStillPassesTheGuard` | Fact   | The platform health review asks for its recipients on its start form and still passes the guard. |
| `TheValuesOfAStartFormReachTheProcessWithTheirTypes`                              | Fact   | The values of a start form reach the process with their types.                                   |

### ProcessStartFormTests

`Jube.Test.Process.ProcessStartFormTests` — 8 tests. Category: Service. Collection: Database.

| Test                                                                                     | Kind | Verifies                                                                                            |
|------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `TheOfferedProcessCarriesItsStartFormWhenTheWorkflowOfTheCaseHasItAsync`                 | Fact | The offered process carries its start form when the workflow of the case has it.                    |
| `AFormThatTheWorkflowOfTheCaseDoesNotOwnIsNamedButNotOfferedForSubmissionAsync`          | Fact | A form that the workflow of the case does not own is named but not offered for submission.          |
| `StartingWithAFormSubmitsItOnceAndHandsItsValuesToTheEngineAsync`                        | Fact | Starting with a form submits it once and hands its values to the engine.                            |
| `AFormValueTheFormRefusesStopsTheStartBeforeAnythingIsStartedAsync`                      | Fact | A form value the form refuses stops the start before anything is started.                           |
| `ASubmissionForAnotherFormAnotherCaseOrAProcessWithoutAStartFormIsRefusedAsync`          | Fact | A submission for another form another case or a process without a start form is refused.            |
| `StartingWithoutAnEntryWorksAsBeforeEvenForAProcessThatNamesAStartFormAsync`             | Fact | Starting without an entry works as before even for a process that names a start form.               |
| `TheCaseFormsOfTheTenantAreListedWithTheirWorkflowAndFieldsAndOtherTenantsAreNotAsync`   | Fact | The case forms of the tenant are listed with their workflow and fields and other tenants are not.   |
| `ListingCaseFormsNeedsAPermissionToAuthorOrApproveAndSurvivesAFormThatCannotBeReadAsync` | Fact | Listing case forms needs a permission to author or approve and survives a form that cannot be read. |

### ProcessTaskTests

`Jube.Test.Process.ProcessTaskTests` — 16 tests. Category: Service.

| Test                                                                                         | Kind | Verifies                                                                                                                                                                                                                    |
|----------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `OnlyTasksForTheCallersRoleAndProcessesTheyMayStartAreListedAndAFormTaskCarriesItsCaseAsync` | Fact | Only tasks for the callers role and processes they may start are listed and aform task carries its case.                                                                                                                    |
| `ACaseFormTaskCompletesThroughTheFormEntryServiceOnceAndRecordsTheEntryAsync`                | Fact | ACase form task completes through the form entry service once and records the entry.                                                                                                                                        |
| `TheDeclaredFieldsOfASubmittedFormBecomeTypedProcessVariablesSentWithTheOutcomeAsync`        | Fact | The declared fields of a submitted form become typed process variables sent with the outcome.                                                                                                                               |
| `ARetryAfterTheEngineWasDownCompletesTheTaskWithoutSavingTheEntryAgainAsync`                 | Fact | ARetry after the engine was down completes the task without saving the entry again.                                                                                                                                         |
| `ACompletionLeftByOneUserIsRecordedAgainstTheColleagueWhoCompletesTheReleasedTaskAsync`      | Fact | A completion left by one user is recorded against the colleague who completes the released task.                                                                                                                            |
| `AFormTheValidatorsRefuseLeavesNothingBehindSoTheTaskCanBeSubmittedAgainAsync`               | Fact | AForm the validators refuse leaves nothing behind so the task can be submitted again.                                                                                                                                       |
| `ASubmissionForAnotherCaseOrFormOrNoneAtAllIsRefusedBeforeAnythingIsSavedAsync`              | Fact | ASubmission for another case or form or none at all is refused before anything is saved.                                                                                                                                    |
| `ATaskWithNoFormCompletesWithoutASubmissionAndAnUnseenTaskIsNotFoundAsync`                   | Fact | ATask with no form completes without asubmission and an unseen task is not found.                                                                                                                                           |
| `TheDiagramForATaskNamesItsWaitingActivityAndIsHiddenFromThoseWhoCannotSeeTheTaskAsync`      | Fact | The diagram for atask names its waiting activity and is hidden from those who cannot see the task.                                                                                                                          |
| `ClaimingAndReleasingATaskAnnounceTheChangeOnTheCaseSoOtherOpenPagesRefreshAsync`            | Fact | Claiming and releasing a task each publish a ProcessTask change event naming the case, for the right tenant, so other open pages of the case refresh without being asked. The test runs as the restricted application role. |
| `ClaimingATaskLocksTheCaseToTheClaimerAndTheListSaysWhoHasItAsync`                           | Fact | Claiming atask locks the case to the claimer and the list says who has it.                                                                                                                                                  |
| `AClaimThatTheEngineRefusesGivesTheCaseLockBackAsync`                                        | Fact | AClaim that the engine refuses gives the case lock back.                                                                                                                                                                    |
| `OnlyTheClaimerCanCompleteAClaimedTaskAndCompletingAnUnclaimedOneClaimsItFirstAsync`         | Fact | Only the claimer can complete aclaimed task and completing an unclaimed one claims it first.                                                                                                                                |
| `OnlyTheClaimerOrAnAdministratorCanReleaseATaskAndReleaseGivesTheCaseBackAsync`              | Fact | Only the claimer or an administrator can release atask and release gives the case back.                                                                                                                                     |
| `EveryoneInTheRoleIsToldOnceWhenATaskAppearsAndOnlyTheClaimerKeepsTheNoticeAsync`            | Fact | Everyone in the role is told once when atask appears and only the claimer keeps the notice.                                                                                                                                 |
| `ARoleThatCannotStartTheProcessIsNotToldAboutItsTasksAsync`                                  | Fact | ARole that cannot start the process is not told about its tasks.                                                                                                                                                            |

### ProcessStepWorkerTests

`Jube.Test.Process.ProcessStepWorkerTests` — 12 tests. Category: Service.

| Test                                                                                       | Kind | Verifies                                                                                             |
|--------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `OnlyApprovedTopicsAnExecutorHandlesAreFetchedAndOnlyForTheTenantsThatApprovedThemAsync`   | Fact | Only approved topics an executor handles are fetched and only for the tenants that approved them.    |
| `ACompletedStepRunsOnceRecordsItsOutcomeAndReturnsPrefixedVariablesAsync`                  | Fact | ACompleted step runs once records its outcome and returns prefixed variables.                        |
| `ARedeliveredTaskReplaysTheStoredOutcomeAndNeverRepeatsTheSideEffectAsync`                 | Fact | ARedelivered task replays the stored outcome and never repeats the side effect.                      |
| `AModelledErrorIsRaisedToTheDiagramAndReplayedOnRedeliveryAsync`                           | Fact | AModelled error is raised to the diagram and replayed on redelivery.                                 |
| `AFailedStepIsRetriedByTheEngineWithADecrementedBudgetAndRunsAgainOnRedeliveryAsync`       | Fact | AFailed step is retried by the engine with adecremented budget and runs again on redelivery.         |
| `ATaskFoundStillRunningHasAnUnknownOutcomeAndIsFailedForAPersonWithoutRunningItAgainAsync` | Fact | ATask found still running has an unknown outcome and is failed for aperson without running it again. |
| `AStepRunsAsTheNamedIdentityAndIsRefusedWhenThatUserIsMissingOrInAnotherTenantAsync`       | Fact | AStep runs as the named identity and is refused when that user is missing or in another tenant.      |
| `ATaskFromAnUnrecognisedTenantOrWithNoExecutorFailsWithoutRetriesAsync`                    | Fact | ATask from an unrecognised tenant or with no executor fails without retries.                         |
| `NoMoreStepsRunAtOnceThanTheTenantCapAllowsAsync`                                          | Fact | No more steps run at once than the tenant cap allows.                                                |
| `AFailedLockExtensionIsTriedAgainSoALongStepKeepsItsLockAsync`                             | Fact | A failed lock extension is tried again so a long step keeps its lock.                                |
| `ALongStepKeepsItsLockAndALostLockStopsTheStepAsync`                                       | Fact | ALong step keeps its lock and alost lock stops the step.                                             |
| `AStepStopsWhenTheEngineNoLongerHasTheTaskItWasRunningAsync`                               | Fact | A step stops when the engine no longer has the task it was running.                                  |

### ServiceOperationStepExecutorTests

`Jube.Test.Process.ServiceOperationStepExecutorTests` — 5 tests. Category: Service.

| Test                                                                           | Kind | Verifies                                                                           |
|--------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `OnlyTheTopicsInItsTableAreHandledAsync`                                       | Fact | Only the topics in its table are handled.                                          |
| `AnOperationRunsAsTheRunAsUserAndItsResultReturnsAsJsonAsync`                  | Fact | An operation runs as the run as user and its result returns as json.               |
| `TheSamePermissionRuleAsTheEndpointAppliesAndRefusalIsAModelledErrorAsync`     | Fact | The same permission rule as the endpoint applies and refusal is amodelled error.   |
| `ProcessVariablesBecomeTypedArgumentsAndServiceRefusalsBecomeStepRefusedAsync` | Fact | Process variables become typed arguments and service refusals become step refused. |
| `AnOperationThatIsNotAvailableOnThisDeploymentIsRefusedNotCrashedAsync`        | Fact | An operation that is not available on this deployment is refused not crashed.      |

### CaseProcessEventTests

`Jube.Test.Process.CaseProcessEventTests` — 15 tests. Category: Service.

| Test                                                                                   | Kind | Verifies                                                                                         |
|----------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `ACreatedCaseEmitsOneEventScopedToItsWorkflowWithTheVariablesTheEventDeclaresAsync`    | Fact | ACreated case emits one event scoped to its workflow with the variables the event declares.      |
| `AStatusChangeEmitsAnEventNamingBothStatusesAndWhetherTheEngineMadeItAsync`            | Fact | AStatus change emits an event naming both statuses and whether the engine made it.               |
| `EnteringTheStatusTheCaseIsAlreadyInEmitsNothingFurtherAsync`                          | Fact | Entering the status the case is already in emits nothing further.                                |
| `ClosingACaseWithAnOpenStayEmitsAClosedEventWithTheCloseReasonAsync`                   | Fact | Closing acase with an open stay emits aclosed event with the close reason.                       |
| `AChangeMadeWhileAProcessStepRunsCarriesTheOriginatingInstanceAsync`                   | Fact | AChange made while aprocess step runs carries the originating instance.                          |
| `NothingIsWrittenWhileTheProcessFeatureIsOffAsync`                                     | Fact | Nothing is written while the process feature is off.                                             |
| `AStatusMoveForAnUnknownWorkflowNeverBreaksTheCaseOperationAsync`                      | Fact | AStatus move for an unknown workflow never breaks the case operation.                            |
| `NotesFormsAndAssignmentsEmitTheirOwnEventsWithOnlyDeclaredVariablesAsync`             | Fact | Notes forms and assignments emit their own events with only declared variables.                  |
| `EveryEventKindIsDeclaredWithItsOwnVariablesAndTheNewOnesAreHookable`                  | Fact | Every event kind is declared with its own variables and the new ones are hookable.               |
| `AnEscalationEmitsAStatusChangeAndAnEscalationEventThatNameBothStatusesAsync`          | Fact | An escalation emits astatus change and an escalation event that name both statuses.              |
| `ARecordedChecklistSlaBreachEmitsOneEventNamingTheItemAndItsDueDateAsync`              | Fact | ARecorded checklist sla breach emits one event naming the item and its due date.                 |
| `EveryEventThatReachesTheOutboxIsAlsoTrackedAsJsonThatCanBeSearchedAsync`              | Fact | Every event that reaches the outbox is also tracked as json that can be searched.                |
| `AnEventThatCannotBeTiedToATenantIsTrackedAsSkippedWithAReasonNotDroppedSilentlyAsync` | Fact | An event that cannot be tied to atenant is tracked as skipped with areason not dropped silently. |
| `EveryDecideMethodEmitsItsOwnEventWithOnlyDeclaredVariablesAsync`                      | Fact | Every decide method emits its own event with only declared variables.                            |
| `ReopeningACaseEmitsAReopenedEventBesideTheStatusChangeAsync`                          | Fact | Reopening acase emits areopened event beside the status change.                                  |

### CaseDecisionRequestTests

`Jube.Test.Process.CaseDecisionRequestTests` — 7 tests. Category: Service.

| Test                                                                             | Kind | Verifies                                                                                    |
|----------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `ARequestIsStoredPendingWithItsPayloadAndAFingerprintOfTheCaseAsync`             | Fact | A request is stored pending with its payload and a fingerprint of the case.                 |
| `OnlyOneRequestOfAKindCanBePendingOnACaseButOtherKindsAreIndependentAsync`       | Fact | Only one request of a kind can be pending on a case but other kinds are independent.        |
| `ABadKindPayloadOrCaseIsRefusedAndNothingIsStoredAsync`                          | Fact | A bad kind payload or case is refused and nothing is stored.                                |
| `ARequestOnACaseLockedByAnotherUserIsRefusedAsync`                               | Fact | A request on a case locked by another user is refused.                                      |
| `OnlyTheRequesterOrAnAdministratorCanWithdrawAndOnlyWhilePendingAsync`           | Fact | Only the requester or an administrator can withdraw and only while pending.                 |
| `ASettledRequestNeverChangesAgainAndTheFirstWriterWinsAsync`                     | Fact | A settled request never changes again and the first writer wins.                            |
| `RequestsAreVisibleOnlyToPeopleWhoCanSeeTheCaseAndFilterByStateKindAndCaseAsync` | Fact | Requests are visible only to people who can see the case and filter by state kind and case. |

### CaseDecisionWaitingTests

`Jube.Test.Process.CaseDecisionWaitingTests` — 13 tests. Category: Service.

| Test                                                                             | Kind | Verifies                                                                                                                                                                      |
|----------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ADetailWaitingOnARoleNamesTheStepTheRoleAndThePeopleWhoCanApproveAsync`         | Fact | The decision detail of a request waiting on a role names the step, the role, the time waited and the people who can approve, and tells an eligible approver they can approve. |
| `TheRequesterIsToldTheyCannotApproveAndWhoCanAsync`                              | Fact | The requester reading the detail is not counted as able to approve and is shown who can.                                                                                      |
| `WhenTheRequesterIsTheOnlyPersonInTheRoleTheRequestIsFlaggedAsUnapprovableAsync` | Fact | When the requester is the only person in the role the step waits for, the request is flagged as one only the requester could approve and no approver is named.                |
| `ARoleWithNobodyInItIsUnapprovableButNotBlamedOnTheRequesterAsync`               | Fact | A role with nobody in it leaves the request unapprovable without flagging the requester as the only approver.                                                                 |
| `AMemberWhoseRoleCannotCompleteTasksIsNotCountedAsAnApproverAsync`               | Fact | A member of the role whose role has lost permission 83 is not counted as an approver.                                                                                         |
| `AStepThatNeedsADifferentPersonDoesNotCountThePersonWhoStartedTheProcessAsync`   | Fact | A step marked different person does not count the person who started the process as an approver.                                                                              |
| `AStepWaitingOnATimerHasNoApproversToNameAsync`                                  | Fact | A step waiting on a timer reports that the approvers are not known and names none.                                                                                            |
| `ASettledRequestResolvesNoApproversAsync`                                        | Fact | A request that has been withdrawn resolves no approvers in its detail.                                                                                                        |
| `TheWaitingListHoldsPendingRequestsWithProcessStepAndApproverFactsAsync`         | Fact | The waiting list holds a pending request with its case key, kind, requester, process name, step, who it waits for and the approver facts.                                     |
| `TheWaitingListDropsARequestOnceItIsWithdrawnAsync`                              | Fact | The waiting list drops a request as soon as it is withdrawn.                                                                                                                  |
| `TheWaitingListNeverShowsAnotherTenantsRequestsAsync`                            | Fact | The waiting list never shows another tenant's requests.                                                                                                                       |
| `TheWaitingListNeedsTheCasePermissionAsync`                                      | Fact | The waiting list is refused to a user without the case permission.                                                                                                            |
| `AWorkflowWithNoDecisionBindingHasNothingWaitingAsync`                           | Fact | A workflow with no decision binding has nothing in the waiting list.                                                                                                          |

### CaseGovernedCloseTests

`Jube.Test.Process.CaseGovernedCloseTests` — 24 tests. Category: Service.

| Test                                                                                   | Kind | Verifies                                                                                          |
|----------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `ACloseWithNoBindingStillClosesTheCaseAtOnceAsync`                                     | Fact | A close with no binding still closes the case at once.                                            |
| `ABoundCloseStoresARequestStartsTheProcessAndLeavesTheCaseOpenAsync`                   | Fact | A bound close stores a request starts the process and leaves the case open.                       |
| `ASecondCloseWhileOneIsPendingReportsTheSameRequestAndStartsNothingAsync`              | Fact | A second close while one is pending reports the same request and starts nothing.                  |
| `WithNoEngineACloseIsRefusedAndNothingIsStoredOrChangedAsync`                          | Fact | With no engine a close is refused and nothing is stored or changed.                               |
| `WhenTheProcessWillNotStartTheCloseIsRefusedAndTheRequestIsMarkedFailedAsync`          | Fact | When the process will not start the close is refused and the request is marked failed.            |
| `OnlyTheCloseIsGatedSoOtherChangesToABoundCaseStillWorkAsync`                          | Fact | Only the close is gated so other changes to a bound case still work.                              |
| `AProcessStepThatClosesACaseIsGatedLikeEveryOtherCallerAsync`                          | Fact | A process step that closes a case is gated like every other caller.                               |
| `ApplyNeedsAnApproverWhoIsNotTheRequesterAndLeavesTheRequestPendingAsync`              | Fact | Apply needs an approver who is not the requester and leaves the request pending.                  |
| `ApplyByAnApprovedProcessClosesTheCaseAsTheRequesterAndMarksTheRequestAppliedAsync`    | Fact | Apply by an approved process closes the case as the requester and marks the request applied.      |
| `ADiagramCanRaiseTheNumberOfApproversButNeverLowerTheMinimumAsync`                     | Fact | A diagram can raise the number of approvers but never lower the minimum.                          |
| `ACaseThatChangedAfterTheRequestFailsTheRequestNotTheCaseAsync`                        | Fact | A case that changed after the request fails the request not the case.                             |
| `ARejectedRequestLeavesTheCaseOpenWithTheReasonRecordedAsync`                          | Fact | A rejected request leaves the case open with the reason recorded.                                 |
| `AStepCannotActOnARequestThatBelongsToAnotherProcessInstanceAsync`                     | Fact | A step cannot act on a request that belongs to another process instance.                          |
| `WithdrawingARequestCancelsItsProcessInstanceAndNothingCanApplyItAfterwardsAsync`      | Fact | Withdrawing a request cancels its process instance and nothing can apply it afterwards.           |
| `ACloseBindingNeedsAnApprovedProcessThatCanApplyAndIsNotMixedUpWithStartBindingsAsync` | Fact | A close binding needs an approved process that can apply and is not mixed up with start bindings. |
| `ADisabledCloseBindingDoesNotGateAsync`                                                | Fact | A disabled close binding does not gate.                                                           |
| `ARequestsDetailCarriesItsDiagramItsStepsAndWhoReviewedItAsync`                        | Fact | A requests detail carries its diagram its steps and who reviewed it.                              |
| `ARequestWhoseProcessNeverStartedHasADetailWithNoDiagramAndOnlyCaseViewersSeeItAsync`  | Fact | A request whose process never started has a detail with no diagram and only case viewers see it.  |
| `ARealEngineRunsTheReviewAndTheApprovedCloseIsAppliedByTheWorkerAsync`                 | Fact | A real engine runs the review and the approved close is applied by the worker.                    |
| `ARealEngineRoutesAnUnapprovedApplyDownTheDiagramsErrorPathAndLeavesTheCaseOpenAsync`  | Fact | A real engine routes an unapproved apply down the diagrams error path and leaves the case open.   |
| `ARealEngineInstanceIsCancelledWhenTheRequestIsWithdrawnAsync`                         | Fact | A real engine instance is cancelled when the request is withdrawn.                                |
| `AWithdrawalThatArrivesWhileTheApplyIsRunningWaitsForItAndIsRefusedAsync`              | Fact | A withdrawal that arrives while the apply is running waits for it and is refused.                 |
| `AnApplyThatMeetsAnExpiredRequestDoesNotApplyItAsync`                                  | Fact | An apply that meets an expired request does not apply it.                                         |
| `ARequestAbandonedWhileTheProcessWasStartingIsMarkedFailedAndDoesNotBlockANewOneAsync` | Fact | A request abandoned while the process was starting is marked failed and does not block a new one. |

### ProcessTaskCaseLockTests

`Jube.Test.Process.ProcessTaskCaseLockTests` — 4 tests. Category: Service.

| Test                                                                             | Kind | Verifies                                                                                 |
|----------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `ReassigningToAnotherPersonLocksTheUnlockedCaseToThemAndNotToTheSupervisorAsync` | Fact | Reassigning to another person locks the unlocked case to them and not to the supervisor. |
| `ReassigningTakesTheCaseFromThePreviousAssigneeAsync`                            | Fact | Reassigning takes the case from the previous assignee.                                   |
| `AReassignerWithoutCaseSupervisionIsRefusedAndTheCaseIsNotLockedToThemAsync`     | Fact | A reassigner without case supervision is refused and the case is not locked to them.     |
| `ClaimingLocksToTheClaimantAndReleasingUnlocksAsync`                             | Fact | Claiming locks to the claimant and releasing unlocks.                                    |

### CaseGovernedMethodsTests

`Jube.Test.Process.CaseGovernedMethodsTests` — 11 tests. Category: Service.

| Test                                                                       | Kind | Verifies                                                                            |
|----------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `AStatusMoveIntoABoundStatusIsHeldForReviewAndAppliedWhenApprovedAsync`    | Fact | A status move into a bound status is held for review and applied when approved.     |
| `AStatusMoveIntoAnUnboundStatusIsMadeAtOnceAsync`                          | Fact | A status move into an unbound status is made at once.                               |
| `AReopenOfAClosedCaseIsHeldForReviewAndAppliedWhenApprovedAsync`           | Fact | A reopen of a closed case is held for review and applied when approved.             |
| `ACloseBindingDoesNotGateAReopenAndDifferentKindsDoNotBlockEachOtherAsync` | Fact | A close binding does not gate a reopen and different kinds do not block each other. |
| `ARefusalOfAHeldPaymentIsHeldForReviewAndRecordedWhenApprovedAsync`        | Fact | A refusal of a held payment is held for review and recorded when approved.          |
| `ARunOfABoundMacroIsHeldForReviewAndRunWhenApprovedAsync`                  | Fact | A run of a bound macro is held for review and run when approved.                    |
| `ASubmissionOfABoundFormIsHeldForReviewAndStoredOnlyWhenApprovedAsync`     | Fact | A submission of a bound form is held for review and stored only when approved.      |
| `ANoteFiledUnderABoundActionIsHeldForReviewAndAddedOnlyWhenApprovedAsync`  | Fact | A note filed under a bound action is held for review and added only when approved.  |
| `AnActionCanStartAProcessWhenANoteIsFiledAndTheEventNamesTheActionAsync`   | Fact | An action can start a process when a note is filed and the event names the action.  |
| `EachDecisionHasItsOwnBindingAndOnlyValidCombinationsAreAcceptedAsync`     | Fact | Each decision has its own binding and only valid combinations are accepted.         |
| `EveryUngatedApplyIsReachedOnlyFromTheDecisionStep`                        | Fact | Every ungated apply is reached only from the decision step.                         |

### CaseOpenStepGateTests

`Jube.Test.Process.CaseOpenStepGateTests` — 17 tests. Category: Service. Collection: Database.

The open next step gate of the case: closing or moving a case is refused while a running process of the case has an open
person task, with the same refusal, banner data, override and audit as open checklist items. The tests run the case
service under the restricted application role against a recording engine.

| Test                                                                                            | Kind | Verifies                                                                                                                                                                                                                                             |
|-------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ACaseWithAnOpenUnclaimedStepCannotBeClosedAndTheRefusalNamesTheStepAndTheProcessAsync`         | Fact | Closing a case that has an unclaimed open person task is refused with ChecklistIncomplete, the open step is returned with its step name and process name, the message names both, the case stays open and one Move blocked audit row names the step. |
| `AStepHeldByAnotherPersonStillBlocksAndTheMessageSaysWhoHoldsItAsync`                           | Fact | A task held by a different person still blocks, and both the refusal and its message say who holds it.                                                                                                                                               |
| `ChangingTheStatusIsRefusedWhileAStepIsOpenExactlyAsClosingIsAsync`                             | Fact | Moving the case to another status is refused for an open step exactly as closing is, and the status does not change.                                                                                                                                 |
| `TheGateClearsTheMomentTheTaskIsCompletedWithNoWaitAsync`                                       | Fact | The same close that was refused succeeds as soon as the engine reports the task completed, with no refresh in between.                                                                                                                               |
| `TheGateClearsWhenTheProcessEndsAsync`                                                          | Fact | The gate clears when the process instance ends, because the open task is then no longer in the engine.                                                                                                                                               |
| `TheTasksOfASuspendedProcessInstanceDoNotBlockAsync`                                            | Fact | The tasks of a suspended process instance do not hold the case.                                                                                                                                                                                      |
| `ARunningProcessWaitingOnATimerOrAMessageHasNoUserTaskAndDoesNotBlockAsync`                     | Fact | A running process with no person task, as when it waits on a timer or a message, does not hold the case.                                                                                                                                             |
| `OnlyTheStepsOfThisCaseBlockItAsync`                                                            | Fact | An open step on another case, even in the same tenant, does not hold this one.                                                                                                                                                                       |
| `AProcessStepThatClosesTheCaseIsNotBlockedByItsOwnOpenTaskButAnotherProcessIsAsync`             | Fact | A close made on behalf of one process instance ignores that instance's own open task but is still refused for the open steps of any other instance, and an unrelated origin is held by all of them.                                                  |
| `TheProcessEngineClosingTheCaseThroughTheCaseCloseStepIsNotDeadlockedByItsOwnTaskAsync`         | Fact | The real case close step of the engine, run as the process user under the restricted role, is refused when it comes from a different instance and closes the case when it comes from the instance whose own task is open.                            |
| `WhenTheEngineCannotBeAskedWhileAProcessIsRunningTheMoveIsRefusedAndTheCaseStaysOpenAsync`      | Fact | With a running process and an engine that cannot be asked, the move is refused with ProcessStepGateUnavailable and the case stays open, and it closes once the engine answers again.                                                                 |
| `WithNoEngineEnabledTheGateNeverCallsItAndNeverFailsClosedEvenIfAStaleInstanceRowExistsAsync`   | Fact | With no engine registered the gate never calls the engine and never fails closed, even when a process instance row exists for the case.                                                                                                              |
| `TheMinimalCaseWithNoProcessNoBindingAndNoChecklistIsTakenNotedEscalatedAndClosedAsBeforeAsync` | Fact | A case with no process, no binding and no checklist items is taken, moved to another status and closed under the restricted role with no refusal, no gate audit row and no open steps reported.                                                      |
| `ACaseThatNeverRanAProcessClosesEvenWhenNoEngineIsConfiguredAsync`                              | Fact | A case that never ran a process closes without the engine being asked, even when the engine would fail.                                                                                                                                              |
| `TheChecklistViewListsTheOpenStepsAndSaysWhenTheEngineCouldNotBeAskedAsync`                     | Fact | The checklist view lists each open step with its task, step, process and holder, and reports that the steps are unknown, listing none, when the engine cannot be asked.                                                                              |
| `ASupervisorWithThePermissionCanOverrideOpenStepsWithAReasonAndTheMoveThenSucceedsOnceAsync`    | Fact | A person without permission 71 cannot override, a supervisor with it can grant one override that names the open step, the move then succeeds, the override is consumed and an override audit row is written.                                         |
| `AnOverrideNeedsSomethingOpenAndOpenStepsAloneCountAsSomethingAsync`                            | Fact | An override is refused when nothing is open and is accepted when only a process step is open.                                                                                                                                                        |

### ProcessHookDescriptionTests

`Jube.Test.Process.ProcessHookDescriptionTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                      | Kind   | Verifies                                                     |
|-----------------------------------------------------------|--------|--------------------------------------------------------------|
| `DescriptionRoundTripsThroughSaveGetListAndUpdateAsync`   | Fact   | Description round trips through save get list and update.    |
| `ADescriptionOfFiveHundredAndOneCharactersIsRefusedAsync` | Fact   | A description of five hundred and one characters is refused. |
| `AnEmptyOrNullDescriptionIsAcceptedAsync`                 | Theory | An empty or null description is accepted.                    |

### CaseCompletionPolicyAndExpiryTests

`Jube.Test.Process.CaseCompletionPolicyAndExpiryTests` — 14 tests. Category: Service.

| Test                                                                                          | Kind | Verifies                                                                                                   |
|-----------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------|
| `AHookOrBindingCanHoldACaseOnlyWithAPolicyThatMakesSenseForItAsync`                           | Fact | A hook or binding can hold a case only with a policy that makes sense for it.                              |
| `ACaseCannotBeClosedWhileAProcessThatHoldsItIsRunningAsync`                                   | Fact | A case cannot be closed while a process that holds it is running.                                          |
| `TheHoldLiftsWhenTheEngineSaysTheProcessHasFinishedAndTheEndIsRecordedAsync`                  | Fact | The hold lifts when the engine says the process has finished and the end is recorded.                      |
| `WhenTheEngineCannotBeAskedTheHoldStaysBecauseTheOtherChoiceIsToLetACaseCloseUnreviewedAsync` | Fact | When the engine cannot be asked the hold stays because the other choice is to let a case close unreviewed. |
| `OnlyInstancesWithAPolicyForThisCaseHoldItAsync`                                              | Fact | Only instances with a policy for this case hold it.                                                        |
| `AStatusBoundProcessHoldsTheCaseInThatStatusOnlyAndNeverBlocksAClosingPolicyAsync`            | Fact | A status bound process holds the case in that status only and never blocks a closing policy.               |
| `AnAdministratorCanCancelAHoldingProcessWithAReasonAndTheCaseIsFreedAsync`                    | Fact | An administrator can cancel a holding process with a reason and the case is freed.                         |
| `ADecisionBindingWithAnExpiryStampsWhenEachRequestWillExpireAsync`                            | Fact | A decision binding with an expiry stamps when each request will expire.                                    |
| `ARequestPastItsExpiryIsExpiredItsProcessCancelledAndTheRequesterToldAsync`                   | Fact | A request past its expiry is expired its process cancelled and the requester told.                         |
| `ARequestThatIsNotYetDueIsLeftAloneByTheSweeperAsync`                                         | Fact | A request that is not yet due is left alone by the sweeper.                                                |
| `TheExpireStepSettlesAPendingRequestAsExpiredAndTellsTheRequesterAsync`                       | Fact | The expire step settles a pending request as expired and tells the requester.                              |
| `ARejectionTellsTheRequesterWhyAndAFailedApplyTellsThemTooAsync`                              | Fact | A rejection tells the requester why and a failed apply tells them too.                                     |
| `AnAdministratorWithdrawingSomeoneElsesRequestTellsThemButWithdrawingYourOwnDoesNotAsync`     | Fact | An administrator withdrawing someone elses request tells them but withdrawing your own does not.           |
| `AnInstanceBeyondTheNewestFiftyTheEngineListedIsNeverTakenForOneThatEndedAsync`               | Fact | An instance beyond the newest fifty the engine listed is never taken for one that ended.                   |

### ProcessLibraryAndOutcomeTests

`Jube.Test.Process.ProcessLibraryAndOutcomeTests` — 16 tests. Category: Service.

| Test                                                                                                          | Kind | Verifies                                                                                                                                                                                                                                                                         |
|---------------------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryLibraryProcessPassesTheDeploymentGuardAndUsesOnlyTheDecisionTopicsItNeeds`                              | Fact | Every library process passes the deployment guard and uses only the decision topics it needs.                                                                                                                                                                                    |
| `ThePlatformHealthReviewUsesTheAgentAndEmailTopicsAndTheAgentIsOneThatExists`                                 | Fact | The platform health review uses the agent and email topics and the agent is one that exists.                                                                                                                                                                                     |
| `ALibraryProcessAddedLaterIsInstalledForATenantThatAlreadyHasTheLibraryAsync`                                 | Fact | A library process added later is installed for a tenant that already has the library.                                                                                                                                                                                            |
| `AVersionTheCatalogueSuspendedForTheGuardIsReplacedByANewApprovedOneAsync`                                    | Fact | A library version the catalogue reconciler suspended itself (guard refusal or hash mismatch) is replaced by a new approved version at the next install, the suspended row kept as history.                                                                                       |
| `AVersionAPersonSuspendedIsNeverReplacedByTheLibraryAsync`                                                    | Fact | A version suspended for any other reason or submitted by someone else is left alone.                                                                                                                                                                                             |
| `AnOldInstallerVersionIsUpgradedToANewApprovedOneAndTheOldIsSupersededAsync`                                  | Fact | An old installer version is upgraded to a new approved one and the old is superseded.                                                                                                                                                                                            |
| `TheDocumentedBpmnOfEveryLibraryProcessInstallsAsTheNextVersionWithTheOldSupersededAndNoHooksDuplicatedAsync` | Fact | With every library process aged to an older content hash, installing again adds version 2 of each as approved with the documented diagram, supersedes version 1 without deleting it, a second install adds nothing, and the hooks and bindings of the tenant are not duplicated. |
| `AVersionATenantEditedIsNeverReplacedByTheLibraryAsync`                                                       | Fact | A version a tenant edited is never replaced by the library.                                                                                                                                                                                                                      |
| `TheLibraryIsInstalledOncePerTenantApprovedAndReadyToBindAsync`                                               | Fact | The library is installed once per tenant approved and ready to bind.                                                                                                                                                                                                             |
| `RenamingADemonstrationHookDoesNotBringTheOriginalBackAsync`                                                  | Fact | Renaming a demonstration hook does not bring the original back.                                                                                                                                                                                                                  |
| `OnlyTheDemonstrationWorkflowIsBoundAndOnlyTheCloseBindingIsSwitchedOnAsync`                                  | Fact | Only the demonstration workflow is bound and only the close binding is switched on.                                                                                                                                                                                              |
| `ACompletionCarriesItsOutcomeAndReasonToTheProcessAndAnInvalidOutcomeIsRefusedAsync`                          | Fact | A completion carries its outcome and reason to the process and an invalid outcome is refused.                                                                                                                                                                                    |
| `ARejectStepWithNoReasonOfItsOwnUsesTheReviewersReasonAsync`                                                  | Fact | A reject step with no reason of its own uses the reviewers reason.                                                                                                                                                                                                               |
| `TheLibraryProcessAppliesOnApprovalAndRejectsWithTheReviewersReasonOnARealEngineAsync`                        | Fact | The library process applies on approval and rejects with the reviewers reason on a real engine.                                                                                                                                                                                  |
| `TheOtherLibraryProcessesDeployAndRunOnARealEngineAsync`                                                      | Fact | The other library processes deploy and run on a real engine.                                                                                                                                                                                                                     |
| `TwoReviewsApplyOnlyWhenTwoDifferentPeopleApprovedAsync`                                                      | Fact | Two reviews apply only when two different people approved.                                                                                                                                                                                                                       |

### ProcessTaskPolicyTests

`Jube.Test.Process.ProcessTaskPolicyTests` — 9 tests. Category: Service.

| Test                                                                                                   | Kind | Verifies                                                                                                                 |
|--------------------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------|
| `ADiagramDeclaresAStepNeedsADifferentPersonAndWhenItIsDueAndTheGuardAcceptsIt`                         | Fact | A diagram declares a step needs a different person and when it is due and the guard accepts it.                          |
| `AStepThatNeedsADifferentPersonIsHiddenFromTheStarterAndFromAnyoneWhoAlreadyTookPartAsync`             | Fact | A step that needs a different person is hidden from the starter and from anyone who already took part.                   |
| `AReworkLoopLetsTheSamePersonTakeTheSameStepAgainButNotAStepAfterAnotherOneAsync`                      | Fact | A rework loop lets the same person take the same step again but not a step after another one.                            |
| `ADueDurationBecomesADueDateAnOverdueFlagAndTheInboxIsOrderedByItAsync`                                | Fact | A due duration becomes a due date an overdue flag and the inbox is ordered by it.                                        |
| `ClaimingRecordsWhenAndAnAdministratorCanHandTheTaskToSomeoneElseWithAReasonAsync`                     | Fact | Claiming records when and an administrator can hand the task to someone else with a reason.                              |
| `ATaskIsNotHandedToSomeoneTheProcessRequiresToBeADifferentPersonAsync`                                 | Fact | A task is not handed to someone the process requires to be a different person.                                           |
| `AnOverdueStepIsAnnouncedOnceToThePeopleWhoCanDoItAndRaisesAnEventAndTheNoticeClearsWhenItIsDoneAsync` | Fact | An overdue step is announced once to the people who can do it and raises an event and the notice clears when it is done. |
| `AClaimHeldPastTheIdleLimitIsReleasedAndTheCaseLockGivenBackAsync`                                     | Fact | A claim held past the idle limit is released and the case lock given back.                                               |
| `WithNoIdleLimitAClaimIsNeverReleasedAndAClaimOnAFinishedTaskIsTidiedAwayAsync`                        | Fact | With no idle limit a claim is never released and a claim on a finished task is tidied away.                              |

### ProcessTaskInstructionTests

`Jube.Test.Process.ProcessTaskInstructionTests` — 7 tests. Category: Unit.

| Test                                                                                | Kind | Verifies                                                                                             |
|-------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `TheInstructionIsThePlainTextOfTheDocumentationTrimmedAndWithoutTags`               | Fact | The instruction is the plain text of the documentation trimmed and without tags.                     |
| `AnInstructionLongerThanSixHundredCharactersIsCutAtSixHundred`                      | Fact | An instruction longer than six hundred characters is cut at six hundred.                             |
| `ABlankOrMissingInstructionIsNullAndAStepWithNothingToSayHasNoPolicy`               | Fact | A blank or missing instruction is null and a step with nothing to say has no policy.                 |
| `DeclaredOutcomesAreParsedWithTheOnesThatNeedAReasonAndTheMalformedOnesAreIgnored`  | Fact | Declared outcomes are parsed with the ones that need a reason and the malformed ones are ignored.    |
| `ATaskThatDeclaresNoOutcomesHasNone`                                                | Fact | A task that declares no outcomes has none.                                                           |
| `EveryUserTaskInTheLibraryIsInstructedInPlainWordsAndTheGuardHasNothingToWarnAbout` | Fact | Every user task in the library is instructed in plain words and the guard has nothing to warn about. |
| `TheLibraryOffersOutcomesWhereAGatewayRoutesOnThemAndNowhereElse`                   | Fact | The library offers outcomes where a gateway routes on them and nowhere else.                         |

### ProcessTaskInstructionAndOutcomeTests

`Jube.Test.Process.ProcessTaskInstructionAndOutcomeTests` — 7 tests. Category: Service.

| Test                                                                                 | Kind | Verifies                                                                                      |
|--------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `AListedTaskCarriesItsInstructionItsOutcomesAndTheDisplayNameOfItsProcessAsync`      | Fact | A listed task carries its instruction its outcomes and the display name of its process.       |
| `ATaskThatDeclaresOutcomesNeedsOneOfThemAndAReasonWhereTheDiagramSaysSoAsync`        | Fact | A task that declares outcomes needs one of them and a reason where the diagram says so.       |
| `AnOutcomeThatNeedsNoReasonCompletesWithoutOneAndSendsTheOutcomeVariableAsync`       | Fact | An outcome that needs no reason completes without one and sends the outcome variable.         |
| `ATaskThatDeclaresNoOutcomesKeepsTodaysBehaviourWithOrWithoutAnApproveOrRejectAsync` | Fact | A task that declares no outcomes keeps todays behaviour with or without an approve or reject. |
| `EveryScreenThatNamesAProcessCarriesItsDisplayNameFromOneLookupPerCallAsync`         | Fact | Every screen that names a process carries its display name from one lookup per call.          |
| `TheProcessMapNamesAProcessByItsDisplayNameAndKeepsTheKeyInTheDetailAsync`           | Fact | The process map names a process by its display name and keeps the key in the detail.          |
| `AWaitingNoticeNamesTheStepAndTheProcessByItsDisplayNameAsync`                       | Fact | A waiting notice names the step and the process by its display name.                          |

### ModelApprovalProcessTests

`Jube.Test.Process.ModelApprovalProcessTests` — 11 tests. Category: Service.

| Test                                                                                  | Kind | Verifies                                                                                                   |
|---------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------|
| `AModelBindingNeedsAnApprovalStepAndOnlyAnApprovalCanRefuseTheButtonsAsync`           | Fact | A model binding needs an approval step and only an approval can refuse the buttons.                        |
| `AChangeIsSentToTheModelsApprovalProcessOnceAndOnlyWhenItIsCurrentAndBoundAsync`      | Fact | A change is sent to the models approval process once and only when it is current and bound.                |
| `WhileAProcessTakesTheApprovalsTheButtonsAreRefusedUnlessTheBindingLeavesThemOnAsync` | Fact | While a process takes the approvals the buttons are refused unless the binding leaves them on.             |
| `TheApproveStepRecordsEachReviewersApprovalThroughTheOrdinaryServiceAsync`            | Fact | The approve step records each reviewers approval through the ordinary service.                             |
| `TheApproveStepRefusesTheMakerSomeoneWithoutThePermissionAndTooFewReviewersAsync`     | Fact | The approve step refuses the maker someone without the permission and too few reviewers.                   |
| `AChangeEditedWhileItWaitedIsStaleAndTheRejectStepRecordsTheReviewersReasonAsync`     | Fact | A change edited while it waited is stale and the reject step records the reviewers reason.                 |
| `AStepCannotActOnAChangeThatBelongsToAnotherProcessAsync`                             | Fact | A step cannot act on a change that belongs to another process.                                             |
| `AnApprovalTaskOffersAnOutcomeAndNamesTheChangeAsync`                                 | Fact | An approval task offers an outcome and names the change.                                                   |
| `ABindingIsListedAndChangedByIdAndItsKindAndModeComeFromTheGuidAndTheDecisionAsync`   | Fact | A binding is listed and changed by id and its kind and mode come from the guid and the decision.           |
| `TheApproveStepNeverRecordsAnApprovalInTheNameOfAReviewerWhoChoseRejectAsync`         | Fact | The approve step never records an approval in the name of a reviewer whose latest task outcome was reject. |
| `RefusingTheButtonsOnANonApprovalBindingIsReportedAgainstTheAllowOutsideFieldAsync`   | Fact | Refusing the buttons on a non approval binding is reported against the allow outside field.                |

### ProcessMapServiceTests

`Jube.Test.Process.ProcessMapServiceTests` — 5 tests. Category: Service.

| Test                                                                                             | Kind | Verifies                                                                                                                                                          |
|--------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheMapShowsTheModelItsWorkflowTheBoundProcessAndWhoStartsOrDecidesAsync`                        | Fact | The map shows the model its workflow the bound process and who starts or decides.                                                                                 |
| `AMapForAModelWithNothingAttachedIsEmptyAndAnotherTenantsModelIsNeverShownAsync`                 | Fact | A map for a model with nothing attached is empty and another tenants model is never shown.                                                                        |
| `TheCaseStatesCountRunningInstancesAndMarkWhatWaitsOnTheCallerAsync`                             | Fact | The case states count running instances and mark what waits on the caller.                                                                                        |
| `TheAgentReadOfTheCaseStatesCountsRunningInstancesAndNeverMarksATaskWaitingWithoutAnEngineAsync` | Fact | The agent read of the case states counts running instances once per case and never marks a task waiting without an engine, and is refused without the permission. |
| `AskingAboutTooManyCasesOrWithoutThePermissionIsRefusedAsync`                                    | Fact | Asking about too many cases or without the permission is refused.                                                                                                 |

### ProcessReadServiceBoundaryTests

`Jube.Test.Process.ProcessReadServiceBoundaryTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                             | Kind   | Verifies                                                                                                                                 |
|----------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------|
| `ANullOrBlankUserNameIsNotAuthenticatedForTheMapAndTheSearchAsync`               | Theory | A null, empty or blank user name is refused as not authenticated by the process map and the process search, with a warning and no error. |
| `AnUnknownUserAndAUserWithNoTenantAreNotAuthenticatedForTheMapAndTheSearchAsync` | Fact   | A user the system does not know and a user with no tenant are refused as not authenticated.                                              |
| `APreCancelledTokenStopsTheMapAndTheSearchWithOperationCancelledAsync`           | Fact   | A token that is already cancelled stops the map and the search statistics with operation cancelled.                                      |
| `EachReadWritesExactlyOneAuditLineAndPublishesNoChangeEventAsync`                | Fact   | Each read writes exactly one audit line naming its area and operation and publishes no change event.                                     |

### ProcessTaskCaseLockReleaseTests

`Jube.Test.Process.ProcessTaskCaseLockReleaseTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                             | Kind | Verifies                                                                               |
|------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `ALockTheUserHoldsIsReleasedWhenNoDecisionIsPendingAsync`        | Fact | A lock the user holds on the case is released when no decision on the case is pending. |
| `ALockSomeoneElseHoldsIsLeftAloneAsync`                          | Fact | A lock held by another user is left alone.                                             |
| `ACaseThatIsNotLockedOrDoesNotExistIsLeftAloneWithoutErrorAsync` | Fact | A case that is not locked, or does not exist, is left alone without an error.          |
| `ALockIsKeptWhileADecisionOnTheCaseIsStillPendingAsync`          | Fact | A lock is kept while a decision on the case is still pending.                          |

### ProcessSearchServiceTests

`Jube.Test.Process.ProcessSearchServiceTests` — 7 tests. Category: Service.

| Test                                                                                     | Kind | Verifies                                                                                          |
|------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `StateDefinitionBusinessKeyAndStartedUserFiltersNarrowTheResultAndTheFacetsCountItAsync` | Fact | State definition business key and started user filters narrow the result and the facets count it. |
| `WaitingOnStepOverdueIncidentAndDateFiltersEachSelectTheirRowsAsync`                     | Fact | Waiting on step overdue incident and date filters each select their rows.                         |
| `TheCaseKeyValueFindsInstancesOfThatCaseAndRowsCarryTheCaseAsync`                        | Fact | The case key value finds instances of that case and rows carry the case.                          |
| `KeysetPagingIsStableAcrossPagesForEverySortIncludingTiesAsync`                          | Fact | Keyset paging is stable across pages for every sort including ties.                               |
| `SomeoneWithoutTheViewPermissionIsRefusedAndAnotherTenantsInstancesAreNeverShownAsync`   | Fact | Someone without the view permission is refused and another tenants instances are never shown.     |
| `AnInstanceOfAProcessThatNeedsAPermissionTheCallerLacksIsHiddenAsync`                    | Fact | An instance of a process that needs a permission the caller lacks is hidden.                      |
| `StatisticsGiveRunningOverdueIncidentAndRecentlyCompletedPerProcessAndStepAsync`         | Fact | Statistics give running overdue incident and recently completed per process and step.             |

### ProcessInstanceMirrorTests

`Jube.Test.Process.ProcessInstanceMirrorTests` — 12 tests. Category: Service.

| Test                                                                                             | Kind | Verifies                                                                                                                                                                                                 |
|--------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ASweepThatFindsANewTaskAnnouncesItOnTheCaseAndAQuietSweepAnnouncesNothingAsync`                 | Fact | A notifier sweep that finds a new task announces ProcessTask, ProcessInstance and ProcessSearch changes naming the case for that tenant only, and a second sweep with nothing changed announces nothing. |
| `ATimerThatMovesAnInstanceAndAnInstanceThatEndsAreAnnouncedByTheMirrorAsync`                     | Fact | An instance that moves to a timer wait, and one whose every activity has ended, are each announced by the mirror as instance and search changes on the case.                                             |
| `AnUnclaimedTaskIsMirroredAsWaitingOnItsRoleWithItsDueDateAndOverdueFlagAsync`                   | Fact | An unclaimed task is mirrored as waiting on its role with its due date and overdue flag.                                                                                                                 |
| `ATaskNotYetDueIsNotOverdueAndAClaimedTaskWaitsOnThePersonAsync`                                 | Fact | A task not yet due is not overdue and a claimed task waits on the person.                                                                                                                                |
| `ASecondSweepWithNothingNewKeepsTheLastChangeAndMovesTheMirroredTimeAsync`                       | Fact | A second sweep with nothing new keeps the last change and moves the mirrored time.                                                                                                                       |
| `AnInstanceWithNoTaskIsMirroredFromItsOpenActivityAsATimerOrAMessageWaitAsync`                   | Fact | An instance with no task is mirrored from its open activity as a timer or a message wait.                                                                                                                |
| `AnInstanceWhoseEveryActivityHasEndedIsMarkedEndedWithItsOutcomeAsync`                           | Fact | An instance whose every activity has ended is marked ended with its outcome.                                                                                                                             |
| `AnInstanceEndedWithNoOutcomeVariableTakesTheNameOfItsEndEventAsItsOutcomeAsync`                 | Fact | An instance ended with no outcome variable takes the name of its end event as its outcome.                                                                                                               |
| `AnInstanceWhoseLastActivityWasCancelledEndsTerminatedWithNoOutcomeWhenTheVariableIsAbsentAsync` | Fact | An instance whose last activity was cancelled ends terminated with no outcome when the variable is absent.                                                                                               |
| `AFailedStepInTheLedgerMarksTheInstanceAsHavingAnIncidentAsync`                                  | Fact | A failed step in the ledger marks the instance as having an incident.                                                                                                                                    |
| `AnInstanceJustStartedIsSearchableAtOnceWaitingOnNothingAsync`                                   | Fact | An instance just started is searchable at once waiting on nothing.                                                                                                                                       |
| `AStepDueInWorkingHoursIsMirroredWithTheDueTimeWalkedThroughTheTenantCalendarAsync`              | Fact | A step due in working hours is mirrored with the due time walked through the tenant calendar.                                                                                                            |

### AgentStepExecutorTests

`Jube.Test.Process.AgentStepExecutorTests` — 8 tests. Category: Unit.

| Test                                                                   | Kind   | Verifies                                                                        |
|------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `OnlyAgentTopicsAreHandledAndTheyRunAsTheInitiator`                    | Fact   | Only agent topics are handled and they run as the initiator.                    |
| `EveryTurnStatusBecomesAnOutcomeADiagramCanBranchOnAsync`              | Theory | Every turn status becomes an outcome adiagram can branch on.                    |
| `TheRunnerGetsTheInitiatorThePromptAndTheInputsAndNothingElseAsync`    | Fact   | The runner gets the initiator the prompt and the inputs and nothing else.       |
| `AnAgentTheInitiatorMayNotUseIsRefusedWithoutRunningAsync`             | Fact   | An agent the initiator may not use is refused without running.                  |
| `AMissingOrBlankPromptIsRefusedWithoutRunningAsync`                    | Theory | AMissing or blank prompt is refused without running.                            |
| `APromptThatCouldNotFitATextVariableIsRefusedAsync`                    | Fact   | APrompt that could not fit atext variable is refused.                           |
| `AReplyThatStartsWithAVerdictSetsTheVerdictVariableInUpperCaseAsync`   | Theory | A reply that starts with a verdict sets the verdict variable in upper case.     |
| `AReplyWithoutAVerdictOnItsFirstLineFallsBackToDegradedAndSaysSoAsync` | Theory | A reply without a verdict on its first line falls back to degraded and says so. |

### AskJoobyAgentTurnRunnerTests

`Jube.Test.Process.AskJoobyAgentTurnRunnerTests` — 4 tests. Category: Unit.

| Test                                                                                 | Kind   | Verifies                                                                                                                                                                                                           |
|--------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheEngineInstanceOfAProcessStepIsReadFromItsCorrelationId`                          | Theory | The engine instance of a process step is read from the correlation id the step supplies, so the turn can be linked to the Jube process instance, and a correlation id that is not a process step links to nothing. |
| `ThePromptNamesTheAgentCarriesTheInstructionAndAppendsTheInputsOnlyWhenThereAreSome` | Fact   | The prompt names the agent carries the instruction and appends the inputs only when there are some.                                                                                                                |
| `TheGovernorsStopReasonBecomesTheStatusTheProcessBranchesOn`                         | Theory | The governors stop reason becomes the status the process branches on.                                                                                                                                              |
| `WhenAskJoobyIsOffOrHasNoChatClientTheRunnerSaysSoInsteadOfThrowingAsync`            | Theory | When Ask Jooby is off or has no chat client the runner says so instead of throwing.                                                                                                                                |

### NotifyStepExecutorTests

`Jube.Test.Process.NotifyStepExecutorTests` — 5 tests. Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                       |
|--------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------|
| `OnlyTheThreeChannelsAreHandled`                                         | Theory | Only the three channels are handled.                                           |
| `AnInvalidDestinationOrAnEmptyMessageIsRefusedBeforeAnythingIsSentAsync` | Theory | An invalid destination or an empty message is refused before anything is sent. |
| `AnHttpStepNeedsAUrlAndAGetOrPostMethodAsync`                            | Theory | An http step needs aurl and aget or post method.                               |
| `AnOverlongBodyIsRefusedAsync`                                           | Fact   | An overlong body is refused.                                                   |
| `ACallToALoopbackOrMetadataAddressIsBlockedByTheOutboundPolicyAsync`     | Theory | ACall to aloopback or metadata address is blocked by the outbound policy.      |

### ProcessStartupVerifierTests

`Jube.Test.Process.ProcessStartupVerifierTests` — 4 tests. Category: Unit.

| Test                                                     | Kind | Verifies                                                         |
|----------------------------------------------------------|------|------------------------------------------------------------------|
| `TheRealGuardPassesItsOwnSelfTest`                       | Fact | The real guard passes its own self test.                         |
| `AMissingGuardStopsTheFeatureFromStarting`               | Fact | AMissing guard stops the feature from starting.                  |
| `AGuardThatAcceptsAnythingIsCaughtByTheHostileDocuments` | Fact | AGuard that accepts anything is caught by the hostile documents. |
| `AGuardThatRejectsEverythingIsCaughtByThePlainDocument`  | Fact | AGuard that rejects everything is caught by the plain document.  |

### ProcessTenantMapperTests

`Jube.Test.Process.ProcessTenantMapperTests` — 3 tests. Category: Unit.

| Test                                        | Kind   | Verifies                                             |
|---------------------------------------------|--------|------------------------------------------------------|
| `ATenantMapsToAnEngineTenantIdAndBack`      | Fact   | ATenant maps to an engine tenant id and back.        |
| `ATenantIdThatIsNotOursIsNeverTreatedAsOne` | Theory | ATenant id that is not ours is never treated as one. |
| `AProcessCannotBeTiedToNoTenant`            | Theory | AProcess cannot be tied to no tenant.                |

### FluxnovaAdapterTests

`Jube.Test.Process.FluxnovaAdapterTests` — 31 tests. Category: Unit.

| Test                                                                                   | Kind | Verifies                                                                                                                                        |
|----------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------|
| `DecisionHistoryComesBackWithItsInstanceStepVersionInputsAndOutputsAsync`              | Fact | Decision history comes back with its instance, step, version, inputs and outputs, and the query asks for inputs, outputs, tenant, key and time. |
| `DeletingDecisionHistoryPostsTheIdAndAMissingRecordIsHarmlessAsync`                    | Fact | Deleting decision history posts the id to the batch delete and a missing record is harmless.                                                    |
| `HealthReportsVersionAndSendsBasicCredentialsAsync`                                    | Fact | Health reports version and sends basic credentials.                                                                                             |
| `HealthDistinguishesRefusedCredentialsFromAnUnreachableEngineAsync`                    | Fact | Health distinguishes refused credentials from an unreachable engine.                                                                            |
| `ASlowEngineIsReportedAsUnavailableNotAsAHangAsync`                                    | Fact | A slow engine is reported as unavailable not as a hang.                                                                                         |
| `AfterRefusedCredentialsNoFurtherRequestIsMadeUntilTheBackOffHasPassedAsync`           | Fact | After refused credentials no further request is made until the back off has passed.                                                             |
| `DeployingSendsTheGuardedBytesToTheTenantAndReadsBackTheDefinitionsAsync`              | Fact | Deploying sends the guarded bytes to the tenant and reads back the definitions.                                                                 |
| `StartingPostsToTheKeyAndTenantWithTypedVariablesAsync`                                | Fact | Starting posts to the key and tenant with typed variables.                                                                                      |
| `ACorrelatedMessageWithNoMatchIsFalseAndAnyOtherRefusalStillThrowsAsync`               | Fact | A correlated message with no match is false and any other refusal still throws.                                                                 |
| `FetchAndLockPutsTheTenantInsideEveryTopicNeverAtTheTopLevelAsync`                     | Fact | Fetch and lock puts the tenant inside every topic never at the top level.                                                                       |
| `AWorkerCannotAskForATopicWithNoTenantAsync`                                           | Fact | A worker cannot ask for a topic with no tenant.                                                                                                 |
| `ATaskForATenantThatWasNotAskedForIsUnlockedAndNeverReturnedAsync`                     | Fact | A task for a tenant that was not asked for is unlocked and never returned.                                                                      |
| `AFetchedTaskCarriesItsLeaseIdentityAndTypedVariablesAsync`                            | Fact | A fetched task carries its lease identity and typed variables.                                                                                  |
| `CompletionIsClassifiedAsDoneAlreadyDoneOrLeaseLostAsync`                              | Fact | Completion is classified as done already done or lease lost.                                                                                    |
| `FailureErrorAndLockExtensionUseTheEnginesOwnShapesAsync`                              | Fact | Failure error and lock extension use the engines own shapes.                                                                                    |
| `ATaskAlreadyClaimedIsAConflictNotAGenericServerErrorAsync`                            | Fact | A task already claimed is a conflict not a generic server error.                                                                                |
| `ReleasingATaskPostsAnUnclaimToTheTaskAsync`                                           | Fact | Releasing a task posts an unclaim to the task.                                                                                                  |
| `CancellingAnInstanceDeletesItWithoutRunningItsListenersAsync`                         | Fact | Cancelling an instance deletes it without running its listeners.                                                                                |
| `CancellingAnInstanceThatHasAlreadyEndedIsNotAnErrorAsync`                             | Fact | Cancelling an instance that has already ended is not an error.                                                                                  |
| `EngineDatesInEitherFormAreReadAsTheSameInstantAsync`                                  | Fact | Engine dates in either form are read as the same instant.                                                                                       |
| `AnInstanceIsFoundByTheValueOfAVariableInOneQueryAndNeverByScanningCandidatesAsync`    | Fact | An instance is found by the value of a variable in one history query and never by scanning candidates.                                          |
| `AnInstanceNoVariableMatchesIsNullAsync`                                               | Fact | An instance no variable matches is null.                                                                                                        |
| `LongTextVariablesAreRefusedBecauseTheEngineCannotStoreThemAndJsonIsTheWayRound`       | Fact | Long text variables are refused because the engine cannot store them and json is the way round.                                                 |
| `DecisionResultsComeBackAsTypedRowsAsync`                                              | Fact | Decision results come back as typed rows.                                                                                                       |
| `CountingUnfinishedInstancesAsksTheEngineForACountScopedToTheTenantAndDefinitionAsync` | Fact | Counting unfinished instances asks the engine for a count scoped to the tenant and definition.                                                  |
| `LoadCountsInstancesIncidentsAndEachTopicsBacklogForOneTenantOnlyAsync`                | Fact | Load counts instances incidents and each topics backlog for one tenant only.                                                                    |
| `AnIdleTopicIsNotAskedForItsOldestTaskAsync`                                           | Fact | An idle topic is not asked for its oldest task.                                                                                                 |
| `InstanceVariablesAreReadFromHistoryAsTypedValuesWithoutDeserialisationAsync`          | Fact | Instance variables are read from history as typed values without deserialisation.                                                               |
| `ResettingRetriesPutsTheCountOnTheExternalTaskAsync`                                   | Fact | Resetting retries puts the count on the external task.                                                                                          |
| `AnAnswerThatIsNotJsonIsReportedAsTheEngineBeingUnavailableAsync`                      | Fact | An answer that is not JSON is reported as the engine being unavailable.                                                                         |
| `ADateAndOtherNonJsonVariablesComeBackAsTextAndNotAsBrokenJsonAsync`                   | Fact | A date and other non-JSON variables come back as text and not as broken JSON.                                                                   |

### FluxnovaContractTests

`Jube.Test.Process.FluxnovaContractTests` — 15 tests. Category: ProcessContract.

| Test                                                                                             | Kind | Verifies                                                                                                                                                                                     |
|--------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheEngineIsReachableAndItRefusesUnauthenticatedCallsAsync`                                      | Fact | The engine is reachable and it refuses unauthenticated calls.                                                                                                                                |
| `ADefinitionDeploysStartsAndLeavesReadableHistoryAsync`                                          | Fact | A definition deploys starts and leaves readable history.                                                                                                                                     |
| `AnErasedInstanceLeavesNoHistoryOrVariablesAndAnotherTenantsCannotEraseItAsync`                  | Fact | An erased instance leaves no history or variables, another tenant cannot erase it, and erasing again is harmless.                                                                            |
| `AStandaloneDecisionEvaluationShowsItsInputsAndOutputsInTheHistoryAndLeavesNoneOnceDeletedAsync` | Fact | A standalone decision evaluation shows its inputs, outputs and matched rule in the engine history, another tenant never sees it, and deleting it leaves none and deleting again is harmless. |
| `ADecisionTaskInsideAProcessCarriesTheInstanceAndLeavesNoHistoryOnceDeletedAsync`                | Fact | A decision task inside a process carries the instance and the step in the engine history, deleting that history leaves the running instance and its variables alone.                         |
| `ACancelledInstanceStopsBeingActiveAndCancellingAgainIsHarmlessAsync`                            | Fact | A cancelled instance stops being active and cancelling again is harmless.                                                                                                                    |
| `ATenantsWorkerNeverSeesAnotherTenantsTaskAndCompletionIsIdempotentAsync`                        | Fact | A tenants worker never sees another tenants task and completion is idempotent.                                                                                                               |
| `AFailureToZeroRetriesRaisesAnIncidentThatHistoryCanReadAsync`                                   | Fact | A failure to zero retries raises an incident that history can read.                                                                                                                          |
| `ResettingRetriesResolvesTheIncidentAndTheTaskIsOfferedAgainAsync`                               | Fact | Resetting retries resolves the incident and the task is offered again.                                                                                                                       |
| `LoadCountsRunningInstancesIncidentsAndTheTopicBacklogForTheTenantAsync`                         | Fact | Load counts running instances incidents and the topic backlog for the tenant.                                                                                                                |
| `AUserTaskIsListedForItsCandidateGroupAndTenantOnlyAndCompletesAsync`                            | Fact | A user task is listed for its candidate group and tenant only and completes.                                                                                                                 |
| `InstanceVariablesAreReadBackTypedFromHistoryAsync`                                              | Fact | Instance variables are read back typed from history.                                                                                                                                         |
| `ATaskWhoseLockLapsesIsRedeliveredWithTheSameIdentityAsync`                                      | Fact | A task whose lock lapses is redelivered with the same identity.                                                                                                                              |
| `ASuspendedDefinitionCannotBeStartedAndAMessageWithNoMatchIsFalseAsync`                          | Fact | A suspended definition cannot be started and a message with no match is false.                                                                                                               |
| `ADecisionTableDeploysAndEvaluatesForItsTenantAsync`                                             | Fact | A decision table deploys and evaluates for its tenant.                                                                                                                                       |

### ProcessFormVariablesTests

`Jube.Test.Process.ProcessFormVariablesTests` — 5 tests. Category: Unit.

| Test                                                                          | Kind | Verifies                                                                                 |
|-------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `TheDeclarationIsReadAsVariableEqualsFieldPairsSeparatedByBars`               | Fact | The declaration is read as variable equals field pairs separated by bars.                |
| `BadNamesDuplicatesAndPairsWithoutAnEqualsSignAreIgnored`                     | Fact | Bad names duplicates and pairs without an equals sign are ignored.                       |
| `AtMostTwentyVariablesAreKept`                                                | Fact | At most twenty variables are kept.                                                       |
| `SubmittedValuesBecomeTextNumberOrBooleanVariablesAndUnknownFieldsAreSkipped` | Fact | Submitted values become text number or boolean variables and unknown fields are skipped. |
| `TheDeclarationOnAUserTaskReachesItsPolicy`                                   | Fact | The declaration on a user task reaches its policy.                                       |

### ProcessInstanceEngineTests

`Jube.Test.Process.ProcessInstanceEngineTests` — 1 test. Category: ProcessContract.

| Test                                                           | Kind | Verifies                                                          |
|----------------------------------------------------------------|------|-------------------------------------------------------------------|
| `ARealInstanceShowsActiveThenAnIncidentThatRetryResolvesAsync` | Fact | AReal instance shows active then an incident that retry resolves. |

### ProcessOfferTests

`Jube.Test.Process.ProcessOfferTests` — 12 tests. Category: Service.

| Test                                                                                             | Kind | Verifies                                                                                                   |
|--------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------|
| `OffersAreSavedInTheOrderGivenAndListedBackWithTheirNamesAsync`                                  | Fact | Offers are saved in the order given and listed back with their names.                                      |
| `ReplaceRefusesDuplicatesUnknownKeysTooManyAndAnEntityThatIsNotThereAsync`                       | Fact | Replace refuses duplicates unknown keys too many and an entity that is not there.                          |
| `ChangingOffersNeedsThePermissionToAdministerAndSeeingTheCaseListNeedsThePermissionToStartAsync` | Fact | Changing offers needs the permission to administer and seeing the case list needs the permission to start. |
| `TheOffersOfACaseComeFromItsStatusThenItsWorkflowThenNothingAsync`                               | Fact | The offers of a case come from its status then its workflow then nothing.                                  |
| `TheSettingOffersEveryApprovedProcessOnlyWhenNothingIsConfiguredAsync`                           | Fact | The setting offers every approved process only when nothing is configured.                                 |
| `OffersAndCasesOfAnotherTenantAreInvisibleAsync`                                                 | Fact | Offers and cases of another tenant are invisible.                                                          |
| `AProcessOnACaseMustBeOfferedForItAndTheRefusalNamesWhatIsOfferedAsync`                          | Fact | A process on a case must be offered for it and the refusal names what is offered.                          |
| `ABusinessKeyThatIsNotACaseIsNeverRestrictedAsync`                                               | Fact | A business key that is not a case is never restricted.                                                     |
| `TheSettingLetsAnyApprovedProcessStartOnACaseWithNoOffersAsync`                                  | Fact | The setting lets any approved process start on a case with no offers.                                      |
| `AskJoobyWillNotStartAProcessOnAClosedCaseOrOneLockedToSomeoneElseAsync`                         | Fact | Ask jooby will not start a process on a closed case or one locked to someone else.                         |
| `AskJoobyWillNotStartASecondRunningInstanceUnlessTheProcessIsReEntrantAsync`                     | Fact | Ask jooby will not start a second running instance unless the process is re entrant.                       |
| `HowAProcessWasStartedIsRecordedAndShownAsync`                                                   | Fact | How a process was started is recorded and shown.                                                           |

### ProcessCaseScopeAndCapTests

`Jube.Test.Process.ProcessCaseScopeAndCapTests` — 7 tests. Category: Service.

| Test                                                                                | Kind | Verifies                                                                                                                                                                          |
|-------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AHolderOfTheStartPermissionWhoseRolesCannotSeeTheCaseCannotStartAProcessOnItAsync` | Fact | A holder of the start permission whose roles cannot see the case cannot start a process on it, while a role that can may and a business key that is not a case behaves as before. |
| `OffersForACaseAreHiddenFromARoleThatCannotSeeTheCaseAsync`                         | Fact | Offers for a case are hidden from a role that cannot see the case.                                                                                                                |
| `TheCaseStatesOfACaseThatTheRolesCannotSeeShowNoProcessInformationAsync`            | Fact | The case states of a case that the roles cannot see show no process information.                                                                                                  |
| `SearchHidesInstancesOnCasesTheRolesCannotSeeAndDoesNotRevealTheirCaseKeyAsync`     | Fact | Search hides instances on cases the roles cannot see and does not reveal their case key, including by case key value.                                                             |
| `ManualStartsAreRefusedOncePerMinuteCapIsReachedButARepeatedRequestIsNotAsync`      | Fact | Manual starts are refused once the per minute cap is reached but a repeated request is not.                                                                                       |
| `ManualStartsAreRefusedWhenTheRunningInstanceCeilingIsReachedAsync`                 | Fact | Manual starts are refused when the running instance ceiling is reached.                                                                                                           |
| `TheDefaultCapsAreSensibleAndApplyWhenNoSettingIsGivenAsync`                        | Fact | The default caps are sensible and apply when no setting is given.                                                                                                                 |

### ProcessDecisionLogTests

`Jube.Test.Process.ProcessDecisionLogTests` — 9 tests. Category: Service. Collection: Database.

| Test                                                                                    | Kind | Verifies                                                                                                                                                                                                                  |
|-----------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ADecisionEvaluatedByAProcessIsLoggedForTheCaseAndTheEnginesCopyIsDeletedAsync`         | Fact | A decision evaluated by a process is logged for the case with its step, version, inputs, outputs, matched rules and run as user, and the engine's copy is deleted.                                                        |
| `AnEvaluationIsNeverLoggedTwiceAsync`                                                   | Fact | An evaluation the engine still lists is not logged a second time.                                                                                                                                                         |
| `AnEvaluationTheEngineStillListsIsAskedAboutAgainOnlyAfterTheSettlingTimeAsync`         | Fact | An evaluation the engine still lists after it accepted the deletion is not asked about again until the settling time has passed.                                                                                          |
| `AFailedDeletionLeavesTheRowOutstandingBacksOffAndIsReportedUntilItSucceedsAsync`       | Fact | A failed deletion leaves the row outstanding with a reason code, waits out the back-off, and succeeds on the next pass.                                                                                                   |
| `ARowThatUsedEveryAttemptStaysOutstandingAndIsCountedAsExhaustedAsync`                  | Fact | A row that used every attempt stays outstanding and is counted as exhausted for the status page.                                                                                                                          |
| `AnEvaluationNoProcessOwnsIsDeletedWithoutARowOnlyAfterTheGraceAsync`                   | Fact | An engine history record no process of Jube owns is left alone inside the grace and deleted without a row after it.                                                                                                       |
| `AStandaloneEvaluationIsLoggedForTheCaseWithoutAProcessAndTheEnginesCopyIsDeletedAsync` | Fact | A standalone evaluation through the evaluator is logged for the case with no process and the engine's copy is deleted straight away.                                                                                      |
| `ACaseCanBeReadOnlyByAHolderOfTheCasePermissionWhoseRolesSeeTheCaseAsync`               | Fact | The log of a case is read only by a holder of the case permission whose roles see the case; another role gets not found, a user without the permission is refused, and the instance and decision filters narrow the list. |
| `ALogicallyDeletedRowIsNeverListedAsync`                                                | Fact | A logically deleted row is never listed.                                                                                                                                                                                  |

### ProcessToolRegistryTests

`Jube.Test.Process.ProcessToolRegistryTests` — 9 tests. Category: Unit.

| Test                                                                               | Kind | Verifies                                                                                           |
|------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------|
| `EveryCataloguedToolIsClassifiedReadWriteAllowedOrRefusedWithAReason`              | Fact | Every catalogued tool is classified read write allowed or refused with a reason.                   |
| `EveryToolTheAgentBinderCanBindHasAClassificationSoANewAgentToolCannotBeForgotten` | Fact | Every tool the agent binder can bind has a classification so a new agent tool cannot be forgotten. |
| `TheCountsOfEachClassificationAreReviewedWheneverACatalogueChangeMovesThem`        | Fact | The counts of each classification are reviewed whenever a catalogue change moves them.             |
| `ReadsAreAllowedExceptWhatAgentsCannotBindOrOnlyTheOperatorMayUse`                 | Fact | Reads are allowed except what agents cannot bind or only the operator may use.                     |
| `OnlyTheDeliberatelyListedWritesAreAllowedAndEveryListedWriteIsARealWrite`         | Fact | Only the deliberately listed writes are allowed and every listed write is a real write.            |
| `TheCaseOperationsNotificationsAndProcessStartsAreTheWritesOnOffer`                | Fact | The case operations notifications and process starts are the writes on offer.                      |
| `NoDeleteAndNothingAdministrativeIsEverOffered`                                    | Fact | No delete and nothing administrative is ever offered.                                              |
| `EveryOfferedToolHasAGroupATitleADescriptionAndNoAgentGroupExists`                 | Fact | Every offered tool has a group a title a description and no agent group exists.                    |
| `AToolCarriesItsParametersWithTypesRequirementsAndDescriptions`                    | Fact | A tool carries its parameters with types requirements and descriptions.                            |

### ProcessToolGuardTests

`Jube.Test.Process.ProcessToolGuardTests` — 7 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                                        |
|---------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------|
| `AToolStepWithItsRequiredInputsAndASavedResultIsAccepted`                       | Fact | A tool step with its required inputs and a saved result is accepted.                            |
| `AToolThatIsNotInTheRegistryIsRefusedAndSoIsAnyToolWhenThereIsNoRegistry`       | Fact | A tool that is not in the registry is refused and so is any tool when there is no registry.     |
| `AnInputTheToolDoesNotTakeAMissingRequiredInputAndARepeatedInputAreEachRefused` | Fact | An input the tool does not take a missing required input and a repeated input are each refused. |
| `AResultMayBeSavedUnderOnePlainNameOnly`                                        | Fact | A result may be saved under one plain name only.                                                |
| `AnInputExpressionIsHeldToTheSameGrammarAsAnyOther`                             | Fact | An input expression is held to the same grammar as any other.                                   |
| `AToolStepNeedsAnErrorPathLikeAnyOtherStepThatCanBeRefused`                     | Fact | A tool step needs an error path like any other step that can be refused.                        |
| `EveryUndocumentedElementIsAWarningThatNamesIt`                                 | Fact | Every undocumented element is a warning that names it.                                          |

### ProcessToolArgumentsTests

`Jube.Test.Process.ProcessToolArgumentsTests` — 4 tests. Category: Unit.

| Test                                                            | Kind   | Verifies                                                                     |
|-----------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `TextIsCoercedToTheTypeTheToolDeclares`                         | Fact   | Text is coerced to the type the tool declares.                               |
| `AnObjectOrArrayIsParsedFromJsonTextOrCarriedFromAJsonVariable` | Fact   | An object or array is parsed from json text or carried from a json variable. |
| `AValueThatIsNotOfTheDeclaredTypeIsRefusedWithoutEchoingIt`     | Theory | A value that is not of the declared type is refused without echoing it.      |
| `OnlyDeclaredParametersAreTakenAndNothingBeginningJubeEverIs`   | Fact   | Only declared parameters are taken and nothing beginning jube ever is.       |

### ProcessLibraryDocumentationTests

`Jube.Test.Process.ProcessLibraryDocumentationTests` — 4 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                          |
|-------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `EveryLibraryDiagramPassesTheGuardWithNoFindingsAndNoWarnings`          | Fact | Every library diagram passes the guard with no findings and no warnings.          |
| `EveryLibraryProcessStatesItsPurposeStartAndProductInLabelledLines`     | Fact | Every library process states its purpose start and product in labelled lines.     |
| `TheStepsTableIsGeneratedFromTheDiagramDocumentationAndIsDeterministic` | Fact | The steps table is generated from the diagram documentation and is deterministic. |
| `TheDesignersGuideEmbedsTheSameStepsTableForEveryLibraryProcess`        | Fact | The designers guide embeds the same steps table for every library process.        |

### ProcessLibraryDraftTests

`Jube.Test.Process.ProcessLibraryDraftTests` — 2 tests. Category: Unit.

| Test                                         | Kind | Verifies                                                                         |
|----------------------------------------------|------|----------------------------------------------------------------------------------|
| `EveryDraftPassesTheDeploymentGuard`         | Fact | Each draft process of the library passes the deployment guard under its own key. |
| `TheLibraryAndItsDraftsShowEveryProcessType` | Fact | The library and its drafts together carry every process type.                    |

### ProcessLibraryStepNotesTests

`Jube.Test.Process.ProcessLibraryStepNotesTests` — 3 tests. Category: Unit.

| Test                                                          | Kind | Verifies                                                                                                                                                                                                                 |
|---------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryStepOfEveryLibraryProcessExplainsItselfInTheDiagram`    | Fact | Every start, end, task, gateway, timer, catch event and failure route of every library process carries documentation of at most 600 characters, so the case page step list never has to fall back to a generic sentence. |
| `AFailureRouteSaysItIsAFailureRouteAndAStartSaysWhatStartsIt` | Fact | A failure route carries the shared failure sentence and a start event carries the Starts when line of the process purpose.                                                                                               |
| `AnEndingNamesWhatHappenedInThePlainWordsOfTheAuthor`         | Fact | An ending carries the author's sentence for that outcome.                                                                                                                                                                |

### ProcessTypeRulesTests

`Jube.Test.Process.ProcessTypeRulesTests` — 5 tests. Category: Unit.

| Test                                                                 | Kind   | Verifies                                                                                        |
|----------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `EachTypeRefusesItsTopicFamilies`                                    | Theory | Each process type refuses the step families that do not belong to it.                           |
| `OnlyACaseProcessCollectsCaseForms`                                  | Fact   | Only a case process may collect a case form.                                                    |
| `TheDeclaredTypesAreThoseOfTheEnumeration`                           | Fact   | The types the rules know are those of the enumeration.                                          |
| `OnlyAnApprovalStepInfersAType`                                      | Fact   | Only an approval step infers a type.                                                            |
| `APlaceIsOfferedItsOwnTypeAndUntypedProcessesExceptForModelApproval` | Theory | A place is offered its own type, and processes with no type except for the approval of a model. |

### ProcessDefinitionTypeTests

`Jube.Test.Process.ProcessDefinitionTypeTests` — 3 tests. Category: Unit.

| Test                                                                | Kind   | Verifies                                                                                           |
|---------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------|
| `TheTypeIsSetOnceAndNeverChanged`                                   | Theory | A new process needs a type, a stored type cannot change, and a process with none can be given one. |
| `ARefusedStepAndACaseFormAreReportedAsFindingsThatNameTheType`      | Fact   | A step or case form the type refuses is a finding that names the step and the type.                |
| `EveryLibraryAndScenarioDocumentSatisfiesTheRulesOfItsDeclaredType` | Fact   | Every library and scenario process satisfies the rules of the type it declares.                    |

### ModelApprovalProcessMapperTests

`Jube.Test.Process.ModelApprovalProcessMapperTests` — 2 tests. Category: Unit.

| Test                                                                    | Kind   | Verifies                                                                                      |
|-------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `AnApprovalProcessIsAlwaysAModelBindingThatDecidesTheApprovalOfAChange` | Fact   | The approval process form always saves a model binding that decides the approval of a change. |
| `ABindingThatIsNotAModelApprovalIsNotFound`                             | Theory | A binding of any other kind is not found through the approval process routes.                 |

### ProcessScenarioTests

`Jube.Test.Process.ProcessScenarioTests` — 12 tests. Category: Unit.

| Test                                                                                  | Kind   | Verifies                                                                                               |
|---------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------|
| `ThereAreBetweenFifteenAndTwentyFiveScenarioProcessesAndEveryOneIsInTheLibraryList`   | Fact   | There are between fifteen and twenty five scenario processes and every one is in the library list.     |
| `EveryScenarioLibraryDiagramPassesTheGuardWithNoFindingsAndNoWarnings`                | Theory | Every scenario library diagram passes the guard with no findings and no warnings.                      |
| `EveryScenarioLibraryDiagramRunsWithDefaultChoicesToAnEndEvent`                       | Theory | Every scenario library diagram runs with default choices to an end event.                              |
| `EveryToolStepOfAScenarioNamesARegisteredReadOrAllowedWriteToolAndHasAnErrorBoundary` | Theory | Every tool step of a scenario names a registered read or allowed write tool and has an error boundary. |
| `TheScenarioCatalogueNamesRealProcessesSeededCasesAndStartsThatAreAllDefined`         | Fact   | The scenario catalogue names real processes seeded cases and starts that are all defined.              |
| `EveryScenarioHasAPageThatNamesItsSeededKeyItsSignersAndTheFiveSections`              | Theory | Every scenario has a page that names its seeded key its signers and the five sections.                 |
| `TheStepsTablesOnTheScenarioPagesAreGeneratedFromTheDiagrams`                         | Fact   | The steps tables on the scenario pages are generated from the diagrams.                                |
| `EveryStepNameQuotedInAScenarioStepsTableExistsInTheDiagramItDescribes`               | Fact   | Every step name quoted in a scenario steps table exists in the diagram it describes.                   |
| `EveryInterfaceLabelInBoldOnAScenarioPageExistsInTheEnglishLocale`                    | Fact   | Every interface label in bold on a scenario page exists in the english locale.                         |
| `EveryScenarioPageCarriesShotMarkersWithUniqueIdsAndOnlyTheStepsVocabulary`           | Fact   | Every scenario page carries shot markers with unique ids and only the steps vocabulary.                |
| `TheScenarioIndexListsEveryScenarioWithItsSeededKeyAndSigners`                        | Fact   | The scenario index lists every scenario with its seeded key and signers.                               |
| `TheDemonstrationTenantSeedNamesTheSentinelAndEveryStartedCaseIsSeeded`               | Fact   | The demonstration tenant seed names the sentinel and every started case is seeded.                     |

### ToolStepExecutorTests

`Jube.Test.Process.ToolStepExecutorTests` — 10 tests. Category: Service.

| Test                                                                             | Kind | Verifies                                                                                     |
|----------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `OnlyKnownToolTopicsAreHandledAndANativeKeepsItsIdentityMode`                    | Fact | Only known tool topics are handled and a native keeps its identity mode.                     |
| `AReadToolRunsAsTheRunAsUserAndItsResultReturnsAsJsonAsync`                      | Fact | A read tool runs as the run as user and its result returns as json.                          |
| `ARunAsUserWhoLacksThePermissionIsRefusedBeforeTheToolRunsAsAnAgentWouldBeAsync` | Fact | A run as user who lacks the permission is refused before the tool runs as an agent would be. |
| `AToolThatIsNotOnOfferIsAModelledRefusalNotACrashAsync`                          | Fact | A tool that is not on offer is a modelled refusal not a crash.                               |
| `AValueOfTheWrongTypeIsAModelledRefusalThatDoesNotEchoTheValueAsync`             | Fact | A value of the wrong type is a modelled refusal that does not echo the value.                |
| `ANotificationToolDelegatesToTheExistingExecutorUnderItsOwnTopicAsync`           | Fact | A notification tool delegates to the existing executor under its own topic.                  |
| `AMessageToAnotherProcessNeedsTheStartPermissionAndNamesTheMessageAsync`         | Fact | A message to another process needs the start permission and names the message.               |
| `AnUndeclaredProcessVariableOfTheSameNameAsAParameterIsIgnoredAsync`             | Fact | An undeclared process variable of the same name as a parameter is ignored.                   |
| `AStepWhoseDefinitionCannotBeFoundReceivesNoUndeclaredArgumentsAsync`            | Fact | A step whose definition cannot be found receives no undeclared arguments.                    |
| `OnlyTheInputParametersOfTheNamedActivityAreDeclared`                            | Fact | Only the input parameters of the named activity are declared.                                |

### ProcessToolAndTriggerServiceTests

`Jube.Test.Process.ProcessToolAndTriggerServiceTests` — 4 tests. Category: Service.

| Test                                                                           | Kind | Verifies                                                                             |
|--------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `TheCatalogueNeedsThePermissionToAuthorProcessesAndListsEveryOfferedToolAsync` | Fact | The catalogue needs the permission to author processes and lists every offered tool. |
| `TriggersListTheHooksAndBindingsOfOneProcessAndNoOtherAsync`                   | Fact | Triggers list the hooks and bindings of one process and no other.                    |
| `AddingAHookGoesThroughTheHookServicesValidationAndPermissionAsync`            | Fact | Adding a hook goes through the hook services validation and permission.              |
| `AMessageHookNamesTheMessageAndReportsItInItsSummaryAsync`                     | Fact | A message hook names the message and reports it in its summary.                      |

### BusinessCalendarTests

`Jube.Test.Process.BusinessCalendarTests` — 17 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                                 |
|---------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `WorkInsideOneDayIsAddedDirectly`                                         | Fact | Work inside one day is added directly.                                                   |
| `WorkThatRunsPastClosingResumesAtTheNextOpening`                          | Fact | Work that runs past closing resumes at the next opening.                                 |
| `WorkEndingExactlyAtClosingEndsThereAndNotTheNextMorning`                 | Fact | Work ending exactly at closing ends there and not the next morning.                      |
| `AStartOutsideWorkingHoursWaitsForTheNextOpening`                         | Fact | A start outside working hours waits for the next opening.                                |
| `AWeekendIsSkippedAndAWorkingDayIsEightHours`                             | Fact | A weekend is skipped and a working day is eight hours.                                   |
| `AHolidayIsSkippedLikeAWeekend`                                           | Fact | A holiday is skipped like a weekend.                                                     |
| `SeveralPeriodsInADayLeaveTheBreakOut`                                    | Fact | Several periods in a day leave the break out.                                            |
| `WorkingHoursAreReadInTheTimeZoneOfTheCalendar`                           | Fact | Working hours are read in the time zone of the calendar.                                 |
| `TheClocksGoingForwardMovesTheOpeningInUniversalTimeButNotInLocalTime`    | Fact | The clocks going forward moves the opening in universal time but not in local time.      |
| `TheClocksGoingBackMovesTheOpeningInUniversalTimeButNotInLocalTime`       | Fact | The clocks going back moves the opening in universal time but not in local time.         |
| `APeriodThatBeginsInsideASpringForwardGapOpensAfterTheGap`                | Fact | A period that begins inside a spring forward gap opens after the gap.                    |
| `NoDurationReturnsTheStartAndANegativeOneIsRefused`                       | Fact | No duration returns the start and a negative one is refused.                             |
| `ACalendarWithNoWorkingTimeOrADurationBeyondTenYearsIsRefusedNotLoopedOn` | Fact | A calendar with no working time or a duration beyond ten years is refused not looped on. |
| `IsWorkingFollowsTheDaysTheHolidaysAndTheZone`                            | Fact | Is working follows the days the holidays and the zone.                                   |
| `TheDueCalculatorUsesWorkingTimeOnlyWhenTheStepAsksForItAsync`            | Fact | The due calculator uses working time only when the step asks for it.                     |
| `ADiagramDeclaresWorkingHoursAndTheParserReadsThemBesideTheWallClockOne`  | Fact | A diagram declares working hours and the parser reads them beside the wall clock one.    |
| `ParsedTimesOfDayAreStrictlyHoursAndMinutes`                              | Fact | Parsed times of day are strictly hours and minutes.                                      |

### ProcessBusinessDueGuardTests

`Jube.Test.Process.ProcessBusinessDueGuardTests` — 5 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                              |
|-----------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------|
| `AWorkingHoursDueTimeOnAUserTaskIsAccepted`                           | Theory | A working hours due time on a user task is accepted.                                  |
| `AWorkingHoursDueTimeThatIsNotAPositiveReasonableDurationIsRefused`   | Theory | A working hours due time that is not a positive reasonable duration is refused.       |
| `ADueTimeInWallClockAndInWorkingHoursOnOneStepIsRefusedInEitherOrder` | Fact   | A due time in wall clock and in working hours on one step is refused in either order. |
| `TwoStepsMayEachChooseADifferentKindOfDueTime`                        | Fact   | Two steps may each choose a different kind of due time.                               |
| `AWorkingHoursDueTimeOnAnythingButAUserTaskIsRefused`                 | Fact   | A working hours due time on anything but a user task is refused.                      |

### WorkingCalendarServiceTests

`Jube.Test.Process.WorkingCalendarServiceTests` — 8 tests. Category: Service.

| Test                                                                                        | Kind | Verifies                                                                                              |
|---------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `ATenantThatHasNeverSavedACalendarSeesTheMondayToFridayNineToFiveUtcDefaultAsync`           | Fact | A tenant that has never saved a calendar sees the monday to friday nine to five utc default.          |
| `ASavedCalendarReadsBackAndTheLoaderBuildsTheSameWorkingTimeFromItAsync`                    | Fact | A saved calendar reads back and the loader builds the same working time from it.                      |
| `SavingAgainReplacesThePeriodsAndHolidaysRatherThanAddingToThemAsync`                       | Fact | Saving again replaces the periods and holidays rather than adding to them.                            |
| `ACalendarThatCouldNeverMakeAnythingDueIsRefusedAsync`                                      | Fact | A calendar that could never make anything due is refused.                                             |
| `OnlyAPersonWhoAdministersProcessesMayReadOrChangeTheCalendarAsync`                         | Fact | Only a person who administers processes may read or change the calendar.                              |
| `ACalendarIsPrivateToItsTenantAsync`                                                        | Fact | A calendar is private to its tenant.                                                                  |
| `TheTenantsAlreadyOnTheServerWhenTheTablesWereCreatedWereSeededWithTheDefaultCalendarAsync` | Fact | The tenants already on the server when the tables were created were seeded with the default calendar. |
| `ATenantWithNoRowOrAnUnknownStoredZoneStillGetsAUsableCalendarAsync`                        | Fact | A tenant with no row or an unknown stored zone still gets a usable calendar.                          |

### ProcessTaskEmailTests

`Jube.Test.Process.ProcessTaskEmailTests` — 19 tests. Category: Service.

| Test                                                                                       | Kind | Verifies                                                                                                                |
|--------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------|
| `NothingIsEmailedWhileTheSettingIsOffAndNoRecordIsKeptAsync`                               | Fact | Nothing is emailed while the setting is off and no record is kept.                                                      |
| `ANewTaskEmailsEveryoneInTheRoleWithTheInstructionTheCaseAndTheDueTimeAsync`               | Fact | A new task emails everyone in the role with the instruction the case and the due time.                                  |
| `WithoutABaseAddressTheEmailAsksThePersonToSignInAsync`                                    | Fact | Without a base address the email asks the person to sign in.                                                            |
| `APersonWithNoEmailAddressIsSkippedAndNothingIsRecordedForThemAsync`                       | Fact | A person with no email address is skipped and nothing is recorded for them.                                             |
| `ASweepAfterARestartNeverSendsTheSameEmailAgainAsync`                                      | Fact | A sweep after a restart never sends the same email again.                                                               |
| `ATaskThatBecomesOverdueIsEmailedOnceMoreAndNeverAgainAsync`                               | Fact | A task that becomes overdue is emailed once more and never again.                                                       |
| `ATaskAlreadyOldWhenEmailWasSwitchedOnIsNotAnnouncedAsNewButIsStillChasedWhenOverdueAsync` | Fact | A task already old when email was switched on is not announced as new but is still chased when overdue.                 |
| `ATaskHeldByOnePersonIsEmailedToThatPersonAloneAsync`                                      | Fact | A task held by one person is emailed to that person alone.                                                              |
| `AMailServerThatRefusesIsRecordedAsFailedAndIsNotRetriedOnEverySweepAsync`                 | Fact | A mail server that refuses is recorded as failed and is not retried on every sweep.                                     |
| `TheEmailTextIsEscapedSoATaskNameCannotInjectMarkupAsync`                                  | Fact | The email text is escaped so a task name cannot inject markup.                                                          |
| `ATaskGivenDirectlyToAPersonWithNoRoleOfferedItIsEmailedToThatPersonAloneAsync`            | Fact | A task given directly to one person, with no candidate group offered it, is emailed to that person alone and once only. |
| `ATaskGivenDirectlyToSomeoneOutsideTheTenantsRolesIsNotEmailedAsync`                       | Fact | A task given directly to someone who is not a person of the tenant's roles is not emailed.                              |
| `ATaskBothOfferedToTheRoleAndHeldByAPersonIsStillEmailedOnlyOnceAsync`                     | Fact | A task both offered to a role and held by a person is emailed only once.                                                |
| `ATenantThatSwitchesEmailOnIsEmailedWhateverTheInstallationSaysAsync`                      | Fact | A tenant that switches email on is emailed whatever the installation setting says.                                      |
| `ATenantThatSwitchesEmailOffIsNeverEmailedWhateverTheInstallationSaysAsync`                | Fact | A tenant that switches email off is never emailed and nothing is recorded, whatever the installation setting says.      |
| `ATenantThatHasNotChosenFollowsTheInstallationSettingAsync`                                | Fact | A tenant that has not chosen follows the installation setting.                                                          |
| `TheEmailIsWrittenInTheLanguageTheTenantChoseAsync`                                        | Fact | The email is written in the language the tenant chose, in preference to the installation language.                      |
| `ATenantWithNoLanguageUsesTheInstallationLanguageAndAnUnknownOneFallsBackToEnglishAsync`   | Fact | A tenant with no language uses the installation language, and an unknown installation language falls back to English.   |
| `ArabicAndUrduEmailsAreLaidOutRightToLeftAndOtherLanguagesAreNotAsync`                     | Fact | An Arabic email is laid out right to left and a Polish one is not.                                                      |

### ProcessTaskEmailHostileTextTests

`Jube.Test.Process.ProcessTaskEmailHostileTextTests` — 4 tests. Category: Unit.

| Test                                                 | Kind   | Verifies                                                                                                              |
|------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------|
| `ATaskNameCannotBreakTheSubjectIntoAnotherHeader`    | Theory | A task name carrying line breaks or control characters is flattened to one line in the subject.                       |
| `TheSubjectAndBodyInEveryLanguageStayFlatAndEncoded` | Theory | In each of the nine languages the subject stays on one line and the author supplied text in the body is HTML encoded. |
| `ALongTaskNameIsCutInTheSubject`                     | Fact   | A very long task name is cut in the subject.                                                                          |
| `EveryAuthorSuppliedTextInTheBodyIsHtmlEncoded`      | Fact   | The task name, process name and instruction are HTML encoded in the body.                                             |

### ProcessTaskEmailResourcesTests

`Jube.Test.Process.ProcessTaskEmailResourcesTests` — 2 tests. Category: Unit.

| Test                                                                | Kind   | Verifies                                                                                                                                                         |
|---------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryTaskEmailTextIsTranslatedWithTheSamePlaceholdersAsTheEnglish` | Theory | In each of the eight other languages every task email text exists, is not the English text, keeps the English placeholders and carries no key the English lacks. |
| `TheEnglishTextCarriesEveryKey`                                     | Fact   | The English text carries every key of the resource class.                                                                                                        |

### ProcessExpressionEvaluatorTests

`Jube.Test.Process.ProcessExpressionEvaluatorTests` — 6 tests. Category: Unit.

| Test                                                            | Kind   | Verifies                                                                   |
|-----------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `ConditionsAreEvaluatedWithTheSamePrecedenceAsTheEngine`        | Theory | Conditions are evaluated with the same precedence as the engine.           |
| `AnUnknownVariableIsReportedByNameUnlessItIsTestedForEmptiness` | Fact   | An unknown variable is reported by name unless it is tested for emptiness. |
| `ExpressionsOutsideTheGrammarAreRefusedWithAReason`             | Theory | Text outside the condition language is refused with a reason.              |
| `AConditionThatIsNotTrueOrFalseIsRefusedAndNullIsFalse`         | Fact   | A condition that is not true or false is refused and null is false.        |
| `ANumberCompareAgainstNonNumericTextExplainsItself`             | Fact   | A number compare against non numeric text explains itself.                 |
| `ABoundVariableIsReturnedAsItsOwnTypeAndAMissingOneIsReported`  | Fact   | A bound variable keeps its type and a missing one is reported.             |

### ProcessDryRunnerTests

`Jube.Test.Process.ProcessDryRunnerTests` — 27 tests. Category: Unit.

| Test                                                                                   | Kind | Verifies                                                                                               |
|----------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `ADefaultRunTakesTheFirstOutcomeAndWalksToTheEndWithASentencePerStep`                  | Fact | A default run takes the first outcome and walks to the end with a sentence per step.                   |
| `ACallerChoiceSteersTheGatewayAndTheSentenceSaysWhy`                                   | Fact | A caller choice steers the gateway and the sentence says why.                                          |
| `AChoiceTheTaskDoesNotOfferStopsTheWalkWithAFinding`                                   | Fact | A choice the task does not offer stops the walk with a finding.                                        |
| `AnOutcomeThatNeedsAReasonGetsASimulatedReason`                                        | Fact | An outcome that needs a reason gets a simulated reason.                                                |
| `AnUnevaluableConditionStopsTheWalkAndNamesTheFlowAndTheReason`                        | Fact | An unevaluable condition stops the walk and names the flow and the reason.                             |
| `AGatewayWithNoTrueConditionAndNoDefaultStopsTheWalk`                                  | Fact | A gateway with no true condition and no default stops the walk.                                        |
| `StartVariablesDriveTheConditions`                                                     | Fact | Start variables drive the conditions.                                                                  |
| `AParallelGatewayForksAndTheJoinWaitsForEveryBranch`                                   | Fact | A parallel gateway forks and the join waits for every branch.                                          |
| `AParallelJoinThatCanNeverCompleteIsReported`                                          | Fact | A parallel join that can never complete is reported.                                                   |
| `AnInclusiveGatewayTakesEveryTrueBranchAndFallsBackToItsDefault`                       | Fact | An inclusive gateway takes every true branch and falls back to its default.                            |
| `AnEventBasedGatewayTakesTheCallersChoiceOfTimerOrMessage`                             | Fact | An event based gateway takes the callers choice of timer or message.                                   |
| `ATimerBoundaryOnAPersonStepIsTakenOnlyWhenTheCallerChoosesIt`                         | Fact | A timer boundary on a person step is taken only when the caller chooses it.                            |
| `AnErrorBoundaryIsTakenOnlyWhenTheCallerMarksTheStepAsFailing`                         | Fact | An error boundary is taken only when the caller marks the step as failing.                             |
| `AFailingStepWithNoErrorBoundaryStopsTheWalk`                                          | Fact | A failing step with no error boundary stops the walk.                                                  |
| `AToolStepIsSimulatedWithItsResolvedArgumentsAccessKindAndSuppliedResult`              | Fact | A tool step is simulated with its resolved arguments access kind and supplied result.                  |
| `AnInvalidSimulatedResultStopsTheWalk`                                                 | Fact | An invalid simulated result stops the walk.                                                            |
| `NoticesAndAgentsAreRecordedAsWouldHappenAndAnAgentVerdictIsAppliedUnderTheStepPrefix` | Fact | Notices and agents are recorded as would happen and an agent verdict is applied under the step prefix. |
| `ABusinessRuleTaskIsRecordedAndKeepsTheSuppliedAnswerInItsResultVariable`              | Fact | A business rule task is recorded and keeps the supplied answer in its result variable.                 |
| `ACallActivityAndASubProcessAreRecordedAndNotEntered`                                  | Fact | A call activity and a sub process are recorded and not entered.                                        |
| `ATerminateEndEventStopsEveryOtherBranch`                                              | Fact | A terminate end event stops every other branch.                                                        |
| `ALoopWithNothingChangingIsDetectedAndReportedBeforeTheStepCap`                        | Fact | A loop with nothing changing is detected and reported before the step cap.                             |
| `ALoopThatKeepsGrowingMoreBranchesIsStoppedByTheStepCap`                               | Fact | A loop that keeps growing more branches is stopped by the step cap.                                    |
| `ALoopThatEventuallyExitsFinishes`                                                     | Fact | A loop that eventually exits finishes.                                                                 |
| `ADiagramWithNoStartEventOrBrokenXmlIsReportedNotThrown`                               | Fact | A diagram with no start event or broken xml is reported not thrown.                                    |
| `ADoctypeIsNotProcessed`                                                               | Fact | A doctype is not processed.                                                                            |
| `AnArrowToNowhereIsReported`                                                           | Fact | An arrow to nowhere is reported.                                                                       |
| `VariablesAreReportedInNameOrderAndLongValuesAreShortened`                             | Fact | Variables are reported in name order and long values are shortened.                                    |

### ProcessDryRunLibraryTests

`Jube.Test.Process.ProcessDryRunLibraryTests` — 3 tests. Category: Unit.

| Test                                                                                | Kind   | Verifies                                                                                           |
|-------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------|
| `EveryLibraryDiagramRunsWithDefaultChoicesToAnEndEventAndEveryStepSaysWhatHappened` | Theory | Every library diagram runs with default choices to an end event and every step says what happened. |
| `EveryLibraryDiagramPassesTheGuardSoTheServiceWouldRunIt`                           | Theory | Every library diagram passes the guard so the service would run it.                                |
| `TheRequestInformationExampleCanBeSteeredToChaseAfterSilence`                       | Fact   | The request information example can be steered to chase after silence.                             |

### ProcessDryRunServiceTests

`Jube.Test.Process.ProcessDryRunServiceTests` — 13 tests. Category: Service.

| Test                                                                                 | Kind | Verifies                                                                                     |
|--------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `ADryRunNeedsThePermissionToAuthorProcessesAndAnAuthenticatedUserAsync`              | Fact | A dry run needs the permission to author processes and an authenticated user.                |
| `ADryRunWalksTheDraftAndReportsTheStepsOutcomeAndWhatWasNotReachedAsync`             | Fact | A dry run walks the draft and reports the steps outcome and what was not reached.            |
| `TheGuardRunsFirstAndItsFindingsAreReturnedInsteadOfAWalkAsync`                      | Fact | The guard runs first and its findings are returned instead of a walk.                        |
| `RequestsOverTheLimitsOrWithBadValuesAreRefusedWithoutRunningAnythingAsync`          | Fact | Requests over the limits or with bad values are refused without running anything.            |
| `StartVariablesAreTypedFromTheirTextAsync`                                           | Fact | Start variables are typed from their text.                                                   |
| `ADryRunOfEveryLibraryDiagramTouchesNeitherTheEngineNorTheTablesAsync`               | Fact | A dry run of every library diagram touches neither the engine nor the tables.                |
| `ABacktestAggregatesOutcomesBranchesAndWhatNoCaseReachedAsync`                       | Fact | A backtest aggregates outcomes branches and what no case reached.                            |
| `ABacktestHonoursTheStatusFilterSampleSizeAndDateRangeAsync`                         | Fact | A backtest honours the status filter sample size and date range.                             |
| `ABacktestStopsWhereAWalkCannotContinueAndListsTheCasesAndTheReasonAsync`            | Fact | A backtest stops where a walk cannot continue and lists the cases and the reason.            |
| `ABacktestDefaultsEveryPersonStepToItsFirstChoiceAndWeightsSteerThemRepeatablyAsync` | Fact | A backtest defaults every person step to its first choice and weights steer them repeatably. |
| `ABacktestOnlyReadsCasesOfTheUsersTenantAndWorkflowRolesAsync`                       | Fact | A backtest only reads cases of the users tenant and workflow roles.                          |
| `ABacktestNeedsThePermissionValidSettingsAndAGuardAcceptedDraftAsync`                | Fact | A backtest needs the permission valid settings and a guard accepted draft.                   |
| `TheScopesListOnlyTheWorkflowsAndStatusesTheUsersRoleMayOpenAsync`                   | Fact | The scopes list only the workflows and statuses the users role may open.                     |

### ProcessScenarioDocsTests

`Jube.Test.Process.ProcessScenarioDocsTests` — 7 tests. Category: ProcessDocs.

These tests treat each scenario page under docs/Configuration/Models/Processes/Scenarios as the acceptance criteria and
check the page against the code: links and anchors, routes against the Vue router, shot markers, the numbered
walkthrough and its signers, case keys and the steps tables. They need no database.

| Test                                                                            | Kind   | Verifies                                                                                      |
|---------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `EveryRelativeLinkOnAScenarioPageResolvesToAnExistingPageAndHeading`            | Theory | Every relative link on a scenario page resolves to an existing page and heading.              |
| `EveryRouteAScenarioPageNamesIsARouteOfTheApp`                                  | Theory | Every route a scenario page names is a route of the app.                                      |
| `EveryShotMarkerOnAScenarioPageCarriesTheWholeVocabularyOfKeys`                 | Theory | Every shot marker on a scenario page carries the whole vocabulary of keys.                    |
| `TheWalkthroughIsNumberedStartsWithASignInAndNamesOnlySignersTheCatalogueKnows` | Theory | The walkthrough is numbered starts with a sign in and names only signers the catalogue knows. |
| `EveryCaseKeyAScenarioPageMentionsIsSeededByTheDemonstrationSeed`               | Theory | Every case key a scenario page mentions is seeded by the demonstration seed.                  |
| `EveryStepsTableMarkerNamesAProcessTheScenarioDeclaresAndTheLibraryHolds`       | Theory | Every steps table marker names a process the scenario declares and the library holds.         |
| `EveryScenarioDirectoryHasACatalogueEntryAndEveryEntryADirectory`               | Fact   | Every scenario directory has a catalogue entry and every entry a directory.                   |

### ProcessScenarioDocsSeedTests

`Jube.Test.Process.ProcessScenarioDocsSeedTests` — 4 tests. Category: ProcessDocs. Collection: Database.

The same pages checked against a migrated database after the process library and the demonstration seed have run: every
case key a page names exists in the workflow in the state the page starts from, every signer is an active user of the
tenant with a role that holds permissions, and every process the page names is installed and approved. The live engine
and browser half of the same pages is the Playwright spec `e2e/processScenarios.spec.ts`.

| Test                                                                                     | Kind   | Verifies                                                                                           |
|------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------|
| `EveryCaseAScenarioPageNamesIsSeededInTheWorkflowAndInTheStateThePageStartsFromAsync`    | Theory | Every case a scenario page names is seeded in the workflow and in the state the page starts from.  |
| `EverySignerAScenarioNamesIsAnActiveUserOfTheDemonstrationTenantWithAPermittedRoleAsync` | Theory | Every signer a scenario names is an active user of the demonstration tenant with a permitted role. |
| `EveryProcessAScenarioNamesIsInstalledForTheTenantAndWasApprovedOnInstallAsync`          | Theory | Every process a scenario names is installed for the tenant and was approved on install.            |
| `EverySeededStartOfAScenarioCaseHasItsProcessInTheLibrary`                               | Theory | Every seeded start of a scenario case has its process in the library.                              |

### ProcessChangeAnnouncementTests

`Jube.Test.Process.ProcessChangeAnnouncementTests` — 6 tests. Category: Service.

Each test runs the component under test as the restricted application role and records what it publishes on the change
bus.

| Test                                                                                   | Kind | Verifies                                                                                                                                                                     |
|----------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ACompletedStepAnnouncesTheTaskInstanceAndSearchChangesOnItsCaseOnlyForItsTenantAsync` | Fact | A step the worker completes publishes one ProcessTask, ProcessInstance and ProcessSearch update naming the case and the tenant, and no decision change for a plain step.     |
| `AStepThatFailsAndAStepWhoseBusinessKeyIsNotACaseStillAnnounceTheProcessAreasAsync`    | Fact | A step that throws, on a process whose business key is not a case, still announces the process areas, with no case named.                                                    |
| `ADecisionStepAlsoAnnouncesTheCaseDecisionRequestAsync`                                | Fact | A step on a decision topic also publishes a CaseDecisionRequest change naming the case.                                                                                      |
| `StartingAProcessAnnouncesTheInstanceAndTheTasksItWillCreateOnTheCaseAsync`            | Fact | Starting a process announces the process areas on the case, and starting the same request again announces nothing.                                                           |
| `ADecisionThatExpiresAnnouncesTheRequestAndTheProcessItEndedAsync`                     | Fact | A pending decision whose time has passed is expired by the sweeper, which announces the decision request and the process it cancelled, and a second sweep announces nothing. |
| `SendingACloseForReviewAnnouncesTheDecisionRequestAndTheProcessItStartedAsync`         | Fact | Sending a close for review announces the new decision request and the process started for it on the case.                                                                    |

### ProcessChangeAnnouncerTests

`Jube.Test.Process.ProcessChangeAnnouncerTests` — 10 tests. Category: Unit.

| Test                                                                            | Kind   | Verifies                                                                                                                                                   |
|---------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `WithNoWindowEveryAnnouncementIsPublishedAtOnceAndScopedToItsTenant`            | Fact   | With no window every announcement is published at once, carries its own tenant and case, and is attributed to the process engine.                          |
| `ABurstInsideTheWindowIsPublishedOnceAtOnceAndOnceMoreWhenTheWindowClosesAsync` | Fact   | Twenty five announcements in one window produce the first at once and one trailing announcement naming no case.                                            |
| `TenantsAndAreasAreCoalescedIndependentlyOfEachOtherAsync`                      | Fact   | A burst in one tenant or one area does not delay an announcement in another, and a trailing announcement for a single case still names it.                 |
| `OnlyANumericBusinessKeyNamesACase`                                             | Theory | Only a numeric business key names a case; an approval key, an empty key and no key name none.                                                              |
| `AProcessAnnouncementIsFollowedByExactlyOneMoreSetAfterItHasSettledAsync`       | Fact   | A process announcement is published at once and once more after the settle time, on the same tenant and case, and the later set schedules nothing further. |
| `ABurstOfProcessAnnouncementsHasOneSettledSetAsync`                             | Fact   | Five announcements before the settle time passes share one later set.                                                                                      |
| `AZeroSettleTimeSendsNothingLaterAsync`                                         | Fact   | A settle time of zero publishes nothing later.                                                                                                             |
| `ADecisionAnnouncementHasNoSettledSetAsync`                                     | Fact   | A decision announcement is not repeated.                                                                                                                   |
| `EachTenantSettlesOnItsOwnAndNamesTheCaseOnlyWhenEveryCallAgreedAsync`          | Fact   | Each tenant has its own later set, which names the case only when every announcement it covers named that case.                                            |
| `TheDefaultSettleTimeIsThreeSeconds`                                            | Fact   | The default settle time is three seconds.                                                                                                                  |

### ActivationRuleProcessDispatchTests

`Jube.Test.Process.ActivationRuleProcessDispatchTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                        | Kind | Verifies                                                                                                                                       |
|-----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheDispatchHelperWritesAKindSeventeenOutboxRowForTheProcessAsync`          | Fact | The dispatch helper writes one outbox row of kind seventeen, keyed by the entry, carrying the process key, response elevation and forced flag. |
| `TheDispatchHelperSwallowsAFailureAsync`                                    | Fact | The dispatch helper swallows a failure, such as an unreachable database, instead of throwing.                                                  |
| `TheConcurrentQueueStarterDrainsTheQueueAndTheDrainerStartsTheProcessAsync` | Fact | The concurrent queue starter drains the queue into the outbox and the outbox drainer then starts the keyed process.                            |

### ActivationRuleProcessEventTests

`Jube.Test.Process.ActivationRuleProcessEventTests` — 17 tests. Category: Service. Collection: Database.

| Test                                                                                  | Kind   | Verifies                                                                                                                                                   |
|---------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheCatalogueDeclaresTheActivationRuleMatchedEventWithItsVariables`                   | Fact   | The catalogue declares the activation rule matched event as kind seventeen with its variables.                                                             |
| `AMatchWritesOneOutboxRowKeyedByTheEntryGuidAndScopedToTheModelAsync`                 | Fact   | A match writes one outbox row keyed by the entry guid and scoped to the model, with every declared variable and a recorded emission.                       |
| `AMatchWithoutAReferenceDateWritesANullDateAsync`                                     | Fact   | A match without a reference date writes a null date.                                                                                                       |
| `NothingIsWrittenWhileTheEmitterIsDisabledAsync`                                      | Fact   | Nothing is written while the emitter is disabled.                                                                                                          |
| `TheDrainerStartsTheKeyedProcessWithoutAHookAndDeduplicatesARedeliveryAsync`          | Fact   | The drainer starts the keyed process without a hook and does not start a second instance when the event is redelivered.                                    |
| `AMatchWithAnEmptyKeyStartsNothingAndCompletesAsync`                                  | Fact   | A match with an empty key starts nothing and completes.                                                                                                    |
| `AMissingDefinitionIsRetriedAsDefinitionMissingAsync`                                 | Fact   | A missing definition is retried with the reason definition missing.                                                                                        |
| `AnUnapprovedDefinitionIsRetriedAsNotApprovedAndEndsDeadAsync`                        | Fact   | An unapproved definition is retried as not approved and ends dead after the maximum attempts.                                                              |
| `AStandaloneHookOnTheEventStillFiresAlongsideTheRuleStartAsync`                       | Fact   | A standalone hook on the event still fires alongside the rule start.                                                                                       |
| `OverThePerMinuteCapTheRowIsDeferredAndNothingIsStartedAsync`                         | Fact   | Over the per minute cap the row is deferred and nothing more is started.                                                                                   |
| `UnderThePerMinuteCapTheProcessIsStartedAsync`                                        | Fact   | Under the per minute cap the process is started.                                                                                                           |
| `OverTheConcurrentCapTheRowIsDeferredUntilCapacityFreesAsync`                         | Fact   | Over the concurrent cap the row is deferred until capacity frees, then the process is started.                                                             |
| `TheConcurrentCapCountsEveryUnfinishedInstanceEvenWhenTheNewestHaveFinishedAsync`     | Fact   | The concurrent cap counts every unfinished instance of the definition, so a recently finished instance does not hide running ones and the row is deferred. |
| `BelowTheConcurrentCapAFinishedInstanceDoesNotCountAndTheProcessStartsAsync`          | Fact   | Below the concurrent cap a finished instance does not count and the process starts.                                                                        |
| `ADeferredRuleStartDoesNotStopTheStandaloneHookAndARedeliveryStartsNothingTwiceAsync` | Fact   | A deferred rule start does not stop the standalone hook, and the redelivery starts nothing twice.                                                          |
| `AnAlreadyStartedRuleInstanceIsNotDeferredOnRedeliveryEvenAtTheCapAsync`              | Fact   | An already started rule instance is not deferred on redelivery, even at the cap.                                                                           |
| `TheLimitsParseTheSettingsAndFallBackToTheDefaults`                                   | Theory | The limits parse the settings and fall back to the defaults for blank, non numeric and non positive values.                                                |

### StoredProcessDocumentTests

`Jube.Test.Process.StoredProcessDocumentTests` — 1 test. Category: Unit.

| Test                                             | Kind | Verifies                                                                        |
|--------------------------------------------------|------|---------------------------------------------------------------------------------|
| `AStoredDocumentMatchesOnlyTheHashRecordedForIt` | Fact | A stored version is run only when its document still matches the recorded hash. |

### LlmPromptTemplateTests

`Jube.Test.Process.LlmPromptTemplateTests` — 4 tests. Category: Unit.

| Test                                                           | Kind   | Verifies                                                                     |
|----------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `APromptWithNoTokenIsSentAsWritten`                            | Fact   | A prompt without tokens is unchanged.                                        |
| `EveryOccurrenceIsReplacedOnceAndAValueIsNeverReadAsATemplate` | Fact   | Tokens are replaced in one pass, so a value holding a token is not expanded. |
| `AnUnknownMalformedOrReservedTokenRefuses`                     | Theory | Unknown, malformed and step setting tokens refuse.                           |
| `TheValueLengthTokenCountAndPromptLengthAreBounded`            | Fact   | The limits on a value, the token count and the filled prompt.                |

### LlmStepExecutorTests

`Jube.Test.Process.LlmStepExecutorTests` — 7 tests. Category: Unit.

| Test                                                            | Kind   | Verifies                                                        |
|-----------------------------------------------------------------|--------|-----------------------------------------------------------------|
| `OnlyTheLanguageModelTopicIsHandledAndItRunsAsTheRunAsUser`     | Fact   | The topic and identity mode.                                    |
| `WithoutTheAskJoobyPermissionNothingIsAskedAsync`               | Fact   | Permission 65 is required.                                      |
| `ABadRequestIsRefusedWithoutAskingAsync`                        | Theory | Missing prompt, bad format, bad field names and unknown tokens. |
| `TheRunnerGetsTheFilledPromptItsValuesAndTheCorrelationIdAsync` | Fact   | What the runner receives.                                       |
| `EveryStatusBecomesAnOutcomeADiagramCanBranchOnAsync`           | Theory | Each status maps to its error code.                             |
| `AJsonAnswerSavesTheObjectAndOnlyTheNamedValuesAsync`           | Fact   | Only the names the designer gave become variables.              |
| `AnAnswerThatIsNotAJsonObjectRefusesAndKeepsTheAnswerAsync`     | Theory | A non object answer refuses.                                    |

### LlmPromptToolTests

`Jube.Test.Process.LlmPromptToolTests` — 3 tests. Category: Unit.

| Test                                                                 | Kind   | Verifies                                            |
|----------------------------------------------------------------------|--------|-----------------------------------------------------|
| `TheToolIsOfferedToProcessesInItsOwnGroupAndIsNoAgentTool`           | Fact   | A native process tool held by no agent.             |
| `WithAskJoobyOffOrNoChatClientTheRunnerSaysSoAsync`                  | Theory | The runner answers unavailable.                     |
| `TryItSimulatesTheStepFromTheSampleAnswerAndBranchesOnTheNamedValue` | Theory | A dry run calls nothing and branches on the sample. |

### ProcessEngineReadyWaitTests

`Jube.Test.Process.ProcessEngineReadyWaitTests` — 2 tests. Category: Unit.

| Test                                          | Kind | Verifies                                                                                                                    |
|-----------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------|
| `WaitingEndsOnceTheEngineAnswersAsync`        | Fact | The wait for the process engine stays pending while its health call throws and completes once the engine answers.           |
| `AnUnreachableEngineHoldsUntilCancelledAsync` | Fact | An engine reporting itself down holds the wait until cancellation, which then surfaces as an operation cancelled exception. |

### PeriodicRefreshRatingProposalTests

`Jube.Test.Process.PeriodicRefreshRatingProposalTests` — 1 test. Category: Unit.

| Test                                                              | Kind | Verifies                                                                                                      |
|-------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------|
| `TheRefreshProposesEveryTierThroughTheServiceAndSurfacesARefusal` | Fact | The periodic refresh passes the guard, proposes each tier through the service and raises a task when refused. |
