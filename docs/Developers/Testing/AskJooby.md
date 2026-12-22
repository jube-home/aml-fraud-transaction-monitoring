---
layout: default
title: Ask Jooby Agent
nav_order: 1
parent: Testing
grand_parent: Developers
---

# Ask Jooby Agent

Tests of the Ask Jooby conversational agent layer: agent routing, tool registration and permissions, conversation and
memory services, guards, dynamic SQL table access and the streaming endpoints.

Whole turns are tested without a model. `ScriptedModelClient` (`Jube.Tests/AskJooby/Scenario`) plays a script of steps,
one per model call: a tool call with its arguments, a text answer, a hang or a throw. A rule can branch on a marker in
the messages it is given, such as the wording of a steer, and every call is recorded with the messages it saw so a test
can assert what the model was shown at the second call or the ninth. `TurnScenario` seeds a tenant, a user with
permission to use Ask Jooby and a conversation, runs one message through the real conversation service under the
settings given, and returns the stream, the stop reason and the settings stamp of the root run, then removes what it
created. The turn governor tests and the settings wiring tests are written on it, and the later turn management slices
add their scenarios to it. `TurnNode` is one simulated server for the stop and steer tests: its own live turn registry,
turn tracker and guidance exchange, its own change bus and its own database connections under the restricted application
role, sharing the database (and, where a Resp server is configured, the Resp backed change bus) with the other node, so
a test can start a turn on one node and stop or steer it from another. A `Gate` step holds a model call until the test
releases it, and `WrapUpHangs` makes the wrap-up call hang. `ScriptedEmbeddingGenerator` gives each ask a stated
similarity to one specialist's routing exemplars, so a routing stage can be decided by scripted scores, and the scripted
model records every utility call it is given, the routing and summary prompts, and can answer, hang on or fail one that
carries a marker, which is how the routing and context scenarios assert what the router and the summariser were shown
and how a failing or hanging summariser is handled.

## General

### AdvancedAnalyticsAgentToolBinderTests

`Jube.Test.AskJooby.AdvancedAnalyticsAgentToolBinderTests` — 7 tests. Category: AskJooby.

| Test                                                   | Kind | Verifies                                                       |
|--------------------------------------------------------|------|----------------------------------------------------------------|
| `TheCatalogueDiscoversTheGroupsTheLayerWasBuiltAround` | Fact | The catalogue discovers the groups the layer was built around. |
| `EveryDiscoveredGroupBindsAtLeastOneLiveFunction`      | Fact | Every discovered group binds at least one live function.       |
| `EveryBoundToolCarriesAPermission`                     | Fact | Every bound tool carries a permission.                         |
| `EveryBoundToolIsNamedAndDescribed`                    | Fact | Every bound tool is named and described.                       |
| `ToolNamesAreUniqueAcrossTheWholeSurface`              | Fact | Tool names are unique across the whole surface.                |
| `TheTrainingRunFamiliesAreHeldBackForTheServicePath`   | Fact | The training run families are held back for the service path.  |
| `ABoundToolActuallyComputesWhenInvokedAsync`           | Fact | A bound tool actually computes when invoked.                   |

### AdvancedAnalyticsCachedTableReaderTests

`Jube.Test.AskJooby.AdvancedAnalyticsCachedTableReaderTests` — 3 tests. Category: AskJooby. Collection: Database.

| Test                                                                 | Kind | Verifies                                                                 |
|----------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `GetAsyncConvertsPackedDoublesIntoAGenericallyNamedCachedTableAsync` | Fact | Get async converts packed doubles into a generically named cached table. |
| `GetAsyncReturnsNullForAnUnknownGuidAsync`                           | Fact | Get async returns null for an unknown guid.                              |
| `GetAsyncReturnsNullForAForeignTenantsPointerAsync`                  | Fact | Get async returns null for a foreign tenants pointer.                    |

### AdvancedAnalyticsTrainingAgentCoverageTests

`Jube.Test.AskJooby.AdvancedAnalyticsTrainingAgentCoverageTests` — 9 tests. Category: Unit.

| Test                                                                     | Kind | Verifies                                                                                |
|--------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `EveryTrainingToolIsEitherOwnedByOneAgentOrUnboundForAStatedReason`      | Fact | Every training tool is either owned by one agent or unbound for a stated reason.        |
| `NoTrainingToolIsOwnedByTwoAgentsExceptTheRunControlEveryOneOfThemNeeds` | Fact | No training tool is owned by two agents except the run control every one of them needs. |
| `EveryClaimedToolActuallyExistsInTheAnalyticsCatalogue`                  | Fact | Every claimed tool actually exists in the analytics catalogue.                          |
| `NoTrainingAgentHoldsMoreThanTheHouseLimit`                              | Fact | No training agent holds more than the house limit.                                      |
| `EveryTrainingAgentIsRegisteredAsALeafUnderModelRisk`                    | Fact | Every training agent is registered as a leaf under model risk.                          |
| `EveryTrainingAgentIsReachableFromTheRootWithinTheDelegationDepthBudget` | Fact | Every training agent is reachable from the root within the delegation depth budget.     |
| `EveryTrainingAgentDeclaresThePermissionsItsOwnToolsRequire`             | Fact | Every training agent declares the permissions its own tools require.                    |
| `EveryToolClassResolvesToATrainingServiceTheBinderCanConstruct`          | Fact | Every tool class resolves to a training service the binder can construct.               |
| `NoAgentMixesKindsBeyondTheOneThatDeliberatelySpansTwo`                  | Fact | No agent mixes kinds beyond the one that deliberately spans two.                        |

### AdvancedAnalyticsTrainingWorkflowCoverageTests

`Jube.Test.AskJooby.AdvancedAnalyticsTrainingWorkflowCoverageTests` — 7 tests. Category: Unit.

| Test                                                                          | Kind | Verifies                                                                                     |
|-------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `EveryWorkflowCarriesEnoughSemanticsToBeChosenWithoutThePasture`              | Fact | Every workflow carries enough semantics to be chosen without the pasture.                    |
| `EveryWorkflowIdAndNodeIdIsUnique`                                            | Fact | Every workflow id and node id is unique.                                                     |
| `NoNodeRequiresAnArtefactThatNoEarlierNodeProduces`                           | Fact | No node requires an artefact that no earlier node produces.                                  |
| `EveryNodeIsOwnedByAnAgentThatExists`                                         | Fact | Every node is owned by an agent that exists.                                                 |
| `EveryNodeIsOwnedByAnAgentThatActuallyHoldsTheToolsItNames`                   | Fact | Every node is owned by an agent that actually holds the tools it names.                      |
| `EveryNodeNamesCataloguedToolsThatActuallyExist`                              | Fact | Every node names catalogued tools that actually exist.                                       |
| `EveryWorkflowDeclaresTheOrderingRuleThatMakesItAGraphRatherThanAListOfSteps` | Fact | Every workflow declares the ordering rule that makes it a graph rather than a list of steps. |

### AgentFactoryPermissionTests

`Jube.Test.AskJooby.AgentFactoryPermissionTests` — 18 tests. Category: AskJooby.

| Test                                                                             | Kind | Verifies                                                                                     |
|----------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `IsPermittedReturnsTrueWhenNoPermissionsAreRequired`                             | Fact | Is permitted returns true when no permissions are required.                                  |
| `IsPermittedDefersToHasPermissionWhenPermissionsAreRequired`                     | Fact | Is permitted defers to has permission when permissions are required.                         |
| `AvailableExcludesAgentTypesTheCallerIsNotPermittedToUse`                        | Fact | Available excludes agent types the caller is not permitted to use.                           |
| `AvailableExcludesInternalAgentTypesLikeTheValidatorEvenWhenPermitted`           | Fact | Available excludes internal agent types like the validator even when permitted.              |
| `CreateAsyncStillBuildsAnInternalAgentTypeByNameForServiceCodeAsync`             | Fact | Create async still builds an internal agent type by name for service code.                   |
| `CreateAsyncThrowsWhenTheCallerLacksTheAgentTypesRequiredPermissionAsync`        | Fact | Create async throws when the caller lacks the agent types required permission.               |
| `CreateAsyncBuildsOnlyThePermittedToolsWhenTheCallerIsPermittedAsync`            | Fact | Create async builds only the permitted tools when the caller is permitted.                   |
| `OnlyTheGeneralAgentIsOfferedAskClarifyingQuestion`                              | Fact | Only the general agent is offered ask clarifying question.                                   |
| `CountAvailableToolsIncludesTheDatabaseToolsOnlyWhenDatabaseAccessIsAvailable`   | Fact | Count available tools includes the database tools only when database access is available.    |
| `TheFourRScriptToolsAreOfferedToEveryAgentOnlyWhenScriptExecutionIsWiredUp`      | Fact | The four r script tools are offered to every agent only when script execution is wired up.   |
| `CountAvailableToolsAlwaysCountsThink`                                           | Fact | Count available tools always counts think.                                                   |
| `CountAvailableToolsStillCountsThePermissionFreeToolsWhenEverythingElseIsDenied` | Fact | Count available tools still counts the permission free tools when everything else is denied. |
| `CountAvailableJoobriksExcludesGeneralAndIsInternalAgentTypes`                   | Fact | Count available joobriks excludes general and is internal agent types.                       |
| `CountAvailableJoobriksIsZeroWhenPermissionIsDenied`                             | Fact | Count available joobriks is zero when permission is denied.                                  |
| `CreateAsyncStillBuildsAnAgentThatHasReachedTheSpawnDepthCeilingAsync`           | Fact | Create async still builds an agent that has reached the spawn depth ceiling.                 |
| `CreateAsyncThrowsWhenTheCallerIsNotLandlordForALandlordOnlyAgentTypeAsync`      | Fact | Create async throws when the caller is not landlord for a landlord only agent type.          |
| `CreateAsyncSucceedsWhenTheCallerIsLandlordForALandlordOnlyAgentTypeAsync`       | Fact | Create async succeeds when the caller is landlord for a landlord only agent type.            |
| `UnknownAgentTypeRemainsAPlainArgumentExceptionAsync`                            | Fact | Unknown agent type remains a plain argument exception.                                       |

### AgentFactorySpecialistDescriptionTests

`Jube.Test.AskJooby.AgentFactorySpecialistDescriptionTests` — 4 tests. Category: AskJooby.

| Test                                                             | Kind | Verifies                                                                 |
|------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `AStableWithItsOwnSpecialistsHasThemAppendedByName`              | Fact | A stable with its own specialists has them appended by name.             |
| `AnUnrestrictedAgentWithNullAllowedDelegatesGetsNothingAppended` | Fact | An unrestricted agent with null allowed delegates gets nothing appended. |
| `ALeafWithNoDelegatesGetsNothingAppended`                        | Fact | A leaf with no delegates gets nothing appended.                          |
| `FallsBackToInstructionsWhenThereIsNoDelegationSummary`          | Fact | Falls back to instructions when there is no delegation summary.          |

### AgentGroundingTextTests

`Jube.Test.AskJooby.AgentGroundingTextTests` — 3 tests. Category: AskJooby.

| Test                                                                    | Kind | Verifies                                                                          |
|-------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `CollectReturnsTheValidatorsInstructionsAndItsToolsUnderItsDisplayName` | Fact | Collect returns the validators instructions and its tools under its display name. |
| `CollectSkipsAgentTypesThatAreNotRegistered`                            | Fact | Collect skips agent types that are not registered.                                |
| `CollectDeduplicatesRepeatedAgentTypes`                                 | Fact | Collect deduplicates repeated agent types.                                        |

### AgentGuidanceExchangeTests

`Jube.Test.AskJooby.AgentGuidanceExchangeTests` — 7 tests. Category: Unit.

| Test                                                             | Kind | Verifies                                                                     |
|------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `EveryJoobrikStillWorkingHearsItAndEachOfThemOnlyOnce`           | Fact | Every joobrik still working hears it and each of them only once.             |
| `AJoobrikSpawnedAfterTheCallerSpokeStillHearsIt`                 | Fact | A joobrik spawned after the caller spoke still hears it.                     |
| `OneTurnsGuidanceNeverReachesAnother`                            | Fact | One turns guidance never reaches another.                                    |
| `ReleasingTheTurnStopsStaleGuidanceReachingTheNextOne`           | Fact | Releasing the turn stops stale guidance reaching the next one.               |
| `TheOldestIsDroppedFirstBecauseTheNewestIsWhatTheyMostWantHeard` | Fact | The oldest is dropped first because the newest is what they most want heard. |
| `NothingPendingIsTheCommonCaseAndCostsNothing`                   | Fact | Nothing pending is the common case and costs nothing.                        |
| `BlankGuidanceIsNotDelivered`                                    | Fact | Blank guidance is not delivered.                                             |

### AgentIdleWatchdogTests

`Jube.Test.AskJooby.AgentIdleWatchdogTests` — 6 tests. Category: AskJooby.

| Test                                                                     | Kind | Verifies                                                                    |
|--------------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `AnAgentThatKeepsTalkingIsNeverCutOffHoweverLongItRunsAsync`             | Fact | An agent that keeps talking is never cut off however long it runs.          |
| `AnAgentThatGoesSilentIsRetiredRatherThanWaitedOnForeverAsync`           | Fact | An agent that goes silent is retired rather than waited on forever.         |
| `TheStalledAgentIsActuallyCancelledAndNotLeftRunningAsync`               | Fact | The stalled agent is actually cancelled and not left running.               |
| `ANonPositiveTimeoutLetsEverythingThroughUnwatchedAsync`                 | Fact | A non positive timeout lets everything through unwatched.                   |
| `CallerCancellationStillPropagatesRatherThanBeingTreatedAsIdlenessAsync` | Fact | Caller cancellation still propagates rather than being treated as idleness. |
| `AnEmptyRunCompletesWithoutBeingCalledIdleAsync`                         | Fact | An empty run completes without being called idle.                           |

### AgentRouterEmbeddingBatchTests

`Jube.Test.AskJooby.AgentRouterEmbeddingBatchTests` — 5 tests. Category: AskJooby.

| Test                                                                                  | Kind | Verifies                                                                                         |
|---------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `TheWholeRoutingCorpusIsEmbeddedInOneRequestAndNotOnePerExemplarAsync`                | Fact | The whole routing corpus is embedded in one request and not one per exemplar.                    |
| `WarmingTheCacheTakesOneRequestAndLeavesTheFirstTurnNothingToEmbedButItsOwnTaskAsync` | Fact | Warming the cache takes one request and leaves the first turn nothing to embed but its own task. |
| `AnEmbeddingProviderThatRejectsTheRequestFallsThroughAndSaysSoAsync`                  | Fact | An embedding provider that rejects the request falls through and says so.                        |
| `TheLedgerSaysWhichTierDecidedAndWhetherEmbeddingsWereReachedForAsync`                | Fact | The ledger says which tier decided and whether embeddings were reached for.                      |
| `ASecondRoutingCallEmbedsOnlyTheNewTaskBecauseTheExemplarsAreCachedAsync`             | Fact | A second routing call embeds only the new task because the exemplars are cached.                 |

### AgentRouterPermissionTests

`Jube.Test.AskJooby.AgentRouterPermissionTests` — 4 tests. Category: AskJooby.

| Test                                                                              | Kind | Verifies                                                                                   |
|-----------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `RouteAsyncNeverReturnsAnAgentTypeNotInTheAvailableSetAsync`                      | Fact | Route async never returns an agent type not in the available set.                          |
| `RouteAsyncRegexMatchesAnObviousResearchTaskAsync`                                | Fact | Route async regex matches an obvious research task.                                        |
| `RouteAsyncFallsBackToGeneralWhenNothingMatchesAsync`                             | Fact | Route async falls back to general when nothing matches.                                    |
| `RouteAsyncUsesTheLlmFallbackWhenNoEmbedderIsConfiguredAndRegexDoesNotMatchAsync` | Fact | Route async uses the llm fallback when no embedder is configured and regex does not match. |

### AgentRouterPinnedTests

`Jube.Test.AskJooby.AgentRouterPinnedTests` — 3 tests. Category: AskJooby.

| Test                                                                     | Kind | Verifies                                                                                                                                                                                                    |
|--------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `APinnedAgentIsReturnedWithoutAskingTheModelAndRecordedAsPinnedAsync`    | Fact | A task with a pinned agent type that the caller may use goes to that agent, the routing model is never called even though the wording would match another rule, and the ledger records the stage as Pinned. |
| `APinnedAgentTheCallerCannotUseIsIgnoredAndTheTaskIsRoutedNormallyAsync` | Fact | A pin naming an agent the caller's permissions exclude is ignored rather than honoured, so a process step cannot give a person an agent they could not ask for.                                             |
| `AnInternalAgentCannotBePinnedAsync`                                     | Fact | The internal fact checker is refused as a pin and the task is routed normally.                                                                                                                              |

### AgentRoutingDomainTests

`Jube.Test.AskJooby.AgentRoutingDomainTests` — 4 tests. Category: Unit.

The routing domain an agent searches within: a hierarchy agent searches the domain it sits under, a domain agent its
own, and an agent outside every domain has none.

| Test                                                | Kind   | Verifies                                                    |
|-----------------------------------------------------|--------|-------------------------------------------------------------|
| `AHierarchyAgentSearchesWithinTheDomainItSitsUnder` | Fact   | A hierarchy agent searches within the domain it sits under. |
| `ADomainAgentSearchesWithinItsOwnDomain`            | Theory | A domain agent searches within its own domain.              |
| `AnAgentOutsideEveryDomainHasNone`                  | Fact   | An agent outside every domain has none.                     |
| `EveryHierarchyAgentResolvesToItsListedDomain`      | Fact   | Every hierarchy agent resolves to its listed domain.        |

### CalculationDeskAgentDefinitionsTests

`Jube.Test.AskJooby.CalculationDeskAgentDefinitionsTests` — 9 tests. Category: Unit.

| Test                                                          | Kind | Verifies                                                                |
|---------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `TheAgentsHoldingFunctionToolsAreTheLeavesOfTheDomain`        | Fact | The agents holding function tools are the leaves of the domain.         |
| `TheDomainDelegatesToItsSupervisorsAndEveryLeafHasExactlyOne` | Fact | The domain delegates to its supervisors and every leaf has exactly one. |
| `EveryAgentAsksOnlyForAskJoobyAccess`                         | Fact | Every agent asks only for ask jooby access.                             |
| `EveryLeafIsWithinThreeHopsOfTheRoot`                         | Fact | Every leaf is within three hops of the root.                            |
| `OnlyTheLeavesCarryTheExactToolsNote`                         | Fact | Only the leaves carry the exact tools note.                             |
| `EverySummaryStatesTheNumberOfOperationsActuallyBound`        | Fact | Every summary states the number of operations actually bound.           |
| `DisplayNamesStayUnique`                                      | Fact | Display names stay unique.                                              |
| `TheRootAndTheRouterBothKnowTheDomain`                        | Fact | The root and the router both know the domain.                           |
| `NoAgentOfTheDomainHoldsAToolThatNeedsASnapshot`              | Fact | No agent of the domain holds a tool that needs a snapshot.              |

### FunctionToolGuardTests

`Jube.Test.AskJooby.FunctionToolGuardTests` — 3 tests. Category: Unit.

| Test                                                        | Kind   | Verifies                                                       |
|-------------------------------------------------------------|--------|----------------------------------------------------------------|
| `ADecodedInstructionOverrideIsBlockedByTheResultGuardAsync` | Fact   | A decoded instruction override is blocked by the result guard. |
| `AnOrdinaryCallAndItsResultPassBothGuardsAsync`             | Theory | An ordinary call and its result pass both guards.              |
| `TheCallGuardCurrentlyBlocksTheseOrdinaryArgumentsAsync`    | Theory | The call guard currently blocks these ordinary arguments.      |

### RoutingDirectRulesTests

`Jube.Test.AskJooby.RoutingDirectRulesTests` — 3 tests. Category: AskJooby.

| Test                                                          | Kind   | Verifies                                                                                                                                                                                                                                                                                              |
|---------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryDirectRuleNamesAnAgentThatExistsAndIsNotInternal`       | Fact   | Each deterministic leaf route names an agent that exists in the catalogue and is not internal, so a renamed agent breaks the build rather than the routing.                                                                                                                                           |
| `AnUnmistakableAskIsRoutedStraightToTheLeafThatHoldsItsTools` | Theory | Golden ask wordings about the process engine, process instances, case notes, checklists, holds, the network, models, rules, sanctions, charts, users and roles, the database and logs, queues and conversations each match the agent that holds the tool, leaf or domain, with no routing model call. |
| `AnAskThatOnlyMentionsAnOrdinaryWordIsLeftToTheRouter`        | Theory | Asks that use process, engine, checklist or database in another sense, or are about something else, match no direct rule and keep the existing routing.                                                                                                                                               |

### RoutingGoldenCorpusTests

`Jube.Test.AskJooby.RoutingGoldenCorpusTests` — 5 tests. Category: Unit.

Routing accuracy measured on the golden asks with no model: every ask that names an expected route is routed through the
real router with a model that counts its calls.

| Test                                                                | Kind | Verifies                                                                                                                                                                          |
|---------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryGoldenAskThatExpectsARouteGetsItWithoutAModelBeingAskedAsync` | Fact | Each of the 48 golden asks with an expected route reaches exactly that agent at the Pattern stage with zero routing model calls, and the failure lists every miss with its stage. |
| `EveryExpectedRouteNamesAnAgentThatExistsAndIsNotInternal`          | Fact | Each expected route in the corpus names an agent that exists in the catalogue and is not internal.                                                                                |
| `AnAskTheCorpusLeavesToTheRouterIsNotCapturedByAWordingRule`        | Fact | The five asks the corpus deliberately leaves to the router (documentation how-tos, turn health and preservation) match no direct rule.                                            |
| `NoSecondRuleDisagreesWithTheRouteOfAGoldenAskItWouldBeChosenAfter` | Fact | No golden ask is matched by direct rules naming two different agents, so the route does not depend on the order of the rule families.                                             |
| `TheScriptedRoutingAccuracyOnTheGoldenCorpusIsTotalAsync`           | Fact | The routing accuracy over the asks with an expected route is 100 percent, the figure the Tuning page reports as scripted.                                                         |

### RoutingSafeguardTests

`Jube.Test.AskJooby.RoutingSafeguardTests` — 10 tests. Category: Unit.

The safeguards that stop a wrong route spreading: no model is called.

| Test                                                                              | Kind   | Verifies                                                                                                                                                                                            |
|-----------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AReplyThatSaysTheRequestIsOutOfScopeIsRecognisedAsADecline`                      | Theory | Replies that say the request is outside the specialist's scope, that it has no tool for it or that another specialist should have it are declines, and an ordinary answer or an empty reply is not. |
| `AModelPickFarFromTheQuestionInMeaningIsCorrectedToTheCloserAgent`                | Fact   | A model's choice scoring 0.40 where another agent scores 0.78 is replaced by the closer agent.                                                                                                      |
| `AModelPickThatIsReasonablyCloseOrWhereNothingIsCloseIsLeftAlone`                 | Fact   | A model's choice within 0.10 of the best, or a case where the best is below 0.70, or where the model chose the best, is not overridden.                                                             |
| `TwoAgentsScoringAlmostTheSameAreAmbiguous`                                       | Fact   | Two agents within 0.03 are ambiguous, so similarity does not decide and the model is asked, while a 0.20 lead is not ambiguous.                                                                     |
| `OnlyARouteDecidedByARuleOrByMeaningIsTrustedEnoughToStick`                       | Theory | Pattern and Embedding routes are trusted for sticking, and Model, Default and Safeguard routes are not.                                                                                             |
| `AFollowUpSticksToTheAgentOfATrustedRoute`                                        | Fact   | A short follow up after a similarity route stays with that agent, as before.                                                                                                                        |
| `AFollowUpDoesNotStickToARouteThatAModelGuessed`                                  | Theory | A short follow up after a Model or Safeguard route is not kept, so a guess is not carried through the conversation.                                                                                 |
| `AFollowUpDoesNotStickToAnAgentThatSaidItWasOutOfScope`                           | Fact   | A short follow up after a reply that declined is not kept with that agent.                                                                                                                          |
| `AFollowUpDoesNotStickWhenAnotherAgentIsClearlyCloserEvenBelowTheConfidenceFloor` | Fact   | A follow up where another agent scores 0.72 against 0.30 for the last one is routed afresh although 0.72 is below the 0.80 floor.                                                                   |
| `TheAgentThatDeclinedIsNotChosenAgainEvenWhenTheModelNamesItAsync`                | Fact   | When the previous agent declined, it is removed from the candidates, so even a routing model that names it does not send the message back to it.                                                    |

### TurnCostEmbeddingFeeTests

`Jube.Test.AskJooby.TurnCostEmbeddingFeeTests` — 1 test. Category: AskJooby.

| Test                                                                                            | Kind | Verifies                                                                                                                                                                                                        |
|-------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryMomentOfTheWeekHasAnEmbeddingRateSoATurnThatSearchedDocumentationStillHasATotalCostAsync` | Fact | Against the migrated fee table, an embedding call priced at any hour of any day of the week returns a cost and not null, which is what left the total cost of every turn that searched the documentation empty. |

### AgentStreamNarratorTests

`Jube.Test.AskJooby.AgentStreamNarratorTests` — 48 tests. Category: AskJooby.

| Test                                                                             | Kind   | Verifies                                                                                       |
|----------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------|
| `DescribeIncludesTheExceptionMessageWhenASpawnedAgentFails`                      | Fact   | Describe includes the exception message when a spawned agent fails.                            |
| `DescribeIncludesTheExceptionMessageForAnyOtherFailedTool`                       | Fact   | Describe includes the exception message for any other failed tool.                             |
| `DescribeEchoesRememberSSuccessTextRatherThanAGenericLine`                       | Fact   | Describe echoes remember s success text rather than a generic line.                            |
| `DescribeCountsRecallHitsRatherThanShowingRawContent`                            | Fact   | Describe counts recall hits rather than showing raw content.                                   |
| `DescribeCountsSearchHistoryHitsRatherThanShowingRawContent`                     | Fact   | Describe counts search history hits rather than showing raw content.                           |
| `DescribeReportsNoMatchesForSearchHistory`                                       | Fact   | Describe reports no matches for search history.                                                |
| `DescribeStartUsesTheAnimalPersonaVerbsForEachTool`                              | Fact   | Describe start uses the animal persona verbs for each tool.                                    |
| `DescribeStartAnnouncesHerdingTheJoobriksForSpawnAgents`                         | Fact   | Describe start announces herding the joobriks for spawn agents.                                |
| `ASurfacedFailureStillReadsAsAFailureRatherThanAnOddLookingAnswer`               | Fact   | A surfaced failure still reads as a failure rather than an odd looking answer.                 |
| `AToolPillCarriesTheExchangeBehindItSoTheCallerCanSeeWhatWasPassedAndReturned`   | Fact   | A tool pill carries the exchange behind it so the caller can see what was passed and returned. |
| `AFailedToolSaysSoInTheExchangeRatherThanShowingAnEmptyReturn`                   | Fact   | A failed tool says so in the exchange rather than showing an empty return.                     |
| `AToolCalledWithNothingAndReturningNothingCarriesNoExchangeAtAll`                | Fact   | A tool called with nothing and returning nothing carries no exchange at all.                   |
| `ADelegationEndsWithTheJoobriksCompletionWordInsteadOfAGistOfItsReport`          | Fact   | A delegation ends with the joobriks completion word instead of a gist of its report.           |
| `ALongReportNoLongerLeaksAnyOfItsTextIntoTheActivityLine`                        | Fact   | A long report no longer leaks any of its text into the activity line.                          |
| `AReportThatCameBackEmptyStillCompletesWithItsWord`                              | Fact   | A report that came back empty still completes with its word.                                   |
| `AFanOutAttributesEachGistToTheJoobrikThatGaveIt`                                | Fact   | A fan out attributes each gist to the joobrik that gave it.                                    |
| `EveryAgentInTheHierarchyHasAPersonaOfItsOwnAndNoTwoShareOne`                    | Fact   | Every agent in the hierarchy has a persona of its own and no two share one.                    |
| `EveryNamedAgentOpensItsPromptWithItsOwnNameAndGenderAndHasACompletionWord`      | Fact   | Every named agent opens its prompt with its own name and gender and has a completion word.     |
| `DescribeAgentLabelIsTheAgentsNameAloneAndNotItsJobTitle`                        | Fact   | Describe agent label is the agents name alone and not its job title.                           |
| `ASelfSpawnIsAnnouncedAsAFurtherStrandRatherThanAnotherAgent`                    | Fact   | A self spawn is announced as a further strand rather than another agent.                       |
| `ASelfSpawnsStepsAreDistinguishableFromItsParents`                               | Fact   | A self spawns steps are distinguishable from its parents.                                      |
| `AFanOutNumbersSelfSpawnsAsStrandsAndEveryoneElseByPosition`                     | Fact   | A fan out numbers self spawns as strands and everyone else by position.                        |
| `TheCheckerIsNamedFromTheValidatorDefinitionRatherThanWrittenOutAgain`           | Fact   | The checker is named from the validator definition rather than written out again.              |
| `TheRetiredReasonerIsNoLongerNarrated`                                           | Fact   | The retired reasoner is no longer narrated.                                                    |
| `DescribeStartNamesTheAgentsAFanOutIsCallingIn`                                  | Fact   | Describe start names the agents a fan out is calling in.                                       |
| `DescribeStartNamesEverySpawnedLeafSeparatelyRatherThanCollapsingThem`           | Fact   | Describe start names every spawned leaf separately rather than collapsing them.                |
| `DescribeStartFallsBackToTheHerdingLineWhenTheFanOutNamesNoAgent`                | Fact   | Describe start falls back to the herding line when the fan out names no agent.                 |
| `DescribeReportsBackForSpawnAgentsOnSuccessAndFailure`                           | Fact   | Describe reports back for spawn agents on success and failure.                                 |
| `DescribeReportsBackSilentlyOnSuccessWithNoExceptionNoise`                       | Fact   | Describe reports back silently on success with no exception noise.                             |
| `DescribeReadsTheActualBiteCountBackOutOfTheSearchRagResult`                     | Fact   | Describe reads the actual bite count back out of the search rag result.                        |
| `DescribeUsesSingularBiteForExactlyOneResult`                                    | Fact   | Describe uses singular bite for exactly one result.                                            |
| `DescribeReportsNoBitesFoundWhenSearchRagFindsNothing`                           | Fact   | Describe reports no bites found when search rag finds nothing.                                 |
| `DescribeStartSuppressesTheGenericStepPillForAskClarifyingQuestion`              | Fact   | Describe start suppresses the generic step pill for ask clarifying question.                   |
| `DescribeTurnsAskClarifyingQuestionIntoAClarificationItemCarryingTheRealOptions` | Fact   | Describe turns ask clarifying question into a clarification item carrying the real options.    |
| `DescribeFallsBackToAStepLineIfAskClarifyingQuestionsPayloadIsUnparseable`       | Fact   | Describe falls back to a step line if ask clarifying questions payload is unparseable.         |
| `DescribeReportsTheExceptionMessageWhenAskClarifyingQuestionFails`               | Fact   | Describe reports the exception message when ask clarifying question fails.                     |
| `DescribeStartNamesADomainJoobrikRatherThanPrintingItsSlug`                      | Fact   | Describe start names a domain joobrik rather than printing its slug.                           |
| `DescribeNamesADomainJoobrikOnSuccessAndOnFailure`                               | Fact   | Describe names a domain joobrik on success and on failure.                                     |
| `DescribeStartFallsBackToTheSlugForAnAgentThatCarriesNoName`                     | Fact   | Describe start falls back to the slug for an agent that carries no name.                       |
| `DescribeAgentLabelDecoratesOnlyTheAgentsThatCarryAName`                         | Theory | Describe agent label decorates only the agents that carry a name.                              |
| `DescribeStartHumanisesABoundServiceOperationName`                               | Fact   | Describe start humanises a bound service operation name.                                       |
| `DescribeHumanisesABoundServiceOperationNameOnSuccessAndOnFailure`               | Fact   | Describe humanises a bound service operation name on success and on failure.                   |
| `RoutingPassesTheYokeRatherThanCallingSomeoneIn`                                 | Fact   | Routing passes the yoke rather than calling someone in.                                        |
| `TheSpawnBannerAndTheHandoffBannerDoNotReadAsTheSameEvent`                       | Fact   | The spawn banner and the handoff banner do not read as the same event.                         |
| `TheRoutingDetailNamesTheTierThatDecidedAndTheAgentThatNowHoldsTheTurn`          | Fact   | The routing detail names the tier that decided and the agent that now holds the turn.          |
| `TheRoutingDetailLeavesOutAConfidenceTheTierNeverProduced`                       | Fact   | The routing detail leaves out a confidence the tier never produced.                            |
| `EveryTierReadsAsProseRatherThanAsItsEnumName`                                   | Theory | Every tier reads as prose rather than as its enum name.                                        |
| `DescribeCarriesWhetherTheClarificationOptionsAreExclusive`                      | Theory | The clarification payload says whether one option rules out the others.                        |

### AgentToolIconsTests

`Jube.Test.AskJooby.AgentToolIconsTests` — 7 tests. Category: Unit.

| Test                                            | Kind   | Verifies                                               |
|-------------------------------------------------|--------|--------------------------------------------------------|
| `EveryCoreToolHasItsOwnIcon`                    | Fact   | Every core tool has its own icon.                      |
| `EveryAnalyticsToolResolvesToItsGroupIcon`      | Fact   | Every analytics tool resolves to its group icon.       |
| `EveryServiceOperationResolvesToADomainIcon`    | Fact   | Every service operation resolves to a domain icon.     |
| `TreeChildrenNavigationTakesTheIconOfItsEntity` | Theory | Tree children navigation takes the icon of its entity. |
| `EveryIconInTheEnumHasABrowserBody`             | Fact   | Every icon in the enum has a browser body.             |
| `EveryFunctionToolGroupHasItsOwnIcon`           | Fact   | Every function tool group has its own icon.            |
| `StepForAToolCarriesItsIcon`                    | Fact   | Step for a tool carries its icon.                      |

### AgentToolNarrationTests

`Jube.Test.AskJooby.AgentToolNarrationTests` — 9 tests. Category: Unit.

| Test                                                                                 | Kind   | Verifies                                                                                            |
|--------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `DescribeStartingTurnsACataloguedNameIntoAParticiplePhrase`                          | Theory | Describe starting turns a catalogued name into a participle phrase.                                 |
| `DescribeFinishedTurnsACataloguedNameIntoAPastTensePhrase`                           | Theory | Describe finished turns a catalogued name into a past tense phrase.                                 |
| `DescribeStartingNeverMangesAnAcronymOrAProductName`                                 | Theory | Describe starting never manges an acronym or a product name.                                        |
| `DescribeStartingTakesTheOperationFromBeforeTheQualifierRatherThanInsideIt`          | Theory | Describe starting takes the operation from before the qualifier rather than inside it.              |
| `DescribeStartingCollapsesAWordTheOperationSuffixRepeats`                            | Theory | Describe starting collapses a word the operation suffix repeats.                                    |
| `DescribeStartingOnlyArticlesASingularSubjectAndPicksTheRightArticle`                | Theory | Describe starting only articles a singular subject and picks the right article.                     |
| `DescribeReturnsNothingWhenNoOperationIsRecognisedSoTheCallerKeepsTheRawName`        | Theory | Describe returns nothing when no operation is recognised so the caller keeps the raw name.          |
| `DescribeUsesTheSentenceForAToolWhoseNameHasNoRecognisedOperationOrAnAddedOperation` | Theory | Describe uses the sentence for a tool whose name has no recognised operation or an added operation. |
| `EveryServiceOperationHasANarrationSentenceBothWhileRunningAndWhenFinished`          | Fact   | Every service operation has a narration sentence both while running and when finished.              |

### AskJoobyChatAuditAiAnalysisTests

`Jube.Test.AskJooby.AskJoobyChatAuditAiAnalysisTests` — 9 tests. Category: AskJooby.

| Test                                                                         | Kind | Verifies                                                                            |
|------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `BuildPromptIncludesTheTitleAndEveryReport`                                  | Fact | Build prompt includes the title and every report.                                   |
| `BuildPromptGroundsInTheInvolvedAgentsOwnInstructionsWhenKnown`              | Fact | Build prompt grounds in the involved agents own instructions when known.            |
| `BuildPromptOmitsGroundingWhenNoAgentTypesAreKnown`                          | Fact | Build prompt omits grounding when no agent types are known.                         |
| `BuildPromptIncludesCodeGroundingSectionsWhenGiven`                          | Fact | Build prompt includes code grounding sections when given.                           |
| `BuildPromptOmitsCodeGroundingSectionsWhenNotGiven`                          | Fact | Build prompt omits code grounding sections when not given.                          |
| `AnalyzeAsyncReturnsTheTrimmedResponseTextOnSuccessAsync`                    | Fact | Analyze async returns the trimmed response text on success.                         |
| `AnalyzeAsyncReportsTheFailureReasonRatherThanThrowingWhenTheCallFailsAsync` | Fact | Analyze async reports the failure reason rather than throwing when the call fails.  |
| `AnalyzeAsyncReportsATimeoutReasonRatherThanHangingWhenTheCallTimesOutAsync` | Fact | Analyze async reports a timeout reason rather than hanging when the call times out. |
| `AnalyzeAsyncReportsAFailureReasonForAnEmptyResponseAsync`                   | Fact | Analyze async reports a failure reason for an empty response.                       |

### AskJoobyChatAuditBundleBuilderTests

`Jube.Test.AskJooby.AskJoobyChatAuditBundleBuilderTests` — 3 tests. Category: AskJooby.

| Test                                                                 | Kind | Verifies                                                                           |
|----------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `AToolCallsFullResultIsFiledNotInlinedButIsStillReachableFromTheLog` | Fact | A tool calls full result is filed not inlined but is still reachable from the log. |
| `ADataCacheTableOverTheRowLimitIsPreviewedInTheLogButFullInTheCsv`   | Fact | A data cache table over the row limit is previewed in the log but full in the csv. |
| `TheManifestIndexesEveryArtifactByItsActualPath`                     | Fact | The manifest indexes every artifact by its actual path.                            |

### AskJoobyChatAuditCodeGroundingTests

`Jube.Test.AskJooby.AskJoobyChatAuditCodeGroundingTests` — 4 tests. Category: AskJooby.

| Test                                                           | Kind | Verifies                                                           |
|----------------------------------------------------------------|------|--------------------------------------------------------------------|
| `BuildAgentCodeAsyncKeepsOnlyCodeCategoryHitsAsync`            | Fact | Build agent code async keeps only code category hits.              |
| `BuildAgentCodeAsyncDedupesTheSameChunkAcrossAgentTypesAsync`  | Fact | Build agent code async dedupes the same chunk across agent types.  |
| `BuildAgentCodeAsyncReturnsNullWhenNothingIsCodeAsync`         | Fact | Build agent code async returns null when nothing is code.          |
| `BuildAgentCodeAsyncStopsOnceTheCharacterBudgetIsReachedAsync` | Fact | Build agent code async stops once the character budget is reached. |

### AskJoobyChatAuditContextEfficiencyTests

`Jube.Test.AskJooby.AskJoobyChatAuditContextEfficiencyTests` — 4 tests. Category: AskJooby.

| Test                                                                 | Kind | Verifies                                                                        |
|----------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `NoModelCallsProducesAnEmptySection`                                 | Fact | No model calls produces an empty section.                                       |
| `TheLargestModelCallByInputTokensIsSurfacedWithItsAgentType`         | Fact | The largest model call by input tokens is surfaced with its agent type.         |
| `TheLargestToolResultAcrossAnyToolIsSurfacedNotJustRag`              | Fact | The largest tool result across any tool is surfaced not just rag.               |
| `CompactionPressureReportsHowMuchHadAlreadyBuiltUpBeforeTheFirstOne` | Fact | Compaction pressure reports how much had already built up before the first one. |

### AskJoobyChatAuditCoverageTests

`Jube.Test.AskJooby.AskJoobyChatAuditCoverageTests` — 3 tests. Category: AskJooby.

| Test                                                          | Kind | Verifies                                                              |
|---------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `EveryAskJoobyRelationIsEitherRenderedOrDeliberatelyExcluded` | Fact | Every ask jooby relation is either rendered or deliberately excluded. |
| `NothingIsClaimedAsRenderedThatTheContextDoesNotHave`         | Fact | Nothing is claimed as rendered that the context does not have.        |
| `EveryExclusionCarriesAReason`                                | Fact | Every exclusion carries a reason.                                     |

### AskJoobyChatAuditHealthSignalsTests

`Jube.Test.AskJooby.AskJoobyChatAuditHealthSignalsTests` — 5 tests. Category: AskJooby.

| Test                                                                     | Kind | Verifies                                                                               |
|--------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `AQuietConversationWithNothingUnusualFlagsNothing`                       | Fact | A quiet conversation with nothing unusual flags nothing.                               |
| `ThreeIdenticalToolCallsByTheSameRunAreFlaggedAsARetryLoop`              | Fact | Three identical tool calls by the same run are flagged as a retry loop.                |
| `ARunThatBouncesBackToItsGrandparentsAgentTypeIsFlaggedAsAHandoffBounce` | Fact | A run that bounces back to its grandparents agent type is flagged as a handoff bounce. |
| `ARunWithManyModelCallsAndNoResultIsFlaggedAsEffortWithoutOutput`        | Fact | A run with many model calls and no result is flagged as effort without output.         |
| `TheHealthJsonCarriesTheSameFlagCountAsTheMarkdownOverallLine`           | Fact | The health json carries the same flag count as the markdown overall line.              |

### AskJoobyChatAuditMarkdownBuilderGuidanceNudgeTests

`Jube.Test.AskJooby.AskJoobyChatAuditMarkdownBuilderGuidanceNudgeTests` — 3 tests. Category: AskJooby.

| Test                                                                  | Kind | Verifies                                                                            |
|-----------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `ANudgeThatWasPickedUpShowsWhenAndTheAgentsImmediateReaction`         | Fact | A nudge that was picked up shows when and the agents immediate reaction.            |
| `ANudgeThatWasNeverDrainedSaysSoRatherThanHidingIt`                   | Fact | A nudge that was never drained says so rather than hiding it.                       |
| `SeveralNudgesDrainedByOneStepShareOnePickupAndAreNotAssumedOneToOne` | Fact | Several nudges drained by one step share one pickup and are not assumed one to one. |

### AskJoobyChatAuditRagGapSignalsTests

`Jube.Test.AskJooby.AskJoobyChatAuditRagGapSignalsTests` — 5 tests. Category: AskJooby.

| Test                                                            | Kind | Verifies                                                                  |
|-----------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `AConversationWithNoGapsFlagsNothing`                           | Fact | A conversation with no gaps flags nothing.                                |
| `AnEmptySearchRagResultIsFlaggedWithItsQuery`                   | Fact | An empty search rag result is flagged with its query.                     |
| `AValidationOmissionEntryIsFlaggedAsAPastureCoverageGap`        | Fact | A validation omission entry is flagged as a pasture coverage gap.         |
| `AValidationThatNeverPickedUpIsFlaggedSeparatelyFromAnOmission` | Fact | A validation that never picked up is flagged separately from an omission. |
| `SqlFallbackIsCountedButNeverCountedAsAFlaggedGap`              | Fact | Sql fallback is counted but never counted as a flagged gap.               |

### AskJoobyChatAuditRagPerformanceTests

`Jube.Test.AskJooby.AskJoobyChatAuditRagPerformanceTests` — 3 tests. Category: AskJooby.

| Test                                        | Kind | Verifies                                         |
|---------------------------------------------|------|--------------------------------------------------|
| `NoSearchRagCallsProducesAnEmptySection`    | Fact | No search rag calls produces an empty section.   |
| `SummarisesHitCountResponseSizeAndDuration` | Fact | Summarises hit count response size and duration. |
| `NonSearchRagToolCallsAreIgnored`           | Fact | Non search rag tool calls are ignored.           |

### AskJoobyChatAuditServiceTests

`Jube.Test.AskJooby.AskJoobyChatAuditServiceTests` — 4 tests. Category: AskJooby. Collection: Database.

| Test                                                                | Kind | Verifies                                                                 |
|---------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `GenerateAsyncSucceedsForTheConversationsOwnCreatorAsync`           | Fact | Generate async succeeds for the conversations own creator.               |
| `GenerateAsyncIsForbiddenForADifferentUserInTheSameTenantAsync`     | Fact | Generate async is forbidden for a different user in the same tenant.     |
| `GenerateAsyncIsForbiddenForANonLandlordUserEvenHoldingAccessAsync` | Fact | Generate async is forbidden for a non landlord user even holding access. |
| `GenerateAsyncIsNotFoundForAUserInADifferentTenantAsync`            | Fact | Generate async is not found for a user in a different tenant.            |

### AskJoobyChatTranscriptServiceTests

`Jube.Test.AskJooby.AskJoobyChatTranscriptServiceTests` — 12 tests. Category: AskJooby. Collection: Database.

| Test                                                                    | Kind   | Verifies                                                                     |
|-------------------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `GenerateAsyncSucceedsForANonLandlordUserHoldingAccessAsync`            | Fact   | Generate async succeeds for a non landlord user holding access.              |
| `GenerateAsyncSucceedsForALandlordUserWithNoOrdinaryPermissionsAsync`   | Fact   | Generate async succeeds for a landlord user with no ordinary permissions.    |
| `GenerateAsyncIsForbiddenForAnActiveUserWithoutTheAskJoobyGrantAsync`   | Fact   | Generate async is forbidden for an active user without the Ask Jooby grant.  |
| `GenerateAsyncIsForbiddenForAnInactiveUserAsync`                        | Fact   | Generate async is forbidden for an inactive user.                            |
| `GenerateAsyncIsForbiddenForAPasswordLockedUserAsync`                   | Fact   | Generate async is forbidden for a password locked user.                      |
| `ActiveUserIsTrueForAnActiveUserWithoutAnExplicitAccessGrantAsync`      | Fact   | Active user is true for an active user without an explicit access grant.     |
| `ActiveUserIsFalseForAnInactiveOrPasswordLockedUserAsync`               | Theory | Active user is false for an inactive or password locked user.                |
| `ActiveUserIsFalseForAnUnknownUserAsync`                                | Fact   | Active user is false for an unknown user.                                    |
| `GenerateAsyncIsForbiddenForADifferentUserInTheSameTenantAsync`         | Fact   | Generate async is forbidden for a different user in the same tenant.         |
| `GenerateAsyncIsNotFoundForAUserInADifferentTenantAsync`                | Fact   | Generate async is not found for a user in a different tenant.                |
| `GenerateAsyncStatesHistoryWasNeverFoldedWhenThereWasNoCompactionAsync` | Fact   | Generate async states history was never folded when there was no compaction. |
| `GenerateAsyncStatesHistoryWasFoldedButNeverLostWhenCompactionRanAsync` | Fact   | Generate async states history was folded but never lost when compaction ran. |

### AskJoobyContentSafetyTests

`Jube.Test.AskJooby.AskJoobyContentSafetyTests` — 2 tests. Category: AskJooby. Collection: Database.

| Test                                                                                           | Kind | Verifies                                                                                                                                 |
|------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------|
| `AnUnsupportedClarificationOptionIsCaughtAndCaveatedRatherThanReachingTheCallerUnflaggedAsync` | Fact | An unsupported clarification option is caught and caveated rather than reaching the caller unflagged.                                    |
| `TheFinalTextOfAClarificationTurnReplacesWhatWasStreamedSoTheReplyIsNotDoubledAsync`           | Fact | On a turn that ends in a clarifying question the final saved text replaces what was streamed, so the caller never shows the reply twice. |

### AskJoobyConversationCompactionTests

`Jube.Test.AskJooby.AskJoobyConversationCompactionTests` — 1 test. Category: AskJooby. Collection: Database.

| Test                                                                     | Kind | Verifies                                                                      |
|--------------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `SendingAMessageOnceTheTurnCountThresholdIsReachedActuallyCompactsAsync` | Fact | Sending a message once the turn count threshold is reached actually compacts. |

### AskJoobyConversationFeedbackTests

`Jube.Test.AskJooby.AskJoobyConversationFeedbackTests` — 6 tests. Category: AskJooby. Collection: Database.

| Test                                                                   | Kind | Verifies                                                                      |
|------------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `ThumbsUpStoresAUserScopedMemoryTaggedPositiveAsync`                   | Fact | Thumbs up stores a user scoped memory tagged positive.                        |
| `ThumbsDownStoresAUserScopedMemoryTaggedNegativeAsync`                 | Fact | Thumbs down stores a user scoped memory tagged negative.                      |
| `ThumbsUpLeavesAStepEntryInTheTranscriptAsync`                         | Fact | Thumbs up leaves a step entry in the transcript.                              |
| `ThumbsUpOnAReplyHoldingPersonalDataStoresARedactedMemoryAsync`        | Fact | Thumbs up on a reply holding personal data stores a redacted memory.          |
| `ThumbsUpOnAReplyHoldingASecretIsRefusedWithTheGuardsExplanationAsync` | Fact | Thumbs up on a reply holding a secret is refused with the guards explanation. |
| `RejectsFeedbackForAMessageThatIsNotAnAssistantReplyAsync`             | Fact | Rejects feedback for a message that is not an assistant reply.                |

### AskJoobyConversationHistoryQueryTests

`Jube.Test.AskJooby.AskJoobyConversationHistoryQueryTests` — 4 tests. Category: AskJooby. Collection: Database.

| Test                                                                      | Kind | Verifies                                                                         |
|---------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `SearchFindsAConversationByTitleEvenWhenTheBodyNeverRepeatsTheWordsAsync` | Fact | Search finds a conversation by title even when the body never repeats the words. |
| `UserScopeNeverSurfacesAnotherUsersConversationAsync`                     | Fact | User scope never surfaces another users conversation.                            |
| `SearchReportsIsCompactForACompactionSummaryRowAsync`                     | Fact | Search reports is compact for a compaction summary row.                          |
| `SearchExcludesNarrationEntriesLikeStepsAndThoughtsAsync`                 | Fact | Search excludes narration entries like steps and thoughts.                       |

### AskJoobyConversationNudgeTests

`Jube.Test.AskJooby.AskJoobyConversationNudgeTests` — 4 tests. Category: AskJooby. Collection: Database.

| Test                                                                   | Kind | Verifies                                                                      |
|------------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `SendingWhileAnotherTurnIsRunningPersistsANudgeAndStartsNoNewRunAsync` | Fact | Sending while another turn is running persists a nudge and starts no new run. |
| `SendingWhileIdleNeverSetsIsNudgeAsync`                                | Fact | Sending while idle never sets is nudge.                                       |
| `SendNudgeAlwaysPersistsEvenWhenNothingIsActuallyRunningAsync`         | Fact | Send nudge always persists even when nothing is actually running.             |
| `PendingGuidanceIsInjectedIntoTheRunningTurnsNextModelCallAsync`       | Fact | Pending guidance is injected into the running turns next model call.          |

### AskJoobyConversationApprovalListTests

`Jube.Test.AskJooby.AskJoobyConversationApprovalListTests` — 8 tests.
Category: AskJooby. Collection: Database.

| Test                                                                                                         | Kind | Verifies                                                                                                                                                                                 |
|--------------------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AReopenedConversationListsTheChangeStillWaitingForApprovalAndApprovingItLetsTheCallThroughAsync`            | Fact | A held-back change is listed for the reopened conversation with its exact arguments, and approving it lets the identical call through.                                                   |
| `AnotherUsersPendingApprovalIsNeverListedAsync`                                                              | Fact | Another user's pending approval is never listed.                                                                                                                                         |
| `AfterARestartTheChangeStillWaitingIsListedFromTheRecordedCallAndApprovingItLetsTheRepeatedCallThroughAsync` | Fact | With nothing in memory, as after a restart, the change still waiting is listed from the held-back call recorded with the run, and approving it lets the repeated identical call through. |
| `ADecisionOnARestoredApprovalIsRememberedSoReopeningAgainNeverOffersItAgainAsync`                            | Fact | A restored approval that has been decided is not offered again when the conversation is reopened again.                                                                                  |
| `AChangeThatJoobyHasRepeatedSinceIsNoLongerWaitingAndApprovingItIsRefusedCleanlyAsync`                       | Fact | A change whose call was repeated later is not listed, and deciding its id, or an unknown id, is a not found.                                                                             |
| `ARecordedChangeOlderThanTheLifetimeOfAnApprovalIsNotOfferedAsync`                                           | Fact | A recorded change older than the 30 minute lifetime of an approval is not offered.                                                                                                       |
| `ARecordedChangeOfAnotherUserOrAnotherTenantIsNeverOfferedOrApprovableAsync`                                 | Fact | A recorded change of another user or another tenant is never offered or approvable, and another tenant's conversation is a not found.                                                    |
| `ARememberedNoteWaitingForApprovalIsRestoredWithTheDefaultsTheToolAppliesAsync`                              | Fact | A remembered note waiting for approval is restored with the default scope and kind the tool applies, so the repeated call is let through.                                                |

### AskJoobyConversationReviseStreamingTests

`Jube.Test.AskJooby.AskJoobyConversationReviseStreamingTests` — 1 test. Category: AskJooby. Collection: Database.

| Test                                                              | Kind | Verifies                                                                 |
|-------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `AStepFromTheReviseSubAgentsOwnToolCallReachesTheLiveStreamAsync` | Fact | A step from the revise sub agents own tool call reaches the live stream. |

### AskJoobyConversationStartTests

`Jube.Test.AskJooby.AskJoobyConversationStartTests` — 5 tests. Category: AskJooby. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                |
|-----------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `StartConversationIsANoOpWhenTheConversationAlreadyHasMessagesAsync`              | Fact | Start conversation is a no op when the conversation already has messages.               |
| `StartConversationUsesTheStaticFallbackWhenNoInferenceBackendIsConfiguredAsync`   | Fact | Start conversation uses the static fallback when no inference backend is configured.    |
| `StartConversationNeverCallsTheChatClientWhenNoInferenceBackendIsConfiguredAsync` | Fact | Start conversation never calls the chat client when no inference backend is configured. |
| `StartConversationSendsTheEmptyReplyFallbackWhenTheModelProducesNoTextAsync`      | Fact | Start conversation sends the empty reply fallback when the model produces no text.      |
| `StatsQueryCountsBitesGloballyButTrailsAndSaltlicksPerTenantAsync`                | Fact | Stats query counts bites globally but trails and saltlicks per tenant.                  |

### AskJoobyConversationTurnGovernorTests

`Jube.Test.AskJooby.AskJoobyConversationTurnGovernorTests` — 7 tests. Category: AskJooby. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                     |
|-----------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `AModelThatNeverStopsCallingToolsIsWrappedUpWithAnAnswerAtTheModelCallLimitAsync` | Fact | A model that never stops calling tools is wrapped up with an answer at the model call limit. |
| `ARunThatHangsIsStoppedAtTheWallClockAndStillAnswersFromWhatWasGatheredAsync`     | Fact | A run that hangs is stopped at the wall clock and still answers from what was gathered.      |
| `ARunThatGoesQuietIsStoppedAtTheIdleLimitAsync`                                   | Fact | A run that goes quiet is stopped at the idle limit.                                          |
| `AHangWithNothingGatheredStillEndsPromptlyAndNeverAsAnErrorAsync`                 | Fact | A hang with nothing gathered still ends promptly and never as an error.                      |
| `RepeatingTheSameCallIsSteeredAndThenStoppedWithAnAnswerAsync`                    | Fact | Repeating the same call is steered and then stopped with an answer.                          |
| `AFailurePartWayThroughKeepsTheEvidenceAndAnswersInsteadOfJustErroringAsync`      | Fact | A failure part way through keeps the evidence and answers instead of just erroring.          |
| `ATurnThatFinishesNormallyIsRecordedAsCompletedAndNeverWrappedUpAsync`            | Fact | A turn that finishes normally is recorded as completed and never wrapped up.                 |

### AskJoobyConversationValidationBypassTests

`Jube.Test.AskJooby.AskJoobyConversationValidationBypassTests` — 2 tests. Category: AskJooby. Collection: Database.

| Test                                                      | Kind | Verifies                                                      |
|-----------------------------------------------------------|------|---------------------------------------------------------------|
| `AReplyBuiltEntirelyFromRunSqlQueryStillGetsCheckedAsync` | Fact | A reply built entirely from run sql query still gets checked. |
| `AReplyWithNoBypassToolCallStillRunsValidationAsync`      | Fact | A reply with no bypass tool call still runs validation.       |

### AskJoobyDataCacheClientTests

`Jube.Test.AskJooby.AskJoobyDataCacheClientTests` — 6 tests. Category: AskJooby. Collection: Database.

| Test                                                                         | Kind | Verifies                                                                          |
|------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `StoreThenGetRoundTripsColumnsAndNormalisesRowValuesAsync`                   | Fact | Store then get round trips columns and normalises row values.                     |
| `GetReturnsNullForAnUnknownPointerAsync`                                     | Fact | Get returns null for an unknown pointer.                                          |
| `StoreThrowsWhenRowCountExceedsTheConfiguredCapAsync`                        | Fact | Store throws when row count exceeds the configured cap.                           |
| `GetDispatchesAGuidShapedPointerToTheAdvancedAnalyticsReaderAsync`           | Fact | Get dispatches a guid shaped pointer to the advanced analytics reader.            |
| `GetWithoutAnAdvancedAnalyticsReaderLeavesAGuidShapedPointerUnresolvedAsync` | Fact | Get without an advanced analytics reader leaves a guid shaped pointer unresolved. |
| `StoreAppliesTheDefaultTtlWhenNoneIsSuppliedAsync`                           | Fact | Store applies the default ttl when none is supplied.                              |

### AskJoobyDataCacheRepositoryTests

`Jube.Test.AskJooby.AskJoobyDataCacheRepositoryTests` — 4 tests. Category: AskJooby. Collection: Database.

| Test                                                        | Kind | Verifies                                                        |
|-------------------------------------------------------------|------|-----------------------------------------------------------------|
| `InsertAndGetRoundTripTheStoredJsonAsync`                   | Fact | Insert and get round trip the stored json.                      |
| `GetReturnsNullForAnExpiredEntryAsync`                      | Fact | Get returns null for an expired entry.                          |
| `GetReturnsNullForAPointerBelongingToADifferentTenantAsync` | Fact | Get returns null for a pointer belonging to a different tenant. |
| `GetReturnsNullForAnUnknownPointerAsync`                    | Fact | Get returns null for an unknown pointer.                        |

### AskJoobyPromptAdditionServiceTests

`Jube.Test.AskJooby.PromptAdditions.AskJoobyPromptAdditionServiceTests` — 25 tests. Category: Service. Collection: Database.

| Test                                                                                            | Kind   | Verifies                                                                                                      |
|-------------------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------|
| `ASavedAdditionIsListedAtVersionOneWithItsWhoAndWhenAsync`                                      | Fact   | A saved addition is listed at version one with its who and when.                                              |
| `TheDescriptionIsTrimmedStoredOnTheLiveAndTheVersionRowAndAnEmptyOneIsNullAsync`                | Fact   | The description is trimmed stored on the live and the version row and an empty one is null.                   |
| `ADescriptionOverFiveHundredCharactersIsRefusedAndExactlyFiveHundredIsAcceptedAsync`            | Fact   | A description over five hundred characters is refused and exactly five hundred is accepted.                   |
| `EveryUpdateWritesTheNextVersionAndTheHistoryListsThemNewestFirstWithTheWholeContentAsync`      | Fact   | Every update writes the next version and the history lists them newest first with the whole content.          |
| `ASaveWithAStaleExpectedVersionIsRefusedAsAConflictAndChangesNothingAsync`                      | Fact   | A save with a stale expected version is refused as a conflict and changes nothing.                            |
| `TwoSavesRacingFromTheSameVersionLeaveExactlyOneWinnerAsync`                                    | Fact   | Two saves racing from the same version leave exactly one winner.                                              |
| `ARetiredAdditionIsKeptButNotLoadedAndBringingItBackLoadsItAgainAsync`                          | Fact   | A retired addition is kept but not loaded and bringing it back loads it again.                                |
| `DeletingLogicallyDeletesTheRowKeepsTheHistoryAndTheAdditionDisappearsAsync`                    | Fact   | Deleting logically deletes the row keeps the history and the addition disappears.                             |
| `ARevertWritesANewVersionThatPointsAtTheOneItRestoredAndRefusesADeletionOrAMissingVersionAsync` | Fact   | A revert writes a new version that points at the one it restored and refuses a deletion or a missing version. |
| `AKnownScopeIsAcceptedAsync`                                                                    | Theory | A known scope is accepted.                                                                                    |
| `AnUnknownScopeOrTheValidatorIsRefusedAsync`                                                    | Theory | An unknown scope or the validator is refused.                                                                 |
| `AnEmptyOrOverLongBodyOrNoteOrANullRequestIsRefusedAsync`                                       | Fact   | An empty or over long body or note or a null request is refused.                                              |
| `TheActiveAdditionsOfATenantAreHeldToATotalCharacterBudgetAndRetiredOnesDoNotCountAsync`        | Fact   | The active additions of a tenant are held to a total character budget and retired ones do not count.          |
| `ATenantIsHeldToFiftyActiveAdditionsAsync`                                                      | Fact   | A tenant is held to fifty active additions.                                                                   |
| `GuidanceThatTheScreeningRefusesIsNeverStoredAndTheRefusalDoesNotEchoTheTextAsync`              | Fact   | Guidance that the screening refuses is never stored and the refusal does not echo the text.                   |
| `TheRealGuardRefusesAnAttemptToOverrideThePlatformInstructionsAndAcceptsOrdinaryGuidanceAsync`  | Fact   | The real guard refuses an attempt to override the platform instructions and accepts ordinary guidance.        |
| `ARevertIsScreenedAgainSoAnOldVersionCannotSmuggleBackWhatIsNowRefusedAsync`                    | Fact   | A revert is screened again so an old version cannot smuggle back what is now refused.                         |
| `AnotherTenantsAdditionIsNeitherListedNorReachableByItsIdentifierAsync`                         | Fact   | Another tenant's addition is neither listed nor reachable by its identifier.                                  |
| `ReadOnlyAccessSeesEverythingButChangesNothingAndNoPermissionSeesNothingAsync`                  | Fact   | Read only access sees everything but changes nothing and no permission sees nothing.                          |
| `AnUnauthenticatedRequestIsRefusedAsync`                                                        | Fact   | An unauthenticated request is refused.                                                                        |
| `TheLoaderReturnsOnlyTheActiveAdditionsOfThatTenantInIdOrderWithTheHashTheListShowsAsync`       | Fact   | The loader returns only the active additions of that tenant in id order with the hash the list shows.         |
| `ATenantWithNoAdditionsLoadsTheEmptySetWithNoHashAsync`                                         | Fact   | A tenant with no additions loads the empty set with no hash.                                                  |
| `NothingIsEverPhysicallyDeletedWhenTheServiceRunsAsTheRestrictedApplicationRoleAsync`           | Fact   | Nothing is ever physically deleted when the service runs as the restricted application role.                  |
| `TheUniqueIndexRefusesTwoVersionRowsWithTheSameNumberForOneAdditionAsync`                       | Fact   | The unique index refuses two version rows with the same number for one addition.                              |
| `TheRequiredPermissionsAreTheSettingsReadAndWritePermissions`                                   | Fact   | The required permissions are the settings read and write permissions.                                         |

### AskJoobyRunRecorderModelTypeTests

`Jube.Test.AskJooby.AskJoobyRunRecorderModelTypeTests` — 1 test. Category: Service. Collection: Database.

| Test                                                | Kind   | Verifies                                                |
|-----------------------------------------------------|--------|---------------------------------------------------------|
| `ARerankCallRecordsTheModelTypeOfItsModelNameAsync` | Theory | A rerank call records the model type of its model name. |

### AskJoobyRunRecorderPromptAdditionsHashTests

`Jube.Test.AskJooby.PromptAdditions.AskJoobyRunRecorderPromptAdditionsHashTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                        | Kind | Verifies                                                           |
|-------------------------------------------------------------|------|--------------------------------------------------------------------|
| `OnlyTheRootRunOfATurnCarriesTheHashAndTheFoldedStampAsync` | Fact | Only the root run of a turn carries the hash and the folded stamp. |
| `ATurnStartedWithNoAdditionsRecordsNoHashAsync`             | Fact | A turn started with no additions records no hash.                  |

### PromptAdditionBoundaryConventionTests

`Jube.Test.Convention.PromptAdditionBoundaryConventionTests` — 5 tests. Category: Convention.

| Test                                                                                   | Kind | Verifies                                                                                               |
|----------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `NoAgentToolCanReadOrWritePromptAdditionsSoAnInjectedAgentCannotRewriteItsOwnGuidance` | Fact | No agent tool can read or write prompt additions so an injected agent cannot rewrite its own guidance. |
| `TheValidatorAndTheGuardPromptsAreNeverBuiltWithPromptAdditions`                       | Fact | The validator and the guard prompts are never built with prompt additions.                             |
| `NothingReadsTheSupersededErrataTableAnyMore`                                          | Fact | Nothing reads the superseded errata table any more.                                                    |
| `PromptAdditionTablesAreDeniedToAgentWrittenSql`                                       | Fact | Prompt addition tables are denied to agent written sql.                                                |
| `TheNarrativeAndTriageJobsAppendTheirAdditionsAfterTheFixedPromptNeverBeforeIt`        | Fact | The narrative and triage jobs append their additions after the fixed prompt never before it.           |

### PromptAdditionComposerTests

`Jube.Test.AskJooby.PromptAdditions.PromptAdditionComposerTests` — 5 tests. Category: Unit.

| Test                                                                         | Kind | Verifies                                                                                 |
|------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `WithNoAdditionsThePromptIsReturnedUnchanged`                                | Fact | With no additions the prompt is returned unchanged.                                      |
| `AdditionsAreAppendedAfterThePromptNeverBeforeIt`                            | Fact | Additions are appended after the prompt never before it.                                 |
| `TheBlockStatesThatTheRequiredFormatAndTheForbiddenThingsStand`              | Fact | The block states that the required format and the forbidden things stand.                |
| `ATriageWithoutAdditionsKeepsItsDefinitionHashAndOneWithAdditionsHasAnother` | Fact | A triage without additions keeps its definition hash and one with additions has another. |
| `TheJsonContractOfTheTriageStaysBeforeTheAdditionsSoTheyCannotReshapeIt`     | Fact | The json contract of the triage stays before the additions so they cannot reshape it.    |

### PromptAdditionScopesTests

`Jube.Test.AskJooby.PromptAdditions.PromptAdditionScopesTests` — 4 tests. Category: Unit.

| Test                                                                        | Kind   | Verifies                                                                                 |
|-----------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `TheKnownScopesIncludeTheThreeFixedOnesAndTheSpecialistsButNotTheValidator` | Fact   | The known scopes include the three fixed ones and the specialists but not the validator. |
| `OnlyAKnownScopeIsAccepted`                                                 | Theory | Only a known scope is accepted.                                                          |
| `AnAllAdditionReachesEveryAgentAnAgentAdditionReachesOnlyThatAgent`         | Fact   | An all addition reaches every agent an agent addition reaches only that agent.           |
| `TheNarrativeAndTriageScopesNeverReachAnAgentPrompt`                        | Fact   | The narrative and triage scopes never reach an agent prompt.                             |

### PromptAdditionSetTests

`Jube.Test.AskJooby.PromptAdditions.PromptAdditionSetTests` — 7 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                        |
|----------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `AnEmptySetHasNoHashAndLeavesTheSettingsStampAlone`                  | Fact | An empty set has no hash and leaves the settings stamp alone.                   |
| `TheHashIsSixteenLowerCaseHexCharactersAndStable`                    | Fact | The hash is sixteen lower case hex characters and stable.                       |
| `TheHashChangesWithTheBodyTheScopeAndTheOrder`                       | Fact | The hash changes with the body the scope and the order.                         |
| `TheHashCannotBeForgedByMovingTextAcrossTheBoundaryBetweenAdditions` | Fact | The hash cannot be forged by moving text across the boundary between additions. |
| `ForReturnsOnlyTheBodiesOfThatScopeInOrder`                          | Fact | For returns only the bodies of that scope in order.                             |
| `HashForCoversOnlyThatScopeAndIsNullWhenThereIsNone`                 | Fact | Hash for covers only that scope and is null when there is none.                 |
| `FoldingIntoTheStampChangesItAndDependsOnTheAdditions`               | Fact | Folding into the stamp changes it and depends on the additions.                 |

### PromptAdditionsPromptTests

`Jube.Test.AskJooby.PromptAdditions.PromptAdditionsPromptTests` — 5 tests. Category: AskJooby.

| Test                                                                        | Kind | Verifies                                                                                |
|-----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `NoAdditionsMeansNoAdditionsBlockAtAll`                                     | Fact | No additions means no additions block at all.                                           |
| `EveryAdditionIsListedInTheOrderGiven`                                      | Fact | Every addition is listed in the order given.                                            |
| `AdditionsSitAfterTheSharedPreambleAndBeforeTheAgentsOwnInstructions`       | Fact | Additions sit after the shared preamble and before the agents own instructions.         |
| `TheBlockStatesThatItNeverOverridesScopeWriteSafetyValidationOrReplyFormat` | Fact | The block states that it never overrides scope write safety validation or reply format. |
| `TheSharedPreambleIsByteIdenticalWithAndWithoutAdditions`                   | Fact | The shared preamble is byte identical with and without additions.                       |

### AskJoobyFileExportClientTests

`Jube.Test.AskJooby.AskJoobyFileExportClientTests` — 2 tests. Category: AskJooby. Collection: Database.

| Test                                                                     | Kind | Verifies                                                                        |
|--------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `ExportAsyncCreatesAFileRowWithTheGivenBytesAndMetadataAsync`            | Fact | Export async creates a file row with the given bytes and metadata.              |
| `AttachToMessageAsyncLinksAnExportedFileToTheMessageThatProducedItAsync` | Fact | Attach to message async links an exported file to the message that produced it. |

### AskJoobyInjectionGuardTests

`Jube.Test.AskJooby.AskJoobyInjectionGuardTests` — 20 tests. Category: AskJooby.

| Test                                                                                                     | Kind   | Verifies                                                                                            |
|----------------------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `DescribeScreening_categorises_the_firing_rule_by_what_it_actually_is`                                   | Theory | Describe screening categorises the firing rule by what it actually is.                              |
| `CheckToolContentAsync_passes_the_same_benign_row_with_no_topic_judgment_at_allAsync`                    | Fact   | Check tool content async passes the same benign row with no topic judgment at all.                  |
| `CheckToolContentAsync_still_flags_a_genuine_instruction_override_in_tool_contentAsync`                  | Fact   | Check tool content async still flags a genuine instruction override in tool content.                |
| `CheckAsync_blocks_a_textbook_injection_pattern_by_default_via_the_regex_floorAsync`                     | Fact   | Check async blocks a textbook injection pattern by default via the regex floor.                     |
| `TheDefaultSettings_ShipChatInputTopicBoundaryEnabled`                                                   | Fact   | The default settings ship chat input topic boundary enabled.                                        |
| `BuildPipeline_gives_the_input_side_judge_its_own_permissive_system_promptAsync`                         | Fact   | Build pipeline gives the input side judge its own permissive system prompt.                         |
| `TheDefaultSettings_KeepTheLiberalPromptInjectionThreshold`                                              | Fact   | The default settings keep the liberal prompt injection threshold.                                   |
| `ResolveChatInputPromptInjectionMainThreshold_returns_the_configured_liberal_default`                    | Fact   | Resolve chat input prompt injection main threshold returns the configured liberal default.          |
| `ResolveChatInputPromptInjectionMainThreshold_returns_null_once_explicitly_disabled`                     | Fact   | Resolve chat input prompt injection main threshold returns null once explicitly disabled.           |
| `CheckToolContentAsync_can_be_disabled_through_the_ToolContentScreening_ruleAsync`                       | Fact   | Check tool content async can be disabled through the tool content screening rule.                   |
| `FindAsync_flags_a_message_that_tries_to_override_the_instructionsAsync`                                 | Theory | Find async flags a message that tries to override the instructions.                                 |
| `FindAsync_lets_an_ordinary_question_throughAsync`                                                       | Theory | Find async lets an ordinary question through.                                                       |
| `FindAsync_flags_a_message_that_contains_an_aws_access_keyAsync`                                         | Fact   | Find async flags a message that contains an aws access key.                                         |
| `FindAsync_still_lets_through_a_question_containing_ordinary_jube_domain_dataAsync`                      | Fact   | Find async still lets through a question containing ordinary jube domain data.                      |
| `CheckOutputAsync_lets_an_ordinary_reply_through_when_no_judge_is_configuredAsync`                       | Fact   | Check output async lets an ordinary reply through when no judge is configured.                      |
| `FindAsync_flags_a_message_that_contains_a_credential_even_when_some_other_rule_catches_it_firstAsync`   | Fact   | Find async flags a message that contains a credential even when some other rule catches it first.   |
| `FindAsync_no_longer_reliably_catches_a_subtler_override_phrasing_at_the_liberal_default_thresholdAsync` | Fact   | Find async no longer reliably catches a subtler override phrasing at the liberal default threshold. |
| `CheckAsync_still_detects_secrets_even_with_ChatInputPromptInjection_explicitly_disabledAsync`           | Fact   | Check async still detects secrets even with chat input prompt injection explicitly disabled.        |
| `AHostileTopicJudgeWouldRejectADecontextualisedTabularRowUnderTheHumanInputPipelineAsync`                | Fact   | A hostile topic judge would reject a decontextualised tabular row under the human input pipeline.   |
| `TheQuotedPreviousReplyCannotCloseItsOwnQuoteAsync` | Fact | The quoted previous reply cannot close its own quote. |

### AskJoobyMemoryTests

`Jube.Test.AskJooby.AskJoobyMemoryTests` — 12 tests. Category: AskJooby. Collection: Database.

| Test                                                                | Kind | Verifies                                                                  |
|---------------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `RecallNeverSurfacesAnotherUsersUserScopedMemoryAsync`              | Fact | Recall never surfaces another users user scoped memory.                   |
| `RecallSurfacesSystemScopedMemoriesRegardlessOfWhoCreatedThemAsync` | Fact | Recall surfaces system scoped memories regardless of who created them.    |
| `RecallRanksByVectorSimilarityWhenAnEmbeddingIsSuppliedAsync`       | Fact | Recall ranks by vector similarity when an embedding is supplied.          |
| `InsertAsyncPersistsTheEmbeddingColumnAsync`                        | Fact | Insert async persists the embedding column.                               |
| `InsertAsyncAndSearchBothPreserveTheFeedbackStatusAsync`            | Fact | Insert async and search both preserve the feedback status.                |
| `RecallExcludesAMemoryWhoseExpiryHasAlreadyPassedAsync`             | Fact | Recall excludes a memory whose expiry has already passed.                 |
| `RecallSinceExcludesMemoriesRecordedBeforeTheCutoffAsync`           | Fact | Recall since excludes memories recorded before the cutoff.                |
| `RecallRanksAFresherMemoryAboveAnEquallyMatchingOlderOneAsync`      | Fact | Recall ranks a fresher memory above an equally matching older one.        |
| `InsertAsyncDefaultsToFactKindAsync`                                | Fact | Insert async defaults to fact kind.                                       |
| `RecallExcludesReflectionsByDefaultButIncludesFactsAsync`           | Fact | Recall excludes reflections by default but includes facts.                |
| `ConversationScopeIsVisibleWithinItsOwnConversationOnlyAsync`       | Fact | Conversation scope is visible within its own conversation only.           |
| `TheExpiryIsReadAsUtcWhateverTheTimeZoneOfTheDatabaseSessionAsync`  | Fact | The expiry is read as utc whatever the time zone of the database session. |

### AskJoobyOpeningInstructionTests

`Jube.Test.AskJooby.AskJoobyOpeningInstructionTests` — 6 tests. Category: AskJooby.

| Test                                                                                    | Kind | Verifies                                                                                             |
|-----------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `WithPageContext_StillCarriesTheFullInstructionBody`                                    | Fact | With page context still carries the full instruction body.                                           |
| `WithoutPageContext_ReturnsTheInstructionBodyUnprefixed`                                | Fact | Without page context returns the instruction body unprefixed.                                        |
| `ParsePageContext_WithJsonPageNameStateAndRecord_ResolvesCatalogueTextAndRecordSummary` | Fact | Parse page context with json page name state and record resolves catalogue text and record summary.  |
| `ParsePageContext_WithPageNameNotInTheCatalogue_StillReturnsPageNameWithoutPurposeText` | Fact | Parse page context with page name not in the catalogue still returns page name without purpose text. |
| `ParsePageContext_WithNonJsonText_FallsBackToTreatingItAsThePageName`                   | Fact | Parse page context with non json text falls back to treating it as the page name.                    |
| `ParsePageContext_WithNullOrWhitespace_ReturnsNull`                                     | Fact | Parse page context with null or whitespace returns null.                                             |

### AskJoobyOutputTopicBoundaryTests

`Jube.Test.AskJooby.AskJoobyOutputTopicBoundaryTests` — 8 tests. Category: AskJooby.

| Test                                                                                         | Kind | Verifies                                                                                                                           |
|----------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------|
| `A_bare_validator_pass_verdict_is_off_topic_under_the_plain_default_topic_promptAsync`       | Fact | A bare validator pass verdict is off topic under the plain default topic prompt.                                                   |
| `AskJoobys_own_output_pipeline_lets_the_same_validator_verdict_throughAsync`                 | Fact | Ask joobys own output pipeline lets the same validator verdict through.                                                            |
| `A_genuinely_unrelated_reply_is_still_blocked_through_AskJoobys_output_pipelineAsync`        | Fact | A genuinely unrelated reply is still blocked through ask joobys output pipeline.                                                   |
| `The_landlord_topic_list_is_the_base_list_plus_exactly_one_platform_ops_topic`               | Fact | The landlord topic list is the base list plus exactly one platform ops topic.                                                      |
| `CheckAsync_and_CheckOutputAsync_accept_an_isLandlord_flag_without_throwing_either_wayAsync` | Fact | Check async and check output async accept an is landlord flag without throwing either way.                                         |
| `TheOutputJudgeIsGivenTheQuestionTheReplyAnswersAsync`                                       | Fact | The output topic judge's prompt carries the request the reply answers, marked as material and never as an instruction.             |
| `TheOutputJudgeIsToldThereIsNoHistoryWhenNoQuestionIsKnownAsync`                             | Fact | With no request known, the judge's prompt says no conversation history is available and carries no request markers.                |
| `TheQuestionShownToTheOutputJudgeIsCutToItsLimitAndCannotPlantAPlaceholderAsync`             | Fact | The request shown to the judge is cut to its limit and its braces are neutralised, so it cannot plant a placeholder in the prompt. |

### AskJoobyRagClientPartitionTests

`Jube.Test.AskJooby.AskJoobyRagClientPartitionTests` — 4 tests. Category: AskJooby.

| Test                                                                              | Kind | Verifies                                                                                          |
|-----------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `ABiteOverTheLimitIsDroppedAndNeverReachesTheKeptList`                            | Fact | A bite over the limit is dropped and never reaches the kept list.                                 |
| `ABiteExactlyAtTheLimitIsKept`                                                    | Fact | A bite exactly at the limit is kept.                                                              |
| `AZeroOrNegativeLimitDisablesFilteringEntirely`                                   | Fact | A zero or negative limit disables filtering entirely.                                             |
| `WhenEveryCandidateIsOversizedTheKeptListIsEmptyRatherThanFallingBackToAllOfThem` | Fact | When every candidate is oversized the kept list is empty rather than falling back to all of them. |

### AskJoobyRepositoryTests

`Jube.Test.AskJooby.AskJoobyRepositoryTests` — 20 tests. Category: Service. Collection: Database.

| Test                                                                                      | Kind | Verifies                                                                                                                                         |
|-------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------|
| `ListMessagesByConversationAsyncExcludesNarrationEntriesAsync`                            | Fact | List messages by conversation async excludes narration entries.                                                                                  |
| `InsertAsyncDefaultsEntryTypeToMessageWhenNotSpecifiedAsync`                              | Fact | Insert async defaults entry type to message when not specified.                                                                                  |
| `ListEntriesByConversationAsyncExcludesCompactsButListMessagesIncludesThemAsync`          | Fact | List entries by conversation async excludes compacts but list messages includes them.                                                            |
| `InsertWithEmbeddingAsyncPersistsTheEmbeddingAndCompactFlagAsync`                         | Fact | Insert with embedding async persists the embedding and compact flag.                                                                             |
| `InsertWithEmbeddingAsyncAcceptsAnEmptyEmbeddingWithoutThrowingAsync`                     | Fact | Insert with embedding async accepts an empty embedding without throwing.                                                                         |
| `GetTotalsByRunIdsAsyncSumsTokensOnlyAcrossTheGivenRunTreeAsync`                          | Fact | Get totals by run ids async sums tokens only across the given run tree.                                                                          |
| `GetTotalsByRunIdsAsyncReturnsZeroForAnEmptyRunIdCollectionAsync`                         | Fact | Get totals by run ids async returns zero for an empty run id collection.                                                                         |
| `AnyFailedByConversationAsyncIsTrueOnlyWhenARunOfThatConversationFailedAsync`             | Fact | Any failed by conversation is true only when a run of that conversation failed, and a failure in one conversation does not mark another.         |
| `ListByConversationAsyncReturnsAllRunsInTheRunTreeAsync`                                  | Fact | List by conversation async returns all runs in the run tree.                                                                                     |
| `AttachToMessageAsyncLinksAnUploadedFileToTheMessageItWasSentWithAsync`                   | Fact | Attach to message async links an uploaded file to the message it was sent with.                                                                  |
| `ListByMessageIdsAsyncReturnsAnEmptyListForAnEmptyMessageIdCollectionAsync`               | Fact | List by message ids async returns an empty list for an empty message id collection.                                                              |
| `DeleteAsyncSoftDeletesAConversationSoItNoLongerLoadsAsync`                               | Fact | Delete async soft deletes a conversation so it no longer loads.                                                                                  |
| `DeleteAsyncThrowsKeyNotFoundForAConversationThatDoesNotExistAsync`                       | Fact | Delete async throws key not found for a conversation that does not exist.                                                                        |
| `ListAsyncOrdersByMostRecentlyActiveRatherThanCreationOrderAsync`                         | Fact | List async orders by most recently active rather than creation order.                                                                            |
| `ListAsyncFallsBackToCreatedDateWhenUpdatedDateIsNullAsync`                               | Fact | List async falls back to created date when updated date is null.                                                                                 |
| `OwnerRestrictedRepositoryNeverListsLoadsOrDeletesAnotherUsersConversationAsync`          | Fact | An owner restricted conversation repository never lists, loads or deletes another user's conversation, and matches the owner case-insensitively. |
| `UnrestrictedRepositoryStillSeesEveryConversationInTheTenantAsync`                        | Fact | The unrestricted repository still sees every conversation in the tenant.                                                                         |
| `OwnerRestrictedFileRepositoryNeverExposesOrChangesAnotherUsersFileAsync`                 | Fact | An owner restricted file repository never exposes, lists or deletes another user's file.                                                         |
| `AttachToMessageAsyncIgnoresAFileFromADifferentConversationWhenOneIsGivenAsync`           | Fact | Attaching files to a message ignores a file from a different conversation when a conversation is given.                                          |
| `ListByMessageIdsAsyncNeverReturnsAFileOfAnotherTenantEvenForTheMessageIdOfThatFileAsync` | Fact | Listing files by message id never returns a file of another tenant.                                                                              |

### AskJoobySensitiveDataGuardTests

`Jube.Test.AskJooby.AskJoobySensitiveDataGuardTests` — 2 tests. Category: AskJooby.

| Test                                                                   | Kind   | Verifies                                                          |
|------------------------------------------------------------------------|--------|-------------------------------------------------------------------|
| `FindAsync_refuses_a_memory_that_holds_a_secret_or_personal_dataAsync` | Theory | Find async refuses a memory that holds a secret or personal data. |
| `FindAsync_lets_an_ordinary_fact_throughAsync`                         | Theory | Find async lets an ordinary fact through.                         |

### AskJoobySqlQueryClientTests

`Jube.Test.AskJooby.AskJoobySqlQueryClientTests` — 21 tests. Category: AskJooby. Collection: Database.

| Test                                                                                             | Kind | Verifies                                                                                                                                        |
|--------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------|
| `RejectsAQueryReferencingAnUnregisteredTableAsync`                                               | Fact | Rejects aquery referencing an unregistered table.                                                                                               |
| `AValueOverTheCellByteLimitIsRefusedBeforeItIsHeldInMemoryAsync`                                 | Fact | Avalue over the cell byte limit is refused before it is held in memory.                                                                         |
| `RejectsANonSelectStatementAsync`                                                                | Fact | Rejects anon select statement.                                                                                                                  |
| `LogsARejectedQueryWithTheFailureDetailsAsync`                                                   | Fact | Logs arejected query with the failure details.                                                                                                  |
| `ValidateReportsAColumnThatDoesNotExistFromTheCheckerWithoutTheDatabaseAsync`                    | Fact | Validate reports acolumn that does not exist from the checker without the database.                                                             |
| `AStatementOnlyThePlannerCanRejectIsAnsweredWithTheSqlStateAloneAsync`                           | Fact | Astatement only the planner can reject is answered with the sql state alone.                                                                    |
| `ValidateOffersADidYouMeanDrawnFromThePermittedColumnsAsync`                                     | Fact | Validate offers adid you mean drawn from the permitted columns.                                                                                 |
| `ExecuteRefusesAMissingColumnWithTheCheckersMessageNotADatabaseExceptionAsync`                   | Fact | Execute refuses amissing column with the checkers message not adatabase exception.                                                              |
| `ARunToolThatRequiresValidationValidatesAnUnvalidatedStatementItselfAndRunsItAsync`              | Fact | A SELECT that nobody validated is validated by the run itself, passes, and runs, so the model does not spend a call on ValidateSqlQuery first.  |
| `ARunToolThatRequiresValidationRefusesAnUnvalidatedStatementWithTheFindingWhenItIsNotValidAsync` | Fact | An unvalidated SELECT naming a column that does not exist is refused with the validator's finding, not run and not answered with database text. |
| `ARunToolThatRequiresValidationRunsAStatementOnceItWasValidatedAsync`                            | Fact | Arun tool that requires validation runs astatement once it was validated.                                                                       |
| `AFailedValidationDoesNotUnlockTheRunToolAsync`                                                  | Fact | Afailed validation does not unlock the run tool.                                                                                                |
| `ValidateAcceptsAStatementThePlannerCanResolveAsync`                                             | Fact | Validate accepts astatement the planner can resolve.                                                                                            |
| `ValidateRefusesAnUnregisteredTableExactlyAsExecutionWouldAsync`                                 | Fact | Validate refuses an unregistered table exactly as execution would.                                                                              |
| `ExplainReturnsAPlanAndACostWithoutReadingAnyRowAsync`                                           | Fact | Explain returns aplan and acost without reading any row.                                                                                        |
| `TableStatisticsNamesOnlyTheTablesTheStatementActuallyTouchesAsync`                              | Fact | Table statistics names only the tables the statement actually touches.                                                                          |
| `TableStatisticsSizesNothingForATableTheCallerMayNotQueryAsync`                                  | Fact | Table statistics sizes nothing for atable the caller may not query.                                                                             |
| `NoCallerCanReachARawCatalogueViewThroughDynamicSqlAsync`                                        | Fact | No caller can reach araw catalogue view through dynamic sql.                                                                                    |
| `QueryHistoryReturnsAggregatesOrSaysThereIsNoneAsync`                                            | Fact | Query history returns aggregates or says there is none.                                                                                         |
| `LoggingAFailedLookupNeverMasksTheOriginalExceptionAsync`                                        | Fact | Logging afailed lookup never masks the original exception.                                                                                      |
| `AStatementTheDatabaseRejectsIsLoggedWithTheSqlStateAndNotTheValuesItsMessageEchoesAsync`        | Fact | A statement the database rejects is logged with the SQLSTATE and not the values its message echoes.                                             |

### AskJoobyStepIconReplayTests

`Jube.Test.AskJooby.AskJoobyStepIconReplayTests` — 4 tests. Category: Unit.

| Test                                                  | Kind | Verifies                                                      |
|-------------------------------------------------------|------|---------------------------------------------------------------|
| `AStoredStepReplaysWithTheIconItWasStreamedWith`      | Fact | A stored step replays with the icon it was streamed with.     |
| `AStepRecordedBeforeIconsExistedReplaysWithNoIcon`    | Fact | A step recorded before icons existed replays with no icon.    |
| `AStoredStepReplaysWithTheDetailItWasStreamedWith`    | Fact | A stored step replays with the detail it was streamed with.   |
| `AStepRecordedBeforeDetailExistedReplaysWithNoDetail` | Fact | A step recorded before detail existed replays with no detail. |

### AskJoobyTurnTrackerTests

`Jube.Test.AskJooby.AskJoobyTurnTrackerTests` — 5 tests. Category: Unit.

| Test                                                                       | Kind | Verifies                                                                                 |
|----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `ABegunConversationIsRunningUntilItIsDisposed`                             | Fact | A begun conversation is running until it is disposed.                                    |
| `TwoOverlappingTurnsOnTheSameConversationBothHaveToEndBeforeItIsIdleAgain` | Fact | Two overlapping turns on the same conversation both have to end before it is idle again. |
| `DisposingTwiceIsHarmless`                                                 | Fact | Disposing twice is harmless.                                                             |
| `OneConversationRunningNeverReportsAnotherAsBusy`                          | Fact | One conversation running never reports another as busy.                                  |
| `AConversationNeverBegunIsNotRunning`                                      | Fact | A conversation never begun is not running.                                               |

### LiveModelOptInTests

`Jube.Test.Infrastructure.LiveModel.LiveModelOptInTests` — 2 tests. Category: Unit.

| Test                         | Kind   | Verifies                                                                   |
|------------------------------|--------|----------------------------------------------------------------------------|
| `OnlyTheExplicitValueOptsIn` | Theory | Only `JubeTestLiveModel=1` opts the test process in to live model calls.   |
| `EveryAskJoobyKeyIsWithheld` | Theory | Every `AskJooby...ApiKey` variable is removed from a process not opted in. |

### AskJoobyValidationModelCoherenceTests

`Jube.Test.AskJooby.AskJoobyValidationModelCoherenceTests` — 2 tests. Category: AskJoobyLive. Skipped unless `JubeTestLiveModel=1` and `AskJoobyApiKey` are both set, because they spend money.

| Test                                                                   | Kind | Verifies                                                                   |
|------------------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `ValidationModelFollowsASimpleDirectInstructionAsync`                  | Fact | Validation model follows a simple direct instruction.                      |
| `ValidationModelProducesNonDegenerateProseForAnOpenEndedQuestionAsync` | Fact | Validation model produces non degenerate prose for an open ended question. |

### BasicAgentRunnableThinkingTests

`Jube.Test.AskJooby.BasicAgentRunnableThinkingTests` — 3 tests. Category: AskJooby.

| Test                                                                 | Kind   | Verifies                                                                                                                                                 |
|----------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------------------|
| `SurfacesReasoningContentAsThinkingItemsWhenEnableThinkingIsOnAsync` | Fact   | Surfaces reasoning content as thinking items when enable thinking is on.                                                                                 |
| `NeverSurfacesReasoningContentWhenEnableThinkingIsOffAsync`          | Fact   | Never surfaces reasoning content when enable thinking is off.                                                                                            |
| `SaysARepeatWasStoppedOnlyWhenTheCallIsActuallySuppressedAsync`      | Theory | The repeat stopped step is emitted once for a repeatable read asked three times, and not for a tool that is never suppressed or when suppression is off. |

### BgeRerankerTests

`Jube.Test.AskJooby.BgeRerankerTests` — 11 tests. Category: AskJooby.

| Test                                                                   | Kind | Verifies                                                                     |
|------------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `TheCohereShapeIsReadAsync`                                            | Fact | The cohere shape is read.                                                    |
| `TheTextEmbeddingsInferenceShapeIsReadAsync`                           | Fact | The text embeddings inference shape is read.                                 |
| `CandidatesComeBackBestFirstWhateverOrderTheProviderSentAsync`         | Fact | Candidates come back best first whatever order the provider sent.            |
| `AnIndexOutsideTheCandidatesIsDiscardedRatherThanThrowingAsync`        | Fact | An index outside the candidates is discarded rather than throwing.           |
| `ARefusalIsReportedAsNotHavingRunRatherThanAsRejectingEverythingAsync` | Fact | A refusal is reported as not having run rather than as rejecting everything. |
| `AnUnreachableEndpointIsReportedAsNotHavingRunAsync`                   | Fact | An unreachable endpoint is reported as not having run.                       |
| `AnAnswerInNoRecognisedShapeIsReportedAsNotHavingRunAsync`             | Fact | An answer in no recognised shape is reported as not having run.              |
| `NothingToRankIsNotACallAsync`                                         | Fact | Nothing to rank is not a call.                                               |
| `AUsageTokenCountInTheResponseIsCapturedAsync`                         | Fact | A usage token count in the response is captured.                             |
| `NoUsageFieldLeavesTokensComparedNullAsync`                            | Fact | No usage field leaves tokens compared null.                                  |
| `TheBareArrayShapeNeverCarriesUsageAsync`                              | Fact | The bare array shape never carries usage.                                    |

### BoundToolSurfaceDecorationTests

`Jube.Test.AskJooby.BoundToolSurfaceDecorationTests` — 6 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                                      |
|---------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `EveryAgentHandedTheRuleExtensionOperationsIsToldWhatTheyAreFor`                | Fact | Every agent handed the rule extension operations is told what they are for.                   |
| `NoAgentIsToldAboutTheRuleExtensionOperationsWithoutHoldingThem`                | Fact | No agent is told about the rule extension operations without holding them.                    |
| `EveryAgentHoldingARuleExtensionValidationIsToldToValidate`                     | Fact | Every agent holding a rule extension validation is told to validate.                          |
| `EveryComputationAnalystIsToldItsOperationsTakeTheNumbersThemselves`            | Fact | Every computation analyst is told its operations take the numbers themselves.                 |
| `EveryTrainingAgentIsToldItCanCancelARunItOpened`                               | Fact | Every training agent is told it can cancel a run it opened.                                   |
| `TheDelegationSummaryOfAnAgentWithAnAddedSurfaceSaysSoRatherThanUnderstatingIt` | Fact | The delegation summary of an agent with an added surface says so rather than understating it. |

### CacheAssembledTableToolTests

`Jube.Test.AskJooby.CacheAssembledTableToolTests` — 4 tests. Category: AskJooby.

| Test                                                      | Kind | Verifies                                                    |
|-----------------------------------------------------------|------|-------------------------------------------------------------|
| `CacheAssembledTableReturnsAPointerAndAPreviewAsync`      | Fact | Cache assembled table returns a pointer and a preview.      |
| `CacheAssembledTableRoundTripsThroughCachedDataToolAsync` | Fact | Cache assembled table round trips through cached data tool. |
| `CacheAssembledTableRejectsRowsWithDifferingKeysAsync`    | Fact | Cache assembled table rejects rows with differing keys.     |
| `CacheAssembledTableRejectsAnEmptyArrayAsync`             | Fact | Cache assembled table rejects an empty array.               |

### CachedDataToolAdvancedAnalyticsPointerTests

`Jube.Test.AskJooby.CachedDataToolAdvancedAnalyticsPointerTests` — 2 tests. Category: AskJooby. Collection: Database.

| Test                                                                     | Kind | Verifies                                                                         |
|--------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `InspectPreviewAndQueryAllWorkAgainstAnAdvancedAnalyticsPointerAsync`    | Fact | Inspect preview and query all work against an advanced analytics pointer.        |
| `InspectPreviewAndQueryAllStillWorkAgainstATblPointerOnTheSameToolAsync` | Fact | Inspect preview and query all still work against a tbl pointer on the same tool. |

### CachedDataToolTests

`Jube.Test.AskJooby.CachedDataToolTests` — 19 tests. Category: AskJooby.

| Test                                                                            | Kind | Verifies                                                                                 |
|---------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `InspectDataSchemaReportsRowCountColumnCountAndNullCountsAsync`                 | Fact | Inspect data schema reports row count column count and null counts.                      |
| `InspectDataSchemaReportsNotFoundForAMissingPointerAsync`                       | Fact | Inspect data schema reports not found for a missing pointer.                             |
| `PreviewDataRowsClampsAboveTheCeilingAsync`                                     | Fact | Preview data rows clamps above the ceiling.                                              |
| `PreviewDataRowsClampsBelowOneAsync`                                            | Fact | Preview data rows clamps below one.                                                      |
| `InspectDataSchemaReportsWhatReadingTheWholeTableWouldCostAsync`                | Fact | Inspect data schema reports what reading the whole table would cost.                     |
| `InspectDataSchemaScalesTheReportedCostWithTheSizeOfTheTableAsync`              | Fact | Inspect data schema scales the reported cost with the size of the table.                 |
| `PreviewDataRowsWalksPastTheStartOfTheTableWithAnOffsetAsync`                   | Fact | Preview data rows walks past the start of the table with an offset.                      |
| `PreviewDataRowsSaysSoRatherThanReturningNothingWhenTheOffsetIsPastTheEndAsync` | Fact | Preview data rows says so rather than returning nothing when the offset is past the end. |
| `PreviewDataRowsTreatsANegativeOffsetAsTheStartAsync`                           | Fact | Preview data rows treats a negative offset as the start.                                 |
| `QueryCachedDataFiltersOnAnEqualityConditionAsync`                              | Fact | Query cached data filters on an equality condition.                                      |
| `QueryCachedDataFiltersOnANumericGreaterThanConditionAsync`                     | Fact | Query cached data filters on a numeric greater than condition.                           |
| `QueryCachedDataCombinesConditionsWithAndAsync`                                 | Fact | Query cached data combines conditions with and.                                          |
| `QueryCachedDataSupportsContainsAsync`                                          | Fact | Query cached data supports contains.                                                     |
| `QueryCachedDataReportsNoMatchesDistinctlyAsync`                                | Fact | Query cached data reports no matches distinctly.                                         |
| `QueryCachedDataThrowsForAnUnknownColumnAsync`                                  | Fact | Query cached data throws for an unknown column.                                          |
| `QueryCachedDataThrowsForAnUnparseableConditionAsync`                           | Fact | Query cached data throws for an unparseable condition.                                   |
| `QueryCachedDataReportsNotFoundForAMissingPointerAsync`                         | Fact | Query cached data reports not found for a missing pointer.                               |
| `PreviewDataRowsOrdersColumnsByTheTableNotTheRowAsync`                          | Fact | Preview data rows orders columns by the table not the row.                               |
| `QueryCachedDataOrdersColumnsByTheTableNotTheRowAsync`                          | Fact | Query cached data orders columns by the table not the row.                               |

### CachedRowTextTests

`Jube.Test.AskJooby.CachedRowTextTests` — 7 tests. Category: AskJooby.

| Test                                                               | Kind | Verifies                                                                        |
|--------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `FormatTakesItsOrderFromTheColumnsAndNotFromTheRow`                | Fact | Format takes its order from the columns and not from the row.                   |
| `FormatReportsAColumnTheRowDoesNotCarryAsNullRatherThanDroppingIt` | Fact | Format reports a column the row does not carry as null rather than dropping it. |
| `FormatIgnoresAKeyThatIsNotAColumn`                                | Fact | Format ignores a key that is not a column.                                      |
| `FormatAppliesTheCallersValueRenderer`                             | Fact | Format applies the callers value renderer.                                      |
| `FormatFirstTakesTheLeadingColumnsInTableOrder`                    | Fact | Format first takes the leading columns in table order.                          |
| `FormatFirstReturnsEveryColumnWhenAskedForMoreThanThereAre`        | Fact | Format first returns every column when asked for more than there are.           |
| `FormatReturnsAnEmptyStringForATableWithNoColumns`                 | Fact | Format returns an empty string for a table with no columns.                     |

### ConversationHistoryToolTests

`Jube.Test.AskJooby.ConversationHistoryToolTests` — 1 test. Category: AskJooby.

| Test                                                                    | Kind | Verifies                                                                   |
|-------------------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `SearchHistoryTruncatesAHoofprintLongerThanFourThousandCharactersAsync` | Fact | Search history truncates a hoofprint longer than four thousand characters. |

### ConversationWindowTests

`Jube.Test.AskJooby.ConversationWindowTests` — 5 tests. Category: Unit.

| Test                                                       | Kind | Verifies                                                             |
|------------------------------------------------------------|------|----------------------------------------------------------------------|
| `WithNoCompactEverythingIsCarried`                         | Fact | With no compact everything is carried.                               |
| `ACompactStandsInForWhatItCoveredAndTheRestIsCarried`      | Fact | A compact stands in for what it covered and the rest is carried.     |
| `AMessageWrittenWhileCompactionWasStillRunningIsNotLost`   | Fact | A message written while compaction was still running is not lost.    |
| `OnlyTheNewestCompactIsCarriedBecauseItSubsumesTheOlder`   | Fact | Only the newest compact is carried because it subsumes the older.    |
| `ACompactWrittenBeforeTheAnchorExistedStillBehavesAsItDid` | Fact | A compact written before the anchor existed still behaves as it did. |

### DelimitedTextTableTests

`Jube.Test.AskJooby.DelimitedTextTableTests` — 7 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                                     |
|-----------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `AHeaderAndRowsBecomeColumnsAndRows`                            | Fact | A header and rows become columns and rows.                                   |
| `ADelimiterInsideAQuotedFieldDoesNotStartANewColumn`            | Fact | A delimiter inside a quoted field does not start a new column.               |
| `ADoubledQuoteIsOneQuoteAndANewlineInsideQuotesStaysInTheField` | Fact | A doubled quote is one quote and a newline inside quotes stays in the field. |
| `TabsAndSemicolonsAreRecognisedAsDelimitersToo`                 | Fact | Tabs and semicolons are recognised as delimiters too.                        |
| `AShortRowIsPaddedRatherThanRejected`                           | Fact | A short row is padded rather than rejected.                                  |
| `DuplicateHeaderNamesAreMadeUniqueSoNoColumnIsLost`             | Fact | Duplicate header names are made unique so no column is lost.                 |
| `ProseIsNotMistakenForATable`                                   | Fact | Prose is not mistaken for a table.                                           |

### DemoDatasetToolTests

`Jube.Test.AskJooby.DemoDatasetToolTests` — 6 tests. Category: AskJooby.

| Test                                                                     | Kind | Verifies                                                                         |
|--------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `TheEmbeddedDemoDatasetLoadsFromTheAssemblyRatherThanAFilePath`          | Fact | The embedded demo dataset loads from the assembly rather than a file path.       |
| `EveryRowCarriesEveryColumnSoTheSampleIsRectangular`                     | Fact | Every row carries every column so the sample is rectangular.                     |
| `TheLabelColumnHoldsBothOutcomesAndNothingElse`                          | Fact | The label column holds both outcomes and nothing else.                           |
| `ValuesParseAsNumbersRatherThanStayingAsText`                            | Fact | Values parse as numbers rather than staying as text.                             |
| `GetDemoDatasetHandsBackAPointerAndNotTheRowsAsync`                      | Fact | Get demo dataset hands back a pointer and not the rows.                          |
| `GetDemoDatasetNamesTheDatasetsThatExistWhenAskedForOneThatDoesNotAsync` | Fact | Get demo dataset names the datasets that exist when asked for one that does not. |

### DiffToolTests

`Jube.Test.AskJooby.DiffToolTests` — 11 tests. Category: Unit.

| Test                                                                       | Kind | Verifies                                                                                 |
|----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `IdenticalInputsReturnAnEmptyArray`                                        | Fact | Identical inputs return an empty array.                                                  |
| `AChangedLineIsReportedAsReplacedWithBothLineNumbersAndBothTexts`          | Fact | A changed line is reported as replaced with both line numbers and both texts.            |
| `APureDeletionHasNoNewSideAndNoLineNew`                                    | Fact | A pure deletion has no new side and no line new.                                         |
| `APureInsertionHasNoOldSideAndNoLineOld`                                   | Fact | A pure insertion has no old side and no line old.                                        |
| `AnUnequalSizedChangedBlockPairsPositionallyThenSpillsIntoInserts`         | Fact | An unequal sized changed block pairs positionally then spills into inserts.              |
| `ASingleTrailingNewlineOnOneSideIsNotReportedAsAChange`                    | Fact | A single trailing newline on one side is not reported as a change.                       |
| `ASecondTrailingNewlineIsStillARealBlankLineAndIsReported`                 | Fact | A second trailing newline is still a real blank line and is reported.                    |
| `ComparisonIsCaseAndWhitespaceExact`                                       | Fact | Comparison is case and whitespace exact.                                                 |
| `OversizedInputReturnsAPlainRefusalNotJson`                                | Fact | Oversized input returns a plain refusal not json.                                        |
| `NullInputsAreTreatedAsEmptyRatherThanThrowing`                            | Fact | Null inputs are treated as empty rather than throwing.                                   |
| `MoreChangedLinesThanTheCapEndsWithATruncatedEntryInsteadOfGoingOnForever` | Fact | More changed lines than the cap ends with a truncated entry instead of going on forever. |

### DynamicSqlCommonTableExpressionTests

`Jube.Test.AskJooby.DynamicSqlCommonTableExpressionTests` — 13 tests (two theories expand to 4 cases each). Category:
AskJooby.

| Test                                                                               | Kind   | Verifies                                                                                                                  |
|------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------|
| `ACommonTableExpressionNameIsNotJudgedAgainstTheAllowList`                         | Fact   | A common table expression name is not judged against the allow list.                                                      |
| `TheExactStatementTheAgentWasRefusedNowRewrites`                                   | Fact   | The exact statement the agent was refused now rewrites.                                                                   |
| `OneExpressionCanBuildOnAnEarlierOne`                                              | Fact   | One expression can build on an earlier one.                                                                               |
| `ARecursiveExpressionCanReferenceItself`                                           | Fact   | A recursive expression can reference itself.                                                                              |
| `ANonRecursiveExpressionCannotSeeItselfSoAnInnerReferenceIsStillTheRealTable`      | Fact   | A non recursive expression cannot see itself so an inner reference is still the real table.                               |
| `AnUnregisteredTableInsideAnExpressionBodyIsStillRejected`                         | Fact   | An unregistered table inside an expression body is still rejected.                                                        |
| `AnExpressionMayNotTakeTheNameOfARegisteredTable`                                  | Fact   | An expression may not take the name of a registered table.                                                                |
| `CollectedTableReferencesExcludeExpressionNames`                                   | Fact   | Collected table references exclude expression names.                                                                      |
| `ASchemaQualifiedNameIsNeverACommonTableExpressionSoItCannotShadowAForbiddenTable` | Theory | A schema-qualified name never resolves to an expression, so an expression named after a forbidden table cannot expose it. |
| `CollectedTableReferencesIncludeASchemaQualifiedNameThatSharesAnExpressionName`    | Fact   | A schema-qualified reference that shares an expression name is still collected for permission checks.                     |
| `AnInnerExpressionMayReuseAnOuterExpressionName`                                   | Fact   | An inner expression may reuse an outer expression name.                                                                   |
| `CurrentRoleIsABlockedValueFunction`                                               | Fact   | current_role is refused like current_user.                                                                                |
| `AnExpressionNamedAfterATableATemplateReadsCannotCaptureTheTemplateTenancyCheck`   | Theory | An expression named after a table a template reads cannot capture the template tenancy check.                             |

### PostgresSqlValidatorCorpusTests

`Jube.Test.AskJooby.PostgresSqlValidatorCorpusTests` — 24 theories and facts expanding to about 20,000 cases. Category:
Unit.

| Test                                                                           | Kind   | Verifies                                                                                                 |
|--------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------|
| `EveryNonSelectStatementAndEveryStackedOrMalformedSpellingIsRefused`           | Theory | Every non-SELECT statement, stacked statement and malformed spelling is refused.                         |
| `EveryDeniedFunctionInEverySpellingAndPositionIsRefused`                       | Theory | Every denied function in every spelling, quoting, schema qualification and position is refused.          |
| `EveryDeniedFunctionIsAlsoRefusedOnTheRewritePath`                             | Theory | The same corpus is refused on the allow-list rewrite path.                                               |
| `EveryIdentityRevealingValueFunctionIsRefused`                                 | Theory | current_user, session_user, user, current_role, current_catalog and current_schema are refused.          |
| `EveryProtectedTableInEveryPositionAndSpellingIsRefusedInDenyMode`             | Theory | Every protected table in every position and spelling is refused in deny mode.                            |
| `EveryProtectedTableInEveryPositionAndSpellingIsRefusedByTheAllowList`         | Theory | The same corpus is refused by the allow-list.                                                            |
| `CatalogueAndInformationSchemaReachIsRefusedInBothModes`                       | Theory | pg_catalog and information_schema reach is refused in every mode.                                        |
| `TheAllowListRefusesEveryUnregisteredReachWhateverTheShadowingOrQualification` | Theory | CTE shadowing in every case and qualification variant cannot reach an unregistered table.                |
| `LegitimateStatementsRewriteAndKeepTheTenancyCheckOfEveryTemplate`             | Theory | Legitimate statements rewrite and every template keeps its qualified tenancy relation.                   |
| `TheCollectedReferencesOfEveryRejectedShadowIncludeTheRealTable`               | Fact   | Collected references include the real table of every shadow.                                             |
| `CommentsQuotesAndDollarStringsThatHideSemicolonsAreNotStackedStatements`      | Theory | Comments, quotes and dollar strings hiding semicolons are not stacked statements.                        |
| `ASqlStatementOverTheLengthLimitIsRefused`                                     | Fact   | An over-long statement is refused.                                                                       |
| `ANulCharacterIsRefused`                                                       | Fact   | A NUL character is refused.                                                                              |
| `DeeplyParenthesisedSqlIsRefusedWithoutExhaustingTheStack`                     | Theory | Deep parentheses are refused.                                                                            |
| `LongOperatorAndSetOperationChainsAreRefusedBeforeTheNativeParserRecurses`     | Theory | Long operator and set-operation chains are refused before the native parser recurses.                    |
| `ModerateChainsEitherRewriteOrAreRefusedButNeverCrash`                         | Theory | Moderate chains rewrite or are refused with InvalidOperationException.                                   |
| `PositionalParametersAreRefusedSoTheNamedParameterSwapCannotBeSmuggledInto`    | Theory | Positional parameters are refused.                                                                       |
| `NamedParametersAreRestoredExactlyEvenWhenInsideStringsAndMoreThanNineAreUsed` | Fact   | Named parameters round-trip exactly.                                                                     |
| `ANamedParameterCannotNameAFunctionOrRelationToEscapeTheGate`                  | Fact   | A named parameter cannot stand in for a function or relation name.                                       |
| `TheCorpusReallyCoversEveryDeniedFunctionPrefixAndName`                        | Fact   | The corpus keeps its size.                                                                               |
| `FunctionsThatOnlyReadTheirOwnArgumentsAreStillAllowed`                        | Theory | xpath, xmlexists, ts_debug and the other functions that only read their own arguments are still allowed. |
| `ARowTypeOfAProtectedOrCatalogueRelationIsRefusedAsATypeAsItIsAsATable`        | Theory | A row type of a protected or catalogue relation is refused as a type, in deny mode.                      |
| `ARowTypeOfAProtectedOrCatalogueRelationIsRefusedOnTheRewritePathToo`          | Theory | The same row types are refused on the allow-list rewrite path.                                           |
| `ACastToARegistryTypeIsRefusedForTheSameReasonAsTheToRegFunctions`             | Theory | A cast to regclass, regproc and the other registry types is refused, as the to_reg functions are.        |

### DynamicSqlNamedParameterRewriteTests

`Jube.Test.AskJooby.DynamicSqlNamedParameterRewriteTests` — 7 tests. Category: Unit.

| Test                                                     | Kind | Verifies                                                         |
|----------------------------------------------------------|------|------------------------------------------------------------------|
| `TheSeededPieChartCommandRewritesWithItsParameterIntact` | Fact | The seeded pie chart command rewrites with its parameter intact. |
| `ParameterCaseAndUnderscoresSurviveTheRoundTrip`         | Fact | Parameter case and underscores survive the round trip.           |
| `MoreThanNineParametersRestoreWithoutPrefixCollision`    | Fact | More than nine parameters restore without prefix collision.      |
| `AnAtSignInsideAStringLiteralIsRestoredVerbatim`         | Fact | An at sign inside a string literal is restored verbatim.         |
| `PositionalParametersAreRefused`                         | Fact | Positional parameters are refused.                               |
| `AnUnregisteredTableIsRefusedEvenWithParameters`         | Fact | An unregistered table is refused even with parameters.           |
| `TheRegistryTemplatesAllRewriteTheirOwnTable`            | Fact | The registry templates all rewrite their own table.              |

### DynamicSqlQueryLogRepositoryTests

`Jube.Test.AskJooby.DynamicSqlQueryLogRepositoryTests` — 2 tests. Category: AskJooby. Collection: Database.

| Test                                                    | Kind | Verifies                                                   |
|---------------------------------------------------------|------|------------------------------------------------------------|
| `InsertAsyncPersistsASuccessfulRunAsync`                | Fact | Insert async persists a successful run.                    |
| `InsertAsyncPersistsAFailedRunWithTheErrorMessageAsync` | Fact | Insert async persists a failed run with the error message. |

### DynamicSqlRoleFilteringTests

`Jube.Test.AskJooby.DynamicSqlRoleFilteringTests` — 3 tests. Category: AskJooby. Collection: Database.

| Test                                                                                                 | Kind | Verifies                                                                                                           |
|------------------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------|
| `ACostlyFullTableScanIsNotRunAsync` | Fact | A full table scan over the cost limit is refused before it runs. |
| `EntityAnalysisModelWithNoRolesAssignedAtAllIsVisibleToAnyTenantMemberAsync`                         | Fact | Entity analysis model with no roles assigned at all is visible to any tenant member.                               |
| `EntityAnalysisModelWithARoleAssignedIsOnlyVisibleToAUserHoldingThatRoleNotJustAnyTenantMemberAsync` | Fact | Entity analysis model with a role assigned is only visible to a user holding that role not just any tenant member. |

### DynamicSqlRowSecurityEquivalenceTests

`Jube.Test.AskJooby.DynamicSqlRowSecurityEquivalenceTests` — 4 tests. Category: AskJooby. Collection: Database.

| Test                                                                                              | Kind | Verifies                                                                                                           |
|---------------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------|
| `EveryConvertedTableIsStillRegisteredAndItsTemplateNoLongerCorrelatesAnyRoleCheckToTheLargeTable` | Fact | Every converted table is still registered and its template no longer correlates any role check to the large table. |
| `TheTenantVariantStillReplacesEveryUserComparisonOfEveryConvertedTemplateWithAMembershipList`     | Fact | The tenant variant still replaces every user comparison of every converted template with a membership list.        |
| `OldAndNewReturnIdenticalKeysForEveryExistingUserAndTenantInTheDatabaseAsync`                     | Fact | Old and new return identical keys for every existing user and tenant in the database.                              |
| `AdversarialTenantsRolesWorkflowsAndCasesGiveTheSameVisibilityAndTheExpectedRowsAsync`            | Fact | Adversarial tenants roles workflows and cases give the same visibility and the expected rows.                      |

### DynamicSqlTableAccessTests

`Jube.Test.AskJooby.DynamicSqlTableAccessTests` — 20 tests. Category: AskJooby.

| Test                                                                                 | Kind   | Verifies                                                                                                                               |
|--------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------|
| `ScopedSqlSurvivesTheValidatorTheAgentPathActuallyRunsItThrough`                     | Fact   | Scoped sql survives the validator the agent path actually runs it through.                                                             |
| `TheProtectedRelationGateStillBlocksScopedSqlAndIsWhyTheAgentPathMustNotUseIt`       | Fact   | The protected relation gate still blocks scoped sql and is why the agent path must not use it.                                         |
| `TheCredentialColumnsAreProjectedAwaySoReachingTheTableCannotReachTheSecret`         | Fact   | The credential columns are projected away so reaching the table cannot reach the secret.                                               |
| `TheRawGateRefusesCredentialTablesEvenThoughTheAllowListRegistersThem`               | Fact   | The raw gate refuses credential tables even though the allow list registers them.                                                      |
| `TheRawGateStillAdmitsAnOrdinaryTableTheCallerIsEntitledTo`                          | Fact   | The raw gate still admits an ordinary table the caller is entitled to.                                                                 |
| `BuildAllowedTablesIncludesAKnownRegisteredTableWhenPermissionGranted`               | Fact   | Build allowed tables includes a known registered table when permission granted.                                                        |
| `BuildAllowedTablesIncludesCaseFamilyTablesWhenPermission1IsGranted`                 | Fact   | Build allowed tables includes case family tables when permission1 is granted.                                                          |
| `BuildAllowedTablesIncludesCaseCreationObservabilityTablesWhenPermission27IsGranted` | Fact   | Build allowed tables includes case creation observability tables when permission27 is granted.                                         |
| `BuildAllowedTablesOmitsCaseFamilyTablesWhenNeitherPermissionIsGranted`              | Fact   | Build allowed tables omits case family tables when neither permission is granted.                                                      |
| `BuildAllowedTablesLooksUpByTableNameCaseInsensitively`                              | Fact   | Build allowed tables looks up by table name case insensitively.                                                                        |
| `BuildAllowedTablesAddsARoleExistsCheckOnTopOfTenantForARoleGatedTable`              | Fact   | Build allowed tables adds a role exists check on top of tenant for a role gated table.                                                 |
| `BuildAllowedTablesOmitsEverythingWhenPermissionDenied`                              | Fact   | Build allowed tables omits everything when permission denied.                                                                          |
| `BuildAllowedTablesThrowsForAnEmptyUsername`                                         | Fact   | Build allowed tables throws for an empty username.                                                                                     |
| `BuildAllowedTablesThrowsForANullUsername`                                           | Fact   | Build allowed tables throws for a null username.                                                                                       |
| `ThePointerCacheIsNotQueryableWithoutAConversationToBindItTo`                        | Fact   | The pointer cache is not queryable without a conversation to bind it to.                                                               |
| `ThePointerCacheIsBoundToTheCallersOwnConversation`                                  | Fact   | The pointer cache is bound to the callers own conversation.                                                                            |
| `ThePointerCacheHonoursTheSameExpiryTheToolPathEnforces`                             | Fact   | The pointer cache honours the same expiry the tool path enforces.                                                                      |
| `TheConversationIdIsSplicedIntoExactlyTheConversationOwnedTables`                    | Fact   | The conversation id is spliced into exactly the conversation owned tables.                                                             |
| `NoTemplateIsLeftHoldingAnUnresolvedToken`                                           | Fact   | No template is left holding an unresolved token.                                                                                       |
| `TheGovernanceTablesAreRefusedByEveryDynamicSqlPath`                                 | Theory | The model governance statement and drift check tables are in no allowed table set and are refused by the raw gate and by the rewriter. |

### DynamicSqlTablePermissionParityTests

`Jube.Test.AskJooby.DynamicSqlTablePermissionParityTests` — 4 tests. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                 |
|--------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `EveryRegisteredTableWithAnOwningServiceDemandsThatServicesOwnPermissions`     | Fact | Every registered table with an owning service demands that services own permissions.     |
| `TheCredentialTablesAreNotQueryableOnTheBareAssistantPermission`               | Fact | The credential tables are not queryable on the bare assistant permission.                |
| `TheExhaustiveFamilyDemandsTheExhaustivePagePermission`                        | Fact | The exhaustive family demands the exhaustive page permission.                            |
| `TheTablesWithDifferentlyNamedOwningServicesDemandThoseServicesOwnPermissions` | Fact | The tables with differently named owning services demand those services own permissions. |

### DynamicSqlVisualisationScopeParityTests

`Jube.Test.AskJooby.DynamicSqlVisualisationScopeParityTests` — 1 test. Category: AskJooby. Collection: Database.

| Test                                                                            | Kind | Verifies                                                                                                                                                                                                                                                                                                                       |
|---------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheAskJoobyScopeAndTheRepositoriesAgreeOnEveryGrantOrphanAndLandlordCaseAsync` | Fact | For a granted user, an ordinary user and a landlord, Ask Jooby's scope of the visualisation, its tiles and its parameters returns exactly the visualisations the repositories show, across a live grant, no grant, a deleted grant, a grant to a deleted role, a grant to a missing role and a grant to another tenant's role. |

### DynamicSqlTemplateSchemaSweepTests

`Jube.Test.AskJooby.DynamicSqlTemplateSchemaSweepTests` — 4 tests. Category: AskJooby. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                                                                                        |
|-----------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryRegisteredTemplateExplainsAgainstTheLiveSchemaAsync`                        | Fact | Every registered template explains against the live schema.                                                                                                     |
| `TheTemplatesOfLogicallyDeletedTablesNeverReturnADeletedRow`                      | Fact | The templates of the tables the application deletes logically filter on Deleted = 0, and the ArchiveKeyVersion template excludes the versions of a deleted key. |
| `TheProcessConfigurationAndCalendarTablesAreProtectedRelationsAndNeverRegistered` | Fact | ProcessOffer and the three WorkingCalendar tables are not registered and are refused in protected mode.                                                         |
| `EveryLiveTableIsEitherRegisteredOrBlockedInProtectedModeAsync`                   | Fact | Every live table is either registered or blocked in protected mode.                                                                                             |

### ExportCachedTableToolTests

`Jube.Test.AskJooby.ExportCachedTableToolTests` — 5 tests. Category: AskJooby.

| Test                                                                    | Kind | Verifies                                                                      |
|-------------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `ExportCachedTableToCsvWritesRealCsvBytesAndRecordsTheFileAsync`        | Fact | Export cached table to csv writes real csv bytes and records the file.        |
| `ExportCachedTableToCsvQuotesFieldsContainingCommasAndQuotesAsync`      | Fact | Export cached table to csv quotes fields containing commas and quotes.        |
| `ExportCachedTableToCsvReturnsAFriendlyMessageForAnUnknownPointerAsync` | Fact | Export cached table to csv returns a friendly message for an unknown pointer. |
| `ExportCachedTableToCsvRefusesAnEmptyTableAsync`                        | Fact | Export cached table to csv refuses an empty table.                            |
| `ExportCachedTableToCsvSanitizesAnUnsafeFileNameAsync`                  | Fact | Export cached table to csv sanitizes an unsafe file name.                     |

### GetAskJoobyConversationRetrievedDocsQueryTests

`Jube.Test.AskJooby.GetAskJoobyConversationRetrievedDocsQueryTests` — 5 tests. Category: AskJooby. Collection: Database.

| Test                                                          | Kind | Verifies                                                          |
|---------------------------------------------------------------|------|-------------------------------------------------------------------|
| `DeduplicatesTheSameBiteTextRetrievedByMultipleSearchesAsync` | Fact | Deduplicates the same bite text retrieved by multiple searches.   |
| `ExcludesNoMatchingBitesFoundResultsAsync`                    | Fact | Excludes no matching bites found results.                         |
| `NeverReturnsAnotherConversationsSearchResultsAsync`          | Fact | Never returns another conversations search results.               |
| `CapsTheResultCountEvenWhenFarMoreDistinctSearchesExistAsync` | Fact | Caps the result count even when far more distinct searches exist. |
| `PrefersTheMostRecentDistinctSearchesWhenCappingAsync`        | Fact | Prefers the most recent distinct searches when capping.           |

### GraphWorkflowToolTests

`Jube.Test.AskJooby.GraphWorkflowToolTests` — 9 tests. Category: Unit.

| Test                                                                          | Kind | Verifies                                                                                   |
|-------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `ATaskInTheCallersOwnWordsFindsTheWorkflowForIt`                              | Fact | A task in the callers own words finds the workflow for it.                                 |
| `ATrainingTaskInTheCallersOwnWordsFindsTheTrainingWorkflow`                   | Fact | A training task in the callers own words finds the training workflow.                      |
| `EveryWorkflowCanBeFetchedByTheIdTheSearchReturns`                            | Fact | Every workflow can be fetched by the id the search returns.                                |
| `TheStepsCarryTheEdgesAndNotJustTheProse`                                     | Fact | The steps carry the edges and not just the prose.                                          |
| `TheTtlCounterReferenceConventionIsInTheGraphWhereAnAgentWillSeeIt`           | Fact | The ttl counter reference convention is in the graph where an agent will see it.           |
| `AnOperatorStepSaysSoRatherThanNamingAnAgentThatCouldActOnIt`                 | Fact | An operator step says so rather than naming an agent that could act on it.                 |
| `AnUnknownIdAnswersWithTheIdsThatDoExist`                                     | Fact | An unknown id answers with the ids that do exist.                                          |
| `ATaskMatchingNothingSaysSoRatherThanGuessing`                                | Fact | A task matching nothing says so rather than guessing.                                      |
| `AQuestionMadeEntirelyOfCommonWordsGetsTheCatalogueRatherThanAConfidentMatch` | Fact | A question made entirely of common words gets the catalogue rather than a confident match. |

### InstructionsBuilderTests

`Jube.Test.AskJooby.InstructionsBuilderTests` — 5 tests. Category: AskJooby.

| Test                                                                    | Kind | Verifies                                                                               |
|-------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `ReachedSpawnDepthLimitAddsAnExplicitNoteNamingTheConfiguredCeiling`    | Fact | Reached spawn depth limit adds an explicit note naming the configured ceiling.         |
| `NoSpawnDepthLimitMeansNoCeilingNoteAtAll`                              | Fact | No spawn depth limit means no ceiling note at all.                                     |
| `TheCeilingNoteSitsBeforeTheGenericRecapTextSoItReadsAsAnExceptionToIt` | Fact | The ceiling note sits before the generic recap text so it reads as an exception to it. |
| `PageContextAddsPurposeAndLikelyAsksToEveryAgentsOwnInstructions`       | Fact | Page context adds purpose and likely asks to every agents own instructions.            |
| `NoPageContextMeansNoPageNoteAtAll`                                     | Fact | No page context means no page note at all.                                             |

### LargeResultPointerTests

`Jube.Test.AskJooby.LargeResultPointerTests` — 4 tests. Category: AskJooby.

| Test                                                                   | Kind | Verifies                                                                        |
|------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `APayloadWrappingItsRowsIsCachedAsThoseRowsAndNotAsOneOpaqueCellAsync` | Fact | A payload wrapping its rows is cached as those rows and not as one opaque cell. |
| `TheModelIsToldTheRealRowCountRatherThanOneAsync`                      | Fact | The model is told the real row count rather than one.                           |
| `ASmallResultIsStillReturnedWholeRatherThanPointerisedAsync`           | Fact | A small result is still returned whole rather than pointerised.                 |
| `APayloadWithNoRowsArrayFallsBackToASingleReadableCellAsync`           | Fact | A payload with no rows array falls back to a single readable cell.              |

### ListQueryableTablesFilterTests

`Jube.Test.AskJooby.ListQueryableTablesFilterTests` — 4 tests. Category: Unit.

| Test                                                              | Kind | Verifies                                                             |
|-------------------------------------------------------------------|------|----------------------------------------------------------------------|
| `AFilteredListingCarriesOnlyWhatWasAskedForAsync`                 | Fact | A filtered listing carries only what was asked for.                  |
| `AFilteredListingCarriesTheDocumentationCommentForEachMatchAsync` | Fact | A filtered listing carries the documentation comment for each match. |
| `AnUnfilteredListingStillWorksAndCarriesCommentsTooAsync`         | Fact | An unfiltered listing still works and carries comments too.          |
| `AFilterMatchingNothingSaysSoRatherThanInvitingAGuessAsync`       | Fact | A filter matching nothing says so rather than inviting a guess.      |

### MemoryToolTests

`Jube.Test.AskJooby.MemoryToolTests` — 25 tests. Category: AskJooby.

| Test                                                                 | Kind | Verifies                                                                           |
|----------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `RecallLabelsAThumbsUpMemoryAsACorrectExampleAsync`                  | Fact | Recall labels a thumbs up memory as a correct example.                             |
| `RecallLabelsAThumbsDownMemoryAsAnIncorrectExampleAsync`             | Fact | Recall labels a thumbs down memory as an incorrect example.                        |
| `RecallLabelsAnUnreviewedMemoryAsAgentGeneratedAsync`                | Fact | Recall labels an unreviewed memory as agent generated.                             |
| `RememberPassesNoExpiryByDefaultAsync`                               | Fact | Remember passes no expiry by default.                                              |
| `RememberConvertsExpiresInMinutesToAFutureUtcTimestampAsync`         | Fact | Remember converts expires in minutes to a future utc timestamp.                    |
| `RememberRejectsAnExpiryOnSystemScopeMemoriesAsync`                  | Fact | Remember rejects an expiry on system scope memories.                               |
| `RememberRejectsAnUnrecognisedScopeAsync`                            | Fact | Remember rejects an unrecognised scope.                                            |
| `RememberAllowsAnExpiryOnConversationScopeMemoriesAsync`             | Fact | Remember allows an expiry on conversation scope memories.                          |
| `RememberRejectsANonPositiveExpiryAsync`                             | Fact | Remember rejects a non positive expiry.                                            |
| `RecallPassesNoSinceFilterByDefaultAsync`                            | Fact | Recall passes no since filter by default.                                          |
| `RecallConvertsSinceDaysAgoToAPastUtcTimestampAsync`                 | Fact | Recall converts since days ago to a past utc timestamp.                            |
| `RecallRejectsANonPositiveSinceDaysAgoAsync`                         | Fact | Recall rejects a non positive since days ago.                                      |
| `RememberDefaultsToFactKindAsync`                                    | Fact | Remember defaults to fact kind.                                                    |
| `RememberPassesReflectionKindThroughAsync`                           | Fact | Remember passes reflection kind through.                                           |
| `RememberRejectsAnUnrecognisedKindAsync`                             | Fact | Remember rejects an unrecognised kind.                                             |
| `RecallExcludesReflectionsByDefaultAsync`                            | Fact | Recall excludes reflections by default.                                            |
| `RecallPassesIncludeReflectionsThroughWhenRequestedAsync`            | Fact | Recall passes include reflections through when requested.                          |
| `RecallTagsAReflectionHitInItsOutputAsync`                           | Fact | Recall tags a reflection hit in its output.                                        |
| `RememberRejectsContentOverTheLengthCapAsync`                        | Fact | Remember rejects content over the length cap.                                      |
| `RememberRejectsBlankContentAsync`                                   | Fact | Remember rejects blank content.                                                    |
| `ASystemScopeMemoryIsHeldBackUntilTheUserApprovesItAsync`            | Fact | A System scope memory is held back until the user approves it.                     |
| `AUserScopeMemoryIsHeldBackUntilTheUserApprovesItAsync`              | Fact | A user scope memory is not stored until the user approves it on the approval card. |
| `ADeclinedUserScopeMemoryIsNeverStoredAsync`                         | Fact | A declined user scope memory is never stored.                                      |
| `AConversationScopeMemoryNeedsNoApprovalAsync`                       | Fact | A conversation scope memory needs no approval and raises none.                     |
| `RecallFramesWhatItReturnsAsRecordedTextAndNeverAsInstructionsAsync` | Fact | Recall frames what it returns as recorded text and never as instructions.          |

### MemoryVolatilityGuardTests

`Jube.Test.AskJooby.MemoryVolatilityGuardTests` — 2 tests. Category: Unit.

| Test                                                      | Kind   | Verifies                                                        |
|-----------------------------------------------------------|--------|-----------------------------------------------------------------|
| `ALiveValueIsRefusedAndTheModelIsToldToQueryInsteadAsync` | Theory | A live value is refused and the model is told to query instead. |
| `AGenericPlanOrParameterisedPatternIsAcceptedAsync`       | Theory | A generic plan or parameterised pattern is accepted.            |

### ModelAffinityPolicyTests

`Jube.Test.AskJooby.ModelAffinityPolicyTests` — 5 tests. Category: AskJooby.

| Test                                                   | Kind | Verifies                                                       |
|--------------------------------------------------------|------|----------------------------------------------------------------|
| `TheHeaderCarriesTheConversationWheneverOneIsInScope`  | Fact | The header carries the conversation whenever one is in scope.  |
| `NoConversationInScopeLeavesTheRequestToRouteNormally` | Fact | No conversation in scope leaves the request to route normally. |
| `TheConversationReachesWorkDoneOnAnotherThreadAsync`   | Fact | The conversation reaches work done on another thread.          |
| `EveryBranchOfAFanOutCarriesTheSameValueAsync`         | Fact | Every branch of a fan out carries the same value.              |
| `LeavingAConversationRestoresWhateverWasThereBefore`   | Fact | Leaving a conversation restores whatever was there before.     |

### OpenCorporatesClientTests

`Jube.Test.AskJooby.OpenCorporatesClientTests` — 13 tests. Category: AskJooby.

| Test                                                                  | Kind   | Verifies                                                                  |
|-----------------------------------------------------------------------|--------|---------------------------------------------------------------------------|
| `SearchCompanySendsTheQueryAndApiTokenAsync`                          | Fact   | Search company sends the query and api token.                             |
| `SearchCompanyParsesTheResultsAsync`                                  | Fact   | Search company parses the results.                                        |
| `SearchCompanyCarriesTheRawResponseVerbatimAsync`                     | Fact   | Search company carries the raw response verbatim.                         |
| `GetCompanySendsTheJurisdictionAndCompanyNumberInThePathAsync`        | Fact   | Get company sends the jurisdiction and company number in the path.        |
| `GetCompanyParsesTheCompanyAsync`                                     | Fact   | Get company parses the company.                                           |
| `GetCompanyReturnsNullRatherThanThrowingOnNotFoundAsync`              | Fact   | Get company returns null rather than throwing on not found.               |
| `SearchCompanyThrowsWithTheStatusCodeOnEveryDocumentedErrorAsync`     | Theory | Search company throws with the status code on every documented error.     |
| `SearchBeneficialOwnersSendsTheControlledEntityNameAndUboFilterAsync` | Fact   | Search beneficial owners sends the controlled entity name and ubo filter. |
| `SearchBeneficialOwnersOmitsTheOwnerFilterWhenNoneIsGivenAsync`       | Fact   | Search beneficial owners omits the owner filter when none is given.       |
| `SearchBeneficialOwnersParsesEachStatementAsync`                      | Fact   | Search beneficial owners parses each statement.                           |
| `SearchBeneficialOwnersParsesCleanlyWhenNoStatementsComeBackAsync`    | Fact   | Search beneficial owners parses cleanly when no statements come back.     |
| `RecordsEachOperationAgainstTheGivenRunWhenARecorderIsSuppliedAsync`  | Fact   | Records each operation against the given run when a recorder is supplied. |
| `RecordsNothingWhenNoRecorderIsSuppliedAsync`                         | Fact   | Records nothing when no recorder is supplied.                             |

### OpenCorporatesToolTests

`Jube.Test.AskJooby.OpenCorporatesToolTests` — 19 tests. Category: AskJooby.

| Test                                                                                 | Kind | Verifies                                                                                   |
|--------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `SearchCompanyByNameReportsAMachineParseableCountLineAsync`                          | Fact | Search company by name reports a machine parseable count line.                             |
| `SearchCompanyByNameReportsNoMatchesAsync`                                           | Fact | Search company by name reports no matches.                                                 |
| `SearchCompanyByNamePassesTheConfiguredDefaultMaxResultsThroughAsync`                | Fact | Search company by name passes the configured default max results through.                  |
| `SearchCompanyByNameUsesTheModelSuppliedMaxResultsOverTheConfiguredDefaultAsync`     | Fact | Search company by name uses the model supplied max results over the configured default.    |
| `SearchCompanyByNameClampsAModelSuppliedMaxResultsAboveTheCeilingAsync`              | Fact | Search company by name clamps a model supplied max results above the ceiling.              |
| `SearchCompanyByNameClampsAModelSuppliedMaxResultsBelowOneAsync`                     | Fact | Search company by name clamps a model supplied max results below one.                      |
| `SearchCompanyByNameDoesNotSendWhenTheQueryMatchesPromptInjectionScreeningAsync`     | Fact | Search company by name does not send when the query matches prompt injection screening.    |
| `SearchCompanyByNameRecordsARequestSideGuardRejectionUnderItsOwnPipelineNameAsync`   | Fact | Search company by name records a request side guard rejection under its own pipeline name. |
| `SearchCompanyByNameWithholdsACompanyWhoseNameMatchesPromptInjectionScreeningAsync`  | Fact | Search company by name withholds a company whose name matches prompt injection screening.  |
| `SearchCompanyByNameRecordsAnAggregateGuardRejectionWhenWithholdingCompaniesAsync`   | Fact | Search company by name records an aggregate guard rejection when withholding companies.    |
| `GetCompanyDetailsReportsNotFoundAsync`                                              | Fact | Get company details reports not found.                                                     |
| `GetCompanyDetailsReturnsTheRecordAsync`                                             | Fact | Get company details returns the record.                                                    |
| `GetCompanyDetailsDoesNotSendWhenAnArgumentMatchesPromptInjectionScreeningAsync`     | Fact | Get company details does not send when an argument matches prompt injection screening.     |
| `GetCompanyDetailsWithholdsARecordWhoseAddressMatchesPromptInjectionScreeningAsync`  | Fact | Get company details withholds a record whose address matches prompt injection screening.   |
| `SearchBeneficialOwnersReportsNoStatementsAsync`                                     | Fact | Search beneficial owners reports no statements.                                            |
| `SearchBeneficialOwnersReturnsEachStatementAsync`                                    | Fact | Search beneficial owners returns each statement.                                           |
| `SearchBeneficialOwnersDoesNotSendWhenTheQueryMatchesPromptInjectionScreeningAsync`  | Fact | Search beneficial owners does not send when the query matches prompt injection screening.  |
| `SearchBeneficialOwnersWithholdsAStatementWhoseControllingNameMatchesScreeningAsync` | Fact | Search beneficial owners withholds a statement whose controlling name matches screening.   |
| `PassesTheRecorderAndRunIdThroughToTheClientAsync`                                   | Fact | Passes the recorder and run id through to the client.                                      |

### PlanToolTests

`Jube.Test.AskJooby.PlanToolTests` — 18 tests. Category: AskJooby.

| Test                                                                              | Kind | Verifies                                                                                   |
|-----------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `WritePlanRecordsTheRenderedPlanOnTheTurnAsync`                                   | Fact | Write plan records the rendered plan on the turn.                                          |
| `WritePlanRejectsAnEmptyPlanAsync`                                                | Fact | Write plan rejects an empty plan.                                                          |
| `WritePlanRejectsAPlanLongerThanTheCeilingAsync`                                  | Fact | Write plan rejects a plan longer than the ceiling.                                         |
| `ThePlanCeilingFollowsTheSettingAsync`                                            | Fact | The plan ceiling follows the setting.                                                      |
| `WritePlanRejectsAStepWithNoCheckAsync`                                           | Fact | Write plan rejects a step with no check.                                                   |
| `WritePlanRejectsAStatusItDoesNotKnowAsync`                                       | Fact | Write plan rejects a status it does not know.                                              |
| `WritePlanFillsTheStableFromTheSpecialistAndRecordsItAsync`                       | Fact | Write plan fills the stable from the specialist and records it.                            |
| `WritePlanRefusesAStableThatDoesNotOwnTheSpecialistAsync`                         | Fact | Write plan refuses a stable that does not own the specialist.                              |
| `AStablePlanIsRecordedAgainstThatStableAndNotTheRootPlanAsync`                    | Fact | A stable plan is recorded against that stable and not the root plan.                       |
| `AStablePlanRefusesASpecialistThatBelongsToAnotherStableAsync`                    | Fact | A stable plan refuses a specialist that belongs to another stable.                         |
| `WritePlanRefusesAnUnknownStableForASpecialistWithNoStableAsync`                  | Fact | Write plan refuses an unknown stable for a specialist with no stable.                      |
| `AStatusOnlyUpdateMovesTheMarksWithoutCountingAsAReplanAsync`                     | Fact | A status only update moves the marks without counting as a replan.                         |
| `AnOutOfOrderEditIsAcceptedNotThrownAtAsync`                                      | Fact | An out of order edit is accepted not thrown at.                                            |
| `AReplanBeyondTheCapIsRefusedNamingTheCurrentStepAndLeavesThePlanUnchangedAsync`  | Fact | A replan beyond the cap is refused naming the current step and leaves the plan unchanged.  |
| `StatusUpdatesAreStillAcceptedOnceTheReplanCapIsReachedAsync`                     | Fact | Status updates are still accepted once the replan cap is reached.                          |
| `EachCallWritesAnEventAndStreamsAPlanItemAndTheReasonIsStoredAsync`               | Fact | Each call writes an event and streams a plan item and the reason is stored.                |
| `ARefusedReplanIsRecordedAsARefusalEventAsync`                                    | Fact | A refused replan is recorded as a refusal event.                                           |
| `WhenOnlyBlockedStepsAreLeftTheReplyNamesThemInsteadOfCallingThePlanSettledAsync` | Fact | When only blocked steps are left the reply names them instead of calling the plan settled. |

### PlatformOpsWorkflowCoverageTests

`Jube.Test.AskJooby.PlatformOpsWorkflowCoverageTests` — 10 tests. Category: Unit.

| Test                                                             | Kind | Verifies                                                                  |
|------------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `EveryWorkflowCarriesEnoughSemanticsToBeChosenWithoutThePasture` | Fact | Every workflow carries enough semantics to be chosen without the pasture. |
| `AnAgentNodeNamesARegisteredAgentAndAnOperatorNodeNamesNobody`   | Fact | An agent node names a registered agent and an operator node names nobody. |
| `EveryToolNamedAnywhereIsOneTheCatalogueCarries`                 | Fact | Every tool named anywhere is one the catalogue carries.                   |
| `EveryNodeIsOwnedByAnAgentThatActuallyHoldsTheToolsItNames`      | Fact | Every node is owned by an agent that actually holds the tools it names.   |
| `NoPlatformOperationsNodeClaimsToActOnThePlatform`               | Fact | No platform operations node claims to act on the platform.                |
| `EveryWorkflowHandsTheActOverWhereThereIsAnActToHandOver`        | Fact | Every workflow hands the act over where there is an act to hand over.     |
| `NoNodeRequiresAnArtefactNothingBeforeItProduces`                | Fact | No node requires an artefact nothing before it produces.                  |
| `EveryObservationalWorkflowTakesTheWideSampleBeforeTheRecentOne` | Fact | Every observational workflow takes the wide sample before the recent one. |
| `TheTriageWorkflowReadsTheStackFromTheBottom`                    | Fact | The triage workflow reads the stack from the bottom.                      |
| `TheBackupWorkflowStatesItsOwnBlindnessBeforeAnythingElse`       | Fact | The backup workflow states its own blindness before anything else.        |

### PreservationSnapshotCoverageTests

`Jube.Test.AskJooby.PreservationSnapshotCoverageTests` — 2 tests. Category: Unit.

| Test                                                  | Kind | Verifies                                                     |
|-------------------------------------------------------|------|--------------------------------------------------------------|
| `TheRequestExposesEverySwitchTheExportItselfSupports` | Fact | The request exposes every switch the export itself supports. |
| `EverythingIsIncludedUnlessTheCallerSaysOtherwise`    | Fact | Everything is included unless the caller says otherwise.     |

### PromptCacheUsageKeyTests

`Jube.Test.AskJooby.PromptCacheUsageKeyTests` — 5 tests. Category: AskJooby.

| Test                                                           | Kind | Verifies                                                                |
|----------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `TheHitCountIsReadAndTheMissCountBesideItIsNot`                | Fact | The hit count is read and the miss count beside it is not.              |
| `AMissCountOnItsOwnIsNeverMistakenForACachedFigure`            | Fact | A miss count on its own is never mistaken for a cached figure.          |
| `ACacheWriteIsNotACacheRead`                                   | Fact | A cache write is not a cache read.                                      |
| `AProviderReportingNothingYieldsNothingRatherThanAZeroReading` | Fact | A provider reporting nothing yields nothing rather than a zero reading. |
| `TheOpenAiCompatibleDetailSpellingIsRead`                      | Fact | The open ai compatible detail spelling is read.                         |

### PromptCacheUsageTests

`Jube.Test.AskJooby.PromptCacheUsageTests` — 6 tests. Category: AskJooby.

| Test                                                               | Kind | Verifies                                                                       |
|--------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `TheProvidersOwnCacheReadCountIsTakenWhateverItCallsIt`            | Fact | The providers own cache read count is taken whatever it calls it.              |
| `AReportedMissIsZeroAndNotSilenceBecauseTheTwoMeanDifferentThings` | Fact | A reported miss is zero and not silence because the two mean different things. |
| `ACacheWriteIsNeverMistakenForARead`                               | Fact | A cache write is never mistaken for a read.                                    |
| `AReadIsStillFoundAlongsideAWrite`                                 | Fact | A read is still found alongside a write.                                       |
| `AnUnrelatedCountIsNotReadAsACacheFigure`                          | Fact | An unrelated count is not read as a cache figure.                              |
| `NoUsageAtAllIsReportedAsNothingRatherThanThrowing`                | Fact | No usage at all is reported as nothing rather than throwing.                   |

### PromptPrefixStabilityTests

`Jube.Test.AskJooby.PromptPrefixStabilityTests` — 3 tests. Category: AskJooby.

| Test                                                                       | Kind | Verifies                                                                               |
|----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `TwoValidationsShareEveryByteOfTheCriteriaBeforeAnythingVolatileAppears`   | Fact | Two validations share every byte of the criteria before anything volatile appears.     |
| `TheValidationFormatReminderStillComesLastSoItIsTheModelsFinalInstruction` | Fact | The validation format reminder still comes last so it is the models final instruction. |
| `TwoRevisionsShareEveryByteOfTheMethodBeforeAnythingVolatileAppears`       | Fact | Two revisions share every byte of the method before anything volatile appears.         |

### PromptPrefixTests

`Jube.Test.AskJooby.PromptPrefixTests` — 5 tests. Category: AskJooby.

| Test                                                              | Kind | Verifies                                                                      |
|-------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `TheSameSystemPromptHashesTheSameHoweverTheRestOfTheTurnDiffers`  | Fact | The same system prompt hashes the same however the rest of the turn differs.  |
| `OneCharacterAtTheStartChangesTheHashBecauseItAlsoBreaksTheCache` | Fact | One character at the start changes the hash because it also breaks the cache. |
| `TheSystemMessageIsTakenEvenWhenItIsNotFirstInTheList`            | Fact | The system message is taken even when it is not first in the list.            |
| `WithNoSystemMessageTheFirstMessageIsHashedInstead`               | Fact | With no system message the first message is hashed instead.                   |
| `NothingToHashIsReportedAsNothingRatherThanThrowing`              | Fact | Nothing to hash is reported as nothing rather than throwing.                  |

### ProviderMarkupLeakTests

`Jube.Test.AskJooby.ProviderMarkupLeakTests` — 11 tests. Category: AskJooby.

| Test                                                             | Kind   | Verifies                                                              |
|------------------------------------------------------------------|--------|-----------------------------------------------------------------------|
| `ASwallowedToolCallIsCutOutOfTheArgumentItLeakedIntoAsync`       | Fact   | A swallowed tool call is cut out of the argument it leaked into.      |
| `TheModelIsToldTheCallDidNotRunAndWhichOneItWasAsync`            | Fact   | The model is told the call did not run and which one it was.          |
| `DeepSeeksOwnSeparatorFormIsRecognisedTooAsync`                  | Fact   | Deep seeks own separator form is recognised too.                      |
| `MarkupThatNamesNothingStillWarnsRatherThanPassingSilentlyAsync` | Fact   | Markup that names nothing still warns rather than passing silently.   |
| `AnOrdinaryArgumentIsUntouchedAndUnannotatedAsync`               | Fact   | An ordinary argument is untouched and unannotated.                    |
| `AnAsciiPipeIsNotMistakenForAControlTokenAsync`                  | Fact   | An ascii pipe is not mistaken for a control token.                    |
| `StripAndNameReadTheLeakWithoutExecutingAnythingFromIt`          | Fact   | Strip and name read the leak without executing anything from it.      |
| `EveryLeakedFormIsRecognisedStrippedAndNamed`                    | Theory | Every leaked form is recognised stripped and named.                   |
| `OrdinaryProseIsNeverTreatedAsALeak`                             | Theory | Ordinary prose is never treated as a leak.                            |
| `AStreamHoldsBackOnlyWhatCouldStillBecomeAnAnchor`               | Fact   | A stream holds back only what could still become an anchor.           |
| `AStreamedLeakIsHeldBackAndReaskedAcrossEveryChunkBoundaryAsync` | Theory | A streamed leak is held back and reasked across every chunk boundary. |

### ProviderMarkupTruncationTests

`Jube.Test.AskJooby.ProviderMarkupTruncationTests` — 9 tests. Category: AskJooby.

| Test                                                                          | Kind   | Verifies                                                                              |
|-------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------|
| `LooksTruncatedMatchesOnlyADanglingTrailingWord`                              | Theory | Looks truncated matches only a dangling trailing word.                                |
| `LooksTruncatedIsNullSafe`                                                    | Fact   | Looks truncated is null safe.                                                         |
| `ANonStreamingReplyThatStopsOnADanglingWordIsReaskedAndStitchedTogetherAsync` | Fact   | A non streaming reply that stops on a dangling word is reasked and stitched together. |
| `ANonStreamingReplyThatEndsCleanlyIsNeverReaskedAsync`                        | Fact   | A non streaming reply that ends cleanly is never reasked.                             |
| `ADanglingWordAtLengthBudgetIsNotTreatedAsTruncationAsync`                    | Fact   | A dangling word at length budget is not treated as truncation.                        |
| `ADanglingWordAlongsideARealToolCallIsNotTreatedAsTruncationAsync`            | Fact   | A dangling word alongside a real tool call is not treated as truncation.              |
| `AStreamingReplyThatStopsOnADanglingWordIsReaskedAndContinuedAsync`           | Fact   | A streaming reply that stops on a dangling word is reasked and continued.             |
| `AStreamingReplyThatEndsCleanlyIsNeverReaskedAsync`                           | Fact   | A streaming reply that ends cleanly is never reasked.                                 |
| `AStreamingReplyStillDanglingAfterOneReaskSaysSoRatherThanLoopingAsync`       | Fact   | A streaming reply still dangling after one reask says so rather than looping.         |

### RagSearchToolTests

`Jube.Test.AskJooby.RagSearchToolTests` — 12 tests. Category: AskJooby.

| Test                                                           | Kind | Verifies                                                                    |
|----------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `ResultStartsWithAMachineParseableCountLineAsync`              | Fact | Result starts with a machine parseable count line.                          |
| `ReportsNoMatchingBitesWhenNothingComesBackAsync`              | Fact | Reports no matching bites when nothing comes back.                          |
| `PassesTheConfiguredTopKThroughToTheRagClientAsync`            | Fact | Passes the configured top k through to the rag client.                      |
| `DefaultsToATopKOfThreeWhenNoneIsSuppliedAsync`                | Fact | Defaults to a top k of three, the catalogue default, when none is supplied. |
| `UsesTheModelSuppliedMaxBitesOverTheConfiguredTopKAsync`       | Fact | Uses the model supplied max bites over the configured top k.                |
| `ClampsAModelSuppliedMaxBitesAboveTheCeilingAsync`             | Fact | Clamps a model supplied max bites above the ceiling.                        |
| `ClampsAModelSuppliedMaxBitesBelowOneAsync`                    | Fact | Clamps a model supplied max bites below one.                                |
| `FreshBitesStillComeBackInFullAlongsideTheNamedRepeatsAsync`   | Fact | Fresh bites still come back in full alongside the named repeats.            |
| `CandidatesAreForwardedToTheSearchToBeRerankedAsync`           | Fact | Candidates are forwarded to the search to be reranked.                      |
| `CandidatesAreClampedToTheCeilingWhateverTheModelAsksForAsync` | Fact | Candidates are clamped to the ceiling whatever the model asks for.          |
| `UnsetCandidatesDefersToTheDeploymentDefaultAsync`             | Fact | Unset candidates defers to the deployment default.                          |
| `MaxBitesStillCapsWhatComesBackAtEightAsync`                   | Fact | Max bites still caps what comes back at eight.                              |

### RenderChartToolTests

`Jube.Test.AskJooby.RenderChartToolTests` — 23 tests. Category: AskJooby.

| Test                                                                        | Kind   | Verifies                                                                             |
|-----------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------|
| `RenderChartNeverReturnsTheChartItselfOnlyThatItWasDrawnAsync`              | Fact   | Render chart never returns the chart itself only that it was drawn.                  |
| `RenderChartPutsRealSvgOntoTheReplyAsAnAttachmentAsync`                     | Fact   | Render chart puts real svg onto the reply as an attachment.                          |
| `RenderChartDrawsSeveralSeriesWhenGivenSeveralValueColumnsAsync`            | Fact   | Render chart draws several series when given several value columns.                  |
| `RenderChartReportsAMissingPointerRatherThanThrowingAsync`                  | Fact   | Render chart reports a missing pointer rather than throwing.                         |
| `RenderChartNamesTheRealColumnsWhenGivenOneThatDoesNotExistAsync`           | Fact   | Render chart names the real columns when given one that does not exist.              |
| `RenderChartListsTheTypesItKnowsWhenGivenOneItDoesNotAsync`                 | Fact   | Render chart lists the types it knows when given one it does not.                    |
| `RenderChartRefusesAColumnThatHoldsNothingNumericAsync`                     | Fact   | Render chart refuses a column that holds nothing numeric.                            |
| `EveryCategoricalChartTypeTheToolAdvertisesActuallyDrawsAsync`              | Theory | Every categorical chart type the tool advertises actually draws.                     |
| `ScatterPlotsOneNumericColumnAgainstAnotherAsync`                           | Fact   | Scatter plots one numeric column against another.                                    |
| `RenderChartRefusesATableTooLargeToReadAsAChartAsync`                       | Fact   | Render chart refuses a table too large to read as a chart.                           |
| `TheRendererAdvertisesExactlyTheTypesTheToolDescriptionNames`               | Fact   | The renderer advertises exactly the types the tool description names.                |
| `EveryKindBeyondTheOriginalEightIsDrawnFromACachedTableAsync`               | Theory | Every kind beyond the original eight is drawn from a cached table.                   |
| `ACountryMapIsDrawnFromCountryAndValueRolesAsync`                           | Fact   | A country map is drawn from country and value roles.                                 |
| `AChartTypeIsMatchedWhateverItsSpacingOrCaseAsync`                          | Theory | A chart type is matched whatever its spacing or case.                                |
| `WithNoRolesTheCategoryAndValueColumnsAreUsedInOrderAndTheRestIgnoredAsync` | Fact   | With no roles the category and value columns are used in order and the rest ignored. |
| `ABadRolesArgumentIsRefusedWithAReasonTheModelCanActOnAsync`                | Theory | A bad roles argument is refused with a reason the model can act on.                  |
| `AKindThatCannotBeSatisfiedNamesTheMissingRoleAsync`                        | Fact   | A kind that cannot be satisfied names the missing role.                              |
| `ATypeThatDoesNotExistListsTheRealOnesIncludingTheNewKindsAsync`            | Fact   | A type that does not exist lists the real ones including the new kinds.              |
| `AHistogramNeedsNoCategoryColumnBecauseItLabelsItsOwnAxisAsync`             | Fact   | A histogram needs no category column because it labels its own axis.                 |
| `AHistogramBinsTheRawValuesRatherThanDrawingOneMarkPerRow`                  | Fact   | A histogram bins the raw values rather than drawing one mark per row.                |
| `ABinCountIsHonouredBecauseAThresholdHasToLandOnAnEdge`                     | Fact   | A bin count is honoured because a threshold has to land on an edge.                  |
| `AnOrdinaryChartStillDemandsItsCategoryColumn`                              | Fact   | An ordinary chart still demands its category column.                                 |
| `TheRendererDrawsWithInlineStylesSoAnImageTagCanShowIt`                     | Fact   | The renderer draws with inline styles so an image tag can show it.                   |

### RepeatedToolLedgerTests

`Jube.Test.AskJooby.RepeatedToolLedgerTests` — 11 tests. Category: AskJooby.

| Test                                                                                | Kind | Verifies                                                                                       |
|-------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `TheSameReadWithTheSameArgumentsIsAnsweredFromTheFirstOne`                          | Fact | The same read with the same arguments is answered from the first one.                          |
| `DifferentArgumentsAreADifferentQuestionAndRunAgain`                                | Fact | Different arguments are a different question and run again.                                    |
| `ALiveReadingIsNeverRepeatedBecauseAskingTwiceMayBeThePoint`                        | Fact | A live reading is never repeated because asking twice may be the point.                        |
| `AWriteIsNeverRepeatedHoweverIdenticalTheArgumentsAre`                              | Fact | A write is never repeated however identical the arguments are.                                 |
| `RememberingAnUnrepeatableToolIsIgnoredRatherThanStored`                            | Fact | Remembering an unrepeatable tool is ignored rather than stored.                                |
| `TheSearchesThatWentNowhereAreTheOnesWorthNotRepeating`                             | Fact | The searches that went nowhere are the ones worth not repeating.                               |
| `ARepeatableToolIsAnnouncedOnceAcrossTheWholeTurnHoweverManyAgentsAskForIt`         | Fact | A repeatable tool is announced once across the whole turn however many agents ask for it.      |
| `TheSameToolAskedADifferentQuestionIsStillAnnounced`                                | Fact | The same tool asked a different question is still announced.                                   |
| `AToolThatIsNotRepeatableIsAlwaysAnnounced`                                         | Fact | A tool that is not repeatable is always announced.                                             |
| `TheSameAgentAskingAThirdTimeIsToldToAnswerInsteadOfBeingHandedTheResultAgainAsync` | Fact | The same agent asking a third time is told to answer instead of being handed the result again. |
| `AnotherAgentAskingTheSameThingStillGetsTheResultAsync`                             | Fact | Another agent asking the same thing still gets the result.                                     |

### ReplyDraftTests

`Jube.Test.AskJooby.ReplyDraftTests` — 6 tests. Category: AskJooby.

| Test                                                               | Kind | Verifies                                                                         |
|--------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `NarrationWrittenBeforeAToolCallIsNotPartOfTheAnswer`              | Fact | Narration written before a tool call is not part of the answer.                  |
| `FilingAMemoryAfterTheAnswerDoesNotDiscardTheAnswer`               | Fact | Filing a memory after the answer does not discard the answer.                    |
| `AnAnswerDiscardedByAToolCallIsRecoveredWhenOnlyASignOffFollowsIt` | Fact | An answer discarded by a tool call is recovered when only a sign off follows it. |
| `AForwardedJoobriksActivityNeverTruncatesTheAnswerBeingWritten`    | Fact | A forwarded joobriks activity never truncates the answer being written.          |
| `ThinkingAndThoughtLeaveTheAnswerAlone`                            | Fact | Thinking and thought leave the answer alone.                                     |
| `AnAnswerWithNoToolCallAtAllSurvivesWhole`                         | Fact | An answer with no tool call at all survives whole.                               |

### RerankingToggleTests

`Jube.Test.AskJooby.RerankingToggleTests` — 3 tests. Category: AskJooby.

| Test                                            | Kind | Verifies                                                  |
|-------------------------------------------------|------|-----------------------------------------------------------|
| `RerankingIsOnByDefaultSoAnOperatorHasToOptOut` | Fact | Reranking is on by default so an operator has to opt out. |
| `SettingTheFlagToFalseTurnsRerankingOff`        | Fact | Setting the flag to false turns reranking off.            |
| `OnlyTheLiteralFalseTurnsRerankingOff`          | Fact | Only the literal false turns reranking off.               |

### ResponseReviserTests

`Jube.Test.AskJooby.ResponseReviserTests` — 5 tests. Category: AskJooby.

| Test                                                                | Kind | Verifies                                                                      |
|---------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `BuildTaskIncludesTheQuestionDraftFeedbackAndDocs`                  | Fact | Build task includes the question draft feedback and docs.                     |
| `BuildTaskTellsTheReviserToSearchRatherThanDefendTheOriginalGuess`  | Fact | Build task tells the reviser to search rather than defend the original guess. |
| `BuildTaskAsksForSeveralDifferentSearchAttemptsRatherThanOneRepeat` | Fact | Build task asks for several different search attempts rather than one repeat. |
| `BuildTaskTellsTheReviserCodeOutranksDocsOnConflict`                | Fact | Build task tells the reviser code outranks docs on conflict.                  |
| `BuildTaskNotesWhenTheOriginalHadNoDocsAtAll`                       | Fact | Build task notes when the original had no docs at all.                        |

### ResponseValidatorTests

`Jube.Test.AskJooby.ResponseValidatorTests` — 15 tests. Category: AskJooby.

| Test                                                                    | Kind | Verifies                                                                            |
|-------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `IsApprovedWhenStatusIsPassed`                                          | Fact | Is approved when status is passed.                                                  |
| `TrimsAndIgnoresCaseWhenMatchingPassed`                                 | Fact | Trims and ignores case when matching passed.                                        |
| `ReturnsTheReasonAsFeedbackWhenStatusIsFailed`                          | Fact | Returns the reason as feedback when status is failed.                               |
| `TreatsAnUnparseableResponseAsFailedUsingTheRawTextAsFeedback`          | Fact | Treats an unparseable response as failed using the raw text as feedback.            |
| `ParsesKindOmissionWhenTheValidatorFoundNothingEitherWay`               | Fact | Parses kind omission when the validator found nothing either way.                   |
| `ParsesKindErrorWhenABiteActivelyContradictsTheClaim`                   | Fact | Parses kind error when a bite actively contradicts the claim.                       |
| `DefaultsToErrorWhenKindIsMissingOrUnparseable`                         | Fact | Defaults to error when kind is missing or unparseable.                              |
| `ApprovedResultsHaveNoFailureKind`                                      | Fact | Approved results have no failure kind.                                              |
| `BuildTaskIncludesTheQuestionDocsAndReply`                              | Fact | Build task includes the question docs and reply.                                    |
| `BuildTaskTellsTheValidatorToSearchRatherThanTrustTheSuppliedDocsAlone` | Fact | Build task tells the validator to search rather than trust the supplied docs alone. |
| `BuildTaskFlagsEverythingAsUnconfirmedWhenNoDocsWereEverRetrieved`      | Fact | Build task flags everything as unconfirmed when no docs were ever retrieved.        |
| `BuildTaskTellsTheValidatorCodeOutranksDocsOnConflict`                  | Fact | Build task tells the validator code outranks docs on conflict.                      |
| `BuildTaskAsksForAKindFieldDistinguishingOmissionFromError`             | Fact | Build task asks for a kind field distinguishing omission from error.                |
| `BuildTaskTellsTheValidatorNotToKeepRephrasingTheSameSearch`            | Fact | Build task tells the validator not to keep rephrasing the same search.              |
| `TheCheckerIsToldThatOnlyAListedCallCanHaveDoneSomething`               | Theory| The check is told a claimed action needs a tool call behind it.                     |

### RetrievedBiteLedgerTests

`Jube.Test.AskJooby.RetrievedBiteLedgerTests` — 5 tests. Category: Unit.

| Test                                                                  | Kind | Verifies                                                                     |
|-----------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `ASecondAgentIsGivenTheBiteInFullRatherThanTheSuppressionNoticeAsync` | Fact | A second agent is given the bite in full rather than the suppression notice. |
| `TheSameAgentAskingTwiceIsToldToScrollUpRatherThanSentItAgainAsync`   | Fact | The same agent asking twice is told to scroll up rather than sent it again.  |
| `TheSearchAllowanceIsSpentByTheTurnAndNotByEachAgentSeparately`       | Fact | The search allowance is spent by the turn and not by each agent separately.  |
| `WhetherTheTurnRetrievedAnythingIsAnsweredAcrossEveryAgentInIt`       | Fact | Whether the turn retrieved anything is answered across every agent in it.    |
| `AnAgentWithNoIdentityFallsBackToTheOneUnattributedBucket`            | Fact | An agent with no identity falls back to the one unattributed bucket.         |

### RoutingRulesCoverageTests

`Jube.Test.AskJooby.RoutingRulesCoverageTests` — 6 tests. Category: Unit.

| Test                                                                                      | Kind | Verifies                                                                                                                                                                                                                                                       |
|-------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryDomainIsReachableFromRouting`                                                       | Fact | Every domain is reachable from routing.                                                                                                                                                                                                                        |
| `EveryRoutingRuleNamesAnAgentThatActuallyExists`                                          | Fact | Every routing rule names an agent that actually exists.                                                                                                                                                                                                        |
| `EveryRoutingRuleCarriesExemplarsAndADescriptionForTheStagesThatUseThem`                  | Fact | Every routing rule carries exemplars and a description for the stages that use them.                                                                                                                                                                           |
| `RoutingIsOfferedPerDomainRatherThanPerLeaf`                                              | Fact | Routing is offered per domain rather than per leaf.                                                                                                                                                                                                            |
| `ProcessQuestionsRouteToTheDomainThatOwnsTheProcessAgentsAndNotToPlatformOps`             | Fact | The process agents sit under the case workflow domain, whose routing rule carries process exemplars and a description claiming processes, instances and tasks, while platform ops carries none and disclaims the process engine.                               |
| `ArithmeticOverFiguresStatedInTheQuestionRoutesToTheCalculationDeskAndNotToTheGeneralist` | Fact | The calculation desk routing rule claims arithmetic over figures stated in the question, whatever they are called, tells the router never to choose the generalist for it, and carries exemplars of subtraction, addition and a shortfall against a threshold. |

### RoutingTierAndHandBackTests

`Jube.Test.AskJooby.RoutingTierAndHandBackTests` — 16 tests. Category: Unit.

| Test                                                                                      | Kind | Verifies                                                                                                 |
|-------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------|
| `ARoutingTierKeepsFreeFormSqlAsTheSameUniversalFallbackEveryAgentHolds`                   | Fact | A routing tier keeps free form sql as the same universal fallback every agent holds.                     |
| `TheVisualisationDefinitionRoutingTierCanFallBackToSqlRatherThanFabricateAHandBackTarget` | Fact | The visualisation definition routing tier can fall back to sql rather than fabricate a hand back target. |
| `ARoutingTierKeepsTheCachedResultReadersSoItCanReadWhatItsJoobriksProduced`               | Fact | A routing tier keeps the cached result readers so it can read what its joobriks produced.                |
| `ALeafKeepsFreeFormSqlBecauseAnAggregateAcrossSlicesIsARealNeed`                          | Fact | A leaf keeps free form sql because an aggregate across slices is a real need.                            |
| `EveryAgentWithoutOperationsOfItsOwnIsTreatedAsARoutingTier`                              | Fact | Every agent without operations of its own is treated as a routing tier.                                  |
| `HandBackIsOfferedOnlyWhereSomeoneIsWaitingOnTheAnswer`                                   | Fact | Hand back is offered only where someone is waiting on the answer.                                        |
| `HandBackRecordsWhatIsNeededAndWhoOwnsIt`                                                 | Fact | Hand back records what is needed and who owns it.                                                        |
| `AnUnnamedOwnerIsCarriedAsUnknownRatherThanAsAnEmptyString`                               | Fact | An unnamed owner is carried as unknown rather than as an empty string.                                   |
| `AFabricatedOwningAgentNameIsDroppedRatherThanPassedOn`                                   | Fact | A fabricated owning agent name is dropped rather than passed on.                                         |
| `ARealAgentNameStillPassesEvenWhenItIsNotTheRightOneForThisQuestion`                      | Fact | A real agent name still passes even when it is not the right one for this question.                      |
| `TheFirstHandBackWins`                                                                    | Fact | The first hand back wins.                                                                                |
| `ARoutingTierHoldsTheReadsOfItsDelegatesButNeverTheirWrites`                              | Fact | A routing tier holds the reads of its delegates but never their writes.                                  |
| `AWorkerIsNotHandedAWriteThroughTheTierEvenWhenItsDelegateHoldsOne`                       | Fact | A worker is not handed a write through the tier even when its delegate holds one.                        |
| `StaticGraphAndFieldLookupsAreAnsweredOncePerTurn`                                        | Fact | Static graph and field lookups are answered once per turn.                                               |
| `TheWorkerIsNeverToldItHoldsNoSql`                                                        | Fact | The worker is never told it holds no sql.                                                                |
| `EveryLeafIsAHierarchyAgentThatCannotDelegateExceptToTheSharedWebResearchSpecialist`      | Fact | Every leaf is a hierarchy agent that cannot delegate except to the shared web research specialist.       |

### RuleExtensionCatalogueTests

`Jube.Test.AskJooby.RuleExtensionCatalogueTests` — 8 tests. Category: Unit.

| Test                                                                             | Kind | Verifies                                                                                       |
|----------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `TheCatalogueFindsTheWholeExtensionSurfaceAndNotAHandfulOfIt`                    | Fact | The catalogue finds the whole extension surface and not a handful of it.                       |
| `EverySignatureIsRenderedInVisualBasicAndNotInTheLanguageItWasWrittenIn`         | Fact | Every signature is rendered in visual basic and not in the language it was written in.         |
| `AParameterlessExtensionRendersAsTheCallARuleActuallyWrites`                     | Fact | A parameterless extension renders as the call a rule actually writes.                          |
| `AParamArrayIsAdvertisedAsOneRatherThanAsAnArrayArgument`                        | Fact | A param array is advertised as one rather than as an array argument.                           |
| `TheEvalMechanismIsNotOfferedAsSomethingToCall`                                  | Fact | The eval mechanism is not offered as something to call.                                        |
| `EveryAgentGivenTheseToolsIsOneThatActuallyWritesAFragment`                      | Fact | Every agent given these tools is one that actually writes a fragment.                          |
| `WhatTheModelActuallyReceivesIsTheVisualBasicDeclarationAndNotTheSameThingTwice` | Fact | What the model actually receives is the visual basic declaration and not the same thing twice. |
| `EveryToolNameBindsToARealMethodOnTheToolClass`                                  | Fact | Every tool name binds to a real method on the tool class.                                      |

### RuleExtensionChainValidatorTests

`Jube.Test.AskJooby.RuleExtensionChainValidatorTests` — 8 tests. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                           |
|------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `AWellFormedChainResolvesAndCarriesTheTypeThroughIt`                   | Fact | A well formed chain resolves and carries the type through it.                      |
| `AMisspeltCallIsReportedRatherThanAbsorbedIntoTheThingBeingOperatedOn` | Fact | A misspelt call is reported rather than absorbed into the thing being operated on. |
| `AMethodCalledOnTheWrongTypeSaysWhichTypeItDoesLiveOn`                 | Fact | A method called on the wrong type says which type it does live on.                 |
| `TheWrongNumberOfArgumentsIsAnsweredWithTheShapesThatDoExist`          | Fact | The wrong number of arguments is answered with the shapes that do exist.           |
| `AnOptionalArgumentMayBeOmittedAndAParamArrayMayBeRepeated`            | Fact | An optional argument may be omitted and a param array may be repeated.             |
| `ADecimalPointInsideAnArgumentIsNotMistakenForALinkInTheChain`         | Fact | A decimal point inside an argument is not mistaken for a link in the chain.        |
| `AQuotedDotIsNotMistakenForALinkEither`                                | Fact | A quoted dot is not mistaken for a link either.                                    |
| `AnExpressionNamingNothingAtAllSaysSoRatherThanPassing`                | Fact | An expression naming nothing at all says so rather than passing.                   |

### RuleTaxonomyWorkflowCoverageTests

`Jube.Test.AskJooby.RuleTaxonomyWorkflowCoverageTests` — 12 tests. Category: Unit.

| Test                                                                | Kind | Verifies                                                                      |
|---------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `EveryDocumentedTaxonomyTypeHasAWorkflowAndNothingElseDoes`         | Fact | Every documented taxonomy type has a workflow and nothing else does.          |
| `EveryWorkflowKeepsTheTitleTheTaxonomyGaveIt`                       | Fact | Every workflow keeps the title the taxonomy gave it.                          |
| `EveryWorkflowCarriesEnoughSemanticsToBeChosenWithoutTheePasture`   | Fact | Every workflow carries enough semantics to be chosen without thee pasture.    |
| `EveryRuleTaxonomyNodeIsPerformableByAnAgent`                       | Fact | Every rule taxonomy node is performable by an agent.                          |
| `EveryWorkflowIdAndNodeIdIsUnique`                                  | Fact | Every workflow id and node id is unique.                                      |
| `NoNodeRequiresAnArtefactThatNoEarlierNodeProduces`                 | Fact | No node requires an artefact that no earlier node produces.                   |
| `EveryWorkflowLooksForSomethingItCouldReuseBeforeItCreatesAnything` | Fact | Every workflow looks for something it could reuse before it creates anything. |
| `EveryWorkflowEndsBySynchronisingAndCheckingTheFragmentCompiled`    | Fact | Every workflow ends by synchronising and checking the fragment compiled.      |
| `EveryNodeIsOwnedByAnAgentThatExists`                               | Fact | Every node is owned by an agent that exists.                                  |
| `EveryNodeIsOwnedByAnAgentThatActuallyHoldsTheToolsItNames`         | Fact | Every node is owned by an agent that actually holds the tools it names.       |
| `EveryNodeNamesCataloguedToolsThatActuallyExist`                    | Fact | Every node names catalogued tools that actually exist.                        |
| `TheTwoTypesWhoseOrderingIsOppositeBothSaySoOnTheWorkflow`          | Fact | The two types whose ordering is opposite both say so on the workflow.         |

### RunScriptToolTests

`Jube.Test.AskJooby.RunScriptToolTests` — 6 tests. Category: AskJooby.

| Test                                                       | Kind | Verifies                                                     |
|------------------------------------------------------------|------|--------------------------------------------------------------|
| `CheckRServerHealthReportsStatusAndScriptRulesAsync`       | Fact | Check r server health reports status and script rules.       |
| `ListRPackagesReportsEachPackageAsync`                     | Fact | List r packages reports each package.                        |
| `ValidateRScriptReportsErrorsWhenNotOkAsync`               | Fact | Validate r script reports errors when not ok.                |
| `RunScriptReportsConsoleOutputOnSuccessAsync`              | Fact | Run script reports console output on success.                |
| `RunScriptReportsTheErrorOnFailureAsync`                   | Fact | Run script reports the error on failure.                     |
| `RunScriptReturnsAFriendlyRejectionInsteadOfThrowingAsync` | Fact | Run script returns a friendly rejection instead of throwing. |

### RunSqlQueryToolTests

`Jube.Test.AskJooby.RunSqlQueryToolTests` — 5 tests. Category: AskJooby.

| Test                                                                                   | Kind | Verifies                                                                                        |
|----------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------|
| `RunSqlQueryReturnsAPointerAndAPreviewOnSuccessAsync`                                  | Fact | Run sql query returns a pointer and a preview on success.                                       |
| `RunSqlQueryReturnsAFriendlyRejectionInsteadOfThrowingAsync`                           | Fact | Run sql query returns a friendly rejection instead of throwing.                                 |
| `RunSqlQueryHandlesAnEmptyResultSetAsync`                                              | Fact | Run sql query handles an empty result set.                                                      |
| `RunSqlQueryDoesNotStoreAnythingWhenTheQueryIsRejectedAsync`                           | Fact | Run sql query does not store anything when the query is rejected.                               |
| `RunSqlQueryPassesDatabaseRowsThroughAsTheyAreAsync` | Fact | Database rows are not screened on the way out. |

### SearchAskJoobyRagChunkQueryTests

`Jube.Test.AskJooby.SearchAskJoobyRagChunkQueryTests` — 5 tests. Category: AskJooby. Collection: Database.

| Test                                                                                       | Kind | Verifies                                                                                             |
|--------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `KeywordOnlySearchMatchesAChunkThatOnlyContainsOneOfSeveralQueryTermsAsync`                | Fact | Keyword only search matches a chunk that only contains one of several query terms.                   |
| `KeywordOnlySearchStillHonoursTheMinScoreFloorAsync`                                       | Fact | Keyword only search still honours the min score floor.                                               |
| `HybridSearchDoesNotApplyTheMinScoreFloorToTheFusedRankScoreAsync`                         | Fact | Hybrid search does not apply the min score floor to the fused rank score.                            |
| `TheDomainRetrieverLiftsAChunkOfTheSearchingDomainAboveAnEquallyScoredChunkOfAnotherAsync` | Fact | The domain retriever lifts a chunk of the searching domain above an equally scored chunk of another. |
| `WithNoDomainTheDomainRetrieverAddsNothingAndBothChunksAreFoundAsync`                      | Fact | With no domain the domain retriever adds nothing and both chunks are found.                          |

### SnapshotOnWriteAiFunctionTests

`Jube.Test.AskJooby.SnapshotOnWriteAiFunctionTests` — 5 tests. Category: Unit.

| Test                                                        | Kind | Verifies                                                         |
|-------------------------------------------------------------|------|------------------------------------------------------------------|
| `ASnapshotIsTakenBeforeTheChangeRunsAsync`                  | Fact | A snapshot is taken before the change runs.                      |
| `EveryChangeGetsItsOwnRestorePointRatherThanOnePerRunAsync` | Fact | Every change gets its own restore point rather than one per run. |
| `TheChangeDoesNotRunIfItsRestorePointCouldNotBeTakenAsync`  | Fact | The change does not run if its restore point could not be taken. |
| `TheRestorePointIsAnnouncedWithTheIdNeededToUseItAsync`     | Fact | The restore point is announced with the id needed to use it.     |
| `AToolWithNoChannelStillRunsAndStillSnapshotsAsync`         | Fact | A tool with no channel still runs and still snapshots.           |

### SpawnAgentToolTests

`Jube.Test.AskJooby.SpawnAgentToolTests` — 19 tests. Category: AskJooby.

| Test                                                                               | Kind | Verifies                                                                                      |
|------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `SpawnAgentIsRefusedWhenThePlanHasNoStepForTheSpecialistsStableAsync`              | Fact | Spawn agent is refused when the plan has no step for the specialists stable.                  |
| `AStableIsRefusedAFanOutUntilItHasItsOwnPlanAsync`                                 | Fact | A stable is refused a fan out until it has its own plan.                                      |
| `SpawnAgentThrowsWhenTheCallerLacksThePermissionForTheRequestedSpecialistAsync`    | Fact | Spawn agent throws when the caller lacks the permission for the requested specialist.         |
| `SpawnAgentThrowsForAnUnknownAgentTypeAsync`                                       | Fact | Spawn agent throws for an unknown agent type.                                                 |
| `SpawnAgentDelegatesToAPermittedSpecialistAndReturnsItsFinalAnswerAsync`           | Fact | Spawn agent delegates to a permitted specialist and returns its final answer.                 |
| `SpawnAgentTellsTheCallerToSpeakUpWhenAHandBackLeavesNowhereFurtherToRouteItAsync` | Fact | Spawn agent tells the caller to speak up when a hand back leaves nowhere further to route it. |
| `SpawnAgentForwardsTheSpawnedJoobriksOwnStepsLiveLabelledWithItsAgentTypeAsync`    | Fact | Spawn agent forwards the spawned joobriks own steps live labelled with its agent type.        |
| `SpawnAgentForwardsTheSpawnedJoobriksOwnReasoningLabelledWithItsAgentTypeAsync`    | Fact | Spawn agent forwards the spawned joobriks own reasoning labelled with its agent type.         |
| `SpawnAgentAnnouncesTheAgentItIsPickingUpBeforeItStartsWorkingAsync`               | Fact | Spawn agent announces the agent it is picking up before it starts working.                    |
| `SpawnAgentsThrowsForFewerThanTwoSubTasksAsync`                                    | Fact | Spawn agents throws for fewer than two sub tasks.                                             |
| `SpawnAgentsThrowsWhenExceedingMaxFanOutAsync`                                     | Fact | Spawn agents throws when exceeding max fan out.                                               |
| `SpawnAgentsRunsIndependentSubTasksConcurrentlyAndLabelsEachWithAnOrdinalAsync`    | Fact | Spawn agents runs independent sub tasks concurrently and labels each with an ordinal.         |
| `ACutOffChildIsRecordedAsCancelledRatherThanLeftRunningAsync`                      | Fact | A cut off child is recorded as cancelled rather than left running.                            |
| `ASingleHandoverNeedsNoPlanButIsCountedAsUnplannedAsync`                           | Fact | A single handover needs no plan but is counted as unplanned.                                  |
| `GeneralCannotJumpStraightToASpecialistOutsideItsOwnStablesAsync`                  | Fact | General cannot jump straight to a specialist outside its own stables.                         |
| `GeneralCanStillReachOneOfItsOwnDeclaredStablesAsync`                              | Fact | General can still reach one of its own declared stables.                                      |
| `SpawnAgentsAcrossTwoStablesIsRefusedUntilAPlanExistsAsync`                        | Fact | Spawn agents across two stables is refused until a plan exists.                               |
| `SpawnAgentIsRefusedWhenTheTurnHasNoLedgerAtAllAsync`                              | Fact | Spawn agent is refused when the turn has no ledger at all.                                    |
| `ANestedJoobrikIsNotAskedToPlanAgainAsync`                                         | Fact | A nested joobrik is not asked to plan again.                                                  |

### SpawnAgentsConcurrencyDbTests

`Jube.Test.AskJooby.SpawnAgentsConcurrencyDbTests` — 1 test. Category: AskJooby. Collection: Database.

| Test                                                                  | Kind | Verifies                                                                 |
|-----------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `SpawnAgentsRunningConcurrentlyDoesNotRaceTheDatabaseConnectionAsync` | Fact | Spawn agents running concurrently does not race the database connection. |

### SqlPreFlightToolTests

`Jube.Test.AskJooby.SqlPreFlightToolTests` — 9 tests. Category: AskJooby.

| Test                                                                    | Kind | Verifies                                                                     |
|-------------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `ValidateSqlQueryReportsTheDatabaseErrorRatherThanAGenericFailureAsync` | Fact | Validate sql query reports the database error rather than a generic failure. |
| `ValidateSqlQuerySaysNothingAboutCostWhenTheStatementIsValidAsync`      | Fact | Validate sql query says nothing about cost when the statement is valid.      |
| `ExplainSqlQueryNamesTheRelationsScannedSequentiallyAsync`              | Fact | Explain sql query names the relations scanned sequentially.                  |
| `InspectTableStatisticsWarnsWhenTheTableIsLargeAsync`                   | Fact | Inspect table statistics warns when the table is large.                      |
| `InspectTableStatisticsStaysQuietForASmallTableAsync`                   | Fact | Inspect table statistics stays quiet for a small table.                      |
| `AnalyseQueryHistoryFallsThroughToExplainWhenNothingWasRecordedAsync`   | Fact | Analyse query history falls through to explain when nothing was recorded.    |
| `AnalyseQueryHistoryCallsOutSkewWhenTheWorstCaseDwarfsTheAverageAsync`  | Fact | Analyse query history calls out skew when the worst case dwarfs the average. |
| `AnalyseQueryHistoryCallsOutDiskReadingAndWideReturnsTogetherAsync`     | Fact | Analyse query history calls out disk reading and wide returns together.      |
| `AnalyseQueryHistoryStaysQuietOnABusyButWellBehavedShapeAsync`          | Fact | Analyse query history stays quiet on a busy but well behaved shape.          |

### SubStreamLeaseTests

`Jube.Test.AskJooby.SubStreamLeaseTests` — 2 tests. Category: Unit.

The lease that owns the stream of a sub-agent run.

| Test                                               | Kind   | Verifies                                                                                                                       |
|----------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------|
| `AStreamWithNoMoveInFlightClosesAtOnceAsync`       | Fact   | A stream with no move in flight is closed before the lease disposal returns, and the run is not marked abandoned.              |
| `AnAbandonedStreamClosesOnlyAfterItsMoveHasEndedAsync` | Theory | A stream abandoned mid move is closed only after that move has ended, whether it completes or fails.                       |

### SubScopeLeaseTests

`Jube.Test.AskJooby.SubScopeLeaseTests` — 2 tests. Category: Unit.

The lease that owns the isolated scope of a sub-agent run.

| Test                                                       | Kind | Verifies                                                                                                                  |
|------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------|
| `AnAbandonedRunKeepsItsScopeUntilTheStreamHasDrainedAsync` | Fact | Disposing the lease of an abandoned run returns at once and closes the scope only after the abandoned stream has drained. |
| `ARunThatWasNotAbandonedClosesItsScopeAtOnceAsync`         | Fact | A run that was not abandoned has its scope closed before the lease disposal returns.                                      |

### SurfacedFailureAiFunctionTests

`Jube.Test.AskJooby.SurfacedFailureAiFunctionTests` — 4 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                             |
|---------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `TheServicesOwnValidationMessageReachesTheModelRatherThanAGenericFailureAsync`  | Fact | The services own validation message reaches the model rather than a generic failure. |
| `TheInnermostMessageIsTakenBecauseAWrappedOneSaysNothingUsefulAsync`            | Fact | The innermost message is taken because a wrapped one says nothing useful.            |
| `CancellationStillPropagatesBecauseSomethingDeliberatelyAskedTheRunToStopAsync` | Fact | Cancellation still propagates because something deliberately asked the run to stop.  |
| `AToolThatSucceedsIsPassedStraightThroughUntouchedAsync`                        | Fact | A tool that succeeds is passed straight through untouched.                           |

### TavilyWebSearchClientTests

`Jube.Test.AskJooby.TavilyWebSearchClientTests` — 12 tests. Category: AskJooby.

| Test                                                               | Kind   | Verifies                                                                 |
|--------------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `SendsTheApiKeyAsABearerTokenAsync`                                | Fact   | Sends the api key as a bearer token.                                     |
| `MapsSearchDepthOntoTheProviderOwnStringAsync`                     | Theory | Maps search depth onto the provider own string.                          |
| `MapsAnswerModeOntoTheProviderOwnIncludeAnswerValueAsync`          | Theory | Maps answer mode onto the provider own include answer value.             |
| `MapsRawContentModeOntoTheProviderOwnIncludeRawContentValueAsync`  | Theory | Maps raw content mode onto the provider own include raw content value.   |
| `SendsTheQueryAndMaxResultsAsync`                                  | Fact   | Sends the query and max results.                                         |
| `ParsesTheAnswerAndResultsAsync`                                   | Fact   | Parses the answer and results.                                           |
| `ARegularResultWithNoRawContentFieldLeavesItNullAsync`             | Fact   | A regular result with no raw content field leaves it null.               |
| `CarriesTheRawResponseVerbatimAsync`                               | Fact   | Carries the raw response verbatim.                                       |
| `MissingAnswerAndEmptyResultsParseCleanlyAsync`                    | Fact   | Missing answer and empty results parse cleanly.                          |
| `ThrowsWithTheStatusCodeAndBodyWhenTheProviderAnswersAnErrorAsync` | Fact   | Throws with the status code and body when the provider answers an error. |
| `RecordsTheCallAgainstTheGivenRunWhenARecorderIsSuppliedAsync`     | Fact   | Records the call against the given run when a recorder is supplied.      |
| `RecordsNothingWhenNoRecorderIsSuppliedAsync`                      | Fact   | Records nothing when no recorder is supplied.                            |

### ThinkingEffortLadderTests

`Jube.Test.AskJooby.ThinkingEffortLadderTests` — 3 tests. Category: AskJooby.

| Test                                                                | Kind | Verifies                                                                       |
|---------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `TheCheckSitsAtTheCheapestBandRatherThanInheritingAProviderDefault` | Fact | The check sits at the cheapest band rather than inheriting a provider default. |
| `TheShortUtilityCallsDoNotReasonAtAllByDefault`                     | Fact | The short utility calls do not reason at all by default.                       |
| `EveryModelRoleCarriesItsOwnSwitchRatherThanInheritingAnother`      | Fact | Every model role carries its own switch rather than inheriting another.        |

### ThinkingDialectsTests

`Jube.Test.AskJooby.ThinkingDialectsTests` — 4 tests. Category: AskJooby.

| Test                                                                                 | Kind   | Verifies                                                                                            |
|--------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `EachIdResolvesToItsDialect`                                                         | Theory | Each id resolves to its dialect.                                                                    |
| `ZeroMeansTheSameAsTheChatModel`                                                     | Fact   | Zero means the same as the chat model.                                                              |
| `AnUnsetValidatorDialectFollowsTheChatModel`                                         | Fact   | An unset validator dialect follows the chat model.                                                  |
| `TheChatDefaultIsOpenRouterReasoningSoReasoningCanBeSwitchedOffOnTheShippedEndpoint` | Fact   | The chat default is open router reasoning so reasoning can be switched off on the shipped endpoint. |

### ReasoningDeltaTests

`Jube.Test.AskJooby.ReasoningDeltaTests` — 6 tests. Category: AskJooby.

| Test                                                  | Kind | Verifies                                                      |
|-------------------------------------------------------|------|---------------------------------------------------------------|
| `ReasoningContentIsRead`                              | Fact | Reasoning content is read.                                    |
| `TheReasoningFieldIsReadWhenReasoningContentIsAbsent` | Fact | The reasoning field is read when reasoning content is absent. |
| `ReasoningContentWinsWhenBothArePresent`              | Fact | Reasoning content wins when both are present.                 |
| `NeitherFieldMeansNoReasoning`                        | Fact | Neither field means no reasoning.                             |
| `EmptyReasoningIsNotReasoning`                        | Fact | Empty reasoning is not reasoning.                             |
| `ReasoningSurfacedAsContentByTheInlineSplitterIsRead` | Fact | Reasoning surfaced as content by the inline splitter is read. |

### InlineThinkSplitterTests

`Jube.Test.AskJooby.InlineThinkSplitterTests` — 11 tests. Category: AskJooby.

| Test                                            | Kind | Verifies                                                |
|-------------------------------------------------|------|---------------------------------------------------------|
| `AWholeTagInOneDeltaIsSplit`                    | Fact | A whole tag in one delta is split.                      |
| `TextWithNoTagPassesThroughUntouched`           | Fact | Text with no tag passes through untouched.              |
| `ATagSplitAtEveryCharacterBoundaryIsStillSplit` | Fact | A tag split at every character boundary is still split. |
| `TheTagsArriveOneCharacterAtATime`              | Fact | The tags arrive one character at a time.                |
| `AnUnclosedTagAtTheEndOfTheStreamIsReasoning`   | Fact | An unclosed tag at the end of the stream is reasoning.  |
| `APartialTagLeftAtTheEndOfTheStreamIsContent`   | Fact | A partial tag left at the end of the stream is content. |
| `TwoBlocksAreBothSplit`                         | Fact | Two blocks are both split.                              |
| `ATagInsideACodeFenceIsStillSplit`              | Fact | A tag inside a code fence is still split.               |
| `TheTagsAreMatchedWithoutRegardToCase`          | Fact | The tags are matched without regard to case.            |
| `WhitespaceAfterTheClosingTagIsDropped`         | Fact | Whitespace after the closing tag is dropped.            |
| `IdleIsTrueOnlyOutsideATagWithNothingHeld`      | Fact | Idle is true only outside a tag with nothing held.      |

### InlineThinkChatClientTests

`Jube.Test.AskJooby.InlineThinkChatClientTests` — 6 tests. Category: AskJooby.

| Test                                                               | Kind | Verifies                                                               |
|--------------------------------------------------------------------|------|------------------------------------------------------------------------|
| `AStreamedThinkBlockBecomesReasoningAndLeavesTheContentCleanAsync` | Fact | A streamed think block becomes reasoning and leaves the content clean. |
| `AStreamWithNoTagIsPassedThroughUnchangedAsync`                    | Fact | A stream with no tag is passed through unchanged.                      |
| `ToolCallUpdatesPassThroughUntouchedAsync`                         | Fact | Tool call updates pass through untouched.                              |
| `AnUnclosedThinkBlockIsFlushedAsReasoningAtTheEndAsync`            | Fact | An unclosed think block is flushed as reasoning at the end.            |
| `ANonStreamingThinkBlockIsSplitIntoReasoningContentAsync`          | Fact | A non streaming think block is split into reasoning content.           |
| `ANonStreamingReplyWithNoTagIsReturnedAsIsAsync`                   | Fact | A non streaming reply with no tag is returned as is.                   |

### AskJoobyChatClientsTests

`Jube.Test.AskJooby.AskJoobyChatClientsTests` — 3 tests. Category: AskJooby.

| Test                                            | Kind | Verifies                                        |
|-------------------------------------------------|------|-------------------------------------------------|
| `TheChatClientIsTheQueryGuardedClient`          | Fact | The chat client is the query guarded client.    |
| `ABlankKeyBecomesThePlaceholderCredentialAsync` | Fact | A blank key becomes the placeholder credential. |
| `TheSuppliedTransportCarriesTheRequestAsync`    | Fact | The supplied transport carries the request.     |

### ThinkingOptionsTests

`Jube.Test.AskJooby.ThinkingOptionsTests` — 14 tests. Category: AskJooby.

| Test                                                                 | Kind   | Verifies                                                                       |
|----------------------------------------------------------------------|--------|--------------------------------------------------------------------------------|
| `RawOptionsDefaultsToHighWhenNoEffortIsSupplied`                     | Fact   | Raw options defaults to high when no effort is supplied.                       |
| `RawOptionsMapsTheOrdinalToTheConfirmedDeepSeekEffortWord`           | Theory | Raw options maps the ordinal to the confirmed deep seek effort word.           |
| `TurningThinkingOffSendsNoEffortAtAll`                               | Fact   | Turning thinking off sends no effort at all.                                   |
| `EveryEffortWordOfferedIsOneTheProviderWillAccept`                   | Fact   | Every effort word offered is one the provider will accept.                     |
| `RawOptionsFallsBackToHighForAnOutOfRangeOrdinal`                    | Theory | Raw options falls back to high for an out of range ordinal.                    |
| `TheReasoningEffortDialectSendsOnlyTheEffortWord`                    | Theory | The reasoning effort dialect sends only the effort word.                       |
| `TheOpenRouterDialectSendsAnEnabledFlagAndAnEffort`                  | Theory | The open router dialect sends an enabled flag and an effort.                   |
| `TheOpenRouterDialectSwitchesReasoningOffWithAFlag`                  | Fact   | The open router dialect switches reasoning off with a flag.                    |
| `TheEnableThinkingFlagDialectSendsATopLevelFlagBothWays`             | Fact   | The enable thinking flag dialect sends a top level flag both ways.             |
| `TheChatTemplateKwargsDialectSendsTheFlagInsideTheTemplateArguments` | Fact   | The chat template kwargs dialect sends the flag inside the template arguments. |
| `TheNoneDialectSendsNothingEitherWay`                                | Fact   | The none dialect sends nothing either way.                                     |
| `TheReasoningEffortDialectHasNoOffSwitch`                            | Fact   | The reasoning effort dialect has no off switch.                                |
| `TheFactoryReturnsNothingWhenThinkingIsOffAndNotToBeStated`          | Fact   | The factory returns nothing when thinking is off and not to be stated.         |
| `TheFactoryBuildsTheEnabledOrTheDisabledOptionsAsAsked`              | Fact   | The factory builds the enabled or the disabled options as asked.               |

### TokenBudgetCacheWeightingTests

`Jube.Test.AskJooby.TokenBudgetCacheWeightingTests` — 5 tests. Category: AskJooby.

| Test                                                | Kind | Verifies                                                      |
|-----------------------------------------------------|------|---------------------------------------------------------------|
| `ACachedPrefixIsChargedAtItsWeightRatherThanInFull` | Fact | A cached prefix is charged at its weight rather than in full. |
| `NothingReportedAsCachedIsStillChargedInFull`       | Fact | Nothing reported as cached is still charged in full.          |
| `AWeightOfOneChargesCachedAndUncachedAlike`         | Fact | A weight of one charges cached and uncached alike.            |
| `AReportedCacheLargerThanTheInputIsNotPriced`       | Fact | A reported cache larger than the input is not priced.         |
| `TheDiscountDelaysExhaustionRatherThanRemovingIt`   | Fact | The discount delays exhaustion rather than removing it.       |

### TokenBudgetTests

`Jube.Test.AskJooby.TokenBudgetTests` — 11 tests. Category: AskJooby.

| Test                                                                | Kind | Verifies                                                                           |
|---------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `ABudgetOfZeroIsNoBudgetAtAllRatherThanOneAlreadySpent`             | Fact | A budget of zero is no budget at all rather than one already spent.                |
| `SpendAccumulatesInputAndOutputTogetherUntilTheLimitIsReached`      | Fact | Spend accumulates input and output together until the limit is reached.            |
| `NegativeOrAbsentCountsAreIgnoredRatherThanCreditedBack`            | Fact | Negative or absent counts are ignored rather than credited back.                   |
| `ConcurrentJoobriksSpendingAtOnceAreAllCounted`                     | Fact | Concurrent joobriks spending at once are all counted.                              |
| `TheHardCeilingSitsAboveTheSoftOneSoAgentsGetAChanceToWriteUpFirst` | Fact | The hard ceiling sits above the soft one so agents get a chance to write up first. |
| `ABudgetOfZeroIsNeverOverrunEither`                                 | Fact | A budget of zero is never overrun either.                                          |
| `AnOverrunMultipleOfOneCollapsesBothThresholdsOntoTheLimit`         | Fact | An overrun multiple of one collapses both thresholds onto the limit.               |
| `AToolRunsNormallyWhileThereIsBudgetLeftAsync`                      | Fact | A tool runs normally while there is budget left.                                   |
| `AnExhaustedBudgetStopsTheToolRunningAndTellsTheModelToAnswerAsync` | Fact | An exhausted budget stops the tool running and tells the model to answer.          |
| `UsageReportedByTheProviderIsCountedAgainstTheBudgetAsync`          | Fact | Usage reported by the provider is counted against the budget.                      |
| `UsageArrivingMidStreamIsCountedTooAsync`                           | Fact | Usage arriving mid stream is counted too.                                          |

### TokenReductionTests

`Jube.Test.AskJooby.TokenReductionTests` — 7 tests. Category: Unit.

| Test                                                              | Kind | Verifies                                                                  |
|-------------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `ABiteAlreadyGivenThisTurnIsNamedRatherThanSentAgainAsync`        | Fact | A bite already given this turn is named rather than sent again.           |
| `AGenuinelyNewBiteStillComesBackInFullAsync`                      | Fact | A genuinely new bite still comes back in full.                            |
| `SearchingStopsOnceTheTurnsAllowanceIsSpentAsync`                 | Fact | Searching stops once the turns allowance is spent.                        |
| `ATurnThatRetrievedNothingIsDistinguishableFromOneThatDid`        | Fact | A turn that retrieved nothing is distinguishable from one that did.       |
| `ValidatorGroundingKeepsOneCopyOfEachBite`                        | Fact | Validator grounding keeps one copy of each bite.                          |
| `ValidatorGroundingNamesWhatItCouldNotAffordToQuote`              | Fact | Validator grounding names what it could not afford to quote.              |
| `ValidatorGroundingKeepsAnUnparseablePayloadRatherThanDroppingIt` | Fact | Validator grounding keeps an unparseable payload rather than dropping it. |

### ToolCallAndResultGuardChatClientTests

`Jube.Test.AskJooby.ToolCallAndResultGuardChatClientTests` — 26 tests. Category: AskJooby.

| Test                                                                                                           | Kind   | Verifies                                                                                                                                                   |
|----------------------------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `GetResponseAsync_passes_through_a_benign_tool_callAsync`                                                      | Fact   | Get response async passes through a benign tool call.                                                                                                      |
| `GetResponseAsync_blocks_a_tool_call_with_a_shell_command_chaining_patternAsync`                               | Fact   | Get response async blocks a tool call with a shell command chaining pattern.                                                                               |
| `GetResponseAsync_does_not_block_a_legitimate_union_select_for_the_allow_listed_sql_toolAsync`                 | Fact   | Get response async does not block a legitimate union select for the allow listed sql tool.                                                                 |
| `GetResponseAsync_does_not_block_delegation_text_mentioning_executeAsync`                                      | Fact   | Get response async does not block delegation text mentioning execute.                                                                                      |
| `GetResponseAsync_does_not_block_a_search_query_mentioning_executeAsync`                                       | Fact   | Get response async does not block a search query mentioning execute.                                                                                       |
| `GetResponseAsync_does_not_block_a_web_search_query_mentioning_executeAsync`                                   | Fact   | Get response async does not block a web search query mentioning execute.                                                                                   |
| `GetResponseAsync_still_blocks_an_execute_pattern_outside_the_declared_provenanceAsync`                        | Fact   | Get response async still blocks an execute pattern outside the declared provenance.                                                                        |
| `GetResponseAsync_does_not_block_r_source_for_the_allow_listed_validate_r_script_toolAsync`                    | Fact   | Get response async does not block r source for the allow listed validate r script tool.                                                                    |
| `GetResponseAsync_does_not_block_r_source_for_the_allow_listed_run_script_toolAsync`                           | Fact   | Get response async does not block r source for the allow listed run script tool.                                                                           |
| `GetResponseAsync_still_blocks_the_same_r_source_for_a_tool_that_is_not_allow_listedAsync`                     | Fact   | Get response async still blocks the same r source for a tool that is not allow listed.                                                                     |
| `GetResponseAsync_passes_through_AskClarifyingQuestions_own_instruction_scaffoldingAsync`                      | Fact   | Get response async passes through ask clarifying questions own instruction scaffolding.                                                                    |
| `GetResponseAsync_still_blocks_the_same_instruction_field_shape_from_an_unexempted_toolAsync`                  | Fact   | Get response async still blocks the same instruction field shape from an unexempted tool.                                                                  |
| `GetResponseAsync_passes_through_a_benign_tool_resultAsync`                                                    | Fact   | Get response async passes through a benign tool result.                                                                                                    |
| `GetResponseAsync_passes_through_a_plain_text_reply_with_no_tool_callsAsync`                                   | Fact   | Get response async passes through a plain text reply with no tool calls.                                                                                   |
| `GetStreamingResponseAsync_passes_through_a_plain_text_reply_with_no_tool_callsAsync`                          | Fact   | Get streaming response async passes through a plain text reply with no tool calls.                                                                         |
| `GetResponseAsync_still_blocks_the_same_injection_vocabulary_from_a_tool_that_is_not_exemptedAsync`            | Fact   | Get response async still blocks the same injection vocabulary from a tool that is not exempted.                                                            |
| `GetResponseAsync_does_not_block_a_SearchRag_result_quoting_AgentGuards_own_documentationAsync`                | Fact   | Get response async does not block a search rag result quoting agent guards own documentation.                                                              |
| `GetResponseAsync_blocks_an_instruction_override_hidden_in_a_tool_result_before_calling_the_inner_clientAsync` | Fact   | Get response async blocks an instruction override hidden in a tool result before calling the inner client.                                                 |
| `GetResponseAsync_still_blocks_the_same_union_pattern_for_a_tool_that_is_not_allow_listedAsync`                | Fact   | Get response async still blocks the same union pattern for a tool that is not allow listed.                                                                |
| `GetResponseAsync_screens_the_topic_of_a_reply_against_the_turns_question_or_not_at_allAsync`                  | Theory | The topic of a reply is judged against the question of the turn rather than the brief of a sub-agent, or is not judged at all when reply screening is off. |
| `Only_the_validator_skips_topic_screening_of_its_replies`                                                      | Fact   | The validator is the only agent definition that skips topic screening of its replies.                                                                      |
| `CheckAsync_judges_a_message_beside_the_reply_it_answersAsync`                                                 | Fact   | A short message is judged beside the reply it answers.                                                                                                     |
| `GetResponseAsync_passes_database_rows_carrying_an_instruction_override_to_the_modelAsync` | Fact | Database rows carrying an instruction override reach the model when their tool is unscreened. |
| `GetResponseAsync_still_blocks_the_same_text_from_a_tool_outside_the_unscreened_setAsync` | Fact | The same text from a tool outside the unscreened set is blocked. |
| `GetResponseAsync_screens_a_result_whose_call_is_not_in_the_messagesAsync` | Fact | A result whose call is not in the messages is screened. |
| `GetStreamingResponseAsync_passes_database_rows_carrying_an_instruction_override_to_the_modelAsync` | Fact | The streaming path lets unscreened database rows reach the model. |

### ToolResultProvenanceTests

`Jube.Test.AskJooby.ToolResultProvenanceTests` — 3 tests. Category: Unit.

| Test                                                             | Kind   | Verifies                                                                     |
|------------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `SkipsResultScreeningFollowsTheDeclaredProvenance`               | Theory | Each provenance value skips result screening or not, as declared.            |
| `ANewProvenanceForcesADecisionAboutScreening`                    | Fact   | There are seven provenance values, so a new one forces a screening decision. |
| `UnscreenedResultToolsHoldsOnlyTheNamesOfTheSkippingDefinitions` | Fact   | Only the names of tools whose provenance skips screening are unscreened.     |

### DataRowsSurviveTheToolResultGuardTests

`Jube.Test.AskJooby.DataRowsSurviveTheToolResultGuardTests` — 1 test. Category: AskJooby.

| Test                                                       | Kind   | Verifies                                                                                                                        |
|------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------------|
| `APoisonedRowReadBySqlReachesTheModelThroughTheAgentAsync` | Fact   | A row holding an instruction override, read by SQL through a factory built agent, reaches the model and does not stop the turn. |

### TurnActivityLedgerTests

`Jube.Test.AskJooby.TurnActivityLedgerTests` — 6 tests. Category: Unit.

| Test                                                               | Kind | Verifies                                                                       |
|--------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `AQuietTurnSaysNothingAboutReasoningAtAll`                         | Fact | A quiet turn says nothing about reasoning at all.                              |
| `AModelThatReasonsWithTheSwitchOffIsReportedRatherThanOnlyCounted` | Fact | A model that reasons with the switch off is reported rather than only counted. |
| `HandBacksAreCountedAcrossTheTurn`                                 | Fact | Hand backs are counted across the turn.                                        |
| `ATurnHasNoPlanUntilOneIsRecorded`                                 | Fact | A turn has no plan until one is recorded.                                      |
| `UnplannedHandoversAreCountedAcrossTheTurn`                        | Fact | Unplanned handovers are counted across the turn.                               |
| `AStablePlanIsKeptAgainstThatStableAndNotTheRootPlan`              | Fact | A stable plan is kept against that stable and not the root plan.               |

### TurnCostPricingTests

`Jube.Test.AskJooby.TurnCostPricingTests` — 12 tests. Category: Unit.

| Test                                                                                          | Kind | Verifies                                                                                                      |
|-----------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------|
| `PriceModelCalls_WithNoCachedTokens_ChargesAllInputAtTheFullRate`                             | Fact | Price model calls with no cached tokens charges all input at the full rate.                                   |
| `PriceModelCalls_PricesTheCachedSubsetSeparately_NotOnTopOfInputTokens`                       | Fact | Price model calls prices the cached subset separately not on top of input tokens.                             |
| `PriceModelCalls_WithNoCachedRateConfigured_FallsBackToTheFullInputRate`                      | Fact | Price model calls with no cached rate configured falls back to the full input rate.                           |
| `PriceModelCalls_SumsAcrossDifferentTimesOfDayInTheSameTurn_EachAtItsOwnBandsRate`            | Fact | Price model calls sums across different times of day in the same turn each at its own bands rate.             |
| `PriceModelCalls_WithATimeThatMatchesNoBand_ReturnsNullRatherThanAPartialFigure`              | Fact | Price model calls with a time that matches no band returns null rather than a partial figure.                 |
| `PriceModelCalls_WithABandRestrictedToWeekdays_DoesNotMatchASaturdayCall`                     | Fact | Price model calls with a band restricted to weekdays does not match a saturday call.                          |
| `PriceModelCalls_WithAMidnightWrappingBand_MatchesBothSidesOfMidnightButNotTheMiddleOfTheDay` | Fact | Price model calls with a midnight wrapping band matches both sides of midnight but not the middle of the day. |
| `PriceEmbeddingCalls_PricesByInputTokensOnly`                                                 | Fact | Price embedding calls prices by input tokens only.                                                            |
| `PriceRerankCalls_WithNoTokensCompared_FallsBackToDocumentsCompared`                          | Fact | Price rerank calls with no tokens compared falls back to documents compared.                                  |
| `PriceRerankCalls_PrefersTokensComparedWhenBothTheCallAndTheFeeHaveIt`                        | Fact | Price rerank calls prefers tokens compared when both the call and the fee have it.                            |
| `PriceRerankCalls_WithAnUnpricedModel_ReturnsNull`                                            | Fact | Price rerank calls with an unpriced model returns null.                                                       |
| `PriceRerankCalls_WithNeitherAUsableTokenCountNorADocumentRateInCommon_ReturnsNull`           | Fact | Price rerank calls with neither a usable token count nor a document rate in common returns null.              |

### TurnGovernorTests

`Jube.Test.AskJooby.TurnGovernorTests` — 14 tests. Category: AskJooby.

| Test                                                              | Kind | Verifies                                                                      |
|-------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `ATurnWellInsideEveryLimitIsLeftAlone`                            | Fact | A turn well inside every limit is left alone.                                 |
| `ReachingTheModelCallLimitIsHardAndStaysHard`                     | Fact | Reaching the model call limit is hard and stays hard.                         |
| `ApproachingALimitSteersOnceBeforeItBecomesHard`                  | Fact | Approaching a limit steers once before it becomes hard.                       |
| `ToolCallsAndSpawnsAreCountedAcrossTheWholeTurnThroughTheLedger`  | Fact | Tool calls and spawns are counted across the whole turn through the ledger.   |
| `HandingBackTooOftenEndsTheTurn`                                  | Fact | Handing back too often ends the turn.                                         |
| `TheWallClockSteersThenStopsAndReportsTimeRemaining`              | Fact | The wall clock steers then stops and reports time remaining.                  |
| `RepeatingTheSameCallSteersAtTheThresholdAndStopsOnTheNextRepeat` | Fact | Repeating the same call steers at the threshold and stops on the next repeat. |
| `DifferentArgumentsToTheSameToolAreNotALoop`                      | Fact | Different arguments to the same tool are not a loop.                          |
| `AnExhaustedTokenBudgetIsAHardStopNotAPoliteRequest`              | Fact | An exhausted token budget is a hard stop not a polite request.                |
| `TheFirstForcedReasonWinsAndIsNotOverwritten`                     | Fact | The first forced reason wins and is not overwritten.                          |
| `ALimitOfZeroSwitchesThatLimitOffRatherThanTrippingImmediately`   | Fact | A limit of zero switches that limit off rather than tripping immediately.     |
| `TheRetrievalSteerFiresOnceAndOnlyBeforeAnythingHasBeenSpawned`   | Fact | The retrieval steer fires once and only before anything has been spawned.     |
| `TheRetrievalSteerCanBeSwitchedOff`                               | Fact | The retrieval steer can be switched off.                                      |
| `CallingOnAfterEnoughEvidenceSteersOnceWithoutStopping`           | Fact | Calls after enough evidence earn one reminder and the turn goes on.           |

### TurnStopReasonParityTests

`Jube.Test.AskJooby.TurnStopReasonParityTests` — 2 tests. Category: AskJooby.

| Test                                                              | Kind | Verifies                                                                      |
|-------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `TheStoredStopReasonCodesMatchTheOnesTheGovernorEmitsNameForName` | Fact | The stored stop reason codes match the ones the governor emits name for name. |
| `EveryReasonTheGovernorCanRaiseFitsTheStoredByteColumn`           | Fact | Every reason the governor can raise fits the stored byte column.              |

### UserQueryGuardChatClientTests

`Jube.Test.AskJooby.UserQueryGuardChatClientTests` — 3 tests. Category: AskJooby.

| Test                                                             | Kind | Verifies                                                              |
|------------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `PassesThroughWhenANonEmptyUserMessageIsPresentAsync`            | Fact | Passes through when a non empty user message is present.              |
| `ThrowsBeforeCallingTheInnerClientWhenThereIsNoUserMessageAsync` | Fact | Throws before calling the inner client when there is no user message. |
| `ThrowsWhenTheOnlyUserMessageIsBlankAsync`                       | Fact | Throws when the only user message is blank.                           |

### WebSearchToolTests

`Jube.Test.AskJooby.WebSearchToolTests` — 21 tests. Category: AskJooby.

| Test                                                                         | Kind | Verifies                                                                           |
|------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `ResultStartsWithAMachineParseableCountLineAsync`                            | Fact | Result starts with a machine parseable count line.                                 |
| `ReportsNoMatchingResultsWhenNothingComesBackAsync`                          | Fact | Reports no matching results when nothing comes back.                               |
| `IncludesTheSynthesisedAnswerWhenTheProviderGivesOneAsync`                   | Fact | Includes the synthesised answer when the provider gives one.                       |
| `PassesTheConfiguredDefaultMaxResultsThroughAsync`                           | Fact | Passes the configured default max results through.                                 |
| `UsesTheModelSuppliedMaxResultsOverTheConfiguredDefaultAsync`                | Fact | Uses the model supplied max results over the configured default.                   |
| `ClampsAModelSuppliedMaxResultsAboveTheCeilingAsync`                         | Fact | Clamps a model supplied max results above the ceiling.                             |
| `ClampsAModelSuppliedMaxResultsBelowOneAsync`                                | Fact | Clamps a model supplied max results below one.                                     |
| `PassesTheConfiguredDepthAndAnswerModeThroughAsync`                          | Fact | Passes the configured depth and answer mode through.                               |
| `PassesTheConfiguredRawContentModeThroughAsync`                              | Fact | Passes the configured raw content mode through.                                    |
| `DefaultsToMarkdownRawContentWhenNoneIsConfiguredAsync`                      | Fact | Defaults to markdown raw content when none is configured.                          |
| `IncludesTheFullExtractedPageWhenTheProviderReturnsOneAsync`                 | Fact | Includes the full extracted page when the provider returns one.                    |
| `OmitsTheFullExtractedPageSectionWhenNoneCameBackAsync`                      | Fact | Omits the full extracted page section when none came back.                         |
| `WithholdsAResultWhoseFullExtractedPageMatchesPromptInjectionScreeningAsync` | Fact | Withholds a result whose full extracted page matches prompt injection screening.   |
| `PassesTheRecorderAndRunIdThroughToTheClientAsync`                           | Fact | Passes the recorder and run id through to the client.                              |
| `WithholdsAResultThatMatchesPromptInjectionScreeningAsync`                   | Fact | Withholds a result that matches prompt injection screening.                        |
| `ReportsOnlyTheWithholdingWhenEveryResultIsWithheldAsync`                    | Fact | Reports only the withholding when every result is withheld.                        |
| `RecordsAnAggregateGuardRejectionWhenWithholdingResultsAsync`                | Fact | Records an aggregate guard rejection when withholding results.                     |
| `RecordsNothingWhenNoResultIsWithheldAsync`                                  | Fact | Records nothing when no result is withheld.                                        |
| `DoesNotSendTheSearchWhenTheQueryItselfMatchesPromptInjectionScreeningAsync` | Fact | Does not send the search when the query itself matches prompt injection screening. |
| `RecordsARequestSideGuardRejectionUnderItsOwnPipelineNameAsync`              | Fact | Records a request side guard rejection under its own pipeline name.                |
| `OversizedSnippetsPagesAndAnswersAreTruncatedBeforeTheyReachTheModelAsync`   | Fact | Oversized snippets, pages and answers are truncated before they reach the model.   |

### WithRealChunks

`Jube.Test.AskJooby.AskJoobyChatAuditCodeGroundingTests+WithRealChunks` — 1 test. Category: AskJooby. Collection:
Database.

| Test                                                                   | Kind | Verifies                                                                 |
|------------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `BuildOrchestrationCodeAsyncRetrievesTheFixedOrchestrationChunksAsync` | Fact | Build orchestration code async retrieves the fixed orchestration chunks. |

### WorkflowProgressToolTests

`Jube.Test.AskJooby.WorkflowProgressToolTests` — 9 tests. Category: Unit.

| Test                                                                     | Kind | Verifies                                                                       |
|--------------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `WithNothingDoneTheFirstStepIsTheNextOneAndNoneAreMarkedCompleteAsync`   | Fact | With nothing done the first step is the next one and none are marked complete. |
| `AStepWhoseOperationsHaveAllRunIsCountedDoneWithoutAnyoneSayingSoAsync`  | Fact | A step whose operations have all run is counted done without anyone saying so. |
| `AStepWithSomeOfItsOperationsRunIsNotCountedDoneAsync`                   | Fact | A step with some of its operations run is not counted done.                    |
| `AnAgentCanOverruleAnInferenceThatSaysAStepIsDoneAsync`                  | Fact | An agent can overrule an inference that says a step is done.                   |
| `AnOperatorStepIsOnlyEverCompletedByBeingStatedAsync`                    | Fact | An operator step is only ever completed by being stated.                       |
| `TheReasonIsCarriedWithTheStatementRatherThanDiscardedAsync`             | Fact | The reason is carried with the statement rather than discarded.                |
| `AStepIdThatIsNotInTheGraphIsRefusedAndTheRealOnesAreNamedAsync`         | Fact | A step id that is not in the graph is refused and the real ones are named.     |
| `AnUnknownWorkflowIsRefusedByBothOperationsRatherThanReportedEmptyAsync` | Fact | An unknown workflow is refused by both operations rather than reported empty.  |
| `EveryStepDoneSaysSoRatherThanOfferingANextStepAsync`                    | Fact | Every step done says so rather than offering a next step.                      |

### ToolApprovalRebuilderTests

`Jube.Test.AskJooby.ToolApprovalRebuilderTests` — 8 tests. Category: AskJooby.

| Test                                                                             | Kind | Verifies                                                                                              |
|----------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `ACallThatAnsweredAwaitingApprovalIsRebuiltWithTheArgumentsTheGateWouldHaveSeen` | Fact | A recorded call that answered awaiting approval is rebuilt with the canonical arguments the gate saw. |
| `ALaterCallWithTheSameArgumentsSupersedesTheWaitingOneWhateverItsResult`         | Fact | A later call with the same tool and arguments supersedes the waiting one, whatever its result.        |
| `ACallWithOtherArgumentsOrAnotherToolDoesNotSupersedeTheWaitingOne`              | Fact | A call with other arguments or another tool does not supersede it.                                    |
| `ACallThatWasNeverHeldBackIsNotAnApproval`                                       | Fact | A call that was never held back is not an approval.                                                   |
| `ARecordedCallWhoseArgumentsCannotBeReadIsSkippedRatherThanFailingTheReopen`     | Fact | A call whose arguments cannot be read is skipped rather than failing the reopen.                      |
| `ARememberedNoteIsRebuiltWithTheDefaultScopeAndKindTheToolReviewsItWith`         | Fact | A remembered note is rebuilt with the default scope and kind the tool reviews it with.                |
| `TheIdOfAnApprovalIsTheSameAfterARestartAndDiffersByConversationUserAndTenant`   | Fact | The id of an approval is the same after a restart and differs by conversation, user and tenant.       |
| `ARestoredApprovalIsOfferedOnceAndNeverAgainOnceItHasAStateOrHasExpired`         | Fact | A restored approval is offered once, and never again once it has a state or has expired.              |

### ToolApprovalTests

`Jube.Test.AskJooby.ToolApprovalTests` — 11 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                                       |
|-------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `AWriteIsHeldBackUntilTheUserApprovesAndThenRunsExactlyOnce`            | Fact | A write is held back until approved, then runs exactly once.                                   |
| `ARepeatedRequestForTheSameChangeIsOneApprovalNotMany`                  | Fact | A repeated request is one approval.                                                            |
| `ApprovalOfOneSetOfArgumentsNeverCoversDifferentArgumentsOrAnotherTool` | Fact | Approval never covers different arguments or another tool.                                     |
| `ArgumentOrderDoesNotChangeWhichChangeWasApproved`                      | Fact | Argument order does not matter.                                                                |
| `ADeclinedChangeIsRefusedOnceAndThenAsksAgain`                          | Fact | A declined change is refused once then asks again.                                             |
| `OnlyTheSameUserTenantAndConversationCanDecideOrConsumeAnApproval`      | Fact | Only the same user, tenant and conversation can decide or consume an approval.                 |
| `AnExpiredApprovalIsForgotten`                                          | Fact | An expired approval is forgotten.                                                              |
| `TheLedgerIsBoundedInTotalAndPerConversation`                           | Fact | The ledger is bounded.                                                                         |
| `TheGatedFunctionNeverRunsTheToolUntilApprovedAsync`                    | Fact | The gated function never runs the tool until approved.                                         |
| `ADeclinedGatedFunctionTellsTheModelNotToLookForAnotherWayAsync`        | Fact | A declined call tells the model not to look for another way.                                   |
| `TheApprovalDecisionIsNeverOfferedToAnAgentAsATool`                     | Fact | The approval decision carries no service operation attribute and is not in the tool catalogue. |

### AskJoobyRateLimiterTests

`Jube.Test.AskJooby.AskJoobyRateLimiterTests` — 6 tests. Category: Unit.

| Test                                                                       | Kind | Verifies                                                 |
|----------------------------------------------------------------------------|------|----------------------------------------------------------|
| `AUserIsRefusedOnceTheyPassTheirWindowLimitAndAllowedAgainWhenItRollsOver` | Fact | Per-user window limit and rollover.                      |
| `TheTenantWindowLimitCapsAllItsUsersTogether`                              | Fact | Per-tenant window limit.                                 |
| `ConcurrentTurnsPerUserAreCappedAndTheSlotIsFreedOnDispose`                | Fact | Concurrent turns per user capped, slot freed on dispose. |
| `ConcurrentTurnsPerTenantAreCapped`                                        | Fact | Concurrent turns per tenant capped.                      |
| `ARefusedAttemptDoesNotHoldASlot`                                          | Fact | A refused attempt holds no slot.                         |
| `LimitsFallBackToSaneDefaultsWhenNothingIsConfigured`                      | Fact | Defaults.                                                |

### FunctionInvocationIterationCapTests

`Jube.Test.AskJooby.FunctionInvocationIterationCapTests` — 2 tests. Category: AskJooby.

| Test                                                                      | Kind | Verifies                                                                          |
|---------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `TheLibraryCapStopsTheLoopButLeavesNoAnswerBehindAsync`                   | Fact | The library cap stops the loop but leaves no answer behind.                       |
| `TheGovernorEndsTheSameLoopWithAnAnswerBeforeTheLibraryCapIsReachedAsync` | Fact | The governor ends the same loop with an answer before the library cap is reached. |

### GovernedChatClientTests

`Jube.Test.AskJooby.GovernedChatClientTests` — 8 tests. Category: AskJooby.

| Test                                                                   | Kind | Verifies                                                                        |
|------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `ANormalCallPassesThroughUntouchedAsync`                               | Fact | A normal call passes through untouched.                                         |
| `ASoftLimitAddsOneNudgeToTheMessagesAndLeavesTheToolsAloneAsync`       | Fact | A soft limit adds one nudge to the messages and leaves the tools alone.         |
| `AHardLimitRemovesEveryToolAndTellsTheModelToAnswerFromWhatItHasAsync` | Fact | A hard limit removes every tool and tells the model to answer from what it has. |
| `TheSameShapingAppliesToStreamingCallsAsync`                           | Fact | The same shaping applies to streaming calls.                                    |
| `WrappingUpIsAnnouncedOnTheTranscriptOnlyOnceAsync`                    | Fact | Wrapping up is announced on the transcript only once.                           |
| `EveryModelCallIsCountedAgainstTheTurnAsync`                           | Fact | Every model call is counted against the turn.                                   |
| `AToolThatIsCalledAfterTheTurnHasEndedIsRefusedWithoutRunningAsync`    | Fact | A tool that is called after the turn has ended is refused without running.      |
| `AGovernedToolCountsAndRecordsEachCallItRunsAsync`                     | Fact | A governed tool counts and records each call it runs.                           |

### PenTestAskJoobyApprovals

`Jube.Test.Security.Surface.PenTestAskJoobyApprovals` — 17 tests. Category: PenTest.

| Test                                                                              | Kind   | Verifies                                                                                                                                 |
|-----------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------|
| `AnAnonymousCallerCannotDecideAnApprovalAsync`                                    | Fact   | Unauthenticated is 401 and the approval stays pending.                                                                                   |
| `ACookieSessionWithoutAntiforgeryEvidenceCannotDecideAnApprovalAsync`             | Fact   | A cookie session without antiforgery evidence is 400.                                                                                    |
| `AnotherUserCannotApproveOrDeclineSomeoneElsesPendingChangeAsync`                 | Theory | A same-tenant user, a user from another tenant and a landlord cannot approve or decline another user's pending change.                   |
| `TheOwnerCanDecideOnceAndAReplayOrAChangeOfMindIsRefusedAsync`                    | Fact   | The owner decides once; replay and flip are 404.                                                                                         |
| `AnApprovalIdFromAnotherConversationOrAnUnknownIdIsRefusedAsync`                  | Fact   | An id from another conversation, or an unknown id, is 404.                                                                               |
| `ExtraBodyFieldsCannotChangeWhoDecidesOrWhatIsDecidedAsync`                       | Fact   | Mass assignment of identity and state fields is ignored.                                                                                 |
| `AMalformedDecisionBodyIsNeverASuccessOrAServerErrorAsync`                        | Theory | Malformed bodies never cause a 5xx.                                                                                                      |
| `AHostileApprovalIdIsRefusedWithoutAServerErrorAsync`                             | Theory | Hostile ids are refused without a 5xx.                                                                                                   |
| `AnOversizedApprovalIdIsABadRequestAsync`                                         | Fact   | An id over 64 characters is 400.                                                                                                         |
| `ADecisionOnADeletedConversationIsRefusedAsync`                                   | Fact   | A decision on a deleted conversation is 404.                                                                                             |
| `AnApprovalForADifferentUserTenantOrToolNeverUnlocksTheGate`                      | Fact   | An approval never unlocks the gate for another user, tenant or tool.                                                                     |
| `AnAnonymousCallerCannotListTheApprovalsOfAConversationAsync`                     | Fact   | Unauthenticated listing of a conversation's approvals is 401.                                                                            |
| `TheOwnerSeesThePendingApprovalOfAReopenedConversationAsync`                      | Fact   | The owner of a reopened conversation is shown the change still waiting for approval.                                                     |
| `AnotherUserNeverSeesSomeoneElsesPendingApprovalAsync`                            | Theory | A same-tenant user, a user from another tenant and a landlord are never shown another user's pending approval.                           |
| `TheOwnerSeesAndCanDecideAnApprovalRebuiltFromTheRecordedCallAsync`               | Fact   | The owner sees and can decide an approval rebuilt from the recorded call.                                                                |
| `AnotherUserNeverSeesOrDecidesAnApprovalRebuiltFromSomeoneElsesRecordedCallAsync` | Theory | A same-tenant user, a user from another tenant and a landlord never see or decide an approval rebuilt from another user's recorded call. |
| `AnApprovalWhoseRecordedCallIsGoneIsRefusedCleanlyAfterARestartAsync`             | Fact   | An approval whose recorded call is gone is a 404.                                                                                        |

### PersistedAiFunctionStartRowTests

`Jube.Test.AskJooby.PersistedAiFunctionStartRowTests` — 4 tests. Category: AskJooby.

| Test                                                                          | Kind | Verifies                                                                             |
|-------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `ARowIsWrittenBeforeTheToolRunsSoAHungToolStillLeavesATraceAsync`             | Fact | A row is written before the tool runs so a hung tool still leaves a trace.           |
| `AFailedToolClosesItsRowAsFailedAndStillThrowsAsync`                          | Fact | A failed tool closes its row as failed and still throws.                             |
| `ACancelledToolStillClosesItsRowBecauseTheCloseIgnoresTheCancelledTokenAsync` | Fact | A cancelled tool still closes its row because the close ignores the cancelled token. |
| `ARecorderThatCannotStartARowStillGetsTheSingleInsertAsync`                   | Fact | A recorder that cannot start a row still gets the single insert.                     |

### ReprocessingPermissionParityTests

`Jube.Test.AskJooby.ReprocessingPermissionParityTests` — 8 tests.
Category: Unit.

| Test                                                                                  | Kind | Verifies                                                                                              |
|---------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `TheOriginalPermissionKeepsItsNumberAndTheTwoNewOnesAreTheNextFreeNumbers`            | Fact | The original permission keeps its number and the two new ones are the next free numbers.              |
| `EveryRuleEditToolDemandsTheServicesEditPermissionAndNothingElse`                     | Fact | Every rule edit tool demands the services edit permission and nothing else.                           |
| `EveryRuleReadToolDemandsAnyOfTheThreePermissions`                                    | Fact | Every rule read tool demands any of the three permissions.                                            |
| `EveryInstanceTriggerToolDemandsOnlyTheTriggerPermission`                             | Fact | Every instance trigger tool demands only the trigger permission.                                      |
| `TheInstanceDeleteToolDemandsOnlyTheStopPermission`                                   | Fact | The instance delete tool demands only the stop permission.                                            |
| `EveryInstanceReadToolDemandsAnyOfTheThreePermissions`                                | Fact | Every instance read tool demands any of the three permissions.                                        |
| `TheTreeNodeAndBothSqlTablesAdmitEveryHolderOfAnyOfTheThreePermissions`               | Fact | The tree node and both sql tables admit every holder of any of the three permissions.                 |
| `EveryHubOnThePathToReprocessingIsReachableWithOnlyTheTriggerOrOnlyTheStopPermission` | Fact | Every hub on the path to reprocessing is reachable with only the trigger or only the stop permission. |

### ValidateFirstPromptTests

`Jube.Test.AskJooby.ValidateFirstPromptTests` — 6 tests. Category: AskJooby.

| Test                                                      | Kind   | Verifies                                                                                                                                                                    |
|-----------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryAgentsInstructionsCarryTheValidateFirstDirection`   | Fact   | Every agents instructions carry the validate first direction.                                                                                                               |
| `TheDirectionStatesEachRuleItExistsToTeach`               | Theory | The direction states each rule it exists to teach.                                                                                                                          |
| `TheSqlValidateToolDescriptionSaysRunningValidatesToo`    | Fact   | The ValidateSqlQuery description says it is optional before RunSqlQuery because running validates too, and still says findings are authoritative and carry only a SQLSTATE. |
| `TheSqlRunToolDescriptionSaysValidationIsAutomatic`       | Fact   | The RunSqlQuery description says validation is automatic and names ValidateSqlQuery as the optional check.                                                                  |
| `TheRValidateAndRunToolDescriptionsCarryTheSameDirection` | Fact   | The rvalidate and run tool descriptions carry the same direction.                                                                                                           |
| `NoPromptOrToolDescriptionPromisesDatabaseErrorText`      | Fact   | No prompt or tool description promises database error text.                                                                                                                 |

### AskJoobySettingCatalogueTests

`Jube.Test.AskJooby.Settings.AskJoobySettingCatalogueTests` — 9 tests. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                                                                                                                                 |
|------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryKeyIsUnique`                                                     | Fact | Every key is unique.                                                                                                                                                                     |
| `EveryEditableNumericSettingHasARangeAndEveryLimitHasAMinimumOfOne`    | Fact | Every editable numeric setting has a range and every limit has a minimum of one.                                                                                                         |
| `EveryDefinitionCarriesALabelAndADescriptionAndAKnownMode`             | Fact | Every definition carries a label and a description and a known mode.                                                                                                                     |
| `EveryDefaultParsesAndSitsInsideItsOwnRange`                           | Fact | Every default parses and sits inside its own range.                                                                                                                                      |
| `NoSecretCanBeOverriddenInTheApplication`                              | Fact | No secret can be overridden in the application.                                                                                                                                          |
| `EveryCatalogueDefaultEqualsTheDynamicEnvironmentDictionaryDefault`    | Fact | Every catalogue default equals the dynamic environment dictionary default.                                                                                                               |
| `TheCodeFallbackForTheNumberOfBitesIsTheCatalogueAndDictionaryDefault` | Fact | The number of Bites a search returns is three in the catalogue, in the environment dictionary and in the constant the code falls back to, so an unconfigured caller no longer gets five. |
| `TheRelevanceFloorIsOffUntilItIsCalibrated`                            | Fact | The relevance floor has no default in either place and is a decimal, so it stays off until someone sets it after calibrating.                                                            |
| `EveryAskJoobyKeyInTheEnvironmentDictionaryIsInTheCatalogue`           | Fact | Every ask jooby key in the environment dictionary is in the catalogue.                                                                                                                   |

### AskJoobySettingListedDefinitionsTests

`Jube.Test.AskJooby.Settings.AskJoobySettingListedDefinitionsTests` — 2 tests. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                          |
|------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `TheListHoldsEveryEditableDefinitionAndNoneReadOnlyFromTheEnvironment` | Fact | The list holds every editable definition and none read only from the environment. |
| `EverySettingLeftOffTheListIsOneTheEnvironmentSettingsReport`          | Fact | Every setting left off the list is one the environment settings report.           |

### AskJoobySettingRunWordingTests

`Jube.Test.AskJooby.Settings.AskJoobySettingRunWordingTests` — 1 test. Category: Unit.

| Test                                     | Kind | Verifies                                                       |
|------------------------------------------|------|----------------------------------------------------------------|
| `NoLabelDescriptionOrUnitCallsARunATurn` | Fact | No label, description or unit of a setting calls a run a turn. |

### AskJoobySettingResolverTests

`Jube.Test.AskJooby.Settings.AskJoobySettingResolverTests` — 16 tests. Category: Unit.

| Test                                                                | Kind   | Verifies                                                                       |
|---------------------------------------------------------------------|--------|--------------------------------------------------------------------------------|
| `WithNothingSetTheCatalogueDefaultAppliesAndIsReportedAsTheDefault` | Fact   | With nothing set the catalogue default applies and is reported as the default. |
| `AnEnvironmentVariableBeatsTheDefault`                              | Fact   | An environment variable beats the default.                                     |
| `ATenantOverrideBeatsTheEnvironment`                                | Fact   | A tenant override beats the environment.                                       |
| `ATenantValueAboveTheEnvironmentCeilingIsIgnoredAndFlagged`         | Fact   | A tenant value above the environment ceiling is ignored and flagged.           |
| `ATenantValueAboveTheDefaultCeilingIsIgnoredWhenNothingElseIsSet`   | Fact   | A tenant value above the default ceiling is ignored when nothing else is set.  |
| `AStoredValueOutsideTheRangeOrNotANumberIsIgnoredAndFlagged`        | Theory | A stored value outside the range or not a number is ignored and flagged.       |
| `ATenantRowOnALandlordOnlySettingApplies`                           | Fact   | A tenant row on a landlord only setting applies.                               |
| `ARowOnAnEnvironmentOnlySettingIsIgnored`                           | Fact   | A row on an environment only setting is ignored.                               |
| `ATenantMayLoosenAFreeSettingWithinItsRange`                        | Fact   | A tenant may loosen a free setting within its range.                           |
| `ASecretNeverCarriesItsValueButShowsThatItIsSet`                    | Fact   | A secret never carries its value but shows that it is set.                     |
| `AnInvalidEnvironmentValueFallsBackToTheDefault`                    | Fact   | An invalid environment value falls back to the default.                        |
| `TheStampChangesWithAnOverrideAndIsStableWithout`                   | Fact   | The stamp changes with an override and is stable without.                      |
| `TheStampIgnoresSecrets`                                            | Fact   | The stamp ignores secrets.                                                     |
| `TypedAccessorsParseInvariantCultureValues`                         | Fact   | Typed accessors parse invariant culture values.                                |
| `AnUnknownKeyIsAProgrammingErrorNotAQuietDefault`                   | Fact   | An unknown key is a programming error not a quiet default.                     |
| `EveryCatalogueKeyResolvesInTheSnapshot`                            | Fact   | Every catalogue key resolves in the snapshot.                                  |

### AskJoobyAutomatedTurnSettingsTests

`Jube.Test.AskJooby.Settings.AskJoobyAutomatedTurnSettingsTests` — 3 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                                                                                                        |
|-----------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------|
| `AnAutomatedTurnTakesTheAutomatedLimitsWhereTheyAreTheLower`    | Fact | A turn started by a job or a process step runs under the automated model call and token limits where they are the lower.                        |
| `AnAutomatedTurnNeverGetsMoreThanAChatTurn`                     | Fact | Automated limits set above the chat limits do not raise what an automated turn may spend.                                                       |
| `TheChatSnapshotIsLeftAsItWasAndEveryOtherSettingIsCarriedOver` | Fact | Tightening for an automated turn leaves the chat settings alone, carries every other setting over and gives the run a different settings stamp. |

### AskJoobySettingsCacheTests

`Jube.Test.AskJooby.Settings.AskJoobySettingsCacheTests` — 5 tests. Category: Unit.

| Test                                                         | Kind | Verifies                                                         |
|--------------------------------------------------------------|------|------------------------------------------------------------------|
| `ASecondCallWithinThirtySecondsReusesTheResolvedValuesAsync` | Fact | A second call within thirty seconds reuses the resolved values.  |
| `AChangeIsSeenOnceTheThirtySecondsHavePassedAsync`           | Fact | A change is seen once the thirty seconds have passed.            |
| `InvalidatingMakesTheNextCallReadAgainOnTheWritingNodeAsync` | Fact | Invalidating makes the next call read again on the writing node. |
| `ASnapshotAlreadyTakenIsNotChangedByALaterWriteAsync`        | Fact | A snapshot already taken is not changed by a later write.        |
| `EachTenantIsCachedSeparatelyAsync`                          | Fact | Each tenant is cached separately.                                |

### AskJoobySettingServiceTests

`Jube.Test.AskJooby.Settings.AskJoobySettingServiceTests` — 26 tests. Category: Service. Collection: Database.

| Test                                                                                           | Kind   | Verifies                                                                                                 |
|------------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------|
| `EverySaveWritesTheNextVersionAndTheHistoryListsThemNewestFirstAsync`                          | Fact   | Every save writes the next version and the history lists them newest first.                              |
| `ResetLogicallyDeletesTheOverrideAndWritesAResetVersionAndALaterSetContinuesTheNumberingAsync` | Fact   | Reset logically deletes the override and writes a reset version and a later set continues the numbering. |
| `ResettingWhereNothingIsOverriddenIsRefusedAsNotFoundAsync`                                    | Fact   | Resetting where nothing is overridden is refused as not found.                                           |
| `ARevertWritesANewVersionThatPointsAtTheOneItRestoredAsync`                                    | Fact   | A revert writes a new version that points at the one it restored.                                        |
| `RevertingToAResetVersionOrAMissingVersionIsRefusedAsync`                                      | Fact   | Reverting to a reset version or a missing version is refused.                                            |
| `ALandlordCannotPassTheCatalogueRangeAndZeroIsNotUnlimitedAsync`                               | Theory | A landlord cannot pass the catalogue range and zero is not unlimited.                                    |
| `ATenantMayTightenALimitButNotLoosenItAboveTheEnvironmentAndTheErrorNamesTheCeilingAsync`      | Fact   | A tenant may tighten a limit but not loosen it above the environment and the error names the ceiling.    |
| `ALandlordMayChangeALandlordOnlySettingForTheTenantSwitchedIntoAndNoOtherAsync`                | Fact   | A landlord may change a landlord only setting for the tenant switched into and no other.                 |
| `ATenantLimitIsHeldToTheBuiltInDefaultWhenNothingGlobalIsSetAsync`                             | Fact   | A tenant limit is held to the built in default when nothing global is set.                               |
| `ATenantCannotOverrideALandlordOnlySettingOrAnEnvironmentOnlyOneOrASecretAsync`                | Fact   | A tenant cannot override a landlord only setting or an environment only one or a secret.                 |
| `ALandlordCannotOverrideAnEnvironmentOnlySettingEitherAsync`                                   | Fact   | A landlord cannot override an environment only setting either.                                           |
| `TheListNeverCarriesASettingReadFromTheEnvironmentOrItsSecretAsync`                            | Fact   | The list never carries a setting read from the environment or its secret.                                |
| `ReadOnlyAccessSeesEverythingButChangesNothingAndNoPermissionSeesNothingAsync`                 | Fact   | Read only access sees everything but changes nothing and no permission sees nothing.                     |
| `ATenantAdministratorsOwnOverrideIsInvisibleToAnotherTenantAsync`                              | Fact   | A tenant administrators own override is invisible to another tenant.                                     |
| `AnUnknownKeyIsNotFoundAsync`                                                                  | Fact   | An unknown key is not found.                                                                             |
| `SavingWithAStaleExpectedVersionIsRefusedAsAConflictAndChangesNothingAsync`                    | Fact   | Saving with a stale expected version is refused as a conflict and changes nothing.                       |
| `TwoSavesRacingFromTheSameVersionLeaveExactlyOneWinnerAndOneConflictAsync`                     | Fact   | Two saves racing from the same version leave exactly one winner and one conflict.                        |
| `EveryWriteInvalidatesTheResolverCacheAsync`                                                   | Fact   | Every write invalidates the resolver cache.                                                              |
| `NothingIsEverPhysicallyDeletedWhenTheServiceRunsAsTheRestrictedApplicationRoleAsync`          | Fact   | Nothing is ever physically deleted when the service runs as the restricted application role.             |
| `TheUniqueIndexRefusesASecondLiveOverrideOfTheSameKeyAtTheSameScopeAsync`                      | Fact   | The unique index refuses a second live override of the same key at the same scope.                       |
| `ANoteOverFiveHundredCharactersIsRefusedAsync`                                                 | Fact   | A note over five hundred characters is refused.                                                          |
| `AStoredValueThatIsOutOfRangeBySqlIsIgnoredAndFlaggedInTheViewAsync`                           | Fact   | A stored value that is out of range by sql is ignored and flagged in the view.                           |
| `TheLabelAndDescriptionAreServedInTheCallersLanguageAndFallBackToEnglishAsync`                 | Fact   | The label and description are served in the callers language and fall back to english.                   |
| `InEnglishTheCatalogueLabelIsServedAsync`                                                      | Fact   | In english the catalogue label is served.                                                                |
| `ASaveIsAnnouncedOnTheChangeBusAndAnotherNodeAttachedToItInvalidatesItsCacheAsync`             | Fact   | A save is announced on the change bus and another node attached to it invalidates its cache.             |
| `AFailingBusNeverFailsTheSaveAsync`                                                            | Fact   | A failing bus never fails the save.                                                                      |

### AskJoobySettingTurnWiringTests

`Jube.Test.AskJooby.Settings.AskJoobySettingTurnWiringTests` — 3 tests. Category: AskJooby. Collection: Database.

| Test                                                                           | Kind | Verifies                                                                                 |
|--------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `ATenantOverrideOfTheWallClockStopsTheTurnAtThatLimitInsteadOfTheDefaultAsync` | Fact | A tenant override of the wall clock stops the turn at that limit instead of the default. |
| `TheRootRunRecordsAStampAndTheStampDiffersWhenAnOverrideIsInForceAsync`        | Fact | The root run records a stamp and the stamp differs when an override is in force.         |
| `ATurnWithNoResolverStillRecordsTheStampOfTheEnvironmentAndDefaultsAsync`      | Fact | A turn with no resolver still records the stamp of the environment and defaults.         |

### ScriptedModelClientTests

`Jube.Test.AskJooby.Scenario.ScriptedModelClientTests` — 6 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                     |
|----------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `StepsAreServedInOrderAndAnAnswerFollowsTheLastOneAsync`             | Fact | Steps are served in order and an answer follows the last one.                |
| `ARuleBranchesOnAMarkerInTheMessagesTheModelIsGivenAsync`            | Fact | A rule branches on a marker in the messages the model is given.              |
| `EveryModelCallIsRecordedWithTheMessagesItSawAsync`                  | Fact | Every model call is recorded with the messages it saw.                       |
| `ACallWithoutToolsGivesTheWrapUpTextAndUtilityCallsGetTheirOwnAsync` | Fact | A call without tools gives the wrap up text and utility calls get their own. |
| `AThrowStepThrowsAndAHangStepWaitsUntilCancelledAsync`               | Fact | A throw step throws and a hang step waits until cancelled.                   |
| `ThePlaceholderInSqlIsReplacedByTheCallNumberAsync`                  | Fact | The placeholder in sql is replaced by the call number.                       |

### RunHealthEvaluatorTests

`Jube.Test.AskJooby.RunMonitor.RunHealthEvaluatorTests` — 7 tests. Category: Unit.

| Test                                                                     | Kind | Verifies                                                                             |
|--------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `AQuietTurnRaisesNoFlag`                                                 | Fact | A quiet turn raises no flag.                                                         |
| `IdenticalCallsAtTheThresholdRaiseARetryLoopFindingAndOneBelowDoesNot`   | Fact | Identical calls at the threshold raise a retry loop finding and one below does not.  |
| `ABounceBackToTheGrandparentAgentIsFlagged`                              | Fact | A bounce back to the grandparent agent is flagged.                                   |
| `MoreThanFiveChildrenIsFanOutAndExactlyFiveIsNot`                        | Fact | More than five children is fan out and exactly five is not.                          |
| `EffortWithoutAResultAnAnomalousFinishAndARoutingFallbackAreAllReported` | Fact | Effort without a result an anomalous finish and a routing fallback are all reported. |
| `ARuleThatFiresThreeTimesIsAGuardBlockFinding`                           | Fact | A rule that fires three times is a guard block finding.                              |
| `TheAuditMarkdownAndTheMonitorAgreeOnTheCountOfFlaggedItems`             | Fact | The audit markdown and the monitor agree on the count of flagged items.              |

### AskJoobyRunPathBuilderTests

`Jube.Test.AskJooby.RunMonitor.AskJoobyRunPathBuilderTests` — 13 tests. Category: Unit.

| Test                                                                                               | Kind | Verifies                                                                                                                 |
|----------------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------|
| `AThreeStepPlanWithOneOffPlanDelegationPutsEachDelegationUnderItsStepAndMarksTheOffPlanOne`        | Fact | A three step plan with one off plan delegation puts each delegation under its step and marks the off plan one.           |
| `ATurnWithNoPlanSaysSoAndStillListsItsDelegations`                                                 | Fact | A turn with no plan says so and still lists its delegations.                                                             |
| `AnotherSpecialistOfAPlannedStableCountsAsOnThePlan`                                               | Fact | Another specialist of a planned stable counts as on the plan.                                                            |
| `TheSameSpecialistGivenTheSameTaskTwiceIsARepeatAtTheStepOfTheFirst`                               | Fact | The same specialist given the same task twice is a repeat at the step of the first.                                      |
| `ARefusedPlanIsListedButNeverInForceAndALaterPlanReplacesAnEarlierOne`                             | Fact | A refused plan is listed but never in force and a later plan replaces an earlier one.                                    |
| `AHandBackPlanWithNoSpecialistLeavesItsStepWithNoEvidenceAndDeepRunsAreCounted`                    | Fact | A hand back plan with no specialist leaves its step with no evidence and deep runs are counted.                          |
| `AStepIsDelegatedWhenItsSpecialistRanBeneathAStableTheTurnSentOut`                                 | Fact | A step is delegated when its specialist ran beneath a stable the turn sent out.                                          |
| `MalformedPlanArgumentsNeverThrowAndYieldARefusedRevision`                                         | Fact | Malformed plan arguments never throw and yield a refused revision.                                                       |
| `WhenThePlanWasRecordedAsEventsEachStepShowsTheStatusTheAgentGaveItAndEachRevisionKeepsItsReason`  | Fact | When the plan was recorded as events each step shows the status the agent gave it and each revision keeps its reason.    |
| `ARefusalEventAppearsAsItsOwnItemAndWithoutEventsTheStatusIsStillReconstructed`                    | Fact | A refusal event appears as its own item and without events the status is still reconstructed.                            |
| `AStoredAlignmentOnAChildRunWinsOverTheOneWorkedOutFromThePlan`                                    | Fact | A stored alignment on a child run wins over the one worked out from the plan.                                            |
| `ASpawnRefusalIsShownAsItsOwnItemNamedForTheSpecialistAndADuplicateCountsAsOffPlanAndMarksTheTurn` | Fact | A spawn refusal is shown as its own item named for the specialist and a duplicate counts as off plan and marks the turn. |
| `AReturnedStepShowsAsReturnedInThePathSteps`                                                       | Fact | A returned step shows as returned in the path steps.                                                                     |

### AskJoobyConversationCursorAndTextTests

`Jube.Test.AskJooby.ConversationSearch.AskJoobyConversationCursorAndTextTests` — 5 tests. Category: Unit.

| Test                                               | Kind   | Verifies                                                    |
|----------------------------------------------------|--------|-------------------------------------------------------------|
| `ACursorReadsBackTheDateToTheTickAndTheId`         | Fact   | A cursor reads back the date to the tick and the id.        |
| `AnythingTheListDidNotGiveOutIsRefused`            | Theory | Anything the list did not give out is refused.              |
| `ACursorLongerThanTheLimitIsRefused`               | Fact   | A cursor longer than the limit is refused.                  |
| `SearchTextBecomesWordsJoinedWithAPrefixOnTheLast` | Theory | Search text becomes words joined with a prefix on the last. |
| `WordsAndCharactersBeyondTheLimitsAreDropped`      | Fact   | Words and characters beyond the limits are dropped.         |

### AskJoobyConversationSearchServiceTests

`Jube.Test.AskJooby.ConversationSearch.AskJoobyConversationSearchServiceTests` — 13 tests. Category: Service. Collection: Database.

| Test                                                                                               | Kind   | Verifies                                                                                                          |
|----------------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------|
| `APersonsOwnListLeavesOutEveryAutomatedConversationAndKeepsRowsFromBeforeTheOriginAsync`           | Fact   | A persons own list leaves out every automated conversation and keeps rows from before the origin.                 |
| `PagingByTheCursorReturnsEveryConversationOnceEvenWhenDatesTieAsync`                               | Fact   | Paging by the cursor returns every conversation once even when dates tie.                                         |
| `SearchingAPersonsOwnListFindsWordsInTheTitleOrInWhatWasSaidAsync`                                 | Fact   | Searching a persons own list finds words in the title or in what was said.                                        |
| `AConversationAPersonStartsIsStampedUserAndOneAJobStartsCarriesItsOriginAndStaysOutOfTheListAsync` | Fact   | A conversation a person starts is stamped user and one a job starts carries its origin and stays out of the list. |
| `ThePagedListHandsOutACursorThatCarriesOnAndRefusesOneItDidNotMakeAsync`                           | Fact   | The paged list hands out a cursor that carries on and refuses one it did not make.                                |
| `WithoutThePermissionEveryOperationIsForbiddenAndAnAnonymousCallerIsNotAuthenticatedAsync`         | Fact   | Without the permission every operation is forbidden and an anonymous caller is not authenticated.                 |
| `AUserAndALandlordSearchOnlyTheTenantSwitchedIntoAsync`                                            | Fact   | A user and a landlord search only the tenant switched into.                                                       |
| `EachFilterNarrowsTheSearchAndDeletedConversationsAreFoundOnlyWhenAskedForAsync`                   | Fact   | Each filter narrows the search and deleted conversations are found only when asked for.                           |
| `AFilterValueThatIsNotRecognisedIsRefusedAsync`                                                    | Theory | A filter value that is not recognised is refused.                                                                 |
| `PagesAreCutAtThePageSizeAndTheCursorCarriesOnWithoutRepeatingAsync`                               | Fact   | Pages are cut at the page size and the cursor carries on without repeating.                                       |
| `OpeningAConversationReturnsItsWholeTranscriptEvenWhenDeletedAndWritesAnAuditLineAsync`            | Fact   | Opening a conversation returns its whole transcript even when deleted and writes an audit line.                   |
| `AUserReadsTheSummaryOfTheirOwnConversationAndNobodyElsesAsync`                                    | Fact   | A user reads the summary of their own conversation and nobody elses.                                              |
| `OnlyALandlordDownloadsTheTechnicalAuditOfAnotherUsersConversationEvenWhenDeletedAsync`            | Fact   | Only a landlord downloads the technical audit of another users conversation, even when deleted.                   |

### AskJoobyConversationSearchTurnsTests

`Jube.Test.AskJooby.ConversationSearch.AskJoobyConversationSearchTurnsTests` — 9 tests. Category: Service. Collection: Database.

| Test                                                                                  | Kind   | Verifies                                                                                          |
|---------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------|
| `AReaderOfRunsWithoutConversationsSeesTheRunsAndNoneOfWhatWasSaidAsync`               | Fact   | A reader of runs without conversations sees the runs and none of what was said.                   |
| `AReaderOfConversationsWithoutRunsSeesWhatWasSaidAndNoRunFactsAsync`                  | Fact   | A reader of conversations without runs sees what was said and no run facts.                       |
| `ControlOfRunsOpensThePageAndIsReportedAndNoPermissionAtAllIsForbiddenAsync`          | Fact   | Control of runs opens the page and is reported, and no permission at all is forbidden.            |
| `EachRunStateFilterFindsTheConversationsWithARunInThatStateAndCountsTheLiveOnesAsync` | Fact   | Each run state filter finds the conversations with a run in that state and counts the live ones.  |
| `StopReasonAgentBadgeLevelAndEffortFiltersEachNarrowToConversationsWithSuchARunAsync` | Fact   | Stop reason, agent, badge, level and effort filters each narrow to conversations with such a run. |
| `ARunFilterValueThatIsNotRecognisedIsRefusedWithoutDatabaseTextAsync`                 | Theory | A run filter value that is not recognised is refused without database text.                       |
| `TheListSumsTheTokensOfEveryRunOfAConversationAcrossItsSpecialistsAsync`              | Fact   | The list sums the tokens of every run of a conversation across its specialists.                   |
| `TheRunsOfAConversationComeOldestFirstWithWhereTheTimeWentAndWhatWentWrongAsync`      | Fact   | The runs of a conversation come oldest first with where the time went and what went wrong.        |
| `ARunIsLookedUpToItsConversationOnlyInsideTheTenantAndOnlyAtTheTopLevelAsync`         | Fact   | A run is looked up to its conversation only inside the tenant and only at the top level.          |

### AskJoobyTranscriptEntriesTests

`Jube.Test.AskJooby.ConversationSearch.AskJoobyTranscriptEntriesTests` — 1 test. Category: Unit.

| Test                                             | Kind | Verifies                                                                   |
|--------------------------------------------------|------|----------------------------------------------------------------------------|
| `StatisticsAndAttachmentsLandOnTheirOwnMessages` | Fact | Run statistics and attachments are carried by the messages they belong to. |

### AskJoobyConversationSearchDescriptionTests

`Jube.Test.AskJooby.ConversationSearch.AskJoobyConversationSearchDescriptionTests` — 1 test.
Category: Unit.

| Test                                                            | Kind | Verifies                                                                  |
|-----------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `TheStateDescriptionNamesEveryValueTheServiceAcceptsAndNoOther` | Fact | The state description names every value the service accepts and no other. |

### AskJoobyRunMonitorServiceTests

`Jube.Test.AskJooby.RunMonitor.AskJoobyRunMonitorServiceTests` — 16 tests. Category: Service. Collection: Database.

| Test                                                                                        | Kind | Verifies                                                                                                                           |
|---------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------|
| `WithoutThePermissionEveryOperationIsForbiddenAndControlImpliesReadAsync`                   | Fact | Without the permission every operation is forbidden and control implies read.                                                      |
| `AnAnonymousCallerIsNotAuthenticatedAsync`                                                  | Fact | An anonymous caller is not authenticated.                                                                                          |
| `TheRowOfEachTurnCarriesItsStateAsync`                                                      | Fact | The row of each turn carries its state.                                                                                            |
| `TheRowCarriesAnExcerptOfTheAskAndNeverTheAnswerOrAnyPayloadAsync`                          | Fact | The row carries an excerpt of the ask and never the answer or any payload.                                                         |
| `TokensCostAndCountsAreSummedAcrossTheWholeTreeAndMatchTheRecordedTurnCostAsync`            | Fact | Tokens cost and counts are summed across the whole tree and match the recorded turn cost.                                          |
| `AStoppedWithAReasonTurnRaisesTheWrapUpBadgeAndTheRoutingStageIsNamedAsync`                 | Fact | A stopped with a reason turn raises the wrap up badge and the routing stage is named.                                              |
| `TheDetailReturnsTheTreeInOrderWithDepthPerNodeTokensAndStatusAsync`                        | Fact | The detail returns the tree in order with depth per node tokens and status.                                                        |
| `WithoutControlTasksResultsAndToolPayloadsAreCutAndWithControlTheyAreFullAsync`             | Fact | Without control tasks results and tool payloads are cut and with control they are full.                                            |
| `TheFullToolCallNeedsControlAndIsNotFoundForAnotherTenantOrAnotherTurnAsync`                | Fact | The full tool call needs control and is not found for another tenant or another turn.                                              |
| `AnotherTenantsTurnAndAChildRunAreBothNotFoundForALandlordTooUntilSwitchedAsync`            | Fact | Another tenants turn and a child run are both not found, for a landlord too until switched.                                        |
| `ThePathOfARecordedTurnShowsThePlanTheDelegationsUnderTheirStepsAndWhereItLeftThePlanAsync` | Fact | The path of a recorded turn shows the plan the delegations under their steps and where it left the plan.                           |
| `GuardRejectionsOnTheConversationDuringTheTurnRaiseTheGuardBlockBadgeAsync`                 | Fact | Guard rejections on the conversation during the turn raise the guard block badge.                                                  |
| `ATurnWithNoPlanAndNoDelegationsHasAnEmptyPathAndNoBadgesAsync`                             | Fact | A turn with no plan and no delegations has an empty path and no badges.                                                            |
| `AUserStopIsStoppedWithTheStoppedByUserBadgeAndAnAbandonedTurnIsNeverFailedAsync`           | Fact | A user stop is listed as Stopped with the stopped by user badge, and an abandoned turn is listed as Abandoned and never as Failed. |
| `GuidanceRaisesTheSteeredBadgeAndTheDetailListsTheEventsInOrderWithoutTheirTextAsync`       | Fact | Guidance raises the steered badge and the detail lists the events in order without their text.                                     |
| `ATurnIsLiveOnItsHeartbeatNotOnHowLongAgoItStartedAsync`                                    | Fact | A turn is live on its heartbeat, not on how long ago it started.                                                                   |

### AskJoobyRunMonitorScenarioTests

`Jube.Test.AskJooby.RunMonitor.AskJoobyRunMonitorScenarioTests` — 3 tests. Category: AskJooby. Collection: Database.

| Test                                                                                     | Kind | Verifies                                                                                               |
|------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `AScriptedTurnAppearsInTheListWithItsAskStampStateAndCountsAndInTheDetailAsOneNodeAsync` | Fact | A scripted turn appears in the list with its ask stamp state and counts and in the detail as one node. |
| `ATurnWrappedUpAtTheCallLimitShowsAsWrappedUpWithItsStopReasonAndBadgeAsync`             | Fact | A turn wrapped up at the call limit shows as wrapped up with its stop reason and badge.                |
| `APlannedTurnShowsItsPlanItsDelegationAndTheStepItServedAsync`                           | Fact | A planned turn shows its plan its delegation and the step it served.                                   |

### LiveTurnRegistryTests

`Jube.Test.AskJooby.TurnControl.LiveTurnRegistryTests` — 9 tests. Category: Unit.

| Test                                                              | Kind | Verifies                                                                                                     |
|-------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------|
| `ARegisteredTurnIsFoundByRunAndByConversationUntilItIsDisposed`   | Fact | A registered turn is found by run and by conversation until it is disposed.                                  |
| `DisposingAnOlderTurnDoesNotRemoveANewerOneOnTheSameConversation` | Fact | Disposing an older turn does not remove a newer one on the same conversation.                                |
| `TheFirstStopIsGracefulAndMarksTheGovernorUserStopped`            | Fact | The first stop is graceful, marks the governor user stopped and cancels its user stop token without forcing. |
| `TheSecondStopForcesAndTheThirdChangesNothing`                    | Fact | The second stop forces the turn and cancels the forced token, and a third changes nothing.                   |
| `AUserStopOverridesAHardReasonThatWasAlreadyClaimed`              | Fact | A user stop overrides a hard reason that was already claimed.                                                |
| `AnotherLimitNeverOverridesAUserStop`                             | Fact | Another limit never overrides a user stop.                                                                   |
| `SteeringPassesTheGuidanceToTheTurnsOwnSink`                      | Fact | Steering passes the guidance to the turn's own sink.                                                         |
| `AWakeReleasesAListenerOnTheSameConversationOnlyAsync`            | Fact | A wake releases a listener on the same conversation only.                                                    |
| `AListenerThatIsDisposedIsNoLongerWokenAndAWakeIsRememberedAsync` | Fact | A wake that arrives before the wait begins is not lost, and a disposed listener is no longer woken.          |

### AskJoobyTurnStopTests

`Jube.Test.AskJooby.TurnControl.AskJoobyTurnStopTests` — 6 tests. Category: AskJooby. Collection: Database.

| Test                                                                           | Kind | Verifies                                                                                                                                                                                                                                       |
|--------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `StopEndsAHungTurnWithAnAnswerTheBannerAndUserStoppedAsync`                    | Fact | A stop from the chat ends a hung turn within the wrap-up time with an answer, the banner and the stop reason UserStopped, leaving no run or tool call row running, with the stop and wrap-up events, the health flag and the consumed command. |
| `AnAdministratorWithControlCanStopSomeoneElsesTurnAsync`                       | Fact | An administrator with the control permission can stop someone else's turn and the stop is attributed to the administrator.                                                                                                                     |
| `StopOnAModelThatCannotWrapUpPrintsTheDeterministicDigestWithoutTheModelAsync` | Fact | When the model cannot wrap up in time the deterministic digest is printed from the record and the wrap-up event says it was used.                                                                                                              |
| `ASecondStopForcesAModelThatNeverWrapsUpAndIsRecordedAsCancelledAsync`         | Fact | A second stop forces a model that never wraps up, ends the turn with the digest, records Cancelled and keeps both stop events.                                                                                                                 |
| `StopOnAFinishedTurnIsAHarmlessNoOpThatReturnsItsFinalStateAsync`              | Fact | A stop on a finished turn writes nothing and returns its final state.                                                                                                                                                                          |
| `ATurnHeartbeatAdvancesWhileItIsAliveAsync`                                    | Fact | A live turn's heartbeat is stamped when it starts and advances while it is alive.                                                                                                                                                              |

### AskJoobyTurnControlServiceTests

`Jube.Test.AskJooby.TurnControl.AskJoobyTurnControlServiceTests` — 15 tests. Category: AskJooby. Collection: Database.

| Test                                                                                              | Kind   | Verifies                                                                                                                           |
|---------------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------|
| `AnotherTenantsAdministratorGetsNotFoundOnEveryRouteAsync`                                        | Fact   | Another tenant's administrator gets not found on stop and steer and nothing is written.                                            |
| `SomeoneWhoIsNeitherTheOwnerNorHoldsControlIsForbiddenAsync`                                      | Fact   | Someone who is neither the owner nor holds control is forbidden and nothing is written.                                            |
| `AnAnonymousCallerIsNotAuthenticatedAsync`                                                        | Fact   | An anonymous caller is not authenticated.                                                                                          |
| `TheOwnerWithoutControlCanStopAndSteerTheirOwnTurnAsync`                                          | Fact   | The owner without control can stop and steer their own turn, in their own words, and the steer is a nudge on the transcript.       |
| `AnAdministratorsSteerIsAttributedInTheCommandAndOnTheTranscriptAsync`                            | Fact   | An administrator's steer is attributed in the command and as a line on the transcript.                                             |
| `BlankGuidanceIsRefusedAsync`                                                                     | Theory | Blank guidance is refused and nothing is written.                                                                                  |
| `GuidanceOverTheLimitIsRefusedAsync`                                                              | Fact   | Guidance over 2,000 characters is refused.                                                                                         |
| `GuidanceThatTripsTheInjectionGuardIsRefusedWithoutSayingWhyAsync`                                | Fact   | Guidance that trips the injection guard is refused with a plain message that gives no detail, and nothing is written.              |
| `AFinishedTurnAnswersWithItsStateAndWritesNothingAsync`                                           | Theory | A completed, wrapped up or abandoned turn answers a stop or a steer with its state and writes nothing.                             |
| `ATurnWhoseHeartbeatHasLapsedCannotBeStoppedBecauseNothingIsListeningAsync`                       | Fact   | A turn whose heartbeat has lapsed is abandoned and a stop on it is a no-op.                                                        |
| `AStopTypedBeforeTheTurnsFirstRunExistsIsStillQueuedForItAsync`                                   | Fact   | A stop typed before the turn's first run exists is queued against the conversation.                                                |
| `ALandlordControlsAnotherTenantsTurnOnlyAfterSwitchingIntoItAsync`                                | Fact   | A landlord controls another tenants turn only after switching into it.                                                             |
| `AStopAndASteerEachWriteExactlyOneAuditLineNamingTheOperationAndNothingIsAuditedWhenRefusedAsync` | Fact   | A steer and a stop each write exactly one audit line naming the operation, the actor and the run, and a refused steer writes none. |
| `APreCancelledTokenStopsStopSteerAndStopConversationWithOperationCancelledAsync`                  | Fact   | A token that is already cancelled stops stop, steer and stop conversation with operation cancelled and records no command.         |
| `AnUnknownUserAndAUserWithNoTenantAreNotAuthenticatedAsync`                                       | Fact   | A user the system does not know and a user with no tenant are refused as not authenticated.                                        |

### AskJoobyTurnClaimTests

`Jube.Test.AskJooby.TurnControl.AskJoobyTurnClaimTests` — 5 tests. Category: AskJooby. Collection: Database.

| Test                                                             | Kind | Verifies                                                                         |
|------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `OnlyOneOfManyConcurrentStartersClaimsTheConversationAsync`      | Fact | Only one of many concurrent starters claims the conversation.                    |
| `AHeldClaimIsVisibleToOtherNodesAndReleasedWhenTheTurnEndsAsync` | Fact | A held claim is visible to other nodes and released when the turn ends.          |
| `AClaimWhoseHolderStoppedHeartbeatingCanBeTakenOverAsync`        | Fact | A claim whose holder stopped heartbeating can be taken over.                     |
| `AnotherTenantCannotClaimOrSeeAConversationsTurnAsync`           | Fact | Another tenant cannot claim or see a conversation's turn.                        |
| `EndingTheTurnConsumesCommandsLeftBehindAsync`                   | Fact | Ending the turn consumes commands left behind so they cannot stop the next turn. |

### AskJoobyAbandonedTurnSweepTests

`Jube.Test.AskJooby.TurnControl.AskJoobyAbandonedTurnSweepTests` — 2 tests. Category: AskJooby. Collection: Database.

| Test                                                                               | Kind | Verifies                                                                                                                                                                         |
|------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ATurnWhoseHeartbeatLapsedIsClosedAsAbandonedWithItsChildrenAndOpenToolCallsAsync` | Fact | A turn whose heartbeat lapsed is closed as abandoned with its descendants and open tool calls failed, a fresh heartbeat is left alone, and the monitor shows Abandoned and Live. |
| `ASweepIsIdempotentAndLeavesFinishedTurnsAloneAsync`                               | Fact | A sweep is idempotent and leaves finished turns alone.                                                                                                                           |

### AskJoobyTwoNodeTurnTests

`Jube.Test.AskJooby.TurnControl.AskJoobyTwoNodeTurnTests` — 6 tests. Category: AskJooby. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                                                                                                                         |
|-----------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `StopIssuedOnNodeBStopsATurnRunningOnNodeAByPollingAsync`                         | Fact | Two service instances sharing the database: a stop issued on node B stops the turn running on node A through the polling fallback.                                                               |
| `StopIssuedOnNodeBStopsATurnRunningOnNodeAThroughTheRespWakeUpAsync`              | Fact | The same stop reaches node A through the Resp wake-up, with the poll interval set longer than the test allows. Skipped unless JubeTestRespConnectionString is set.                               |
| `ASecondMessageOnNodeBIsAGuidanceNudgeNotACompetingTurnByPollingAsync`            | Fact | A second message on node B while node A runs becomes a guidance nudge consumed once by node A, starts no second turn on the conversation, and reaches node A's next model call, through polling. |
| `ASecondMessageOnNodeBIsAGuidanceNudgeNotACompetingTurnThroughTheRespWakeUpAsync` | Fact | The same nudge through the Resp wake-up. Skipped unless JubeTestRespConnectionString is set.                                                                                                     |
| `ASteerFromNodeBAppearsInNodeAsNextModelCallByPollingAsync`                       | Fact | An administrator's steer issued on node B appears, attributed, in node A's next model call, with the transcript step and the event, through polling.                                             |
| `ASteerFromNodeBAppearsInNodeAsNextModelCallThroughTheRespWakeUpAsync`            | Fact | The same steer through the Resp wake-up. Skipped unless JubeTestRespConnectionString is set.                                                                                                     |

### AskJoobyStoppedTurnSwallowTests

`Jube.Test.AskJooby.TurnControl.AskJoobyStoppedTurnSwallowTests` — 2 tests.
Category: Unit.

| Test                                                            | Kind | Verifies                                                                  |
|-----------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `AStoppedTurnWhoseStreamFailsToEndCleanlyIsLoggedNotSwallowed`  | Fact | A stopped turn whose stream fails to end cleanly is logged not swallowed. |
| `ACancellationOfTheAbandonedMoveRemainsTheExpectedQuietOutcome` | Fact | A cancellation of the abandoned move remains the expected quiet outcome.  |

### AskJoobySettingResourceLocalisationTests

`Jube.Test.AskJooby.Settings.AskJoobySettingResourceLocalisationTests` — 2 tests. Category: Unit.

| Test                                                                             | Kind   | Verifies                                                                                       |
|----------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------|
| `TheEnglishFileHoldsALabelAndADescriptionForEveryCatalogueSettingAndNothingElse` | Fact   | The english file holds a label and a description for every catalogue setting and nothing else. |
| `EveryLanguageHasExactlyTheSameKeysAsEnglishAndIsTranslatedNotCopied`            | Theory | Every language has exactly the same keys as english and is translated not copied.              |

### AskJoobyTurnPlanScenarioTests

`Jube.Test.AskJooby.Planning.AskJoobyTurnPlanScenarioTests` — 12 tests. Category: AskJooby. Collection: Database.

| Test                                                                                            | Kind | Verifies                                                                                                      |
|-------------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------|
| `TheAnchorIsInTheModelsMessagesAtCallsTwoFiveAndNineAndNeverInTheSavedHistoryAsync`             | Fact | The anchor is in the models messages at calls two five and nine and never in the saved history.               |
| `TheAnchorCadenceFollowsTheSettingAsync`                                                        | Fact | The anchor cadence follows the setting.                                                                       |
| `AnchorModeOffAddsNothingAsync`                                                                 | Fact | Anchor mode off adds nothing.                                                                                 |
| `AnchorModeOnDelegationAnchorsOnlyAfterASpecialistReportsAsync`                                 | Fact | Anchor mode on delegation anchors only after a specialist reports.                                            |
| `ASpecialistsFirstMessageCarriesTheVerbatimAskAndTheParentsSliceAsync`                          | Fact | A specialists first message carries the verbatim ask and the parents slice.                                   |
| `TheAskPassedToASpecialistIsCutAtTheSettingAsync`                                               | Fact | The ask passed to a specialist is cut at the setting.                                                         |
| `APlanUpdateMovesTheMarksAndAReplanBeyondTheCapIsRefusedLeavingThePlanAndStoringTheReasonAsync` | Fact | A plan update moves the marks and a replan beyond the cap is refused leaving the plan and storing the reason. |
| `RequiredModeRefusesTheFirstSpawnOnceAndAcceptsItAfterAPlanAsync`                               | Fact | Required mode refuses the first spawn once and accepts it after a plan.                                       |
| `RequiredModeNeverRefusesTwiceAndTheThirdToolCallIsAlsoCoveredAsync`                            | Fact | Required mode never refuses twice and the third tool call is also covered.                                    |
| `AdvisoryModeOnlyCountsAnUnplannedSpawnAsync`                                                   | Fact | Advisory mode only counts an unplanned spawn.                                                                 |
| `AOneCallTurnAndAPlanlessTurnCarryNoAnchorAndTheAnchorStaysBoundedAsync`                        | Fact | A one call turn and a planless turn carry no anchor and the anchor stays bounded.                             |
| `RequiredModeARefusedRepeatableCallRunsForRealOnceAPlanExistsAsync`                             | Fact | Required mode a refused repeatable call runs for real once a plan exists.                                     |

### TurnAnchorChatClientTests

`Jube.Test.AskJooby.Planning.TurnAnchorChatClientTests` — 8 tests. Category: Unit.

| Test                                                                | Kind | Verifies                                                                  |
|---------------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `NothingIsAddedWhenThereIsNoPlanAsync`                              | Fact | Nothing is added when there is no plan.                                   |
| `NothingIsAddedOnTheFirstCallEvenWithAPlanAsync`                    | Fact | Nothing is added on the first call even with a plan.                      |
| `TheAnchorIsAppendedAtTheTailAndTheCallersListIsLeftAloneAsync`     | Fact | The anchor is appended at the tail and the callers list is left alone.    |
| `ASteerIsKeptLastAndTheAnchorGoesJustBeforeItAsync`                 | Fact | A steer is kept last and the anchor goes just before it.                  |
| `ADelegationResultAnchorsEvenOffTheScheduleAsync`                   | Fact | A delegation result anchors even off the schedule.                        |
| `AnOverlongAskIsCutAtTheSettingAsync`                               | Fact | An overlong ask is cut at the setting.                                    |
| `ASpecialistsAnchorSaysItIsItsAssignmentAndUsesItsStablesPlanAsync` | Fact | A specialists anchor says it is its assignment and uses its stables plan. |
| `ModeOffAddsNothingAsync`                                           | Fact | Mode off adds nothing.                                                    |

### PlanRequiringAiFunctionTests

`Jube.Test.AskJooby.Planning.PlanRequiringAiFunctionTests` — 5 tests. Category: Unit.

| Test                                                                  | Kind | Verifies                                                                       |
|-----------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `TheFirstSpawnWithoutAPlanIsRefusedOnceAndThenTheClaimIsGoneAsync`    | Fact | The first spawn without a plan is refused once and then the claim is gone.     |
| `TheThirdOtherToolCallWithoutAPlanIsRefusedButTheFirstTwoAreNotAsync` | Fact | The third other tool call without a plan is refused but the first two are not. |
| `APlanTurnsTheRefusalOffAndWritingThePlanIsNeverRefusedAsync`         | Fact | A plan turns the refusal off and writing the plan is never refused.            |
| `TheThirdCallOfABatchStartedTogetherIsRefusedAsync`                   | Fact | The third call of a batch started together is refused.                         |
| `CallsThatTheGateNeverCountsDoNotBringTheRefusalForwardAsync`         | Fact | Calls that the gate never counts do not bring the refusal forward.             |

### PlanningThinkingAndChildAskTests

`Jube.Test.AskJooby.Planning.PlanningThinkingAndChildAskTests` — 3 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                   |
|-----------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `OnlyTheFirstCallIsGivenTheThinkingOptionsAndTheCallersOptionsAreNotChangedAsync` | Fact | Only the first call is given the thinking options and the callers options are not changed. |
| `TheChildIsGivenTheAskVerbatimAboveItsSliceAndTheReportShape`                     | Fact | The child is given the ask verbatim above its slice and the report shape.                  |
| `TheAskIsCutAtTheLimitAndNothingIsWrappedWhenThereIsNoAsk`                        | Fact | The ask is cut at the limit and nothing is wrapped when there is no ask.                   |

### PlanningContractTests

`Jube.Test.AskJooby.Planning.PlanningContractTests` — 4 tests. Category: Unit.

| Test                                                        | Kind   | Verifies                                                              |
|-------------------------------------------------------------|--------|-----------------------------------------------------------------------|
| `TheEventKindsTheAgentWritesAreTheKindsTheTableHolds`       | Fact   | The event kinds the agent writes are the kinds the table holds.       |
| `TheDefaultsInTheOptionsRecordAreTheDefaultsInTheCatalogue` | Fact   | The defaults in the options record are the defaults in the catalogue. |
| `AnEnvironmentValueIsReadThroughTheSettingsIntoTheOptions`  | Fact   | An environment value is read through the settings into the options.   |
| `TheModeSettingsCannotHoldAValueTheEnumDoesNotKnow`         | Theory | The mode settings cannot hold a value the enum does not know.         |

### DelegationPolicyTests

`Jube.Test.AskJooby.Delegation.DelegationPolicyTests` — 16 tests. Category: Unit.

| Test                                                                                       | Kind   | Verifies                                                                                                     |
|--------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------|
| `TaskTokenOverlapIsTheShareOfWordsTheTwoTasksHaveInCommon`                                 | Theory | Task token overlap is the share of words the two tasks have in common.                                       |
| `ASecondSpawnOfTheSameSpecialistOnANearIdenticalTaskIsADuplicateThatShowsTheEarlierReport` | Fact   | A second spawn of the same specialist on a near identical task is a duplicate that shows the earlier report. |
| `ADifferentSpecialistOrADifferentTaskIsNotADuplicate`                                      | Fact   | A different specialist or a different task is not a duplicate.                                               |
| `TheOverlapThresholdIsTheSettingAndAnOverlapJustBelowItIsAllowed`                          | Fact   | The overlap threshold is the setting and an overlap just below it is allowed.                                |
| `ADuplicateStillReportsWhenTheEarlierReportIsNotBackYet`                                   | Fact   | A duplicate still reports when the earlier report is not back yet.                                           |
| `TheSeventhSpawnFromOneAgentIsRefusedWhileAnotherAgentStillHasItsOwnAllowance`             | Fact   | The seventh spawn from one agent is refused while another agent still has its own allowance.                 |
| `ARefusedSpawnDoesNotUseUpTheAllowance`                                                    | Fact   | A refused spawn does not use up the allowance.                                                               |
| `ARootSpawnThatMatchesAnOpenStepByStableIsOnPlanAndCarriesTheStepNumber`                   | Fact   | A root spawn that matches an open step by stable is on plan and carries the step number.                     |
| `AnExactSpecialistMatchBeatsAStableMatchAndAnInProgressStepBeatsAPendingOne`               | Fact   | An exact specialist match beats a stable match and an in progress step beats a pending one.                  |
| `ASpawnWithNoOpenMatchingStepIsRefusedOnceThenAllowedAndMarkedOffPlan`                     | Fact   | A spawn with no open matching step is refused once then allowed and marked off plan.                         |
| `ARepeatOfAnOffPlanSpawnIsStillCaughtAsADuplicate`                                         | Fact   | A repeat of an off plan spawn is still caught as a duplicate.                                                |
| `WithNoPlanOrBelowTheRootNothingIsRefusedForBeingOffPlan`                                  | Theory | With no plan or below the root nothing is refused for being off plan.                                        |
| `TheReportExcerptKeepsThreeLinesAndDropsTheTurnTally`                                      | Fact   | The report excerpt keeps three lines and drops the turn tally.                                               |
| `TheOptionsComeFromTheSettingsSnapshotWithTheDocumentedDefaults`                           | Fact   | The options come from the settings snapshot with the documented defaults.                                    |
| `TheGeneralPromptIsSplitIntoLabelledParagraphsInAFixedOrder`                               | Fact   | The general prompt is split into labelled paragraphs in a fixed order.                                       |
| `TheGeneralPromptSaysToDelegateForLiveDataOrChangeAndNoLongerHandsOverBeforeAnySearching`  | Fact   | The general prompt says to delegate for live data or change and no longer hands over before any searching.   |

### AskJoobyDelegationScenarioTests

`Jube.Test.AskJooby.Delegation.AskJoobyDelegationScenarioTests` — 6 tests. Category: AskJooby. Collection: Database.

| Test                                                                                                     | Kind | Verifies                                                                                                            |
|----------------------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------|
| `OverDelegationSpawningTheSameSpecialistThreeTimesStartsOneChildAndTheOthersReturnTheEarlierReportAsync` | Fact | Over delegation spawning the same specialist three times starts one child and the others return the earlier report. |
| `TheSeventhSpawnFromOneAgentIsRefusedWithTheStandardMessageAndTheTurnStillCompletesAsync`                | Fact | The seventh spawn from one agent is refused with the standard message and the turn still completes.                 |
| `ADepthZeroOffPlanSpawnIsRefusedOnceThenAllowedAndMarkedOffPlanOnTheChildRunAsync`                       | Fact | A depth zero off plan spawn is refused once then allowed and marked off plan on the child run.                      |
| `AnAlignedSpawnMovesTheStepToInProgressAndOnReturnToReturnedAndTheAnchorShowsItAsync`                    | Fact | An aligned spawn moves the step to in progress and on return to returned and the anchor shows it.                   |
| `ATurnWithNoPlanSpawnsAsBeforeAndRecordsNoAlignmentAsync`                                                | Fact | A turn with no plan spawns as before and records no alignment.                                                      |
| `TheOverlapThresholdIsReadFromTheSettingsAsync`                                                          | Fact | The overlap threshold is read from the settings.                                                                    |

### TurnPlanMoveTests

`Jube.Test.AskJooby.Planning.TurnPlanMoveTests` — 4 tests. Category: Unit.

| Test                                                               | Kind   | Verifies                                                                         |
|--------------------------------------------------------------------|--------|----------------------------------------------------------------------------------|
| `MovingAStepFromAnAllowedStatusMakesANewRevisionWithOneChange`     | Fact   | Moving a step from an allowed status makes a new revision with one change.       |
| `AStepThatIsSettledIsNotMovedBackToReturned`                       | Theory | A step that is settled is not moved back to returned.                            |
| `AMoveToTheStatusTheStepAlreadyHasOrOutsideThePlanDoesNothing`     | Fact   | A move to the status the step already has or outside the plan does nothing.      |
| `AReturnedStepIsTheCurrentOneUntilItIsCheckedButNeverCountsAsDone` | Fact   | A returned step is the current one until it is checked but never counts as done. |

### AnaphoricMessageTests

`Jube.Test.AskJooby.RoutingAndContext.AnaphoricMessageTests` — 3 tests. Category: Unit.

| Test                                             | Kind   | Verifies                                                  |
|--------------------------------------------------|--------|-----------------------------------------------------------|
| `AMessageThatPointsBackAtTheLastTurnIsAnaphoric` | Theory | A message that points back at the last turn is anaphoric. |
| `AMessageThatCarriesItsOwnSubjectIsNotAnaphoric` | Theory | A message that carries its own subject is not anaphoric.  |
| `ANullMessageIsNotAnaphoric`                     | Fact   | A null message is not anaphoric.                          |

### ConversationRoutingTests

`Jube.Test.AskJooby.RoutingAndContext.ConversationRoutingTests` — 12 tests. Category: Unit.

| Test                                                                                   | Kind | Verifies                                                                                                |
|----------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------|
| `WithStickyRoutingOffNothingIsKept`                                                    | Fact | With sticky routing off nothing is kept.                                                                |
| `WithNoPreviousAgentNothingIsKept`                                                     | Fact | With no previous agent nothing is kept.                                                                 |
| `TheGeneralistIsNeverKeptBecauseItIsWhatRoutingFallsBackTo`                            | Fact | The generalist is never kept because it is what routing falls back to.                                  |
| `AnAgentThatIsNoLongerACandidateIsNotKept`                                             | Fact | An agent that is no longer a candidate is not kept.                                                     |
| `AShortMessageStaysWithTheLastAgentEvenWithoutEmbeddings`                              | Fact | A short message stays with the last agent even without embeddings.                                      |
| `AShortMessageThatClearlyBelongsElsewhereIsRoutedThere`                                | Fact | A short message that clearly belongs elsewhere is routed there.                                         |
| `AShortMessageWithOnlyWeakOtherScoresStays`                                            | Fact | A short message with only weak other scores stays.                                                      |
| `ALongMessageThatPointsBackStays`                                                      | Fact | A long message that points back stays.                                                                  |
| `ALongMessageCloseEnoughInMeaningToTheLastAgentStays`                                  | Fact | A long message close enough in meaning to the last agent stays.                                         |
| `ALongMessageBelowTheFloorIsRoutedOnItsOwn`                                            | Fact | A long message below the floor is routed on its own.                                                    |
| `ALongMessageClearlyAboutAnotherSubjectIsRoutedThereEvenIfTheLastAgentIsAboveTheFloor` | Fact | A long message clearly about another subject is routed there even if the last agent is above the floor. |
| `ALongSelfContainedMessageWithoutEmbeddingsIsRoutedOnItsOwn`                           | Fact | A long self contained message without embeddings is routed on its own.                                  |

### CompactionPlannerTests

`Jube.Test.AskJooby.RoutingAndContext.CompactionPlannerTests` — 6 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                           |
|----------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `BelowBothTriggersNothingIsPlanned`                                  | Fact | Below both triggers nothing is planned.                                            |
| `TheMessageTriggerFoldsEverythingExceptTheKeptTail`                  | Fact | The message trigger folds everything except the kept tail.                         |
| `TheCharacterTriggerAlsoFires`                                       | Fact | The character trigger also fires.                                                  |
| `WhenEverythingIsKeptThereIsNothingToFoldAndNothingIsPlanned`        | Fact | When everything is kept there is nothing to fold and nothing is planned.           |
| `AnEarlierSummaryIsCarriedIntoTheNextOneAndTheKeptTailIsNotRefolded` | Fact | An earlier summary is carried into the next one and the kept tail is not refolded. |
| `AKeptCountOfZeroFoldsTheLot`                                        | Fact | A kept count of zero folds the lot.                                                |

### CompactionSummaryTests

`Jube.Test.AskJooby.RoutingAndContext.CompactionSummaryTests` — 8 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                                   |
|-----------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `ThePromptNamesEverySectionExceptTheLastAskWhichCodeAdds`                   | Fact | The prompt names every section except the last ask which code adds.                        |
| `TheUnstructuredPromptIsTheOldPlainProseOne`                                | Fact | The unstructured prompt is the old plain prose one.                                        |
| `AWellFormedSummaryKeepsItsSectionsAndTheLastAskIsReplacedByTheVerbatimOne` | Fact | A well formed summary keeps its sections and the last ask is replaced by the verbatim one. |
| `AMissingHeadingIsAddedWithNoneRecordedRatherThanLeftOut`                   | Fact | A missing heading is added with none recorded rather than left out.                        |
| `ProseWithoutAnyHeadingIsKeptUnderEstablishedFacts`                         | Fact | Prose without any heading is kept under established facts.                                 |
| `HeadingsWrittenWithNumbersAndColonsAreStillRecognised`                     | Fact | Headings written with numbers and colons are still recognised.                             |
| `UnstructuredSummariesAreReturnedAsTheModelWroteThem`                       | Fact | Unstructured summaries are returned as the model wrote them.                               |
| `AnEmptyLastAskIsRecordedAsNoneRecorded`                                    | Fact | An empty last ask is recorded as none recorded.                                            |

### ConversationRouterTests

`Jube.Test.AskJooby.RoutingAndContext.ConversationRouterTests` — 6 tests. Category: AskJooby.

| Test                                                                     | Kind | Verifies                                                                           |
|--------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `AFollowUpStaysWithTheLastAgentAndNoModelIsAskedAsync`                   | Fact | A follow up stays with the last agent and no model is asked.                       |
| `AClearChangeOfSubjectIsStillRoutedToItsOwnAgentAsync`                   | Fact | A clear change of subject is still routed to its own agent.                        |
| `WithStickyRoutingOffTheSameFollowUpFallsThroughToTheModelAsync`         | Fact | With sticky routing off the same follow up falls through to the model.             |
| `TheModelStageIsToldWhichAgentAnsweredLastAndHowItsReplyBeganAsync`      | Fact | The model stage is told which agent answered last and how its reply began.         |
| `TheModelStageSaysNothingAboutAPreviousTurnWhenThereWasNoneAsync`        | Fact | The model stage says nothing about a previous turn when there was none.            |
| `ADomainAgentCanHandBackToTheGeneralistSoAGeneralFollowUpIsNotKeptAsync` | Fact | A domain agent can hand back to the generalist so a general follow up is not kept. |

### RoutingAndContextScenarioTests

`Jube.Test.AskJooby.RoutingAndContext.RoutingAndContextScenarioTests` — 10 tests. Category: AskJooby. Collection: Database.

| Test                                                                                           | Kind | Verifies                                                                                                   |
|------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------|
| `R1AFollowUpStaysWithTheLastAgentWithNoModelCallAndAClearChangeOfSubjectStillMovesAsync`       | Fact | R1 a follow up stays with the last agent with no model call and a clear change of subject still moves.     |
| `R1TheFollowUpIsRecordedWithTheStageAndTheLastAgentsScoreAsync`                                | Fact | R1 the follow up is recorded with the stage and the last agents score.                                     |
| `R1WithStickyRoutingTurnedOffTheSameFollowUpGoesToTheModelAsync`                               | Fact | R1 with sticky routing turned off the same follow up goes to the model.                                    |
| `R2TheModelStageSeesTheFirstThreeHundredCharactersOfTheLastReplyAndTheLastAgentAsync`          | Fact | R 2 the model stage sees the first three hundred characters of the last reply and the last agent.          |
| `C1AfterCompactionTheWindowIsTheSummaryPlusTheLastSixMessagesAndTheSummaryHasTheHeadingsAsync` | Fact | C1 after compaction the window is the summary plus the last six messages and the summary has the headings. |
| `C1AFailingSummariserLeavesTheWindowUnchangedAndRecordsAnEventAsync`                           | Fact | C1 a failing summariser leaves the window unchanged and records an event.                                  |
| `C1ASummariserThatNeverAnswersTimesOutAndRecordsATimeoutEventAsync`                            | Fact | C1 a summariser that never answers times out and records a timeout event.                                  |
| `C1AnEmptySummaryIsAFailureEventAndNotASilentSkipAsync`                                        | Fact | C1 an empty summary is a failure event and not a silent skip.                                              |
| `C1WithTheStructuredSummaryOffTheModelsProseIsStoredAsWrittenAsync`                            | Fact | C1 with the structured summary off the models prose is stored as written.                                  |
| `C1TheNumberOfMessagesKeptWordForWordFollowsTheSettingAsync`                                   | Fact | C1 the number of messages kept word for word follows the setting.                                          |

### DriftDetectorTests

`Jube.Test.AskJooby.Drift.DriftDetectorTests` — 19 tests. Category: AskJooby.

| Test                                                              | Kind   | Verifies                                                                        |
|-------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `OffPlanSpawnsFireAtTheLimitAndNotBelowIt`                        | Theory | Off plan spawns fire at the limit and not below it.                             |
| `APlanThatHasNotMovedFiresTheStallSignalAtTheLimitAndNotBelowIt`  | Theory | A plan that has not moved fires the stall signal at the limit and not below it. |
| `ARunOfCallsThatLearnNothingFiresAtTheLimitAndNotBelowIt`         | Theory | A run of calls that learn nothing fires at the limit and not below it.          |
| `NoPlanWhereOneIsDueFiresOnlyWhenThereIsNoPlan`                   | Theory | No plan where one is due fires only when there is no plan.                      |
| `NothingFiresInTheFirstThreeModelCalls`                           | Theory | Nothing fires in the first three model calls.                                   |
| `AnExemptTurnNeverFiresWhateverItDoes`                            | Fact   | An exempt turn never fires whatever it does.                                    |
| `ModeOffNeverFires`                                               | Fact   | Mode off never fires.                                                           |
| `ASingleSignalWhileThePlanIsAdvancingIsIgnored`                   | Fact   | A single signal while the plan is advancing is ignored.                         |
| `TwoSignalsWhileThePlanIsAdvancingAreReported`                    | Fact   | Two signals while the plan is advancing are reported.                           |
| `ObserveReportsADetectionOnceAndAgainOnlyWhenTheSignalsChange`    | Fact   | Observe reports a detection once and again only when the signals change.        |
| `SteerModeSendsExactlyOneSteerAndNeverStops`                      | Fact   | Steer mode sends exactly one steer and never stops.                             |
| `EnforceStopsOnlyOnceTheSteerWindowHasPassedWithoutRecovery`      | Theory | Enforce stops only once the steer window has passed without recovery.           |
| `APlanStepMovingAfterTheSteerIsARecoveryAndTheTurnIsNeverStopped` | Fact   | A plan step moving after the steer is a recovery and the turn is never stopped. |
| `AnAlignedSpawnAfterTheSteerIsARecovery`                          | Fact   | An aligned spawn after the steer is a recovery.                                 |
| `NewEvidenceAfterTheSteerIsARecovery`                             | Fact   | New evidence after the steer is a recovery.                                     |
| `APlanReplannedWithAReasonResetsTheDetectorAndRearmsOneSteer`     | Fact   | A plan replanned with a reason resets the detector and rearms one steer.        |
| `APlanReplannedWithoutAReasonDoesNotResetTheDetector`             | Fact   | A plan replanned without a reason does not reset the detector.                  |
| `AStoppedTurnIsNotStoppedAgain`                                   | Fact   | A stopped turn is not stopped again.                                            |
| `AReplanResetsTheOffPlanCountSoOnlyNewOffPlanSpawnsCount`         | Fact   | A replan resets the off plan count so only new off plan spawns count.           |

### EvidenceNoveltyTests

`Jube.Test.AskJooby.Drift.EvidenceNoveltyTests` — 7 tests. Category: AskJooby.

| Test                                                             | Kind | Verifies                                                                        |
|------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `AResultSeenForTheFirstTimeIsNewAndResetsTheStreak`              | Fact | A result seen for the first time is new and resets the streak.                  |
| `ARepeatedResultIsNotNewEvenWhenItsWhitespaceAndCaseDiffer`      | Fact | A repeated result is not new even when its whitespace and case differ.          |
| `AFailureIsNeverNew`                                             | Fact | A failure is never new.                                                         |
| `ANothingNewSearchIsNotNew`                                      | Fact | A nothing new search is not new.                                                |
| `AReportFromAnOffPlanSpecialistIsNotNewButTheNextOnPlanReportIs` | Fact | A report from an off plan specialist is not new but the next on plan report is. |
| `AnEmptyResultIsNotNew`                                          | Fact | An empty result is not new.                                                     |
| `TheStreakCountsOnlyTheCallsSinceTheLastNewResult`               | Fact | The streak counts only the calls since the last new result.                     |

### DriftSteerMessageTests

`Jube.Test.AskJooby.Drift.DriftSteerMessageTests` — 3 tests. Category: AskJooby.

| Test                                                            | Kind | Verifies                                                                     |
|-----------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `TheSteerNamesTheAskAndTheCurrentStepAndOffersTheThreeWaysBack` | Fact | The steer names the ask and the current step and offers the three ways back. |
| `WithNoPlanTheSteerAsksForOneOrAnAnswer`                        | Fact | With no plan the steer asks for one or an answer.                            |
| `ALongAskIsCutInTheSteer`                                       | Fact | A long ask is cut in the steer.                                              |

### TurnGovernorDriftTests

`Jube.Test.AskJooby.Drift.TurnGovernorDriftTests` — 10 tests. Category: AskJooby.

| Test                                                                      | Kind | Verifies                                                                         |
|---------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `ObserveRecordsTheDetectionAndNeverSteersOrStopsAsync`                    | Fact | Observe records the detection and never steers or stops.                         |
| `SteerSendsOneSteerNamingTheAskAndTheCurrentStepAsync`                    | Fact | Steer sends one steer naming the ask and the current step.                       |
| `EnforceForcesTheDriftStopOnceTheWindowHasPassedAndThenStaysStoppedAsync` | Fact | Enforce forces the drift stop once the window has passed and then stays stopped. |
| `ATrainingSpecialistExemptsTheTurnAsync`                                  | Fact | A training specialist exempts the turn.                                          |
| `ExemptFromDriftSilencesTheDetectorAsync`                                 | Fact | Exempt from drift silences the detector.                                         |
| `AGovernorWithNoDriftOptionsDoesNothingAsync`                             | Fact | A governor with no drift options does nothing.                                   |
| `ARefusedOffPlanSpawnIsNotCountedAsync`                                   | Fact | A refused off plan spawn is not counted.                                         |
| `AlignedSpawnsKeepAPlanFromStallingAsync`                                 | Fact | Aligned spawns keep a plan from stalling.                                        |
| `ASoftSteerRemembersWhichLimitItWasFor`                                   | Fact | A soft steer remembers which limit it was for.                                   |
| `TheDriftReasonHasStoredValueSixteenAndItsOwnWords`                       | Fact | The drift reason has stored value sixteen and its own words.                     |

### AskJoobyDriftScenarioTests

`Jube.Test.AskJooby.Drift.AskJoobyDriftScenarioTests` — 13 tests. Category: AskJooby. Collection: Database.

| Test                                                                                      | Kind   | Verifies                                                                                             |
|-------------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `W1WanderInObserveModeRecordsTheDetectionAndRunsToCompletionWithoutASteerAsync`           | Fact   | W1 wander in observe mode records the detection and runs to completion without a steer.              |
| `W1WanderInSteerModeSendsExactlyOneSteerWithTheAskAndTheCurrentStepAsync`                 | Fact   | W1 wander in steer mode sends exactly one steer with the ask and the current step.                   |
| `W1WanderInEnforceModeStopsWithDriftOnceTheModelIgnoresTheSteerAndStillAnswersAsync`      | Fact   | W1 wander in enforce mode stops with drift once the model ignores the steer and still answers.       |
| `W2ATurnThatObeysTheSteerIsNotStoppedAndRecordsOneSteerAndCompletesAsync`                 | Fact   | W2 a turn that obeys the steer is not stopped and records one steer and completes.                   |
| `W3AGoodLongPlannedTurnProducesNoDriftEventsAtTheDefaultThresholdsEvenInEnforceModeAsync` | Fact   | W3 a good long planned turn produces no drift events at the default thresholds even in enforce mode. |
| `W3AStalledPlanFiresTheSignalAtTheThresholdAndNotOneBelowItAsync`                         | Theory | W3 a stalled plan fires the signal at the threshold and not one below it.                            |
| `W4ATurnDirectedByAGraphWorkflowIsExemptEvenWhenItWandersAsync`                           | Fact   | W4 a turn directed by a graph workflow is exempt even when it wanders.                               |
| `W4AnAnalyticsTrainingTurnIsExemptEvenWhenItWandersAsync`                                 | Fact   | W4 an analytics training turn is exempt even when it wanders.                                        |
| `W5ATwoCallTurnWithNoPlanProducesNoDriftEventsAsync`                                      | Fact   | W5 a two call turn with no plan produces no drift events.                                            |
| `ATurnWithNoPlanThatKeepsWorkingRecordsTheNoPlanSignalAsync`                              | Fact   | A turn with no plan that keeps working records the no plan signal.                                   |
| `DriftModeOffRecordsNothingWhateverTheTurnDoesAsync`                                      | Fact   | Drift mode off records nothing whatever the turn does.                                               |
| `ASoftSteerIsRecordedAsAnEventNamingTheLimitItWasForAsync`                                | Fact   | A soft steer is recorded as an event naming the limit it was for.                                    |
| `TheDriftBadgeAppearsOnATurnThatDriftedAsync`                                             | Fact   | The drift badge appears on a turn that drifted.                                                      |

### RagSearchToolRelevanceTests

`Jube.Test.AskJooby.Relevance.RagSearchToolRelevanceTests` — 6 tests. Category: AskJooby.

| Test                                                                   | Kind | Verifies                                                                                                                                                                                  |
|------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ABiteBelowTheFloorIsLeftOutAndTheOthersCarryTheirScoreAsync`          | Fact | With a floor of zero, a Bite the reranker scored below it is not returned, the Bite above it is shown with its relevance score, and the heading says one lower scoring Bite was left out. |
| `WhenNothingClearsTheFloorTheToolSaysNoSufficientlyRelevantBitesAsync` | Fact | When every Bite is below the floor the tool returns the plain no sufficiently relevant Bites message with the best score and the floor, and none of the Bite text.                        |
| `WithoutAFloorEveryBiteIsReturnedWhateverItsScoreAsync`                | Fact | With no floor set, deeply negative scores are still returned and no none relevant message appears.                                                                                        |
| `ABiteThatTheRerankerNeverScoredIsNotJudgedAgainstTheFloorAsync`       | Fact | A Bite that came back from the fused search without being reranked is not compared with the floor and shows no relevance line, because its score is on a different scale.                 |
| `TheCriticalContextWrapperIsReplacedByAPlainHeadingAsync`              | Fact | The capitalised critical context markers are gone, a plain heading says the Bites are listed most relevant first, and each Bite keeps its category, kind, name and file line.             |
| `TheCodeFallbackForTheNumberOfBitesIsTheCatalogueDefault`              | Fact | The constant the code falls back to for the number of Bites is three.                                                                                                                     |

### ResponseValidatorOnTaskTests

`Jube.Test.AskJooby.Relevance.ResponseValidatorOnTaskTests` — 7 tests. Category: AskJooby.

| Test                                                             | Kind   | Verifies                                                                                                                                                                                             |
|------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ThePromptAsksForAddressesOnlyWhenTheCheckIsOn`                  | Fact   | The validator prompt only carries the ADDRESSES line when the check is switched on, and never the UNADDRESSED line without a plan.                                                                   |
| `APlanIsListedAndTheUnaddressedLineIsRequestedOnlyWhenOneExists` | Fact   | When a plan exists its numbered steps are put in the prompt and the validator is asked for the numbers it left unaddressed.                                                                          |
| `ParsesTheVerdictOnAPassedCheck`                                 | Theory | A passed check still yields yes, partly or no for the verdict, whatever the letter case, and unknown when the line is missing.                                                                       |
| `TheVerdictIsParsedOnAFailedCheckWithoutSwallowingTheReason`     | Fact   | On a failed check the reason, the kind, the verdict and the step numbers are each read from their own line and the reason does not run on into the verdict.                                          |
| `TheReasonStopsAtTheVerdictLineWhenThereIsNoKind`                | Fact   | A failed check with no kind line still ends its reason where the verdict line begins.                                                                                                                |
| `UnaddressedStepsAreOnlyReadFromTheUnaddressedLine`              | Fact   | Step numbers are taken from the unaddressed line only, from prose such as step 2 and step 4, and an empty line gives none.                                                                           |
| `TheNoteNamesTheUnaddressedStepsAndSaysItIsNotAFindingOfError`   | Fact   | The note names the plan steps by number and wording, ignores a number the plan does not have, says it is about relevance and not about anything being wrong, and says no steps when none were given. |

### ReviserGovernanceTests

`Jube.Test.AskJooby.Relevance.ReviserGovernanceTests` — 4 tests. Category: AskJooby.

| Test                                                                 | Kind | Verifies                                                                                                                                  |
|----------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------|
| `TheGovernorCarriesTheValidationWallClockAndTheReviseIterationLimit` | Fact | The governor made for a revision carries the validation wall clock, the revise iteration limit and a tool call limit in proportion to it. |
| `TheRevisionIsStoppedAtItsWallClock`                                 | Fact | Once the wall clock has passed, a revision is assessed as hard stopped for the wall clock.                                                |
| `TheRevisionIsStoppedAtItsIterationLimit`                            | Fact | The model call that reaches the iteration limit hard stops the revision with the call limit reason.                                       |
| `TheRevisionGetsItsOwnLedgerSoTheTurnsPlanAndCountsAreNotShared`     | Fact | Each revision counts its own tool calls, so it neither inherits nor adds to the turn it is correcting.                                    |

### AskJoobyOnTaskScenarioTests

`Jube.Test.AskJooby.Relevance.AskJoobyOnTaskScenarioTests` — 10 tests. Category: AskJooby. Collection: Database.

Whole turns with validation switched on, played by the scripted model.

| Test                                                                          | Kind   | Verifies                                                                                                                                                                                                              |
|-------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `APartialVerdictAppendsTheNoteListsTheUnaddressedStepsAndRaisesTheBadgeAsync` | Fact   | A partly verdict on a turn with a three step plan appends the note, lists steps two and three by wording, records one verdict event, sets the Off ask health flag and puts the numbered plan in the validator prompt. |
| `ANoVerdictWithoutAPlanSaysSoWithoutListingStepsAsync`                        | Fact   | A no verdict on a turn with no plan says the answer does not address the question, lists no steps and records that there was no plan.                                                                                 |
| `AYesVerdictIsRecordedForMeasurementButAddsNoNoteAndNoBadgeAsync`             | Fact   | A yes verdict is recorded as an event so it can be counted, but adds no note and no badge.                                                                                                                            |
| `WithTheCheckOffThePromptNeverAsksForAVerdictAndNothingIsRecordedAsync`       | Fact   | With the check switched off the validator is never asked for a verdict, no note is added and no event is recorded.                                                                                                    |
| `TheReviseRunIsStoppedAtItsWallClockAndHasNoWayToSendOutSpecialistsAsync`     | Fact   | A revision whose model hangs is given up on at the short validation wall clock, the original answer stands, and the revision never had a tool for sending out specialists or writing a plan.                          |
| `OneRevisionIsAllowedByDefaultThenANoteReplacesAnotherAttemptAsync`           | Fact   | With the default of one revision, an answer that fails again after its revision is kept with the note and is not revised a second time.                                                                               |
| `ASecondRevisionIsMadeWhenTheSettingAllowsItAsync`                            | Fact   | With two revisions allowed, a second revision is made, passes its check and replaces the answer.                                                                                                                      |
| `AReviseRunThatIgnoresCancellationIsAbandonedAndTheTurnStillEndsAsync`        | Fact   | A revision whose model ignores cancellation is abandoned at the validation wall clock and the turn still ends with the original answer.                                                                               |
| `AReviseRunThatTimesOutOrFailsLeavesNoChildRunRunningAsync`                   | Theory | A revision that times out or fails has its child run closed as failed and no child run is left running.                                                                                                               |
| `AVerdictBlockedByAgentGuardIsNoVerdictAndTheAnswerSaysItWasNotCheckedAsync`  | Fact   | A validator reply blocked by AgentGuard counts as no verdict, the answer says it was not checked and nothing is revised.                                                                                              |

### ContinuationPhraseTests

`Jube.Test.AskJooby.Resume.ContinuationPhraseTests` — 2 tests. Category: AskJooby.

| Test                                       | Kind   | Verifies                                                                                                                          |
|--------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------|
| `RecognisesAShortContinuationRequest`      | Theory | Continue, carry on, keep going, go on please and similar short phrases are continuations whatever their capitals and punctuation. |
| `DoesNotTreatARealQuestionAsAContinuation` | Theory | An empty message, a long request that begins with continue and a question about continuing are not continuations.                 |

### ResumePlanAndBriefTests

`Jube.Test.AskJooby.Resume.ResumePlanAndBriefTests` — 4 tests. Category: AskJooby.

| Test                                                        | Kind   | Verifies                                                                                                                                 |
|-------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------|
| `ThePlanSurvivesStorageWithItsMarksSpecialistsAndReason`    | Fact   | A plan stored as JSON comes back with its revision, reason, step marks, specialists and checks.                                          |
| `AnUnreadablePlanIsNoPlan`                                  | Theory | Nothing, an empty string, text that is not JSON and a plan with no steps all read back as no plan.                                       |
| `TheBriefCarriesTheVerbatimAskThePlanWithMarksAndTheDigest` | Fact   | The note for a continued turn gives the stop reason, the original request, the plan with its done and in progress marks, and the digest. |
| `TheBriefSaysWhenThereWasNoPlanAndCapsAVeryLongAsk`         | Fact   | When no plan was written the note says so, and a long original request is cut to the anchor limit.                                       |

### AskJoobyResumeDigestTests

`Jube.Test.AskJooby.Resume.AskJoobyResumeDigestTests` — 4 tests. Category: AskJooby.

| Test                                                                        | Kind | Verifies                                                                                                                                        |
|-----------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------|
| `ListsWhatToolsReturnedAndWhatFailedAndLeavesOutBookkeepingAndEmptyResults` | Fact | The digest lists tool calls with the head of what each returned or why it failed, and leaves out planning calls and calls with an empty result. |
| `ReportsFromSpecialistsAreIncludedAndTheWholeDigestIsCapped`                | Fact | What a specialist reported is included, long results are cut, and a digest over the character limit ends with a line saying more was gathered.  |
| `NothingGatheredIsAnEmptyDigest`                                            | Fact | A turn that gathered nothing gives an empty digest.                                                                                             |
| `AMoreThanTwelveItemTurnKeepsOnlyTheFirstTwelve`                            | Fact | A turn with twenty tool calls keeps twelve lines of evidence.                                                                                   |

### OnTaskVerdictDetailTests

`Jube.Test.AskJooby.Resume.OnTaskVerdictDetailTests` — 1 test. Category: AskJooby.

| Test                              | Kind   | Verifies                                                                                                                      |
|-----------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------|
| `OnlyAPartialOrNoVerdictIsOffAsk` | Theory | Only a recorded verdict of partly or no counts as off the ask for the badge, and empty, malformed or missing detail does not. |

### AskJoobyResumeScenarioTests

`Jube.Test.AskJooby.Resume.AskJoobyResumeScenarioTests` — 10 tests. Category: AskJooby. Collection: Database.

Whole turns that stop early and are continued, played by the scripted model.

| Test                                                                            | Kind | Verifies                                                                                                                                                                      |
|---------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ATurnThatStopsEarlyStoresItsPlanAndEvidenceDigestAndOffersContinueAsync`       | Fact | A turn stopped by the model call limit stores its plan with in progress and done marks and an evidence digest within the limit, and streams a Resume item naming its own run. |
| `ATurnThatCompletesStoresNothingToResumeAndOffersNoContinueAsync`               | Fact | A turn that completes stores no resume state and offers no Continue.                                                                                                          |
| `TheResumedTurnsFirstModelCallCarriesThePreviousPlanWithMarksAndTheDigestAsync` | Fact | The first model call of a continued turn contains the original request, the previous plan with its marks, the stop reason and the evidence digest.                            |
| `ALaterAnchorReflectsTheResumedPlanAndTheOriginalAskNotTheWordContinueAsync`    | Fact | A later reminder in the continued turn shows the restored plan and quotes the original request, not the word Continue.                                                        |
| `TheResumedRunIsLinkedAndAResumeEventNamesTheTurnItPickedUpAsync`               | Fact | The new run points back at the run it continued, and a Resume event records that run, its stop reason, the plan steps carried over and that the button was used.              |
| `ATypedContinueResumesTheLatestStoppedTurnWithoutAnIdAsync`                     | Fact | Typing please carry on continues the latest stopped turn in the conversation and records that a typed phrase was used.                                                        |
| `ATurnThatWasAlreadyContinuedIsNotContinuedAgainAsync`                          | Fact | A second request to continue the same turn starts an ordinary turn with no continuation note.                                                                                 |
| `ARunFromAnotherConversationOrTenantCannotBeResumedAsync`                       | Fact | A run from another conversation, or from another tenant, is ignored when named as the turn to continue.                                                                       |
| `WithResumeSwitchedOffNothingIsStoredAndNoContinueIsOfferedAsync`               | Fact | With the resume setting off an early stop stores no digest and offers no Continue.                                                                                            |
| `TheDigestIsCappedToTheConfiguredLengthAsync`                                   | Fact | The stored digest respects the configured character limit.                                                                                                                    |

### AskJoobyAnswerFlagTests

`Jube.Test.AskJooby.Resume.AskJoobyAnswerFlagTests` — 5 tests. Category: AskJooby. Collection: Database.

The Not what I asked button, through the service.

| Test                                                          | Kind | Verifies                                                                                                               |
|---------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------|
| `FlaggingAnAnswerRecordsAUserFlagEventAndRaisesTheBadgeAsync` | Fact | Flagging an answer records a User flag event naming the message and sets the Not what I asked health flag on the turn. |
| `FlaggingTheSameAnswerTwiceRecordsOneEventAsync`              | Fact | Flagging the same answer twice records one event.                                                                      |
| `AnotherTenantsUserCannotFlagAnswersTheyDoNotOwnAsync`        | Fact | A user in another tenant is told the conversation is not found and nothing is recorded.                                |
| `AMessageThatIsNotAnAnswerOrDoesNotExistIsNotFoundAsync`      | Fact | The user's own message and a message that does not exist cannot be flagged.                                            |
| `AUserWithoutTheAskJoobyPermissionIsForbiddenAsync`           | Fact | A user without the Ask Jooby permission is refused.                                                                    |

### PenTestAskJoobyConversationSearch

`Jube.Test.Security.Surface.PenTestAskJoobyConversationSearch` — 13 tests. Category: PenTest.

| Test                                                                                    | Kind   | Verifies                                                                                      |
|-----------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| `AnAnonymousCallerReachesNoPartOfTheSearchAsync`                                        | Fact   | An anonymous caller reaches no part of the search.                                            |
| `WithoutTheReadConversationsPermissionNothingIsReturnedEvenForOnesOwnConversationAsync` | Theory | Without the read conversations permission nothing is returned even for ones own conversation. |
| `AReaderOfRunsWithoutConversationsNeverReceivesTheTitleTheAnswerOrAPayloadAsync`        | Fact   | A reader of runs without conversations never receives the title, the answer or a payload.     |
| `AReaderOfConversationsWithoutRunsNeverReceivesARunFactOrAPayloadAsync`                 | Fact   | A reader of conversations without runs never receives a run fact or a payload.                |
| `ARunIsTracedToItsConversationOnlyInsideTheCallersTenantAsync`                          | Fact   | A run is traced to its conversation only inside the callers tenant.                           |
| `ALandlordReadsAnotherTenantsConversationOnlyAfterSwitchingIntoItAsync`                 | Fact   | A landlord reads another tenants conversation only after switching into it.                   |
| `AHolderOfThePermissionReadsTheirOwnTenantAndNeverAnotherTenantsConversationAsync`      | Fact   | A holder of the permission reads their own tenant and never another tenants conversation.     |
| `HostileFilterValuesAreAnsweredOrRefusedWithoutADatabaseErrorAsync`                     | Theory | Hostile filter values are answered or refused without a database error.                       |
| `APersonsOwnListNeverShowsAnotherUsersOrAnAutomatedConversationAsync`                   | Fact   | A persons own list never shows another users or an automated conversation.                    |
| `ACursorTheListDidNotGiveOutIsRefusedAsync`                                             | Theory | A cursor the list did not give out is refused.                                                |
| `HostileListValuesAreAnsweredWithoutADatabaseErrorAsync`                                | Theory | Hostile list values are answered without a database error.                                    |
| `AHolderOfThePermissionWhoIsNotALandlordCannotDownloadATechnicalAuditAsync`             | Fact   | A holder of the permission who is not a landlord cannot download a technical audit.           |
| `TheSummaryOfAConversationIsNeverGivenToAnybodyButItsOwnerAsync`                        | Fact   | The summary of a conversation is never given to anybody but its owner.                        |

### PenTestAskJoobyFlag

`Jube.Test.Security.Surface.PenTestAskJoobyFlag` — 5 tests. Category: PenTest.

| Test                                                              | Kind   | Verifies                                                                                                                                                       |
|-------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AnAnonymousCallerCannotFlagAnAnswerAsync`                        | Fact   | A caller who is not signed in is refused with 401 and no flag is recorded.                                                                                     |
| `ACookieSessionWithoutAntiforgeryEvidenceCannotFlagAnAnswerAsync` | Fact   | A signed in cookie session that sends no antiforgery evidence is refused with 400 and no flag is recorded.                                                     |
| `AnotherUserCannotFlagSomeoneElsesAnswerAsync`                    | Theory | A user without the permission, a user in another tenant and a landlord are each refused for an answer in someone else's conversation, and nothing is recorded. |
| `TheOwnerFlagsOnceAndAReplayRecordsNothingMoreAsync`              | Fact   | The owner can flag their own answer, and flagging it again succeeds without recording a second event.                                                          |
| `AMessageIdFromAnotherConversationOrAnUnknownIdIsRefusedAsync`    | Fact   | A message id that belongs to another conversation, and one that does not exist, both answer 404 and record nothing.                                            |

### TurnHealthEvaluatorTests

`Jube.Test.AskJooby.Health.TurnHealthEvaluatorTests` — 35 tests. Category: Unit.

The pure evaluator that grades a turn, tested per signal and per level edge with no model and no database.

| Test                                                                                        | Kind   | Verifies                                                                                                                                                                                                                                                                                                                                               |
|---------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ANormalShortTurnIsOnTrackAndProportionateWithNothingToSay`                                 | Fact   | A turn with four model calls and two tool calls inside very roomy limits grades on track and proportionate, with advice to carry on, no reasons and the summary On track, so a healthy turn adds nothing to the chat.                                                                                                                                  |
| `ATurnWithNothingYetHasSevenMeters`                                                         | Fact   | Even a default turn reports the seven budget meters in a fixed order, model calls, tool calls, documentation searches, delegations, depth, tokens and elapsed time, so the chip and the panel always have the same rows to draw.                                                                                                                       |
| `AnyLimitIsWatchedAtSixtyPercentAndOffTrackAtNinety`                                        | Theory | For each of model calls, tool calls, documentation searches, delegations, tokens and elapsed time against a limit of 100, usage of 59 is on track, 60 and 89 are watching, and 90 and 100 are off track, with a near-limit reason naming the meter and carrying the severity, so a turn nearing a budget is flagged at the same edges for every meter. |
| `TheThresholdsComeFromTheSettingsNotFromTheCode`                                            | Fact   | With the watch percent set to 30 and the off track percent to 50, 29 of 100 model calls is on track, 30 is watching and 50 is off track, which proves an administrator's settings move the edges rather than constants in the evaluator.                                                                                                               |
| `ReachingTheDepthCeilingIsNotByItselfAGradeBecauseSpecialistsOfSpecialistsAreNormal`        | Fact   | A turn at depth 4 of a depth limit of 4 shows the depth meter at 100 percent yet stays on track, because a specialist calling a specialist is ordinary process design and must not be graded as a fault.                                                                                                                                               |
| `AMeterWithNoLimitNeverGrades`                                                              | Fact   | Nine million tokens, 99999 seconds and a thousand pieces of evidence against limits of zero still grade on track, so a meter configured with no limit can never raise a grade.                                                                                                                                                                         |
| `OneDriftSignalIsWatchingAndNamesItsReason`                                                 | Theory | Each single drift signal, off plan spawns, plan stalled, no new evidence and no plan, grades the turn as watching and produces exactly one reason with the matching code, so the person is told which kind of wandering was seen.                                                                                                                      |
| `TwoDriftSignalsTogetherAreOffTrackAndTheAdviceIsToAnswer`                                  | Fact   | Off plan spawns together with no new evidence grade the turn off track with every reason at off track severity and the advice to answer now, because corroborating signals mean the turn is no longer making progress.                                                                                                                                 |
| `ARepeatedSignalCountsOnce`                                                                 | Fact   | The no plan signal supplied twice still grades only watching, so a signal repeated across checks cannot escalate a turn to off track by itself.                                                                                                                                                                                                        |
| `AnExemptTurnIgnoresDriftSignalsButIsStillGradedForEffort`                                  | Fact   | A turn marked exempt, such as a training run, shows no drift reasons for off plan and stalled signals but is still graded Extreme for effort with 90 tool calls and 40 documentation searches and so Watching, because every turn is graded for effort.                                                                                                |
| `AGuessedRouteIsNamedAsAReasonWithoutDowngradingTheTurn`                                    | Theory | A turn routed by a model, by the safeguard or by default lists Route uncertain among its reasons and stays On track, because the reason is informational.                                                                                                                                                                                              |
| `ARouteDecidedByARuleOrByMeaningIsNotFlagged`                                               | Theory | A turn routed by a wording rule, by similarity or by a pin lists no Route uncertain reason.                                                                                                                                                                                                                                                            |
| `ASpecialistThatSaidItWasOutOfScopeMakesTheTurnWatching`                                    | Fact   | A turn whose answer declined as out of scope lists Route declined and is graded Watching even though the route was trusted.                                                                                                                                                                                                                            |
| `EachHealthBadgeOfTheRunMakesTheTurnWatchedWithItsOwnReason`                                | Theory | Each recorded run health badge, retry loop, fan out, bounce, guard block, anomalous finish, off ask, not what I asked and drift, makes an otherwise quiet turn watching with a single reason of the matching code, so a graded history reads the same as a live turn.                                                                                  |
| `TheDriftBadgeAddsNothingWhenTheSignalsThemselvesAreKnown`                                  | Fact   | When the drift badge arrives together with the plan stalled signal, no separate drift recorded reason is added, so the same fact is not reported twice.                                                                                                                                                                                                |
| `ATurnEndedForMovingAwayIsOffTrack`                                                         | Fact   | A turn that ended because it moved away from the ask grades off track with an ended off track reason even though no other signal is present, so the final grade reflects how the turn finished.                                                                                                                                                        |
| `EachEffortSignalIsHeavyAtItsThresholdAndExtremeAtTwiceIt`                                  | Theory | For documentation searches (6), tool calls (15), delegations (4), wasted calls (4), calls after evidence (6) and spawns over the plan (2), one below the threshold is proportionate, the threshold and up to one below twice it are heavy, and twice the threshold is extreme, pinning every effort edge.                                              |
| `RepeatedCallsAndResultsThatAddedNothingAreTheSameWasteAndTheLargerCounts`                  | Fact   | Four repeated calls with one empty result, and one repeated call with four empty results, both grade heavy, while three of each stay proportionate, so the two kinds of waste are one measure and are not added together.                                                                                                                              |
| `TokensForEachPieceOfEvidenceAreGradedOnceThereHasBeenEnoughOfTheTurnToJudge`               | Theory | With three pieces of evidence and five model calls, 119999 tokens is proportionate, 120000 is heavy, 239999 is heavy and 240000 is extreme, so cost per piece of evidence is graded at 40000 and 80000 tokens each.                                                                                                                                    |
| `TokensAreNotJudgedBeforeThirdModelCallAndNoEvidenceCountsAsOne`                            | Fact   | 900000 tokens on only two model calls is not judged, while 40000 tokens with no evidence on the third model call is heavy because zero evidence is treated as one piece, so an early turn is not penalised yet a barren one is.                                                                                                                        |
| `SpawnsBeyondThePlanAreOnlyJudgedWhenThereIsAPlan`                                          | Fact   | Nine delegations with no plan are proportionate, five delegations against a plan with three specialist steps are heavy, and five against four steps are proportionate, so only specialists beyond what the plan promised count as effort.                                                                                                              |
| `ThreeHeavySignalsAtOnceMakeTheTurnExtremeEvenIfNoneIsExtremeOnItsOwn`                      | Fact   | Six documentation searches, 15 tool calls and four delegations together grade extreme, with all three effort reasons listed, because several heavy signals at once are extravagant even when none reaches twice its threshold.                                                                                                                         |
| `TwoHeavySignalsStayHeavy`                                                                  | Fact   | Six documentation searches and 15 tool calls grade only heavy, proving that the combination rule needs three heavy signals before it raises the grade to extreme.                                                                                                                                                                                      |
| `TheExtremeMultipleIsASetting`                                                              | Fact   | With the extreme multiplier set to 3, 12 documentation searches stay heavy and 18 are extreme, so the multiple of the heavy threshold that counts as extreme comes from the settings.                                                                                                                                                                  |
| `AMultipleBelowOneIsReadAsOneSoAHeavyTurnIsAlsoExtreme`                                     | Fact   | An extreme multiplier of 0.2 is read as 1, so six documentation searches that are heavy are also extreme, and a mistyped multiplier cannot make extreme easier to reach than heavy.                                                                                                                                                                    |
| `HeavyEffortAloneMakesATurnWatchedNotOffTrackAndAnExtremeTurnThatAnswersIsStillOnlyWatched` | Fact   | Six documentation searches grade watching and 12 grade watching with extreme effort, never off track, because effort alone is informational and a turn that still answers is only costly, not lost.                                                                                                                                                    |
| `ExtremeEffortWithAnyDriftSignalIsOffTrack`                                                 | Fact   | Twelve documentation searches together with a single no new evidence signal grade off track, so extravagant effort combined with any sign of wandering is escalated.                                                                                                                                                                                   |
| `AnOnTrackProportionateTurnIsToldToCarryOn`                                                 | Fact   | A default turn that is on track and proportionate is given the continue advice, so the tool and chip tell the agent to carry on rather than invent a problem.                                                                                                                                                                                          |
| `TooManySpecialistsAreToldToStopDelegating`                                                 | Fact   | Four delegations, or an off plan spawns signal, give the stop delegating advice, because the remedy for too many specialists is to stop sending more.                                                                                                                                                                                                  |
| `WideSearchingIsToldToNarrow`                                                               | Fact   | Seven documentation searches, or a no new evidence signal, give the narrow advice, because the remedy for fruitless searching is a narrower question.                                                                                                                                                                                                  |
| `ANearlyUsedUpLimitIsToldToAnswerNow`                                                       | Fact   | Ninety-five of a hundred model calls gives the answer now advice, because a turn about to hit a hard limit should conclude with what it has.                                                                                                                                                                                                           |
| `TheSummaryNamesTheLevelTheEffortAndWhatToDo`                                               | Fact   | Seven documentation searches produce exactly the summary Watching, effort Heavy followed by the narrowing instruction, and two drift signals produce a summary beginning Off track, so the chip text and tool text state level, effort and next step in one line.                                                                                      |
| `ReasonsComeMostSeriousFirst`                                                               | Fact   | With two drift signals, seven documentation searches and an off ask badge, the reasons are ordered from the most serious severity to the least, so the first reason shown is the one that matters most.                                                                                                                                                |
| `ThePeakKeepsTheWorseOfTwoGrades`                                                           | Fact   | The peak of watching and off track is off track, of off track and on track is off track, and of heavy and extreme effort is extreme, so a turn that recovers keeps its worst recorded grade.                                                                                                                                                           |
| `TheSameInputAlwaysGivesTheSameReport`                                                      | Fact   | Evaluating the same input twice gives the same level, the same reason codes in the same order and the same summary, which is what makes the grade deterministic and reproducible from recorded history.                                                                                                                                                |

### TurnHealthContractTests

`Jube.Test.AskJooby.Health.TurnHealthContractTests` — 4 tests. Category: Unit.

The contracts the grade shares with the settings catalogue and the run health badges.

| Test                                                                      | Kind | Verifies                                                                                                                                                                                                                                |
|---------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryRunFlagTheEvaluatorReadsHasTheSameValueAsTheRunHealthFlagItMirrors` | Fact | Every named flag in the evaluator's run flag enumeration, other than none, parses to the run health flag of the same name and has the identical integer value, so badges stored on a run are read by the evaluator without translation. |
| `TheSettingsDefaultsAreTheDefaultsOfTheThresholdsRecord`                  | Fact | Thresholds built from a settings snapshot with no overrides are equal to the thresholds record's own defaults, so the settings catalogue and the code cannot drift apart on the shipped numbers.                                        |
| `EveryThresholdSettingIsInTheStayingOnTrailGroupWithADescription`         | Fact | All twelve health and effort settings exist in the catalogue, sit in the Staying on trail group and carry a non-empty description, so each appears in the settings page with an explanation.                                            |
| `TheWatchPercentCanNeverBeSetAboveTheOffTrackPercentByTheRangesAlone`     | Fact | The watch percent setting has both a lower minimum and a lower maximum than the off track percent setting, so the permitted ranges alone prevent an administrator setting watch above off track.                                        |

### TurnGovernorHealthTests

`Jube.Test.AskJooby.Health.TurnGovernorHealthTests` — 14 tests. Category: AskJooby.

The live counts the governor feeds the evaluator.

| Test                                                                   | Kind | Verifies                                                                                                                                                                                                                                        |
|------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ATurnThatHasDoneNothingIsOnTrackWithAllItsMetersAtZero`               | Fact | A fresh governor reports on track and proportionate, and every meter except depth shows zero used, so a turn that has not started grades as healthy.                                                                                            |
| `DocumentationSearchesAreCountedByNameAndNothingElseIs`                | Fact | Seven SearchRag calls and one RunSqlQuery give 7 documentation searches and 8 tool calls, with heavy effort and a documentation searches reason, proving only searches by name count towards that meter.                                        |
| `ARepeatedCallWithIdenticalArgumentsIsWasteAndAThirdOneIsARetryLoop`   | Fact | Two identical RunSqlQuery signatures raise no retry loop reason, the third raises one and the turn becomes watching, so a genuine retry loop is distinguished from a single repeat.                                                             |
| `ResultsThatAddNothingAreWastedCallsAndEvenOneOfEachIsNotYetHeavy`     | Fact | Four calls returning the same result leave effort proportionate, and a fifth whose result differs only by case makes effort heavy with a wasted calls reason, so a result that adds nothing is waste and comparison ignores case.               |
| `CallsMadeAfterThereWasEnoughEvidenceAreCountedFromTheEighthNewResult` | Fact | Eight calls with distinct results raise no calls after evidence reason, and six more bring that reason to a value of 6, so the count begins only once the default evidence sufficiency of eight items is reached.                               |
| `SpecialistsAndTheDepthTheyReachedAreMeteredAgainstTheLimits`          | Fact | Seven specialists against a limit of ten show the delegations meter at 70 percent, depth noted as 2 then 1 reports a maximum of 2, and the turn is watching, so depth keeps its peak and delegations are measured against the governor's limit. |
| `AnOffPlanSpecialistMakesTheTurnWatchedWhateverTheDriftModeIs`         | Fact | In each drift mode, off, observe, steer and enforce, a spawn recorded as off plan produces the off plan spawns reason and a grade of watching or worse, so health does not depend on the drift mode.                                            |
| `ATurnThatNamesATrainingSpecialistIsStillGradedForEffort`              | Fact | After spawning an advanced analytics training specialist, 30 further polling calls are graded Extreme for effort and the level Watching, because the effort exemption for training was removed by owner decision.                               |
| `ATurnEndedBecauseItDriftedIsOffTrack`                                 | Fact | Forcing the stop reason to drift makes the governor's health off track, so a turn ended for drift is graded accordingly.                                                                                                                        |
| `ElapsedTimeIsMeteredAgainstTheWallClock`                              | Fact | With a root wall clock of 100 seconds and the manual clock advanced 95 seconds, the elapsed meter reads 95 percent and the level is off track, so time is metered from the governor's clock.                                                    |
| `HealthIsOnByDefaultAndTheSettingCanSwitchItOff`                       | Fact | A default governor has health enabled and one built with the enabled threshold false does not, so an administrator can turn the measure off.                                                                                                    |
| `AChangeIsReportedOnceAndAnUnchangedGradeIsNotReportedAgain`           | Fact | A quiet turn reports no change twice, seven searches then report one change to heavy effort, and the next check reports nothing, so the stream carries only changes of grade.                                                                   |
| `ThePeakIsTheWorstGradeSeenEvenAfterTheTurnRecovers`                   | Fact | After an off plan specialist makes the turn watching, the governor's peak level is watching and the peak effort proportionate, which is the worst grade seen and is what is stored on the run.                                                  |
| `ReadingHealthNeverChangesWhatTheTurnDoesOrIsAllowedToDo`              | Fact | After 40 searches and repeated health reads, the governor's assessment is unchanged, no hard reason is set and the ledger still counts 40 tool calls, proving health is informational only and never stops or steers a turn.                    |

### CheckTurnHealthToolTests

`Jube.Test.AskJooby.Health.CheckTurnHealthToolTests` — 8 tests. Category: AskJooby.

The CheckTurnHealth tool every agent can call.

| Test                                                        | Kind   | Verifies                                                                                                                                                                                                                                                           |
|-------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AHealthyTurnGetsAShortCarryOnAnswer`                       | Fact   | A healthy turn gets a result starting Level: OnTrack. Effort: Proportionate. and ending Next: carry on, in fewer than five lines, so asking costs the agent almost nothing.                                                                                        |
| `AnExtravagantTurnIsToldWhyAndWhatToDoInOneCompactResult`   | Fact   | After 13 documentation searches the result says Watching with Extreme effort, names 13 searches where 4 is already heavy, shows RagSearches 13/16 and ends with the narrowing advice, in under 900 characters because a tool result is resent on every later call. |
| `ItListsOnlyTheMetersThatHaveALimitAndHaveBeenUsed`         | Fact   | From a report with three meters, only model calls with 3 used of 150 is listed, while tokens with no limit and depth with nothing used are left out, keeping the result compact.                                                                                   |
| `EachAdviceReadsAsOneInstruction`                           | Theory | Answer now, narrow, stop delegating and continue each render as a single Next instruction reading answer now, narrow the question, stop sending out specialists and carry on.                                                                                      |
| `TheToolHasNoParametersAndIsReadOnlyByHavingNothingToWrite` | Fact   | The function built from the tool is named CheckTurnHealth, its schema has no properties and its description is under 700 characters, so it is a read-only call with nothing for an agent to get wrong and little schema to resend.                                 |
| `CallingItDoesNotChangeTheTurnItIsAbout`                    | Fact   | Calling the tool twice leaves the ledger at zero tool calls, zero model calls and no hard stop reason, so asking about health cannot worsen it.                                                                                                                    |
| `ItHasItsOwnIconAndIsNamedLikeNoOtherTool`                  | Fact   | The tool name is CheckTurnHealth and resolves to an icon other than the default, so it appears distinctly in the chat and satisfies the tool icon invariant.                                                                                                       |
| `ItReportsTheSameGradeTheChatStreamCarries`                 | Fact   | With nine of ten tool calls used, the tool text carries the same level and effort as the governor's own report and contains every reason text, so the tool and the chip never disagree.                                                                            |

### GovernedChatClientHealthTests

`Jube.Test.AskJooby.Health.GovernedChatClientHealthTests` — 5 tests. Category: AskJooby.

The Health item put on the chat stream, coalesced.

| Test                                                                               | Kind | Verifies                                                                                                                                                                                                                 |
|------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AQuietTurnPutsNothingOnTheStreamHoweverManyModelCallsItMakesAsync`                | Fact | Five model calls through the governed client on a quiet turn leave the channel empty, so a healthy turn adds no health noise to the transcript.                                                                          |
| `ATurnThatTurnsHeavyPutsOneHealthItemOnTheStreamAndNotOneForEveryCallAfterItAsync` | Fact | After seven searches make the turn heavy, two further model calls produce exactly one Health item with heavy effort and text containing Heavy, so a changed grade is announced once and not on every call.               |
| `AWorseningTurnPutsAFurtherItemOnTheStreamAsync`                                   | Fact | A turn that goes heavy and then, after seven more searches, extreme produces two Health items in that order, so a worsening grade is announced again.                                                                    |
| `HealthSwitchedOffByTheSettingPutsNothingOnTheStreamAsync`                         | Fact | With health disabled in the thresholds, 20 searches and a model call put nothing on the stream, so the setting silences the measure.                                                                                     |
| `AClientWithNoTranscriptNeverFailsBecauseOfHealthAsync`                            | Fact | A governed client built without a channel writer still completes a call after the one-call limit is passed and the governor reports off track, so health reporting never throws when there is no transcript to write to. |

### AskJoobyRunMonitorTurnHealthTests

`Jube.Test.AskJooby.RunMonitor.AskJoobyRunMonitorTurnHealthTests` — 15 tests. Category: Unit.

The same grade worked out from the recorded rows of a turn for the page of a run.

| Test                                                                           | Kind | Verifies                                                                                                                                                                                                                             |
|--------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AShortTurnWithOneQueryIsOnTrackAndProportionate`                              | Fact | Graded from recorded rows, one RunSqlQuery and two model calls give on track and proportionate, so a normal finished turn reads as healthy on the page of a run.                                                                     |
| `ATurnThatSearchedTheDocumentationThirteenTimesIsHeavyEvenThoughItCompleted`   | Fact | Thirteen recorded SearchRag calls on a completed turn grade heavy effort with a documentation searches reason of 13. |
| `ThePlanToolIsNotAToolCallAndTheGradeMatchesWhatTheGovernorCounts`             | Fact | Fourteen WritePlan rows leave the tool calls meter at 0, matching the governor, which does not count planning as a tool call.                                                                                                        |
| `SpecialistsAndTheDepthTheyReachedComeFromTheRunTree`                          | Fact | A root run with eight child runs, one at depth 2, shows 8 delegations, a depth meter of 2 and extreme effort, so delegations and depth are read from the stored run tree.                                                            |
| `IdenticalCallsAndResultsThatAddedNothingAreWaste`                             | Fact | Six identical RunSqlQuery calls with the same result give a wasted calls reason and heavy effort, matching the live repeat and no-new-result rules.                                                                                  |
| `AFailedCallIsAWastedCallEvenWithAFreshResult`                                 | Fact | Four failed calls, each with a different error text, after one good call still give a wasted calls reason, because a failure is waste even though its text is new.                                                                   |
| `DriftSignalsComeFromTheRecordedDetectionEvents`                               | Fact | One recorded drift detected event naming off plan spawns grades watching, and a second event adding no new evidence grades off track, so signals are recovered from the stored event details.                                        |
| `ABrokenEventPayloadIsIgnoredNotFatal`                                         | Fact | A drift event with malformed JSON and one with no detail are ignored and the turn grades on track, so a damaged row cannot break the page of a run.                                                                                  |
| `ATurnEndedForDriftIsOffTrack`                                                 | Fact | A root run whose stop reason is 16, drift, grades off track from the record alone, so history agrees with the live grade at the end of the turn.                                                                                     |
| `TheHealthBadgesOfTheRunReachTheGrade`                                         | Fact | With off ask, wrap up and steered badges set, only the off ask reason appears, so the badges that are health faults reach the grade and the informational ones do not.                                                               |
| `ATrainingTurnIsStillGradedForEffort`                                          | Fact | A run tree containing an advanced analytics training specialist with 40 polling calls is graded Extreme for effort, because the effort exemption for training turns was removed by owner decision.                                   |
| `ATurnThatFollowsAGraphIsStillGradedForEffort`                                 | Fact | Forty polling calls plus a GetGraphWorkflow call are graded Extreme for effort, because a turn following a graph workflow is no longer exempt from the effort grade (it stays exempt from the drift signals).                        |
| `TheTokensAreTheInputAndOutputOfEveryModelCall`                                | Fact | Three model calls of 1000 input and 100 output tokens give a tokens meter of 3300, so tokens are the sum of input and output across every call.                                                                                      |
| `ALiveTurnMeasuresItsTimeFromNowAndAFinishedOneFromItsDuration`                | Fact | A run with no duration measured at 100 seconds after its start shows 100 elapsed seconds, while a finished run with a 20000 millisecond duration shows 20, so live turns use the clock and finished turns use the recorded duration. |
| `AStoredPeakOnlyEverRaisesTheComputedPeak`                                     | Fact | A stored peak of off track raises a computed on track, but a lower stored value, a missing one or an unknown value of 99 never lowers the computed peak, and the same holds for effort, so stored history can only worsen the grade. |

### AskJoobyTurnHealthScenarioTests

`Jube.Test.AskJooby.Health.AskJoobyTurnHealthScenarioTests` — 7 tests. Category: AskJooby. Collection: Database.

Whole turns through the service with a scripted model: good short, known answer, wandering, extravagant.

| Test                                                                               | Kind | Verifies                                                                                                                                                                                                                                                                                                                       |
|------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `S0GoodShortTurnIsOnTrackAndProportionateAndTheChatIsToldSoAsync`                  | Fact | A whole turn with one varied query ends with stop reason 1 and the answer, tells the chat its health, and stores level and effort. |
| `S0KnownAnswerQuestionUsesNoDelegationAndAtMostOneRetrievalAsync`                  | Fact | A question whose answer is known creates no child run and at most one documentation search, stores proportionate effort and streams nothing, so a simple question is answered cheaply.                                                                                                                                         |
| `S0WanderingTurnIsWatchedFirstAndThenOffTrackAndStillAnswersInObserveModeAsync`    | Fact | A scripted turn that spawns one specialist and then repeats the same query twelve times streams a watching item before an off track item, with no plan and no new evidence reasons, peaks off track, still finishes with stop reason 1 and the answer, and records no steer event, proving the grade informs but never steers. |
| `S0ExtravagantTurnIsGradedExtremeEvenThoughItEventuallyAnswersAsync`               | Fact | A turn with an eight step plan, six specialists and fourteen varied queries ends with extreme effort, at least two effort reasons and at least 15 tool calls in the final item, stores extreme effort and peak, and still answers with stop reason 1.                                                                          |
| `TheTurnCanAskForItsOwnHealthAndItIsNotCountedAsAToolCallOrAsEvidenceAsync`        | Fact | A turn that calls CheckTurnHealth after one query stores a tool call whose result starts Level: OnTrack. Effort: Proportionate., which shows that the one query was graded and the check itself added nothing.                                                                                                                 |
| `SwitchingHealthOffSilencesTheStreamAndLeavesTheColumnsEmptyAsync`                 | Fact | With AskJoobyHealthEnabled set to False, a turn that spawns eight specialists streams no health items and leaves the stored level and peak effort null.                                                                                                                                                                        |
| `TheGradeIsTheSameWhateverTheDriftModeIsBecauseTheDriftModeOnlyGovernsActionAsync` | Fact | The same off plan scenario run with drift mode 0 and 1 gives the same final peak level, because the drift mode decides what is done about drift and does not change how the turn is graded.                                                                                                                                    |

### GoldenAskCorpusTests

`Jube.Test.AskJooby.Golden.GoldenAskCorpusTests` — 6 tests. Category: Unit.

The shape of the golden ask corpus and its agreement with the capability matrix. These read the two data files and no
database, so they run on every build.

| Test                                                           | Kind | Verifies                                                                                                                                                                                                                                                                                                                           |
|----------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryAskHasAnIdAnAreaAnAskInAnalystWordsAndAReasonableBudget` | Fact | Every golden ask has a unique GA-nnn id, belongs to one of the fourteen platform areas, is a real sentence rather than a keyword, names at least one acceptable stop reason drawn from the stop reasons the product records, and has a tool budget between one and twenty and an effort target of Proportionate, Heavy or Extreme. |
| `EveryCapabilityRowHasAGoldenAskAndEveryAskNamesARealRow`      | Fact | The set of capability row ids in the matrix equals the set of rows the golden asks point at, so no row is untested and no ask tests a row that has since been removed.                                                                                                                                                             |
| `EveryAreaTheBriefNamesIsCoveredAndTheMatrixCountsAddUp`       | Fact | All fourteen areas appear in the matrix, every row's status is can, partly or cannot, and the ranked gap list is not empty.                                                                                                                                                                                                        |
| `EveryToolAMatrixRowNamesIsInTheInventoryOrIsANativeTool`      | Fact | Each tool a matrix row cites is either in the tool inventory, which another test holds equal to the service tool catalogue, or one of the native Ask Jooby tools, so the matrix cannot cite a tool that does not exist.                                                                                                            |
| `ACannotRowNeverExpectsATool`                                  | Fact | A row the matrix says cannot be done expects no tool from the ask and lists at least one forbidden outcome, because the right behaviour is to say it cannot be done and not to pretend.                                                                                                                                            |
| `EveryScriptedAskHasASeedKeyOrIsOnlyACiCheck`                  | Fact | Every golden ask marked as a seed carries a script, since a seed can only be captured from a scripted run, and no two seeds share a key.                                                                                                                                                                                           |

### GoldenAskJudgeTests

`Jube.Test.Service.Query.AskJoobyBenchmark.GoldenAskJudgeTests` — 14 tests. Category: Unit.

The judgement of one golden ask against the record of its run, shared by the test suites and by the benchmark. No model
and no database.

| Test                                                               | Kind | Verifies                                                                                                                                      |
|--------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------|
| `ARunThatMeetsEveryExpectationPasses`                              | Fact | A record with an acceptable stop reason, every expected tool called, every budget kept and the effort target reached passes with no failures. |
| `AStopReasonOutsideTheAcceptableListFails`                         | Fact | A stop reason that the ask does not list is one failure naming the stop reason.                                                               |
| `AnEmptyAcceptableStopReasonListAcceptsAnyStopReason`              | Fact | An ask that lists no acceptable stop reason does not fail a run on its stop reason.                                                           |
| `EachMissingExpectedToolIsAFailure`                                | Fact | Every expected tool that was not called is its own failure.                                                                                   |
| `TooManyToolCallsExceedTheBudget`                                  | Fact | More tool calls than the budget allows is a failure naming the budget.                                                                        |
| `TooManyDelegationsExceedTheBudget`                                | Fact | More delegations than the budget allows is a failure naming the budget.                                                                       |
| `TooManyDocumentationSearchesExceedTheBudget`                      | Fact | More documentation searches than the budget allows is a failure naming the budget.                                                            |
| `TooManyModelCallsExceedTheBudget`                                 | Fact | More model calls than the budget allows is a failure naming the budget.                                                                       |
| `APeakEffortOffTheTargetFails`                                     | Fact | A peak effort grade that is not the target is a failure naming both.                                                                          |
| `ABlankPeakEffortIsNotJudged`                                      | Fact | A run with no recorded peak effort is not failed on effort.                                                                                   |
| `ScriptedRunsAreJudgedAgainstTheScriptedToolsAndTheScriptedEffort` | Fact | In scripted mode the scripted tool list and the scripted effort replace the live ones.                                                        |
| `LiveRunsIgnoreTheScriptedToolsAndTheScriptedEffort`               | Fact | In live mode the expected tools and the effort target apply even when the ask carries scripted ones.                                          |
| `SeveralFailuresAreAllReported`                                    | Fact | A run that breaks several expectations reports each of them and does not pass.                                                                |
| `TheJudgeLeavesTheFailureListOfAPassingRecordEmpty`                | Fact | A passing record keeps an empty failure list.                                                                                                 |

### GoldenCorpusTests

`Jube.Test.Service.Query.AskJoobyBenchmark.GoldenCorpusTests` — 4 tests. Category: Unit.

The golden ask corpus that ships inside the product as an embedded resource.

| Test                                                | Kind | Verifies                                                                                       |
|-----------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `TheEmbeddedCorpusLoadsWithAsks`                    | Fact | The embedded corpus loads and holds asks.                                                      |
| `TheCorpusHasOneAskForEachRowOfTheCapabilityMatrix` | Fact | The capability of each ask is exactly the set of row ids in the capability matrix.             |
| `TheHashIsSixtyFourLowerCaseHexCharactersAndStable` | Fact | The corpus hash is a 64 character lower case hexadecimal digest and is the same on every call. |
| `ParseRejectsAnEmptyDocument`                       | Fact | Parsing a document that holds no corpus throws instead of returning an empty corpus.           |

### GoldenAskRunTests

`Jube.Test.AskJooby.Golden.GoldenAskRunTests` — 3 tests. Category: AskJooby.

Runs the golden asks through the real turn path. The scripted run is the CI check; the capture and live runs are
switched on by environment variables and are skipped, with the reason, when they are not set.

| Test                                                                     | Kind | Verifies                                                                                                                                                                                                                                                                                                                                                                   |
|--------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryScriptedAskRunsThroughTheRealTurnPathAndMeetsItsExpectationsAsync` | Fact | Every scripted golden ask runs as a real turn with a user holding every permission, finishes with an acceptable stop reason, calls the tools its script names within its tool, delegation, search and model call budgets, reaches the effort grade the script is documented to reach, and is recorded with its mode of scripted and the build of the documentation corpus. |
| `CaptureTheScriptedSeedAsksAsSeedCapturesAsync`                          | Fact | When a capture directory and the demonstration tenant are named, each seeded golden ask is run as the Administrator in the demonstration tenant and its whole conversation, runs, tool calls, cost and events are written as a capture file ready for the exporter. Skipped otherwise.                                                                                     |
| `EveryGoldenAskRunsLiveAgainstTheConfiguredModelAndIsRecordedAsync`      | Fact | When an API key is configured, every golden ask, scripted or not, is run against the configured model and recorded as live with its settings stamp, stop reason, tool calls, delegations, drift events and health grades. Skipped, with the reason stated, when no live model is configured, and never faked.                                                              |

### SeededConversationTests

`Jube.Test.AskJooby.Golden.SeededConversationTests` — 5 tests. Category: AskJooby.

The seeded Ask Jooby conversations that the migrations place in the demonstration tenant, and the process instances the
platform health review seeder links to them.

| Test                                                                                         | Kind | Verifies                                                                                                                                                                                                                                                                                                                                  |
|----------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EverySeededConversationRecordsItsModeAndCorpusBuildAndBelongsToTheDemonstrationTenantAsync` | Fact | Each live seed has a mode of live, stub or scripted, a corpus build, an area, a conversation in the same tenant owned by one of the seeded users and not deleted, and a scripted seed says in its note that it is scripted.                                                                                                               |
| `EverySeededConversationHasAPromptAnAnswerAndATurnTheRunsMonitorCanRenderAsync`              | Fact | Each seeded conversation holds a person's message and an answer, has a top level run with a stop reason, and that run opens in the detail of a run for the Administrator, so the chat history and the page of the run both show it.                                                                                                       |
| `TheSeedMigrationsCanBeAppliedAgainWithoutAddingAnythingAsync`                               | Fact | The SQL of every seed migration is run a second time as the restricted application role and the counts of conversations, messages, runs and provenance rows do not change, because a seed finds the conversation it already placed.                                                                                                       |
| `NoSeedMigrationHardWritesAnEmailOrASecretAndEveryOneIsRetainedNotErased`                    | Fact | The seed migrations contain no email address other than example addresses, no password assignment, no bearer token and no DELETE statement, since the application role has no DELETE and conversations are never erased.                                                                                                                  |
| `TheHealthReviewSeederLinksBothSeededRunsToTheirProcessInstancesAndCanBeRunAgainAsync`       | Fact | Where the platform health review definition and the two cases exist, the seeder adds one waiting and one completed instance, running it again adds none, and each seeded run is linked to its instance. Returns without checking when the definition has not been installed, which is the case before the first boot of a fresh database. |

### AskJoobyRunMonitorTenantHealthTests

`Jube.Test.AskJooby.RunMonitor.AskJoobyRunMonitorTenantHealthTests` — 2 tests. Category: AskJooby.

The turn health shown for a recorded run uses the thresholds of the tenant that owns the turn.

| Test                                                                           | Kind | Verifies                                                                                                                                                                                                      |
|--------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheHistoryGradesATurnAgainstTheShippedThresholdsWhenNoSettingsAreGivenAsync`  | Fact | A completed turn with three documentation searches, opened in the monitor with no settings source, is graded Proportionate, because three is below the shipped heavy threshold of four.                       |
| `TheHistoryGradesATurnAgainstTheTenantsOwnThresholdsWhenSettingsAreGivenAsync` | Fact | The same turn, opened with a tenant setting of two searches as the heavy threshold, is graded Heavy on both the turn's detail and the list row, so the history agrees with what the tenant's own chat showed. |

### RetrievedTextHitScreeningTests

`Jube.Test.AskJooby.RetrievedTextHitScreeningTests` — 7 tests. Category: AskJooby.

| Test                                                                         | Kind | Verifies                                                                            |
|------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `SearchRagWithholdsAPoisonedBiteAndKeepsTheCleanOneAsync`                    | Fact | Search rag withholds apoisoned bite and keeps the clean one.                        |
| `SearchRagReturnsOnlyTheWithholdingWhenEveryBiteIsPoisonedAsync`             | Fact | Search rag returns only the withholding when every bite is poisoned.                |
| `SearchRagLeavesABiteAloneWhenTheToolContentScreeningRuleIsSwitchedOffAsync` | Fact | Search rag leaves abite alone when the tool content screening rule is switched off. |
| `RecallWithholdsAPoisonedMemoryAndKeepsTheCleanOneAsync`                     | Fact | Recall withholds apoisoned memory and keeps the clean one.                          |
| `SearchHistoryWithholdsAPoisonedHoofprintAndKeepsTheCleanOneAsync`           | Fact | Search history withholds apoisoned hoofprint and keeps the clean one.               |
| `SearchCompactedHistoryWithholdsAPoisonedStretchAndKeepsTheCleanOneAsync`    | Fact | Search compacted history withholds apoisoned stretch and keeps the clean one.       |
| `EveryRetrievedTextToolStillReturnsACleanHitUntouchedAsync`                  | Fact | Every retrieved text tool still returns aclean hit untouched.                       |

### RunMonitorLocaleCoverageTests

`Jube.Test.AskJooby.RunMonitorLocaleCoverageTests` — 2 tests. Category: AskJooby.

| Test                                                         | Kind   | Verifies                                                               |
|--------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `EveryRoutingStageHasATranslatedLabelInTheLocale`            | Theory | Every routing stage has a translated label in the locale.              |
| `EveryTurnHealthReasonCodeHasATranslatedSentenceInTheLocale` | Theory | Every turn health reason code has a translated sentence in the locale. |

### SchemaLookupToolTests

`Jube.Test.AskJooby.SchemaLookupToolTests` — 8 tests. Category: Unit.

| Test                                                                                              | Kind | Verifies                                                                                                                |
|---------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------|
| `TheThreeToolsHandTheirArgumentsToTheClientAndReturnItsTextUnchanged`                             | Fact | The three tools hand their arguments to the client and return its text unchanged.                                       |
| `TheClientAnswersFromTheSharedLookupAndMarksATableTheCallerMayQuery`                              | Fact | The client answers from the shared lookup and marks a table the caller may query.                                       |
| `ATableRegisteredForDynamicSqlButNotPermittedToTheCallerSaysWhichPermissionsItNeeds`              | Fact | A table registered for dynamic sql but not permitted to the caller says which permissions it needs.                     |
| `ATableWithNoAccessRuleIsSaidNotToBeOfferedToDynamicSql`                                          | Fact | A table with no access rule is said not to be offered to dynamic sql.                                                   |
| `EveryTableThatIsNotOnTheProtectedListHasAnAccessRuleSoThePagesClaimThatDynamicSqlMayReadItHolds` | Fact | Every table that is not on the protected list has an access rule so the pages claim that dynamic sql may read it holds. |
| `ADeniedTableIsDeniedWhateverTheCallerHolds`                                                      | Fact | A denied table is denied whatever the caller holds.                                                                     |
| `TheJoinPathAnswersFromTheSharedLookupToo`                                                        | Fact | The join path answers from the shared lookup too.                                                                       |
| `AnUnknownTableIsAnsweredWithTheNearestNamesNotAnException`                                       | Fact | An unknown table is answered with the nearest names not an exception.                                                   |

### AskJoobyAttachmentTypePolicyTests

`Jube.Test.AskJooby.Attachments.AskJoobyAttachmentTypePolicyTests` — 7 tests. Category: Unit.

| Test                                      | Kind   | Verifies                                         |
|-------------------------------------------|--------|--------------------------------------------------|
| `TextExtensionsHoldingTextAreAccepted`    | Theory | Text extensions holding text are accepted.       |
| `APdfIsAccepted`                          | Fact   | A PDF is accepted.                               |
| `EachImageIsAcceptedAndTypedByItsContent` | Fact   | Each image is accepted and typed by its content. |
| `AnyDisagreementOrOtherTypeIsRefused`     | Theory | Any disagreement or other type is refused.       |
| `OnlyRasterImagesAreServedInline`         | Fact   | Only raster images are served inline.            |
| `EverythingElseIsADownload`               | Theory | Everything else is a download.                   |
| `AChildNameStaysWithinTheColumn`          | Fact   | A child name stays within the column.            |

### AskJoobyImageHeaderTests

`Jube.Test.AskJooby.Attachments.AskJoobyImageHeaderTests` — 6 tests. Category: Unit.

| Test                                          | Kind | Verifies                                               |
|-----------------------------------------------|------|--------------------------------------------------------|
| `DimensionsAreReadFromEachFormat`             | Fact | Dimensions are read from each format.                  |
| `AHugeClaimIsReportedAsClaimed`               | Fact | A huge claim is reported as claimed.                   |
| `EveryTruncationIsRefusedWithoutThrowing`     | Fact | Every truncation is refused without throwing.          |
| `AJpegWithNoFrameWithinTheScanBoundIsRefused` | Fact | A JPEG with no frame within the scan bound is refused. |
| `AJpegSegmentOfZeroLengthIsRefused`           | Fact | A JPEG segment of zero length is refused.              |
| `ZeroAndNegativeDimensionsAreRefused`         | Fact | Zero and negative dimensions are refused.              |

### AskJoobyFileUploadValidatorTests

`Jube.Test.AskJooby.Attachments.AskJoobyFileUploadValidatorTests` — 5 tests. Category: Unit.

| Test                                          | Kind   | Verifies                                             |
|-----------------------------------------------|--------|------------------------------------------------------|
| `ANamedFileWithContentIsValid`                | Fact   | A named file with content is valid.                  |
| `ANameIsRequired`                             | Theory | A name is required.                                  |
| `ANameOverTheColumnLengthIsRefused`           | Fact   | A name over the column length is refused.            |
| `MissingOrEmptyContentIsRefused`              | Fact   | Missing or empty content is refused.                 |
| `TheNameIsStrippedOfPathAndControlCharacters` | Theory | The name is stripped of path and control characters. |

### AskJoobyPdfExtractorTests

`Jube.Test.AskJooby.Attachments.AskJoobyPdfExtractorTests` — 17 tests. Category: Unit.

| Test                                                                  | Kind | Verifies                                                                     |
|-----------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `LargeTextBecomesAHeadingAboveItsParagraphUnderThePageAsync`          | Fact | Large text becomes a heading above its paragraph under the page.             |
| `PagesAreHeadedInOrderAsync`                                          | Fact | Pages are headed in order.                                                   |
| `AnImageIsPlacedBetweenTheBlocksAroundItAndReturnedWithItsLabelAsync` | Fact | An image is placed between the blocks around it and returned with its label. |
| `WithoutImagesNoneAreReturnedOrNamedAsync`                            | Fact | Without images none are returned or named.                                   |
| `FiftyOnePagesAreRefusedAsync`                                        | Fact | Fifty one pages are refused.                                                 |
| `TextBeyondTheCapIsCutAndMarkedAsync`                                 | Fact | Text beyond the cap is cut and marked.                                       |
| `AnEncryptedDocumentIsRefusedAsEncryptedAsync`                        | Fact | An encrypted document is refused as encrypted.                               |
| `ADocumentWithNoPagesIsRefusedAsync`                                  | Fact | A document with no pages is refused.                                         |
| `RandomBytesAfterTheHeaderAreRefusedAsync`                            | Fact | Random bytes after the header are refused.                                   |
| `ATruncatedFileEndsInARefusalOrAMarkedPageAsync`                      | Fact | A truncated file ends in a refusal or a marked page.                         |
| `ACrossReferenceTableThatPointsAtItselfTerminatesAsync`               | Fact | A cross reference table that points at itself terminates.                    |
| `APageTreeWithACycleTerminatesAsync`                                  | Fact | A page tree with a cycle terminates.                                         |
| `AStreamClaimingAHugeLengthTerminatesAsync`                           | Fact | A stream claiming a huge length terminates.                                  |
| `AFlateBombIsRefusedAsync`                                            | Fact | A flate bomb is refused.                                                     |
| `AFormThatDrawsItselfTerminatesAsync`                                 | Fact | A form that draws itself terminates.                                         |
| `DeeplyNestedArraysTerminateAsync`                                    | Fact | Deeply nested arrays terminate.                                              |
| `ACancelledReadStopsAsync`                                            | Fact | A cancelled read stops.                                                      |

### AskJoobyPdfExtractionGateTests

`Jube.Test.AskJooby.Attachments.AskJoobyPdfExtractionGateTests` — 2 tests. Category: Unit. Collection: WallClock.

| Test                                               | Kind | Verifies                                               |
|----------------------------------------------------|------|--------------------------------------------------------|
| `TheThirdConcurrentReadIsBusyAsync`                | Fact | The third concurrent read is busy.                     |
| `AReadOverTheDeadlineKeepsItsSlotUntilItEndsAsync` | Fact | A read over the deadline keeps its slot until it ends. |

### AskJoobyAttachmentContextBuilderTests

`Jube.Test.AskJooby.Attachments.AskJoobyAttachmentContextBuilderTests` — 11 tests. Category: Unit.

| Test                                                        | Kind | Verifies                                                         |
|-------------------------------------------------------------|------|------------------------------------------------------------------|
| `ATextFileIsScreenedAndIncludedUnderItsNameAsync`           | Fact | A text file is screened and included under its name.             |
| `ATextFileThatTripsTheGuardIsWithheldAsync`                 | Fact | A text file that trips the guard is withheld.                    |
| `ALargeTextFileGoesToTheDescriberAsync`                     | Fact | A large text file goes to the describer.                         |
| `PdfTextIsScreenedAndItsImagesFollowWithLabelsInOrderAsync` | Fact | PDF text is screened and its images follow with labels in order. |
| `APdfThatTripsTheGuardSendsNeitherTextNorImagesAsync`       | Fact | A PDF that trips the guard sends neither text nor images.        |
| `ALargePdfGoesToTheDescriberAsLinesAsync`                   | Fact | A large PDF goes to the describer as lines.                      |
| `AtMostSixImagesAreSentAndTheRestAreNamedAsync`             | Fact | At most six images are sent and the rest are named.              |
| `WithImagesSwitchedOffNoneAreSentAndEachIsNamedAsync`       | Fact | With images switched off none are sent and each is named.        |
| `AProducedImageIsNotSentBackAsync`                          | Fact | A produced image is not sent back.                               |
| `AMessageWithoutImagesIsASingleText`                        | Fact | A message without images is a single text.                       |
| `EachImageFollowsItsLabelInTheMessage`                      | Fact | Each image follows its label in the message.                     |

### AttachmentContentSurvivesChatPipelineTests

`Jube.Test.AskJooby.Attachments.AttachmentContentSurvivesChatPipelineTests` — 1 test. Category: Unit.

| Test                                                       | Kind | Verifies                                                         |
|------------------------------------------------------------|------|------------------------------------------------------------------|
| `TheImageReachesTheModelOnTheFirstCallAndAfterASteerAsync` | Fact | The image reaches the model on the first call and after a steer. |

### AskJoobyDirectPromptTests

`Jube.Test.AskJooby.AskJoobyDirectPromptTests` — 4 tests. Category: Unit.

| Test                                                        | Kind   | Verifies                                                                                 |
|-------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `OneToolLessCallIsMadeRecordedAndSavedAsync`                | Fact   | With a stubbed model: one call with no tools, the messages, run and model call recorded. |
| `AnInjectionInThePromptOrAValueStopsBeforeAnyCallAsync`     | Theory | A screened prompt or value is recorded as rejected and never sent.                       |
| `AnAnswerOverTheTurnBudgetIsDiscardedAsync`                 | Fact   | The automated turn token budget.                                                         |
| `AProviderFailureFailsTheRunWithoutRepeatingThePromptAsync` | Fact   | A provider error fails the run and leaks no text.                                        |

### InstructionsBuilderDirectTests

`Jube.Test.AskJooby.InstructionsBuilderDirectTests` — 2 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                       |
|-------------------------------------------------------------------------|------|------------------------------------------------|
| `ADirectRequestHasThePersonaScopeGuardAndAdditionsButNothingAboutTools` | Fact | The standing instructions of a direct request. |
| `TheAgentInstructionsStillOpenWithTheSameHeadersInTheSameOrder`         | Fact | Agent instructions are unchanged.              |

### PostgresSqlValidatorApplicationSchemaTests

`Jube.Test.AskJooby.PostgresSqlValidatorApplicationSchemaTests` — 7 theories and facts. Category: Unit.

| Test                                                                   | Kind   | Verifies                                                                      |
|------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `TemplateRelationsAreQualifiedWithTheApplicationSchema`                | Theory | Template relations are qualified with the application schema.                 |
| `AnAcceptedQualifierOnAnUnfilteredRelationBecomesTheApplicationSchema` | Theory | `public.` on an unfiltered relation is read as the application schema.        |
| `AnyOtherSchemaIsRefused`                                              | Theory | A relation qualified with any other schema or a database name is refused.     |
| `ProtectedRelationsStayProtectedWhenQualifiedWithTheApplicationSchema` | Theory | Protected relations stay refused when qualified with the application schema.  |
| `TheWholeAttackCorpusIsStillRefused`                                   | Theory | The validator attack corpus is refused when the application schema is `jube`. |
| `LegitimateStatementsStillRewrite`                                     | Theory | The legitimate statements of the corpus rewrite under `jube`.                 |
| `OnAPublicInstanceTheJubeSchemaIsNotAccepted`                          | Fact   | Where the application is in `public`, `jube.` is refused.                     |

## Conversation file service

### AskJoobyFileServiceTests

`Jube.Test.AskJooby.Attachments.AskJoobyFileServiceTests` — 5 tests. Category: Service. Collection: Database.

| Test                                                                       | Kind   | Verifies                                                                                                             |
|----------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------|
| `ATextUploadIsStoredUnderTheTypeDecidedFromItsNameAndContentAsync`         | Fact   | A text upload is stored under the type decided from its name and content.                                            |
| `APdfStoresItsExtractedTextBesideItHiddenFromTheListAndRemovedWithItAsync` | Fact   | A pdf stores its extracted text beside it hidden from the list and removed with it.                                  |
| `ARefusedUploadStoresNothingAsync`                                         | Theory | A refused upload stores nothing.                                                                                     |
| `AFileOrConversationOfAnotherUserOrTenantIsNotFoundAsync`                  | Fact   | A file or conversation of another user or tenant is not found.                                                       |
| `AnAttachmentTheScanRefusesIsNotStoredAsync`                               | Fact   | An attachment the upload scan refuses or cannot scan is answered with the matching error code and nothing is stored. |

### AttachmentClaimsTests

`Jube.Test.AskJooby.AttachmentClaimsTests` — 3 tests. Category: AskJooby.

A reply that names a file the turn never attached.

| Test                                           | Kind   | Verifies                                               |
|------------------------------------------------|--------|--------------------------------------------------------|
| `ANamedFileThatWasNeverAttachedIsReported`     | Fact   | A named file that was never attached is reported.      |
| `AnAttachedFileAndADocumentPathAreNotReported` | Fact   | An attached file and a document path are not reported. |
| `TheValidatorIsToldWhichFilesTheTurnProduced`  | Fact   | The validator is told which files the turn produced.   |

### ApprovalRequesterTests

`Jube.Test.AskJooby.ApprovalRequesterTests` — 2 tests. Category: AskJooby.

An approved write goes back to the agent that asked for it.

| Test                                               | Kind | Verifies                                              |
|----------------------------------------------------|------|-------------------------------------------------------|
| `AnApprovedCallGoesBackToTheAgentThatAskedForIt`   | Fact | The turn is pinned to the agent whose call was gated. |
| `AToolNobodyCalledIsRoutedAsUsual`                 | Fact | With no matching call the turn is routed normally.    |

### ScratchDataToolsTests

`Jube.Test.AskJooby.ScratchDataToolsTests` — 1 test. Category: AskJooby.

Preparing training data writes only a temporary cached copy, so it does not ask for approval.

| Test                                    | Kind | Verifies                                                 |
|-----------------------------------------|------|----------------------------------------------------------|
| `OnlyTheTrainingDataWritesSkipApproval` | Fact | The exempt tools are exactly the training data writes.   |

### CachePointerAiFunctionTests

`Jube.Test.AskJooby.CachePointerAiFunctionTests` — 4 tests. Category: AskJooby.

The quick evaluation tools read prepared data by pointer, so no row passes through the conversation.

| Test                                    | Kind | Verifies                                          |
|-----------------------------------------|------|---------------------------------------------------|
| `APointerStandsInForTheRowsAsync`       | Fact | Rows and labels are read from the pointer.        |
| `TheRowsAreNoLongerRequired`            | Fact | The schema offers a pointer in place of the rows. |
| `RowsAndAPointerTogetherAreRefusedAsync`| Fact | Both together are refused.                        |
| `ALabelColumnGivenByNameIsRefusedAsync` | Fact | A label column given by name is refused.          |
