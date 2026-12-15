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
using Jube.App.Code;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Platform.Code
{
    [Trait("Category", "Unit")]
    public sealed class AbsoluteSessionLifetimeAuditTests
    {
        private static Jube.DynamicEnvironment.DynamicEnvironment Environment(string interval, string value)
        {
            return TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["SessionAbsoluteLifetimeInterval"] = interval,
                ["SessionAbsoluteLifetimeIntervalValue"] = value
            });
        }

        public static IEnumerable<object?[]> Lifetimes()
        {
            yield return ["n", "720", TimeSpan.FromHours(12)];
            yield return ["s", "30", TimeSpan.FromSeconds(30)];
            yield return ["h", "2", TimeSpan.FromHours(2)];
            yield return ["d", "1", TimeSpan.FromDays(1)];
            yield return ["x", "3", TimeSpan.FromDays(3)];
            yield return ["n", "0", null];
            yield return ["n", "-5", null];
            yield return ["n", "abc", TimeSpan.FromHours(12)];
        }

        [Theory]
        [MemberData(nameof(Lifetimes))]
        public void TheLifetimeIsReadFromTheIntervalAndValueSettings(string interval, string value,
            TimeSpan? expected)
        {
            AbsoluteSessionLifetime.From(Environment(interval, value)).Should().Be(expected);
        }

        [Fact]
        public void ASessionIsExpiredOnlyStrictlyAfterItsLifetime()
        {
            var environment = Environment("s", "60");
            const long start = 1_700_000_000_000;

            AbsoluteSessionLifetime.IsExpired(environment, start.ToString(),
                DateTimeOffset.FromUnixTimeMilliseconds(start + 60_000)).Should().BeFalse();

            AbsoluteSessionLifetime.IsExpired(environment, start.ToString(),
                DateTimeOffset.FromUnixTimeMilliseconds(start + 60_001)).Should().BeTrue();
        }

        [Fact]
        public void AnUnparsableSessionStartNeverExpires()
        {
            AbsoluteSessionLifetime.IsExpired(Environment("s", "60"), "abc", DateTimeOffset.UtcNow)
                .Should().BeFalse();
        }

        [Fact]
        public void ADisabledLifetimeNeverExpiresASession()
        {
            AbsoluteSessionLifetime.IsExpired(Environment("s", "0"), "1700000000000",
                    DateTimeOffset.FromUnixTimeMilliseconds(1_700_000_000_000 + 365L * 24 * 3600 * 1000))
                .Should().BeFalse();
        }
    }
}