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

using System.Collections.Generic;
using System.Globalization;
using Jube.Dto.Query.FormModel;
using Jube.Resources;
using Jube.Service.Query.FormModel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using Microsoft.Net.Http.Headers;
using Jube.App.Middlewares.Extensions;
using Jube.App.Wire;

namespace Jube.App.Endpoints.Query
{
    public static class FormModelEndpoints
    {
        private const string Base = "/api/FormModel";

        public static void MapFormModelEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .AllowDuringPlatformHold()
                .WithTags("FormModel");

            group.MapGet("", GetAll)
                .Produces<List<FormModelDto>>()
                .Produces(StatusCodes.Status304NotModified)
                .WithName("FormModelGetAll");
        }

        private static IResult GetAll(HttpContext httpContext, FormModelRegistry registry,
            WireTypeRegistry wireTypes, IStringLocalizerFactory localizers)
        {
            var set = registry.GetAllLocalised(CultureInfo.CurrentUICulture.Name,
                localizers.Create(typeof(FormModelResources)));

            var entityTag = $"\"{set.EntityTag.Trim('"')}-{wireTypes.Hash}\"";

            httpContext.Response.Headers.CacheControl = "private, no-cache";
            httpContext.Response.Headers.ETag = entityTag;
            httpContext.Response.Headers.Append(HeaderNames.Vary, "Accept, Accept-Language");

            return WireEntityTag.Matches(httpContext.Request, entityTag)
                ? TypedResults.StatusCode(StatusCodes.Status304NotModified)
                : TypedResults.Ok(set.Models);
        }
    }
}