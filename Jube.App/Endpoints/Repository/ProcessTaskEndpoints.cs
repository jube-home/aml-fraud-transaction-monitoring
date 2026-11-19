/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.Data.Context;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseWorkflowFormEntry;
using Jube.Dto.Repository.ProcessTask;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Case;
using Jube.Service.Repository.CaseWorkflowFormEntry;
using Jube.Service.Repository.ProcessTask;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using FormExceptions = Jube.Service.Exceptions.Repository.CaseWorkflowFormEntry;
using TaskExceptions = Jube.Service.Exceptions.Repository.ProcessDefinition;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessTaskEndpoints
    {
        private const string Base = "/api/ProcessTask";

        public static void MapProcessTaskEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ProcessTask");

            group.MapGet("", ListAsync)
                .Produces<List<ProcessTaskDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("ProcessTaskList");

            group.MapGet("{taskId}/Diagram", DiagramAsync)
                .Produces<ProcessTaskDiagramDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("ProcessTaskDiagram");

            group.MapPost("{taskId}/Claim", ClaimAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessTaskDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("ProcessTaskClaim");

            group.MapPost("{taskId}/Release", ReleaseAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessTaskDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("ProcessTaskRelease");

            group.MapPost("{taskId}/Reassign", ReassignAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessTaskDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("ProcessTaskReassign");

            group.MapPost("{taskId}/Complete", CompleteAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessTaskCompleteResultDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("ProcessTaskComplete");
        }

        private static async Task<IResult> ListAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            var engine = httpContext.RequestServices.GetService<IProcessEngine>();
            var tenants = httpContext.RequestServices.GetService<IProcessTenantMapper>();

            if (engine is null || tenants is null)
            {
                return TypedResults.NotFound();
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessTaskService.CreateAsync(dbContext, user, log, serviceChangeBus, engine,
                    tenants, token);

                return TypedResults.Ok(await service.ListAsync(token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "GET", Base, user, log);
            }
        }

        private static async Task<IResult> DiagramAsync(string taskId, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            var engine = httpContext.RequestServices.GetService<IProcessEngine>();
            var tenants = httpContext.RequestServices.GetService<IProcessTenantMapper>();

            if (engine is null || tenants is null)
            {
                return TypedResults.NotFound();
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessTaskService.CreateAsync(dbContext, user, log, serviceChangeBus, engine,
                    tenants, token);

                return TypedResults.Ok(await service.GetDiagramAsync(taskId, token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "GET", $"{Base}/Diagram", user, log);
            }
        }

        private static Func<int, string?, Task> CaseLock(
            DbContext dbContext, string? user, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            Engine.Helpers.JsonSerializationHelper jsonSerializationHelper, CancellationToken token)
        {
            return async (caseId, lockTo) =>
            {
                var cases = await CaseService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                var found = await cases.GetByIdAsync(caseId, token)
                            ?? throw new TaskExceptions.NotFoundException("The case of this task no longer exists.");

                var pending = (short)CaseDecisionState.Pending;

                if (await dbContext.CaseDecisionRequest.AnyAsync(w => w.CaseId == caseId && w.StateId == pending,
                        token))
                {
                    return;
                }

                if (lockTo is not null)
                {
                    if (found.Locked && string.Equals(found.LockedUser, lockTo, StringComparison.Ordinal))
                    {
                        return;
                    }

                    found.Locked = true;
                    found.LockedUser = lockTo;
                }
                else
                {
                    if (!found.Locked)
                    {
                        return;
                    }

                    found.Locked = false;
                    found.LockedUser = null;
                }

                await cases.UpdateAsync(found, token);
            };
        }

        private static Task<IResult> ClaimAsync(string taskId, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, Engine.Helpers.JsonSerializationHelper jsonSerializationHelper,
            CancellationToken token)
        {
            return ClaimOrReleaseAsync(true, taskId, httpContext, log, dynamicEnvironment,
                stringLocalizerFactory, serviceChangeBus, jsonSerializationHelper, token);
        }

        private static Task<IResult> ReleaseAsync(string taskId, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, Engine.Helpers.JsonSerializationHelper jsonSerializationHelper,
            CancellationToken token)
        {
            return ClaimOrReleaseAsync(false, taskId, httpContext, log, dynamicEnvironment,
                stringLocalizerFactory, serviceChangeBus, jsonSerializationHelper, token);
        }

        private static async Task<IResult> ClaimOrReleaseAsync(bool claim, string taskId, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Engine.Helpers.JsonSerializationHelper jsonSerializationHelper, CancellationToken token)
        {
            var engine = httpContext.RequestServices.GetService<IProcessEngine>();
            var tenants = httpContext.RequestServices.GetService<IProcessTenantMapper>();

            if (engine is null || tenants is null)
            {
                return TypedResults.NotFound();
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessTaskService.CreateAsync(dbContext, user, log, serviceChangeBus, engine,
                    tenants, token);

                var setLock = CaseLock(dbContext, user, log, stringLocalizerFactory, serviceChangeBus,
                    dynamicEnvironment, jsonSerializationHelper, token);

                return TypedResults.Ok(claim
                    ? await service.ClaimAsync(taskId, setLock, token)
                    : await service.ReleaseAsync(taskId, setLock, token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "POST", $"{Base}/{(claim ? "Claim" : "Release")}", user, log);
            }
        }

        private static async Task<IResult> ReassignAsync(string taskId, [FromBody] ProcessTaskReassignDto? model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Engine.Helpers.JsonSerializationHelper jsonSerializationHelper, CancellationToken token)
        {
            var engine = httpContext.RequestServices.GetService<IProcessEngine>();
            var tenants = httpContext.RequestServices.GetService<IProcessTenantMapper>();

            if (engine is null || tenants is null)
            {
                return TypedResults.NotFound();
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessTaskService.CreateAsync(dbContext, user, log, serviceChangeBus, engine,
                    tenants, token);

                return TypedResults.Ok(await service.ReassignAsync(taskId, model?.User, model?.Reason,
                    CaseLock(dbContext, user, log, stringLocalizerFactory, serviceChangeBus, dynamicEnvironment,
                        jsonSerializationHelper, token), token));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "POST", $"{Base}/Reassign", user, log);
            }
        }

        private static async Task<IResult> CompleteAsync(string taskId, [FromBody] ProcessTaskCompleteDto? model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Engine.Helpers.JsonSerializationHelper jsonSerializationHelper, CancellationToken token)
        {
            var engine = httpContext.RequestServices.GetService<IProcessEngine>();
            var tenants = httpContext.RequestServices.GetService<IProcessTenantMapper>();

            if (engine is null || tenants is null)
            {
                return TypedResults.NotFound();
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessTaskService.CreateAsync(dbContext, user, log, serviceChangeBus, engine,
                    tenants, token);

                var result = await service.CompleteAsync(taskId, model?.Entry, async entry =>
                {
                    var forms = await CaseWorkflowFormEntryService.CreateAsync(dbContext, user, log,
                        stringLocalizerFactory, serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                    return await forms.InsertAsync(entry, token);
                }, CaseLock(dbContext, user, log, stringLocalizerFactory, serviceChangeBus, dynamicEnvironment,
                    jsonSerializationHelper, token), token, model?.Outcome, model?.Reason);

                return TypedResults.Ok(result);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Map(e, "POST", $"{Base}/Complete", user, log);
            }
        }

        private static IResult Map(Exception exception, string method, string route, string? user, ILog log)
        {
            switch (exception)
            {
                case FormExceptions.DtoValidationException ex:
                    return TypedResults.BadRequest(ex.Result);
                case FormExceptions.CaseLockedException ex:
                    return TypedResults.Conflict(new { code = ex.Code, message = ex.Message });
                case FormExceptions.NotFoundException ex:
                    return TypedResults.BadRequest(ex.Message);
                case FormExceptions.ForbiddenException:
                case FormExceptions.NotAuthenticatedException:
                case TaskExceptions.ForbiddenException:
                case TaskExceptions.NotAuthenticatedException:
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"{method} {route}: 403 user={user}");
                    }

                    return TypedResults.Forbid();
                case TaskExceptions.NotFoundException:
                    return TypedResults.NotFound();
                case TaskExceptions.ConflictException ex:
                    return TypedResults.Conflict(ex.Message);
                case Jube.Service.Exceptions.Repository.Case.ConflictException ex:
                    return TypedResults.Conflict(ex.Message);
                case TaskExceptions.ValidationException ex:
                    return TypedResults.BadRequest(ex.Message);
                case ProcessEngineException ex:
                    log.Error($"{method} {route}: engine failure ({ex.GetType().Name}) user={user}");

                    return TypedResults.StatusCode((int)HttpStatusCode.BadGateway);
                default:
                    log.Error($"{method} {route}: 500 user={user}", exception);

                    return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}
