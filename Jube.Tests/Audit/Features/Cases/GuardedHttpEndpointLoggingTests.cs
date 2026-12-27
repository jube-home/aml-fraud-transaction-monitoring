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
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Case.Outbound;
using Jube.Test.Case.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Features.Cases
{
    [Trait("Category", "Unit")]
    public sealed class GuardedHttpEndpointLoggingTests
    {
        private static readonly IPAddress[] loopback = [IPAddress.Loopback];

        private static GuardedHttpEndpoint AllowLoopback =>
            new(new OutboundHostPolicy(null, ["127.0.0.0/8"]), new StubHostResolver(_ => loopback));

        private static int ClosedPort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();

            return port;
        }

        [Fact]
        public async Task AFailedGetNeverLogsTheQueryStringSecretAtAnyLevelAsync()
        {
            var log = new TestLog();

            var result = await AllowLoopback.GetAsync($"http://127.0.0.1:{ClosedPort()}/hook?token=SECRET-TOKEN-123",
                log);

            result.Ok.Should().BeFalse();
            log.Entries.Should().NotBeEmpty();
            log.Entries.Should().NotContain(e => e.Message.Contains("SECRET-TOKEN-123")
                                                 || (e.Exception != null &&
                                                     e.Exception.ToString().Contains("SECRET-TOKEN-123")));
        }

        [Fact]
        public async Task AFailedPostNeverLogsThePayloadAndReportsTheStatusAsync()
        {
            await using var listener = new LoopbackListener(_ => (500, null));
            var log = new TestLog();

            var result = await AllowLoopback.PostAsync($"http://127.0.0.1:{listener.Port}/hook",
                "{\"pan\":\"4111111111111111\"}", log);

            result.Ok.Should().BeFalse();
            result.Status.Should().Be(500);
            log.Entries.Should().NotContain(e => e.Message.Contains("4111111111111111"));
            log.Entries.Select(s => s.Level).Should().NotBeEmpty();
        }
    }
}