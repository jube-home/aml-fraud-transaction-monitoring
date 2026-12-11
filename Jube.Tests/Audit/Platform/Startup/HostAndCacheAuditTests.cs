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
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Audit.Platform.Startup
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class HostAndCacheAuditTests(DatabaseFixture fixture)
    {
        private static async Task<HttpResponseMessage> GetWithHostAsync(PenTestHost host, string path,
            string hostHeader)
        {
            using var client = new HttpClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(host.BaseAddress, path));
            request.Headers.Host = hostHeader;

            return await client.SendAsync(request);
        }

        private static async Task<HttpResponseMessage> PostWithRawHostAsync(PenTestHost host, string hostHeader)
        {
            using var client = new HttpClient();
            using var request = new HttpRequestMessage(HttpMethod.Post,
                new Uri(host.BaseAddress, "/api/Authentication/WirePasswordHash"));
            request.Headers.TryAddWithoutValidation("Host", hostHeader).Should().BeTrue();
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

            return await client.SendAsync(request);
        }

        [Theory]
        [InlineData("evil.example")]
        [InlineData("zqxwvbnm")]
        [InlineData("localhost.evil.example")]
        [InlineData("127.0.0.2")]
        public async Task AHostTheDeploymentDoesNotNameIsRefusedWithBadRequestBeforeAnythingRunsAsync(string name)
        {
            var host = await PenTestHost.GetAsync(fixture);

            foreach (var path in new[] { "/api/Me", "/", "/cases" })
            {
                using var response = await GetWithHostAsync(host, path, $"{name}:{host.BaseAddress.Port}");

                response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
                (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
            }
        }

        [Theory]
        [InlineData("' AND '1'='1", "' AND '1'='2")]
        [InlineData("\" AND \"1\"=\"1", "\" AND \"1\"=\"2")]
        [InlineData(" AND 1=1", " AND 1=2")]
        [InlineData(" AND 1=1 -- ", " AND 1=2 -- ")]
        [InlineData("' OR '1'='1", "' OR '1'='2")]
        public async Task ABooleanConditionInTheHostGetsTheSameEmptyRefusalWhetherTrueOrFalseAsync(string truth,
            string falsehood)
        {
            var host = await PenTestHost.GetAsync(fixture);
            var hostName = $"localhost:{host.BaseAddress.Port}";

            using var whenTrue = await PostWithRawHostAsync(host, hostName + truth);
            using var whenFalse = await PostWithRawHostAsync(host, hostName + falsehood);

            whenTrue.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            whenFalse.StatusCode.Should().Be(whenTrue.StatusCode);
            (await whenTrue.Content.ReadAsStringAsync()).Should().BeEmpty();
            (await whenFalse.Content.ReadAsStringAsync()).Should().BeEmpty();
        }

        [Theory]
        [InlineData("localhost")]
        [InlineData("127.0.0.1")]
        [InlineData("[::1]")]
        public async Task TheMachinesOwnNamesAreAnsweredOnAnyPortAsync(string name)
        {
            var host = await PenTestHost.GetAsync(fixture);

            using var response = await GetWithHostAsync(host, "/api/Me", $"{name}:{host.BaseAddress.Port}");

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task AnApiAnswerIsNeverStorableWhetherRefusedOrServedAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);

            var refused = await host.As(PenTestUser.Anonymous).GetAsync("/api/Me");
            var served = await host.As(PenTestUser.WithPermission).GetAsync("/api/Me");
            var missing = await host.As(PenTestUser.WithPermission).GetAsync("/api/Me/test.css");

            refused.Status.Should().Be(401);
            served.Status.Should().Be(200);
            missing.Status.Should().Be(404);

            foreach (var response in new[] { refused, served, missing })
            {
                response.Header("Cache-Control").Should().Be("no-store");
            }
        }
    }
}
