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
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Repository.ProcessMap;
using Jube.Process.Abstractions.Interfaces;
using Jube.Resources;
using Jube.Service.Charts;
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
                .RequirePermission(ProcessMapService.RequiredPermissions)
                .WithTags("ProcessMap");

            group.MapGet("", MapAsync)
                .Produces<ProcessMapDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessMap");

            group.MapGet("ByModelGuid/{modelGuid:guid}", MapByModelGuidAsync)
                .Produces<ProcessMapDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessMapByModelGuid");

            group.MapGet("ByCaseWorkflowGuid/{caseWorkflowGuid:guid}", MapByCaseWorkflowGuidAsync)
                .Produces<ProcessMapDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessMapByCaseWorkflowGuid");

            group.MapGet("Svg", SvgAsync)
                .Produces<string>(StatusCodes.Status200OK, "image/svg+xml")
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessMapSvg");

            group.MapGet("ByModelGuid/{modelGuid:guid}/Svg", SvgByModelGuidAsync)
                .Produces<string>(StatusCodes.Status200OK, "image/svg+xml")
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessMapByModelGuidSvg");

            group.MapGet("ByCaseWorkflowGuid/{caseWorkflowGuid:guid}/Svg", SvgByCaseWorkflowGuidAsync)
                .Produces<string>(StatusCodes.Status200OK, "image/svg+xml")
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessMapByCaseWorkflowGuidSvg");

            group.MapPost("CaseStates", CaseStatesAsync)
                .Produces<List<ProcessMapCaseStateDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessMapCaseStates");
        }

        private static Task<IResult> MapAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return GetMapAsync(service => service.GetAsync(null, token), Base, httpContext, log, dynamicEnvironment,
                stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> MapByModelGuidAsync(Guid modelGuid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return GetMapAsync(service => service.GetAsync(modelGuid, token), $"{Base}/ByModelGuid/{modelGuid}",
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> MapByCaseWorkflowGuidAsync(Guid caseWorkflowGuid, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return GetMapAsync(service => service.GetByCaseWorkflowGuidAsync(caseWorkflowGuid, token),
                $"{Base}/ByCaseWorkflowGuid/{caseWorkflowGuid}", httpContext, log, dynamicEnvironment,
                stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> SvgAsync(bool? dark, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return GetMapAsync(service => service.GetAsync(null, token), $"{Base}/Svg", httpContext, log,
                dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token,
                map => Svg(map, dark, httpContext, stringLocalizerFactory));
        }

        private static Task<IResult> SvgByModelGuidAsync(Guid modelGuid, bool? dark, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return GetMapAsync(service => service.GetAsync(modelGuid, token), $"{Base}/ByModelGuid/{modelGuid}/Svg",
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token,
                map => Svg(map, dark, httpContext, stringLocalizerFactory));
        }

        private static Task<IResult> SvgByCaseWorkflowGuidAsync(Guid caseWorkflowGuid, bool? dark,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return GetMapAsync(service => service.GetByCaseWorkflowGuidAsync(caseWorkflowGuid, token),
                $"{Base}/ByCaseWorkflowGuid/{caseWorkflowGuid}/Svg", httpContext, log, dynamicEnvironment,
                stringLocalizerFactory, serviceChangeBus, token,
                map => Svg(map, dark, httpContext, stringLocalizerFactory));
        }

        private static IResult Svg(ProcessMapDto map, bool? dark, HttpContext httpContext,
            IStringLocalizerFactory stringLocalizerFactory)
        {
            return ChartResponse.Svg(httpContext, ProcessMapChartRenderer.Render(map, dark ?? false,
                stringLocalizerFactory.Create(typeof(ProcessMapChartResources)),
                stringLocalizerFactory.Create(typeof(ProcessMapResources))[ProcessMapResources.EdgeOff].Value));
        }

        private static async Task<IResult> GetMapAsync(Func<ProcessMapService, Task<ProcessMapDto>> map, string route,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token,
            Func<ProcessMapDto, IResult> answer = null)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessMapService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token: token);

                var found = await map(service);

                return answer is null ? TypedResults.Ok(found) : answer(found);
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
                    stringLocalizerFactory, serviceChangeBus, token: token);
                var mine = new HashSet<int>();
                var engine = httpContext.RequestServices.GetService<IProcessEngine>();
                var tenants = httpContext.RequestServices.GetService<IProcessTenantMapper>();

                if (engine is null || tenants is null)
                {
                    return TypedResults.Ok(await service.CaseStatesAsync([.. caseIds.Distinct()], mine, token));
                }

                try
                {
                    var tasks = await (await ProcessTaskService.CreateAsync(dbContext, user, log,
                        stringLocalizerFactory, serviceChangeBus, engine, tenants, token)).ListAsync(token);

                    mine = [.. tasks.Where(t => t.CaseId is not null).Select(t => t.CaseId!.Value)];
                }
                catch (Exception e) when (IsTaskListUnavailable(e))
                {
                    log.Warn($"POST {Base}/CaseStates: tasks not available ({e.GetType().Name}).");
                }

                return TypedResults.Ok(await service.CaseStatesAsync([.. caseIds.Distinct()], mine, token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "POST", $"{Base}/CaseStates", user, log);
            }
        }

        public static bool IsTaskListUnavailable(Exception e)
        {
            return e is ForbiddenException or InvalidOperationException
                or Process.Abstractions.Exceptions.ProcessEngineException;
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