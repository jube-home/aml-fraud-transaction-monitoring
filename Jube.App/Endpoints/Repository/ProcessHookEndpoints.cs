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
using Jube.Data.Context;
using Jube.Dto.Repository.ProcessHook;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessHook;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Jube.Process.Abstractions.Interfaces;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessHookEndpoints
    {
        private const string Base = "/api/ProcessHook";

        public static void MapProcessHookEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ProcessHook");

            group.MapGet("", (HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
                    IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("GET", Base, context, log, environment, bus,
                        async service => TypedResults.Ok(await service.ListAsync(token)), token))
                .Produces<List<ProcessHookDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookList");

            group.MapGet("Events", (HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
                    IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/Events", context, log, environment, bus,
                        async service => TypedResults.Ok(await service.ListEventsAsync(token)), token))
                .Produces<List<ProcessEventDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookListEvents");

            group.MapGet("{id:int}", (int id, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/{id}", context, log, environment, bus,
                        async service => TypedResults.Ok(await service.GetAsync(id, token)), token))
                .Produces<ProcessHookDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookGet");

            group.MapPost("", ([FromBody] ProcessHookDto request, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
                    CancellationToken token) =>
                    ExecuteAsync("POST", Base, context, log, environment, bus,
                        async service => TypedResults.Ok(await service.SaveAsync(request, token)), token))
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessHookDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookSave");

            group.MapPut("", ([FromBody] ProcessHookDto request, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
                    CancellationToken token) =>
                    ExecuteAsync("PUT", Base, context, log, environment, bus,
                        async service =>
                        {
                            if (request.Id == 0)
                            {
                                throw new ValidationException("An update names the hook it changes.");
                            }

                            return TypedResults.Ok(await service.SaveAsync(request, token));
                        }, token))
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessHookDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookUpdate");

            group.MapDelete("{id:int}", (int id, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("DELETE", $"{Base}/{id}", context, log, environment, bus,
                        async service =>
                        {
                            await service.DeleteAsync(id, token);

                            return TypedResults.NoContent();
                        }, token))
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessHookDelete");
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus serviceChangeBus,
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
                var service = await ProcessHookService.CreateAsync(dbContext, user, log, serviceChangeBus, token);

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
            catch (ValidationException ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                log.Error($"{method} {route}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}
