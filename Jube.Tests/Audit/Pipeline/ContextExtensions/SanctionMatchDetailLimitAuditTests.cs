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
using System.Reflection;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;

namespace Jube.Test.Audit.Pipeline.ContextExtensions
{
    [Trait("Category", "Unit")]
    public sealed class SanctionMatchDetailLimitAuditTests
    {
        private static int Maximum(Context context)
        {
            var method = typeof(SanctionsExtensions).GetMethod("MatchDetailMaximum",
                BindingFlags.NonPublic | BindingFlags.Static)!;

            return (int)method.Invoke(null, [context])!;
        }

        [Theory]
        [InlineData("-1", 0)]
        [InlineData("0", 0)]
        [InlineData("5", 5)]
        [InlineData("50", 50)]
        [InlineData("51", 50)]
        [InlineData("abc", 5)]
        public void TheMatchDetailMaximumIsClampedToZeroToFiftyAndFallsBackToFiveWhenUnparsable(string setting,
            int expected)
        {
            var context = new Context
            {
                Environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                {
                    ["SanctionMatchDetailMaximum"] = setting
                })
            };

            Maximum(context).Should().Be(expected);
        }

        [Fact]
        public void WithNoEnvironmentTheMatchDetailMaximumIsFive()
        {
            Maximum(new Context()).Should().Be(5);
        }
    }
}
