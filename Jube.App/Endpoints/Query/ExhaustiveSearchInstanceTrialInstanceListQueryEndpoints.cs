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
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Dto.Query.ExhaustiveSearchInstanceTrialInstanceListQuery;
using Jube.Service.Exceptions.Query.ExhaustiveSearchInstanceTrialInstanceListQuery;
using Jube.Service.Query.ExhaustiveSearchInstanceTrialInstanceListQuery;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Query
{
    public static class ExhaustiveSearchInstanceTrialInstanceListQueryEndpoints
    {
        private const string Base = "/api/GetExhaustiveSearchInstanceTrialInstanceListQuery";
        private const string DetailBase = "/api/GetExhaustiveSearchInstanceTrialInstanceDetail";

        public static void MapExhaustiveSearchInstanceTrialInstanceListQueryEndpoints(
            this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ExhaustiveSearchInstanceTrialInstanceListQuery");

            group.MapGet("{id:int}", GetAsync)
                .RequirePermission(ExhaustiveSearchInstanceTrialInstanceListQueryService.RequiredPermissions)
                .Produces<List<ExhaustiveSearchInstanceTrialInstanceListQueryDto>>()
                .WithName("ExhaustiveSearchInstanceTrialInstanceListQueryGet");

            var detailGroup = endpoints.MapGroup(DetailBase)
                .RequireAuthorization()
                .WithTags("ExhaustiveSearchInstanceTrialInstanceListQuery");

            detailGroup.MapGet("{id:int}", GetDetailAsync)
                .RequirePermission(ExhaustiveSearchInstanceTrialInstanceListQueryService.RequiredPermissions)
                .Produces<ExhaustiveSearchInstanceTrialInstanceListQueryDetailDto>()
                .WithName("ExhaustiveSearchInstanceTrialInstanceDetailGet");
        }

        private static async Task<IResult> GetAsync(int id, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"GET {Base}/{id}: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ExhaustiveSearchInstanceTrialInstanceListQueryService.CreateAsync(dbContext,
                    user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

                return TypedResults.Ok(await service.GetAsync(id, token));
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/{id}: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/{id}: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"GET {Base}/{id}: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {Base}/{id}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> GetDetailAsync(int id, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"GET {DetailBase}/{id}: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ExhaustiveSearchInstanceTrialInstanceListQueryService.CreateAsync(dbContext,
                    user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

                var result = await service.GetDetailAsync(id, token);

                return result is null ? TypedResults.NotFound() : TypedResults.Ok(result);
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {DetailBase}/{id}: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {DetailBase}/{id}: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"GET {DetailBase}/{id}: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {DetailBase}/{id}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}