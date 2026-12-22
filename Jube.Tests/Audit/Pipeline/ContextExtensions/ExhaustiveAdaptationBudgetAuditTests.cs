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
using System.Diagnostics;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;

namespace Jube.Test.Audit.Pipeline.ContextExtensions
{
    [Trait("Category", "Unit")]
    public sealed class ExhaustiveAdaptationBudgetAuditTests
    {
        private static long Ticks(double milliseconds)
        {
            return (long)(milliseconds * (Stopwatch.Frequency / 1000.0));
        }

        private static Context WithSetting(string value)
        {
            return new Context
            {
                Environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                {
                    ["ExhaustiveRecallTimeout"] = value
                })
            };
        }

        [Fact]
        public void ADefaultOrUnparsableSettingOrNoEnvironmentGivesTheOneSecondBudget()
        {
            ExhaustiveAdaptationsExtensions
                .ResolveBudgetTicks(new Context { Environment = TestDynamicEnvironment.Create() })
                .Should().Be(Ticks(1000));
            ExhaustiveAdaptationsExtensions.ResolveBudgetTicks(WithSetting("abc")).Should().Be(Ticks(1000));
            ExhaustiveAdaptationsExtensions.ResolveBudgetTicks(new Context()).Should().Be(Ticks(1000));
        }

        [Fact]
        public void APositiveSettingIsTheBudgetInMillisecondsAndZeroOrNegativeMeansUnlimited()
        {
            ExhaustiveAdaptationsExtensions.ResolveBudgetTicks(WithSetting("250")).Should().Be(Ticks(250));
            ExhaustiveAdaptationsExtensions.ResolveBudgetTicks(WithSetting("0")).Should().Be(long.MaxValue);
            ExhaustiveAdaptationsExtensions.ResolveBudgetTicks(WithSetting("-5")).Should().Be(long.MaxValue);
        }
    }
}