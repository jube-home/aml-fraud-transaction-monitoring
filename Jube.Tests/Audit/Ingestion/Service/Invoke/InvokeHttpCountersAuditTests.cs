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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeHttpCountersAuditTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        private const string Route = "/api/Invoke/EntityAnalysisModel/";

        private int AllRequests => fixture.Engine.Engine.Context.Counters.HttpCounterAllRequests;

        private int Model => fixture.Engine.Engine.Context.Counters.HttpCounterModel;

        private int ModelAsync => fixture.Engine.Engine.Context.Counters.HttpCounterModelAsync;

        private int AllError => fixture.Engine.Engine.Context.Counters.HttpCounterAllError;

        private static string Unique()
        {
            return "cnt-" + Guid.NewGuid().ToString("N")[..12];
        }

        [Fact]
        public async Task ASynchronousInvocationCountsOneRequestAndOneModelCallAndNoAsyncOrErrorAsync()
        {
            var (requests, model, modelAsync, error) = (AllRequests, Model, ModelAsync, AllError);

            var response = await fixture.Api.InvokeAsync(fixture.Shared,
                Payloads.Example().With("TxnId", Unique()).With("AccountId", Unique()));

            response.Status.Should().Be(200);
            (AllRequests - requests, Model - model, ModelAsync - modelAsync, AllError - error).Should()
                .Be((1, 1, 0, 0));
        }

        [Theory]
        [InlineData("/Async")]
        [InlineData("/Anything")]
        public async Task AnySecondRouteSegmentCountsAsAnAsyncCallAndOnlyAsyncAnswersWithATokenAsync(string segment)
        {
            var (model, modelAsync) = (Model, ModelAsync);
            var scaffold = fixture.Shared;

            var response = await fixture.Api.SendAsync("POST", Route + scaffold.ModelGuid + segment, scaffold.UserName,
                Payloads.Example().With("TxnId", Unique()).With("AccountId", Unique()).ToBytes(), "application/json");

            response.Status.Should().Be(200);
            (Model - model, ModelAsync - modelAsync).Should().Be((1, 1));
            response.PropertyNames.ToList().Contains("entityAnalysisModelInstanceEntryGuid").Should()
                .Be(segment == "/Async");
        }

        [Fact]
        public async Task AnEngineErrorIsAnEmpty500CountedOnceAsAnErrorAndLoggedAsync()
        {
            var cache = (fixture.Engine.FindActiveModel(fixture.Shared.ModelGuid) ??
                         throw new InvalidOperationException("The model is not synchronised.")).Services.CacheService;
            var original = cache.CacheReferenceDateRepository;
            var (requests, model, error) = (AllRequests, Model, AllError);

            InvokeResponse response;
            cache.CacheReferenceDateRepository = null;

            try
            {
                response = await fixture.Api.InvokeAsync(fixture.Shared,
                    Payloads.Example().With("TxnId", Unique()).With("AccountId", Unique()));
            }
            finally
            {
                cache.CacheReferenceDateRepository = original;
            }

            response.Status.Should().Be(500);
            response.BodyBytes.Should().BeEmpty();
            response.ContentType.Should().BeNull();
            (AllRequests - requests, Model - model, AllError - error).Should().Be((1, 1, 1));
            fixture.Engine.Log.Entries.Should().Contain(c =>
                c.Level == "ERROR" && c.Message.Contains("produced no response as it hit an error"));
        }
    }
}