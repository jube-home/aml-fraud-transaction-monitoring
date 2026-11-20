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
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.AskJoobyRunMonitor;
using Jube.Service.AskJoobyRunMonitor;
using Jube.Service.AskJoobyRunMonitor.Models;
using Jube.Service.Exceptions.AskJoobyRunMonitor;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Jube.App.Endpoints
{
    public static class AskJoobyRunMonitorEndpoints
    {
        private const string Base = "/api/AskJoobyRunMonitor";

        public static void MapAskJoobyRunMonitorEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("AskJoobyRunMonitor");

            group.MapGet("", ([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string state,
                    [FromQuery] string stopReason, [FromQuery] string agent, [FromQuery] string user,
                    [FromQuery] int? tenantRegistryId, [FromQuery] string health,
                    [FromQuery] int? minDurationSeconds, [FromQuery] long? minTokens, [FromQuery] int? afterId,
                    [FromQuery] int? pageSize, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, CancellationToken token) =>
                    ExecuteAsync("GET", Base, context, log, environment,
                        async service => TypedResults.Ok(await service.ListAsync(
                            new AskJoobyRunMonitorFilter(from, to, state, stopReason, agent, user, tenantRegistryId,
                                health, minDurationSeconds, minTokens, afterId, pageSize), token)), token))
                .Produces<AskJoobyRunMonitorListDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyRunMonitorList");

            group.MapGet("Live", (HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
                    CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/Live", context, log, environment,
                        async service => TypedResults.Ok(await service.ListAsync(
                            new AskJoobyRunMonitorFilter(State: "Live", PageSize: AskJoobyRunMonitorService.MaximumPageSize),
                            token)), token))
                .Produces<AskJoobyRunMonitorListDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyRunMonitorLive");

            group.MapGet("{rootRunId:int}", (int rootRunId, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/{rootRunId}", context, log, environment,
                        async service => TypedResults.Ok(await service.GetAsync(rootRunId, token)), token))
                .Produces<AskJoobyRunMonitorDetailDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyRunMonitorGet");

            group.MapGet("{rootRunId:int}/ToolCalls/{toolCallId:int}", (int rootRunId, int toolCallId,
                    HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
                    CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/{rootRunId}/ToolCalls/{toolCallId}", context, log, environment,
                        async service => TypedResults.Ok(await service.GetToolCallAsync(rootRunId, toolCallId, token)),
                        token))
                .Produces<AskJoobyRunMonitorToolCallDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyRunMonitorToolCall");
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            Func<AskJoobyRunMonitorService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await AskJoobyRunMonitorService.CreateAsync(dbContext, user, log, token: token,
                    settings: httpContext.RequestServices.GetService(typeof(Jube.AskJooby.Settings.Interfaces.IAskJoobySettings))
                        as Jube.AskJooby.Settings.Interfaces.IAskJoobySettings);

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
