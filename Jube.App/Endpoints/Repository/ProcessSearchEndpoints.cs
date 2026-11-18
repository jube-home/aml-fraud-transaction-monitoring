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
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Repository.ProcessSearch;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Repository.ProcessSearch;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessSearchEndpoints
    {
        private const string Base = "/api/ProcessSearch";

        public static void MapProcessSearchEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ProcessSearch");

            group.MapGet("", SearchAsync)
                .Produces<ProcessSearchResultDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessSearch");

            group.MapGet("Statistics", StatisticsAsync)
                .Produces<List<ProcessStatisticsRowDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessSearchStatistics");
        }

        private static async Task<IResult> SearchAsync(
            [FromQuery] string? state, [FromQuery] string? definitionKey, [FromQuery] string? businessKey,
            [FromQuery] string? caseKeyValue, [FromQuery] string? startedUser, [FromQuery] string? waitingOn,
            [FromQuery] string? stepKey, [FromQuery] bool? overdue, [FromQuery] bool? hasIncident,
            [FromQuery] DateTime? startedFrom, [FromQuery] DateTime? startedTo, [FromQuery] DateTime? endedFrom,
            [FromQuery] DateTime? endedTo, [FromQuery] string? sort, [FromQuery] bool? desc,
            [FromQuery] string? cursor, [FromQuery] int? limit, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessSearchService.CreateAsync(dbContext, user, log, token);

                return TypedResults.Ok(await service.SearchAsync(new ProcessSearchQuery
                {
                    State = state,
                    DefinitionKey = definitionKey,
                    BusinessKey = businessKey,
                    CaseKeyValue = caseKeyValue,
                    StartedUser = startedUser,
                    WaitingOn = waitingOn,
                    StepKey = stepKey,
                    Overdue = overdue,
                    HasIncident = hasIncident,
                    StartedFrom = startedFrom,
                    StartedTo = startedTo,
                    EndedFrom = endedFrom,
                    EndedTo = endedTo,
                    Sort = sort,
                    Descending = desc,
                    Cursor = cursor,
                    Limit = limit
                }, token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "GET", Base, user, log);
            }
        }

        private static async Task<IResult> StatisticsAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessSearchService.CreateAsync(dbContext, user, log, token);

                return TypedResults.Ok(await service.StatisticsAsync(token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "GET", $"{Base}/Statistics", user, log);
            }
        }

        private static IResult Map(Exception e, string verb, string path, string? user, ILog log)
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
                case ValidationException v:
                    return TypedResults.BadRequest(v.Message);
                default:
                    log.Error($"{verb} {path}: 500 user={user}", e);

                    return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}
