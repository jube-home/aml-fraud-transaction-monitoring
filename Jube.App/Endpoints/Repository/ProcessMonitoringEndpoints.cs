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
using Jube.Dto.Repository.ProcessMonitoring;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessMonitoring;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessMonitoringEndpoints
    {
        private const string Base = "/api/ProcessMonitoring";

        public static void MapProcessMonitoringEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ProcessMonitoring");

            group.MapGet("Status", (HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
                    IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/Status", context, log, environment, bus,
                        async service => TypedResults.Ok(await service.GetStatusAsync(token)), token))
                .Produces<ProcessStatusDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessMonitoringStatus");

            group.MapGet("Outbox", ([FromQuery] int? status, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/Outbox", context, log, environment, bus,
                        async service => TypedResults.Ok(await service.ListOutboxAsync(status, token)), token))
                .Produces<List<ProcessOutboxRowDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessMonitoringOutbox");

            group.MapGet("Emissions", ([FromQuery] int? status, [FromQuery] bool? problems,
                    [FromQuery] string? businessKey, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/Emissions", context, log, environment, bus,
                        async service => TypedResults.Ok(
                            await service.ListEmissionsAsync(status, problems ?? false, businessKey, token)), token))
                .Produces<List<ProcessEmissionDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessMonitoringEmissions");

            group.MapPost("Outbox/{id:long}/Requeue", (long id, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("POST", $"{Base}/Outbox/Requeue", context, log, environment, bus,
                        async service =>
                        {
                            await service.RequeueOutboxAsync(id, token);

                            return TypedResults.NoContent();
                        }, token))
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessMonitoringRequeue");
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus serviceChangeBus,
            Func<ProcessMonitoringService, Task<IResult>> action, CancellationToken token)
        {
            var engine = httpContext.RequestServices.GetService<IProcessEngine>();
            var tenants = httpContext.RequestServices.GetService<IProcessTenantMapper>();

            if (engine is null || tenants is null)
            {
                return TypedResults.NotFound();
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessMonitoringService.CreateAsync(dbContext, user, log, serviceChangeBus, engine,
                    tenants, token);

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
