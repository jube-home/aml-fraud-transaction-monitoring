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
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Dto.Query.AskJoobyRunMonitor;
using Jube.Service.Query.AskJoobyRunMonitor;
using Jube.Service.Exceptions.Query.AskJoobyRunMonitor;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Jube.App.Endpoints.Query
{
    public static class AskJoobyRunMonitorEndpoints
    {
        private const string Base = "/api/AskJoobyRunMonitor";

        public static void MapAskJoobyRunMonitorEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("AskJoobyRunMonitor");

            group.MapGet("{rootRunId:int}", GetAsync)
                .RequirePermission(AskJoobyRunMonitorService.RequiredPermissions)
                .Produces<AskJoobyRunMonitorDetailDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyRunMonitorGet");

            group.MapGet("{rootRunId:int}/ToolCalls/{toolCallId:int}", ToolCallAsync)
                .RequirePermission(AskJoobyRunMonitorService.ControlPermissions)
                .Produces<AskJoobyRunMonitorToolCallDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyRunMonitorToolCall");
        }

        private static Task<IResult> GetAsync(int rootRunId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{rootRunId}", context, log, environment,
                async service => TypedResults.Ok(await service.GetAsync(rootRunId, token)), token);
        }

        private static Task<IResult> ToolCallAsync(int rootRunId, int toolCallId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{rootRunId}/ToolCalls/{toolCallId}", context, log, environment,
                async service => TypedResults.Ok(await service.GetToolCallAsync(rootRunId, toolCallId, token)),
                token);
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
                var service = await AskJoobyRunMonitorService.CreateAsync(dbContext, user, log,
                    httpContext.RequestServices.GetRequiredService<IStringLocalizerFactory>(),
                    settings: httpContext.RequestServices.GetService(
                            typeof(AskJooby.Settings.Interfaces.IAskJoobySettings))
                        as AskJooby.Settings.Interfaces.IAskJoobySettings, token: token);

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