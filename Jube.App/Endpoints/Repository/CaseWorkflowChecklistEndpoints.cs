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
using FluentValidation.Results;
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.Data.Helpers.Exceptions;
using Jube.Data.Context;
using Jube.Dto.Repository.CaseWorkflowChecklist;
using Jube.Service.Exceptions.Repository.CaseWorkflowChecklist;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.CaseWorkflowChecklist;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class CaseWorkflowChecklistEndpoints
    {
        private const string Base = "/api/CaseWorkflowChecklist";

        public static void MapCaseWorkflowChecklistEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(CaseWorkflowChecklistService.RequiredPermissions)
                .WithTags("CaseWorkflowChecklist");

            group.MapGet("", ListAsync)
                .Produces<List<CaseWorkflowChecklistDto>>()
                .WithName("CaseWorkflowChecklistList");

            group.MapGet("ByCaseWorkflowStatusId/{caseWorkflowStatusId:int}", ListByCaseWorkflowStatusIdAsync)
                .Produces<List<CaseWorkflowChecklistDto>>()
                .WithName("CaseWorkflowChecklistListByCaseWorkflowStatusId");

            group.MapGet("{id:int}", GetByIdAsync)
                .Produces<CaseWorkflowChecklistDto>()
                .WithName("CaseWorkflowChecklistGetById");

            group.MapPost("", CreateAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<CaseWorkflowChecklistDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .WithName("CaseWorkflowChecklistCreate");

            group.MapPut("", UpdateAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<CaseWorkflowChecklistDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NoContent)
                .WithName("CaseWorkflowChecklistUpdate");

            group.MapDelete("{id:int}", DeleteAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.OK)
                .Produces((int)HttpStatusCode.NoContent)
                .WithName("CaseWorkflowChecklistDelete");
        }

        private static Task<IResult> ListAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("GET", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.GetAsync(token)), token);
        }

        private static Task<IResult> ListByCaseWorkflowStatusIdAsync(int caseWorkflowStatusId,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("GET ByCaseWorkflowStatusId", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.GetByCaseWorkflowStatusIdAsync(
                    caseWorkflowStatusId, token)), token);
        }

        private static Task<IResult> GetByIdAsync(int id, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("GET id", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.GetByIdAsync(id, token)), token);
        }

        private static Task<IResult> CreateAsync([FromBody] CaseWorkflowChecklistDto model, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("POST", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.InsertAsync(model, token)), token);
        }

        private static Task<IResult> UpdateAsync([FromBody] CaseWorkflowChecklistDto model, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("PUT", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.UpdateAsync(model, token)), token);
        }

        private static Task<IResult> DeleteAsync(int id, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("DELETE", httpContext, log, dynamicEnvironment, localizers, bus, async service =>
            {
                await service.DeleteAsync(id, token);

                return TypedResults.Ok();
            }, token);
        }

        private static async Task<IResult> RunAsync(string what, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, Func<CaseWorkflowChecklistService, Task<IResult>> run, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"{what} {Base}: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseWorkflowChecklistService.CreateAsync(dbContext, user, log, localizers,
                    bus, token);

                return await run(service);
            }
            catch (NotAuthenticatedException)
            {
                return Refused(log, what, user, "403 (not authenticated)", TypedResults.Forbid());
            }
            catch (ForbiddenException)
            {
                return Refused(log, what, user, "403", TypedResults.Forbid());
            }
            catch (DtoValidationException ex)
            {
                return Refused(log, what, user, $"400 errors={ex.Result.Errors.Count}",
                    TypedResults.BadRequest(ex.Result));
            }
            catch (NotFoundException)
            {
                return Refused(log, what, user, "204 (not found)",
                    TypedResults.StatusCode((int)HttpStatusCode.NoContent));
            }
            catch (VersionConflictException ex)
            {
                return Refused(log, what, user, $"409 supplied={ex.SuppliedVersion} current={ex.CurrentVersion}",
                    TypedResults.Conflict(new
                    {
                        code = "VersionConflict",
                        message = ex.Message,
                        suppliedVersion = ex.SuppliedVersion,
                        currentVersion = ex.CurrentVersion
                    }));
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"{what} {Base}: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"{what} {Base}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static IResult Refused(ILog log, string what, string user, string outcome, IResult result)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{what} {Base}: {outcome} user={user}");
            }

            return result;
        }
    }
}