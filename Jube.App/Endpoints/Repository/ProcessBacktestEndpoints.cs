/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Repository.ProcessBacktest;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessBacktest;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessBacktestEndpoints
    {
        private const string Base = "/api/ProcessBacktest";
        private const int BodyLimit = 2_500_000;

        public static void MapProcessBacktestEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(ProcessBacktestService.RequiredPermissions)
                .WithTags("ProcessBacktest");

            group.MapGet("Scopes", ScopesAsync)
                .Produces<List<ProcessBacktestWorkflowDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessBacktestScopes");

            group.MapPost("", RunAsync)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(BodyLimit))
                .Produces<ProcessBacktestResultDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessBacktestRun");

            group.MapPost("Version/{versionId:int}", RunVersionAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessBacktestResultDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("ProcessBacktestRunVersion");
        }

        private static Task<IResult> ScopesAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Scopes", httpContext, log, dynamicEnvironment,
                stringLocalizerFactory, serviceChangeBus,
                async service => TypedResults.Ok(await service.ScopesAsync(token)), token);
        }

        private static Task<IResult> RunAsync([FromBody] ProcessBacktestRequestDto request, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("POST", Base, httpContext, log, dynamicEnvironment,
                stringLocalizerFactory, serviceChangeBus,
                async service => TypedResults.Ok(await service.RunAsync(request, token)), token);
        }

        private static Task<IResult> RunVersionAsync(int versionId,
            [FromBody] ProcessBacktestVersionRequestDto request, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/Version/{versionId}", httpContext, log, dynamicEnvironment,
                stringLocalizerFactory, serviceChangeBus,
                async service => TypedResults.Ok(await service.RunVersionAsync(versionId, request, token)), token);
        }

        private static async Task<IResult> ExecuteAsync(string verb, string path, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, Func<ProcessBacktestService, Task<IResult>> action,
            CancellationToken token)
        {
            var guard = httpContext.RequestServices.GetService<IProcessDefinitionGuard>();

            if (guard is null)
            {
                return TypedResults.NotFound();
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessBacktestService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, guard, null, token);

                return await action(service);
            }
            catch (Exception e) when (e is not OperationCanceledException)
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
                    case NotFoundException:
                        return TypedResults.NotFound();
                    case ConflictException conflict:
                        return TypedResults.Conflict(conflict.Message);
                    default:
                        log.Error($"{verb} {path}: 500 user={user}", e);

                        return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
                }
            }
        }
    }
}
