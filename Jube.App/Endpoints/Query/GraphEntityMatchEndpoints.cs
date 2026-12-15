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
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Query.Graph;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Query.Graph;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using GraphExceptions = Jube.Service.Exceptions.Query.Graph;

namespace Jube.App.Endpoints.Query
{
    public static class GraphEntityMatchEndpoints
    {
        private const string Base = "/api/GraphEntityMatch";

        public static void MapGraphEntityMatchEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base).RequireAuthorization().WithTags("GraphEntityMatch");

            group.MapPost("", ListAsync)
                .RequirePermission(GraphEntityMatchService.RequiredPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<List<GraphEntityMatchDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("GraphEntityMatchList");

            group.MapGet("ByNodeId/{nodeId:long}", ByNodeAsync)
                .RequirePermission(GraphEntityMatchService.RequiredPermissions)
                .Produces<List<GraphEntityMatchDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("GraphEntityMatchByNodeId");

            group.MapPost("Decide", DecideAsync)
                .RequirePermission(GraphEntityMatchService.DecidePermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<GraphEntityMatchDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("GraphEntityMatchDecide");
        }

        private static Task<IResult> ListAsync([FromBody] GraphEntityMatchListRequestDto request,
            HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ListAsync(request.DecisionId, request.Limit, token)),
                token);
        }

        private static Task<IResult> ByNodeAsync(long nodeId, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ListForNodeAsync(nodeId, token)), token);
        }

        private static Task<IResult> DecideAsync([FromBody] GraphEntityMatchDecideDto model, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.DecideAsync(model, token)), token);
        }

        private static async Task<IResult> ExecuteAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus bus,
            Func<GraphEntityMatchService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                return await action(await GraphEntityMatchService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, bus, token));
            }
            catch (Exception ex) when (ex is GraphExceptions.NotAuthenticatedException
                                           or GraphExceptions.ForbiddenException)
            {
                return TypedResults.Forbid();
            }
            catch (GraphExceptions.NotFoundException)
            {
                return TypedResults.NotFound();
            }
            catch (GraphExceptions.ConflictException ex)
            {
                return TypedResults.Conflict(ex.Message);
            }
            catch (GraphExceptions.DtoValidationException ex)
            {
                return TypedResults.BadRequest(ex.Result);
            }
            catch (ArgumentNullException)
            {
                return TypedResults.BadRequest();
            }
        }
    }
}