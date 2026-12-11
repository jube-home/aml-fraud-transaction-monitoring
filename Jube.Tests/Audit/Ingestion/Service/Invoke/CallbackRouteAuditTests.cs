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
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CallbackRouteAuditTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        private const string Route = "/api/Invoke/EntityAnalysisModel/";

        private int Callback => fixture.Engine.Engine.Context.Counters.HttpCounterCallback;

        private int Timeout => fixture.Engine.Engine.Context.Counters.HttpCounterCallbackTimeout;

        [Fact]
        public async Task ADeliveredCallbackIsDeletedAndCannotBeReadTwiceAsync()
        {
            var scaffold = fixture.Shared;
            var unique = "cb-" + Guid.NewGuid().ToString("N")[..12];
            var (callback, timeout) = (Callback, Timeout);

            var accepted = await fixture.Api.SendAsync("POST", Route + scaffold.ModelGuid + "/Async", scaffold.UserName,
                Payloads.Example().With("TxnId", unique).With("AccountId", unique).ToBytes(), "application/json");
            var token = accepted.String("entityAnalysisModelInstanceEntryGuid");
            var first = await fixture.Api.SendAsync("GET", $"{Route}Callback/{token}?timeout=20", scaffold.UserName);
            var second = await fixture.Api.SendAsync("GET", $"{Route}Callback/{token}?timeout=1", scaffold.UserName);

            first.Status.Should().Be(200);
            first.String("EntityInstanceEntryId").Should().Be(unique);
            second.Status.Should().Be(408);
            second.BodyBytes.Should().BeEmpty();
            (Callback - callback, Timeout - timeout).Should().Be((2, 1));
        }

        [Fact]
        public async Task ACallbackThatArrivesWhileTheCallerWaitsIsDeliveredByteForByteAsync()
        {
            var scaffold = fixture.Shared;
            var guid = Guid.NewGuid();
            var cache = fixture.Engine.CacheService.CacheCallbackPublishSubscribe;
            var timeout = Timeout;
            var payload = """{"a":1}"""u8.ToArray();

            var pending = fixture.Api.SendAsync("GET", $"{Route}Callback/{guid}?timeout=30", scaffold.UserName);
            await Until.TrueAsync(() => cache.Callbacks.ContainsKey(guid), "the caller to be waiting");
            await cache.PublishAsync(payload, guid, scaffold.TenantRegistryId);
            var response = await pending;

            response.Status.Should().Be(200);
            response.ContentType.Should().Be("application/json");
            response.BodyBytes.Should().Equal(payload);
            await Until.TrueAsync(() => !cache.Callbacks.ContainsKey(guid), "the delivered callback to be deleted");
            Timeout.Should().Be(timeout);
        }

        [Theory]
        [InlineData("?timeout=0")]
        [InlineData("?timeout=-5")]
        [InlineData("?timeout=abc")]
        [InlineData("?timeout=1&timeout=99")]
        [InlineData("?timeout=%202")]
        public async Task ACompletedCallbackIsReturnedWhateverTheTimeoutTextAsync(string query)
        {
            var scaffold = fixture.Shared;
            var guid = Guid.NewGuid();
            var payload = """{"a":1}"""u8.ToArray();
            await fixture.Engine.CacheService.CacheCallbackPublishSubscribe.PublishAsync(payload, guid,
                scaffold.TenantRegistryId);

            var response = await fixture.Api.SendAsync("GET", $"{Route}Callback/{guid}{query}", scaffold.UserName);

            response.Status.Should().Be(200);
            response.BodyBytes.Should().Equal(payload);
        }

        [Theory]
        [InlineData("application/xml", "<a/>", "application/xml")]
        [InlineData(null, "{}", "application/json")]
        public async Task ACallbackIsDeliveredWithItsOwnContentTypeOrJsonByDefaultAsync(string published, string body,
            string expected)
        {
            var scaffold = fixture.Shared;
            var guid = Guid.NewGuid();
            var bytes = Encoding.UTF8.GetBytes(body);
            await fixture.Engine.CacheService.CacheCallbackPublishSubscribe.PublishAsync(bytes, guid,
                scaffold.TenantRegistryId, contentType: published);

            var response = await fixture.Api.SendAsync("GET", $"{Route}Callback/{guid}?timeout=5", scaffold.UserName);

            response.Status.Should().Be(200);
            response.ContentType.Should().Be(expected);
            response.BodyBytes.Should().Equal(bytes);
        }
    }
}
