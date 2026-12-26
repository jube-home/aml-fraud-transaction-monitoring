---
layout: default
title: Service Monitoring and Observability
nav_order: 18
parent: Testing
grand_parent: Developers
---

# Service Monitoring and Observability

Tests of the monitoring services that surface engine counters, Redis, Postgres, Patroni, etcd, Docker, HAProxy and
OpenTelemetry health to the interface.

## Application log entry

### ApplicationLogEntryServiceTests

`Jube.Test.Service.ApplicationLogEntry.ApplicationLogEntryServiceTests` — 20 tests. Category: Service. Collection:
Database.

| Test                                                                                           | Kind   | Verifies                                                                                                                                      |
|------------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsAllFieldsAsync`                                          | Fact   | List returns most recent first and projects all fields.                                                                                       |
| `ListClampsTakeToOneHundredThousandAsync`                                                      | Fact   | List clamps take to one hundred thousand.                                                                                                     |
| `ListCutsLongMessageAndExceptionTextWithAnEllipsisAndLeavesShortTextAndTheStoredRowAloneAsync` | Fact   | Message and exception text over 4000 characters is cut with an ellipsis in the list, short text is untouched and the stored row is unchanged. |
| `ListStopsAtTheTextBudgetSoAWideRequestCannotProduceAnUnboundedResponseAsync`                  | Fact   | A wide request over rows with long exceptions stops at the text budget, most recent first, while Total still counts every row.                |
| `ListWithoutPermissionThrowsForbiddenAsync`                                                    | Fact   | List without permission throws forbidden.                                                                                                     |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`                                         | Fact   | Non landlord holding every specification is forbidden.                                                                                        |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                                            | Fact   | Create with null user name throws not authenticated.                                                                                          |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`                                           | Fact   | Create with unknown tenant throws not authenticated.                                                                                          |
| `ListFiltersByDateRangeAsync`                                                                  | Fact   | List filters by date range.                                                                                                                   |
| `ListFiltersBySearchAsync`                                                                     | Fact   | List filters by search.                                                                                                                       |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`                                    | Fact   | List with zero sample percentage excludes every matching row.                                                                                 |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`                                 | Fact   | List with hundred sample percentage includes every matching row.                                                                              |
| `ListIsNotTenantScopedAsync`                                                                   | Fact   | List is not tenant scoped.                                                                                                                    |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`                                              | Fact   | List defaults to last hour when from and to omitted.                                                                                          |
| `ListSortsByLevelAscendingAndDescendingAsync`                                                  | Fact   | List sorts by level ascending and descending.                                                                                                 |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`                                          | Theory | List sort direction is case insensitive for ascending.                                                                                        |
| `ListWithGarbageSortDirectionIsRefusedAsync`                                                   | Fact   | List with garbage sort direction is refused.                                                                                                  |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                                                  | Fact   | List with unrecognised sort field is refused.                                                                                                 |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`                                 | Fact   | List total reflects full filtered count even when take is smaller.                                                                            |
| `ListStatisticsIsEmptyForThisDtoAsync`                                                         | Fact   | List statistics is empty for this dto.                                                                                                        |

## Archiver stage performance counter

### ArchiverStagePerformanceCounterServiceTests

`Jube.Test.Service.ArchiverStagePerformanceCounter.ArchiverStagePerformanceCounterServiceTests` — 21 tests. Category:
Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsModelNameAsync`          | Fact   | List returns most recent first and projects model name.            |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsForbiddenForNonLandlordUsersOfAnyTenantAsync`           | Fact   | List is forbidden for non landlord users of any tenant.            |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersByStageIdAsync`                                    | Fact   | List filters by stage id.                                          |
| `ListIncludesEveryTenantForLandlordUserAsync`                  | Fact   | List includes every tenant for landlord user.                      |
| `ListSortsByTotalMicrosecondsAscendingAndDescendingAsync`      | Fact   | List sorts by total microseconds ascending and descending.         |
| `ListSortsByStageNameAscendingAndDescendingAsync`              | Fact   | List sorts by stage name ascending and descending.                 |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForTotalMicrosecondsAsync`   | Fact   | List statistics computes exact values for total microseconds.      |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Archiver warning

### ArchiverWarningServiceTests

`Jube.Test.Service.ArchiverWarning.ArchiverWarningServiceTests` — 19 tests. Category: Service. Collection: Database.

| Test                                                            | Kind   | Verifies                                                           |
|-----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsModelNameAsync`           | Fact   | List returns most recent first and projects model name.            |
| `ListClampsTakeToOneHundredThousandAsync`                       | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                     | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`          | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`             | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`            | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListIsForbiddenForNonLandlordUsersOfAnyTenantAsync`            | Fact   | List is forbidden for non landlord users of any tenant.            |
| `ListIncludesEveryTenantForLandlordUserAsync`                   | Fact   | List includes every tenant for landlord user.                      |
| `ListFiltersByDateRangeAsync`                                   | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`               | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersByStageIdAsync`                                     | Fact   | List filters by stage id.                                          |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`     | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`  | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListSortsByDurationMicrosecondsAscendingAndDescendingAsync`    | Fact   | List sorts by duration microseconds ascending and descending.      |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`           | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                    | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                   | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`  | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForDurationMicrosecondsAsync` | Fact   | List statistics computes exact values for duration microseconds.   |

## Capture queue health

### CaptureQueueHealthServiceTests

`Jube.Test.Service.CaptureQueueHealth.CaptureQueueHealthServiceTests` — 17 tests. Category: Service. Collection:
Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersByQueueIdAsync`                                    | Fact   | List filters by queue id.                                          |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListSortsByQueueDepthAscendingAndDescendingAsync`             | Fact   | List sorts by queue depth ascending and descending.                |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Case creation stage performance counter

### CaseCreationStagePerformanceCounterServiceTests

`Jube.Test.Service.CaseCreationStagePerformanceCounter.CaseCreationStagePerformanceCounterServiceTests` — 17 tests.
Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsStageNameAsync`          | Fact   | List returns most recent first and projects stage name.            |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersByStageIdAsync`                                    | Fact   | List filters by stage id.                                          |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListSortsByTotalMicrosecondsAscendingAndDescendingAsync`      | Fact   | List sorts by total microseconds ascending and descending.         |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Case creation warning

### CaseCreationWarningServiceTests

`Jube.Test.Service.CaseCreationWarning.CaseCreationWarningServiceTests` — 20 tests. Category: Service. Collection:
Database.

| Test                                                            | Kind   | Verifies                                                           |
|-----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`              | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                       | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                     | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`          | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`             | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`            | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListIsForbiddenForNonLandlordUsersOfAnyTenantAsync`            | Fact   | List is forbidden for non landlord users of any tenant.            |
| `ListIncludesEveryTenantForLandlordUserAsync`                   | Fact   | List includes every tenant for landlord user.                      |
| `ListFiltersByDateRangeAsync`                                   | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`               | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersByStageIdAsync`                                     | Fact   | List filters by stage id.                                          |
| `ListFiltersBySearchAgainstCaseKeyValueCaseInsensitivelyAsync`  | Fact   | List filters by search against case key value case insensitively.  |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`     | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`  | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListSortsByDurationMicrosecondsAscendingAndDescendingAsync`    | Fact   | List sorts by duration microseconds ascending and descending.      |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`           | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                    | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                   | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`  | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForDurationMicrosecondsAsync` | Fact   | List statistics computes exact values for duration microseconds.   |

## Container log entry

### ContainerLogEntryServiceTests

`Jube.Test.Service.ContainerLogEntry.ContainerLogEntryServiceTests` — 19 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsAllFieldsAsync`          | Fact   | List returns most recent first and projects all fields.            |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListFiltersBySearchAsync`                                     | Fact   | List filters by search.                                            |
| `ListFiltersBySearchAgainstContainerNameAsync`                 | Fact   | List filters by search against container name.                     |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByContainerNameAscendingAndDescendingAsync`          | Fact   | List sorts by container name ascending and descending.             |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsIsEmptyForThisDtoAsync`                         | Fact   | List statistics is empty for this dto.                             |

## Docker container metric

### DockerContainerMetricServiceTests

`Jube.Test.Service.DockerContainerMetric.DockerContainerMetricServiceTests` — 20 tests. Category: Service. Collection:
Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersBySearchAsync`                                     | Fact   | List filters by search.                                            |
| `ListFiltersBySearchAgainstImageStateAndStatusAsync`           | Fact   | List filters by search against image state and status.             |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListSortsByMemoryUsageBytesAscendingAndDescendingAsync`       | Fact   | List sorts by memory usage bytes ascending and descending.         |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForMemoryUsageBytesAsync`    | Fact   | List statistics computes exact values for memory usage bytes.      |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Docker event

### DockerEventServiceTests

`Jube.Test.Service.DockerEvent.DockerEventServiceTests` — 19 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsAllFieldsAsync`          | Fact   | List returns most recent first and projects all fields.            |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersBySearchAgainstActionAsync`                        | Fact   | List filters by search against action.                             |
| `ListFiltersBySearchAgainstActorNameAsync`                     | Fact   | List filters by search against actor name.                         |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListSortsByActionAscendingAndDescendingAsync`                 | Fact   | List sorts by action ascending and descending.                     |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsIsEmptyForThisDtoAsync`                         | Fact   | List statistics is empty for this dto.                             |

## Docker host metric

### DockerHostMetricServiceTests

`Jube.Test.Service.DockerHostMetric.DockerHostMetricServiceTests` — 20 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListFiltersBySearchAgainstInstanceAsync`                      | Fact   | List filters by search against instance.                           |
| `ListFiltersBySearchAgainstOperatingSystemAsync`               | Fact   | List filters by search against operating system.                   |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByMemTotalBytesAscendingAndDescendingAsync`          | Fact   | List sorts by mem total bytes ascending and descending.            |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForMemTotalBytesAsync`       | Fact   | List statistics computes exact values for mem total bytes.         |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Dot net runtime metric

### DotNetRuntimeMetricServiceTests

`Jube.Test.Service.DotNetRuntimeMetric.DotNetRuntimeMetricServiceTests` — 19 tests. Category: Service. Collection:
Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListFiltersBySearchAsync`                                     | Fact   | List filters by search.                                            |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByHeapSizeBytesAscendingAndDescendingAsync`          | Fact   | List sorts by heap size bytes ascending and descending.            |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForHeapSizeBytesAsync`       | Fact   | List statistics computes exact values for heap size bytes.         |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Entity analysis asynchronous queue balance

### EntityAnalysisAsynchronousQueueBalanceServiceTests

`Jube.Test.Service.EntityAnalysisAsynchronousQueueBalance.EntityAnalysisAsynchronousQueueBalanceServiceTests` — 21
tests. Category: Service. Collection: Database.

| Test                                                                         | Kind   | Verifies                                                                                                         |
|------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAsync`                                            | Fact   | List returns most recent first.                                                                                  |
| `ListClampsTakeToOneHundredThousandAsync`                                    | Fact   | List clamps take to one hundred thousand.                                                                        |
| `ListWithoutPermissionThrowsForbiddenAsync`                                  | Fact   | List without permission throws forbidden.                                                                        |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`                       | Fact   | Non landlord holding every specification is forbidden.                                                           |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                          | Fact   | Create with null user name throws not authenticated.                                                             |
| `CreateWithBlankUserNameThrowsNotAuthenticatedAsync`                         | Fact   | Create with blank user name throws not authenticated.                                                            |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`                         | Fact   | Create with unknown tenant throws not authenticated.                                                             |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`                  | Fact   | List with zero sample percentage excludes every matching row.                                                    |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`               | Fact   | List with hundred sample percentage includes every matching row.                                                 |
| `ListFiltersByDateRangeAsync`                                                | Fact   | List filters by date range.                                                                                      |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`                            | Fact   | List defaults to last hour when from and to omitted.                                                             |
| `ListSortsByCaseCreationAscendingAndDescendingAsync`                         | Fact   | List sorts by case creation ascending and descending.                                                            |
| `ListSortsByInstanceAscendingAndDescendingAsync`                             | Fact   | List sorts by instance ascending and descending.                                                                 |
| `ListCarriesTheProcessColumnAndSortsByItAsync`                               | Fact   | List carries the process column, sorts by it ascending and descending, and includes it in the column statistics. |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`                        | Theory | List sort direction is case insensitive for ascending.                                                           |
| `ListWithGarbageSortDirectionIsRefusedAsync`                                 | Fact   | List with garbage sort direction is refused.                                                                     |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                                | Fact   | List with unrecognised sort field is refused.                                                                    |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`               | Fact   | List total reflects full filtered count even when take is smaller.                                               |
| `ListShowsTheThreeColumnsThatWereStoredButHiddenAsync`                       | Fact   | List shows the three columns that were stored but hidden.                                                        |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`                   | Fact   | List statistics includes every continuous measured column.                                                       |
| `ListNameIsAlwaysNullAsync`                                                  | Fact   | List name is always null.                                                                                        |
| `ListAsynchronousEntityInvokeIsAlwaysZeroEvenWhenUnderlyingColumnIsSetAsync` | Fact   | List asynchronous entity invoke is always zero even when underlying column is set.                               |

## Entity analysis model asynchronous queue balance

### EntityAnalysisModelAsynchronousQueueBalanceServiceTests

`Jube.Test.Service.EntityAnalysisModelAsynchronousQueueBalance.EntityAnalysisModelAsynchronousQueueBalanceServiceTests` — 20 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsModelNameAsync`          | Fact   | List returns most recent first and projects model name.            |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsForbiddenForNonLandlordUsersOfAnyTenantAsync`           | Fact   | List is forbidden for non landlord users of any tenant.            |
| `ListIncludesEveryTenantForLandlordUserAsync`                  | Fact   | List includes every tenant for landlord user.                      |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersBySearchAgainstModelNameCaseInsensitivelyAsync`    | Fact   | List filters by search against model name case insensitively.      |
| `ListSortsByArchiveAscendingAndDescendingAsync`                | Fact   | List sorts by archive ascending and descending.                    |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForArchiveAsync`             | Fact   | List statistics computes exact values for archive.                 |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Entity analysis model processing counter

### EntityAnalysisModelProcessingCounterServiceTests

`Jube.Test.Service.EntityAnalysisModelProcessingCounter.EntityAnalysisModelProcessingCounterServiceTests` — 24 tests.
Category: Service. Collection: Database.

| Test                                                            | Kind   | Verifies                                                           |
|-----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsModelNameAsync`           | Fact   | List returns most recent first and projects model name.            |
| `ListClampsTakeToOneHundredThousandAsync`                       | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                     | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`          | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`             | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`            | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`     | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`  | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsForbiddenForNonLandlordUsersOfAnyTenantAsync`            | Fact   | List is forbidden for non landlord users of any tenant.            |
| `ListIncludesEveryTenantForLandlordUserAsync`                   | Fact   | List includes every tenant for landlord user.                      |
| `ListFiltersByDateRangeAsync`                                   | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`               | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersBySearchAgainstModelNameCaseInsensitivelyAsync`     | Fact   | List filters by search against model name case insensitively.      |
| `ListSortsByModelInvokeAscendingAndDescendingAsync`             | Fact   | List sorts by model invoke ascending and descending.               |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`           | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                    | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                   | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`  | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListProjectsMinAndMaxResponseTimeMicrosecondsAsync`            | Fact   | List projects min and max response time microseconds.              |
| `ListIdIsAlwaysZeroAsync`                                       | Fact   | List id is always zero.                                            |
| `ListStatisticsComputesExactValuesForResponseElevationSumAsync` | Fact   | List statistics computes exact values for response elevation sum.  |
| `ListStatisticsWithSingleValueHasZeroStandardDeviationAsync`    | Fact   | List statistics with single value has zero standard deviation.     |
| `ListStatisticsOverZeroMatchingRowsDoesNotThrowAsync`           | Fact   | List statistics over zero matching rows does not throw.            |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`      | Fact   | List statistics includes every continuous measured column.         |

## Entity analysis model response time pipeline counter

### EntityAnalysisModelResponseTimePipelineCounterServiceTests

`Jube.Test.Service.EntityAnalysisModelResponseTimePipelineCounter.EntityAnalysisModelResponseTimePipelineCounterServiceTests` — 20 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsModelNameAsync`          | Fact   | List returns most recent first and projects model name.            |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersByStageIdAsync`                                    | Fact   | List filters by stage id.                                          |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsForbiddenForNonLandlordUsersOfAnyTenantAsync`           | Fact   | List is forbidden for non landlord users of any tenant.            |
| `ListIncludesEveryTenantForLandlordUserAsync`                  | Fact   | List includes every tenant for landlord user.                      |
| `ListSortsByTotalMicrosecondsAscendingAndDescendingAsync`      | Fact   | List sorts by total microseconds ascending and descending.         |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForTotalMicrosecondsAsync`   | Fact   | List statistics computes exact values for total microseconds.      |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Entity analysis model stage performance counter

### EntityAnalysisModelStagePerformanceCounterServiceTests

`Jube.Test.Service.EntityAnalysisModelStagePerformanceCounter.EntityAnalysisModelStagePerformanceCounterServiceTests` — 20 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsModelNameAsync`          | Fact   | List returns most recent first and projects model name.            |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsForbiddenForNonLandlordUsersOfAnyTenantAsync`           | Fact   | List is forbidden for non landlord users of any tenant.            |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersByStageIdAsync`                                    | Fact   | List filters by stage id.                                          |
| `ListIncludesEveryTenantForLandlordUserAsync`                  | Fact   | List includes every tenant for landlord user.                      |
| `ListSortsByTotalMicrosecondsAscendingAndDescendingAsync`      | Fact   | List sorts by total microseconds ascending and descending.         |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForTotalMicrosecondsAsync`   | Fact   | List statistics computes exact values for total microseconds.      |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Entity analysis model task performance counter

### EntityAnalysisModelTaskPerformanceCounterServiceTests

`Jube.Test.Service.EntityAnalysisModelTaskPerformanceCounter.EntityAnalysisModelTaskPerformanceCounterServiceTests` — 20
tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsModelNameAsync`          | Fact   | List returns most recent first and projects model name.            |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersByDirectionAndTaskTypeIdAsync`                     | Fact   | List filters by direction and task type id.                        |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsForbiddenForNonLandlordUsersOfAnyTenantAsync`           | Fact   | List is forbidden for non landlord users of any tenant.            |
| `ListIncludesEveryTenantForLandlordUserAsync`                  | Fact   | List includes every tenant for landlord user.                      |
| `ListSortsByTotalMicrosecondsAscendingAndDescendingAsync`      | Fact   | List sorts by total microseconds ascending and descending.         |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForTotalMicrosecondsAsync`   | Fact   | List statistics computes exact values for total microseconds.      |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Entity analysis model ttl counter

### EntityAnalysisModelTtlCounterServiceTests

`Jube.Test.Service.EntityAnalysisModelTtlCounter.EntityAnalysisModelTtlCounterServiceTests` — 55 tests. Category:
Service. Collection: Database.

| Test                                                                                  | Kind   | Verifies                                                                                    |
|---------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------|
| `ATypedNameIsStoredAndReturnedAsItsTokenAndAnotherSpellingOfItIsADuplicateAsync`      | Fact   | A typed name is stored and returned as its token and another spelling of it is a duplicate. |
| `InsertPersistsAndReturnsVersionOneAsync`                                             | Fact   | Insert persists and returns version one.                                                    |
| `GetAllReturnsCreatedRowAndGetByIdReturnsItAsync`                                     | Fact   | Get all returns created row and get by id returns it.                                       |
| `GetByEntityAnalysisModelIdReturnsOnlyRowsForThatModelAsync`                          | Fact   | Get by entity analysis model id returns only rows for that model.                           |
| `GetByEntityAnalysisModelGuidReturnsOnlyRowsForThatModelAsync`                        | Fact   | Get by entity analysis model guid returns only rows for that model.                         |
| `TheDataNameAndDataValueAreStoredAndReturnedAsTheTokensOfThePayloadFieldsAsync`       | Fact   | The data name and data value are stored and returned as the tokens of the payload fields.   |
| `UpdateIncrementsVersionAndWritesAuditRowAsync`                                       | Fact   | Update increments version and writes audit row.                                             |
| `DeleteKeepsRowReachableByIdAndHidesItFromListsAsync`                                 | Fact   | Delete keeps row reachable by id and hides it from lists.                                   |
| `EveryMethodThrowsForbiddenWhenPermissionMissingAndWritesNoRowAsync`                  | Fact   | Every method throws forbidden when permission missing and writes no row.                    |
| `NullOrBlankUserNameThrowsNotAuthenticatedBeforeAnyQueryAsync`                        | Theory | Null or blank user name throws not authenticated before any query.                          |
| `UserWithNoUserInTenantRowThrowsNotAuthenticatedAsync`                                | Fact   | User with no user in tenant row throws not authenticated.                                   |
| `UnknownUserThrowsNotAuthenticatedAsync`                                              | Fact   | Unknown user throws not authenticated.                                                      |
| `UserInTenantBCannotGetUpdateOrDeleteTenantARowAsync`                                 | Fact   | User in tenant b cannot get update or delete tenant a row.                                  |
| `GetAllAsTenantBNeverContainsTenantARowsAsync`                                        | Fact   | Get all as tenant b never contains tenant a rows.                                           |
| `NameRequiredRejectsNullEmptyOrWhitespaceAsync`                                       | Theory | Name required rejects null empty or whitespace.                                             |
| `NameOverMaximumLengthIsRejectedWithErrorCodeAsync`                                   | Fact   | Name over maximum length is rejected with error code.                                       |
| `DuplicateNameWithinSameModelFailsButDifferentModelSucceedsAsync`                     | Fact   | Duplicate name within same model fails but different model succeeds.                        |
| `DuplicateNameDifferingOnlyByCaseWithinSameModelFailsAsync`                           | Fact   | Duplicate name differing only by case within same model fails.                              |
| `InvalidEntityAnalysisModelIdIsRejectedAsync`                                         | Fact   | Invalid entity analysis model id is rejected.                                               |
| `InsertUnderASoftDeletedModelIsRejectedAsync`                                         | Fact   | Insert under a soft-deleted parent Model is rejected.                                       |
| `TtlCounterDataNameRequiredRejectsEmptyAsync`                                         | Fact   | Ttl counter data name required rejects empty.                                               |
| `InvalidTtlCounterIntervalIsRejectedAsync`                                            | Fact   | Invalid ttl counter interval is rejected.                                                   |
| `TtlCounterValueNegativeIsRejectedAsync`                                              | Fact   | Ttl counter value negative is rejected.                                                     |
| `InvalidResolutionIntervalIsRejectedAsync`                                            | Fact   | Invalid resolution interval is rejected.                                                    |
| `TtlCounterDataValueRequiredWhenSumEnabledAsync`                                      | Fact   | Ttl counter data value required when sum enabled.                                           |
| `TtlCounterDataValueNotRequiredWhenSumDisabledAsync`                                  | Fact   | Ttl counter data value not required when sum disabled.                                      |
| `SumEnabledWithDataValueSucceedsAsync`                                                | Fact   | Sum enabled with data value succeeds.                                                       |
| `TamperedIdentityAndAuditFieldsOnInsertHaveNoEffectAsync`                             | Fact   | Tampered identity and audit fields on insert have no effect.                                |
| `TamperedIdentityAndAuditFieldsOnUpdateHaveNoEffectAsync`                             | Fact   | Tampered identity and audit fields on update have no effect.                                |
| `UpdatedUserAndUpdatedDateAreAlwaysNullNoBackingColumnAsync`                          | Fact   | Updated user and updated date are always null no backing column.                            |
| `UpdateOfLockedRowThrowsNotFoundAsync`                                                | Fact   | Update of locked row throws not found.                                                      |
| `UpdateOfSoftDeletedRowRevivesItAsync`                                                | Fact   | Update of soft deleted row revives it.                                                      |
| `UpdateOfNeverExistedIdThrowsNotFoundAsync`                                           | Fact   | Update of never existed id throws not found.                                                |
| `DeleteOfMissingOrAlreadyDeletedRowThrowsNotFoundAsync`                               | Fact   | Delete of missing or already deleted row throws not found.                                  |
| `ResubmitOfNonRejectedVersionThrowsApprovalRefusedAndWritesNoRowAsync`                | Fact   | Resubmit of non rejected version throws approval refused and writes no row.                 |
| `ResubmitOfRejectedVersionBumpsVersionArchivesOldAndKeepsContentAsync`                | Fact   | Resubmit of rejected version bumps version archives old and keeps content.                  |
| `ResubmitOfRejectedDeleteKeepsDeletedTrueAndReopensApprovalAsync`                     | Fact   | Resubmit of rejected delete keeps deleted true and reopens approval.                        |
| `RetractOfNonRejectedVersionThrowsApprovalRefusedAsync`                               | Fact   | Retract of non rejected version throws approval refused.                                    |
| `RetractWithNoApprovedBaselineThrowsApprovalRefusedAsync`                             | Fact   | Retract with no approved baseline throws approval refused.                                  |
| `RetractOfRejectedEditRestoresLastApprovedContentAndStampsTheRejectionRetractedAsync` | Fact   | Retract of rejected edit restores last approved content and stamps the rejection retracted. |
| `RetractOfRejectedDeleteUndeletesAsync`                                               | Fact   | Retract of rejected delete undeletes.                                                       |
| `ActiveAndLockedRoundTripBoolToByteAndBackAsync`                                      | Fact   | Active and locked round trip bool to byte and back.                                         |
| `GetByIdForMissingIdReturnsNullNotExceptionAsync`                                     | Fact   | Get by id for missing id returns null not exception.                                        |
| `PreCancelledTokenOnReadThrowsOperationCanceledAsync`                                 | Fact   | Pre cancelled token on read throws operation canceled.                                      |
| `PermissionDeniedLogsWarnNotErrorAndGatesHoldAsync`                                   | Fact   | Permission denied logs warn not error and gates hold.                                       |
| `SuccessfulInsertLogsExactlyOneInfoAndReadsLogNoInfoAsync`                            | Fact   | Successful insert logs exactly one info and reads log no info.                              |
| `WithGatesDisabledHappyPathRecordsNoDebugInfoOrWarnAsync`                             | Fact   | With gates disabled happy path records no debug info or warn.                               |
| `FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync`                        | Fact   | Failure logs error with exception attached and still propagates.                            |
| `EachCallEmitsOneSpanWithOutcomeTagAsync`                                             | Fact   | Each call emits one span with outcome tag.                                                  |
| `EachCallRecordsOneDurationMeasurementAsync`                                          | Fact   | Each call records one duration measurement.                                                 |
| `AuditLogGetsExactlyOneLineIncludingReadsAsync`                                       | Fact   | Audit log gets exactly one line including reads.                                            |
| `InsertPublishesExactlyOneCreatedEventAsync`                                          | Fact   | Insert publishes exactly one created event.                                                 |
| `ReadsAndFailuresPublishNothingAsync`                                                 | Fact   | Reads and failures publish nothing.                                                         |
| `CatalogueRegistersUniquePascalCaseNoUnderscoreNames`                                 | Fact   | Catalogue registers unique pascal case no underscore names.                                 |
| `ListAsyncClampsTakeAndPaginatesDeterministicallyAsync`                               | Fact   | List async clamps take and paginates deterministically.                                     |

## Etcd cluster event

### EtcdClusterEventServiceTests

`Jube.Test.Service.EtcdClusterEvent.EtcdClusterEventServiceTests` — 18 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListFiltersBySearchAsync`                                     | Fact   | List filters by search.                                            |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByEndpointAscendingAndDescendingAsync`               | Fact   | List sorts by endpoint ascending and descending.                   |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsIsEmptyForThisDtoAsync`                         | Fact   | List statistics is empty for this dto.                             |

## Etcd member status

### EtcdMemberStatusServiceTests

`Jube.Test.Service.EtcdMemberStatus.EtcdMemberStatusServiceTests` — 19 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListFiltersBySearchOnAlarmsAsync`                             | Fact   | List filters by search on alarms.                                  |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByDbSizeBytesAscendingAndDescendingAsync`            | Fact   | List sorts by db size bytes ascending and descending.              |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForDbSizeBytesAsync`         | Fact   | List statistics computes exact values for db size bytes.           |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Ha proxy reachability probe

### HaProxyReachabilityProbeServiceTests

`Jube.Test.Service.HaProxyReachabilityProbe.HaProxyReachabilityProbeServiceTests` — 17 tests. Category: Service.
Collection: Database.

| Test                                                           | Kind | Verifies                                                           |
|----------------------------------------------------------------|------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact | List filters by date range.                                        |
| `ListFiltersBySearchAgainstTargetAsync`                        | Fact | List filters by search against target.                             |
| `ListIsNotTenantScopedAsync`                                   | Fact | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact | List defaults to last hour when from and to omitted.               |
| `ListSortsByConnectMicrosecondsAscendingAndDescendingAsync`    | Fact | List sorts by connect microseconds ascending and descending.       |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForConnectMicrosecondsAsync` | Fact | List statistics computes exact values for connect microseconds.    |
| `ListStatisticsIncludesOnlyConnectMicrosecondsAsync`           | Fact | List statistics includes only connect microseconds.                |
| `ListCapturesAFailedProbeWithNoHttpStatusCodeAsync`            | Fact | List captures a failed probe with no http status code.             |

## Ha proxy server status

### HaProxyServerStatusServiceTests

`Jube.Test.Service.HaProxyServerStatus.HaProxyServerStatusServiceTests` — 17 tests. Category: Service. Collection:
Database.

| Test                                                           | Kind | Verifies                                                           |
|----------------------------------------------------------------|------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact | List filters by date range.                                        |
| `ListFiltersBySearchAgainstPxNameAsync`                        | Fact | List filters by search against px name.                            |
| `ListFiltersBySearchAgainstStatusAsync`                        | Fact | List filters by search against status.                             |
| `ListIsNotTenantScopedAsync`                                   | Fact | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact | List defaults to last hour when from and to omitted.               |
| `ListSortsByChkFailAscendingAndDescendingAsync`                | Fact | List sorts by chk fail ascending and descending.                   |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForChkFailAsync`             | Fact | List statistics computes exact values for chk fail.                |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact | List statistics includes every continuous measured column.         |

## Http processing counter

### HttpProcessingCounterServiceTests

`Jube.Test.Service.HttpProcessingCounter.HttpProcessingCounterServiceTests` — 18 tests. Category: Service. Collection:
Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAsync`                              | Fact   | List returns most recent first.                                    |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithBlankUserNameThrowsNotAuthenticatedAsync`           | Fact   | Create with blank user name throws not authenticated.              |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByAllAscendingAndDescendingAsync`                    | Fact   | List sorts by all ascending and descending.                        |
| `ListSortsByInstanceAscendingAndDescendingAsync`               | Fact   | List sorts by instance ascending and descending.                   |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Model invoke warning

### ModelInvokeWarningServiceTests

`Jube.Test.Service.ModelInvokeWarning.ModelInvokeWarningServiceTests` — 19 tests. Category: Service. Collection:
Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListFiltersByEntityAnalysisModelGuidAsync`                    | Fact   | List filters by entity analysis model guid.                        |
| `ListFiltersBySearchAgainstMessageCaseInsensitivelyAsync`      | Fact   | List filters by search against message case insensitively.         |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListSortsByElapsedMicrosecondsAscendingAndDescendingAsync`    | Fact   | List sorts by elapsed microseconds ascending and descending.       |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForElapsedMicrosecondsAsync` | Fact   | List statistics computes exact values for elapsed microseconds.    |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Observability

### OtlpDispatchCountersTests

`Jube.Test.Service.Observability.OtlpDispatchCountersTests` — 3 tests. Category: Unit. Collection: OtlpDispatchCounters.

| Test                                                                | Kind | Verifies                                                                     |
|---------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `RecordDispatchAccumulatesCountSuccessFailureAndTimingForOneSignal` | Fact | Record dispatch accumulates count success failure and timing for one signal. |
| `RecordDroppedIsIndependentOfDispatchCount`                         | Fact | Record dropped is independent of dispatch count.                             |
| `TakeSnapshotResetsCountersButKeepsTheAccumulatorForTheNextCycle`   | Fact | Take snapshot resets counters but keeps the accumulator for the next cycle.  |

## Observability dispatch tracking exporter

### DispatchTrackingExporterTests

`Jube.Test.Service.Observability.DispatchTrackingExporter.DispatchTrackingExporterTests` — 4 tests. Category: Unit.
Collection: OtlpDispatchCounters.

| Test                                                                     | Kind | Verifies                                                                              |
|--------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `ExportReturnsSuccessAndRecordsItWhenInnerExporterSucceeds`              | Fact | Export returns success and records it when inner exporter succeeds.                   |
| `ExportReturnsFailureAndRecordsItWhenInnerExporterReturnsFailure`        | Fact | Export returns failure and records it when inner exporter returns failure.            |
| `ExportNeverThrowsAndIsCountedAsFailureWhenInnerExporterThrows`          | Fact | Export never throws and is counted as failure when inner exporter throws.             |
| `ToStringReturnsTheSignalNameSoSelfDiagnosticsCanAttributeDropsBackToIt` | Fact | To string returns the signal name so self diagnostics can attribute drops back to it. |

## Open telemetry exclude

### OpenTelemetryExcludeServiceTests

`Jube.Test.Service.OpenTelemetryExclude.OpenTelemetryExcludeServiceTests` — 17 tests. Category: Service. Collection:
Database.

| Test                                                                                   | Kind   | Verifies                                                                                       |
|----------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------|
| `InsertPersistsAndReturnsVersionOneAsync`                                              | Fact   | Insert persists and returns version one.                                                       |
| `GetAllReturnsCreatedRowAndGetByIdReturnsItAsync`                                      | Fact   | Get all returns created row and get by id returns it.                                          |
| `UpdateChangesFieldsAndIncrementsVersionAsync`                                         | Fact   | Update changes fields and increments version.                                                  |
| `DeleteSoftDeletesRowAsync`                                                            | Fact   | Delete soft deletes row.                                                                       |
| `UpdateOnLockedRowThrowsLockedExceptionAsync`                                          | Fact   | Update on locked row throws locked exception.                                                  |
| `DeleteOnLockedRowThrowsLockedExceptionAsync`                                          | Fact   | Delete on locked row throws locked exception.                                                  |
| `InsertWithEmptyNameIsRejectedAsync`                                                   | Fact   | Insert with empty name is rejected.                                                            |
| `InsertByUserWithoutPermissionThrowsForbiddenAsync`                                    | Fact   | Insert by user without permission throws forbidden.                                            |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`                                 | Fact   | Non landlord holding every specification is forbidden.                                         |
| `EveryVerbIsRefusedToANonLandlordHoldingEveryPermissionAsync`                          | Fact   | Every verb is refused to a non landlord holding every permission.                              |
| `ARefusedNonLandlordWritesAForbiddenAuditLineAndNoRowAsync`                            | Fact   | A refused non landlord writes a forbidden audit line and no row.                               |
| `EveryMutationWritesOneAuditLineNamingTheActorAndTheRowAsync`                          | Fact   | Every mutation writes one audit line naming the actor and the row.                             |
| `OrdinaryInstrumentNamesAreAcceptedAsync`                                              | Theory | Ordinary instrument names are accepted.                                                        |
| `InsertWithAForeignPaddedOrDirectionalCharacterNameFailsValidationAndWritesNoRowAsync` | Theory | Insert with a foreign padded or directional character name fails validation and writes no row. |
| `ANameCanBeReusedOnceTheRowThatHeldItIsDeletedAsync`                                   | Fact   | A name can be reused once the row that held it is deleted.                                     |
| `UpdateKeepingItsOwnNameIsNotADuplicateButRenamingOntoAnotherRowIsAsync`               | Fact   | Update keeping its own name is not a duplicate but renaming onto another row is.               |
| `InsertWithADuplicateNameIgnoringCaseIsRejectedAndWritesNoRowAsync`                    | Fact   | Insert with a duplicate name ignoring case is rejected and writes no row.                      |

## Open telemetry log counter

### OpenTelemetryLogCounterServiceTests

`Jube.Test.Service.OpenTelemetryLogCounter.OpenTelemetryLogCounterServiceTests` — 18 tests. Category: Service.
Collection: Database.

| Test                                                                     | Kind   | Verifies                                                                         |
|--------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------|
| `InsertPersistsAndReturnsVersionOneAsync`                                | Fact   | Insert persists and returns version one.                                         |
| `GetAllReturnsCreatedRowAndGetByIdReturnsItAsync`                        | Fact   | Get all returns created row and get by id returns it.                            |
| `UpdateChangesFieldsAndIncrementsVersionAsync`                           | Fact   | Update changes fields and increments version.                                    |
| `DeleteSoftDeletesRowAsync`                                              | Fact   | Delete soft deletes row.                                                         |
| `DeleteOnMissingIdThrowsNotFoundAsync`                                   | Fact   | Delete on missing id throws not found.                                           |
| `UpdateOnLockedRowThrowsLockedExceptionAsync`                            | Fact   | Update on locked row throws locked exception.                                    |
| `DeleteOnLockedRowThrowsLockedExceptionAsync`                            | Fact   | Delete on locked row throws locked exception.                                    |
| `InsertWithEmptyNameIsRejectedAsync`                                     | Fact   | Insert with empty name is rejected.                                              |
| `InsertWithInvalidRegexIsRejectedAsync`                                  | Fact   | Insert with invalid regex is rejected.                                           |
| `InsertByUnauthenticatedUserThrowsAsync`                                 | Fact   | Insert by unauthenticated user throws.                                           |
| `InsertByUserWithoutPermissionThrowsForbiddenAsync`                      | Fact   | Insert by user without permission throws forbidden.                              |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`                   | Fact   | Non landlord holding every specification is forbidden.                           |
| `EveryVerbIsRefusedToANonLandlordHoldingEveryPermissionAsync`            | Fact   | Every verb is refused to a non landlord holding every permission.                |
| `EveryMutationWritesOneAuditLineNamingTheActorAndTheRowAsync`            | Fact   | Every mutation writes one audit line naming the actor and the row.               |
| `UncompilablePatternsAreRefusedWithTheRegexInvalidCodeAsync`             | Theory | Uncompilable patterns are refused with the regex invalid code.                   |
| `CatastrophicAndBacktrackingPatternsAreSavedAndStayBoundedAsync`         | Theory | Catastrophic and backtracking patterns are saved and stay bounded.               |
| `UpdateKeepingItsOwnNameIsNotADuplicateButRenamingOntoAnotherRowIsAsync` | Fact   | Update keeping its own name is not a duplicate but renaming onto another row is. |
| `InsertWithADuplicateNameIgnoringCaseIsRejectedAndWritesNoRowAsync`      | Fact   | Insert with a duplicate name ignoring case is rejected and writes no row.        |

## Open telemetry metric

### OpenTelemetryMetricServiceTests

`Jube.Test.Service.OpenTelemetryMetric.OpenTelemetryMetricServiceTests` — 21 tests. Category: Service. Collection:
Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListFiltersBySearchAsync`                                     | Fact   | List filters by search.                                            |
| `ListFiltersByTagsAsync`                                       | Fact   | List filters by tags.                                              |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListClampsSamplePercentageToZeroToOneHundredRangeAsync`       | Fact   | List clamps sample percentage to zero to one hundred range.        |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsBySumAscendingAndDescendingAsync`                    | Fact   | List sorts by sum ascending and descending.                        |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForSumAsync`                 | Fact   | List statistics computes exact values for sum.                     |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Otlp dispatch counter

### OtlpDispatchCounterServiceTests

`Jube.Test.Service.OtlpDispatchCounter.OtlpDispatchCounterServiceTests` — 13 tests. Category: Service. Collection:
Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `ListFiltersBySignalIdAsync`                                   | Fact   | List filters by signal id.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByCountAscendingAndDescendingAsync`                  | Fact   | List sorts by count ascending and descending.                      |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Overlay network task drift

### OverlayNetworkTaskDriftServiceTests

`Jube.Test.Service.OverlayNetworkTaskDrift.OverlayNetworkTaskDriftServiceTests` — 15 tests. Category: Service.
Collection: Database.

| Test                                                           | Kind | Verifies                                                           |
|----------------------------------------------------------------|------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact | List filters by date range.                                        |
| `ListIsNotTenantScopedAsync`                                   | Fact | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact | List defaults to last hour when from and to omitted.               |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsIsAlwaysEmptyForThisDtoAsync`                   | Fact | List statistics is always empty for this dto.                      |
| `ListCapturesAnInconsistentRowWithItsDriftedAddressesAsync`    | Fact | List captures an inconsistent row with its drifted addresses.      |
| `ListCapturesAConsistentRowWithEmptyDriftedAddressesAsync`     | Fact | List captures a consistent row with empty drifted addresses.       |

## Patroni cluster event

### PatroniClusterEventServiceTests

`Jube.Test.Service.PatroniClusterEvent.PatroniClusterEventServiceTests` — 18 tests. Category: Service. Collection:
Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListFiltersBySearchOnReasonAsync`                             | Fact   | List filters by search on reason.                                  |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByNameAscendingAndDescendingAsync`                   | Fact   | List sorts by name ascending and descending.                       |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsIsEmptyForThisDtoAsync`                         | Fact   | List statistics is empty for this dto.                             |

## Patroni member status

### PatroniMemberStatusServiceTests

`Jube.Test.Service.PatroniMemberStatus.PatroniMemberStatusServiceTests` — 19 tests. Category: Service. Collection:
Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListFiltersBySearchAsync`                                     | Fact   | List filters by search.                                            |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByLagBytesAscendingAndDescendingAsync`               | Fact   | List sorts by lag bytes ascending and descending.                  |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForLagBytesAsync`            | Fact   | List statistics computes exact values for lag bytes.               |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Postgres activity

### PostgresActivityServiceApplySortTests

`Jube.Test.Service.PostgresActivity.PostgresActivityServiceApplySortTests` — 4 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                                |
|-----------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `UnrecognisedSortFieldIsRefused`                                | Fact | Unrecognised sort field is refused.                                     |
| `NullSortFieldReturnsRowsInTheirOriginalOrderUnchanged`         | Fact | Null sort field returns rows in their original order unchanged.         |
| `RecognisedSortFieldDefaultsToDescendingOrder`                  | Fact | Recognised sort field defaults to descending order.                     |
| `RecognisedSortFieldWithAscSortsAscending`                      | Fact | Recognised sort field with asc sorts ascending.                         |

### PostgresActivityServiceTests

`Jube.Test.Service.PostgresActivity.PostgresActivityServiceTests` — 10 tests. Category: Service. Collection: Database.

| Test                                                       | Kind | Verifies                                                   |
|------------------------------------------------------------|------|------------------------------------------------------------|
| `ListReturnsAtLeastOneLiveBackendAsync`                    | Fact | List returns at least one live backend.                    |
| `ListFiltersBySearchToNothingWhenNoMatchAsync`             | Fact | List filters by search to nothing when no match.           |
| `ListWithoutPermissionThrowsForbiddenAsync`                | Fact | List without permission throws forbidden.                  |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`     | Fact | Non landlord holding every specification is forbidden.     |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`        | Fact | Create with null user name throws not authenticated.       |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`       | Fact | Create with unknown tenant throws not authenticated.       |
| `ListIsNotTenantScopedAsync`                               | Fact | List is not tenant scoped.                                 |
| `ListSortsByPidAscendingAndDescendingAsync`                | Fact | List sorts by pid ascending and descending.                |
| `ListTotalReflectsRowCountAsync`                           | Fact | List total reflects row count.                             |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync` | Fact | List statistics includes every continuous measured column. |

## Postgres index statistics

### PostgresIndexStatisticsServiceTests

`Jube.Test.Service.PostgresIndexStatistics.PostgresIndexStatisticsServiceTests` — 11 tests. Category: Service.
Collection: Database.

| Test                                                       | Kind   | Verifies                                                   |
|------------------------------------------------------------|--------|------------------------------------------------------------|
| `ListReturnsRealIndexesFromTheSchemaAsync`                 | Fact   | List returns real indexes from the schema.                 |
| `ListWithoutPermissionThrowsForbiddenAsync`                | Fact   | List without permission throws forbidden.                  |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`     | Fact   | Non landlord holding every specification is forbidden.     |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`        | Fact   | Create with null user name throws not authenticated.       |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`       | Fact   | Create with unknown tenant throws not authenticated.       |
| `ListIsNotTenantScopedAsync`                               | Fact   | List is not tenant scoped.                                 |
| `ListSortsByIndexSizeBytesAscendingAndDescendingAsync`     | Fact   | List sorts by index size bytes ascending and descending.   |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`              | Fact   | List with unrecognised sort field is refused.              |
| `ListTotalReflectsRowCountAsync`                           | Fact   | List total reflects row count.                             |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync` | Fact   | List statistics includes every continuous measured column. |
| `ListRefusesInjectionInSortFieldAndSortDirectionAsync`     | Theory | List refuses injection in sort field and sort direction.   |

## Postgres log entry

### PostgresLogEntryServiceTests

`Jube.Test.Service.PostgresLogEntry.PostgresLogEntryServiceTests` — 18 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsAllFieldsAsync`          | Fact   | List returns most recent first and projects all fields.            |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListFiltersBySearchAsync`                                     | Fact   | List filters by search.                                            |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByLevelAscendingAndDescendingAsync`                  | Fact   | List sorts by level ascending and descending.                      |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsIsEmptyForThisDtoAsync`                         | Fact   | List statistics is empty for this dto.                             |

## Postgres metric

### PostgresLockServiceApplySortTests

`Jube.Test.Service.PostgresLock.PostgresLockServiceApplySortTests` — 5 tests. Category: Unit.

| Test                                                                         | Kind   | Verifies                                                                                           |
|------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------|
| `UnrecognisedSortFieldIsRefused`                                             | Fact   | Unrecognised sort field is refused, naming sortField.                                              |
| `ASortDirectionThatIsNotAscOrDescIsRefusedWhetherOrNotASortFieldIsGiven`     | Theory | A sort direction that is not asc or desc is refused whether or not a sort field is given.          |
| `AnOmittedSortFieldListsTheWaitingLocksFirstAndThenByPid`                    | Fact   | An omitted sort field lists the waiting locks first and then by pid.                               |
| `RecognisedSortFieldDefaultsToDescendingOrder`                               | Fact   | Recognised sort field defaults to descending order.                                                |
| `RecognisedSortFieldWithAscInAnyCaseSortsAscending`                          | Theory | Recognised sort field with asc in any case sorts ascending.                                        |

### PostgresMetricServiceTests

`Jube.Test.Service.PostgresMetric.PostgresMetricServiceTests` — 19 tests. Category: Service. Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListFiltersBySearchAsync`                                     | Fact   | List filters by search.                                            |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByActiveConnectionsAscendingAndDescendingAsync`      | Fact   | List sorts by active connections ascending and descending.         |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForActiveConnectionsAsync`   | Fact   | List statistics computes exact values for active connections.      |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Postgres replication status

### PostgresReplicationStatusServiceTests

`Jube.Test.Service.PostgresReplicationStatus.PostgresReplicationStatusServiceTests` — 19 tests. Category: Service.
Collection: Database.

| Test                                                           | Kind   | Verifies                                                           |
|----------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`             | Fact   | List returns most recent first and projects fields.                |
| `ListClampsTakeToOneHundredThousandAsync`                      | Fact   | List clamps take to one hundred thousand.                          |
| `ListWithoutPermissionThrowsForbiddenAsync`                    | Fact   | List without permission throws forbidden.                          |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`         | Fact   | Non landlord holding every specification is forbidden.             |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`            | Fact   | Create with null user name throws not authenticated.               |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`           | Fact   | Create with unknown tenant throws not authenticated.               |
| `ListFiltersByDateRangeAsync`                                  | Fact   | List filters by date range.                                        |
| `ListFiltersBySearchAsync`                                     | Fact   | List filters by search.                                            |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`    | Fact   | List with zero sample percentage excludes every matching row.      |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync` | Fact   | List with hundred sample percentage includes every matching row.   |
| `ListIsNotTenantScopedAsync`                                   | Fact   | List is not tenant scoped.                                         |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`              | Fact   | List defaults to last hour when from and to omitted.               |
| `ListSortsByReplayLagSecondsAscendingAndDescendingAsync`       | Fact   | List sorts by replay lag seconds ascending and descending.         |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`          | Theory | List sort direction is case insensitive for ascending.             |
| `ListWithGarbageSortDirectionIsRefusedAsync`                   | Fact   | List with garbage sort direction is refused.                       |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                  | Fact   | List with unrecognised sort field is refused.                      |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync` | Fact   | List total reflects full filtered count even when take is smaller. |
| `ListStatisticsComputesExactValuesForReplayLagSecondsAsync`    | Fact   | List statistics computes exact values for replay lag seconds.      |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`     | Fact   | List statistics includes every continuous measured column.         |

## Postgres statement statistics

### PostgresStatementStatisticsServiceApplySortTests

`Jube.Test.Service.PostgresStatementStatistics.PostgresStatementStatisticsServiceApplySortTests` — 5 tests. Category:
Unit.

| Test                                                            | Kind | Verifies                                                                |
|-----------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `UnrecognisedSortFieldIsRefused`                                | Fact | Unrecognised sort field is refused.                                     |
| `NullSortFieldReturnsRowsInTheirOriginalOrderUnchanged`         | Fact | Null sort field returns rows in their original order unchanged.         |
| `RecognisedSortFieldDefaultsToDescendingOrder`                  | Fact | Recognised sort field defaults to descending order.                     |
| `RecognisedSortFieldWithAscSortsAscending`                      | Fact | Recognised sort field with asc sorts ascending.                         |
| `SortsByMeanExecTimeMillisecondsAscendingAndDescending`         | Fact | Sorts by mean exec time milliseconds ascending and descending.          |

### PostgresStatementStatisticsServiceTests

`Jube.Test.Service.PostgresStatementStatistics.PostgresStatementStatisticsServiceTests` — 9 tests. Category: Service.
Collection: Database.

| Test                                                       | Kind | Verifies                                                   |
|------------------------------------------------------------|------|------------------------------------------------------------|
| `ListWithoutPermissionThrowsForbiddenAsync`                | Fact | List without permission throws forbidden.                  |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`     | Fact | Non landlord holding every specification is forbidden.     |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`        | Fact | Create with null user name throws not authenticated.       |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`       | Fact | Create with unknown tenant throws not authenticated.       |
| `ListTotalReflectsRowCountAsync`                           | Fact | List total reflects row count.                             |
| `ListIsNotTenantScopedAsync`                               | Fact | List is not tenant scoped.                                 |
| `ListFiltersBySearchToNothingWhenNoMatchAsync`             | Fact | List filters by search to nothing when no match.           |
| `ListSortsByCallsAscendingAndDescendingAsync`              | Fact | List sorts by calls ascending and descending.              |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync` | Fact | List statistics includes every continuous measured column. |

## Postgres table statistics

### PostgresTableStatisticsServiceTests

`Jube.Test.Service.PostgresTableStatistics.PostgresTableStatisticsServiceTests` — 11 tests. Category: Service.
Collection: Database.

| Test                                                       | Kind   | Verifies                                                   |
|------------------------------------------------------------|--------|------------------------------------------------------------|
| `ListReturnsRealTablesFromTheSchemaAsync`                  | Fact   | List returns real tables from the schema.                  |
| `ListWithoutPermissionThrowsForbiddenAsync`                | Fact   | List without permission throws forbidden.                  |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`     | Fact   | Non landlord holding every specification is forbidden.     |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`        | Fact   | Create with null user name throws not authenticated.       |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`       | Fact   | Create with unknown tenant throws not authenticated.       |
| `ListIsNotTenantScopedAsync`                               | Fact   | List is not tenant scoped.                                 |
| `ListSortsByTotalSizeBytesAscendingAndDescendingAsync`     | Fact   | List sorts by total size bytes ascending and descending.   |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`              | Fact   | List with unrecognised sort field is refused.              |
| `ListTotalReflectsRowCountAsync`                           | Fact   | List total reflects row count.                             |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync` | Fact   | List statistics includes every continuous measured column. |
| `ListRefusesInjectionInSortFieldAndSortDirectionAsync`     | Theory | List refuses injection in sort field and sort direction.   |

## Redis call counter

### RespCallCounterServiceTests

`Jube.Test.Service.RespCallCounter.RespCallCounterServiceTests` — 22 tests. Category: Service. Collection: Database.

| Test                                                               | Kind   | Verifies                                                                |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`                 | Fact   | List returns most recent first and projects fields.                     |
| `ListClampsTakeToOneHundredThousandAsync`                          | Fact   | List clamps take to one hundred thousand.                               |
| `ListWithoutPermissionThrowsForbiddenAsync`                        | Fact   | List without permission throws forbidden.                               |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`             | Fact   | Non landlord holding every specification is forbidden.                  |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                | Fact   | Create with null user name throws not authenticated.                    |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`               | Fact   | Create with unknown tenant throws not authenticated.                    |
| `ListFiltersByDateRangeAsync`                                      | Fact   | List filters by date range.                                             |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`                  | Fact   | List defaults to last hour when from and to omitted.                    |
| `ListFiltersBySearchAsync`                                         | Fact   | List filters by search.                                                 |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`        | Fact   | List with zero sample percentage excludes every matching row.           |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`     | Fact   | List with hundred sample percentage includes every matching row.        |
| `ListIsNotTenantScopedAsync`                                       | Fact   | List is not tenant scoped.                                              |
| `ListSortsByCountAscendingAndDescendingAsync`                      | Fact   | List sorts by count ascending and descending.                           |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`              | Theory | List sort direction is case insensitive for ascending.                  |
| `ListWithGarbageSortDirectionIsRefusedAsync`                       | Fact   | List with garbage sort direction is refused.                            |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                      | Fact   | List with unrecognised sort field is refused.                           |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`     | Fact   | List total reflects full filtered count even when take is smaller.      |
| `ListStatisticsComputesExactValuesForCountAsync`                   | Fact   | List statistics computes exact values for count.                        |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`         | Fact   | List statistics includes every continuous measured column.              |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact   | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact   | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact   | Apre cancelled token stops the list with operation cancelled.           |

## Redis connection event

### RespConnectionEventServiceTests

`Jube.Test.Service.RespConnectionEvent.RespConnectionEventServiceTests` — 22 tests. Category: Service. Collection:
Database.

| Test                                                               | Kind   | Verifies                                                                |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`                 | Fact   | List returns most recent first and projects fields.                     |
| `ListClampsTakeToOneHundredThousandAsync`                          | Fact   | List clamps take to one hundred thousand.                               |
| `ListWithoutPermissionThrowsForbiddenAsync`                        | Fact   | List without permission throws forbidden.                               |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`             | Fact   | Non landlord holding every specification is forbidden.                  |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                | Fact   | Create with null user name throws not authenticated.                    |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`               | Fact   | Create with unknown tenant throws not authenticated.                    |
| `ListFiltersByDateRangeAsync`                                      | Fact   | List filters by date range.                                             |
| `ListFiltersBySearchAsync`                                         | Fact   | List filters by search.                                                 |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`        | Fact   | List with zero sample percentage excludes every matching row.           |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`     | Fact   | List with hundred sample percentage includes every matching row.        |
| `ListIsNotTenantScopedAsync`                                       | Fact   | List is not tenant scoped.                                              |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`                  | Fact   | List defaults to last hour when from and to omitted.                    |
| `ListSortsByRetryCountAscendingAndDescendingAsync`                 | Fact   | List sorts by retry count ascending and descending.                     |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`              | Theory | List sort direction is case insensitive for ascending.                  |
| `ListWithGarbageSortDirectionIsRefusedAsync`                       | Fact   | List with garbage sort direction is refused.                            |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                      | Fact   | List with unrecognised sort field is refused.                           |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`     | Fact   | List total reflects full filtered count even when take is smaller.      |
| `ListStatisticsComputesExactValuesForRetryCountAsync`              | Fact   | List statistics computes exact values for retry count.                  |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`         | Fact   | List statistics includes every continuous measured column.              |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact   | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact   | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact   | Apre cancelled token stops the list with operation cancelled.           |

## Redis connection multiplexer metric

### RespConnectionMultiplexerMetricServiceTests

`Jube.Test.Service.RespConnectionMultiplexerMetric.RespConnectionMultiplexerMetricServiceTests` — 22 tests. Category:
Service. Collection: Database.

| Test                                                               | Kind   | Verifies                                                                |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`                 | Fact   | List returns most recent first and projects fields.                     |
| `ListClampsTakeToOneHundredThousandAsync`                          | Fact   | List clamps take to one hundred thousand.                               |
| `ListWithoutPermissionThrowsForbiddenAsync`                        | Fact   | List without permission throws forbidden.                               |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`             | Fact   | Non landlord holding every specification is forbidden.                  |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                | Fact   | Create with null user name throws not authenticated.                    |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`               | Fact   | Create with unknown tenant throws not authenticated.                    |
| `ListFiltersByDateRangeAsync`                                      | Fact   | List filters by date range.                                             |
| `ListFiltersBySearchAsync`                                         | Fact   | List filters by search.                                                 |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`        | Fact   | List with zero sample percentage excludes every matching row.           |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`     | Fact   | List with hundred sample percentage includes every matching row.        |
| `ListIsNotTenantScopedAsync`                                       | Fact   | List is not tenant scoped.                                              |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`                  | Fact   | List defaults to last hour when from and to omitted.                    |
| `ListSortsByTotalOutstandingAscendingAndDescendingAsync`           | Fact   | List sorts by total outstanding ascending and descending.               |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`              | Theory | List sort direction is case insensitive for ascending.                  |
| `ListWithGarbageSortDirectionIsRefusedAsync`                       | Fact   | List with garbage sort direction is refused.                            |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                      | Fact   | List with unrecognised sort field is refused.                           |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`     | Fact   | List total reflects full filtered count even when take is smaller.      |
| `ListStatisticsComputesExactValuesForTotalOutstandingAsync`        | Fact   | List statistics computes exact values for total outstanding.            |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`         | Fact   | List statistics includes every continuous measured column.              |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact   | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact   | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact   | Apre cancelled token stops the list with operation cancelled.           |

## Redis key activity

### RespKeyActivityRepositoryTests

`Jube.Test.Service.RespKeyActivity.RespKeyActivityRepositoryTests` — 2 tests. Category: Service.

| Test                                                                               | Kind | Verifies                                                                                  |
|------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `SampleAsyncReadsIdleTimeAndLeavesFrequencyNullUnderTheDefaultEvictionPolicyAsync` | Fact | Sample async reads idle time and leaves frequency null under the default eviction policy. |
| `SampleAsyncNeverReturnsMoreThanTheFixedCapAsync`                                  | Fact | Sample async never returns more than the fixed cap.                                       |

## Redis metric

### RespMetricServiceTests

`Jube.Test.Service.RespMetric.RespMetricServiceTests` — 25 tests. Category: Service. Collection: Database.

| Test                                                                     | Kind   | Verifies                                                                        |
|--------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`                       | Fact   | List returns most recent first and projects fields.                             |
| `ListClampsTakeToOneHundredThousandAsync`                                | Fact   | List clamps take to one hundred thousand.                                       |
| `ListWithoutPermissionThrowsForbiddenAsync`                              | Fact   | List without permission throws forbidden.                                       |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`                   | Fact   | Non landlord holding every specification is forbidden.                          |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                      | Fact   | Create with null user name throws not authenticated.                            |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`                     | Fact   | Create with unknown tenant throws not authenticated.                            |
| `ListFiltersByDateRangeAsync`                                            | Fact   | List filters by date range.                                                     |
| `ListFiltersBySearchAsync`                                               | Fact   | List filters by search.                                                         |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`              | Fact   | List with zero sample percentage excludes every matching row.                   |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`           | Fact   | List with hundred sample percentage includes every matching row.                |
| `ListIsNotTenantScopedAsync`                                             | Fact   | List is not tenant scoped.                                                      |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`                        | Fact   | List defaults to last hour when from and to omitted.                            |
| `ListSortsByConnectedClientsAscendingAndDescendingAsync`                 | Fact   | List sorts by connected clients ascending and descending.                       |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`                    | Theory | List sort direction is case insensitive for ascending.                          |
| `ListWithGarbageSortDirectionIsRefusedAsync`                             | Fact   | List with garbage sort direction is refused.                                    |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                            | Fact   | List with unrecognised sort field is refused.                                   |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`           | Fact   | List total reflects full filtered count even when take is smaller.              |
| `ListStatisticsComputesExactValuesForConnectedClientsAsync`              | Fact   | List statistics computes exact values for connected clients.                    |
| `ListProjectsLastAofRewriteAndLastBgSaveDatesAsync`                      | Fact   | List projects last aof rewrite and last bg save dates.                          |
| `ListProjectsNullLastAofRewriteAndLastBgSaveDatesWhenNeverObservedAsync` | Fact   | List projects null last aof rewrite and last bg save dates when never observed. |
| `ListSortsByLastBgSaveDateAscendingAndDescendingAsync`                   | Fact   | List sorts by last bg save date ascending and descending.                       |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`               | Fact   | List statistics includes every continuous measured column.                      |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                            | Fact   | Atenantless user is refused before any query.                                   |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync`       | Fact   | Auser of another tenant is forbidden because the read is landlord only.         |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`              | Fact   | Apre cancelled token stops the list with operation cancelled.                   |

## Redis sentinel event

### RespSentinelEventServiceTests

`Jube.Test.Service.RespSentinelEvent.RespSentinelEventServiceTests` — 21 tests. Category: Service. Collection:
Database.

| Test                                                               | Kind   | Verifies                                                                |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`                 | Fact   | List returns most recent first and projects fields.                     |
| `ListClampsTakeToOneHundredThousandAsync`                          | Fact   | List clamps take to one hundred thousand.                               |
| `ListWithoutPermissionThrowsForbiddenAsync`                        | Fact   | List without permission throws forbidden.                               |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`             | Fact   | Non landlord holding every specification is forbidden.                  |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                | Fact   | Create with null user name throws not authenticated.                    |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`               | Fact   | Create with unknown tenant throws not authenticated.                    |
| `ListFiltersByDateRangeAsync`                                      | Fact   | List filters by date range.                                             |
| `ListFiltersBySearchAsync`                                         | Fact   | List filters by search.                                                 |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`        | Fact   | List with zero sample percentage excludes every matching row.           |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`     | Fact   | List with hundred sample percentage includes every matching row.        |
| `ListIsNotTenantScopedAsync`                                       | Fact   | List is not tenant scoped.                                              |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`                  | Fact   | List defaults to last hour when from and to omitted.                    |
| `ListSortsByChannelAscendingAndDescendingAsync`                    | Fact   | List sorts by channel ascending and descending.                         |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`              | Theory | List sort direction is case insensitive for ascending.                  |
| `ListWithGarbageSortDirectionIsRefusedAsync`                       | Fact   | List with garbage sort direction is refused.                            |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                      | Fact   | List with unrecognised sort field is refused.                           |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`     | Fact   | List total reflects full filtered count even when take is smaller.      |
| `ListStatisticsIsEmptyForThisDtoAsync`                             | Fact   | List statistics is empty for this dto.                                  |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact   | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact   | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact   | Apre cancelled token stops the list with operation cancelled.           |

## Redis sentinel status

### RespSentinelStatusServiceTests

`Jube.Test.Service.RespSentinelStatus.RespSentinelStatusServiceTests` — 23 tests. Category: Service. Collection:
Database.

| Test                                                               | Kind   | Verifies                                                                |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`                 | Fact   | List returns most recent first and projects fields.                     |
| `ListClampsTakeToOneHundredThousandAsync`                          | Fact   | List clamps take to one hundred thousand.                               |
| `ListWithoutPermissionThrowsForbiddenAsync`                        | Fact   | List without permission throws forbidden.                               |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`             | Fact   | Non landlord holding every specification is forbidden.                  |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                | Fact   | Create with null user name throws not authenticated.                    |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`               | Fact   | Create with unknown tenant throws not authenticated.                    |
| `ListFiltersByDateRangeAsync`                                      | Fact   | List filters by date range.                                             |
| `ListProjectsReplicationLagSecondsOnlyForSlaveRowsAsync`           | Fact   | List projects replication lag seconds only for slave rows.              |
| `ListFiltersBySearchAsync`                                         | Fact   | List filters by search.                                                 |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`        | Fact   | List with zero sample percentage excludes every matching row.           |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`     | Fact   | List with hundred sample percentage includes every matching row.        |
| `ListIsNotTenantScopedAsync`                                       | Fact   | List is not tenant scoped.                                              |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`                  | Fact   | List defaults to last hour when from and to omitted.                    |
| `ListSortsByReplicationLagSecondsAscendingAndDescendingAsync`      | Fact   | List sorts by replication lag seconds ascending and descending.         |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`              | Theory | List sort direction is case insensitive for ascending.                  |
| `ListWithGarbageSortDirectionIsRefusedAsync`                       | Fact   | List with garbage sort direction is refused.                            |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                      | Fact   | List with unrecognised sort field is refused.                           |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`     | Fact   | List total reflects full filtered count even when take is smaller.      |
| `ListStatisticsComputesExactValuesForReplicationLagSecondsAsync`   | Fact   | List statistics computes exact values for replication lag seconds.      |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`         | Fact   | List statistics includes every continuous measured column.              |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact   | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact   | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact   | Apre cancelled token stops the list with operation cancelled.           |

## Redis slow operation

### RespSentinelClientTests

`Jube.Test.Service.RespSentinel.RespSentinelClientTests` — 3 tests. Category: Unit.

| Test                                                                                            | Kind   | Verifies                                                                                                                                        |
|-------------------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------|
| `AConnectionStringWithNoServiceNameIsReportedAsNotConfiguredAndEveryOperationAnswersEmptyAsync` | Theory | A connection string with no service name leaves every operation answering its empty value and names the missing service name in the last error. |
| `AConnectionStringThatCannotBeParsedIsReportedInLastErrorAndNeverThrownAsync`                   | Fact   | A connection string that cannot be parsed is reported in the last error and never thrown.                                                       |
| `ANewClientHasNoErrorAndDisposingItBeforeAnyConnectionIsSafe`                                   | Fact   | A new client has no error and disposing it before any connection, twice, is safe.                                                               |

### RespSlowOperationServiceTests

`Jube.Test.Service.RespSlowOperation.RespSlowOperationServiceTests` — 24 tests. Category: Service. Collection:
Database.

| Test                                                               | Kind   | Verifies                                                                |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`                 | Fact   | List returns most recent first and projects fields.                     |
| `ListClampsTakeToOneHundredThousandAsync`                          | Fact   | List clamps take to one hundred thousand.                               |
| `ListWithoutPermissionThrowsForbiddenAsync`                        | Fact   | List without permission throws forbidden.                               |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`             | Fact   | Non landlord holding every specification is forbidden.                  |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                | Fact   | Create with null user name throws not authenticated.                    |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`               | Fact   | Create with unknown tenant throws not authenticated.                    |
| `ListFiltersByDateRangeAsync`                                      | Fact   | List filters by date range.                                             |
| `ListFiltersBySearchAsync`                                         | Fact   | List filters by search.                                                 |
| `ListProjectsAndFiltersByCommandNameAndKeyNameAsync`               | Fact   | List projects and filters by command name and key name.                 |
| `ListWithZeroSamplePercentageExcludesEveryMatchingRowAsync`        | Fact   | List with zero sample percentage excludes every matching row.           |
| `ListWithHundredSamplePercentageIncludesEveryMatchingRowAsync`     | Fact   | List with hundred sample percentage includes every matching row.        |
| `ListClampsSamplePercentageToZeroToOneHundredRangeAsync`           | Fact   | List clamps sample percentage to zero to one hundred range.             |
| `ListIsNotTenantScopedAsync`                                       | Fact   | List is not tenant scoped.                                              |
| `ListDefaultsToLastHourWhenFromAndToOmittedAsync`                  | Fact   | List defaults to last hour when from and to omitted.                    |
| `ListSortsByDurationMicrosecondsAscendingAndDescendingAsync`       | Fact   | List sorts by duration microseconds ascending and descending.           |
| `ListSortDirectionIsCaseInsensitiveForAscendingAsync`              | Theory | List sort direction is case insensitive for ascending.                  |
| `ListWithGarbageSortDirectionIsRefusedAsync`                       | Fact   | List with garbage sort direction is refused.                            |
| `ListWithUnrecognisedSortFieldIsRefusedAsync`                      | Fact   | List with unrecognised sort field is refused.                           |
| `ListTotalReflectsFullFilteredCountEvenWhenTakeIsSmallerAsync`     | Fact   | List total reflects full filtered count even when take is smaller.      |
| `ListStatisticsComputesExactValuesForDurationMicrosecondsAsync`    | Fact   | List statistics computes exact values for duration microseconds.        |
| `ListStatisticsIncludesEveryContinuousMeasuredColumnAsync`         | Fact   | List statistics includes every continuous measured column.              |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact   | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact   | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact   | Apre cancelled token stops the list with operation cancelled.           |

### LogCounterRuleCacheTests

`Jube.Test.Engine.Observability.LogCounterRuleCacheTests` — 13 tests. Category: Unit.

| Test                                                               | Kind   | Verifies                                                                    |
|--------------------------------------------------------------------|--------|-----------------------------------------------------------------------------|
| `AMatchingLineIncrementsTheRuleCounterOncePerLine`                 | Fact   | A matching line increments the rule counter once per line.                  |
| `AnExcludedRuleNeverCreatesOrIncrementsItsCounter`                 | Fact   | An excluded rule never creates or increments its counter.                   |
| `LiftingTheExclusionResumesCounting`                               | Fact   | Lifting the exclusion resumes counting.                                     |
| `ARuleRemovedFromTheDefinitionsStopsCounting`                      | Fact   | A rule removed from the definitions stops counting.                         |
| `InvalidBlankAndNullDefinitionsAreSkippedWithoutBlockingValidOnes` | Fact   | Invalid blank and null definitions are skipped without blocking valid ones. |
| `NullAndEmptyTextAreIgnored`                                       | Fact   | Null and empty text are ignored.                                            |
| `AnUnchangedRuleKeepsItsCompiledMatcherAcrossARefresh`             | Fact   | An unchanged rule keeps its compiled matcher across a refresh.              |
| `ARuleSuspendsAfterFiveConsecutiveTimeoutsAndResumesOnRefresh`     | Fact   | A rule suspends after five consecutive timeouts and resumes on refresh.     |
| `ACompletedMatchResetsTheConsecutiveTimeoutRun`                    | Fact   | A completed match resets the consecutive timeout run.                       |
| `CatastrophicPatternsAreMatchedInLinearTime`                       | Theory | Catastrophic patterns are matched in linear time.                           |
| `PatternsNeedingBacktrackingFallBackToABoundedMatcher`             | Theory | Patterns needing backtracking fall back to a bounded matcher.               |
| `InvalidPatternsAreRefused`                                        | Theory | Invalid patterns are refused.                                               |
| `EveryCreatedMatcherCarriesTheBoundedTimeout`                      | Fact   | Every created matcher carries the bounded timeout.                          |

### LogCounterRuleSetTests

`Jube.Test.Engine.Observability.LogCounterRuleSetTests` — 4 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                                  |
|-----------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `EveryMatchingRuleReportsItsNameAndSkippedRulesAreNotEvaluated` | Fact | Every matching rule reports its name and skipped rules are not evaluated. |
| `InvalidAndBlankDefinitionsAreWarnedOrSkippedAndTheRestKept`    | Fact | Invalid and blank definitions are warned or skipped and the rest kept.    |
| `NullOrEmptyTextMatchesNothing`                                 | Fact | Null or empty text matches nothing.                                       |
| `AnUnchangedDefinitionIsReusedAndAChangedOneReplaced`           | Fact | An unchanged definition is reused and a changed one replaced.             |

### OpenTelemetryExcludeCacheTests

`Jube.Test.Engine.Observability.OpenTelemetryExcludeCacheTests` — 6 tests. Category: Unit.

| Test                                                               | Kind   | Verifies                                                                      |
|--------------------------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `NothingIsExcludedBeforeTheFirstRefresh`                           | Fact   | Nothing is excluded before the first refresh.                                 |
| `AnAppliedNameIsExcludedIgnoringCase`                              | Fact   | An applied name is excluded ignoring case.                                    |
| `OnlyTheFullNameMatchesAndWildcardsAreLiteral`                     | Theory | Only the full name matches and wildcards are literal.                         |
| `AWildcardRowExcludesOnlyAnInstrumentLiterallyNamedThat`           | Fact   | A wildcard row excludes only an instrument literally named that.              |
| `ApplyingANewListReplacesTheOldOneSoDeletedExclusionsStopApplying` | Fact   | Applying a new list replaces the old one so deleted exclusions stop applying. |
| `NullAndEmptyRowsAreDropped`                                       | Fact   | Null and empty rows are dropped.                                              |

### ListenerConsoleTextTests

`Jube.Test.Service.Observability.ListenerConsoleTextTests` — 4 tests. Category: Unit.

| Test                                                                    | Kind   | Verifies                                                                        |
|-------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `ControlSeparatorAndDirectionalCharactersNeverReachTheConsoleLiterally` | Theory | Control separator and directional characters never reach the console literally. |
| `OrdinaryTextIncludingUnicodeLettersIsUnchanged`                        | Fact   | Ordinary text including unicode letters is unchanged.                           |
| `NullAndEmptyBecomeEmpty`                                               | Fact   | Null and empty become empty.                                                    |
| `EscapedProtobufStringsKeepTheirValuesButLoseTheirLineBreaks`           | Fact   | Escaped protobuf strings keep their values but lose their line breaks.          |

### ObservedChangePublishTests

`Jube.Test.Observability.ObservedChangePublishTests` — 3 tests. Category: Unit.

| Test                                                                                                 | Kind | Verifies                                                                                                                                                                   |
|------------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `APublishThatCompletesIsCountedAsAnItemAndNotAFailure`                                               | Fact | A change event publish that completes is counted as a run and an item.                                                                                                     |
| `APublishThatFaultsAfterItStartedIsCountedAsAFailureWithACategoryAndAReferenceAndNotItsMessageAsync` | Fact | A publish that faults after it has started is counted as a failure once it finishes, and its last error is a category and a reference, never the message of the exception. |
| `APublishThatThrowsStraightAwayIsCountedAsAFailureAndDoesNotThrowIntoTheCaller`                      | Fact | A publish that throws at once is counted as a failure and never throws into the caller.                                                                                    |

### BackgroundJobErrorsTests

`Jube.Test.TaskCancellation.BackgroundJobErrorsTests` — 14 tests. Category: Unit.

| Test                                                                               | Kind | Verifies                                                                                            |
|------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `HostileExceptionsAreReducedToTheVocabularyAndAReferenceWhateverTheirMessageHolds` | Fact | Hostile exceptions are reduced to the vocabulary and a reference whatever their message holds.      |
| `TheErrorNeverContainsAnythingFromTheMessageOrTheTypeName`                         | Fact | The error never contains anything from the message or the type name.                                |
| `TheClassifierMapsTheKnownShapesIncludingNestedInnerExceptions`                    | Fact | The classifier maps the known shapes including nested inner exceptions.                             |
| `AStatementTimeoutCaughtAsAnInnerExceptionOfAWrapperIsStillADatabaseTimeout`       | Fact | A statement timeout caught as an inner exception of a wrapper is still a database timeout.          |
| `TheSqlStateRefinesTheDatabaseCategories`                                          | Fact | The SQL state of a database exception refines the database categories without any reader being set. |
| `ASqlStateReaderThatThrowsNeverBreaksClassification`                               | Fact | A SQL state reader that throws never breaks classification.                                         |
| `AReaderSuppliedThroughTheOptionsReplacesTheDefaultSqlStateReader`                 | Fact | A reader given through the registry options replaces the default SQL state reader.                  |
| `TwoRegistriesKeepTheirOwnJobsAndOptions`                                          | Fact | Two registries keep their own jobs, sinks and logged lines.                                         |
| `TheSinkReceivesTheReferenceTheCategoryAndTheFullException`                        | Fact | The sink receives the reference, the category and the full exception.                               |
| `AWorkerThatEndsWithAnExceptionAlsoReachesTheSinkWithTheSameReference`             | Fact | A worker that ends with an exception also reaches the sink with the same reference.                 |
| `AHotLoopWritesOneLogLinePerJobAndCategoryAndKeepsTheSameResolvableReference`      | Fact | A hot loop writes one log line per job and category and keeps the same resolvable reference.        |
| `TwoJobsFailingWithTheSameMessageGetDifferentReferences`                           | Fact | Two jobs failing with the same message get different references.                                    |
| `ASinkThatThrowsNeverReachesTheJob`                                                | Fact | A sink that throws never reaches the job.                                                           |
| `WithNoSinkTheJobStillGetsACategoryAndReference`                                   | Fact | With no sink the job still gets a category and reference.                                           |

### BackgroundJobRegistryTests

`Jube.Test.TaskCancellation.BackgroundJobRegistryTests` — 17 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                                               |
|-----------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------|
| `RunsItemsSkippedAndFailuresAreCountedThenReset`                                  | Fact | Runs items skipped and failures are counted then reset.                                                                |
| `TheSlowestRunAndTheTotalAreKept`                                                 | Fact | The slowest run and the total are kept.                                                                                |
| `ConsecutiveFailuresResetOnASuccessAndOnASkip`                                    | Fact | Consecutive failures reset on a success and on a skip, because a cycle that found nothing to do is a successful cycle. |
| `AJobThatDidNothingStillProducesASampleSoItIsVisible`                             | Fact | Ajob that did nothing still produces asample so it is visible.                                                         |
| `RunningMillisecondsShowsTheOldestRunInFlightAndIsZeroOnceItCompletes`            | Fact | Running milliseconds shows the oldest run in flight and is zero once it completes.                                     |
| `AWorkerThatEndsWithAnExceptionIsDeadWithItsError`                                | Fact | Aworker that ends with an exception is dead with its error.                                                            |
| `AGracefulEndAndACancellationAreNotUnexpectedAndAOneShotMayReturnButNotFault`     | Fact | Agraceful end and acancellation are not unexpected and aone shot may return but not fault.                             |
| `SeveralWorkersOnOneNameStayAliveUntilTheLastEnds`                                | Fact | Several workers on one name stay alive until the last ends.                                                            |
| `RegisterIsIdempotentPerNameAndTheFirstOptionsWin`                                | Fact | Register is idempotent per name and the first options win.                                                             |
| `TheErrorIsOneLineAndTruncated`                                                   | Fact | The error is one line and truncated.                                                                                   |
| `ARunDisposedTwiceIsCountedOnce`                                                  | Fact | Arun disposed twice is counted once.                                                                                   |
| `ManyThreadsCountExactlyAsync`                                                    | Fact | Many threads count exactly.                                                                                            |
| `TaskCoordinatorMarksAFaultedTaskNotAliveWithItsErrorAsync`                       | Fact | Task coordinator marks afaulted task not alive with its error.                                                         |
| `TaskCoordinatorKeepsATaskAliveWhileItRunsAndEndsItGracefullyOnCancellationAsync` | Fact | Task coordinator keeps atask alive while it runs and ends it gracefully on cancellation.                               |
| `TaskCoordinatorFlagsATaskThatReturnsWithoutBeingCancelledAsync`                  | Fact | Task coordinator flags atask that returns without being cancelled.                                                     |
| `TwoRegistriesDoNotShareJobsOrOptions`                                            | Fact | Two registries do not share jobs or options.                                                                           |
| `TheQueueRegistryBelongsToTheJobRegistryThatOwnsIt`                               | Fact | The queue registry belongs to the job registry that owns it.                                                           |

### BackgroundJobLoopTests

`Jube.Test.TaskCancellation.BackgroundJobLoopTests` — 2 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                               | Kind | Verifies                                                                                                                     |
|--------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------|
| `AJobStartedByTheCoordinatorCountsOneWorkerAndEndsGracefullyAsync` | Fact | A job run by the loop under the task coordinator counts one worker, wakes on its signal and ends gracefully on cancellation. |
| `ACycleThatThrowsIsRecordedAndLoggedAndTheLoopCarriesOnAsync`      | Fact | A cycle that throws is recorded and logged and the loop carries on.                                                          |

### PlatformHoldBackgroundJobLoopTests

`Jube.Test.BackgroundJobs.PlatformHoldBackgroundJobLoopTests` — 4 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                                                       | Kind | Verifies                                                                                                          |
|--------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------|
| `AHeldLoopParksBeforeStartingARunAndResumesOnReleaseAsync`                                 | Fact | A held background job loop parks before starting a run, resumes on release and parks again when the hold returns. |
| `AHeldLoopStopsWhenItsOwnTokenIsCancelledAndRecordsNoFailureAsync`                         | Fact | A parked background job loop stops when its own token is cancelled and records no failure.                        |
| `TheLoopThatRunsThroughAHoldNeverParksAsync`                                               | Fact | The loop that runs through a platform hold never parks and ends when its token is cancelled.                      |
| `TheLoopThatRunsThroughAHoldRecordsAFailureCarriesOnAndEndsWhenThereIsNoNextIntervalAsync` | Fact | The loop that runs through a platform hold records a failure, carries on and ends when there is no next interval. |

### ShutdownBudgetTests

`Jube.Test.TaskCancellation.ShutdownBudgetTests` — 3 tests. Category: Unit.

| Test                                                           | Kind   | Verifies                                                                                          |
|----------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------|
| `TheDefaultBudgetAndDisposalFitInsideTheKubernetesGracePeriod` | Fact   | The default shutdown budget and the disposal allowance fit inside the sixty second grace period.  |
| `AShortBudgetStillLeavesTimeForEveryPhaseInOrder`              | Fact   | A short budget still leaves time for every phase in order.                                        |
| `TheBudgetIsReadFromShutdownBudgetSeconds`                     | Theory | The budget is read from ShutdownBudgetSeconds, with the default for a value that is not a number. |

### JobWakeSignalTests

`Jube.Test.TaskCancellation.JobWakeSignalTests` — 6 tests. Category: Unit.

| Test                                                      | Kind | Verifies                                                         |
|-----------------------------------------------------------|------|------------------------------------------------------------------|
| `AWaitWithNoSignalLastsItsDelayAndSaysItWasNotWokenAsync` | Fact | A wait with no signal lasts its delay and says it was not woken. |
| `ASignalDuringAWaitEndsItAtOnceAsync`                     | Fact | A signal during a wait ends it at once.                          |
| `ASignalBeforeAWaitIsKeptForTheNextWaitOnlyAsync`         | Fact | A signal before a wait is kept for the next wait only.           |
| `OneSignalWakesEveryLoopWaitingOnThatNameAsync`           | Fact | One signal wakes every loop waiting on that name.                |
| `ASignalForOneNameDoesNotWakeAnotherAsync`                | Fact | A signal for one name does not wake another.                     |
| `ACancelledWaitThrowsAsync`                               | Fact | A cancelled wait throws.                                         |

### JobAndSqlCounterFlushWarnTests

`Jube.Test.Engine.Observability.JobAndSqlCounterFlushWarnTests` — 5 tests. Category: Unit.

| Test                                                            | Kind | Verifies                                                                   |
|-----------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `ADeadJobIsWarnedAboutNamingTheJobInstanceAndLastError`         | Fact | Adead job is warned about naming the job instance and last error.          |
| `AStuckCycleIsWarnedAboutOnceItExceedsItsThresholdAndNotBefore` | Fact | Astuck cycle is warned about once it exceeds its threshold and not before. |
| `ThreeConsecutiveFailuresAreWarnedAboutButTwoAreNot`            | Fact | Three consecutive failures are warned about but two are not.               |
| `AHealthyJobAndAFinishedOneShotAreNeverWarnedAbout`             | Fact | Ahealthy job and afinished one shot are never warned about.                |
| `ARepeatedConditionIsThrottledToOneLine`                        | Fact | Arepeated condition is throttled to one line.                              |

### JobAndSqlCounterFlushTests

`Jube.Test.Engine.Observability.JobAndSqlCounterFlushTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                         | Kind | Verifies                                                                           |
|------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `EveryRegisteredJobGetsARowEvenWhenItDidNothingAndTheCountersResetAsync`     | Fact | Every registered job gets arow even when it did nothing and the counters reset.    |
| `OnlyConsumersThatRanSomethingGetADynamicSqlRowAndTheAccumulatorResetsAsync` | Fact | Only consumers that ran something get adynamic sql row and the accumulator resets. |
| `TheInfrastructureHealthFlusherWritesTheJobRowsInItsFirstCycleAsync`         | Fact | The infrastructure health flusher writes the job rows in its first cycle.          |
| `ThePurgeRemovesOldRowsOfBothTablesAndKeepsRecentOnesAsync`                  | Fact | The purge removes old rows of both tables and keeps recent ones.                   |

### DynamicSqlPerformanceCountersTests

`Jube.Test.DynamicSqlCounters.DynamicSqlPerformanceCountersTests` — 8 tests. Category: Service. Collection: Database.

| Test                                                                                  | Kind | Verifies                                                                                       |
|---------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `ASuccessfulStatementIsCountedWithItsRowsAndTimeAsync`                                | Fact | Asuccessful statement is counted with its rows and time.                                       |
| `AFailedStatementIsCountedAsAFailureNotATimeoutAsync`                                 | Fact | Afailed statement is counted as afailure not atimeout.                                         |
| `AStatementOverTheOneSecondLimitIsCountedAsATimeoutAndWarnedAboutWithoutItsTextAsync` | Fact | Astatement over the one second limit is counted as atimeout and warned about without its text. |
| `ACancelledStatementIsCountedAsACancellationAsync`                                    | Fact | Acancelled statement is counted as acancellation.                                              |
| `AResultTruncatedByTheRowCapIsCountedAsARowLimitHitAsync`                             | Fact | Aresult truncated by the row cap is counted as arow limit hit.                                 |
| `AFastStatementIsNotWarnedAboutAsync`                                                 | Fact | Afast statement is not warned about.                                                           |
| `ACallerThatNamesNoConsumerIsCountedAsOtherAsync`                                     | Fact | Acaller that names no consumer is counted as other.                                            |
| `AConsumerThatRanNothingProducesNoSampleAndTheCountersResetOnDrain`                   | Fact | Aconsumer that ran nothing produces no sample and the counters reset on drain.                 |

### BackgroundJobPerformanceCounterServiceTests

`Jube.Test.Service.BackgroundJobPerformanceCounter.BackgroundJobPerformanceCounterServiceTests` — 9 tests. Category:
Service. Collection: Database.

| Test                                                                  | Kind | Verifies                                                                        |
|-----------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsTheColumnsAsync`                | Fact | List returns most recent first and projects the columns.                        |
| `ListFiltersBySearchTextMatchingTheKeyOrTheInstanceIgnoringCaseAsync` | Fact | List filters by the contains text of the key and of the instance ignoring case. |
| `ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync`            | Fact | List defaults to the last hour and honours an explicit window.                  |
| `ListSortsAscendingAndDescendingByAColumnAsync`                       | Fact | List sorts ascending and descending by acolumn.                                 |
| `ANonLandlordIsForbiddenEvenWithEveryPermissionAsync`                 | Fact | Anon landlord is forbidden even with every permission.                          |
| `AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync`    | Fact | An unauthenticated caller is refused and the service is landlord only.          |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                         | Fact | Atenantless user is refused before any query.                                   |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync`    | Fact | Auser of another tenant is forbidden because the read is landlord only.         |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`           | Fact | Apre cancelled token stops the list with operation cancelled.                   |

### DynamicSqlPerformanceCounterServiceTests

`Jube.Test.Service.DynamicSqlPerformanceCounter.DynamicSqlPerformanceCounterServiceTests` — 9 tests. Category: Service.
Collection: Database.

| Test                                                                  | Kind | Verifies                                                                        |
|-----------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsTheColumnsAsync`                | Fact | List returns most recent first and projects the columns.                        |
| `ListFiltersBySearchTextMatchingTheKeyOrTheInstanceIgnoringCaseAsync` | Fact | List filters by the contains text of the key and of the instance ignoring case. |
| `ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync`            | Fact | List defaults to the last hour and honours an explicit window.                  |
| `ListSortsAscendingAndDescendingByAColumnAsync`                       | Fact | List sorts ascending and descending by acolumn.                                 |
| `ANonLandlordIsForbiddenEvenWithEveryPermissionAsync`                 | Fact | Anon landlord is forbidden even with every permission.                          |
| `AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync`    | Fact | An unauthenticated caller is refused and the service is landlord only.          |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                         | Fact | Atenantless user is refused before any query.                                   |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync`    | Fact | Auser of another tenant is forbidden because the read is landlord only.         |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`           | Fact | Apre cancelled token stops the list with operation cancelled.                   |

### BackgroundQueueRegistryTests

`Jube.Test.TaskCancellation.BackgroundQueueRegistryTests` — 6 tests. Category: Unit.

| Test                                                                     | Kind | Verifies                                                                             |
|--------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `ARegisteredQueueIsSampledWithItsCounts`                                 | Fact | A registered queue is sampled with its counts.                                       |
| `TheMaximumDefaultsToTheDepthAndIsNeverBelowIt`                          | Fact | The maximum defaults to the depth and is never below it.                             |
| `ASamplerThatThrowsIsContainedLoggedAndSkippedWhileTheOthersStillReport` | Fact | A sampler that throws is contained logged and skipped while the others still report. |
| `ASamplerThatThrowsDoesNotEscapeEvenWithoutALogger`                      | Fact | A sampler that throws does not escape even without a logger.                         |
| `RegisteringTheSameNameAgainReplacesTheSampler`                          | Fact | Registering the same name again replaces the sampler.                                |
| `ABlankNameOrANullSamplerIsRefused`                                      | Fact | A blank name or a null sampler is refused.                                           |

### AllocationMeterTests

`Jube.Test.TaskCancellation.AllocationMeterTests` — 2 tests. Category: Unit.

| Test                                              | Kind | Verifies                                                                          |
|---------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `AllocatedBytesFollowsTheFlowAcrossThreadsAsync`  | Fact | Allocated bytes are counted for an asynchronous flow as it moves between threads. |
| `AnIsolatedFlowIsNotCountedAgainstItsParentAsync` | Fact | An isolated child flow counts its own allocations and adds none to its parent.    |

### NpgsqlEventCounterBridgeNameTests

`Jube.Test.Engine.Observability.NpgsqlEventCounterBridgeNameTests` — 2 tests. Category: Unit.

| Test                                                         | Kind   | Verifies                                                                                                               |
|--------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------|
| `APoolGaugeNamedAfterItsConnectionStringIsRecordedWithoutIt` | Theory | A pool gauge that Npgsql names after its connection string is recorded under a name without it, which fits the column. |
| `ACounterWithoutAPoolKeepsItsName`                           | Fact   | A counter that belongs to no pool keeps its name.                                                                      |

### BackgroundQueueFlushTests

`Jube.Test.Engine.Observability.BackgroundQueueFlushTests` — 13 tests. Category: Service. Collection: Database.

| Test                                                                   | Kind   | Verifies                                                                          |
|------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `EveryRegisteredQueueGetsARowEvenWhenEmptyAndTheValuesAreStoredAsync`  | Fact   | Every registered queue gets a row even when empty and the values are stored.      |
| `AThrowingSamplerLeavesNoRowAndDoesNotStopTheOtherRowsAsync`           | Fact   | A throwing sampler leaves no row and does not stop the other rows.                |
| `TheOutboxBacklogIsCountedPerStatusWithTheAgeOfTheOldestRowAsync`      | Fact   | The outbox backlog is counted per status with the age of the oldest row.          |
| `TheOutboxSamplerUsesTheStatusIndexAndNotASequentialScanAsync`         | Fact   | The outbox sampler uses the status index and not a sequential scan.               |
| `ADeadOutboxRowAlwaysWarnsAndTheThresholdWarnsOnlyWhenSetAndReached`   | Fact   | A dead outbox row always warns and the threshold warns only when set and reached. |
| `ADroppingQueueWarnsAndAnAmqpQueueWithNoConsumerWarns`                 | Fact   | A dropping queue warns and an amqp queue with no consumer warns.                  |
| `TheQueueBalanceRowCountsTheCallbacksTimedOutSinceThePreviousRowAsync` | Fact   | The queue balance row counts the callbacks timed out since the previous row.      |
| `TheDepthWarnThresholdParsesAndFallsBackToTheDefault`                  | Theory | The depth warn threshold parses and falls back to the default.                    |
| `AClosedAmqpConnectionIsAThrottledWarnAndNoRowsNeverAnException`       | Fact   | A closed amqp connection is a throttled warn and no rows never an exception.      |
| `AnAmqpConnectionThatCannotOpenAChannelIsContainedForEveryQueue`       | Fact   | An amqp connection that cannot open a channel is contained for every queue.       |
| `ThePoolGaugeSumsEveryPoolAndReadsEachMaximumFromTheCounterName`       | Fact   | The pool gauge sums every pool and reads each maximum from the counter name.      |
| `TheInfrastructureHealthFlusherWritesTheQueueRowsInItsFirstCycleAsync` | Fact   | The infrastructure health flusher writes the queue rows in its first cycle.       |
| `ThePurgeRemovesOldQueueRowsAndKeepsRecentOnesAsync`                   | Fact   | The purge removes old queue rows and keeps recent ones.                           |

### BackgroundQueueInstrumentationTests

`Jube.Test.Engine.Observability.BackgroundQueueInstrumentationTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                                       | Kind | Verifies                                                                                          |
|--------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `TheCaseNarrativeRefreshQueueReportsDepthMaximumEnqueuedDequeuedAndDroppedThenResetsAsync` | Fact | The case narrative refresh queue reports depth maximum enqueued dequeued and dropped then resets. |
| `TheCaseNarrativeRefreshQueueRegistersItselfWithTheRegistry`                               | Fact | The case narrative refresh queue registers itself with the registry.                              |
| `TheWafAttackBufferCountsWhatWasEnqueuedAndDrainedAndRegisters`                            | Fact | The waf attack buffer counts what was enqueued and drained and registers.                         |
| `TheApplicationLogBufferCountsWhatWasEnqueuedAndDrainedAndRegisters`                       | Fact | The application log buffer counts what was enqueued and drained and registers.                    |

### DynamicSqlQueryLogServiceTests

`Jube.Test.Service.Repository.DynamicSqlQueryLog.DynamicSqlQueryLogServiceTests` — 11 tests. Category: Service.
Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                   |
|-----------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsTheColumnsAsync`                            | Fact | List returns most recent first and projects the columns.                                   |
| `ListFiltersBySearchTextIgnoringCaseAsync`                                        | Fact | List filters by search text ignoring case.                                                 |
| `ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync`                        | Fact | List defaults to the last hour and honours an explicit window.                             |
| `ListSortsAscendingAndDescendingByAColumnAsync`                                   | Fact | List sorts ascending and descending by a column.                                           |
| `ANonLandlordIsForbiddenEvenWithEveryPermissionAsync`                             | Fact | A non landlord is forbidden even with every permission.                                    |
| `AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync`                | Fact | An unauthenticated caller is refused and the service is landlord only.                     |
| `TheOutcomeIsSucceededFailedOrTimedOutAndTheErrorTextNeverLeavesTheDatabaseAsync` | Fact | The outcome is succeeded failed or timed out and the error text never leaves the database. |
| `TheDtoCarriesNeitherTheSqlNorTheParametersNorTheErrorMessageOfTheStatement`      | Fact | The dto carries neither the sql nor the parameters nor the error message of the statement. |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                                     | Fact | Atenantless user is refused before any query.                                              |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync`                | Fact | Auser of another tenant is forbidden because the read is landlord only.                    |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`                       | Fact | Apre cancelled token stops the list with operation cancelled.                              |

### BackgroundQueuePerformanceCounterServiceTests

`Jube.Test.Service.BackgroundQueuePerformanceCounter.BackgroundQueuePerformanceCounterServiceTests` — 9 tests. Category:
Service. Collection: Database.

| Test                                                               | Kind | Verifies                                                                |
|--------------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsTheColumnsAsync`             | Fact | List returns most recent first and projects the columns.                |
| `ListFiltersBySearchTextIgnoringCaseAsync`                         | Fact | List filters by search text ignoring case.                              |
| `ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync`         | Fact | List defaults to the last hour and honours an explicit window.          |
| `ListSortsAscendingAndDescendingByAColumnAsync`                    | Fact | List sorts ascending and descending by a column.                        |
| `ANonLandlordIsForbiddenEvenWithEveryPermissionAsync`              | Fact | A non landlord is forbidden even with every permission.                 |
| `AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync` | Fact | An unauthenticated caller is refused and the service is landlord only.  |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact | Apre cancelled token stops the list with operation cancelled.           |

### CachePayloadLatestRemovalBatchServiceTests

`Jube.Test.Service.CachePayloadLatestRemovalBatch.CachePayloadLatestRemovalBatchServiceTests` — 9 tests. Category:
Service. Collection: Database.

| Test                                                               | Kind | Verifies                                                                |
|--------------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsTheColumnsAsync`             | Fact | List returns most recent first and projects the columns.                |
| `ListFiltersBySearchTextIgnoringCaseAsync`                         | Fact | List filters by search text ignoring case.                              |
| `ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync`         | Fact | List defaults to the last hour and honours an explicit window.          |
| `ListSortsAscendingAndDescendingByAColumnAsync`                    | Fact | List sorts ascending and descending by a column.                        |
| `ANonLandlordIsForbiddenEvenWithEveryPermissionAsync`              | Fact | A non landlord is forbidden even with every permission.                 |
| `AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync` | Fact | An unauthenticated caller is refused and the service is landlord only.  |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact | Apre cancelled token stops the list with operation cancelled.           |

### CachePayloadRemovalBatchServiceTests

`Jube.Test.Service.CachePayloadRemovalBatch.CachePayloadRemovalBatchServiceTests` — 10 tests. Category: Service.
Collection: Database.

| Test                                                                                         | Kind | Verifies                                                                                                                                                           |
|----------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsTheColumnsAsync`                                       | Fact | List returns most recent first and projects the columns.                                                                                                           |
| `ASoftDeletedTwinOfTheModelNeitherMultipliesTheRowNorNamesItAndADeletedModelStillListsAsync` | Fact | A soft-deleted twin of the model that shares its Guid neither multiplies the batch row nor names it, and a batch whose model was deleted still lists with no name. |
| `ListFiltersBySearchTextIgnoringCaseAsync`                                                   | Fact | List filters by search text ignoring case.                                                                                                                         |
| `ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync`                                   | Fact | List defaults to the last hour and honours an explicit window.                                                                                                     |
| `ListSortsAscendingAndDescendingByAColumnAsync`                                              | Fact | List sorts ascending and descending by a column.                                                                                                                   |
| `ANonLandlordIsForbiddenEvenWithEveryPermissionAsync`                                        | Fact | A non landlord is forbidden even with every permission.                                                                                                            |
| `AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync`                           | Fact | An unauthenticated caller is refused and the service is landlord only.                                                                                             |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                                                | Fact | Atenantless user is refused before any query.                                                                                                                      |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync`                           | Fact | Auser of another tenant is forbidden because the read is landlord only.                                                                                            |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`                                  | Fact | Apre cancelled token stops the list with operation cancelled.                                                                                                      |

### CacheTtlCounterEntryRemovalBatchServiceTests

`Jube.Test.Service.CacheTtlCounterEntryRemovalBatch.CacheTtlCounterEntryRemovalBatchServiceTests` — 9 tests. Category:
Service. Collection: Database.

| Test                                                               | Kind | Verifies                                                                |
|--------------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsTheColumnsAsync`             | Fact | List returns most recent first and projects the columns.                |
| `ListFiltersBySearchTextIgnoringCaseAsync`                         | Fact | List filters by search text ignoring case.                              |
| `ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync`         | Fact | List defaults to the last hour and honours an explicit window.          |
| `ListSortsAscendingAndDescendingByAColumnAsync`                    | Fact | List sorts ascending and descending by a column.                        |
| `ANonLandlordIsForbiddenEvenWithEveryPermissionAsync`              | Fact | A non landlord is forbidden even with every permission.                 |
| `AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync` | Fact | An unauthenticated caller is refused and the service is landlord only.  |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact | Apre cancelled token stops the list with operation cancelled.           |

### VisualisationRegistryDatasourceExecutionLogServiceTests

`Jube.Test.Service.Repository.VisualisationRegistryDatasourceExecutionLog.VisualisationRegistryDatasourceExecutionLogServiceTests` — 12 tests. Category: Service. Collection: Database.

| Test                                                                              | Kind | Verifies                                                                                   |
|-----------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsTheColumnsAsync`                            | Fact | List returns most recent first and projects the columns.                                   |
| `ListFiltersBySearchTextIgnoringCaseAsync`                                        | Fact | List filters by search text ignoring case.                                                 |
| `ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync`                        | Fact | List defaults to the last hour and honours an explicit window.                             |
| `ListSortsAscendingAndDescendingByAColumnAsync`                                   | Fact | List sorts ascending and descending by a column.                                           |
| `ANonLandlordIsForbiddenEvenWithEveryPermissionAsync`                             | Fact | A non landlord is forbidden even with every permission.                                    |
| `AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync`                | Fact | An unauthenticated caller is refused and the service is landlord only.                     |
| `TheOutcomeIsSucceededFailedOrTimedOutAndTheErrorTextNeverLeavesTheDatabaseAsync` | Fact | The outcome is succeeded failed or timed out and the error text never leaves the database. |
| `TheErrorColumnIsACategoryAndNeverTheStoredHostileTextAsync`                      | Fact | The error column is a category and never the stored hostile text.                          |
| `TheDtoCarriesNeitherTheSqlNorTheParametersNorTheErrorMessageOfTheStatement`      | Fact | The dto carries neither the sql nor the parameters nor the error message of the statement. |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                                     | Fact | Atenantless user is refused before any query.                                              |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync`                | Fact | Auser of another tenant is forbidden because the read is landlord only.                    |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`                       | Fact | Apre cancelled token stops the list with operation cancelled.                              |

### HashCacheAssemblyInstanceJournalServiceTests

`Jube.Test.Service.HashCacheAssemblyInstanceJournal.HashCacheAssemblyInstanceJournalServiceTests` — 9 tests. Category:
Service. Collection: Database.

| Test                                                               | Kind | Verifies                                                                |
|--------------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsTheColumnsAsync`             | Fact | List returns most recent first and projects the columns.                |
| `ListFiltersBySearchTextIgnoringCaseAsync`                         | Fact | List filters by search text ignoring case.                              |
| `ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync`         | Fact | List defaults to the last hour and honours an explicit window.          |
| `ListSortsAscendingAndDescendingByAColumnAsync`                    | Fact | List sorts ascending and descending by a column.                        |
| `ANonLandlordIsForbiddenEvenWithEveryPermissionAsync`              | Fact | A non landlord is forbidden even with every permission.                 |
| `AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync` | Fact | An unauthenticated caller is refused and the service is landlord only.  |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact | Apre cancelled token stops the list with operation cancelled.           |

### LocalCacheInstanceKeyServiceTests

`Jube.Test.Service.LocalCacheInstanceKey.LocalCacheInstanceKeyServiceTests` — 9 tests. Category: Service. Collection:
Database.

| Test                                                               | Kind | Verifies                                                                |
|--------------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsTheColumnsAsync`             | Fact | List returns most recent first and projects the columns.                |
| `ListFiltersBySearchTextIgnoringCaseAsync`                         | Fact | List filters by search text ignoring case.                              |
| `ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync`         | Fact | List defaults to the last hour and honours an explicit window.          |
| `ListSortsAscendingAndDescendingByAColumnAsync`                    | Fact | List sorts ascending and descending by a column.                        |
| `ANonLandlordIsForbiddenEvenWithEveryPermissionAsync`              | Fact | A non landlord is forbidden even with every permission.                 |
| `AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync` | Fact | An unauthenticated caller is refused and the service is landlord only.  |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact | Apre cancelled token stops the list with operation cancelled.           |

### LocalCacheInstanceLruServiceTests

`Jube.Test.Service.LocalCacheInstanceLru.LocalCacheInstanceLruServiceTests` — 9 tests. Category: Service. Collection:
Database.

| Test                                                               | Kind | Verifies                                                                |
|--------------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsTheColumnsAsync`             | Fact | List returns most recent first and projects the columns.                |
| `ListFiltersBySearchTextIgnoringCaseAsync`                         | Fact | List filters by search text ignoring case.                              |
| `ListDefaultsToTheLastHourAndHonoursAnExplicitWindowAsync`         | Fact | List defaults to the last hour and honours an explicit window.          |
| `ListSortsAscendingAndDescendingByAColumnAsync`                    | Fact | List sorts ascending and descending by a column.                        |
| `ANonLandlordIsForbiddenEvenWithEveryPermissionAsync`              | Fact | A non landlord is forbidden even with every permission.                 |
| `AnUnauthenticatedCallerIsRefusedAndTheServiceIsLandlordOnlyAsync` | Fact | An unauthenticated caller is refused and the service is landlord only.  |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact | Atenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact | Auser of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact | Apre cancelled token stops the list with operation cancelled.           |

### StatisticsBoundTests

`Jube.Test.Observability.StatisticsBoundTests` — 7 tests. Category: Service. Collection: Database.

| Test                                                                          | Kind   | Verifies                                                                                                                        |
|-------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------------|
| `TheMedianOfAColumnOfEqualValuesIsLinearithmicNotQuadratic`                   | Fact   | The summary statistics of 100000 equal values are computed in seconds, not tens of seconds.                                     |
| `TheMedianIsUnchangedForOrdinaryColumns`                                      | Theory | The median of odd, even and duplicated columns is what it was.                                                                  |
| `TheRowCapNeverExceedsTheMaximumAndNeverRaisesARequest`                       | Fact   | The statistics row cap clamps to 100000 and never raises a smaller request.                                                     |
| `BelowTheCapTheStatisticsAreOverEveryRowAndAboveItOverTheMostRecentOnlyAsync` | Fact   | Statistics over fewer rows than the cap equal the statistics of all of them, and a smaller cap reads only the most recent rows. |
| `AReadThatRunsPastItsTimeoutGivesNoRowsAndEmptyStatisticsAsync`               | Fact   | A statistics read past its command timeout yields no rows and empty well formed statistics, and an ordinary read is untouched.  |
| `QuartilesWhiskersAndOutliersFollowTheValues`                                 | Fact   | The count, quartiles, whiskers and outliers of a summary follow the values.                                                     |
| `TheOutlierSampleIsBoundedAndKeepsTheExtremes`                                | Fact   | Every outlier is counted, the returned sample is capped and it keeps the smallest and largest outlier.                          |

### PlatformHoldGateTests

`Jube.Test.BackgroundJobs.PlatformHoldGateTests` — 10 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                          | Kind | Verifies                                                               |
|---------------------------------------------------------------|------|------------------------------------------------------------------------|
| `WhenNotHeldTheWaitCompletesSynchronouslyAndParksNothing`     | Fact | When not held the wait completes synchronously and parks nothing.      |
| `ManyWaitersParkWhileHeldAndAllCompleteOnReleaseAsync`        | Fact | Many waiters park while held and all complete on release.              |
| `CancellationWhileParkedThrowsAndUnparksAsync`                | Fact | Cancellation while parked throws and unparks.                          |
| `TheSnapshotCountsInvocationsInFlight`                        | Fact | The snapshot counts invocations in flight.                             |
| `HoldAndReleaseRacesNeverLoseAWaiterAsync`                    | Fact | Hold and release races never lose awaiter.                             |
| `AWaiterWokenByAReleaseParksAgainIfTheHoldIsSetAgainAsync`    | Fact | Awaiter woken by arelease parks again if the hold is set again.        |
| `ChangedIsRaisedOnlyOnAnActualTransition`                     | Fact | The change event is raised only on an actual transition.               |
| `AThrowingHandlerNeitherBlocksTheStateChangeNorOtherHandlers` | Fact | A throwing handler neither blocks the state change nor other handlers. |
| `HandlersAreInvokedOutsideTheGateLockSoTheyMayCallBackIn`     | Fact | Handlers are invoked outside the gate lock so they may call back in.   |
| `AHandlerRemovedBeforeATransitionIsNotCalled`                 | Fact | A handler removed before a transition is not called.                   |

### PlatformHoldConsumptionTests

`Jube.Test.BackgroundJobs.PlatformHoldConsumptionTests` — 13 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                                            | Kind | Verifies                                                                                   |
|---------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `StartingWhenNotHeldConsumesOnceAtOnce`                                         | Fact | Starting when not held consumes once at once.                                              |
| `StartingWhileHeldDoesNotConsumeUntilTheReleaseAsync`                           | Fact | Starting while held does not consume until the release.                                    |
| `AHoldCancelsTheConsumerAndTheReleaseConsumesAgainAsync`                        | Fact | A hold cancels the consumer and the release consumes again.                                |
| `ReconcilingWithoutAChangeDoesNothing`                                          | Fact | Reconciling without a change does nothing.                                                 |
| `RapidHoldReleaseHoldSettlesOnCancelledWithAlternatingCallsAsync`               | Fact | A rapid hold, release and hold settles on cancelled with strictly alternating calls.       |
| `RapidReleaseHoldReleaseSettlesOnConsumingAsync`                                | Fact | A rapid release, hold and release settles on consuming.                                    |
| `ManyThreadsTogglingTheHoldNeverConsumeTwiceInARowAndEndInStepWithTheGateAsync` | Fact | Many threads toggling the hold never consume twice in a row and end in step with the gate. |
| `StoppingCancelsOnceAndLaterChangesAreIgnored`                                  | Fact | Stopping cancels once and later changes are ignored.                                       |
| `StoppingWhileHeldDoesNotCancelASecondTimeAsync`                                | Fact | Stopping while held does not cancel a second time.                                         |
| `AStopThatRacesAReconcileNeverLeavesTheConsumerRunning`                         | Fact | A stop that races a reconcile never leaves the consumer running.                           |
| `AFailureToConsumeAtStartPropagatesAndIsRetriedOnTheNextChange`                 | Fact | A failure to consume at start propagates and is retried on the next change.                |
| `AFailureToCancelIsReportedAndRetriedOnTheNextReconcile`                        | Fact | A failure to cancel is reported and retried on the next reconcile.                         |
| `AFailureToCancelOnStopIsReportedAndNeverThrown`                                | Fact | A failure to cancel on stop is reported and never thrown.                                  |

### PlatformHoldShutdownTests

`Jube.Test.BackgroundJobs.PlatformHoldShutdownTests` — 6 tests. Category: Unit. Collection: PlatformHoldGate.

| Test                                                                        | Kind | Verifies                                                                            |
|-----------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `WhenNotHeldNothingIsSkippedAndNothingIsLogged`                             | Fact | When not held nothing is skipped and nothing is logged.                             |
| `WhenHeldTheDrainIsSkippedAndLoggedOncePerComponent`                        | Fact | When held the drain is skipped and logged once per component.                       |
| `AThrowingLogNeverPreventsTheSkip`                                          | Fact | A throwing log never prevents the skip.                                             |
| `ARelayStoppedWhileHeldWithItemsQueuedDispatchesNothingAndLogsTheSkipAsync` | Fact | A relay stopped while held with items queued dispatches nothing and logs the skip.  |
| `ARelayParkedAtTheGateEndsWhenItsTokenIsCancelledAndDispatchesNothingAsync` | Fact | A relay parked at the gate ends when its token is cancelled and dispatches nothing. |
| `TheStoppingTokenEndsAWaitParkedUnderItAndStaysNoneUntilBoundAsync`         | Fact | The stopping token ends a wait parked under it and stays none until it is bound.    |

### PlatformHoldProbeTests

`Jube.Test.Monitoring.PlatformHoldProbeTests` — 8 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                    |
|----------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `AHeldRowIsReadAsHeldAndTheTransitionIsLoggedOnceAsync`              | Fact | A held row is read as held and the transition is logged once.               |
| `AReleasedRowIsReadAsNotHeldAndNothingIsLoggedAsync`                 | Fact | A released row is read as not held and nothing is logged.                   |
| `AReleaseAfterAHoldIsLoggedAsATransitionAsync`                       | Fact | A release after a hold is logged as a transition.                           |
| `AFailedReadKeepsThePreviousAnswerWhenHeldAsync`                     | Fact | A failed read keeps the previous answer when held.                          |
| `AFailedReadKeepsThePreviousAnswerWhenNotHeldAsync`                  | Fact | A failed read keeps the previous answer when not held.                      |
| `ASuccessfulReadEndsAFailureStreakSoTheNextFailureIsNotedAgainAsync` | Fact | A successful read ends a failure streak so the next failure is noted again. |
| `AMissingTableMeansNotHeldAndReleasesAPreviousHoldAsync`             | Fact | A missing table means not held and releases a previous hold.                |
| `ACancelledTokenPropagatesInsteadOfBeingTreatedAsAFailedReadAsync`   | Fact | A cancelled token propagates instead of being treated as a failed read.     |

### PlatformHoldProbeDatabaseTests

`Jube.Test.Monitoring.PlatformHoldProbeDatabaseTests` — 3 tests. Category: Service. Collection: PlatformHoldGate.

| Test                                               | Kind | Verifies                                                                     |
|----------------------------------------------------|------|------------------------------------------------------------------------------|
| `TheLiveRowDrivesTheProbeAsync`                    | Fact | The live hold row in Postgres drives the probe through a hold and a release. |
| `ADatabaseWithNoPlatformHoldTableIsNotHeldAsync`   | Fact | A database with no hold table is read as not held.                           |
| `AnUnreachableDatabaseKeepsThePreviousAnswerAsync` | Fact | An unreachable database keeps the previous answer.                           |

### ObservedChangePublishPlatformHoldTests

`Jube.Test.Observability.ObservedChangePublishPlatformHoldTests` — 5 tests. Category: Unit. Collection:
PlatformHoldGate.

| Test                                                                        | Kind | Verifies                                                                            |
|-----------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `AChangePublishWhileHeldIsSkippedAndNeverReachesTheBus`                     | Fact | A change publish while held is skipped and never reaches the bus.                   |
| `AChangePublishAfterTheReleaseGoesOutAgain`                                 | Fact | A change publish after the release goes out again.                                  |
| `AnOperationScopeThatEndsWhileHeldPublishesNothing`                         | Fact | An operation scope that ends while held publishes nothing.                          |
| `AnAnnouncementWhileHeldIsSkippedNotQueued`                                 | Fact | An announcement while held is skipped and not queued.                               |
| `ATrailingAnnouncementThatFallsDueWhileHeldIsDroppedAndTheSlotIsFreedAsync` | Fact | A trailing announcement that falls due while held is dropped and its slot is freed. |

### PlatformHoldStaleTests

`Jube.Test.BackgroundJobs.PlatformHoldStaleTests` — 4 tests. Category: Service. Collection: PlatformHoldGate.

| Test                                                                    | Kind | Verifies                                                                                                             |
|-------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------|
| `NothingIsStaleWhileTheHoldIsInPlace`                                   | Fact | Nothing is stale while the hold is in place.                                                                         |
| `NothingIsStaleForOneFullWindowAfterTheRelease`                         | Fact | Nothing is stale for one full window after the release.                                                              |
| `TheOrdinaryCutoffReturnsOnceTheWindowSinceTheReleaseHasPassedAsync`    | Fact | The ordinary cutoff returns once the window since the release has passed.                                            |
| `ARunThatWasParkedIsNotFailedAfterAReleaseUntilTheWindowHasPassedAsync` | Fact | A backtest run with an old heartbeat is not failed by the stale sweep until one window has passed since the release. |

### RespOrchestratorQuorumServiceTests

`Jube.Test.Service.RespOrchestratorQuorum.RespOrchestratorQuorumServiceTests` — 15 tests. Category: Service. Collection:
Database.

| Test                                                               | Kind | Verifies                                                                 |
|--------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`                 | Fact | List returns most recent first and projects fields.                      |
| `ListClampsTakeToOneHundredThousandAsync`                          | Fact | List clamps take to one hundred thousand.                                |
| `ListWithoutPermissionThrowsForbiddenAsync`                        | Fact | List without permission throws forbidden.                                |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`             | Fact | Non landlord holding every specification is forbidden.                   |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                | Fact | Create with null user name throws not authenticated.                     |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`               | Fact | Create with unknown tenant throws not authenticated.                     |
| `ListDefaultsToTheLastHourAndHonoursFromAndToAsync`                | Fact | List defaults to the last hour and honours from and to.                  |
| `ListSortsByInstanceAndRefusesAnUnknownSortAsync`                  | Fact | List sorts by instance and refuses an unknown sort field or direction.   |
| `ListSamplesAndCountsTheWholeFilteredSetAsync`                     | Fact | List samples and counts the whole filtered set.                          |
| `ListRedactsASecretCarriedInStoredTextAsync`                       | Fact | List redacts a secret carried in stored text.                            |
| `ListNamesEveryEnumerationAndKeepsAnAbsentEvidenceEmptyAsync`      | Fact | List names every enumeration and keeps an absent evidence empty.         |
| `ListFiltersByQuorumStateRedundancyAndModeAsync`                   | Fact | List filters by quorum state redundancy and mode.                        |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact | A tenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact | A user of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact | A pre cancelled token stops the list with operation cancelled.           |

### RespOrchestratorStatusServiceTests

`Jube.Test.Service.RespOrchestratorStatus.RespOrchestratorStatusServiceTests` — 14 tests. Category: Service. Collection:
Database.

| Test                                                               | Kind | Verifies                                                                 |
|--------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`                 | Fact | List returns most recent first and projects fields.                      |
| `ListClampsTakeToOneHundredThousandAsync`                          | Fact | List clamps take to one hundred thousand.                                |
| `ListWithoutPermissionThrowsForbiddenAsync`                        | Fact | List without permission throws forbidden.                                |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`             | Fact | Non landlord holding every specification is forbidden.                   |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                | Fact | Create with null user name throws not authenticated.                     |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`               | Fact | Create with unknown tenant throws not authenticated.                     |
| `ListDefaultsToTheLastHourAndHonoursFromAndToAsync`                | Fact | List defaults to the last hour and honours from and to.                  |
| `ListSortsByInstanceAndRefusesAnUnknownSortAsync`                  | Fact | List sorts by instance and refuses an unknown sort field or direction.   |
| `ListSamplesAndCountsTheWholeFilteredSetAsync`                     | Fact | List samples and counts the whole filtered set.                          |
| `ListRedactsASecretCarriedInStoredTextAsync`                       | Fact | List redacts a secret carried in stored text.                            |
| `ListFiltersByRoleAndNamesItAsync`                                 | Fact | List filters by role and names it.                                       |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact | A tenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact | A user of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact | A pre cancelled token stops the list with operation cancelled.           |

### RespOrchestratorEventServiceTests

`Jube.Test.Service.RespOrchestratorEvent.RespOrchestratorEventServiceTests` — 14 tests. Category: Service. Collection:
Database.

| Test                                                               | Kind | Verifies                                                                 |
|--------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `ListReturnsMostRecentFirstAndProjectsFieldsAsync`                 | Fact | List returns most recent first and projects fields.                      |
| `ListClampsTakeToOneHundredThousandAsync`                          | Fact | List clamps take to one hundred thousand.                                |
| `ListWithoutPermissionThrowsForbiddenAsync`                        | Fact | List without permission throws forbidden.                                |
| `NonLandlordHoldingEverySpecificationIsForbiddenAsync`             | Fact | Non landlord holding every specification is forbidden.                   |
| `CreateWithNullUserNameThrowsNotAuthenticatedAsync`                | Fact | Create with null user name throws not authenticated.                     |
| `CreateWithUnknownTenantThrowsNotAuthenticatedAsync`               | Fact | Create with unknown tenant throws not authenticated.                     |
| `ListDefaultsToTheLastHourAndHonoursFromAndToAsync`                | Fact | List defaults to the last hour and honours from and to.                  |
| `ListSortsByInstanceAndRefusesAnUnknownSortAsync`                  | Fact | List sorts by instance and refuses an unknown sort field or direction.   |
| `ListSamplesAndCountsTheWholeFilteredSetAsync`                     | Fact | List samples and counts the whole filtered set.                          |
| `ListRedactsASecretCarriedInStoredTextAsync`                       | Fact | List redacts a secret carried in stored text.                            |
| `ListFiltersByEventTypeAndPartyAndNamesEveryEnumerationAsync`      | Fact | List filters by event type and party and names every enumeration.        |
| `ATenantlessUserIsRefusedBeforeAnyQueryAsync`                      | Fact | A tenantless user is refused before any query.                           |
| `AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync` | Fact | A user of another tenant is forbidden because the read is landlord only. |
| `APreCancelledTokenStopsTheListWithOperationCancelledAsync`        | Fact | A pre cancelled token stops the list with operation cancelled.           |

### RespMessageQueuePerformanceCounterServiceTests

`Jube.Test.Service.RespMessageQueuePerformanceCounter.RespMessageQueuePerformanceCounterServiceTests` — 3 tests.
Category: Service. Collection: Database.

| Test                                          | Kind | Verifies                                                                                  |
|-----------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `ListProjectsTheColumnsAndNamesTheQueueAsync` | Fact | The list carries every figure of a row and the name of its queue.                         |
| `ListFiltersByQueueAsync`                     | Fact | The list can be restricted to one queue.                                                  |
| `EveryoneButTheLandlordIsRefusedAsync`        | Fact | Only the landlord may read the figures, and a caller without a user is not authenticated. |

### RespMessageQueueFlushTests

`Jube.Test.Engine.Observability.RespMessageQueueFlushTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                               | Kind     | Verifies                                                                                                           |
|------------------------------------------------------------------------------------|----------|--------------------------------------------------------------------------------------------------------------------|
| `ARowIsWrittenOnlyForAQueueWithDepthOrActivityAndCountsAreSinceTheLastSampleAsync` | RespFact | A row is written only for a queue with depth or activity, and the activity counts are those since the last sample. |

### WriteOperationsPublishTests

`Jube.Test.Observability.WriteOperationsPublishTests` — 1 test. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                                                |
|-----------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------|
| `EveryWriteOperationThatMarksAChangeNamesTheEntityItChangedSoItIsPublished` | Fact | Every write operation that marks a change names the entity it changed, so that the change is published. |

## Soak probe

### SoakProbeServiceTests

`Jube.Test.Service.SoakProbe.SoakProbeServiceTests` — 10 tests. Category: Unit. Collection: WallClock.

The probe that the soak test of the pull request pipeline calls, mapped only when `EnableSoakProbe` is True. The tests measure the process, so the class runs alone.

| Test                                                          | Kind   | Verifies                                                                 |
|---------------------------------------------------------------|--------|--------------------------------------------------------------------------|
| `CollectPopulatesEveryReading`                                | Fact   | Collect populates every reading.                                         |
| `CollectForcesGenerationTwoCollections`                       | Fact   | Collect forces generation 2 collections.                                 |
| `LiveBytesFallWhenTheGarbageIsDropped`                        | Fact   | Live bytes fall when the garbage is dropped.                             |
| `RetainRaisesLiveBytesByAboutTheBytesGivenAndReportsTheTotal` | Fact   | Retain raises live bytes by about the bytes given and reports the total. |
| `RetainAccumulatesTheTotalAcrossCalls`                        | Fact   | Retain accumulates the total across calls.                               |
| `RetainRefusesBytesOutsideTheRangeAndRetainsNothing`          | Theory | Retain refuses bytes outside the range and retains nothing.              |
| `RetainAcceptsTheLowerAndUpperBoundOfOneCall`                 | Fact   | Retain accepts the lower and upper bound of one call.                    |
| `RetainRefusesACallThatWouldPassTheTotalCapAndKeepsTheTotal`  | Fact   | Retain refuses a call that would pass the total cap and keeps the total. |
| `TheTotalCapIsOneGigabyteAndOneCallIsSixtyFourMegabytes`      | Fact   | The total cap is one gigabyte and one call is sixty four megabytes.      |
| `ACancelledRequestIsNotMeasured`                              | Fact   | A cancelled request is not measured.                                     |
