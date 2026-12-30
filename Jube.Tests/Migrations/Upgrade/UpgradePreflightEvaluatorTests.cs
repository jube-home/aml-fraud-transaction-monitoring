/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FluentAssertions;
using Jube.Migrations.Upgrade;
using Jube.Migrations.Upgrade.Models;
using Xunit;

namespace Jube.Test.Migrations.Upgrade
{
    [Trait("Category", "Unit")]
    public sealed class UpgradePreflightEvaluatorTests
    {
        private static UpgradePreflightProbeResult Healthy(int serverVersionNum = 160004,
            IReadOnlyCollection<string>? extensions = null, bool versionOne = true,
            IReadOnlyDictionary<int, string>? taken = null)
        {
            return new UpgradePreflightProbeResult
            {
                ServerVersionNum = serverVersionNum,
                ServerVersion = serverVersionNum.ToString(CultureInfo.InvariantCulture),
                AvailableExtensions = extensions ?? ["plpgsql", "pg_stat_statements", "vector", "pg_trgm"],
                VersionOneDatabase = versionOne,
                TakenPermissions = taken ?? new Dictionary<int, string>()
            };
        }

        [Fact]
        public void AHealthyVersionOneDatabaseIsNotRefused()
        {
            var report = UpgradePreflightEvaluator.Evaluate(Healthy());

            report.Refused.Should().BeFalse();
            report.Notices.Should().Contain(n => n.Contains("version 1 database"));
        }

        [Theory]
        [InlineData(150008, true)]
        [InlineData(159999, true)]
        [InlineData(160000, false)]
        [InlineData(170002, false)]
        public void AServerBelowPostgres16IsRefused(int serverVersionNum, bool refused)
        {
            var report = UpgradePreflightEvaluator.Evaluate(Healthy(serverVersionNum));

            report.Refused.Should().Be(refused);

            if (refused)
            {
                report.Refusals.Should().ContainSingle().Which.Should().Contain("below 16");
            }
        }

        [Theory]
        [InlineData("pg_stat_statements")]
        [InlineData("vector")]
        [InlineData("pg_trgm")]
        public void AMissingExtensionIsRefused(string missing)
        {
            var available = new List<string> { "pg_stat_statements", "vector", "pg_trgm" };
            available.Remove(missing);

            var report = UpgradePreflightEvaluator.Evaluate(Healthy(extensions: available));

            report.Refusals.Should().ContainSingle().Which.Should().Contain(missing);
        }

        [Fact]
        public void APermissionIdTakenUnderAnotherNameIsRefused()
        {
            var report = UpgradePreflightEvaluator.Evaluate(Healthy(taken: new Dictionary<int, string>
            {
                [72] = "Client Own Permission"
            }));

            report.Refusals.Should().ContainSingle().Which.Should()
                .Contain("PermissionSpecification 72").And.Contain("Client Own Permission").And.Contain("View Svirfd");
        }

        [Fact]
        public void APermissionIdTakenUnderTheSameNameIsRefusedBecauseTheInsertWouldCollide()
        {
            var report = UpgradePreflightEvaluator.Evaluate(Healthy(taken: new Dictionary<int, string>
            {
                [49] = "View Graph"
            }));

            report.Refusals.Should().ContainSingle().Which.Should().Contain("PermissionSpecification 49");
        }

        [Fact]
        public void TakenPermissionIdsAreNotCheckedOnceVersionTwoHasRun()
        {
            var report = UpgradePreflightEvaluator.Evaluate(Healthy(versionOne: false,
                taken: new Dictionary<int, string> { [49] = "View Graph" }));

            report.Refused.Should().BeFalse();
        }

        [Fact]
        public void TheExpectedPermissionsAreExactlyTheIdsTheMigrationInserts()
        {
            var expected = Enumerable.Range(49, 3).Concat(Enumerable.Range(67, 31)).ToList();

            UpgradePreflightEvaluator.ExpectedPermissions.Keys.Order().Should().Equal(expected);
            UpgradePreflightEvaluator.ExpectedPermissions[73].Should().Be("Trigger Reprocessing Run");
            UpgradePreflightEvaluator.ExpectedPermissions[96].Should().Be("Provision Default Working Calendar");
            UpgradePreflightEvaluator.ExpectedPermissions[97].Should().Be("Send Model Test Request");
        }

        [Fact]
        public void TheInformationIsPrintedWithoutRefusing()
        {
            var probe = new UpgradePreflightProbeResult
            {
                ServerVersionNum = 160004,
                AvailableExtensions = [.. UpgradePreflightEvaluator.RequiredExtensions],
                VersionOneDatabase = true,
                RowCounts =
                    [new KeyValuePair<string, long>("Archive", 1200), new KeyValuePair<string, long>("Case", 3)],
                FractionalElevationRules = 2,
                NotifyingRules = 4,
                CaseWorkflowForms = 1,
                CaseWorkflowDisplays = 5,
                CaseWorkflowXPaths = 7,
                CaseWorkflowsKeyedOffArchiveKey = [3, 9],
                DatasourcesNamingRenamedTables = [11],
                RuleScriptsNotCompiling =
                    ["EntityAnalysisModelActivationRule \"Collides\" of model 2: 'Graph' is already declared"],
                Skipped = ["CaseFile"]
            };

            var report = UpgradePreflightEvaluator.Evaluate(probe);

            report.Refused.Should().BeFalse();
            report.Notices.Should().Contain(n => n.Contains("Archive 1,200") && n.Contains("Case 3"));
            report.Notices.Should()
                .Contain(n => n.StartsWith("2 activation rules have a fractional response elevation"));
            report.Notices.Should().Contain(n => n.StartsWith("4 activation rules send a notification"));
            report.Notices.Should().Contain(n => n.StartsWith("1 case workflow forms and 5 case workflow displays"));
            report.Notices.Should().Contain(n => n.StartsWith("7 case workflow XPath rows"));
            report.Notices.Should().Contain(n => n.StartsWith("2 case workflows") && n.EndsWith("3, 9."));
            report.Notices.Should().Contain(n => n.StartsWith("1 visualisation datasources") && n.EndsWith("11."));
            report.Notices.Should().Contain(n =>
                n.StartsWith("1 rule scripts do not compile with the version 2 rule wrapper")
                && n.Contains("\"Collides\" of model 2"));
            report.Notices.Should().Contain(n => n.Contains("Not checked") && n.Contains("CaseFile"));
        }
    }
}