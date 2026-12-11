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


using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Endpoints
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class TagMediaTypeAuditTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        [Theory]
        [InlineData("application/json", 200)]
        [InlineData("APPLICATION/JSON; charset=utf-8", 200)]
        [InlineData("text/json", 200)]
        [InlineData("application/vnd.api+json", 200)]
        [InlineData(" application/json ", 200)]
        [InlineData("application/jsonp", 415)]
        [InlineData("text/plain", 415)]
        [InlineData("application/x-www-form-urlencoded", 415)]
        [InlineData("image/svg+json", 415)]
        [InlineData(null, 415)]
        public async Task OnlyAJsonMediaTypeIsAcceptedByTheTagRouteAndOthersAreRefusedWithAnEmptyBodyAsync(
            string contentType, int expected)
        {
            var response = await fixture.Api.SendAsync("PUT", "/api/Invoke/Archive/Tag", fixture.Shared.UserName,
                "{}"u8.ToArray(), contentType);

            response.Status.Should().Be(expected);
            response.BodyBytes.Should().BeEmpty();
        }
    }
}
