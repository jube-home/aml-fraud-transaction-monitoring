---
layout: default
title: Default Templates Vue and Documentation
nav_order: 41
parent: Testing
grand_parent: Developers
---

# Default Templates Vue and Documentation

Tests of the provisioning button of the Vue application and of the user documentation that describes it. The button, its
area table, the toolbar slots and the locale keys are covered by Vitest specs under
`Jube.App/Vue/src/defaults/__tests__`, `src/components/__tests__` and `src/dashboard/__tests__`, and the page as a user
meets it by the Playwright spec `Jube.App/Vue/e2e/defaultProvision.spec.ts`, which stubs every request and needs no
running platform. The tests below keep the documentation and the interface using the same words.

## Documentation

### DefaultProvisionDocsTests

`Jube.Test.DefaultTemplates.Docs.DefaultProvisionDocsTests` — 6 tests. Category: Unit.

| Test                                                                                                  | Kind | Verifies                                                                                                                |
|-------------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------|
| `TheDefaultReportsPageStatesWhatProvisioningAndResetDoAndWhoMayDoThem`                                | Fact | The default reports page states what provisioning and reset do and who may do them.                                     |
| `TheDefaultReportsPageDescribesTheCurrentBuildAndNamesNoMigrationSeedOrDecision`                      | Fact | The default reports page describes the current build and names no migration, seed or decision.                          |
| `TheButtonLabelsAndDialogWordsQuotedInTheDocsAreTheEnglishLocaleValues`                               | Fact | The button labels and dialog words quoted in the docs are the English locale values.                                    |
| `ThePermissionTableListsNinetyThreeToNinetySixWithTheNamesTheMigrationSeeds`                          | Fact | The permission table lists 93 to 96 with the names the migration seeds.                                                 |
| `TheReportLibraryAndExecutiveDashboardsPagesNoLongerClaimToBeInstalledAndLinkToTheDefaultReportsPage` | Fact | The report library and executive dashboards pages no longer claim to be installed and link to the default reports page. |
| `TheManualTestingGuideHasAStepForProvisioningAndResettingTheDefaultReports`                           | Fact | The manual testing guide has a step for provisioning and resetting the default reports.                                 |
