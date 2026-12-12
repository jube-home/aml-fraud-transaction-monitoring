---
layout: default
title: Default Templates and Provisioning
nav_order: 40
parent: Testing
grand_parent: Developers
---

# Default Templates and Provisioning

Tests of the default template tables, the generic provisioning of default content into a tenant, and the visualisation
copy and reset. The provisioning tests insert their own small set of templates and remove it afterwards, so they do not
depend on the shipped library. The template, seed parity and localisation tests read the shipped library: the template
rows of the migrated database, the copy the demonstration seed made against a copy made by the runtime service, and the
resources in nine locales.

## General

### DefaultProvisionConventionTests

`Jube.Test.Convention.DefaultProvisionConventionTests` — 6 tests. Category: Unit.

| Test                                                                                      | Kind | Verifies                                                                                                                                     |
|-------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------|
| `TheProvisionSqlNeverDeletesTruncatesOrDropsAndAlwaysWritesUtc`                           | Fact | The provision sql never deletes truncates or drops and always writes utc.                                                                    |
| `EveryCopyStatementOfTheProvisionSqlFiltersOnTheTenantParameter`                          | Fact | Every copy statement of the provision sql filters on the tenant parameter.                                                                   |
| `TheEndpointsMapTheThreeRoutesAndGuardTheTwoPostsWithTheAntiforgeryCheck`                 | Fact | The endpoints map the three routes and guard the two posts with the antiforgery check.                                                       |
| `TheTemplateRepositoriesOnlyReadAndNeverWriteATemplateTable`                              | Fact | The template repositories only read and never write a template table.                                                                        |
| `TheLatchRepositoryTakesTheTenantInEveryPredicate`                                        | Fact | The latch repository takes the tenant in every predicate.                                                                                    |
| `EveryAreaHasItsOwnThreeToolsCataloguedWithItsOwnPermissionsAndOnlyTheResetIsDestructive` | Fact | Every area has its own three tools (state, provision and reset), catalogued with that area's permissions, and only the reset is destructive. |

### DefaultProvisionAreasTests

`Jube.Test.DefaultTemplates.Provision.DefaultProvisionAreasTests` — 7 tests. Category: Unit.

| Test                                                                                               | Kind   | Verifies                                                                                                        |
|----------------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------|
| `AllFourAreasAreRegisteredAndNoneIsListedAsPending`                                                | Fact   | All four areas are registered and none is listed as pending.                                                    |
| `EveryAreaOfTheEnumIsRegisteredOrPendingExactlyOnce`                                               | Fact   | Every area of the enum is registered or pending exactly once.                                                   |
| `TheEnumNumbersAreTheOnesTheWireAndTheAgentsDocument`                                              | Fact   | The enum numbers are the ones the wire and the agents document.                                                 |
| `TheVisualisationAreaNeedsPermissionNinetyThreeToProvisionAndAlsoReadsTheVisualisationPermissions` | Fact   | The visualisation area needs permission ninety three to provision and also reads the visualisation permissions. |
| `FindAnswersNothingForAnAreaThatIsNotRegistered`                                                   | Theory | Find answers nothing for an area that is not registered.                                                        |
| `EveryRegisteredAreaCarriesAProvisionPermissionAResourcesTypeAndAChangeArea`                       | Fact   | Every registered area carries a provision permission, a resources type and a change area.                       |
| `EachAreaAnswersOnlyItsOwnPermissionToProvisionAndItsOwnReadPermissionsBesideItForTheState`        | Fact   | Each area answers only its own permission to provision, and its own read permissions beside it for the state.   |

### DefaultProvisionPermissionSeedTests

`Jube.Test.DefaultTemplates.Provision.DefaultProvisionPermissionSeedTests` — 4 tests. Category: Service. Collection:
Database.

| Test                                                                      | Kind | Verifies                                                                        |
|---------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `TheFourPermissionsExistWithTheNamesOfThePlanAsync`                       | Fact | The four permissions exist with the names of the plan.                          |
| `EachPermissionIsGrantedOnlyToRolesNamedAdministratorAndOncePerRoleAsync` | Fact | Each permission is granted only to roles named administrator and once per role. |
| `EveryAdministratorRoleHoldsEachPermissionAsync`                          | Fact | Every administrator role holds each permission.                                 |
| `ThePermissionNumbersCollideWithNothingElseInThePermissionTableAsync`     | Fact | The permission numbers collide with nothing else in the permission table.       |

### DefaultProvisionResourcesTests

`Jube.Test.DefaultTemplates.Provision.DefaultProvisionResourcesTests` — 3 tests. Category: Unit.

| Test                                                            | Kind   | Verifies                                                                   |
|-----------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `EveryKeyIsTranslatedAndDiffersFromTheNeutralTextInEveryLocale` | Theory | Every key is translated and differs from the neutral text in every locale. |
| `TheNeutralTextOfEveryKeyIsPresentAndCarriesNoDatabaseWording`  | Fact   | The neutral text of every key is present and carries no database wording.  |
| `TheVisualisationNameResourceExistsForTheB2BundleToFill`        | Fact   | The visualisation name resource exists for the b2 bundle to fill.          |

### DefaultProvisionServiceTests

`Jube.Test.DefaultTemplates.Provision.DefaultProvisionServiceTests` — 14 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ProvisionCopiesEveryTemplateAndTakesTheLatchAsync`            | Fact   | Provision copies every template and takes the latch.               |
| `ProvisionTwiceIsAConflictAndCopiesNothingMoreAsync`           | Fact   | Provision twice is a conflict and copies nothing more.             |
| `TwoTenantsProvisionIndependentlyAsync`                        | Fact   | Two tenants provision independently.                               |
| `ConcurrentProvisionsOfOneTenantCopyOnceAsync`                 | Fact   | Concurrent provisions of one tenant copy once.                     |
| `AUserWithoutTheProvisionPermissionIsForbiddenAsync`           | Fact   | A user without the provision permission is forbidden.              |
| `ANullOrUnknownUserIsNotAuthenticatedAsync`                    | Fact   | A null or unknown user is not authenticated.                       |
| `AnAreaOutsideTheRegistryIsAValidationFailureAsync`            | Theory | An area outside the registry is a validation failure.              |
| `AnAreaThatIsNotRegisteredIsRefusedAndCopiesNothingAsync`      | Theory | An area that is not registered is refused and copies nothing.      |
| `StateReportsNotProvisionedThenProvisionedWithCountsAsync`     | Fact   | State reports not provisioned then provisioned with counts.        |
| `StateOfOneTenantNeverShowsAnotherTenantsLatchAsync`           | Fact   | State of one tenant never shows another tenants latch.             |
| `ResetBeforeProvisionIsAConflictAsync`                         | Fact   | Reset before provision is a conflict.                              |
| `ProvisionPublishesOneChangeEventForTheAreaAsync`              | Fact   | Provision publishes one change event for the area.                 |
| `ACancelledTokenStopsProvisionAndLeavesNoLatchAsync`           | Fact   | A cancelled token stops provision and leaves no latch.             |
| `TheLandlordWithoutTheGrantMayStillProvisionItsOwnTenantAsync` | Fact   | The landlord without the grant may still provision its own tenant. |

### DefaultProvisionTamperingTests

`Jube.Test.DefaultTemplates.Provision.DefaultProvisionTamperingTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                                          | Kind | Verifies                                                                                                                                                                                                                                         |
|-------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryIdentityAndAuditFieldOfACopyAndOfTheLatchIsServerAssignedAsync`         | Fact | Every copy belongs to the caller's tenant, carries the caller as creator, a creation time of now, version one, no import, a fresh Guid that is not the template's and the template's marker, and the latch records the caller's tenant and user. |
| `AForgedTemplateMarkerInAnotherTenantIsNeitherAdoptedNorTouchedByAResetAsync` | Fact | A row in another tenant that carries a default template marker it did not get from provisioning is left exactly as it was by a reset of this tenant, and gives that tenant no latch.                                                             |

### DefaultTemplatePocoTests

`Jube.Test.DefaultTemplates.Provision.DefaultTemplatePocoTests` — 2 tests. Category: Unit.

| Test                                                 | Kind | Verifies                                                      |
|------------------------------------------------------|------|---------------------------------------------------------------|
| `TheMarkerOfTheRegistryHoldsTheNextUnusedKey`        | Fact | The marker of the registry holds the next unused key.         |
| `TheMarkerOfTheRegistryVersionHoldsTheNextUnusedKey` | Fact | The marker of the registry version holds the next unused key. |

### DefaultTemplateSchemaTests

`Jube.Test.DefaultTemplates.Provision.DefaultTemplateSchemaTests` — 10 tests. Category: Service. Collection: Database.

| Test                                                                                | Kind   | Verifies                                                                                     |
|-------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------|
| `TheFiveTablesExistWithTheColumnsOfThePlanAsync`                                    | Fact   | The five tables exist with the columns of the plan.                                          |
| `EveryTableAndEveryColumnHasANonEmptyCommentAsync`                                  | Fact   | Every table and every column has a non empty comment.                                        |
| `TheLatchIndexIsUniqueAndPartialOnLiveRowsAsync`                                    | Fact   | The latch index is unique and partial on live rows.                                          |
| `TheKeyIsUniqueOnEveryKeyedTemplateTableAsync`                                      | Theory | The key is unique on every keyed template table.                                             |
| `EveryChildTemplateTableHasAnIndexOnItsParentIdAsync`                               | Theory | Every child template table has an index on its parent id.                                    |
| `NoTemplateTableHasATenantColumnAndTheLatchHasANonNullOneAsync`                     | Fact   | No template table has a tenant column and the latch has a non null one.                      |
| `TheMarkerIsOnTheRegistryAndItsVersionOnlyAndIsNullableWithACommentAsync`           | Fact   | The marker is on the registry and its version only and is nullable with a comment.           |
| `TheApplicationRoleScriptsWithholdWriteOfTheTemplatesAfterGrantingTheTables`        | Theory | The application role scripts withhold write of the templates after granting the tables.      |
| `TheMigrationWithholdsWriteOfTheTemplatesFromTheApplicationRoleWhenItExists`        | Fact   | The migration withholds write of the templates from the application role when it exists.     |
| `TheApplicationConnectionRefusesAWriteToATemplateAndAPhysicalDeleteOfTheLatchAsync` | Fact   | The application connection refuses a write to a template and a physical delete of the latch. |

### DefaultVisualisationCopyTests

`Jube.Test.DefaultTemplates.Visualisation.DefaultVisualisationCopyTests` — 10 tests. Category: Service. Collection:
Database.

| Test                                                                      | Kind | Verifies                                                                            |
|---------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `TheRegistryCopyCarriesTheTemplateFieldsAndTheMarkerAsync`                | Fact | The registry copy carries the template fields and the marker.                       |
| `TheChildrenAreCopiedWithTheirFieldsAndSeriesAsync`                       | Fact | The children are copied with their fields and series.                               |
| `EveryCopiedRowHasAGuidThatIsNotTheTemplatesAndIsStableForTheTenantAsync` | Fact | Every copied row has a guid that is not the templates and is stable for the tenant. |
| `TheCallersRoleIsGrantedEveryCopyAsync`                                   | Fact | The callers role is granted every copy.                                             |
| `ANameAlreadyInUseGetsTheDefaultSuffixAndTheOwnRowIsNotTouchedAsync`      | Fact | A name already in use gets the default suffix and the own row is not touched.       |
| `ADeletedRowDoesNotCountAsANameCollisionAsync`                            | Fact | A deleted row does not count as a name collision.                                   |
| `TheTemplateRowsAreNeverChangedByProvisioningAsync`                       | Fact | The template rows are never changed by provisioning.                                |
| `ARoleOfAnotherTenantIsRefusedByTheGuardAndNothingIsCopiedAsync`          | Fact | A role of another tenant is refused by the guard and nothing is copied.             |
| `ADeletedTenantIsRefusedByTheGuardAsync`                                  | Fact | A deleted tenant is refused by the guard.                                           |
| `AFailureMidCopyRollsEverythingBackIncludingTheLatchAsync`                | Fact | A failure mid copy rolls everything back including the latch.                       |

### DefaultVisualisationQueryTests

`Jube.Test.DefaultTemplates.Visualisation.DefaultVisualisationQueryTests` — 4 tests. Category: Service. Collection:
Database.

| Test                                                                  | Kind | Verifies                                                                     |
|-----------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `TheTemplateKeysListIncludesTheFixtureKeysInTheOrderOfTheirSortAsync` | Fact | The template keys list includes the fixture keys in the order of their sort. |
| `ThePreviewOfATenantThatHasNothingCountsEveryTemplateAsMissingAsync`  | Fact | The preview of a tenant that has nothing counts every template as missing.   |
| `ThePreviewNamesTheEditedDefaultsAndChangesNothingAsync`              | Fact | The preview names the edited defaults and changes nothing.                   |
| `ThePreviewOfOneTenantNeverCountsAnotherTenantsCopiesAsync`           | Fact | The preview of one tenant never counts another tenants copies.               |

### DefaultVisualisationResetTests

`Jube.Test.DefaultTemplates.Visualisation.DefaultVisualisationResetTests` — 10 tests. Category: Service. Collection:
Database.

| Test                                                          | Kind | Verifies                                                            |
|---------------------------------------------------------------|------|---------------------------------------------------------------------|
| `APristineCopyIsRetiredAndReplacedUnderANewGuidAsync`         | Fact | A pristine copy is retired and replaced under a new guid.           |
| `AnEditedCopyIsKeptRenamedAndNotMarkedAsADefaultAsync`        | Fact | An edited copy is kept renamed and not marked as a default.         |
| `TheKeptCopyKeepsItsChildrenAndTheEditAuditRowIsWrittenAsync` | Fact | The kept copy keeps its children and the edit audit row is written. |
| `ARowWithoutTheMarkerIsNeverTouchedByAResetAsync`             | Fact | A row without the marker is never touched by a reset.               |
| `AMissingCopyIsRecreatedAndCountedAsCopiedAsync`              | Fact | A missing copy is recreated and counted as copied.                  |
| `ExtraRoleGrantsOnAPristineCopySurviveTheResetAsync`          | Fact | Extra role grants on a pristine copy survive the reset.             |
| `AResetIncrementsTheGenerationAndStampsTheLatchAsync`         | Fact | A reset increments the generation and stamps the latch.             |
| `AResetOfOneTenantLeavesAnotherTenantsCopiesAloneAsync`       | Fact | A reset of one tenant leaves another tenants copies alone.          |
| `TheResetPreviewCountsPristineEditedAndMissingAsync`          | Fact | The reset preview counts pristine edited and missing.               |
| `ARegistryUpdateKeepsTheMarkerAsync`                          | Fact | A registry update keeps the marker.                                 |

### PenTestDefaultProvision

`Jube.Test.Security.DefaultProvision.PenTestDefaultProvision` — 3 tests. Category: PenTest. Collection: Database.

| Test                                                                                          | Kind   | Verifies                                                                                              |
|-----------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------|
| `Matrix_AnonymousAndUnknownCallersAreRefusedOnEveryRouteAndNothingIsCopiedAsync`              | Theory | Matrix anonymous and unknown callers are refused on every route and nothing is copied.                |
| `Matrix_AUserWithoutThePermissionIsForbiddenAndNothingIsCopiedAsync`                          | Theory | Matrix a user without the permission is forbidden and nothing is copied.                              |
| `Authorised_ProvisionCopiesOnlyIntoTheCallersTenantAndAnAreaOutsideTheRegistryIsRefusedAsync` | Fact   | Authorised provision copies only into the callers tenant and an area outside the registry is refused. |

### DefaultProvisionAreaValidatorTests

`Jube.Test.Validations.DefaultProvisionAreaValidatorTests` — 3 tests. Category: Unit.

| Test                                                        | Kind   | Verifies                                                              |
|-------------------------------------------------------------|--------|-----------------------------------------------------------------------|
| `ARegisteredAreaIsValid`                                    | Fact   | A registered area is valid.                                           |
| `AnAreaThatIsNotRegisteredIsRefusedWithTheLocalisedMessage` | Theory | An area that is not registered is refused with the localised message. |
| `AnAreaBecomesValidWhenItsDefinitionIsRegistered`           | Fact   | An area becomes valid when its definition is registered.              |

### DefaultVisualisationTemplateTests

`Jube.Test.DefaultTemplates.Visualisation.DefaultVisualisationTemplateTests` — 3 tests. Category: Service. Collection:
Database.

| Test                                                               | Kind | Verifies                                                                |
|--------------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `TheMigratedDatabaseHoldsExactlyTheShippedLibraryAsTemplatesAsync` | Fact | The migrated database holds exactly the shipped library as templates.   |
| `EveryTemplateRowOfTheDatabaseEqualsTheRowOfTheTemplateSeedAsync`  | Fact | Every template row of the database equals the row of the template seed. |
| `TheTemplateSeedIsGuardedAgainstRunningTwiceAsync`                 | Fact | The template seed is guarded against running twice.                     |

### DefaultVisualisationSeedParityTests

`Jube.Test.DefaultTemplates.Visualisation.DefaultVisualisationSeedParityTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                                                           | Kind | Verifies                                                                                                  |
|------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------|
| `TheSeededDemonstrationCopyEqualsAFreshRuntimeCopyColumnForColumnAsync`                        | Fact | The seeded demonstration copy equals a fresh runtime copy column for column.                              |
| `EveryCopyOfTheDemonstrationTenantHoldsExactlyOneGrantAndNoCopyIsSharedWithAnotherTenantAsync` | Fact | Every copy of the demonstration tenant holds exactly one grant and no copy is shared with another tenant. |

### DefaultVisualisationLocalisationTests

`Jube.Test.DefaultTemplates.Visualisation.DefaultVisualisationLocalisationTests` — 2 tests. Category: Service.
Collection: Database.

| Test                                                                   | Kind   | Verifies                                                                      |
|------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `ACopyInAnotherCultureCarriesTheResourceTextAndKeepsTheSqlTokensAsync` | Theory | A copy in another culture carries the resource text and keeps the sql tokens. |
| `AKeyWithNoResourceInTheCultureFallsBackToTheTemplateEnglishAsync`     | Fact   | A key with no resource in the culture falls back to the template english.     |

### DefaultVisualisationResourceLocalisationTests

`Jube.Test.DefaultTemplates.Visualisation.DefaultVisualisationResourceLocalisationTests` — 4 tests. Category: Unit.

| Test                                                                               | Kind   | Verifies                                                                                           |
|------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------|
| `EveryTemplateKeyHasANameAndADescriptionInTheNeutralResourceAndNothingElseIsThere` | Fact   | Every template key has a name and a description in the neutral resource and nothing else is there. |
| `TheEnglishResourceEqualsTheTemplateSeedForEveryKey`                               | Fact   | The english resource equals the template seed for every key.                                       |
| `EveryLocaleHasExactlyTheKeysOfTheNeutralResourceTranslatedAndNotCopied`           | Theory | Every locale has exactly the keys of the neutral resource translated and not copied.               |
| `EveryLocalisedNameIsShortTrimmedAndUniqueAmongTheRegistriesAndWithinItsRegistry`  | Theory | Every localised name is short trimmed and unique among the registries and within its registry.     |
