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
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeRouteMatrixAuditTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        private const string Route = "/api/Invoke/";

        private static string Unique()
        {
            return "mx-" + Guid.NewGuid().ToString("N")[..12];
        }

        [Theory]
        [InlineData("D")]
        [InlineData("U")]
        [InlineData("N")]
        [InlineData("B")]
        public async Task EveryGuidFormTheGuidParserAcceptsReachesTheModelAsync(string form)
        {
            var scaffold = fixture.Shared;
            var unique = Unique();
            var text = form == "U"
                ? scaffold.ModelGuid.ToString().ToUpperInvariant()
                : scaffold.ModelGuid.ToString(form == "B" ? "B" : form);
            var segment = Uri.EscapeDataString(text);

            var response = await fixture.Api.SendAsync("POST", $"{Route}EntityAnalysisModel/{segment}",
                scaffold.UserName, Payloads.Example().With("TxnId", unique).With("AccountId", unique).ToBytes(),
                "application/json");

            response.Status.Should().Be(200);
            response.String("EntityInstanceEntryId").Should().Be(unique);
        }

        [Theory]
        [InlineData("Async", true)]
        [InlineData("async", true)]
        [InlineData("ASYNC", true)]
        [InlineData("Asynchronous", false)]
        [InlineData("true", false)]
        [InlineData("1", false)]
        [InlineData("Sync", false)]
        public async Task OnlyTheWordAsyncInAnyCasingAnswersWithTheCallbackTokenAsync(string segment, bool token)
        {
            var scaffold = fixture.Shared;
            var unique = Unique();

            var response = await fixture.Api.SendAsync("POST",
                $"{Route}EntityAnalysisModel/{scaffold.ModelGuid}/{segment}", scaffold.UserName,
                Payloads.Example().With("TxnId", unique).With("AccountId", unique).ToBytes(), "application/json");

            response.Status.Should().Be(200);

            if (token)
            {
                response.PropertyNames.Should().Equal("entityAnalysisModelInstanceEntryGuid");
            }
            else
            {
                response.String("EntityInstanceEntryId").Should().Be(unique);
            }
        }

        [Theory]
        [InlineData("application/json")]
        [InlineData("text/plain")]
        [InlineData("application/xml")]
        [InlineData("application/octet-stream")]
        [InlineData("application/x-www-form-urlencoded")]
        [InlineData(null)]
        public async Task TheModelRouteReadsTheRawBodyWhateverTheContentTypeAsync(string contentType)
        {
            var scaffold = fixture.Shared;
            var unique = Unique();

            var response = await fixture.Api.SendAsync("POST", $"{Route}EntityAnalysisModel/{scaffold.ModelGuid}",
                scaffold.UserName, Payloads.Example().With("TxnId", unique).With("AccountId", unique).ToBytes(),
                contentType);

            response.Status.Should().Be(200);
            response.String("EntityInstanceEntryId").Should().Be(unique);
        }

        [Theory]
        [InlineData("GET", "EntityAnalysisModel/{0}")]
        [InlineData("PUT", "EntityAnalysisModel/{0}")]
        [InlineData("GET", "EntityAnalysisModel/{0}/Async")]
        [InlineData("POST", "Sanction")]
        [InlineData("POST", "Archive/Tag")]
        [InlineData("GET", "Archive/Tag")]
        [InlineData("GET", "ExhaustiveSearchInstance/{0}")]
        [InlineData("GET", "ExhaustiveSearchInstance/{0}/Batch")]
        [InlineData("GET", "AdvancedAnalytics/{0}")]
        public async Task AWrongVerbIsRefusedWithMethodNotAllowedAndNothingIsCountedAsync(string method, string path)
        {
            var scaffold = fixture.Shared;
            var counters = fixture.Engine.Engine.Context.Counters;
            var before = (counters.HttpCounterModel, counters.HttpCounterTag, counters.HttpCounterSanction,
                counters.HttpCounterExhaustive);

            var response = await fixture.Api.SendAsync(method, Route + string.Format(path, scaffold.ModelGuid),
                scaffold.UserName, [.. "{}"u8], "application/json");

            response.Status.Should().Be(405);
            (counters.HttpCounterModel, counters.HttpCounterTag, counters.HttpCounterSanction,
                counters.HttpCounterExhaustive).Should().Be(before);
        }

        [Fact]
        public async Task ACallbackTokenThatIsNotAGuidIsNotFoundAsync()
        {
            var response = await fixture.Api.SendAsync("GET", $"{Route}EntityAnalysisModel/Callback/not-a-guid",
                fixture.Shared.UserName);

            response.Status.Should().Be(404);
        }

        [Fact]
        public async Task APostToTheCallbackPathIsReadAsAnInvokeOfAModelNamedCallbackAndIsNotFoundAfterCountingAsync()
        {
            var scaffold = fixture.Shared;
            var counters = fixture.Engine.Engine.Context.Counters;
            var (model, modelAsync) = (counters.HttpCounterModel, counters.HttpCounterModelAsync);

            var response = await fixture.Api.SendAsync("POST",
                $"{Route}EntityAnalysisModel/Callback/{scaffold.ModelGuid}",
                scaffold.UserName, Payloads.Example().ToBytes(), "application/json");

            response.Status.Should().Be(404);
            response.BodyBytes.Should().BeEmpty();
            (counters.HttpCounterModel - model, counters.HttpCounterModelAsync - modelAsync).Should().Be((1, 0));
        }
    }
}