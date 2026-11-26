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
using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache.Resp;
using Jube.Test.Infrastructure;
using Xunit;
using CallbackDto = Jube.Cache.Resp.Callback.Callback;

namespace Jube.Test.Cache.Resp
{
    [Trait("Category", "Unit")]
    [Collection("JubeCache")]
    public sealed class CacheCallbackContentTypeTests
    {
        private static readonly string hostName = Dns.GetHostName();

        private static (CacheCallbackPublishSubscribe Instance, ConcurrentDictionary<Guid, TaskCompletionSource<CallbackDto>> Callbacks,
            FakeHybridResilientRespDatabase Fake) NewContext()
        {
            var callbacks = new ConcurrentDictionary<Guid, TaskCompletionSource<CallbackDto>>();
            var fake = new FakeHybridResilientRespDatabase();

            return (new CacheCallbackPublishSubscribe(callbacks, new TestLog(), "my-instance", fake), callbacks, fake);
        }

        private static Task<CallbackDto> TakenAsync(ConcurrentDictionary<Guid, TaskCompletionSource<CallbackDto>> callbacks, Guid guid)
        {
#pragma warning disable VSTHRD003
            return callbacks[guid].Task;
#pragma warning restore VSTHRD003
        }

        [Fact]
        public void ACallbackIsJsonByDefault()
        {
            new CallbackDto().ContentType.Should().Be("application/json");
        }

        [Fact]
        public async Task APublishWithNoContentTypeKeepsTheOriginalChannelShapeAndJsonAsync()
        {
            var (instance, callbacks, fake) = NewContext();
            var guid = Guid.NewGuid();

            await instance.PublishAsync(Encoding.UTF8.GetBytes("{}"), guid, 7);

            fake.PublishedMessages.Should().ContainSingle().Subject.Channel.ToString().Should()
                .Be($"CallbackSet:{hostName}:my-instance:{guid:N}:7");
            (await TakenAsync(callbacks, guid)).ContentType.Should().Be("application/json");
        }

        [Fact]
        public async Task AnExplicitJsonContentTypeAlsoKeepsTheOriginalChannelShapeAsync()
        {
            var (instance, _, fake) = NewContext();
            var guid = Guid.NewGuid();

            await instance.PublishAsync(Encoding.UTF8.GetBytes("{}"), guid, 7, contentType: "application/json");

            fake.PublishedMessages.Should().ContainSingle().Subject.Channel.ToString().Should()
                .Be($"CallbackSet:{hostName}:my-instance:{guid:N}:7");
        }

        [Fact]
        public async Task AnXmlContentTypeIsStoredLocallyAndAppendedEscapedToTheChannelAsync()
        {
            var (instance, callbacks, fake) = NewContext();
            var guid = Guid.NewGuid();

            await instance.PublishAsync(Encoding.UTF8.GetBytes("<Response/>"), guid, 7, contentType: "application/xml");

            (await TakenAsync(callbacks, guid)).ContentType.Should().Be("application/xml");
            fake.PublishedMessages.Should().ContainSingle().Subject.Channel.ToString().Should()
                .Be($"CallbackSet:{hostName}:my-instance:{guid:N}:7:application%2Fxml");
        }

        [Theory]
        [InlineData("application/xml")]
        [InlineData("text/xml; charset=utf-8")]
        [InlineData("application/soap+xml; charset=utf-8; action=\"urn:x:y\"")]
        [InlineData("application/vnd.vendor.v1+json")]
        public async Task AChannelFromAnotherInstanceCarriesTheContentTypeAcrossTheClusterIntactAsync(string contentType)
        {
            var (instance, callbacks, _) = NewContext();
            var guid = Guid.NewGuid();
            var channel = $"CallbackSet:other-host:other-instance:{guid:N}:1:{Uri.EscapeDataString(contentType)}";

            instance.AddToDictionaryFromSubscription(channel, [.. "x"u8]);

            (await TakenAsync(callbacks, guid)).ContentType.Should().Be(contentType);
        }

        [Fact]
        public async Task AChannelWithoutAContentTypeSegmentFromAnOlderNodeIsTreatedAsJsonAsync()
        {
            var (instance, callbacks, _) = NewContext();
            var guid = Guid.NewGuid();

            instance.AddToDictionaryFromSubscription($"CallbackSet:other-host:other-instance:{guid:N}:1", [.. "x"u8]);

            (await TakenAsync(callbacks, guid)).ContentType.Should().Be("application/json");
        }

        [Fact]
        public async Task AnEmptyContentTypeSegmentIsTreatedAsJsonAsync()
        {
            var (instance, callbacks, _) = NewContext();
            var guid = Guid.NewGuid();

            instance.AddToDictionaryFromSubscription($"CallbackSet:other-host:other-instance:{guid:N}:1:", [.. "x"u8]);

            (await TakenAsync(callbacks, guid)).ContentType.Should().Be("application/json");
        }

        [Fact]
        public async Task ATypeWithColonsAndGlobCharactersCannotBreakTheChannelFieldsOrThePatternAsync()
        {
            var (instance, callbacks, fake) = NewContext();
            var guid = Guid.NewGuid();

            await instance.PublishAsync([1], guid, 7, contentType: "x/y:z*?[a]");

            var channel = fake.PublishedMessages.Should().ContainSingle().Subject.Channel.ToString();
            channel.Split(':').Should().HaveCount(6);
            channel.Should().NotContain("*").And.NotContain("?").And.NotContain("[");
            (await TakenAsync(callbacks, guid)).ContentType.Should().Be("x/y:z*?[a]");
        }

        [Fact]
        public async Task TheRemoveChannelIsUnaffectedByContentTypeAsync()
        {
            var (instance, _, fake) = NewContext();

            await instance.DeleteAsync(Guid.NewGuid());

            fake.PublishedMessages.Should().ContainSingle().Subject.Channel.ToString().Should()
                .StartWith($"CallbackRemove:{hostName}:my-instance");
        }
    }
}
