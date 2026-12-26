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
using FluentValidation.Results;
using Jube.App.Code;
using Jube.Data.Helpers.Exceptions;
using Jube.Data.Context;
using Jube.Dto.Repository.GraphRegistryEdge;
using Jube.Service.Exceptions.Repository.GraphRegistryEdge;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.GraphRegistryEdge;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class GraphRegistryEdgeEndpoints
    {
        private const string Base = "/api/GraphRegistryEdge";

        public static void MapGraphRegistryEdgeEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("GraphRegistryEdge");

            group.MapGet("", GetAsync)
                .RequirePermission(GraphRegistryEdgeService.ListPermissions)
                .Produces<List<GraphRegistryEdgeDto>>()
                .WithName("GraphRegistryEdgeList");

            group.MapGet("ByGraphRegistryId/{graphRegistryId:int}", GetByGraphRegistryIdAsync)
                .RequirePermission(GraphRegistryEdgeService.ListPermissions)
                .Produces<List<GraphRegistryEdgeDto>>()
                .WithName("GraphRegistryEdgeListByGraphRegistryId");

            group.MapGet("Keys", KeysAsync)
                .RequirePermission(GraphRegistryEdgeService.WritePermissions)
                .Produces<List<GraphRegistryEdgeKeyDto>>()
                .WithName("GraphRegistryEdgeKeys");

            group.MapGet("Models", ModelsAsync)
                .RequirePermission(GraphRegistryEdgeService.WritePermissions)
                .Produces<List<GraphRegistryEdgeModelDto>>()
                .WithName("GraphRegistryEdgeModels");

            group.MapGet("Fields/{modelGuid:guid}", FieldsAsync)
                .RequirePermission(GraphRegistryEdgeService.WritePermissions)
                .Produces<List<GraphRegistryEdgeFieldDto>>()
                .WithName("GraphRegistryEdgeFields");

            group.MapGet("Nodes/{graphRegistryId:int}", NodesAsync)
                .RequirePermission(GraphRegistryEdgeService.WritePermissions)
                .Produces<List<GraphRegistryEdgeNodeDto>>()
                .WithName("GraphRegistryEdgeNodes");

            group.MapGet("Icons", IconsAsync)
                .RequirePermission(GraphRegistryEdgeService.WritePermissions)
                .Produces<List<GraphRegistryEdgeIconDto>>()
                .WithName("GraphRegistryEdgeIcons");

            group.MapGet("{id:int}", GetByIdAsync)
                .RequirePermission(GraphRegistryEdgeService.ReadPermissions)
                .Produces<GraphRegistryEdgeDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("GraphRegistryEdgeGetById");

            group.MapPost("", InsertAsync)
                .RequirePermission(GraphRegistryEdgeService.WritePermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<GraphRegistryEdgeDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .WithName("GraphRegistryEdgeCreate");

            group.MapPut("", UpdateAsync)
                .RequirePermission(GraphRegistryEdgeService.WritePermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<GraphRegistryEdgeDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("GraphRegistryEdgeUpdate");

            group.MapDelete("{id:int}", DeleteAsync)
                .RequirePermission(GraphRegistryEdgeService.WritePermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("GraphRegistryEdgeDelete");
        }

        private static Task<IResult> GetAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", Base, httpContext, log, dynamicEnvironment, stringLocalizerFactory,
                serviceChangeBus, async service => TypedResults.Ok(await service.GetAsync(token)), token);
        }

        private static Task<IResult> GetByGraphRegistryIdAsync(int graphRegistryId, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/ByGraphRegistryId/{graphRegistryId}", httpContext, log,
                dynamicEnvironment, stringLocalizerFactory,
                serviceChangeBus,
                async service => TypedResults.Ok(await service.GetByGraphRegistryIdAsync(graphRegistryId, token)),
                token);
        }

        private static Task<IResult> IconsAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Icons", httpContext, log, dynamicEnvironment, stringLocalizerFactory,
                serviceChangeBus, service => Task.FromResult<IResult>(TypedResults.Ok(service.Icons())), token);
        }

        private static Task<IResult> KeysAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Keys", httpContext, log, dynamicEnvironment, stringLocalizerFactory,
                serviceChangeBus, async service => TypedResults.Ok(await service.KeysAsync(token)), token);
        }

        private static Task<IResult> ModelsAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Models", httpContext, log, dynamicEnvironment, stringLocalizerFactory,
                serviceChangeBus, async service => TypedResults.Ok(await service.ModelsAsync(token)), token);
        }

        private static Task<IResult> FieldsAsync(Guid modelGuid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Fields/{modelGuid}", httpContext, log, dynamicEnvironment,
                stringLocalizerFactory,
                serviceChangeBus, async service => TypedResults.Ok(await service.FieldsAsync(modelGuid, token)), token);
        }

        private static Task<IResult> NodesAsync(int graphRegistryId, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Nodes/{graphRegistryId}", httpContext, log, dynamicEnvironment,
                stringLocalizerFactory,
                serviceChangeBus, async service => TypedResults.Ok(await service.NodesAsync(graphRegistryId, token)),
                token);
        }

        private static Task<IResult> GetByIdAsync(int id, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{id}", httpContext, log, dynamicEnvironment, stringLocalizerFactory,
                serviceChangeBus, async service => await service.GetByIdAsync(id, token) is { } dto
                    ? TypedResults.Ok(dto)
                    : TypedResults.NotFound(), token);
        }

        private static Task<IResult> InsertAsync([FromBody] GraphRegistryEdgeDto model, HttpContext httpContext,
            ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("POST", Base, httpContext, log, dynamicEnvironment, stringLocalizerFactory,
                serviceChangeBus, async service => TypedResults.Ok(await service.InsertAsync(model, token)), token);
        }

        private static Task<IResult> UpdateAsync([FromBody] GraphRegistryEdgeDto model, HttpContext httpContext,
            ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("PUT", Base, httpContext, log, dynamicEnvironment, stringLocalizerFactory,
                serviceChangeBus, async service => TypedResults.Ok(await service.UpdateAsync(model, token)), token);
        }

        private static Task<IResult> DeleteAsync(int id, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("DELETE", $"{Base}/{id}", httpContext, log, dynamicEnvironment, stringLocalizerFactory,
                serviceChangeBus, async service =>
                {
                    await service.DeleteAsync(id, token);

                    return TypedResults.NoContent();
                }, token);
        }

        private static Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, Func<GraphRegistryEdgeService, Task<IResult>> action,
            CancellationToken token)
        {
            return GuardAsync(method, route, httpContext, log, dynamicEnvironment, async dbContext =>
            {
                var service = await GraphRegistryEdgeService.CreateAsync(dbContext, httpContext.User.Identity?.Name,
                    log,
                    stringLocalizerFactory, serviceChangeBus, token);

                return await action(service);
            });
        }

        private static async Task<IResult> GuardAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, Func<DbContext, Task<IResult>> action)
        {
            var user = httpContext.User.Identity?.Name;
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                return await action(dbContext);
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
            catch (DtoValidationException ex)
            {
                return TypedResults.BadRequest(ex.Result);
            }
            catch (NotFoundException)
            {
                return TypedResults.NotFound();
            }
            catch (VersionConflictException ex)
            {
                return TypedResults.Conflict(ex.Message);
            }
            catch (ArgumentNullException)
            {
                return TypedResults.BadRequest();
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