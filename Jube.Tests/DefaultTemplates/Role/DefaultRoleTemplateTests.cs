/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Resources;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.DefaultTemplates.Role
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultRoleTemplateTests(DatabaseFixture fx)
    {
        private static readonly string[] keys =
        [
            "Administrator", "ProcessReviewer", "ProcessSupervisor", "ProcessAnalyst", "CaseAnalyst",
            "CaseSupervisor", "ComplianceOfficer", "FraudAnalyst", "SanctionsOfficer", "ModelDesigner",
            "RulesStrategyManager", "ReadOnlyAuditor", "DashboardViewer", "PlatformOperator"
        ];

        private static readonly int[] retired = [27, 41, 42, 43];

        private static readonly int[] provisionPermissions = [93, 94, 95, 96];

        private async Task<Dictionary<string, List<int>>> GrantsAsync()
        {
            var rows = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                """
                SELECT r."Key" || ':' || coalesce(string_agg(p."PermissionSpecificationId"::text, ',' ORDER BY p."PermissionSpecificationId"), '')
                FROM "DefaultRoleRegistry" r
                LEFT JOIN "DefaultRoleRegistryPermission" p ON p."DefaultRoleRegistryId" = r."Id" AND p."Deleted" = 0
                WHERE r."Deleted" = 0 GROUP BY r."Key"
                """);

            return rows.Select(s => s.Split(':', 2)).ToDictionary(s => s[0],
                s => s[1].Length == 0 ? [] : s[1].Split(',').Select(int.Parse).ToList());
        }

        private Task<List<int>> LiveIdsAsync()
        {
            return DefaultTemplateCatalogue.ListAsync<int>(fx.ConnectionString,
                "SELECT \"Id\" FROM \"PermissionSpecification\" WHERE \"Name\" NOT LIKE 'Deleted - %' AND \"Id\" <> ALL(@retired) ORDER BY \"Id\"",
                ("retired", retired));
        }

        [Fact]
        public async Task TheFourteenTemplatesOfThePlanAreShippedUnderTheirKeysAsync()
        {
            (await GrantsAsync()).Keys.Should().BeEquivalentTo(keys);
        }

        [Fact]
        public async Task OnlyTheAdministratorTemplateCarriesEveryPermissionAndHasNoRowsAsync()
        {
            var flags = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                "SELECT \"Key\" FROM \"DefaultRoleRegistry\" WHERE \"EveryPermission\" = 1");
            var grants = await GrantsAsync();

            flags.Should().Equal("Administrator");
            grants["Administrator"].Should().BeEmpty();
        }

        [Fact]
        public async Task NoTemplateGrantsAProvisionPermissionOrARetiredOneAsync()
        {
            foreach (var (key, ids) in await GrantsAsync())
            {
                ids.Intersect(provisionPermissions).Should().BeEmpty(key);
                ids.Intersect(retired).Should().BeEmpty(key);
            }
        }

        [Fact]
        public async Task EveryGrantNamesALivePermissionAsync()
        {
            var live = await LiveIdsAsync();

            foreach (var (key, ids) in await GrantsAsync())
            {
                ids.Except(live).Should().BeEmpty(key);
            }
        }

        [Fact]
        public async Task TheProcessRolesKeepTheLegacyDemonstrationPermissionsLessTheRetiredOnesAsync()
        {
            var grants = await GrantsAsync();
            var live = await LiveIdsAsync();

            grants["ProcessAnalyst"].Should().Equal(1, 37, 68, 77, 83);
            grants["ProcessReviewer"].Should().Equal(live.Except(provisionPermissions));
            grants["ProcessSupervisor"].Should()
                .Equal(live.Except(provisionPermissions).Except([81, 85, 86, 87, 88, 89, 90, 91, 92]));
        }

        [Fact]
        public async Task TheDashboardViewerReadsDashboardsOnlyAndTheAuditorHoldsNothingItCanWriteWithAsync()
        {
            var grants = await GrantsAsync();

            grants["DashboardViewer"].Should().Equal(28);
            grants["ReadOnlyAuditor"].Should().NotContain([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17]);
        }

        [Fact]
        public async Task TheTemplateNamesAreUniqueAndEqualTheEnglishResourcesAsync()
        {
            var localiser = new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(DefaultRoleResources));
            var previous = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

                var rows = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                    "SELECT \"Key\" || '|' || \"Name\" || '|' || coalesce(\"Description\", '') FROM \"DefaultRoleRegistry\"");

                rows.Select(s => s.Split('|')[1]).Should().OnlyHaveUniqueItems(c => c.ToLowerInvariant());

                foreach (var row in rows.Select(s => s.Split('|')))
                {
                    localiser[$"{row[0]}.Name"].Value.Should().Be(row[1]);
                    localiser[$"{row[0]}.Description"].Value.Should().Be(row[2]);
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }
        }

        [Theory]
        [InlineData("ar")]
        [InlineData("es")]
        [InlineData("fr")]
        [InlineData("hi")]
        [InlineData("id")]
        [InlineData("ka")]
        [InlineData("pl")]
        [InlineData("sv")]
        [InlineData("ur")]
        public void EveryRoleKeyIsTranslatedInEveryLocale(string culture)
        {
            var localiser = new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(DefaultRoleResources));
            var previous = CultureInfo.CurrentUICulture;

            try
            {
                foreach (var key in keys.SelectMany(s => new[] { $"{s}.Name", $"{s}.Description" }))
                {
                    CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
                    var neutral = localiser[key].Value;
                    CultureInfo.CurrentUICulture = new CultureInfo(culture);
                    var translated = localiser[key].Value;

                    translated.Should().NotBeNullOrWhiteSpace(key);

                    if (key.EndsWith(".Description", StringComparison.Ordinal))
                    {
                        translated.Should().NotBe(neutral, key);
                    }
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }
        }

        [Fact]
        public async Task TheMarkerColumnIsNullableOnTheRootRowsAndAbsentFromTheChildTablesAsync()
        {
            foreach (var table in new[] { "RoleRegistry", "RoleRegistryVersion", "WorkingCalendar" })
            {
                (await DefaultTemplateCatalogue.ColumnsAsync(fx.ConnectionString, table)).Should()
                    .Contain("DefaultTemplateGuid");
                (await DefaultTemplateCatalogue.IsNullableAsync(fx.ConnectionString, table, "DefaultTemplateGuid"))
                    .Should().BeTrue();
            }

            foreach (var table in new[] { "RoleRegistryPermission", "WorkingCalendarDay" })
            {
                (await DefaultTemplateCatalogue.ColumnsAsync(fx.ConnectionString, table)).Should()
                    .NotContain("DefaultTemplateGuid");
            }
        }
    }
}