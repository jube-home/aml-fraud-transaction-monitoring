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
using Jube.Dto.Repository.Preservation;
using Jube.Dto.Repository.PreservationOperation;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Service.Exceptions.Repository.PreservationOperation;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Preservation;
using Jube.Service.Repository.PreservationOperation;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using NotFoundException = Jube.Service.Exceptions.Repository.PreservationOperation.NotFoundException;

namespace Jube.App.Endpoints.Repository
{
    public static class PreservationOperationEndpoints
    {
        private const string Base = "/api/PreservationOperation";
        private const long SmallBodyLimit = 65_536;

        public static void MapPreservationOperationEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(PreservationOperationService.RequiredPermissions)
                .WithTags("PreservationOperation");

            group.MapPost("", StartAsync)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(SmallBodyLimit))
                .Produces<PreservationOperationDto>((int)HttpStatusCode.Accepted)
                .Produces<PreservationRefusalDto>((int)HttpStatusCode.BadRequest)
                .Produces<PreservationRefusalDto>((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("PreservationOperationStart");

            group.MapGet("{guid:guid}", GetAsync)
                .Produces<PreservationOperationDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("PreservationOperationGet");

            group.MapGet("", ListAsync)
                .Produces<List<PreservationOperationDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("PreservationOperationList");

            group.MapPost("{guid:guid}/Cancel", CancelAsync)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(SmallBodyLimit))
                .Produces<PreservationOperationDto>()
                .Produces<PreservationRefusalDto>((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("PreservationOperationCancel");
        }

        private static Task<IResult> StartAsync([FromBody] PreservationOperationRequestDto model,
            HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return RunAsync("POST", async service =>
                    TypedResults.Json(await service.StartAsync(model, token), statusCode: (int)HttpStatusCode.Accepted),
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> GetAsync(Guid guid, int? waitSeconds, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return RunAsync("GET",
                async service => TypedResults.Ok(await service.GetAsync(guid, waitSeconds ?? 0, token)),
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> ListAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return RunAsync("GET list", async service => TypedResults.Ok(await service.ListAsync(token)),
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> CancelAsync(Guid guid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return RunAsync("POST Cancel", async service => TypedResults.Ok(await service.CancelAsync(guid, token)),
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static async Task<IResult> RunAsync(string route,
            Func<PreservationOperationService, Task<IResult>> action, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"{Base} {route}: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await PreservationOperationService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

                return await action(service.With(PreservationLimits.FromEnvironment(dynamicEnvironment),
                    dynamicEnvironment.AppSettings("JWTKey")));
            }
            catch (NotAuthenticatedException)
            {
                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{Base} {route}: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (NotFoundException)
            {
                return TypedResults.NotFound();
            }
            catch (ConflictException ex)
            {
                return TypedResults.Conflict(new PreservationRefusalDto { Message = ex.Message, Codes = [ex.Code] });
            }
            catch (InvalidOperationRequestException)
            {
                return TypedResults.BadRequest();
            }
            catch (WeakPasswordException)
            {
                return TypedResults.BadRequest();
            }
            catch (InvalidPreservationFileException ex)
            {
                return TypedResults.BadRequest(new PreservationRefusalDto
                {
                    Message = ex.Message, Codes = ["InvalidFile"]
                });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"{Base} {route}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}