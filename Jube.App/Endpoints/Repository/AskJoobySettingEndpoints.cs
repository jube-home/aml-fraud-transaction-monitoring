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
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
using Jube.Dto.Repository.AskJoobySetting;
using Jube.Resources;
using Jube.Service.Repository.AskJoobySetting;
using Jube.Service.Exceptions.Repository.AskJoobySetting;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class AskJoobySettingEndpoints
    {
        private const string Base = "/api/AskJoobySetting";

        public static void MapAskJoobySettingEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("AskJoobySetting");

            group.MapGet("", ListAsync)
                .Produces<AskJoobySettingListDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobySettingList");

            group.MapGet("ByTenantRegistryId/{tenantRegistryId:int}", ListByTenantRegistryIdAsync)
                .Produces<AskJoobySettingListDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobySettingListByTenantRegistryId");

            group.MapGet("{key}/Versions", VersionsAsync)
                .Produces<System.Collections.Generic.List<AskJoobySettingVersionDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobySettingVersions");

            group.MapGet("{key}/Versions/ByTenantRegistryId/{tenantRegistryId:int}", VersionsByTenantRegistryIdAsync)
                .Produces<System.Collections.Generic.List<AskJoobySettingVersionDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobySettingVersionsByTenantRegistryId");

            group.MapPut("{key}", SetAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobySettingViewDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("AskJoobySettingSet");

            group.MapPost("{key}/Reset", ResetAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobySettingViewDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("AskJoobySettingReset");

            group.MapPost("{key}/Revert", RevertAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobySettingViewDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("AskJoobySettingRevert");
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

        private static Task<IResult> VersionsAsync(string key, HttpContext context,
            ILog log, DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{key}/Versions", context, log, environment,
                async service => TypedResults.Ok(await service.VersionsAsync(key, null, token)),
                token);
        }

        private static Task<IResult> VersionsByTenantRegistryIdAsync(string key, int tenantRegistryId,
            HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
            CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{key}/Versions/ByTenantRegistryId/{tenantRegistryId}", context, log,
                environment,
                async service => TypedResults.Ok(await service.VersionsAsync(key, tenantRegistryId, token)),
                token);
        }

        private static Task<IResult> SetAsync(string key,
            [FromBody] AskJoobySettingChangeDto request, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("PUT", $"{Base}/{key}", context, log, environment,
                async service => TypedResults.Ok(await service.SetAsync(key, request.TenantRegistryId, request, token)),
                token);
        }

        private static Task<IResult> ResetAsync(string key,
            [FromBody] AskJoobySettingChangeDto request, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/{key}/Reset", context, log, environment,
                async service =>
                    TypedResults.Ok(await service.ResetAsync(key, request.TenantRegistryId, request, token)), token);
        }

        private static Task<IResult> RevertAsync(string key,
            [FromBody] AskJoobySettingRevertDto request, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/{key}/Revert", context, log, environment,
                async service =>
                    TypedResults.Ok(await service.RevertAsync(key, request.TenantRegistryId, request, token)), token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            Func<AskJoobySettingService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await AskJoobySettingService.CreateAsync(dbContext, user, log,
                    httpContext.RequestServices.GetRequiredService<IAskJoobySettingEnvironment>(),
                    httpContext.RequestServices.GetRequiredService<IAskJoobySettings>(),
                    httpContext.RequestServices.GetRequiredService<IStringLocalizerFactory>(),
                    httpContext.RequestServices.GetRequiredService<IServiceChangeBus>(), token);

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
