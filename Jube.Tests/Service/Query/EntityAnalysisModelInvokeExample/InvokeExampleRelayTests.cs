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
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Query.EntityAnalysisModelInvokeExample;
using Jube.Test.Service.Query.EntityAnalysisModelInvokeExample.Support;
using Xunit;

namespace Jube.Test.Service.Query.EntityAnalysisModelInvokeExample
{
    [Trait("Category", "Unit")]
    public sealed class InvokeExampleRelayTests
    {
        private static HttpRequestMessage Request()
        {
            return new HttpRequestMessage(HttpMethod.Get, "http://stub.invalid:5002/api/Invoke/x");
        }

        [Fact]
        public async Task TheStatusHeadersAndBodyAreReturnedWithoutCookiesAsync()
        {
            var handler = new StubHttpHandler((_, _) =>
            {
                // codeql[cs/local-not-disposed]
                var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Content = new StringContent("{\"a\":1}")
                };
                response.Headers.TryAddWithoutValidation("Retry-After", "1");
                response.Headers.TryAddWithoutValidation("Set-Cookie", "authentication-jwt=secret");

                return Task.FromResult(response);
            });

            var result = await new InvokeExampleRelay(handler, TimeSpan.FromSeconds(5))
                .SendAsync(Request(), CancellationToken.None);

            result.StatusCode.Should().Be(429);
            result.FailureId.Should().Be(0);
            result.Body.Should().Be("{\"a\":1}");
            result.SizeBytes.Should().Be(7);
            result.Truncated.Should().BeFalse();
            result.Url.Should().Be("http://stub.invalid:5002/api/Invoke/x");
            result.Headers.Select(h => h.Name).Should().Contain("Retry-After").And.NotContain("Set-Cookie");
        }

        [Fact]
        public async Task AResponseOverTheCapIsCutShortAndSaysSoAsync()
        {
            // codeql[cs/local-not-disposed]
            var handler = new StubHttpHandler((_, _) => Task.FromResult(new HttpResponseMessage
            {
                Content = new ByteArrayContent(new byte[InvokeExampleRelay.MaximumResponseBytes + 10])
            }));

            var result = await new InvokeExampleRelay(handler, TimeSpan.FromSeconds(5))
                .SendAsync(Request(), CancellationToken.None);

            result.Truncated.Should().BeTrue();
            result.SizeBytes.Should().Be(InvokeExampleRelay.MaximumResponseBytes);
        }

        [Fact]
        public async Task AnAddressThatDoesNotAnswerInTimeIsATimeOutAsync()
        {
            var handler = new StubHttpHandler(async (_, token) =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, token);

                return new HttpResponseMessage();
            });

            var result = await new InvokeExampleRelay(handler, TimeSpan.FromMilliseconds(50))
                .SendAsync(Request(), CancellationToken.None);

            result.FailureId.Should().Be(InvokeExampleRelay.TimedOut);
            result.StatusCode.Should().Be(0);
        }

        [Fact]
        public async Task AnUnreachableAddressSaysSoWithoutTheExceptionTextAsync()
        {
            var handler = new StubHttpHandler((_, _) =>
                throw new HttpRequestException("connect to 10.0.0.1 refused"));

            var result = await new InvokeExampleRelay(handler, TimeSpan.FromSeconds(5))
                .SendAsync(Request(), CancellationToken.None);

            result.FailureId.Should().Be(InvokeExampleRelay.Unreachable);
            result.Body.Should().BeEmpty();
            result.ReasonPhrase.Should().BeEmpty();
        }

        [Fact]
        public async Task ACancellationByTheCallerIsNotReportedAsATimeOutAsync()
        {
            using var cancelled = new CancellationTokenSource();
            await cancelled.CancelAsync();
            var handler = new StubHttpHandler((_, token) =>
            {
                token.ThrowIfCancellationRequested();

                // codeql[cs/local-not-disposed]
                return Task.FromResult(new HttpResponseMessage());
            });

            var send = () => new InvokeExampleRelay(handler, TimeSpan.FromSeconds(5))
                // ReSharper disable once AccessToDisposedClosure
                .SendAsync(Request(), cancelled.Token);

            await send.Should().ThrowAsync<OperationCanceledException>();
        }
    }
}