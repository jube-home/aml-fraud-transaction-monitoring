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

using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.Data.Context;
using Jube.Dto.Repository.ProcessHook;
using Jube.Dto.Repository.ProcessTrigger;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessHook;
using Jube.Service.Repository.ProcessTrigger;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessTriggerEndpoints
    {
        private const string Base = "/api/ProcessTrigger";

        public static void MapProcessTriggerEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ProcessTrigger");

            group.MapGet("ByDefinitionKey/{definitionKey}", ListAsync)
                .RequirePermission(ProcessTriggerService.RequiredPermissions)
                .Produces<List<ProcessTriggerDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessTriggerList");

            group.MapPost("", AddAsync)
                .RequirePermission(ProcessHookService.RequiredPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessHookDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessTriggerAddHook");
        }

        private static async Task<IResult> ListAsync(string definitionKey, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus serviceChangeBus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessTriggerService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

                return TypedResults.Ok(await service.ListAsync(definitionKey, token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "GET", $"{Base}/ByDefinitionKey/{definitionKey}", user, log);
            }
        }

        private static async Task<IResult> AddAsync([FromBody] ProcessTriggerRequestDto request,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IServiceChangeBus serviceChangeBus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessTriggerService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

                return TypedResults.Ok(await service.AddHookAsync(request, token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "POST", Base, user, log);
            }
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
                case NotFoundException:
                    return TypedResults.NotFound();
                case ConflictException c:
                    return TypedResults.Conflict(c.Message);
                case DtoValidationException v:
                    return TypedResults.BadRequest(v.Result);
                default:
                    log.Error($"{verb} {path}: 500 user={user}", e);

                    return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}
