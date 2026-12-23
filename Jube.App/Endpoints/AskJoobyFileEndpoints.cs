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
using FluentValidation.Results;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.Data.Context;
using Jube.Dto.AskJoobyConversation;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.Exceptions.AskJoobyConversation;
using Jube.Service.Reactivity.Interfaces;
using Jube.UploadScan.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints
{
    public static class AskJoobyFileEndpoints
    {
        private const string Base = "/api/AskJoobyConversation";

        private const long UploadBodyLimit = AskJoobyAttachmentLimits.TextFileBytes / 3 * 4 + 65536;

        public static void MapAskJoobyFileEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(AskJoobyFileService.RequiredPermissions)
                .WithTags("AskJoobyFile");

            group.MapGet("{id:int}/Files", ListAsync)
                .Produces<List<AskJoobyFileDto>>()
                .WithName("AskJoobyFileGetAll");

            group.MapPost("{id:int}/Files", UploadAsync)
                .Produces<AskJoobyFileDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(UploadBodyLimit))
                .WithName("AskJoobyFileUpload");

            group.MapGet("Files/{fileId:int}", DownloadAsync)
                .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
                .WithName("AskJoobyFileDownload");

            group.MapDelete("Files/{fileId:int}", DeleteAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces(StatusCodes.Status204NoContent)
                .WithName("AskJoobyFileDelete");
        }

        private static async Task<IResult> ListAsync(
            int id, HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await AskJoobyFileService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, token);

                var result = await service.ListAsync(id, token);

                return TypedResults.Ok(result);
            }
            catch (NotAuthenticatedException)
            {
                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                return TypedResults.Forbid();
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {Base}/{id}/Files: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> UploadAsync(
            int id, [FromBody] AskJoobyFileUploadRequestDto request, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await AskJoobyFileService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, httpContext.RequestServices.GetService<IAskJoobySettings>(),
                    httpContext.RequestServices.GetService<IUploadScanGate>(), token);

                var result = await service.UploadAsync(id, request, token);

                return TypedResults.Ok(result);
            }
            catch (NotAuthenticatedException)
            {
                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                return TypedResults.Forbid();
            }
            catch (NotFoundException)
            {
                return TypedResults.StatusCode((int)HttpStatusCode.NoContent);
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
                log.Error($"POST {Base}/{id}/Files: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> DownloadAsync(
            int fileId, HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await AskJoobyFileService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, token);

                var (content, contentType, name) = await service.DownloadAsync(fileId, token);

                httpContext.Response.Headers.XContentTypeOptions = "nosniff";
                httpContext.Response.Headers.ContentSecurityPolicy = AskJoobyFileDisposition.ContentSecurityPolicy;

                return AskJoobyFileDisposition.IsInline(contentType)
                    ? TypedResults.File(content, contentType)
                    : TypedResults.File(content, AskJoobyFileDisposition.Download, name);
            }
            catch (NotAuthenticatedException)
            {
                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                return TypedResults.Forbid();
            }
            catch (NotFoundException)
            {
                return TypedResults.NotFound();
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {Base}/Files/{fileId}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> DeleteAsync(
            int fileId, HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await AskJoobyFileService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, token);

                await service.DeleteAsync(fileId, token);

                return TypedResults.StatusCode((int)HttpStatusCode.NoContent);
            }
            catch (NotAuthenticatedException)
            {
                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                return TypedResults.Forbid();
            }
            catch (NotFoundException)
            {
                return TypedResults.StatusCode((int)HttpStatusCode.NoContent);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"DELETE {Base}/Files/{fileId}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}