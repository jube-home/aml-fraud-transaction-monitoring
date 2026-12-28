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

namespace Jube.Test.Svirfd.Library
{
    using System;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using FluentAssertions;
    using global::Svirfd;
    using global::Svirfd.Feed;
    using Microsoft.Extensions.Logging.Abstractions;
    using Xunit;

    [Trait("Category", "Unit")]
    public sealed class SvirfdClientDownloadTests
    {
        [Fact]
        public async Task ADownloadThatFailsToDecodeLeavesNoFileInTheCacheAsync()
        {
            var cache = Directory.CreateTempSubdirectory("svirfd-download");
            // codeql[cs/local-not-disposed]
            var handler = new StubSvirfdHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent([0x93, 0xd4])
            }));
            await using var client = Local(handler, cache.FullName);

            // ReSharper disable once AccessToDisposedClosure
            var start = () => client.StartAsync(CancellationToken.None);

            await start.Should().ThrowAsync<Exception>();
            cache.GetFiles().Should().BeEmpty();
            cache.Delete(true);
        }

        [Fact]
        public async Task AFeedRequestThatNeverAnswersFailsAsAConnectionErrorAsync()
        {
            var handler = new StubSvirfdHandler(async (_, token) =>
            {
                await Task.Delay(Timeout.Infinite, token);

                return new HttpResponseMessage(HttpStatusCode.OK);
            });
            await using var client = Local(handler, string.Empty);

            // ReSharper disable once AccessToDisposedClosure
            var start = () => client.StartAsync(CancellationToken.None);

            await start.Should().ThrowAsync<HttpRequestException>().WithMessage("*did not answer*");
        }

        [Fact]
        public async Task AStreamThatSendsMoreThanItsLimitIsRefusedAsync()
        {
            await using var stream = new StallGuardStream(new MemoryStream(new byte[64]), TimeSpan.FromSeconds(5), 16);
            var buffer = new byte[64];

            // ReSharper disable once AccessToDisposedClosure
            var read = async () => await stream.ReadAsync(buffer, CancellationToken.None);

            await read.Should().ThrowAsync<InvalidDataException>();
        }

        private static SvirfdClient Local(HttpMessageHandler handler, string cache)
        {
            return new SvirfdClient(new SvirfdOptions
            {
                Mode = SvirfdMode.Local,
                ApiKey = "test-key",
                BaseUrl = "https://svirfd.test",
                CacheDirectory = cache,
                SnapshotStallTimeout = TimeSpan.FromMilliseconds(200)
            }, new HttpClient(handler), NullLogger.Instance);
        }
    }
}