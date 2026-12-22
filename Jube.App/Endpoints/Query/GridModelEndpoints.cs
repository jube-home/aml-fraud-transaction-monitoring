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

using Jube.App.Code.Authorization;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Dto.Query.GridModel;
using Jube.Resources;
using Jube.Service.Exceptions.Query.GridModel;
using Jube.Service.Query.GridModel;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using Jube.App.Middlewares.Extensions;
using Jube.App.Wire;
using Microsoft.Net.Http.Headers;

namespace Jube.App.Endpoints.Query
{
    public static class GridModelEndpoints
    {
        private const string Base = "/api/GridModel";

        public static void MapGridModelEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .AllowDuringPlatformHold()
                .WithTags("GridModel");

            group.MapGet("", GetAreasAsync)
                .Produces<List<string>>()
                .WithName("GridModelGetAreas");

            group.MapGet("All", GetAllAsync)
                .Produces<List<GridModelDto>>()
                .Produces(StatusCodes.Status304NotModified)
                .WithName("GridModelGetAll");

            group.MapGet("{area}", GetByAreaAsync)
                .RequirePermission(GridModelAccess.AnyAreaPermissions)
                .Produces<GridModelDto>()
                .Produces(StatusCodes.Status403Forbidden)
                .Produces(StatusCodes.Status404NotFound)
                .WithName("GridModelGetByArea");
        }

        private static async Task<IResult> GetAreasAsync(GridModelRegistry registry, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            try
            {
                await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log);

                var authorization = await GridModelAuthorizationService.CreateAsync(dbContext, user, log, localizers,
                    token);

                return TypedResults.Ok(registry.Areas.Where(authorization.Permits)
                    .Order(StringComparer.OrdinalIgnoreCase).ToList());
            }
            catch (NotAuthenticatedException e)
            {
                return Refuse(e.Message);
            }
        }

        private static async Task<IResult> GetAllAsync(GridModelRegistry registry, WireTypeRegistry wireTypes,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            try
            {
                await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log);

                var authorization = await GridModelAuthorizationService.CreateAsync(dbContext, user, log, localizers,
                    token);

                var set = registry.GetSetLocalised(registry.Areas.Where(authorization.Permits),
                    CultureInfo.CurrentUICulture.Name, localizers.Create(typeof(FormModelResources)));

                var entityTag = $"\"{set.EntityTag.Trim('"')}-{wireTypes.Hash}\"";

                httpContext.Response.Headers.CacheControl = "private, no-cache";
                httpContext.Response.Headers.ETag = entityTag;
                httpContext.Response.Headers.Append(HeaderNames.Vary, "Accept, Accept-Language");

                return WireEntityTag.Matches(httpContext.Request, entityTag)
                    ? TypedResults.StatusCode(StatusCodes.Status304NotModified)
                    : TypedResults.Ok(set.Models);
            }
            catch (NotAuthenticatedException e)
            {
                return Refuse(e.Message);
            }
        }

        private static async Task<IResult> GetByAreaAsync(string area, GridModelRegistry registry,
            HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            CancellationToken token)
        {
            var strings = localizers.Create(typeof(FormModelResources));

            if (!registry.TryGet(area, out _))
            {
                return TypedResults.NotFound();
            }

            var user = httpContext.User.Identity?.Name;

            try
            {
                await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log);

                var authorization = await GridModelAuthorizationService.CreateAsync(dbContext, user, log, localizers,
                    token);

                authorization.EnsurePermitted(area);
            }
            catch (NotAuthenticatedException e)
            {
                return Refuse(e.Message);
            }
            catch (ForbiddenException e)
            {
                return Refuse(e.Message);
            }

            return registry.TryGetLocalised(area, CultureInfo.CurrentUICulture.Name, strings, out var model) &&
                   model != null
                ? TypedResults.Ok(model)
                : TypedResults.NotFound();
        }

        private static ProblemHttpResult Refuse(string message)
        {
            return TypedResults.Problem(message, statusCode: StatusCodes.Status403Forbidden);
        }
    }
}