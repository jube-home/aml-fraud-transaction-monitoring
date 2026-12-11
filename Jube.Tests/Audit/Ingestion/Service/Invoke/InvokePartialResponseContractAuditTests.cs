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
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokePartialResponseContractAuditTests(ModelScaffoldFixture fixture)
        : IClassFixture<ModelScaffoldFixture>
    {
        [Fact]
        public async Task TheDefaultPublicResponseStartsWithTheSixHeaderMembersInOrderAndIsPascalCaseAsync()
        {
            var unique = "part-" + Guid.NewGuid().ToString("N")[..12];

            var response = await fixture.Api.InvokeAsync(fixture.Shared,
                Payloads.Example().With("TxnId", unique).With("AccountId", unique));

            response.Status.Should().Be(200);
            response.PropertyNames.Take(6).Should().Equal("CreatedDate", "EntityAnalysisModelInstanceEntryGuid",
                "EntityInstanceEntryId", "ReferenceDate", "ResponseElevation", "ImplicitAsyncTimedOut");
            response.String("EntityInstanceEntryId").Should().Be(unique);
            response.String("ReferenceDate").Should().StartWith("2018-08-19");
            response.Find("ResponseElevation", "Value")!.Value.ValueKind.Should().Be(JsonValueKind.Number);
            response.Find("ImplicitAsyncTimedOut")!.Value.GetBoolean().Should().BeFalse();
            response.Find("Payload")!.Value.ValueKind.Should().Be(JsonValueKind.Object);
            response.Find("invokeTaskPerformance")!.Value.ValueKind.Should().Be(JsonValueKind.Object);
            response.PropertyNames.Where(w => char.IsLower(w[0])).Should()
                .BeSubsetOf(["invokeTaskPerformance", "logs", "responseTimePipeline"]);
            response.BodyBytes.Take(3).Should().NotEqual([0xEF, 0xBB, 0xBF]);
        }
    }
}
