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

using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Data.Reporting;
using Jube.Migrations.Branches.ExecutiveDashboards;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class RestoreSeededDatasourcesRewrittenForRowSecurityTests
    {
        private static string Parsable(string command)
        {
            return Regex.Replace(command, "@[A-Za-z_][A-Za-z0-9_]*", "1");
        }

        [Fact]
        public void ItRestoresFourteenDatasourcesEachNamedByRegistryAndDatasourceOnce()
        {
            RestoreSeededDatasourcesRewrittenForRowSecurity.Restorations.Should().HaveCount(14);
            RestoreSeededDatasourcesRewrittenForRowSecurity.Restorations
                .Select(r => (r.Registry, r.Datasource)).Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void TheStatementOnlyRestoresADatasourceStillAsTheWorkaroundLeftItAndNeverTheOriginalText()
        {
            foreach (var restoration in RestoreSeededDatasourcesRewrittenForRowSecurity.Restorations)
            {
                var sql = RestoreSeededDatasourcesRewrittenForRowSecurity.BuildSql(restoration);

                sql.Should().Contain("coalesce(d.\"Version\", 1) = 1");
                sql.Should().Contain("d.\"UpdatedUser\" IS NULL");
                sql.Should().Contain("position('MATERIALIZED' IN d.\"Command\") > 0");
                sql.Should().Contain("r.\"Name\" = '" + restoration.Registry.Replace("'", "''") + "'");
                sql.Should().Contain("d.\"Name\" = '" + restoration.Datasource.Replace("'", "''") + "'");
                restoration.Original.Should().NotContain("MATERIALIZED",
                    "the original seed text must not be the workaround, so a re run changes nothing");
            }
        }

        [Fact]
        public void EveryOriginalIsParsableSelectOnlySql()
        {
            foreach (var restoration in RestoreSeededDatasourcesRewrittenForRowSecurity.Restorations)
            {
                var act = () => PostgresSqlValidator.CollectTableReferences(Parsable(restoration.Original));

                act.Should().NotThrow($"{restoration.Registry} / {restoration.Datasource} must stay valid SELECT SQL");
            }
        }
    }
}
