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
using Jube.Dto.Repository.CaseDecisionRequest;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.CaseDecisionRequest;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Jube.App.Endpoints.Repository
{
    public static class CaseDecisionRequestEndpoints
    {
        private const string Base = "/api/CaseDecisionRequest";

        public static void MapCaseDecisionRequestEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("CaseDecisionRequest");

            group.MapGet("", ([FromQuery] int? caseId, [FromQuery] int? state, [FromQuery] int? kind,
                    HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
                    IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("GET", Base, context, log, environment, bus,
                        async service => TypedResults.Ok(await service.ListAsync(caseId, state, kind, token)), token))
                .Produces<List<CaseDecisionRequestDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseDecisionRequestList");

            group.MapGet("Waiting", (HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
                    CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/Waiting", context, log, environment, bus,
                        async service => TypedResults.Ok(await service.ListWaitingAsync(token)), token))
                .Produces<List<CaseDecisionWaitingDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseDecisionRequestWaiting");

            group.MapGet("{id:long}", (long id, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
                    CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/{id}", context, log, environment, bus,
                        async service => TypedResults.Ok(await service.GetAsync(id, token)), token))
                .Produces<CaseDecisionRequestDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("CaseDecisionRequestGet");

            group.MapGet("{id:long}/Detail", (long id, HttpContext context, ILog log,
                    DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
                    CancellationToken token) =>
                    ExecuteAsync("GET", $"{Base}/{id}/Detail", context, log, environment, bus,
                        async service => TypedResults.Ok(await service.GetDetailAsync(id, token)), token))
                .Produces<CaseDecisionRequestDetailDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("CaseDecisionRequestDetail");

            group.MapPost("{id:long}/Withdraw", (long id, [FromBody] CaseDecisionRequestWithdrawDto? request,
                    HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
                    IServiceChangeBus bus, CancellationToken token) =>
                    ExecuteAsync("POST", $"{Base}/{id}/Withdraw", context, log, environment, bus,
                        async service => TypedResults.Ok(await service.WithdrawAsync(
                            new CaseDecisionRequestWithdrawDto { Id = id, Reason = request?.Reason }, token)), token))
                .ValidateAntiforgeryForCookieSessions()
                .Produces<CaseDecisionRequestDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("CaseDecisionRequestWithdraw");
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus serviceChangeBus,
            Func<CaseDecisionRequestService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseDecisionRequestService.CreateAsync(dbContext, user, log, serviceChangeBus,
                    token);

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
