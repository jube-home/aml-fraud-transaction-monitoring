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
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeQueueFullAuditTests(QueueFullFixture fixture) : IClassFixture<QueueFullFixture>
    {
        [Fact]
        public async Task AFullAsynchronousQueueAnswersTooManyRequestsWithRetryAfterAndLeavesNoClaimAsync()
        {
            var scaffold = fixture.Shared;
            var counters = fixture.Engine.Engine.Context.Counters;
            var unique = "full-" + Guid.NewGuid().ToString("N")[..12];
            var body = Payloads.Example().With("TxnId", unique).With("AccountId", unique).ToBytes();
            var errors = counters.HttpCounterAllError;

            var refused = await fixture.Api.SendAsync("POST",
                $"/api/Invoke/EntityAnalysisModel/{scaffold.ModelGuid}/Async",
                scaffold.UserName, body, "application/json");
            var synchronous = await fixture.Api.InvokeAsync(scaffold, body);

            refused.Status.Should().Be(429);
            refused.Json.GetString().Should().Be("Too many asynchronous requests in the queue.");
            refused.Headers.Should().Contain(c => c.Key.Equals("Retry-After", StringComparison.OrdinalIgnoreCase)
                                                  && c.Value == "1");
            counters.HttpCounterAllError.Should().Be(errors);
            synchronous.Status.Should().Be(200);
        }
    }
}