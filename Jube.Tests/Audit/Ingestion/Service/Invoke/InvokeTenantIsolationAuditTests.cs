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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeTenantIsolationAuditTests(ModelScaffoldFixture fixture, DatabaseFixture database)
        : IClassFixture<ModelScaffoldFixture>
    {
        private const string Route = "/api/Invoke/";
        private const string Sanction = "Sanction?multiPartString=Robert&distance=1";

        public static TheoryData<string, string, string, int> Matrix => new()
        {
            { "POST", "EntityAnalysisModel/{0}", "none", 401 },
            { "POST", "EntityAnalysisModel/{0}/Async", "none", 401 },
            { "POST", "Queue/EntityAnalysisModel/{0}", "none", 401 },
            { "PUT", "Archive/Tag", "none", 401 },
            { "GET", Sanction, "none", 401 },
            { "POST", "EntityAnalysisModel/{0}", "granted", 200 },
            { "POST", "EntityAnalysisModel/{0}/Async", "granted", 200 },
            { "POST", "Queue/EntityAnalysisModel/{0}", "granted", 202 },
            { "PUT", "Archive/Tag", "granted", 200 },
            { "GET", Sanction, "granted", 200 },
            { "POST", "EntityAnalysisModel/{0}", "sameTenantUngranted", 403 },
            { "POST", "EntityAnalysisModel/{0}/Async", "sameTenantUngranted", 403 },
            { "POST", "Queue/EntityAnalysisModel/{0}", "sameTenantUngranted", 403 },
            { "GET", Sanction, "sameTenantUngranted", 403 },
            { "PUT", "Archive/Tag", "sameTenantUngranted", 200 },
            { "POST", "EntityAnalysisModel/{0}", "otherTenant", 403 },
            { "POST", "EntityAnalysisModel/{0}/Async", "otherTenant", 403 },
            { "POST", "Queue/EntityAnalysisModel/{0}", "otherTenant", 403 },
            { "GET", Sanction, "otherTenant", 403 },
            { "PUT", "Archive/Tag", "otherTenant", 200 }
        };

        [Theory]
        [MemberData(nameof(Matrix))]
        public async Task EveryRouteAnswersEachPrincipalWithItsOwnStatusAndRefusalsHaveEmptyBodiesAsync(string method,
            string path, string principal, int expected)
        {
            var scaffold = fixture.Shared;
            await PermissionGrant.GrantAsync(database, scaffold, 29);
            var user = principal switch
            {
                "none" => null,
                "granted" => scaffold.UserName,
                "sameTenantUngranted" => scaffold.OtherUserName,
                _ => (await fixture.CreateIsolatedAsync()).UserName
            };
            var unique = "iso-" + Guid.NewGuid().ToString("N")[..12];
            var body = path == "Archive/Tag"
                ? [.. "{}"u8]
                : method == "GET"
                    ? null
                    : Payloads.Example().With("TxnId", unique).With("AccountId", unique).ToBytes();

            var response = await fixture.Api.SendAsync(method, Route + string.Format(path, scaffold.ModelGuid), user,
                body, body == null ? null : "application/json");

            response.Status.Should().Be(expected);

            if (expected is 401 or 403)
            {
                response.BodyBytes.Should().BeEmpty();
            }
        }

        [Theory]
        [InlineData("otherTenant")]
        [InlineData("sameTenantUngranted")]
        public async Task TheQueueRouteRefusesAnUnpermittedCallerBeforeItReadsTheBodyAsync(string principal)
        {
            var scaffold = fixture.Shared;
            var user = principal == "sameTenantUngranted"
                ? scaffold.OtherUserName
                : (await fixture.CreateIsolatedAsync()).UserName;

            var empty = await fixture.Api.SendAsync("POST", $"{Route}Queue/EntityAnalysisModel/{scaffold.ModelGuid}",
                user, [], "application/json");
            var notJson = await fixture.Api.SendAsync("POST",
                $"{Route}Queue/EntityAnalysisModel/{scaffold.ModelGuid}", user, [.. "<x/>"u8],
                "text/plain");

            empty.Status.Should().Be(403);
            empty.BodyBytes.Should().BeEmpty();
            notJson.Status.Should().Be(403);
            notJson.BodyBytes.Should().BeEmpty();
        }

        [Fact]
        public async Task TheBatchRouteAnswersAnUnknownInstanceBeforeItLooksAtTheMediaTypeAsync()
        {
            var response = await fixture.Api.SendAsync("POST",
                $"{Route}ExhaustiveSearchInstance/{Guid.NewGuid()}/Batch",
                fixture.Shared.UserName, Payloads.Example().ToBytes(), "application/json");

            response.Status.Should().Be(404);
            response.BodyBytes.Should().BeEmpty();
        }

        [Fact]
        public async Task ACallbackIsScopedByTenantSoAForeignCallerCannotReadOrConsumeItAsync()
        {
            var scaffold = fixture.Shared;
            var other = await fixture.CreateIsolatedAsync();
            var guid = Guid.NewGuid();
            var payload = """{"a":1}"""u8.ToArray();
            var cache = fixture.Engine.CacheService.CacheCallbackPublishSubscribe;
            var timeouts = fixture.Engine.Engine.Context.Counters.HttpCounterCallbackTimeout;
            await cache.PublishAsync(payload, guid, scaffold.TenantRegistryId);

            var foreign = await fixture.Api.SendAsync("GET", $"{Route}EntityAnalysisModel/Callback/{guid}?timeout=0",
                other.UserName);
            var owner = await fixture.Api.SendAsync("GET", $"{Route}EntityAnalysisModel/Callback/{guid}?timeout=5",
                scaffold.UserName);

            foreign.Status.Should().Be(408);
            foreign.BodyBytes.Should().BeEmpty();
            fixture.Engine.Engine.Context.Counters.HttpCounterCallbackTimeout.Should().Be(timeouts + 1);

            owner.Status.Should().Be(200);
            owner.BodyBytes.Should().Equal(payload);
        }
    }
}