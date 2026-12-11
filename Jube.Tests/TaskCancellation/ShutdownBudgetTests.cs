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
using System.Collections.Generic;
using FluentAssertions;
using Jube.App;
using Jube.TaskCancellation.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.TaskCancellation
{
    [Trait("Category", "Unit")]
    public sealed class ShutdownBudgetTests
    {
        [Fact]
        public void TheDefaultBudgetAndDisposalFitInsideTheKubernetesGracePeriod()
        {
            var budget = Startup.ShutdownBudgetFor(TestDynamicEnvironment.Create(), TestLog.NoOp);

            budget.Total.Should().Be(TimeSpan.FromSeconds(45));
            budget.EarlySignal.Should().Be(TimeSpan.FromSeconds(5));
            budget.HostStop.Should().Be(TimeSpan.FromSeconds(28));
            budget.Requests.Should().Be(TimeSpan.FromSeconds(30));
            (budget.Total + ShutdownBudget.Disposal).Should().BeLessThan(TimeSpan.FromSeconds(60));
        }

        [Fact]
        public void AShortBudgetStillLeavesTimeForEveryPhaseInOrder()
        {
            var budget = new ShutdownBudget(TimeSpan.FromSeconds(9));

            budget.EarlySignal.Should().BeLessThan(budget.HostStop);
            budget.HostStop.Should().BeLessThan(budget.Requests);
            budget.Requests.Should().Be(TimeSpan.FromSeconds(6));
        }

        [Theory]
        [InlineData("20", 20)]
        [InlineData("not a number", 45)]
        public void TheBudgetIsReadFromShutdownBudgetSeconds(string value, int seconds)
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ShutdownBudgetSeconds"] = value
            });

            Startup.ShutdownBudgetFor(environment, TestLog.NoOp).Total.Should().Be(TimeSpan.FromSeconds(seconds));
        }
    }
}
