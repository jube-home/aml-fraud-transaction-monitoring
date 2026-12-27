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
using System.Collections.Generic;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code.Authorization;
using Jube.App.Wire;
using Jube.Data.Context;
using Jube.Dto.Query.VisualisationDashboard;
using Jube.Service.Query.VisualisationDashboard;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Exceptions;
using log4net;
using MessagePack;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using Microsoft.Net.Http.Headers;
using RegistryForbidden = Jube.Service.Exceptions.Repository.VisualisationRegistry.ForbiddenException;
using RegistryNotAuthenticated = Jube.Service.Exceptions.Repository.VisualisationRegistry.NotAuthenticatedException;
using ParameterForbidden = Jube.Service.Exceptions.Repository.VisualisationRegistryParameter.ForbiddenException;
using ParameterNotAuthenticated =
    Jube.Service.Exceptions.Repository.VisualisationRegistryParameter.NotAuthenticatedException;
using TileForbidden = Jube.Service.Exceptions.Repository.VisualisationRegistryDatasource.ForbiddenException;
using TileNotAuthenticated =
    Jube.Service.Exceptions.Repository.VisualisationRegistryDatasource.NotAuthenticatedException;

namespace Jube.App.Endpoints.Query
{
    public static class VisualisationDashboardEndpoints
    {
        private const string Base = "/api/VisualisationDashboard";

        public static void MapVisualisationDashboardEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("VisualisationDashboard");

            group.MapGet("All", GetAllAsync)
                .RequirePermission(VisualisationDashboardService.RequiredPermissions)
                .Produces<List<VisualisationDashboardDto>>()
                .Produces(StatusCodes.Status304NotModified)
                .WithName("VisualisationDashboardGetAll");
        }

        private static async Task<IResult> GetAllAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, WireTypeRegistry wireTypes, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await VisualisationDashboardService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, dynamicEnvironment, token);

                var dashboards = await service.GetAllAsync(token);

                var content = SHA256.HashData(MessagePackSerializer.Serialize(dashboards, cancellationToken: token));
                var entityTag = $"\"{Convert.ToHexStringLower(content)}-{wireTypes.Hash}\"";

                httpContext.Response.Headers.CacheControl = "private, no-cache";
                httpContext.Response.Headers.ETag = entityTag;
                httpContext.Response.Headers.Append(HeaderNames.Vary, "Accept, Accept-Language");

                return WireEntityTag.Matches(httpContext.Request, entityTag)
                    ? TypedResults.StatusCode(StatusCodes.Status304NotModified)
                    : TypedResults.Ok(dashboards);
            }
            catch (ServiceException e) when (e is RegistryForbidden or RegistryNotAuthenticated or
                                                 ParameterForbidden or ParameterNotAuthenticated or TileForbidden or
                                                 TileNotAuthenticated)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/All: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"GET {Base}/All: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {Base}/All: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}