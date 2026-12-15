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

using FluentAssertions;
using Xunit;

namespace Jube.Test.Audit.Platform.Startup
{
    [Trait("Category", "Unit")]
    public sealed class ProgramConnectionLimitAuditTests
    {
        [Theory]
        [InlineData(null, 10000L)]
        [InlineData("", 10000L)]
        [InlineData("  ", 10000L)]
        [InlineData("abc", 10000L)]
        [InlineData("500", 500L)]
        [InlineData("0", null)]
        [InlineData("-1", null)]
        public void TheLimitFallsBackToTenThousandOnJunkAndMeansUnlimitedForZeroOrNegative(string? value,
            long? expected)
        {
            Jube.App.Program.ParseConnectionLimit(value!).Should().Be(expected);
        }
    }
}