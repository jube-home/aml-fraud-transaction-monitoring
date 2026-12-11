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
using System.IO;
using System.Net;
using System.Net.Http;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class ProviderErrorClassifierTests
    {
        [Theory]
        [InlineData(429, AskJoobyBenchmarkAskError.RateLimited)]
        [InlineData(408, AskJoobyBenchmarkAskError.Timeout)]
        [InlineData(504, AskJoobyBenchmarkAskError.Timeout)]
        [InlineData(401, AskJoobyBenchmarkAskError.ProviderRejected)]
        [InlineData(403, AskJoobyBenchmarkAskError.ProviderRejected)]
        [InlineData(400, AskJoobyBenchmarkAskError.ProviderRejected)]
        [InlineData(404, AskJoobyBenchmarkAskError.ProviderRejected)]
        [InlineData(500, AskJoobyBenchmarkAskError.Transport)]
        [InlineData(503, AskJoobyBenchmarkAskError.Transport)]
        public void AStatusIsClassifiedByKind(int status, AskJoobyBenchmarkAskError expected)
        {
            var result = ProviderErrorClassifier.FromStatus(status);

            result.Kind.Should().Be(expected);
            result.HttpStatus.Should().Be(status);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(403)]
        public void ARefusedKeyCarriesTheUnauthorisedCode(int status)
        {
            ProviderErrorClassifier.FromStatus(status).Code.Should().Be(AskJoobyBenchmarkError.Unauthorised);
        }

        [Fact]
        public void ATimeoutOfTheAskAndACancellationAreToldApart()
        {
            ProviderErrorClassifier.Classify(new OperationCanceledException(), true).Kind
                .Should().Be(AskJoobyBenchmarkAskError.Timeout);
            ProviderErrorClassifier.Classify(new OperationCanceledException(), false).Kind
                .Should().Be(AskJoobyBenchmarkAskError.Cancelled);
        }

        [Fact]
        public void AnHttpExceptionWithAStatusIsClassifiedByItsStatus()
        {
            ProviderErrorClassifier.Classify(new HttpRequestException("x", null, HttpStatusCode.TooManyRequests), false)
                .Kind.Should().Be(AskJoobyBenchmarkAskError.RateLimited);
        }

        [Theory]
        [MemberData(nameof(TransportFailures))]
        public void ConnectionFailuresAreTransportErrors(Exception exception)
        {
            ProviderErrorClassifier.Classify(exception, false).Kind.Should().Be(AskJoobyBenchmarkAskError.Transport);
        }

        public static TheoryData<Exception> TransportFailures()
        {
            return new TheoryData<Exception>
                { new HttpRequestException("down"), new IOException("reset"), new InvalidOperationException("odd") };
        }

        [Theory]
        [InlineData(AskJoobyBenchmarkAskError.RateLimited, true)]
        [InlineData(AskJoobyBenchmarkAskError.Transport, true)]
        [InlineData(AskJoobyBenchmarkAskError.Timeout, true)]
        [InlineData(AskJoobyBenchmarkAskError.ProviderRejected, false)]
        [InlineData(AskJoobyBenchmarkAskError.BudgetStop, false)]
        [InlineData(AskJoobyBenchmarkAskError.Cancelled, false)]
        [InlineData(AskJoobyBenchmarkAskError.None, false)]
        public void OnlyTransientKindsAreRetried(AskJoobyBenchmarkAskError kind, bool retryable)
        {
            ProviderErrorClassifier.IsRetryable(kind).Should().Be(retryable);
        }
    }
}
