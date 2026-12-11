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

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.CLI.Upgrade;
using Jube.Migrations.Upgrade;
using Jube.Migrations.Upgrade.Exceptions;
using Jube.Migrations.Upgrade.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Migrations.Upgrade
{
    [Trait("Category", "Unit")]
    public sealed class UpgradePreflightTests
    {
        [Fact]
        public async Task ARefusedPreflightStopsTheMigratingNodeAsync()
        {
            var log = new TestLog();
            var preflight = new UpgradePreflight(new FixedUpgradePreflightProbe(new UpgradePreflightProbeResult
            {
                ServerVersionNum = 150008,
                ServerVersion = "15.8",
                AvailableExtensions = UpgradePreflightEvaluator.RequiredExtensions
            }));

            var run = () => preflight.EnsureAsync(log, CancellationToken.None);

            (await run.Should().ThrowAsync<UpgradePreflightRefusedException>())
                .Which.Refusals.Should().ContainSingle().Which.Should().Contain("PostgreSQL 15.8");
            log.Entries.Should().Contain(e => e.Level == "ERROR");
        }

        [Fact]
        public async Task APassingPreflightReturnsItsNoticesAsync()
        {
            var preflight = new UpgradePreflight(new FixedUpgradePreflightProbe(new UpgradePreflightProbeResult
            {
                ServerVersionNum = 160004,
                AvailableExtensions = UpgradePreflightEvaluator.RequiredExtensions
            }));

            var report = await preflight.EnsureAsync(TestLog.NoOp, CancellationToken.None);

            report.Refused.Should().BeFalse();
            report.Notices.Should().NotBeEmpty();
        }

        [Fact]
        public async Task TheCommandLineVerbNeedsAConnectionStringAsync()
        {
            await using var output = new StringWriter();

            var exit = await UpgradePreflightCommand.ExecuteAsync(["-upf"], output, CancellationToken.None);

            exit.Should().Be(2);
            output.ToString().Should().Contain("-cs");
            UpgradePreflightCommand.IsUpgradePreflightFunction("-upf").Should().BeTrue();
            UpgradePreflightCommand.IsUpgradePreflightFunction(null).Should().BeFalse();
        }
    }
}
