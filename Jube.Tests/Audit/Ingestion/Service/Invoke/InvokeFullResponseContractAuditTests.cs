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
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeFullResponseContractAuditTests(FullResponseFixture fixture)
        : IClassFixture<FullResponseFixture>
    {
        private static readonly string[] expectedInOrder =
        [
            "payload", "responseElevation", "r", "createdDate", "entityAnalysisModelGuid", "entityAnalysisModelName",
            "entityAnalysisModelInstanceEntryGuid", "entityInstanceEntryId", "responseElevationLimit", "referenceDate",
            "archiveEnqueueDate", "matchedGatewayRule", "entityAnalysisModelActivationRuleCount", "dictionary",
            "ttlCounter", "sanction", "abstraction", "abstractionCalculation", "httpAdaptation",
            "exhaustiveAdaptation", "activation", "tag", "invokeTaskPerformance", "responseTimePipeline", "isSampled",
            "implicitAsyncTimedOut"
        ];

        [Fact]
        public async Task TheFullResponseCarriesTheMasterMembersInOrderWithTheRequestValuesAsync()
        {
            var unique = "full-" + Guid.NewGuid().ToString("N")[..12];
            var model = fixture.Shared;

            var response = await fixture.Api.InvokeAsync(model,
                Payloads.Example().With("TxnId", unique).With("AccountId", unique));

            response.Status.Should().Be(200);
            response.ContentType.Should().Be("application/json");
            response.PropertyNames.Where(w => expectedInOrder.Contains(w)).Should().Equal(expectedInOrder);
            response.String("entityInstanceEntryId").Should().Be(unique);
            response.String("payload", "AccountId").Should().Be(unique);
            response.String("entityAnalysisModelGuid").Should().Be(model.ModelGuid.ToString());
            response.Find("matchedGatewayRule")!.Value.GetBoolean().Should().BeTrue();
        }
    }
}
