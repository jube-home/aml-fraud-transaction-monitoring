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
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeUnicodeAuditTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        [Fact]
        public async Task ANonAsciiEntryIdRoundTripsCodePointForCodePointWithoutAByteOrderMarkAsync()
        {
            var id = "T-éñ中" + char.ConvertFromUtf32(0x1F600) + Guid.NewGuid().ToString("N")[..8];

            var response = await fixture.Api.InvokeAsync(fixture.Shared,
                Payloads.Example().With("TxnId", id).With("AccountId", id).ToBytes());

            response.Status.Should().Be(200);
            response.String("EntityInstanceEntryId").Should().Be(id);
            response.BodyBytes.Take(3).Should().NotEqual([0xEF, 0xBB, 0xBF]);
            new UTF8Encoding(false, true).GetString(response.BodyBytes).Should().Contain(id);
        }
    }
}
