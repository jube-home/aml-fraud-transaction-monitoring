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


using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeAcceptHeaderAuditTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        [Theory]
        [InlineData("application/x-msgpack")]
        [InlineData("application/vnd.jube.columnar+json")]
        [InlineData("text/xml")]
        public async Task TheInvokeResponseIsAlwaysJsonWhateverTheAcceptHeaderAsksForAsync(string accept)
        {
            var scaffold = fixture.Shared;

            var response = await fixture.Api.SendAsync("POST", $"/api/Invoke/EntityAnalysisModel/{scaffold.ModelGuid}",
                scaffold.UserName, Payloads.Example().ToBytes(), "application/json", true, CancellationToken.None,
                ("Accept", accept));

            response.Status.Should().Be(200);
            response.ContentType.Should().Be("application/json");
            using var document = JsonDocument.Parse(response.BodyBytes);
            document.RootElement.ValueKind.Should().Be(JsonValueKind.Object);
        }
    }
}
