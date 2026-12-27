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
using Jube.Dto.Repository.ProcessBinding;
using Jube.Dto.Repository.ProcessHook;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessHook;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessHookEndpoints
    {
        private const string Base = "/api/ProcessHook";

        public static void MapProcessHookEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(ProcessHookService.RequiredPermissions)
                .WithTags("ProcessHook");

            group.MapGet("", ListAsync)
                .Produces<List<ProcessHookDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookList");

            group.MapGet("Events", ListEventsAsync)
                .Produces<List<ProcessHookEventDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookListEvents");

            group.MapGet("Processes", ProcessesAsync)
                .Produces<List<ProcessBindingProcessDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookProcesses");

            group.MapGet("ByScopeId/{scopeId:int}", ListByScopeIdAsync)
                .Produces<List<ProcessHookDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookListByScopeId");

            group.MapGet("{id:int}", GetAsync)
                .Produces<ProcessHookDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookGet");

            group.MapPost("", SaveAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessHookDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookSave");

            group.MapPut("", UpdateAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessHookDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookUpdate");

            group.MapDelete("{id:int}", DeleteAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookDelete");
        }

        private static Task<IResult> ListAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", Base, context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ListAsync(token)), token);
        }

        private static Task<IResult> ListEventsAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Events", context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ListEventsAsync(token)), token);
        }

        private static Task<IResult> ProcessesAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Processes", context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ProcessesAsync(token)), token);
        }

        private static Task<IResult> ListByScopeIdAsync(int scopeId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/ByScopeId/{scopeId}", context, log, environment, stringLocalizerFactory,
                bus,
                async service => TypedResults.Ok(await service.ListByCaseWorkflowIdAsync(scopeId, token)), token);
        }

        private static Task<IResult> GetAsync(int id, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{id}", context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.GetAsync(id, token)), token);
        }

        private static Task<IResult> SaveAsync([FromBody] ProcessHookDto request, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", Base, context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.SaveAsync(request, token)), token);
        }

        private static Task<IResult> UpdateAsync([FromBody] ProcessHookDto request, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("PUT", Base, context, log, environment, stringLocalizerFactory, bus,
                async service =>
                {
                    if (request.Id == 0)
                    {
                        return TypedResults.BadRequest();
                    }

                    return TypedResults.Ok(await service.SaveAsync(request, token));
                }, token);
        }

        private static Task<IResult> DeleteAsync(int id, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("DELETE", $"{Base}/{id}", context, log, environment, stringLocalizerFactory, bus,
                async service =>
                {
                    await service.DeleteAsync(id, token);

                    return TypedResults.NoContent();
                }, token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Func<ProcessHookService, Task<IResult>> action, CancellationToken token)
        {
            if (httpContext.RequestServices.GetService<IProcessEngine>() is null)
            {
                return TypedResults.NotFound();
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessHookService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

                return await action(service);
            }
            catch (NotAuthenticatedException)
            {
                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{method} {route}: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (NotFoundException)
            {
                return TypedResults.NotFound();
            }
            catch (ConflictException ex)
            {
                return TypedResults.Conflict(ex.Message);
            }
            catch (DtoValidationException ex)
            {
                return TypedResults.BadRequest(ex.Result);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"{method} {route}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}