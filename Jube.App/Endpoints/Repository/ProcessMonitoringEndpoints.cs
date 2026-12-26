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
using Jube.Dto.Repository.ProcessMonitoring;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessMonitoring;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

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

            group.MapGet("Status", StatusAsync)
                .RequirePermission(ProcessMonitoringService.RequiredPermissions)
                .Produces<ProcessMonitoringStatusDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessMonitoringStatus");

            group.MapGet("Outbox", OutboxAsync)
                .RequirePermission(ProcessMonitoringService.RequiredPermissions)
                .Produces<List<ProcessMonitoringOutboxRowDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessMonitoringOutbox");

            group.MapGet("Outbox/ByStatusId/{statusId:int}", OutboxByStatusIdAsync)
                .RequirePermission(ProcessMonitoringService.RequiredPermissions)
                .Produces<List<ProcessMonitoringOutboxRowDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessMonitoringOutboxByStatusId");

            group.MapPost("Emissions/Search", EmissionsAsync)
                .RequirePermission(ProcessMonitoringService.RequiredPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<List<ProcessMonitoringEmissionDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessMonitoringEmissions");

            group.MapPost("Outbox/{id:long}/Requeue", RequeueAsync)
                .RequirePermission(ProcessMonitoringService.RequeuePermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessMonitoringRequeue");
        }

        private static Task<IResult> StatusAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Status", context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.GetStatusAsync(token)), token);
        }

        private static Task<IResult> OutboxAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Outbox", context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ListOutboxAsync(null, token)), token);
        }

        private static Task<IResult> OutboxByStatusIdAsync(int statusId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Outbox/ByStatusId/{statusId}", context, log, environment,
                stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ListOutboxAsync(statusId, token)), token);
        }

        private static Task<IResult> EmissionsAsync([FromBody] ProcessMonitoringEmissionSearchDto request,
            HttpContext context,
            ILog log, DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/Emissions/Search", context, log, environment, stringLocalizerFactory,
                bus,
                async service => TypedResults.Ok(
                    await service.ListEmissionsAsync(request.StatusId, request.Problems, request.BusinessKey, token)),
                token);
        }

        private static Task<IResult> RequeueAsync(long id, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/Outbox/Requeue", context, log, environment, stringLocalizerFactory,
                bus,
                async service =>
                {
                    await service.RequeueOutboxAsync(id, token);

                    return TypedResults.NoContent();
                }, token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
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
                var service = await ProcessMonitoringService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, engine, tenants, token);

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