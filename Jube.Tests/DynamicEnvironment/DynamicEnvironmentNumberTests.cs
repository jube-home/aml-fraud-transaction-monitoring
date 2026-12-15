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
using FluentAssertions;
using Jube.DynamicEnvironment;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    public sealed class DynamicEnvironmentNumberTests
    {
        [Fact]
        public void AValidNumberIsReadWithoutAWarn()
        {
            var log = new TestLog();
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                { ["WaitCaseTriage"] = "1234" });

            DynamicEnvironmentNumber.NonNegative(environment, log, "WaitCaseTriage", 600000).Should().Be(1234);

            log.Entries.Should().BeEmpty();
        }

        [Theory]
        [InlineData("ten minutes")]
        [InlineData("-5")]
        [InlineData("1.5")]
        public void ABadNumberFallsBackToTheDefaultWithAWarnNamingTheSetting(string value)
        {
            var log = new TestLog();
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                { ["WaitCaseTriage"] = value });

            DynamicEnvironmentNumber.NonNegative(environment, log, "WaitCaseTriage", 600000).Should().Be(600000);

            log.Entries.Should().ContainSingle(e => e.Level == "WARN" && e.Message.Contains("WaitCaseTriage"));
        }
    }
}