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

using Jube.Service.Reactivity.Interfaces;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Repository.AskJoobyPromptAddition;
using Jube.Service.Repository.AskJoobyPromptAddition;
using Jube.Service.Exceptions.Repository.AskJoobyPromptAddition;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Jube.App.Endpoints.Repository
{
    public static class AskJoobyPromptAdditionEndpoints
    {
        private const string Base = "/api/AskJoobyPromptAddition";

        public static void MapAskJoobyPromptAdditionEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("AskJoobyPromptAddition");

            group.MapGet("", ListAsync)
                .Produces<AskJoobyPromptAdditionListDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyPromptAdditionList");

            group.MapGet("ByTenantRegistryId/{tenantRegistryId:int}", ListByTenantRegistryIdAsync)
                .Produces<AskJoobyPromptAdditionListDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyPromptAdditionListByTenantRegistryId");

            group.MapGet("{guid:guid}/Versions", VersionsAsync)
                .Produces<List<AskJoobyPromptAdditionVersionDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyPromptAdditionVersions");

            group.MapGet("{guid:guid}/Versions/ByTenantRegistryId/{tenantRegistryId:int}",
                    VersionsByTenantRegistryIdAsync)
                .Produces<List<AskJoobyPromptAdditionVersionDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyPromptAdditionVersionsByTenantRegistryId");

            group.MapPost("", CreateAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyPromptAdditionViewDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyPromptAdditionCreate");

            group.MapPut("{guid:guid}", UpdateAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyPromptAdditionViewDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("AskJoobyPromptAdditionUpdate");

            group.MapPost("{guid:guid}/Delete", DeleteAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("AskJoobyPromptAdditionDelete");

            group.MapPost("{guid:guid}/Revert", RevertAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyPromptAdditionViewDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("AskJoobyPromptAdditionRevert");
        }

        private static Task<IResult> ListAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", Base, context, log, environment,
                async service => TypedResults.Ok(await service.ListAsync(null, token)), token);
        }

        private static Task<IResult> ListByTenantRegistryIdAsync(int tenantRegistryId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/ByTenantRegistryId/{tenantRegistryId}", context, log, environment,
                async service => TypedResults.Ok(await service.ListAsync(tenantRegistryId, token)), token);
        }

        private static Task<IResult> VersionsAsync(Guid guid, HttpContext context,
            ILog log, DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{guid}/Versions", context, log, environment,
                async service => TypedResults.Ok(await service.VersionsAsync(guid, null, token)),
                token);
        }

        private static Task<IResult> VersionsByTenantRegistryIdAsync(Guid guid, int tenantRegistryId,
            HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
            CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{guid}/Versions/ByTenantRegistryId/{tenantRegistryId}", context, log,
                environment,
                async service => TypedResults.Ok(await service.VersionsAsync(guid, tenantRegistryId, token)),
                token);
        }

        private static Task<IResult> CreateAsync(
            [FromBody] AskJoobyPromptAdditionChangeDto request, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("POST", Base, context, log, environment,
                async service =>
                    TypedResults.Ok(await service.CreateAdditionAsync(request.TenantRegistryId, request, token)),
                token);
        }

        private static Task<IResult> UpdateAsync(Guid guid,
            [FromBody] AskJoobyPromptAdditionChangeDto request, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("PUT", $"{Base}/{guid}", context, log, environment,
                async service =>
                    TypedResults.Ok(await service.UpdateAsync(guid, request.TenantRegistryId, request, token)),
                token);
        }

        private static Task<IResult> DeleteAsync(Guid guid,
            [FromBody] AskJoobyPromptAdditionRemoveDto request, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/{guid}/Delete", context, log, environment,
                async service =>
                {
                    await service.DeleteAsync(guid, request.TenantRegistryId, request, token);

                    return TypedResults.NoContent();
                }, token);
        }

        private static Task<IResult> RevertAsync(Guid guid,
            [FromBody] AskJoobyPromptAdditionRevertDto request, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/{guid}/Revert", context, log, environment,
                async service =>
                    TypedResults.Ok(await service.RevertAsync(guid, request.TenantRegistryId, request, token)),
                token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            Func<AskJoobyPromptAdditionService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await AskJoobyPromptAdditionService.CreateAsync(dbContext, user, log,
                    httpContext.RequestServices.GetRequiredService<IStringLocalizerFactory>(),
                    httpContext.RequestServices.GetRequiredService<IServiceChangeBus>(), null, token);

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
            catch (Exception e)
            {
                log.Error($"{method} {route}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}
