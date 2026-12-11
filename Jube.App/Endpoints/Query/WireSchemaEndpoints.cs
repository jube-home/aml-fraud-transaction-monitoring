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

using Jube.App.Wire;
using Jube.Dto.Query.WireSchema;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Jube.App.Middlewares.Extensions;

namespace Jube.App.Endpoints.Query
{
    public static class WireSchemaEndpoints
    {
        private const string Base = "/api/WireSchema";

        public static void MapWireSchemaEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .AllowDuringPlatformHold()
                .WithTags("WireSchema");

            group.MapGet("", Get)
                .Produces<WireSchemaDto>()
                .Produces(StatusCodes.Status304NotModified)
                .WithName("WireSchemaGet");
        }

        private static IResult Get(HttpContext httpContext, WireTypeRegistry registry)
        {
            var schema = registry.GetSchema();

            var entityTag = $"\"{schema.Hash}\"";

            httpContext.Response.Headers.CacheControl = "private, no-cache";
            httpContext.Response.Headers.ETag = entityTag;

            return httpContext.Request.Headers.IfNoneMatch == entityTag
                ? TypedResults.StatusCode(StatusCodes.Status304NotModified)
                : TypedResults.Ok(schema);
        }
    }
}
