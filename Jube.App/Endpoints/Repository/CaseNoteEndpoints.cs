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
using Jube.App.Code.Authorization;
using Jube.Data.Context;
using Jube.Dto.Repository.CaseNote;
using Jube.Service.Query.CaseNarrative.Interfaces;
using Jube.Service.Repository.CaseNote;
using Jube.Service.Exceptions.Repository.CaseNote;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class CaseNoteEndpoints
    {
        private const string Base = "/api/CaseNote";
        private const long MaxJsonBodyBytes = 1024 * 1024;

        public static void MapCaseNoteEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(CaseNoteService.RequiredPermissions)
                .WithTags("CaseNote");

            group.MapPost("", InsertAsync)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<CaseNoteDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseNoteCreate");

            group.MapPost("Finding", SetFindingAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<CaseNoteDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseNoteSetFinding");

            group.MapPost("NarrativeFix", FixNarrativeAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<CaseNoteDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseNoteFixNarrative");

            group.MapPost("NarrativeRefresh", RefreshNarrativeAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<CaseNoteNarrativeRefreshStateDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseNoteRefreshNarrative");

            group.MapGet("NarrativeRefresh", NarrativeRefreshAvailableAsync)
                .Produces<CaseNoteNarrativeRefreshStateDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseNoteNarrativeRefreshAvailable");

            group.MapGet("ByCaseKeyValue", GetByCaseKeyValueAsync)
                .Produces<System.Collections.Generic.List<CaseNoteDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.InternalServerError)
                .WithName("CaseNoteListByCaseKeyValue");
        }

        private static async Task<IResult> InsertAsync([FromBody] CaseNoteDto model, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Engine.Helpers.JsonSerializationHelper jsonSerializationHelper, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"POST {Base}: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseNoteService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                var saved = await service.InsertAsync(model, token);

                return TypedResults.Ok(saved);
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (DtoValidationException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}: 400 (validation) user={user}");
                }

                return TypedResults.BadRequest(ex.Result);
            }
            catch (NotFoundException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}: 400 (not found) user={user}");
                }

                return TypedResults.BadRequest(ex.Message);
            }
            catch (Jube.Service.Exceptions.Repository.Case.DecisionPendingException ex)
            {
                return DecisionResults.Pending(ex, $"POST {Base}", user, log);
            }
            catch (Jube.Service.Exceptions.Repository.Case.DecisionGateUnavailableException ex)
            {
                return DecisionResults.Unavailable(ex, $"POST {Base}", user, log);
            }
            catch (Jube.Service.Exceptions.Repository.Case.ConflictException ex)
            {
                return TypedResults.Conflict(new { code = "CaseConflict", message = ex.Message });
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"POST {Base}: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"POST {Base}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> SetFindingAsync([FromBody] CaseNoteFindingRequestDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Engine.Helpers.JsonSerializationHelper jsonSerializationHelper, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseNoteService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                return TypedResults.Ok(await service.SetFindingAsync(model, token));
            }
            catch (Exception e) when (e is NotAuthenticatedException or ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Finding: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (CaseLockedException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Finding: 409 (case locked) user={user}");
                }

                return TypedResults.Conflict(new { code = ex.Code, message = ex.Message });
            }
            catch (NotFoundException ex)
            {
                return TypedResults.BadRequest(ex.Message);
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
                log.Error($"POST {Base}/Finding: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> FixNarrativeAsync([FromBody] CaseNoteNarrativeFixRequestDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Engine.Helpers.JsonSerializationHelper jsonSerializationHelper, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseNoteService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                return TypedResults.Ok(await service.FixNarrativeAsync(model, token));
            }
            catch (Exception e) when (e is NotAuthenticatedException or ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/NarrativeFix: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (CaseLockedException ex)
            {
                return TypedResults.Conflict(new { code = ex.Code, message = ex.Message });
            }
            catch (NotFoundException ex)
            {
                return TypedResults.BadRequest(ex.Message);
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
                log.Error($"POST {Base}/NarrativeFix: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> NarrativeRefreshAvailableAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, Engine.Helpers.JsonSerializationHelper jsonSerializationHelper,
            ICaseNarrativeAgent agent, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseNoteService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                service.AuthoriseNarrativeRefreshAvailability();

                return TypedResults.Ok(new CaseNoteNarrativeRefreshStateDto
                {
                    Available = agent.Available &&
                                CaseNarrativeRefreshJobs.NarrativeUser(dynamicEnvironment) is not null,
                    Queued = false
                });
            }
            catch (Exception e) when (e is NotAuthenticatedException or ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/NarrativeRefresh: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {Base}/NarrativeRefresh: 500 user={user}", e);
                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> RefreshNarrativeAsync([FromBody] CaseNoteNarrativeRefreshRequestDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Engine.Helpers.JsonSerializationHelper jsonSerializationHelper, ICaseNarrativeAgent agent,
            CaseNarrativeRefreshQueue queue, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (model is null)
            {
                return TypedResults.BadRequest();
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseNoteService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                var available = agent.Available &&
                                CaseNarrativeRefreshJobs.NarrativeUser(dynamicEnvironment) is not null;

                var refused = await service.AuthoriseNarrativeRefreshAsync(model.CaseId, available, token);

                if (refused.Length > 0)
                {
                    return TypedResults.Ok(new CaseNoteNarrativeRefreshStateDto
                    {
                        Available = available, Queued = false, Outcome = refused
                    });
                }

                var queued = queue.TryEnqueue(model.CaseId);

                return TypedResults.Ok(new CaseNoteNarrativeRefreshStateDto
                {
                    Available = true, Queued = queued, Outcome = queued ? string.Empty : "busy"
                });
            }
            catch (Exception e) when (e is NotAuthenticatedException or ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/NarrativeRefresh: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (CaseLockedException ex)
            {
                return TypedResults.Conflict(new { code = ex.Code, message = ex.Message });
            }
            catch (NotFoundException ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"POST {Base}/NarrativeRefresh: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> GetByCaseKeyValueAsync(string key, string value, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Engine.Helpers.JsonSerializationHelper jsonSerializationHelper, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"GET {Base}/ByCaseKeyValue: entry key={key} value={value} user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseNoteService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                return TypedResults.Ok(await service.GetByCaseKeyValueAsync(key, value, token));
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/ByCaseKeyValue: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/ByCaseKeyValue: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"GET {Base}/ByCaseKeyValue: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {Base}/ByCaseKeyValue: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}