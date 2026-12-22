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

using Microsoft.Extensions.Localization;
using Jube.Service.Exceptions.Repository.CaseAgentReplay;
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.Data.Context;
using Jube.Dto.Repository.CaseAgentReplay;
using Jube.Service.Query.CaseTriage;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.CaseAgentReplay;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Jube.App.Endpoints.Repository
{
    public static class CaseAgentReplayEndpoints
    {
        private const string Base = "/api/CaseAgentReplay";

        public static void MapCaseAgentReplayEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(CaseAgentReplayService.RequiredPermissions)
                .WithTags("CaseAgentReplay");

            group.MapGet("", ListAsync)
                .Produces<List<CaseAgentReplayDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseAgentReplayList");

            group.MapGet("{guid:guid}", GetAsync)
                .Produces<CaseAgentReplayDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseAgentReplayGet");

            group.MapGet("Compare/{first:guid}/{second:guid}", CompareAsync)
                .Produces<CaseAgentReplayComparisonDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseAgentReplayCompare");

            group.MapGet("{guid:guid}/Results", ResultsAsync)
                .Produces<CaseAgentReplayResultsDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseAgentReplayResults");

            group.MapGet("Result/{resultId:long}/Notes", NotesAsync)
                .Produces<List<CaseAgentReplayResultNoteDto>>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseAgentReplayResultNotes");

            group.MapPost("Result/Disposition", SetDispositionAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<CaseAgentReplayResultDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseAgentReplayResultDisposition");

            group.MapPost("Result/Note", AddNoteAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<CaseAgentReplayResultNoteDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseAgentReplayResultNote");

            group.MapPost("Start", StartAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<Guid>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseAgentReplayStart");
        }

        private static Task<IResult> ListAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ListAsync(token)), token);
        }

        private static Task<IResult> GetAsync(Guid guid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.GetAsync(guid, token: token)), token);
        }

        private static Task<IResult> CompareAsync(Guid first, Guid second, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.CompareAsync(first, second, token)), token);
        }

        private static Task<IResult> ResultsAsync(Guid guid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ResultsAsync(guid, token)), token);
        }

        private static Task<IResult> NotesAsync(long resultId, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.NotesAsync(resultId, token)), token);
        }

        private static Task<IResult> SetDispositionAsync([FromBody] CaseAgentReplayDispositionRequestDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.SetDispositionAsync(model, token)), token);
        }

        private static Task<IResult> AddNoteAsync([FromBody] CaseAgentReplayNoteRequestDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.AddNoteAsync(model, token)), token);
        }

        private static Task<IResult> StartAsync([FromBody] CaseAgentReplayRequestDto model, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus bus,
            CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.StartAsync(model, token)), token);
        }

        private static async Task<IResult> ExecuteAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus bus,
            Func<CaseAgentReplayService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                return await action(await CaseAgentReplayService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, bus,
                    ReplayThresholds.From(dynamicEnvironment), token));
            }
            catch (Exception ex) when (ex is NotAuthenticatedException
                                           or ForbiddenException)
            {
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
            catch (ArgumentNullException)
            {
                return TypedResults.BadRequest();
            }
        }
    }
}