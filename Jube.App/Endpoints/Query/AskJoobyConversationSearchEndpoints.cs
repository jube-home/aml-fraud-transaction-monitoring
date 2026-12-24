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
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyRagChunk.Interfaces;
using Jube.Service.Reactivity.Interfaces;
using Microsoft.Extensions.AI;
using Jube.Dto.Query.AskJoobyConversationSearch;
using Jube.Service.Query.AskJoobyConversationSearch;
using Jube.Service.Query.AskJoobyConversationSearch.Models;
using Jube.Service.Exceptions.Query.AskJoobyConversationSearch;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Jube.App.Endpoints.Query
{
    public static class AskJoobyConversationSearchEndpoints
    {
        private const string Base = "/api/AskJoobyConversationSearch";

        public static void MapAskJoobyConversationSearchEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("AskJoobyConversationSearch");

            group.MapPost("", ListAsync)
                .RequirePermission(AskJoobyConversationSearchService.RequiredPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyConversationSearchListDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyConversationSearchList");

            group.MapGet("{id:int}", GetAsync)
                .RequirePermission(AskJoobyConversationSearchService.RequiredPermissions)
                .Produces<AskJoobyConversationSearchDetailDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyConversationSearchGet");

            group.MapGet("Turns/{rootRunId:int}", TurnAsync)
                .RequirePermission(AskJoobyConversationSearchService.RequiredPermissions)
                .Produces<AskJoobyConversationSearchTurnDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyConversationSearchTurn");

            group.MapGet("{id:int}/Transcript", TranscriptAsync)
                .RequirePermission(AskJoobyConversationSearchService.TranscriptPermissions)
                .Produces(StatusCodes.Status200OK, contentType: "text/markdown")
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyConversationSearchTranscript");

            group.MapGet("{id:int}/Audit", AuditAsync)
                .RequireLandlord()
                .Produces(StatusCodes.Status200OK, contentType: "application/zip")
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyConversationSearchAudit");

            group.MapGet("{id:int}/Files/{fileId:int}", FileAsync)
                .RequirePermission(AskJoobyConversationSearchService.TranscriptPermissions)
                .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyConversationSearchFile");
        }

        private static Task<IResult> ListAsync([FromBody] AskJoobyConversationSearchRequestDto request,
            HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("POST", Base, context, log, environment,
                async service => TypedResults.Ok(await service.ListAsync(
                    new AskJoobyConversationSearchFilter(request.Text, request.User, request.Origin, request.From,
                        request.To, request.State, request.Flagged, request.GuardRejected,
                        request.AfterId, request.PageSize, request.TurnStateId, request.StopReasonId,
                        request.HealthFlagId, request.Agent, request.HealthLevelId, request.HealthEffortId),
                    token)), token);
        }

        private static Task<IResult> GetAsync(int id, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{id}", context, log, environment,
                async service => TypedResults.Ok(await service.GetAsync(id, token)), token);
        }

        private static Task<IResult> TurnAsync(int rootRunId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Turns/{rootRunId}", context, log, environment,
                async service => TypedResults.Ok(await service.GetTurnAsync(rootRunId, token)), token);
        }

        private static Task<IResult> TranscriptAsync(int id, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{id}/Transcript", context, log, environment,
                async service =>
                {
                    var (markdown, fileName) = await service.GetTranscriptAsync(id, token);

                    return TypedResults.File(Encoding.UTF8.GetBytes(markdown), "text/markdown; charset=utf-8",
                        fileName);
                }, token);
        }

        private static Task<IResult> AuditAsync(int id, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{id}/Audit", context, log, environment,
                async service =>
                {
                    var services = context.RequestServices;
                    var (zip, fileName) = await service.GetAuditAsync(id,
                        services.GetRequiredService<IStringLocalizerFactory>(),
                        services.GetRequiredService<IServiceChangeBus>(),
                        services.GetKeyedService<IChatClient>("analysis"),
                        services.GetService<IEmbeddingGenerator<string, Embedding<float>>>(),
                        services.GetService<IRagReranker>(), token);

                    return TypedResults.File(zip, "application/zip", fileName);
                }, token);
        }

        private static Task<IResult> FileAsync(int id, int fileId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{id}/Files/{fileId}", context, log, environment,
                async service =>
                {
                    var (content, contentType, name) = await service.GetFileAsync(id, fileId, token);

                    context.Response.Headers.XContentTypeOptions = "nosniff";
                    context.Response.Headers.ContentSecurityPolicy = AskJoobyFileDisposition.ContentSecurityPolicy;

                    return AskJoobyFileDisposition.IsInline(contentType)
                        ? TypedResults.File(content, contentType)
                        : TypedResults.File(content, AskJoobyFileDisposition.Download, name);
                }, token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            Func<AskJoobyConversationSearchService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await AskJoobyConversationSearchService.CreateAsync(dbContext, user, log,
                    httpContext.RequestServices.GetRequiredService<IStringLocalizerFactory>(),
                    settings: httpContext.RequestServices.GetService<IAskJoobySettings>(), token: token);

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