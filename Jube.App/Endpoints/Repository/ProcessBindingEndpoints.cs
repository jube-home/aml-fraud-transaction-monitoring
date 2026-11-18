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
using Jube.Dto.Repository.ProcessBinding;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessBinding;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessBindingEndpoints
    {
        private const string Base = "/api/ProcessBinding";

        public static void MapProcessBindingEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ProcessBinding");

            group.MapGet("", (HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
                    IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("GET", Base, context, log, environment, bus,
                        async service => TypedResults.Ok(await service.ListAsync(token)), token))
                .Produces<List<ProcessBindingDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessBindingList");

            group.MapGet("{entityKind:int}/{entityGuid:guid}", (int entityKind, Guid entityGuid,
                    [FromQuery] int? decision, HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
                    CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/{entityKind}/{entityGuid}", context, log, environment, bus,
                        async service =>
                        {
                            var found = await service.GetAsync(entityKind, entityGuid, decision ?? 0, token);

                            return found is null ? TypedResults.NoContent() : (IResult)TypedResults.Ok(found);
                        }, token))
                .Produces<ProcessBindingDto>()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessBindingGet");

            group.MapPost("", ([FromBody] ProcessBindingDto request, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
                    CancellationToken token) =>
                    ExecuteAsync("POST", Base, context, log, environment, bus,
                        async service => TypedResults.Ok(await service.SaveAsync(request, token)), token))
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessBindingDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessBindingSave");

            group.MapDelete("{entityKind:int}/{entityGuid:guid}", (int entityKind, Guid entityGuid,
                    [FromQuery] int? decision, HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
                    IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("DELETE", $"{Base}/{entityKind}/{entityGuid}", context, log, environment, bus,
                        async service =>
                        {
                            await service.DeleteAsync(entityKind, entityGuid, decision ?? 0, token);

                            return TypedResults.NoContent();
                        }, token))
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessBindingDelete");
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus serviceChangeBus,
            Func<ProcessBindingService, Task<IResult>> action, CancellationToken token)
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
                var service = await ProcessBindingService.CreateAsync(dbContext, user, log, serviceChangeBus, token);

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
