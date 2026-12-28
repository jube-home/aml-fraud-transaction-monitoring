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
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Svirfd;
using Microsoft.Extensions.Logging.Abstractions;
using Svirfd;
using Xunit;

namespace Jube.Test.Svirfd
{
    [Trait("Category", "Unit")]
    public sealed class SvirfdRemoteHostTests
    {
        private static SvirfdSettings Remote(TimeSpan? timeout = null)
        {
            return new SvirfdSettings
            {
                Mode = SvirfdMode.Remote,
                BaseUrl = "https://svirfd.test",
                RemoteLookupTimeout = timeout ?? TimeSpan.FromSeconds(5)
            };
        }

        private static async Task<SvirfdHost> StartAsync(StubSvirfdHandler handler, SvirfdSettings? settings = null)
        {
            var host = new SvirfdHost(settings ?? Remote(), new HttpClient(handler), NullLogger.Instance);
            await host.StartAsync(CancellationToken.None);

            return host;
        }

        private static Task<HttpResponseMessage> JsonAsync(string body, HttpStatusCode status = HttpStatusCode.OK)
        {
            // codeql[cs/local-not-disposed]
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json")
            });
        }

        [Fact]
        public async Task RemoteLookupsAreCachedAndFreshLookupsBypassTheCacheAsync()
        {
            var json = SvirfdJson.Serialize(await SvirfdFixture.RecordAsync("37.30.56.54"));
            var handler = new StubSvirfdHandler((request, _) =>
            {
                request.RequestUri!.ToString().Should().Be("https://svirfd.test/8.8.8.8");

                return JsonAsync(json);
            });

            await using var host = await StartAsync(handler);

            host.Ready.Should().BeTrue();
            host.Mode.Should().Be(SvirfdMode.Remote);
            host.TryLookup("8.8.8.8", out _).Should().BeFalse();

            (await host.LookupAsync("8.8.8.8", CancellationToken.None))!.Asn!.Name.Should().Be("T-Mobile Polska S.A.");
            (await host.LookupAsync("8.8.8.8", CancellationToken.None))!.Asn!.Name.Should().Be("T-Mobile Polska S.A.");
            handler.Calls.Should().Be(1);

            (await host.LookupFreshAsync("8.8.8.8", CancellationToken.None)).Should().NotBeNull();
            handler.Calls.Should().Be(2);
            host.CachedRecords.Should().Be(1);
            host.Attribution.Should().Be(SvirfdCredit.Line);
        }

        [Fact]
        public async Task RateLimitOpensTheCircuitAndLookupsAnswerNullMeanwhileAsync()
        {
            var handler = new StubSvirfdHandler((_, _) => JsonAsync("", HttpStatusCode.TooManyRequests));

            await using var host = await StartAsync(handler);

            (await host.LookupAsync("8.8.8.8", CancellationToken.None)).Should().BeNull();
            handler.Calls.Should().Be(1);
            host.CircuitOpenUntil.Should().BeAfter(DateTime.UtcNow.AddMilliseconds(-100));

            (await host.LookupAsync("9.9.9.9", CancellationToken.None)).Should().BeNull();
            handler.Calls.Should().Be(1);
        }

        [Fact]
        public async Task RetryAfterFromTheServiceSetsTheExactPauseAsync()
        {
            var handler = new StubSvirfdHandler((_, _) =>
            {
                // codeql[cs/local-not-disposed]
                var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Content = new StringContent("{\"error\":\"daily quota exhausted\"}")
                };
                response.Headers.TryAddWithoutValidation("Retry-After", "120");

                return Task.FromResult(response);
            });

            await using var host = await StartAsync(handler);

            (await host.LookupAsync("8.8.8.8", CancellationToken.None)).Should().BeNull();
            host.CircuitOpenUntil.Should().BeAfter(DateTime.UtcNow.AddSeconds(100));
            host.CircuitOpenUntil.Should().BeBefore(DateTime.UtcNow.AddSeconds(125));
        }

        [Fact]
        public async Task EveryRequestNamesJubeInTheUserAgentAsync()
        {
            var json = SvirfdJson.Serialize(await SvirfdFixture.RecordAsync("37.30.56.54"));
            string? agent = null;
            var handler = new StubSvirfdHandler((request, _) =>
            {
                agent = request.Headers.UserAgent.ToString();

                return JsonAsync(json);
            });

            await using var host = await StartAsync(handler);
            await host.LookupAsync("8.8.8.8", CancellationToken.None);

            agent.Should().StartWith("Svirfd-dotnet/").And.EndWith("-Jube");
        }

        private static SvirfdSettings AutoWithKey()
        {
            return new SvirfdSettings
            {
                Mode = SvirfdMode.Auto,
                ApiKey = "test-key",
                BaseUrl = "https://svirfd.test",
                LocalRetryPause = TimeSpan.FromMinutes(5)
            };
        }

        private static async Task WaitForAsync(Func<bool> condition)
        {
            for (var i = 0; i < 200 && !condition(); i++)
            {
                await Task.Delay(50);
            }
        }

        [Fact]
        public async Task AutoModeWithAKeyNeverCallsTheLookupAddressWhileTheSnapshotIsFailingAsync()
        {
            var lookups = 0;
            var handler = new StubSvirfdHandler((request, _) =>
            {
                if (!request.RequestUri!.AbsolutePath.StartsWith("/feed/", StringComparison.Ordinal))
                {
                    Interlocked.Increment(ref lookups);
                }

                return JsonAsync("{\"error\":\"slow down\"}", HttpStatusCode.TooManyRequests);
            });

            await using var host = await StartAsync(handler, AutoWithKey());

            await WaitForAsync(() => host.NextRetryAt != null);

            host.State.Should().Be(SvirfdState.Starting);
            host.Ready.Should().BeFalse();
            host.NextRetryAt.Should().NotBeNull();
            host.LastError.Should().NotBeEmpty();
            (await host.LookupAsync("8.8.8.8", CancellationToken.None)).Should().BeNull();
            lookups.Should().Be(0);
        }

        [Fact]
        public async Task TheLastErrorIsACategoryAndAStableReferenceAndNeverTheRawExceptionTextAsync()
        {
            var handler = new StubSvirfdHandler((_, _) =>
                JsonAsync("{\"error\":\"slow down\"}", HttpStatusCode.TooManyRequests));

            await using var host = await StartAsync(handler, AutoWithKey());

            await WaitForAsync(() => host.LastError.Length > 0);

            var first = host.LastError;

            first.Should().MatchRegex(@"^[A-Za-z]+ \(ref [0-9a-f]{8}\)$");
            first.Should().NotContain("slow down").And.NotContain("Exception").And.NotContain(":");
            host.LastError.Should().Be(first, "the same error keeps the same reference, which is also the one logged");
        }

        [Theory]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.Forbidden)]
        public async Task ARefusedKeyIsReportedAsKeyRefusedAsync(HttpStatusCode status)
        {
            var handler = new StubSvirfdHandler((_, _) => JsonAsync("{\"error\":\"API key not valid.\"}", status));

            await using var host = await StartAsync(handler, AutoWithKey());

            await WaitForAsync(() => host.State == SvirfdState.KeyRefused);

            host.State.Should().Be(SvirfdState.KeyRefused);
            host.Ready.Should().BeFalse();
            Enum.Parse<SvirfdClientState>(host.State.ToString()).Should().Be(SvirfdClientState.KeyRefused);
        }

        [Fact]
        public async Task ARefusedKeyWithADatasetLoadedKeepsAnsweringAsync()
        {
            var snapshot = await File.ReadAllBytesAsync(
                Path.Join(SvirfdFixture.Directory, "snapshot-seq10.msgpack"));
            var handler = new StubSvirfdHandler((request, _) =>
                request.RequestUri!.AbsolutePath == "/feed/snapshot"
                    // codeql[cs/local-not-disposed]
                    ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new ByteArrayContent(snapshot)
                    })
                    : JsonAsync("{\"error\":\"API key not valid.\"}", HttpStatusCode.Unauthorized));

            await using var host = await StartAsync(handler, AutoWithKey());

            await WaitForAsync(() => host.State == SvirfdState.KeyRefused);

            host.State.Should().Be(SvirfdState.KeyRefused);
            host.Ready.Should().BeTrue();
            host.TryLookup("37.30.56.54", out var record).Should().BeTrue();
            record!.Asn!.Asn.Should().Be("AS12912");
        }

        [Theory]
        [InlineData(HttpStatusCode.NoContent, 7, false)]
        [InlineData(HttpStatusCode.Conflict, 7, false)]
        [InlineData(HttpStatusCode.Conflict, 0, true)]
        public async Task AResyncReplaysDeltasAndDownloadsAgainOnlyWhenFarBehindAsync(HttpStatusCode changes,
            int fullReloadAfterDays, bool downloadsAgain)
        {
            var snapshot = await File.ReadAllBytesAsync(
                Path.Join(SvirfdFixture.Directory, "snapshot-seq10.msgpack"));
            var downloads = 0;
            var streams = 0;
            var replays = 0;
            var handler = new StubSvirfdHandler((request, _) =>
            {
                switch (request.RequestUri!.AbsolutePath)
                {
                    case "/feed/snapshot":
                        Interlocked.Increment(ref downloads);

                        // codeql[cs/local-not-disposed]
                        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                        {
                            Content = new ByteArrayContent(snapshot)
                        });
                    case "/feed/changes":
                        Interlocked.Increment(ref replays);

                        // codeql[cs/local-not-disposed]
                        return Task.FromResult(new HttpResponseMessage(changes));
                    default:
                        return Interlocked.Increment(ref streams) == 1
                            // codeql[cs/local-not-disposed]
                            ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                            {
                                Content = new StringContent("event: resync\ndata: now\n\n")
                            })
                            : JsonAsync("{\"error\":\"index loading\"}", HttpStatusCode.ServiceUnavailable);
                }
            });

            await using var client = new SvirfdClient(new SvirfdOptions
            {
                Mode = SvirfdMode.Auto,
                ApiKey = "test-key",
                BaseUrl = "https://svirfd.test",
                FullReloadAfter = TimeSpan.FromDays(fullReloadAfterDays)
            }, new HttpClient(handler), NullLogger.Instance);
            await client.StartAsync(CancellationToken.None);

            await WaitForAsync(() => Volatile.Read(ref streams) > 1);

            replays.Should().BeGreaterThan(0);
            if (downloadsAgain)
            {
                downloads.Should().BeGreaterThan(1);
            }
            else
            {
                downloads.Should().Be(1);
            }

            client.Ready.Should().BeTrue();
        }

        [Fact]
        public async Task ARedirectToAnotherHostIsRefusedAndTheKeyIsNotSentThereAsync()
        {
            var hosts = new ConcurrentBag<string>();
            var handler = new StubSvirfdHandler((request, _) =>
            {
                hosts.Add(request.RequestUri!.Host);
                // codeql[cs/local-not-disposed]
                var response = new HttpResponseMessage(HttpStatusCode.Found);
                response.Headers.Location = new Uri("https://elsewhere.test/feed/snapshot");

                return Task.FromResult(response);
            });

            await using var host = await StartAsync(handler, AutoWithKey());

            await WaitForAsync(() => host.LastError.Length > 0);

            host.Ready.Should().BeFalse();
            hosts.Should().NotBeEmpty().And.OnlyContain(name => name == "svirfd.test");
        }

        [Fact]
        public async Task RefusedKeyOpensTheCircuitUntilRestartAsync()
        {
            var handler = new StubSvirfdHandler((_, _) => JsonAsync("{\"error\":\"API key not valid.\"}",
                HttpStatusCode.Unauthorized));

            await using var host = await StartAsync(handler);

            (await host.LookupAsync("8.8.8.8", CancellationToken.None)).Should().BeNull();
            host.CircuitOpenUntil.Should().Be(DateTime.MaxValue);
            (await host.LookupAsync("9.9.9.9", CancellationToken.None)).Should().BeNull();
            handler.Calls.Should().Be(1);
        }

        [Fact]
        public async Task IndexLoadingPausesBrieflyAsync()
        {
            var handler = new StubSvirfdHandler((_, _) => JsonAsync("{\"error\":\"index loading\"}",
                HttpStatusCode.ServiceUnavailable));

            await using var host = await StartAsync(handler);

            var before = DateTime.UtcNow;
            (await host.LookupAsync("8.8.8.8", CancellationToken.None)).Should().BeNull();
            var after = DateTime.UtcNow;
            host.CircuitOpenUntil.Should().BeBefore(after.AddSeconds(6));
            host.CircuitOpenUntil.Should().BeAfter(before.AddSeconds(3));
        }

        [Fact]
        public async Task SlowServiceIsCutOffByTheLookupTimeoutAsync()
        {
            var cutOff = false;
            var handler = new StubSvirfdHandler(async (_, token) =>
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), token);
                }
                catch (OperationCanceledException)
                {
                    cutOff = true;

                    throw;
                }

                return new HttpResponseMessage(HttpStatusCode.OK);
            });

            await using var host = await StartAsync(handler, Remote(TimeSpan.FromMilliseconds(200)));

            var started = DateTime.UtcNow;
            (await host.LookupAsync("8.8.8.8", CancellationToken.None)).Should().BeNull();
            cutOff.Should().BeTrue("the lookup timeout cancels the request rather than waiting for the answer");
            host.CircuitOpenUntil.Should().BeAfter(started.AddSeconds(3));
        }

        [Fact]
        public async Task TimeoutOpensTheCircuitSoTheNextLookupDoesNotWaitAgainAsync()
        {
            var handler = new StubSvirfdHandler(async (_, token) =>
            {
                await Task.Delay(TimeSpan.FromSeconds(10), token);

                return new HttpResponseMessage(HttpStatusCode.OK);
            });

            await using var host = await StartAsync(handler, Remote(TimeSpan.FromMilliseconds(200)));

            (await host.LookupAsync("8.8.8.8", CancellationToken.None)).Should().BeNull();

            (await host.LookupAsync("8.8.4.4", CancellationToken.None)).Should().BeNull();
            handler.Calls.Should().Be(1, "the open circuit answers without asking the service again");
        }

        [Fact]
        public async Task NonAddressesNeverReachTheServiceAsync()
        {
            var handler = new StubSvirfdHandler((_, _) => JsonAsync("{}"));

            await using var host = await StartAsync(handler);

            (await host.LookupAsync("not-an-address", CancellationToken.None)).Should().BeNull();
            (await host.LookupAsync(null, CancellationToken.None)).Should().BeNull();
            handler.Calls.Should().Be(0);
        }
    }
}