---
layout: default
title: Default Roles and Working Calendar
nav_order: 41
parent: Testing
grand_parent: Developers
---

# Default Roles and Working Calendar

Tests of the default security role templates, the default working calendar template, their provisioning and reset into a
tenant, the guard against granting more than the caller holds, and the pages and texts that describe them. The service
tests create their own scratch tenant, so they do not depend on the roles of the demonstration tenant.

## Default role and calendar tests

### DefaultRoleTemplateTests

`Jube.Test.DefaultTemplates.Role.DefaultRoleTemplateTests` — 9 tests. Category: Service.

| Test                                                                                | Kind   | Verifies                                                                                    |
|-------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------|
| `TheFourteenTemplatesOfThePlanAreShippedUnderTheirKeysAsync`                        | Fact   | The fourteen templates of the plan are shipped under their keys.                            |
| `OnlyTheAdministratorTemplateCarriesEveryPermissionAndHasNoRowsAsync`               | Fact   | Only the administrator template carries every permission and has no rows.                   |
| `NoTemplateGrantsAProvisionPermissionOrARetiredOneAsync`                            | Fact   | No template grants aprovision permission or aretired one.                                   |
| `EveryGrantNamesALivePermissionAsync`                                               | Fact   | Every grant names alive permission.                                                         |
| `TheProcessRolesKeepTheLegacyDemonstrationPermissionsLessTheRetiredOnesAsync`       | Fact   | The process roles keep the legacy demonstration permissions less the retired ones.          |
| `TheDashboardViewerReadsDashboardsOnlyAndTheAuditorHoldsNothingItCanWriteWithAsync` | Fact   | The dashboard viewer reads dashboards only and the auditor holds nothing it can write with. |
| `TheTemplateNamesAreUniqueAndEqualTheEnglishResourcesAsync`                         | Fact   | The template names are unique and equal the english resources.                              |
| `EveryRoleKeyIsTranslatedInEveryLocale`                                             | Theory | Every role key is translated in every locale.                                               |
| `TheMarkerColumnIsNullableOnTheRootRowsAndAbsentFromTheChildTablesAsync`            | Fact   | The marker column is nullable on the root rows and absent from the child tables.            |

### DefaultRoleProvisionTests

`Jube.Test.DefaultTemplates.Role.DefaultRoleProvisionTests` — 16 tests. Category: Service.

| Test                                                                         | Kind | Verifies                                                                           |
|------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `ProvisionCreatesEveryTemplateRoleWithItsMarkerAndPermissionSetAsync`        | Fact | Provision creates every template role with its marker and permission set.          |
| `TheAdministratorRoleHoldsEveryLivePermissionIncludingTheProvisionOnesAsync` | Fact | The administrator role holds every live permission including the provision ones.   |
| `OnlyTheAdministratorRoleOfTheTenantHoldsAProvisionPermissionAsync`          | Fact | Only the administrator role of the tenant holds aprovision permission.             |
| `ASameNamedRoleIsAdoptedByNameWithoutCaseKeepingItsGuidAndPermissionsAsync`  | Fact | Asame named role is adopted by name without case keeping its guid and permissions. |
| `ADuplicateSameNamedRoleIsReportedAsSkippedAndLeftAloneAsync`                | Fact | Aduplicate same named role is reported as skipped and left alone.                  |
| `TheProvisionedRolesAreTenantScopedAndAnotherTenantIsUntouchedAsync`         | Fact | The provisioned roles are tenant scoped and another tenant is untouched.           |
| `TheCopyGuidIsTheDocumentedHashOfTenantGenerationAndTemplateAsync`           | Fact | The copy guid is the documented hash of tenant generation and template.            |
| `PreviewCountsPristineEditedAndMissingAsync`                                 | Fact | Preview counts pristine edited and missing.                                        |
| `ResetRestoresTheEditedPermissionSetInPlaceAndWritesVersionRowsAsync`        | Fact | Reset restores the edited permission set in place and writes version rows.         |
| `ResetPutsARenamedRoleBackToItsDefaultNameAndKeepsItsUsersAttachedAsync`     | Fact | Reset puts arenamed role back to its default name and keeps its users attached.    |
| `ResetSkipsALockedRoleAndNeverTouchesARoleTheTenantCreatedAsync`             | Fact | Reset skips alocked role and never touches arole the tenant created.               |
| `ResetRecreatesAMissingRoleUnderTheNewGenerationAsync`                       | Fact | Reset recreates amissing role under the new generation.                            |
| `ResetAdoptsAnUnmarkedSameNamedRoleInsteadOfDuplicatingItAsync`              | Fact | Reset adopts an unmarked same named role instead of duplicating it.                |
| `TheCarriedPermissionsExcludeTheRetiredOnesAndIncludeEveryProvisionOneAsync` | Fact | The carried permissions exclude the retired ones and include every provision one.  |
| `AnOrdinaryUserWhoLacksPermissionsATemplateGrantsIsRefusedByTheGuardAsync`   | Fact | An ordinary user who lacks permissions atemplate grants is refused by the guard.   |
| `TheLandlordPassesTheGuardWithoutHoldingEveryPermissionAsync`                | Fact | The landlord passes the guard without holding every permission.                    |

### DefaultWorkingCalendarTests

`Jube.Test.DefaultTemplates.WorkingCalendar.DefaultWorkingCalendarTests` — 7 tests. Category: Service.

| Test                                                              | Kind | Verifies                                                                |
|-------------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `TheStandardTemplateIsMondayToFridayNineToFiveInUtcAsync`         | Fact | The standard template is monday to friday nine to five in utc.          |
| `ProvisionCreatesTheCalendarWithItsMarkerAndDaysAsync`            | Fact | Provision creates the calendar with its marker and days.                |
| `ProvisionAdoptsAnExistingCalendarUnchangedAsync`                 | Fact | Provision adopts an existing calendar unchanged.                        |
| `ResetPutsTheWorkingHoursBackAndKeepsTheTimeZoneAndHolidaysAsync` | Fact | Reset puts the working hours back and keeps the time zone and holidays. |
| `ResetRecreatesAMissingCalendarAndPreviewCountsItAsMissingAsync`  | Fact | Reset recreates amissing calendar and preview counts it as missing.     |
| `ProvisionForOneTenantNeverTouchesAnotherTenantsCalendarAsync`    | Fact | Provision for one tenant never touches another tenants calendar.        |
| `EveryLiveTenantOfTheDatabaseHasAMarkedCalendarWhenItHasOneAsync` | Fact | Every live tenant of the database has amarked calendar when it has one. |

### DefaultRoleDocsTests

`Jube.Test.DefaultTemplates.Docs.DefaultRoleDocsTests` — 4 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                                 |
|-----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `TheRolesPageListsEveryDefaultRoleByItsEnglishName`                         | Fact | The roles page lists every default role by its english name.                             |
| `TheRolesPageDescribesTheCurrentBuildAndNamesNoMigrationSeedOrDecision`     | Fact | The roles page describes the current build and names no migration seed or decision.      |
| `ThePermissionsPageListsNinetyThreeToNinetySixAsHeldOnlyByTheAdministrator` | Fact | The permissions page lists ninety three to ninety six as held only by the administrator. |
| `TheResetTextsOfTheRoleAndCalendarAreasPromiseWhatTheResetDoes`             | Fact | The reset texts of the role and calendar areas promise what the reset does.              |

### PenTestDefaultProvisionRole

`Jube.Test.Security.DefaultProvision.PenTestDefaultProvisionRole` — 3 tests. Category: PenTest.

| Test                                                                                | Kind   | Verifies                                                                     |
|-------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `Matrix_AnonymousCallersAreRefusedOnTheRoleAndCalendarAreasAsync`                   | Theory | Anonymous callers are refused on the role and calendar areas.                |
| `Matrix_AUserWithoutThePermissionIsForbiddenOnTheRoleAndCalendarAreasAsync`         | Theory | Auser without the permission is forbidden on the role and calendar areas.    |
| `Authorised_AUserHoldingOnlyTheVisualisationPermissionIsForbiddenOnTheseAreasAsync` | Theory | Auser holding only the visualisation permission is forbidden on these areas. |
