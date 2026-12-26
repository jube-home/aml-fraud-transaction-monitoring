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
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Repository.Preservation;
using Jube.Dto.Repository.PreservationPackage;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Service.Exceptions.Repository.PreservationPackage;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Preservation;
using Jube.Service.Repository.PreservationPackage;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NotFoundException = Jube.Service.Exceptions.Repository.PreservationPackage.NotFoundException;

namespace Jube.App.Endpoints.Repository
{
    public static class PreservationPackageEndpoints
    {
        private const string Base = "/api/PreservationPackage";
        private const long SmallBodyLimit = 65_536;

        public static void MapPreservationPackageEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var environment = endpoints.ServiceProvider.GetService<DynamicEnvironment.DynamicEnvironment>();

            var chunkLimit = (environment == null
                ? PreservationLimits.Default
                : PreservationLimits.FromEnvironment(environment)).UploadChunkBytes / 3 * 4 + SmallBodyLimit;

            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(PreservationPackageService.RequiredPermissions)
                .WithTags("PreservationPackage");

            group.MapPost("", CreateAsync)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(SmallBodyLimit))
                .Produces<PreservationPackageDto>((int)HttpStatusCode.Created)
                .Produces<PreservationRefusalDto>((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.RequestEntityTooLarge)
                .WithName("PreservationPackageCreate");

            group.MapPut("{guid:guid}/Chunk", AppendAsync)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(chunkLimit))
                .Produces<PreservationPackageDto>()
                .Produces<PreservationRefusalDto>((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.RequestEntityTooLarge)
                .WithName("PreservationPackageAppend");

            group.MapPost("{guid:guid}/Complete", CompleteAsync)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(SmallBodyLimit))
                .Produces<PreservationPackageDto>()
                .Produces<PreservationRefusalDto>((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("PreservationPackageComplete");

            group.MapGet("{guid:guid}", GetAsync)
                .Produces<PreservationPackageDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("PreservationPackageGet");

            group.MapGet("{guid:guid}/Chunk/{sequence:int}", GetChunkAsync)
                .Produces<PreservationPackageChunkDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("PreservationPackageGetChunk");

            group.MapDelete("{guid:guid}", DeleteAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces<PreservationRefusalDto>((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("PreservationPackageDelete");

            group.MapGet("", ListAsync)
                .Produces<System.Collections.Generic.List<PreservationPackageDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("PreservationPackageList");
        }

        private static Task<IResult> CreateAsync([FromBody] PreservationPackageCreateDto model, HttpContext httpContext,
            ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return RunAsync("POST", async service =>
                    TypedResults.Json(await service.CreateAsync(model, token), statusCode: (int)HttpStatusCode.Created),
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> AppendAsync(Guid guid, [FromBody] PreservationPackageChunkDto model,
            HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return RunAsync("PUT Chunk",
                async service => TypedResults.Ok(await service.AppendAsync(guid, model, token)),
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> CompleteAsync(Guid guid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return RunAsync("POST Complete", async service => TypedResults.Ok(await service.CompleteAsync(guid, token)),
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> GetAsync(Guid guid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return RunAsync("GET", async service => TypedResults.Ok(await service.GetAsync(guid, token)),
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> GetChunkAsync(Guid guid, int sequence, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return RunAsync("GET Chunk",
                async service => TypedResults.Ok(await service.GetChunkAsync(guid, sequence, token)),
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> DeleteAsync(Guid guid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return RunAsync("DELETE", async service =>
                {
                    await service.DeleteAsync(guid, token);

                    return TypedResults.NoContent();
                },
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static Task<IResult> ListAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return RunAsync("GET list", async service => TypedResults.Ok(await service.ListAsync(token)),
                httpContext, log, dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, token);
        }

        private static async Task<IResult> RunAsync(string route,
            Func<PreservationPackageService, Task<IResult>> action, HttpContext httpContext, ILog log,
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
                var service = await PreservationPackageService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

                return await action(service.WithLimits(PreservationLimits.FromEnvironment(dynamicEnvironment)));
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
            catch (InvalidPackageRequestException)
            {
                return TypedResults.BadRequest();
            }
            catch (PackageTooLargeException)
            {
                return TypedResults.StatusCode((int)HttpStatusCode.RequestEntityTooLarge);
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