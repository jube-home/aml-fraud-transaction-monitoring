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

using Microsoft.Extensions.Localization;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.AskJooby.Control.Interfaces;
using Jube.AskJooby.Security;
using Jube.Data.Context;
using Jube.Dto.Query.AskJoobyRunMonitor;
using Jube.Service.AskJoobyTurnControl;
using Jube.Service.Exceptions.Query.AskJoobyRunMonitor;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Jube.App.Endpoints
{
    public static class AskJoobyTurnControlEndpoints
    {
        private const string MonitorBase = "/api/AskJoobyRunMonitor";
        private const string ConversationBase = "/api/AskJoobyConversation";

        public static void MapAskJoobyTurnControlEndpoints(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost($"{MonitorBase}/{{rootRunId:int}}/Stop", AskJoobyRunMonitorStopAsync)
                .RequireAuthorization()
                .RequirePermission([AskJoobyTurnControlService.ControlPermission, AskJoobyPermissions.Access])
                .WithTags("AskJoobyRunMonitor")
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyRunMonitorControlResultDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyRunMonitorStop");

            endpoints.MapPost($"{MonitorBase}/{{rootRunId:int}}/Steer", AskJoobyRunMonitorSteerAsync)
                .RequireAuthorization()
                .RequirePermission([AskJoobyTurnControlService.ControlPermission, AskJoobyPermissions.Access])
                .WithTags("AskJoobyRunMonitor")
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyRunMonitorControlResultDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyRunMonitorSteer");

            endpoints.MapPost($"{ConversationBase}/{{id:int}}/Stop", AskJoobyConversationStopAsync)
                .RequireAuthorization()
                .RequirePermission([AskJoobyPermissions.Access])
                .WithTags("AskJoobyConversation")
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyRunMonitorControlResultDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyConversationStop");
        }

        private static Task<IResult> AskJoobyRunMonitorStopAsync(int rootRunId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{MonitorBase}/{rootRunId}/Stop", context, log, environment,
                async service => TypedResults.Ok(await service.StopAsync(rootRunId, token)), token);
        }

        private static Task<IResult> AskJoobyRunMonitorSteerAsync(int rootRunId,
            [FromBody] AskJoobyRunMonitorSteerDto request, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{MonitorBase}/{rootRunId}/Steer", context, log, environment,
                async service => TypedResults.Ok(await service.SteerAsync(rootRunId, request?.Text, token)),
                token);
        }

        private static Task<IResult> AskJoobyConversationStopAsync(int id, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{ConversationBase}/{id}/Stop", context, log, environment,
                async service => TypedResults.Ok(await service.StopConversationAsync(id, token)), token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            Func<AskJoobyTurnControlService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await AskJoobyTurnControlService.CreateAsync(dbContext, user, log,
                    httpContext.RequestServices.GetRequiredService<IStringLocalizerFactory>(),
                    httpContext.RequestServices.GetService<ILiveTurnRegistry>(),
                    httpContext.RequestServices.GetService<IServiceChangeBus>(), token: token);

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