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

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Jube.App.Endpoints.Mocks
{
    public static class MockPaymentHoldEndpoints
    {
        private const string Accepted = "{\"outcome\":\"accepted\"}";

        public static void MapMockPaymentHoldEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup("/api/MockPaymentHold").WithTags("MockPaymentHold").AllowAnonymous()
                .WithMetadata(new RequestSizeLimitAttribute(64 * 1024));

            group.MapPost("Release", Accept)
                .Produces<string>(contentType: "application/json")
                .WithName("MockPaymentHoldReleasePost");

            group.MapPost("Refuse", Accept)
                .Produces<string>(contentType: "application/json")
                .WithName("MockPaymentHoldRefusePost");
        }

        private static IResult Accept()
        {
            return Results.Content(Accepted, "application/json; charset=utf-8");
        }
    }
}
