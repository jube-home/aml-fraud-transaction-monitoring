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

using Jube.App.Code.Authorization;
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Repository.ProcessDefinition;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessDefinition;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessDefinitionEndpoints
    {
        private const string Base = "/api/ProcessDefinition";

        public static void MapProcessDefinitionEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ProcessDefinition");

            group.MapGet("", ListAsync)
                .RequirePermission(ProcessDefinitionService.RequiredPermissions)
                .Produces<List<ProcessDefinitionDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessDefinitionList");

            group.MapGet("{definitionId:int}/Versions", ListVersionsAsync)
                .RequirePermission(ProcessDefinitionService.RequiredPermissions)
                .Produces<List<ProcessDefinitionVersionDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessDefinitionListVersions");

            group.MapGet("Version/{versionId:int}", GetVersionAsync)
                .RequirePermission(ProcessDefinitionService.RequiredPermissions)
                .Produces<ProcessDefinitionVersionDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessDefinitionGetVersion");

            group.MapGet("CaseForms", CaseFormsAsync)
                .RequirePermission(ProcessDefinitionService.RequiredPermissions)
                .Produces<List<ProcessDefinitionCaseFormDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessDefinitionCaseForms");

            group.MapGet("ElementTemplates", ElementTemplatesAsync)
                .RequirePermission(ProcessDefinitionService.RequiredPermissions)
                .Produces<string>(contentType: "application/json")
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessDefinitionElementTemplates");

            group.MapPost("Upload", UploadAsync)
                .RequirePermission(ProcessDefinitionService.AuthorPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessDefinitionUploadResultDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessDefinitionUpload");

            group.MapPost("Version/{versionId:int}/Submit", SubmitAsync)
                .RequirePermission(ProcessDefinitionService.AuthorPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessDefinitionVersionDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessDefinitionSubmit");

            group.MapPost("Version/{versionId:int}/Retract", RetractAsync)
                .RequirePermission(ProcessDefinitionService.AuthorPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessDefinitionVersionDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessDefinitionRetract");

            group.MapPost("Version/{versionId:int}/Approve", ApproveAsync)
                .RequirePermission(ProcessDefinitionService.ApprovePermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessDefinitionVersionDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("ProcessDefinitionApprove");

            group.MapPost("Version/{versionId:int}/Reject", RejectAsync)
                .RequirePermission(ProcessDefinitionService.ApprovePermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessDefinitionVersionDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessDefinitionReject");

            group.MapPost("{definitionId:int}/Retire", RetireAsync)
                .RequirePermission(ProcessDefinitionService.ApprovePermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessDefinitionDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("ProcessDefinitionRetire");
        }

        private static Task<IResult> ListAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", Base, context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ListAsync(token)), token);
        }

        private static Task<IResult> ListVersionsAsync(int definitionId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{definitionId}/Versions", context, log, environment,
                stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ListVersionsAsync(definitionId, token)), token);
        }

        private static Task<IResult> GetVersionAsync(int versionId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Version/{versionId}", context, log, environment, stringLocalizerFactory,
                bus,
                async service => TypedResults.Ok(await service.GetVersionAsync(versionId, token)), token);
        }

        private static Task<IResult> CaseFormsAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/CaseForms", context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ListCaseFormsAsync(token)), token);
        }

        private static Task<IResult> ElementTemplatesAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/ElementTemplates", context, log, environment, stringLocalizerFactory,
                bus,
                async service => TypedResults.Content(await service.GetElementTemplatesAsync(token),
                    "application/json"), token);
        }

        private static Task<IResult> UploadAsync([FromBody] ProcessDefinitionUploadRequestDto request,
            HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/Upload", context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.UploadAsync(request, token)), token);
        }

        private static Task<IResult> SubmitAsync(int versionId, [FromBody] ProcessDefinitionSubmitRequestDto request,
            HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/Version/{versionId}/Submit", context, log, environment,
                stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.SubmitAsync(versionId, request, token)), token);
        }

        private static Task<IResult> RetractAsync(int versionId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/Version/{versionId}/Retract", context, log, environment,
                stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.RetractAsync(versionId, token)), token);
        }

        private static Task<IResult> ApproveAsync(int versionId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/Version/{versionId}/Approve", context, log, environment,
                stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ApproveAsync(versionId, token)), token);
        }

        private static Task<IResult> RejectAsync(int versionId,
            [FromBody] ProcessDefinitionDecisionRequestDto request, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/Version/{versionId}/Reject", context, log, environment,
                stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.RejectAsync(versionId, request, token)), token);
        }

        private static Task<IResult> RetireAsync(int definitionId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/{definitionId}/Retire", context, log, environment,
                stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.RetireAsync(definitionId, token)), token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Func<ProcessDefinitionService, Task<IResult>> action, CancellationToken token)
        {
            var guard = httpContext.RequestServices.GetService<IProcessDefinitionGuard>();
            var engine = httpContext.RequestServices.GetService<IProcessEngine>();
            var tenants = httpContext.RequestServices.GetService<IProcessTenantMapper>();

            if (guard is null || engine is null || tenants is null)
            {
                return TypedResults.NotFound();
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessDefinitionService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, guard, engine, tenants, token);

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
            catch (ProcessEngineException ex)
            {
                log.Error($"{method} {route}: engine failure ({ex.GetType().Name}) user={user}");

                return TypedResults.StatusCode((int)HttpStatusCode.BadGateway);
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