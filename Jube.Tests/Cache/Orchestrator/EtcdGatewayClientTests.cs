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
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache.Orchestrator.Etcd;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Models;
using Jube.Test.Cache.Orchestrator.Fakes;
using Jube.Test.Cache.Orchestrator.Models;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    [Collection("WallClock")]
    public sealed class EtcdGatewayClientTests
    {
        private const string Header = "\"header\":{\"revision\":\"7\"}";

        private static readonly string[] three = ["etcd1:2379", "etcd2:2379", "etcd3:2379"];

        private static EtcdGatewayClient Create(FakeEtcdHttpHandler handler, string? username = null,
            string[]? endpoints = null, int timeoutMilliseconds = 2000)
        {
            return new EtcdGatewayClient(endpoints ?? three, username, username == null ? null : "pa\"ss\\word",
                TimeSpan.FromMilliseconds(timeoutMilliseconds), handler);
        }

        private static FakeEtcdHttpHandler Handler(Func<FakeEtcdHttpRequest, HttpResponseMessage> respond)
        {
            return new FakeEtcdHttpHandler((request, _) => Task.FromResult(respond(request)));
        }

        private static string Base64(string value)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
        }

        private static HttpResponseMessage Ok(string? rest = null)
        {
            return FakeEtcdHttpHandler.Json("{" + Header + (rest == null ? "" : "," + rest) + "}");
        }

        [Fact]
        public async Task TokenIsFetchedOnceAndReusedAsync()
        {
            var handler = Handler(request => request.Path == "/v3/auth/authenticate"
                ? FakeEtcdHttpHandler.Json("{\"token\":\"t1\"}")
                : Ok());
            using var client = Create(handler, "orchestrator");

            await client.RangePrefixAsync("/p/", CancellationToken.None);
            await client.RangePrefixAsync("/p/", CancellationToken.None);

            handler.Requests.Count(item => item.Path == "/v3/auth/authenticate").Should().Be(1);
            handler.Requests.Where(item => item.Path == "/v3/kv/range")
                .Should().OnlyContain(item => item.Authorization == "t1");
            handler.Requests[0].Body!["password"]!.ToString().Should().Be("pa\"ss\\word");
        }

        [Fact]
        public async Task UnauthorisedReauthenticatesExactlyOnceAsync()
        {
            var issued = 0;
            var handler = Handler(request => request.Path == "/v3/auth/authenticate"
                ? FakeEtcdHttpHandler.Json($"{{\"token\":\"t{++issued}\"}}")
                : request.Authorization == "t1"
                    ? FakeEtcdHttpHandler.Json("{}", HttpStatusCode.Unauthorized)
                    : Ok("\"succeeded\":true"));
            using var client = Create(handler, "orchestrator");

            var result = await client.TransactAsync([], [], [], CancellationToken.None);

            result.Succeeded.Should().BeTrue();
            issued.Should().Be(2);
            handler.Requests.Count(item => item.Path == "/v3/kv/txn").Should().Be(2);
        }

        [Fact]
        public async Task PersistentUnauthorisedGivesUpAfterOneRetryAsync()
        {
            var handler = Handler(request => request.Path == "/v3/auth/authenticate"
                ? FakeEtcdHttpHandler.Json("{\"token\":\"t\"}")
                : FakeEtcdHttpHandler.Json("{}", HttpStatusCode.Unauthorized));
            var client = Create(handler, "orchestrator");

            var act = () => client.RangePrefixAsync("/p/", CancellationToken.None);

            await act.Should().ThrowAsync<EtcdUnavailableException>();
            handler.Requests.Count(item => item.Path == "/v3/kv/range").Should().Be(2);
        }

        [Fact]
        public async Task ForbiddenIsUnavailableAndNamesOnlyTheOperationAsync()
        {
            var handler = Handler(_ => FakeEtcdHttpHandler.Json("{\"error\":\"secret detail\"}",
                HttpStatusCode.Forbidden));
            using var client = Create(handler);

            var thrown = await Assert.ThrowsAsync<EtcdUnavailableException>(() =>
                client.RangePrefixAsync("/p/", CancellationToken.None));

            thrown.Operation.Should().Be("range");
            thrown.Message.Should().NotContain("secret").And.NotContain("etcd1");
            handler.Requests.Should().HaveCount(1);
        }

        [Fact]
        public async Task ServerErrorRotatesAndStaysOnTheEndpointThatAnsweredAsync()
        {
            var handler = Handler(request => request.Authority == "etcd1:2379"
                ? FakeEtcdHttpHandler.Json("{}", HttpStatusCode.ServiceUnavailable)
                : Ok());
            using var client = Create(handler);

            await client.RangePrefixAsync("/p/", CancellationToken.None);
            await client.RangePrefixAsync("/p/", CancellationToken.None);

            handler.Requests.Select(item => item.Authority).Should()
                .Equal("etcd1:2379", "etcd2:2379", "etcd2:2379");
        }

        [Fact]
        public async Task EveryEndpointFailingIsUnavailableAsync()
        {
            var handler = Handler(_ => throw new HttpRequestException(HttpRequestError.ConnectionError));
            var client = Create(handler);

            var act = () => client.KeepAliveAsync(1, CancellationToken.None);

            await act.Should().ThrowAsync<EtcdUnavailableException>();
            handler.Requests.Should().HaveCount(3);
        }

        [Fact]
        public async Task TimeoutRotatesForAReadAndIsNotACancellationAsync()
        {
            var handler = new FakeEtcdHttpHandler(async (request, token) =>
            {
                if (request.Authority == "etcd1:2379")
                {
                    await Task.Delay(Timeout.Infinite, token);
                }

                return Ok();
            });
            using var client = Create(handler, timeoutMilliseconds: 100);

            var result = await client.RangePrefixAsync("/p/", CancellationToken.None);

            result.Revision.Should().Be(7);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task TransactionThatMayHaveBeenAppliedIsNeverResentAsync(bool serverError)
        {
            var handler = Handler(_ => serverError
                ? FakeEtcdHttpHandler.Json("{}", HttpStatusCode.InternalServerError)
                : throw new HttpRequestException(HttpRequestError.ResponseEnded));
            var client = Create(handler);

            var act = () => client.TransactAsync([], [], [], CancellationToken.None);

            await act.Should().ThrowAsync<EtcdUnavailableException>();
            handler.Requests.Should().HaveCount(1);

            await act.Should().ThrowAsync<EtcdUnavailableException>();
            handler.Requests.Select(item => item.Authority).Should().Equal("etcd1:2379", "etcd2:2379");
        }

        [Fact]
        public async Task TransactionThatNeverLeftIsTriedOnTheNextEndpointAsync()
        {
            var handler = Handler(request => request.Authority == "etcd1:2379"
                ? throw new HttpRequestException(HttpRequestError.ConnectionError)
                : Ok("\"succeeded\":true"));
            using var client = Create(handler);

            var result = await client.TransactAsync([], [], [], CancellationToken.None);

            result.Succeeded.Should().BeTrue();
        }

        [Fact]
        public async Task CallerCancellationIsNotReportedAsUnavailableAsync()
        {
            var handler = new FakeEtcdHttpHandler(async (_, token) =>
            {
                await Task.Delay(Timeout.Infinite, token);

                return Ok();
            });
            var client = Create(handler);
            using var source = new CancellationTokenSource(100);

            var act = () => client.RangePrefixAsync("/p/", source.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
            handler.Requests.Should().HaveCount(1);
        }

        [Fact]
        public async Task KeysValuesAndInt64RoundTripAsync()
        {
            const long lease = 7587890123456789012;
            var kv = $"{{\"key\":\"{Base64("/p/clé")}\",\"value\":\"{Base64("{\"a\":1}")}\"," +
                     $"\"create_revision\":\"9007199254740995\",\"mod_revision\":\"9007199254740997\"," +
                     $"\"lease\":\"{lease}\"}}";
            var handler = Handler(request => request.Path == "/v3/kv/range"
                ? Ok($"\"kvs\":[{kv}]")
                : Ok($"\"succeeded\":false,\"responses\":[{{\"response_range\":{{\"kvs\":[{kv}]}}}}]"));
            using var client = Create(handler);

            var range = await client.RangePrefixAsync("/p/", CancellationToken.None);
            var transaction = await client.TransactAsync(
                [
                    new EtcdCompare("/p/a", EtcdCompareTarget.Create, 0),
                    new EtcdCompare("/p/b", EtcdCompareTarget.Mod, 5)
                ],
                [new EtcdOperation(EtcdOperationKind.Put, "/p/a", "v", lease)],
                [new EtcdOperation(EtcdOperationKind.Range, "/p/a")], CancellationToken.None);

            var expected = new EtcdKeyValue("/p/clé", "{\"a\":1}", 9007199254740995, 9007199254740997, lease);
            range.KeyValues.Should().ContainSingle().Which.Should().Be(expected);
            transaction.Succeeded.Should().BeFalse();
            transaction.KeyValues.Should().ContainSingle().Which.Should().Be(expected);
            handler.Requests[0].Body!["key"]!.ToString().Should().Be(Base64("/p/"));
            handler.Requests[0].Body!["range_end"]!.ToString().Should().Be(Base64("/p0"));

            var body = handler.Requests[1].Body!;
            body["compare"]![0]!["target"]!.ToString().Should().Be("CREATE");
            body["compare"]![0]!["create_revision"]!.Type.Should().Be(JTokenType.String);
            body["compare"]![1]!["mod_revision"]!.ToString().Should().Be("5");
            body["success"]![0]!["request_put"]!["lease"]!.ToString().Should().Be(lease.ToString());
            body["failure"]![0]!["request_range"]!["key"]!.ToString().Should().Be(Base64("/p/a"));
        }

        [Fact]
        public Task AReplyWithoutAHeaderIsNeverReadAsAnEmptyKeyspaceAsync()
        {
            var handler = Handler(_ => FakeEtcdHttpHandler.Json("{}"));
            var client = Create(handler);

            var act = () => client.RangePrefixAsync("/p/", CancellationToken.None);

            return act.Should().ThrowAsync<EtcdUnavailableException>();
        }

        [Fact]
        public async Task KeepAliveDistinguishesAliveGoneAndUnknownAsync()
        {
            var replies = new Queue<string>(
            [
                "{\"result\":{\"header\":{},\"ID\":\"5\",\"TTL\":\"6\"}}",
                "{\"result\":{\"header\":{},\"ID\":\"5\"}}",
                "{\"error\":{\"message\":\"etcdserver: no leader\"}}"
            ]);
            var handler = Handler(_ => FakeEtcdHttpHandler.Json(replies.Dequeue()));
            var client = Create(handler);

            (await client.KeepAliveAsync(5, CancellationToken.None)).Should().BeTrue();

            (await client.KeepAliveAsync(5, CancellationToken.None)).Should().BeFalse();

            var act = () => client.KeepAliveAsync(5, CancellationToken.None);
            await act.Should().ThrowAsync<EtcdUnavailableException>();
        }

        [Fact]
        public async Task WatchLinesAreParsedIncludingADeleteAndTheEndIsReportedAsync()
        {
            var lines = "{\"result\":{\"header\":{\"revision\":\"7\"},\"created\":true}}\n" +
                        $"{{\"result\":{{\"header\":{{\"revision\":\"8\"}},\"events\":[{{\"kv\":{{\"key\":\"{Base64("/p/a")}\"," +
                        $"\"value\":\"{Base64("x")}\",\"mod_revision\":\"8\"}}}}]}}}}\n" +
                        "{\"result\":{\"header\":{\"revision\":\"9\"},\"events\":[{\"type\":\"DELETE\"," +
                        $"\"kv\":{{\"key\":\"{Base64("/p/a")}\",\"mod_revision\":\"9\"}}}}]}}}}\n";
            var handler = Handler(_ => FakeEtcdHttpHandler.Json(lines));
            using var client = Create(handler);

            var events = new List<EtcdWatchEvent>();

            await foreach (var item in client.WatchPrefixAsync("/p/", 8, CancellationToken.None))
            {
                events.Add(item);
            }

            events.Select(item => (item.Type, item.KeyValue.Key, item.Revision)).Should().Equal(
                (EtcdWatchEventType.Put, "/p/a", 8L), (EtcdWatchEventType.Delete, "/p/a", 9L));
            handler.Requests.Single().Body!["create_request"]!["start_revision"]!.ToString().Should().Be("8");
        }

        [Fact]
        public async Task ACanceledWatchEndsAsync()
        {
            var handler = Handler(_ => FakeEtcdHttpHandler.Json(
                "{\"result\":{\"header\":{},\"canceled\":true,\"compact_revision\":\"5\"}}\n"));
            using var client = Create(handler);

            var count = 0;

            await foreach (var _ in client.WatchPrefixAsync("/p/", 1, CancellationToken.None))
            {
                count++;
            }

            count.Should().Be(0);
        }

        [Fact]
        public Task ABrokenWatchLineIsUnavailableAsync()
        {
            var handler = Handler(_ => FakeEtcdHttpHandler.Json("not json\n"));
            var client = Create(handler);

            var act = async () =>
            {
                await foreach (var _ in client.WatchPrefixAsync("/p/", 0, CancellationToken.None))
                // codeql[cs/empty-block]
                {
                }
            };

            return act.Should().ThrowAsync<EtcdUnavailableException>();
        }

        [Fact]
        public async Task OnlyMembersAnsweringHealthyAreCountedAsync()
        {
            var handler = Handler(request => request.Authority switch
            {
                "etcd1:2379" => FakeEtcdHttpHandler.Json("{\"health\":\"true\"}"),
                "etcd2:2379" => FakeEtcdHttpHandler.Json("{\"health\":\"false\"}",
                    HttpStatusCode.ServiceUnavailable),
                _ => throw new HttpRequestException(HttpRequestError.ConnectionError)
            });
            using var client = Create(handler);

            var members = await client.HealthyMembersAsync(CancellationToken.None);

            members.Should().Equal("etcd1:2379");
        }

        [Fact]
        public async Task ASchemeIsRespectedAsync()
        {
            var handler = Handler(_ => Ok());
            using var client = Create(handler, endpoints: ["https://etcd1:2379/"]);

            await client.RangePrefixAsync("/p/", CancellationToken.None);

            handler.Requests.Single().Scheme.Should().Be("https");
        }

        [Fact]
        public async Task FiveHangingEndpointsAreAbandonedWithinOneOverallTimeoutAsync()
        {
            var handler = new FakeEtcdHttpHandler(async (_, token) =>
            {
                await Task.Delay(Timeout.Infinite, token);

                return Ok();
            });
            var client = new EtcdGatewayClient(["a:1", "b:1", "c:1", "d:1", "e:1"], null, null,
                TimeSpan.FromMilliseconds(200), handler, TimeSpan.FromMilliseconds(200));
            var timer = System.Diagnostics.Stopwatch.StartNew();

            var act = () => client.RangePrefixAsync("/p/", CancellationToken.None);

            await act.Should().ThrowAsync<EtcdUnavailableException>();
            timer.Elapsed.Should().BeLessThan(TimeSpan.FromMilliseconds(800));
            handler.Requests.Count.Should().BeLessThan(5);
        }

        [Fact]
        public async Task AWatchThatSaysNothingEndsAsStalledAsync()
        {
            // codeql[cs/local-not-disposed]
            var handler = new FakeEtcdHttpHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(new StalledStream("{\"result\":{\"header\":{},\"created\":true}}\n"))
            }));
            var client = new EtcdGatewayClient(three, null, null, TimeSpan.FromSeconds(2), handler,
                watchIdleLimit: TimeSpan.FromMilliseconds(200));

            var act = async () =>
            {
                await foreach (var _ in client.WatchPrefixAsync("/p/", 0, CancellationToken.None))
                // codeql[cs/empty-block]
                {
                }
            };

            (await act.Should().ThrowAsync<EtcdUnavailableException>()).Which.Operation.Should().Be("watch idle");
            handler.Requests.Single().Body!["create_request"]!["progress_notify"]!.Value<bool>().Should().BeTrue();
        }

        [Fact]
        public Task NoEndpointsIsUnavailableAsync()
        {
            var client = Create(Handler(_ => Ok()), endpoints: []);

            var act = () => client.GrantLeaseAsync(6, CancellationToken.None);

            return act.Should().ThrowAsync<EtcdUnavailableException>();
        }
    }
}