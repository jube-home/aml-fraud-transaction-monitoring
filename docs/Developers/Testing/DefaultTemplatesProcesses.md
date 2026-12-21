---
layout: default
title: Default Templates and Processes
nav_order: 41
parent: Testing
grand_parent: Developers
---

# Default Templates and Processes

Tests of the default process templates: the global template table and its seed, the copy of the templates into a tenant,
the reset that keeps what a person edited, the provisioning service and its permission, and the process library
installer that no longer installs into every tenant. The database tests insert their own fixture templates under a
reserved key prefix and remove them afterwards, so they do not depend on the shipped library. The capture test
regenerates the template seed from the process library when the environment variable `JubeProcessTemplateCapture` names
the file to write, and the parity tests pin the committed seed to what the library renders.

### DefaultProcessConventionTests

`Jube.Test.Convention.DefaultProcessConventionTests` — 6 tests. Category: Unit.

| Test                                                                                          | Kind | Verifies                                                                                                         |
|-----------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------|
| `TheProcessProvisionSqlNeverDeletesTruncatesOrDropsAndAlwaysWritesUtc`                        | Fact | The process provision sql never deletes truncates or drops and always writes utc.                                |
| `EveryWriteToATenantTableInTheProcessProvisionSqlIsBoundToTheTenantParameter`                 | Fact | Every write to a tenant table in the process provision sql is bound to the tenant parameter.                     |
| `TheOwnershipTextTheSqlMatchesOnIsTheTextTheInstallerAndTheCatalogueWrite`                    | Fact | The ownership text the sql matches on is the text the installer and the catalogue write.                         |
| `TheProcessTemplateRepositoryOnlyReads`                                                       | Fact | The process template repository only reads.                                                                      |
| `TheSeedCallsTheProvisionFunctionWithTheTenantOfTheExampleModelAndTakesTheLatchInTheSameUnit` | Fact | The seed calls the provision function with the tenant of the example model and takes the latch in the same unit. |
| `TheInstallerNoLongerLoopsATenantWithoutTheLatchIntoInstalling`                               | Fact | The installer no longer loops a tenant without the latch into installing.                                        |

### DefaultProcessCopyTests

`Jube.Test.DefaultTemplates.Process.DefaultProcessCopyTests` — 9 tests. Category: Service. Collection: Database.

| Test                                                                                        | Kind | Verifies                                                                                              |
|---------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `ProvisionIntoAnEmptyTenantWritesEveryTemplateAsAnApprovedFirstVersionAsync`                | Fact | Provision into an empty tenant writes every template as an approved first version.                    |
| `TheCopyEqualsWhatTheInstallerWroteColumnForColumnAsync`                                    | Fact | The copy equals what the installer wrote column for column.                                           |
| `TheDefinitionGuidIsTheTenantGenerationAndTemplateHashedAndTheMarkerIsTheTemplateGuidAsync` | Fact | The definition guid is the tenant generation and template hashed and the marker is the template guid. |
| `ADefinitionKeyTheTenantAuthoredItselfIsSkippedAndReportedAndTheRestAreInstalledAsync`      | Fact | A definition key the tenant authored itself is skipped and reported and the rest are installed.       |
| `ADefinitionTheOldInstallerWroteIsAdoptedWithoutADuplicateOrANewVersionAsync`               | Fact | A definition the old installer wrote is adopted without a duplicate or a new version.                 |
| `ProvisioningTwiceCopiesNothingTheSecondTimeAsync`                                          | Fact | Provisioning twice copies nothing the second time.                                                    |
| `ALocalisedNameAndDescriptionAreWrittenWhileTheKeyAndTheMarkerPrefixStayAsync`              | Fact | A localised name and description are written while the key and the marker prefix stay.                |
| `TheDecisionTableIsCopiedWithItsKindAndNoProcessTypeAsync`                                  | Fact | The decision table is copied with its kind and no process type.                                       |
| `AProvisionForATenantThatDoesNotExistFailsAndWritesNothingAsync`                            | Fact | A provision for a tenant that does not exist fails and writes nothing.                                |

### DefaultProcessProvisionServiceTests

`Jube.Test.DefaultTemplates.Process.DefaultProcessProvisionServiceTests` — 7 tests. Category: Service. Collection: Database.

| Test                                                                                                                 | Kind | Verifies                                                                                                                                  |
|----------------------------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------|
| `ProvisionCopiesEveryTemplateOnceAndASecondCallIsAConflictAsync`                                                     | Fact | Provision copies every template once and a second call is a conflict.                                                                     |
| `ProvisioningOneTenantLeavesTheOtherUntouchedAsync`                                                                  | Fact | Provisioning one tenant leaves the other untouched.                                                                                       |
| `ACallerWithoutPermissionNinetyFourIsForbiddenEvenWithTheProcessAuthoringPermissionAsync`                            | Fact | A caller without permission ninety four is forbidden even with the process authoring permission.                                          |
| `StateCountsWhatIsPristineEditedAndRetiredAsync`                                                                     | Fact | State counts what is pristine edited and retired.                                                                                         |
| `ResetThroughTheServiceKeepsAnEditedProcessAndReportsItAsync`                                                        | Fact | Reset through the service keeps an edited process and reports it.                                                                         |
| `AFailureInTheMiddleOfTheCopyWritesNothingTakesNoLatchAndLeaksNoDatabaseTextAsync`                                   | Fact | A failure in the middle of the copy writes nothing takes no latch and leaks no database text.                                             |
| `TheProcessResetToolDescriptionStatesThatNothingAPersonChangedIsLostAndTheProcessToolsNameOnlyTheProcessPermissions` | Fact | The process reset tool description states that nothing a person changed is lost, and the process tools name only the process permissions. |

### DefaultProcessResetTests

`Jube.Test.DefaultTemplates.Process.DefaultProcessResetTests` — 11 tests. Category: Service. Collection: Database.

| Test                                                                       | Kind | Verifies                                                                           |
|----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `ResetIsANoOpWhenEveryDefinitionIsAsShippedAsync`                          | Fact | Reset is a no op when every definition is as shipped.                              |
| `ANewerTemplateIsTakenAsANewApprovedVersionAndTheOldOneIsSupersededAsync`  | Fact | A newer template is taken as a new approved version and the old one is superseded. |
| `AVersionAPersonEditedIsKeptAndReportedAndGetsNoNewVersionAsync`           | Fact | A version a person edited is kept and reported and gets no new version.            |
| `AVersionAPersonSuspendedIsKeptAsync`                                      | Fact | A version a person suspended is kept.                                              |
| `AVersionTheCatalogueSuspendedForTheGuardIsReplacedByANewApprovedOneAsync` | Fact | A version the catalogue suspended for the guard is replaced by a new approved one. |
| `ADefinitionTheTenantDeletedComesBackUnderTheNextGenerationAsync`          | Fact | A definition the tenant deleted comes back under the next generation.              |
| `ADefinitionTheTenantAuthoredIsUntouchedByteForByteAsync`                  | Fact | A definition the tenant authored is untouched byte for byte.                       |
| `ResetNeverTouchesTheWiringOrTheRuntimeOfTheTenantAsync`                   | Fact | Reset never touches the wiring or the runtime of the tenant.                       |
| `ResetInOneTenantChangesNoRowOfAnotherTenantAsync`                         | Fact | Reset in one tenant changes no row of another tenant.                              |
| `ResetNeverRemovesARowAsync`                                               | Fact | Reset never removes a row.                                                         |
| `ThePreviewCountsPristineEditedAndMissingAsync`                            | Fact | The preview counts pristine edited and missing.                                    |

### DefaultProcessResourceLocalisationTests

`Jube.Test.DefaultTemplates.Process.DefaultProcessResourceLocalisationTests` — 2 tests. Category: Unit.

| Test                                                                | Kind   | Verifies                                                                       |
|---------------------------------------------------------------------|--------|--------------------------------------------------------------------------------|
| `EveryTemplateHasANeutralNameAndDescriptionEqualToItsTemplateRow`   | Fact   | Every template has a neutral name and description equal to its template row.   |
| `EveryTemplateIsTranslatedInEveryLocaleWithinTheLengthOfTheColumns` | Theory | Every template is translated in every locale within the length of the columns. |

### DefaultProcessSeedParityTests

`Jube.Test.DefaultTemplates.Process.DefaultProcessSeedParityTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                                                                 | Kind | Verifies                                                                                                       |
|------------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `TheDemonstrationTenantHoldsEveryTemplateAndTheProcessLatchWithoutTheCatalogueJobEverHavingRunAsync` | Fact | The demonstration tenant holds every template and the process latch without the catalogue job ever having run. |
| `TheSeedPathAndTheRuntimePathProduceEqualTreesAsync`                                                 | Fact | The seed path and the runtime path produce equal trees.                                                        |
| `RunningTheSeedASecondTimeInsertsNothingAsync`                                                       | Fact | Running the seed a second time inserts nothing.                                                                |

### DefaultProcessTemplateCaptureTests

`Jube.Test.DefaultTemplates.Process.DefaultProcessTemplateCaptureTests` — 1 test. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                            |
|------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `TheCaptureWritesTheTemplateSeedFromTheLibraryWhenAnOutputPathIsGiven` | Fact | The capture writes the template seed from the library when an output path is given. |

### DefaultProcessTemplateParityTests

`Jube.Test.DefaultTemplates.Process.DefaultProcessTemplateParityTests` — 4 tests. Category: Unit.

| Test                                                                               | Kind | Verifies                                                                                          |
|------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `TheCommittedTemplateSeedIsExactlyWhatTheCaptureWouldWriteFromTheLibraryNow`       | Fact | The committed template seed is exactly what the capture would write from the library now.         |
| `EveryLibraryDefinitionHasATemplateRowOfTheSameIdentityAndNothingIsMissingOrExtra` | Fact | Every library definition has a template row of the same identity and nothing is missing or extra. |
| `TheTemplateGuidIsTheMd5OfTheTableKindAndKeyAsAGuid`                               | Fact | The template guid is the md5 of the table kind and key as a guid.                                 |
| `NoTemplateContentContainsTheQuoteTheSeedWrapsItsDocumentsIn`                      | Fact | No template content contains the quote the seed wraps its documents in.                           |

### DefaultProcessTemplateSchemaTests

`Jube.Test.DefaultTemplates.Process.DefaultProcessTemplateSchemaTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                       | Kind | Verifies                                                                            |
|----------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `TheTemplateTableHoldsExactlyTheColumnsOfThePlanAndNoTenantAsync`          | Fact | The template table holds exactly the columns of the plan and no tenant.             |
| `TheKindAndKeyAreUniqueTogetherAndTheTableAndEveryColumnHaveACommentAsync` | Fact | The kind and key are unique together and the table and every column have a comment. |
| `TheProcessDefinitionCarriesANullableMarkerWithACommentAsync`              | Fact | The process definition carries a nullable marker with a comment.                    |
| `TheApplicationConnectionRefusesAWriteToTheProcessTemplatesAsync`          | Fact | The application connection refuses a write to the process templates.                |

### DefaultProcessTemplateTests

`Jube.Test.DefaultTemplates.Process.DefaultProcessTemplateTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                                 | Kind | Verifies                                                                                      |
|--------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `TheTemplateSeedHoldsEveryLibraryProcessAndNothingElseAsync`                         | Fact | The template seed holds every library process and nothing else.                               |
| `EveryTemplateHasAStableGuidWithinTheColumnLimitsAndIsProductDataAsync`              | Fact | Every template has a stable guid within the column limits and is product data.                |
| `EveryTemplatePassesTheGuardAndItsStoredOutputsAreWhatTheGuardComputesNowAsync`      | Fact | Every template passes the guard and its stored outputs are what the guard computes now.       |
| `EveryProcessAndDecisionAProcessCallsIsItselfATemplateAsync`                         | Fact | Every process and decision a process calls is itself a template.                              |
| `EveryCandidateGroupNamesOnlyTheRolesTheDefaultRolesProvideAsync`                    | Fact | Every candidate group names only the roles the default roles provide.                         |
| `NoTemplateNamesTheExampleModelItsWorkflowOrAFormThatProvisioningDoesNotCreateAsync` | Fact | No template names the example model its workflow or a form that provisioning does not create. |

### ProcessLibraryInstallerAfterTemplatesTests

`Jube.Test.DefaultTemplates.Process.ProcessLibraryInstallerAfterTemplatesTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                             | Kind | Verifies                                                                                 |
|----------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `ATenantWithoutTheProcessLatchReceivesNothingFromTheInstallerAsync`              | Fact | A tenant without the process latch receives nothing from the installer.                  |
| `ATenantWithTheLatchTakesANewerTemplateThroughTheTemplateTableAsync`             | Fact | A tenant with the latch takes a newer template through the template table.               |
| `TheDemonstrationTenantStillReceivesTheExampleWiringAndTheTwoDraftsOnceAsync`    | Fact | The demonstration tenant still receives the example wiring and the two drafts once.      |
| `AProvisionedVersionIsRecognisedAsInstallerOwnedByTheRuleTheSubmitPathUsesAsync` | Fact | A provisioned version is recognised as installer owned by the rule the submit path uses. |

### PenTestDefaultProvisionProcess

`Jube.Test.Security.DefaultProvision.PenTestDefaultProvisionProcess` — 2 tests. Category: PenTest. Collection: Database.

| Test                                                                                             | Kind   | Verifies                                                                                                    |
|--------------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------|
| `Area2_AUserHoldingOnlyTheVisualisationPermissionIsForbiddenAndNothingIsCopiedAsync`             | Theory | Area2 a user holding only the visualisation permission is forbidden and nothing is copied.                  |
| `Area2_ProvisionCopiesProcessesOnlyIntoTheCallersTenantOnceAndAResetCannotBeMovedByTheBodyAsync` | Fact   | Area2 provision copies processes only into the callers tenant once and a reset cannot be moved by the body. |

### ProcessPreservationDefaultTemplateTests

`Jube.Test.Preservation.ProcessPreservationDefaultTemplateTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                       | Kind | Verifies                                                                          |
|----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `TheDefaultTemplateMarkerOfAProcessTravelsThroughAnExportAndAnImportAsync` | Fact | The default template marker of a process travels through an export and an import. |
