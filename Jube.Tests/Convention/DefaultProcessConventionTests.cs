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

using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Data.Repository;
using Jube.Service.Process;
using Jube.Service.Process.Library;
using Jube.Test.DefaultTemplates.Provision.Support;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Unit")]
    public sealed class DefaultProcessConventionTests
    {
        private static string Read(params string[] parts)
        {
            return File.ReadAllText(Path.Combine([DefaultTemplateCatalogue.SolutionRoot(), .. parts]));
        }

        [Fact]
        public void TheProcessProvisionSqlNeverDeletesTruncatesOrDropsAndAlwaysWritesUtc()
        {
            var sql = Read("Jube.Data", "Seeding", "DefaultProcessProvision.sql");

            Regex.IsMatch(sql, @"\b(DELETE\s+FROM|TRUNCATE|DROP\s+(TABLE|SCHEMA|COLUMN)|EXECUTE)\b",
                    RegexOptions.IgnoreCase)
                .Should().BeFalse("provisioning and reset never remove a row and never run dynamic SQL");
            Regex.Count(sql, @"\bnow\(\)").Should().BeGreaterThan(0);
            Regex.Count(sql, @"now\(\)(?!\s+at\s+time\s+zone\s+'utc')", RegexOptions.IgnoreCase).Should().Be(0);
        }

        [Fact]
        public void EveryWriteToATenantTableInTheProcessProvisionSqlIsBoundToTheTenantParameter()
        {
            var sql = Read("Jube.Data", "Seeding", "DefaultProcessProvision.sql");

            foreach (Match update in Regex.Matches(sql, """UPDATE\s+"ProcessDefinition"\s+SET[^;]*;""",
                         RegexOptions.IgnoreCase))
            {
                update.Value.Should().Contain("\"TenantRegistryId\" = p_tenant");
            }

            Regex.Matches(sql, """UPDATE\s+"ProcessDefinitionVersion"\s+SET[^;]*;""", RegexOptions.IgnoreCase)
                .Should().OnlyContain(o => o.Value.Contains("\"ProcessDefinitionId\" = d.\"Id\""));
        }

        [Fact]
        public void TheOwnershipTextTheSqlMatchesOnIsTheTextTheInstallerAndTheCatalogueWrite()
        {
            var sql = Read("Jube.Data", "Seeding", "DefaultProcessProvision.sql");

            sql.Should().Contain("'" + ProcessLibraryInstaller.InstalledReasonPrefix + "'");
            sql.Should().Contain("'" + ProcessLibraryInstaller.InstalledReasonPrefix + " '");
            sql.Should().Contain("'" + ProcessCatalogueReconciler.GuardRefusalReasonPrefix + "'");
            sql.Should().Contain("'" + ProcessCatalogueReconciler.HashMismatchReason + "'");
            sql.Should().Contain("'" + ProcessLibraryInstaller.Installer + "'");
        }

        [Fact]
        public void TheProcessTemplateRepositoryOnlyReads()
        {
            typeof(DefaultProcessDefinitionRepository)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Select(s => s.Name).Should().Equal("GetAsync");
        }

        [Fact]
        public void TheSeedCallsTheProvisionFunctionWithTheTenantOfTheExampleModelAndTakesTheLatchInTheSameUnit()
        {
            var seed = Read("Jube.Migrations", "Branches", "VueVapor", "Seeds", "ProvisionDefaultProcesses.sql");

            seed.Should().Contain("pg_temp.default_process_provision(v_tenant");
            seed.Should().Contain("\"DefaultProvision\"");
            seed.Should().Contain("seed_done('jube-seed:Seed:ProvisionDefaultProcesses')");
            seed.Should().NotContain("DELETE FROM");
        }

        [Fact]
        public void TheInstallerNoLongerLoopsATenantWithoutTheLatchIntoInstalling()
        {
            var text = Read("Jube.Service", "Process", "Library", "ProcessLibraryInstaller.cs");
            var install = text[text.IndexOf("public async Task<int> InstallAsync", System.StringComparison.Ordinal)..];

            install = install[
                ..install.IndexOf("public async Task<int> UpgradeTenantAsync", System.StringComparison.Ordinal)];

            install.Should().Contain("DefaultArea.Process").And.Contain("continue;");
            install.Should().NotContain("InstallTenantAsync(");
        }
    }
}