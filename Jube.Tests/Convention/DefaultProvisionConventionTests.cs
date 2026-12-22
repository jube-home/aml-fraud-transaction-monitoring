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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.Repository.DefaultProvision;
using Jube.Test.DefaultTemplates.Provision.Support;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Unit")]
    public sealed class DefaultProvisionConventionTests
    {
        private static string Read(params string[] parts)
        {
            return File.ReadAllText(Path.Combine([DefaultTemplateCatalogue.SolutionRoot(), .. parts]));
        }

        [Fact]
        public void TheProvisionSqlNeverDeletesTruncatesOrDropsAndAlwaysWritesUtc()
        {
            var sql = Read("Jube.Data", "Seeding", "DefaultVisualisationProvision.sql");

            destructiveStatement.IsMatch(sql)
                .Should().BeFalse("provisioning and reset retire rows logically and never remove them");

            nowCall.Count(sql).Should().BeGreaterThan(0);
            nowWithoutUtc.Count(sql)
                .Should().Be(0, "every timestamp is UTC at rest");
        }

        [Fact]
        public void EveryCopyStatementOfTheProvisionSqlFiltersOnTheTenantParameter()
        {
            var sql = Read("Jube.Data", "Seeding", "DefaultVisualisationProvision.sql");

            sql.Should().Contain("p_tenant");
            registryUpdate.Count(sql).Should().BeGreaterThan(0);

            foreach (Match update in registryUpdateStatement.Matches(sql))
            {
                update.Value.Should().MatchRegex("TenantRegistryId|p_tenant|\"Id\" = p_registry",
                    "an update of a registry is bound to the tenant or to an id the tenant selected");
            }
        }

        [Fact]
        public void TheEndpointsMapTheThreeRoutesAndGuardTheTwoPostsWithTheAntiforgeryCheck()
        {
            var text = Read("Jube.App", "Endpoints", "Repository", "DefaultProvisionEndpoints.cs");

            text.Should().Contain("/api/DefaultProvision");
            text.Should().Contain("{areaId:int}");
            text.Should().Contain("Provision").And.Contain("Reset");
            antiforgeryCheck.Count(text).Should().BeGreaterThanOrEqualTo(2);
            text.Should().NotContain("Npgsql").And.Contain("Conflict(");
        }

        [Fact]
        public void TheTemplateRepositoriesOnlyReadAndNeverWriteATemplateTable()
        {
            foreach (var name in new[]
                     {
                         "DefaultVisualisationRegistryRepository", "DefaultVisualisationRegistryParameterRepository",
                         "DefaultVisualisationRegistryDatasourceRepository",
                         "DefaultVisualisationRegistryDatasourceSeriesRepository"
                     })
            {
                var text = Read("Jube.Data", "Repository", $"{name}.cs");

                text.Should().NotContain("InsertAsync").And.NotContain("UpdateAsync").And.NotContain("DeleteAsync");
                text.Should().Contain("GetAsync");
            }
        }

        [Fact]
        public void TheLatchRepositoryTakesTheTenantInEveryPredicate()
        {
            var text = Read("Jube.Data", "Repository", "DefaultProvisionRepository.cs");

            text.Should().Contain("tenantRegistryId");
            tenantPredicate.Count(text).Should().BeGreaterThanOrEqualTo(3);
        }

        [Fact]
        public void EveryAreaHasItsOwnThreeToolsCataloguedWithItsOwnPermissionsAndOnlyTheResetIsDestructive()
        {
            var tools = ServiceToolCatalogue.All
                .Where(t => t.Name.StartsWith("DefaultProvision", StringComparison.Ordinal))
                .ToDictionary(t => t.Name);

            tools.Keys.Should().BeEquivalentTo(
                "DefaultProvisionVisualisationState", "DefaultProvisionVisualisationProvision",
                "DefaultProvisionVisualisationReset", "DefaultProvisionProcessState",
                "DefaultProvisionProcessProvision",
                "DefaultProvisionProcessReset", "DefaultProvisionRoleState", "DefaultProvisionRoleProvision",
                "DefaultProvisionRoleReset", "DefaultProvisionWorkingCalendarState",
                "DefaultProvisionWorkingCalendarProvision", "DefaultProvisionWorkingCalendarReset");

            foreach (var area in new[] { "Visualisation", "Process", "Role", "WorkingCalendar" })
            {
                var state = tools[$"DefaultProvision{area}State"];
                var provision = tools[$"DefaultProvision{area}Provision"];
                var reset = tools[$"DefaultProvision{area}Reset"];
                var provisionPermissions = typeof(DefaultProvisionService).GetProperty($"{area}RequiredPermissions")!
                    .GetValue(null);
                var statePermissions = typeof(DefaultProvisionService).GetProperty($"{area}StateRequiredPermissions")!
                    .GetValue(null);

                state.Kind.Should().Be(Jube.Service.Agent.Models.OperationKind.Read, area);
                state.RequiredPermissions.Should().Equal((IEnumerable<int>)statePermissions!, area);
                provision.RequiredPermissions.Should().Equal((IEnumerable<int>)provisionPermissions!, area);
                reset.RequiredPermissions.Should().Equal((IEnumerable<int>)provisionPermissions!, area);
                provision.RequiredPermissions.Should().ContainSingle(area);
                reset.Destructive.Should().BeTrue(area);
                provision.Destructive.Should().BeFalse(area);
                state.Destructive.Should().BeFalse(area);
            }
        }

        private static readonly Regex destructiveStatement =
            new(@"\b(DELETE\s+FROM|TRUNCATE|DROP\s+(TABLE|SCHEMA|COLUMN))\b", RegexOptions.IgnoreCase);

        private static readonly Regex nowCall = new(@"\bnow\(\)");

        private static readonly Regex nowWithoutUtc =
            new(@"now\(\)(?!\s+at\s+time\s+zone\s+'utc')", RegexOptions.IgnoreCase);

        private static readonly Regex registryUpdate = new(
            """
            UPDATE\s+"VisualisationRegistry(Datasource|Parameter|Role|DatasourceRole|ParameterRole)?"
            """, RegexOptions.IgnoreCase);

        private static readonly Regex registryUpdateStatement =
            new("""UPDATE\s+"VisualisationRegistry"\s+\w+[^;]*;""", RegexOptions.IgnoreCase);

        private static readonly Regex antiforgeryCheck = new("ValidateAntiforgeryForCookieSessions");

        private static readonly Regex tenantPredicate = new("TenantRegistryId == tenantRegistryId");
    }
}