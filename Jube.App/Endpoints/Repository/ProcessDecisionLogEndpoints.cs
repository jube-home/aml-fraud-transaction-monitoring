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
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Repository.ProcessDecisionLog;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessDecisionLog;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessDecisionLogEndpoints
    {
        private const string Base = "/api/ProcessDecisionLog";

        public static void MapProcessDecisionLogEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ProcessDecisionLog");

            group.MapPost("Search", ListAsync)
                .RequirePermission(ProcessDecisionLogService.RequiredPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<List<ProcessDecisionLogDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessDecisionLogList");
        }

        private static async Task<IResult> ListAsync([FromBody] ProcessDecisionLogSearchDto request,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessDecisionLogService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

                return TypedResults.Ok(await service.ListAsync(request.CaseId, request.ProcessInstanceId,
                    request.DecisionKey, token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                switch (e)
                {
                    case NotAuthenticatedException:
                    case ForbiddenException:
                        if (log.IsWarnEnabled)
                        {
                            log.Warn($"GET {Base}: 403 user={user}");
                        }

                        return TypedResults.Forbid();
                    case NotFoundException:
                        return TypedResults.NotFound();
                    case DtoValidationException v:
                        return TypedResults.BadRequest(v.Result);
                    default:
                        log.Error($"GET {Base}: 500 user={user}", e);

                        return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
                }
            }
        }
    }
}