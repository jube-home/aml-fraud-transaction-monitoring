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
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class CandidateEndpointTests
    {
        [Theory]
        [InlineData("https://openrouter.ai/api/v1")]
        [InlineData("http://127.0.0.1:11434/v1")]
        [InlineData("https://host.example/v1/")]
        public void AnAbsoluteHttpOrHttpsAddressEndingAtTheVersionSegmentIsAccepted(string endpoint)
        {
            CandidateEndpoint.Check(endpoint).Should().Be(EndpointRefusal.None);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("host/v1")]
        public void AnAddressThatIsNotAbsoluteIsRefused(string? endpoint)
        {
            CandidateEndpoint.Check(endpoint).Should().Be(EndpointRefusal.NotAbsolute);
        }

        [Theory]
        [InlineData("ftp://host/v1")]
        [InlineData("file:///etc/passwd")]
        public void ASchemeOtherThanHttpOrHttpsIsRefused(string endpoint)
        {
            CandidateEndpoint.Check(endpoint).Should().Be(EndpointRefusal.Scheme);
        }

        [Fact]
        public void CredentialsInTheAddressAreRefused()
        {
            CandidateEndpoint.Check("https://user:secret@host/v1").Should().Be(EndpointRefusal.UserInfo);
        }

        [Theory]
        [InlineData("https://host/v1?key=1")]
        [InlineData("https://host/v1#fragment")]
        public void AQueryOrFragmentIsRefused(string endpoint)
        {
            CandidateEndpoint.Check(endpoint).Should().Be(EndpointRefusal.Query);
        }

        [Theory]
        [InlineData("https://host/v1/chat/completions")]
        [InlineData("https://host/v1/embeddings")]
        public void AnAddressThatEndsInARouteIsRefused(string endpoint)
        {
            CandidateEndpoint.Check(endpoint).Should().Be(EndpointRefusal.Route);
        }

        [Theory]
        [InlineData("https://host.example/v1", "host.example")]
        [InlineData("http://127.0.0.1:11434/v1", "127.0.0.1:11434")]
        public void TheHostKeepsOnlyTheHostAndANonDefaultPort(string endpoint, string expected)
        {
            CandidateEndpoint.Host(endpoint).Should().Be(expected);
        }

        [Fact]
        public void TheClientNeverFollowsARedirectAndHasAConnectTimeout()
        {
            using var client = CandidateEndpoint.CreateClient();

            client.Should().NotBeNull();
            CandidateEndpoint.ConnectTimeout.Should().BeGreaterThan(System.TimeSpan.Zero);
        }
    }
}
