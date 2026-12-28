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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.RespSentinel;
using Xunit;

namespace Jube.Test.Service.RespSentinel
{
    [Trait("Category", "Unit")]
    public sealed class RespSentinelClientTests
    {
        [Theory]
        [InlineData("localhost:6379")]
        [InlineData("localhost:6379,defaultDatabase=1,ssl=false")]
        public async Task AConnectionStringWithNoServiceNameIsReportedAsNotConfiguredAndEveryOperationAnswersEmptyAsync(
            string connectionString)
        {
            using var client = new RespSentinelClient(connectionString);

            (await client.GetClusterStatusNowAsync()).Should().BeEmpty();
            client.LastError.Should().Contain("ServiceName");

            (await client.CheckQuorumAsync("mymaster")).Should().BeNull();
            (await client.GetMasterAddressAsync("mymaster")).Should().BeNull();
            (await client.FailoverAsync("mymaster")).Should().BeFalse();
            (await client.ResetAsync("*")).Should().Be(0);
            client.LastError.Should().Contain("ServiceName");
        }

        [Fact]
        public async Task AConnectionStringThatCannotBeParsedIsReportedInLastErrorAndNeverThrownAsync()
        {
            using var client = new RespSentinelClient("localhost:notaport,serviceName=mymaster");

            (await client.GetClusterStatusNowAsync()).Should().BeEmpty();
            (await client.FailoverAsync("mymaster")).Should().BeFalse();

            client.LastError.Should().NotBeNullOrWhiteSpace();
        }

        [Fact]
        public void ANewClientHasNoErrorAndDisposingItBeforeAnyConnectionIsSafe()
        {
            var client = new RespSentinelClient("localhost:6379");

            client.LastError.Should().BeNull();

            // codeql[cs/dispose-not-called-on-throw]
            client.Dispose();
            // codeql[cs/dispose-not-called-on-throw]
            client.Dispose();
        }
    }
}