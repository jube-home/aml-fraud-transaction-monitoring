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
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Repository.ProcessMap;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessMap;
using Jube.Service.Repository.ProcessTask;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessMapEndpoints
    {
        private const string Base = "/api/ProcessMap";

        public static void MapProcessMapEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ProcessMap");

            group.MapGet("", MapAsync)
                .Produces<ProcessMapDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessMap");

            group.MapGet("ByModelGuid/{modelGuid:guid}", MapByModelGuidAsync)
                .Produces<ProcessMapDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessMapByModelGuid");

            group.MapPost("CaseStates", CaseStatesAsync)
                .Produces<List<ProcessCaseStateDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessMapCaseStates");
        }

        private static Task<IResult> MapAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return GetMapAsync(null, Base, httpContext, log, dynamicEnvironment, stringLocalizerFactory,
                serviceChangeBus, token);
        }

        private static Task<IResult> MapByModelGuidAsync(Guid modelGuid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return GetMapAsync(modelGuid, $"{Base}/ByModelGuid/{modelGuid}", httpContext, log, dynamicEnvironment,
                stringLocalizerFactory, serviceChangeBus, token);
        }

        private static async Task<IResult> GetMapAsync(Guid? modelGuid, string route, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessMapService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

                return TypedResults.Ok(await service.GetAsync(modelGuid, token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "GET", route, user, log);
            }
        }

        private static async Task<IResult> CaseStatesAsync([FromBody] List<int> caseIds, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus serviceChangeBus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            if (caseIds is null)
            {
                return TypedResults.BadRequest("A list of case ids is needed.");
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessMapService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token);
                var mine = new HashSet<int>();
                var engine = httpContext.RequestServices.GetService<IProcessEngine>();
                var tenants = httpContext.RequestServices.GetService<IProcessTenantMapper>();

                if (engine is not null && tenants is not null)
                {
                    try
                    {
                        var tasks = await (await ProcessTaskService.CreateAsync(dbContext, user, log,
                            stringLocalizerFactory, serviceChangeBus, engine, tenants, token)).ListAsync(token);

                        mine = tasks.Where(t => t.CaseId is not null).Select(t => t.CaseId!.Value).ToHashSet();
                    }
                    catch (Exception e) when (IsTaskListUnavailable(e))
                    {
                        log.Warn($"POST {Base}/CaseStates: tasks not available ({e.GetType().Name}).");
                    }
                }

                return TypedResults.Ok(await service.CaseStatesAsync(caseIds.Distinct().ToList(), mine, token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "POST", $"{Base}/CaseStates", user, log);
            }
        }

        public static bool IsTaskListUnavailable(Exception e)
        {
            return e is ForbiddenException or InvalidOperationException
                or Jube.Process.Abstractions.Exceptions.ProcessEngineException;
        }

        private static IResult Map(Exception e, string verb, string path, string user, ILog log)
        {
            switch (e)
            {
                case NotAuthenticatedException:
                case ForbiddenException:
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"{verb} {path}: 403 user={user}");
                    }

                    return TypedResults.Forbid();
                case DtoValidationException v:
                    return TypedResults.BadRequest(v.Result);
                default:
                    log.Error($"{verb} {path}: 500 user={user}", e);

                    return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}
