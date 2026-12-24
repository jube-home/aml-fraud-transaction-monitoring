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
using Jube.App.Code.Authorization;
using Jube.Data.Context;
using Jube.Dto.Repository.FirstResponderThreshold;
using Jube.Service.Exceptions.Repository.FirstResponderThreshold;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.FirstResponderThreshold;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class FirstResponderThresholdEndpoints
    {
        private const string Base = "/api/FirstResponderThreshold";
        private const long MaxJsonBodyBytes = 16 * 1024;

        public static void MapFirstResponderThresholdEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequireLandlord()
                .WithTags("FirstResponderThreshold");

            group.MapGet("", ListAsync)
                .Produces<FirstResponderThresholdListDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("FirstResponderThresholdList");

            group.MapGet("{key}/Versions", VersionsAsync)
                .Produces<List<FirstResponderThresholdVersionDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("FirstResponderThresholdVersions");

            group.MapPut("{key}", SetAsync)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<FirstResponderThresholdViewDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("FirstResponderThresholdSet");

            group.MapPost("{key}/Reset", ResetAsync)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<FirstResponderThresholdViewDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("FirstResponderThresholdReset");

            group.MapPost("{key}/Revert", RevertAsync)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<FirstResponderThresholdViewDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("FirstResponderThresholdRevert");
        }

        private static Task<IResult> ListAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", Base, context, log, environment,
                async service => TypedResults.Ok(await service.ListAsync(token)), token);
        }

        private static Task<IResult> VersionsAsync(string key, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{key}/Versions", context, log, environment,
                async service => TypedResults.Ok(await service.VersionsAsync(key, token)), token);
        }

        private static Task<IResult> SetAsync(string key, [FromBody] FirstResponderThresholdChangeDto request,
            HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("PUT", $"{Base}/{key}", context, log, environment,
                async service => TypedResults.Ok(await service.SetAsync(key, request, token)), token);
        }

        private static Task<IResult> ResetAsync(string key, [FromBody] FirstResponderThresholdChangeDto request,
            HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/{key}/Reset", context, log, environment,
                async service => TypedResults.Ok(await service.ResetAsync(key, request, token)), token);
        }

        private static Task<IResult> RevertAsync(string key, [FromBody] FirstResponderThresholdRevertDto request,
            HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/{key}/Revert", context, log, environment,
                async service => TypedResults.Ok(await service.RevertAsync(key, request, token)), token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            Func<FirstResponderThresholdService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await FirstResponderThresholdService.CreateAsync(dbContext, user, log,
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
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"{method} {route}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}