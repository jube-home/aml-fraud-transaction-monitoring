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
using System.Net.Sockets;
using FluentAssertions;
using System.Threading.Tasks;
using Jube.LoadTest;
using Xunit;

namespace Jube.Test.LoadTest
{
    [Trait("Category", "Unit")]
    public sealed class OutcomeClassifierTests
    {
        [Fact]
        public void StatusesAreClassifiedAsOkDuplicateOrHttpWithTheCode()
        {
            OutcomeClassifier.FromStatus(HttpStatusCode.OK, false).Label.Should().Be("ok");
            OutcomeClassifier.FromStatus(HttpStatusCode.OK, true).Label.Should().Be("duplicate");
            OutcomeClassifier.FromStatus(HttpStatusCode.Conflict, false).Label.Should().Be("duplicate");
            OutcomeClassifier.FromStatus(HttpStatusCode.InternalServerError, false).Label.Should().Be("http_500");
            OutcomeClassifier.FromStatus(HttpStatusCode.TooManyRequests, false).StatusCode.Should().Be(429);
            OutcomeClassifier.FromStatus(HttpStatusCode.Forbidden, false).IsSuccess.Should().BeFalse();
            OutcomeClassifier.FromStatus(HttpStatusCode.Conflict, false).IsSuccess.Should().BeTrue();
        }

        [Fact]
        public void ARefusedConnectionIsRefusedWhateverWrapsIt()
        {
            var exception = new HttpRequestException("x", new SocketException((int)SocketError.ConnectionRefused));

            OutcomeClassifier.FromException(exception).Label.Should().Be("refused");
        }

        [Fact]
        public void AnHttpClientTimeoutIsATimeout()
        {
            OutcomeClassifier.FromException(new TaskCanceledException("x", new TimeoutException()))
                .Label.Should().Be("timeout");

            OutcomeClassifier.FromException(new OperationCanceledException()).Label.Should().Be("timeout");
        }

        [Fact]
        public void AResetOrAbortedConnectionIsReset()
        {
            OutcomeClassifier.FromException(new IOException("x", new SocketException((int)SocketError.ConnectionReset)))
                .Label.Should().Be("reset");

            OutcomeClassifier.FromException(new HttpRequestException("x",
                new SocketException((int)SocketError.ConnectionAborted))).Label.Should().Be("reset");

            OutcomeClassifier.FromException(new IOException("x")).Label.Should().Be("reset");
        }

        [Fact]
        public void AnythingElseIsOtherAndNeverCarriesTheExceptionText()
        {
            var outcome = OutcomeClassifier.FromException(new InvalidOperationException("secret detail"));

            outcome.Label.Should().Be("other");
            outcome.StatusCode.Should().Be(0);
        }
    }
}