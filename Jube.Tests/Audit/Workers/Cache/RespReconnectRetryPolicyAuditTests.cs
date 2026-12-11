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

using System.Linq;
using FluentAssertions;
using Jube.Cache;
using Jube.Test.Infrastructure;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Audit.Workers.Cache
{
    [Trait("Category", "Unit")]
    public sealed class RespReconnectRetryPolicyAuditTests
    {
        private sealed class Fixed(bool answer) : IReconnectRetryPolicy
        {
            public bool ShouldRetry(long currentRetryCount, int timeElapsedMillisecondsSinceLastRetry)
            {
                return answer;
            }
        }

        [Fact]
        public void ARefusalFromTheInnerPolicyIsPassedOnAndNothingIsLogged()
        {
            var log = new TestLog();

            new RespReconnectRetryPolicy(new Fixed(false), log).ShouldRetry(0, 250).Should().BeFalse();

            log.Entries.Should().BeEmpty();
        }

        [Theory]
        [InlineData(0L, 1)]
        [InlineData(4L, 5)]
        [InlineData(3000000000L, int.MaxValue)]
        public void AnAcceptedRetryIsLoggedOnceWithItsNumberClampedToAnInt(long count, int number)
        {
            var log = new TestLog();

            new RespReconnectRetryPolicy(new Fixed(true), log).ShouldRetry(count, 250).Should().BeTrue();

            log.Entries.Where(e => e.Level == "WARN").Should().ContainSingle().Which.Message.Should()
                .Contain($"reconnect retry {number} after a 250ms");
        }
    }
}
