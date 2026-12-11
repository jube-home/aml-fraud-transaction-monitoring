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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache.Orchestrator.Models;
using Jube.Cache.Orchestrator.Topology;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class RedisPrimaryEndpointResolverTests
    {
        private static readonly RespNodeEndpoint configured = new("localhost", 6379);

        private static RedisPrimaryEndpointResolver Resolver()
        {
            return new RedisPrimaryEndpointResolver([configured], TimeSpan.FromSeconds(5));
        }

        [Fact]
        public async Task ANameThatDiffersOnlyInCaseIsTheConfiguredEndpointAsync()
        {
            var resolved = await Resolver().ResolveAsync(new RespNodeEndpoint("LocalHost", 6379),
                CancellationToken.None);

            resolved.Should().Be(configured);
        }

        [Fact]
        public async Task AnAddressOfAConfiguredNameIsTheConfiguredEndpointAsync()
        {
            var resolved = await Resolver().ResolveAsync(new RespNodeEndpoint("127.0.0.1", 6379),
                CancellationToken.None);

            resolved.Should().Be(configured);
        }

        [Fact]
        public async Task AnEndpointThatMatchesNothingIsReturnedAsReportedAsync()
        {
            var reported = new RespNodeEndpoint("127.0.0.1", 6380);

            var resolved = await Resolver().ResolveAsync(reported, CancellationToken.None);

            resolved.Should().Be(reported);
        }

        [Fact]
        public async Task NoReportedPrimaryResolvesToNothingAsync()
        {
            var resolved = await Resolver().ResolveAsync(null, CancellationToken.None);

            resolved.Should().BeNull();
        }
    }
}
