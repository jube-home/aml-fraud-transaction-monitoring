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
using Jube.Dto.Repository.ProcessInstance;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.CaseWorkflowFormEntry;
using Jube.Service.Repository.ProcessInstance;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using FormExceptions = Jube.Service.Exceptions.Repository.CaseWorkflowFormEntry;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessInstanceEndpoints
    {
        private const string Base = "/api/ProcessInstance";

        public static void MapProcessInstanceEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ProcessInstance");

            group.MapPost("Search", ListAsync)
                .RequirePermission(ProcessInstanceService.RequiredPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<List<ProcessInstanceDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessInstanceList");

            group.MapGet("{instanceId:long}", GetAsync)
                .RequirePermission(ProcessInstanceService.RequiredPermissions)
                .Produces<ProcessInstanceDetailDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessInstanceGet");

            group.MapPost("{instanceId:long}/Incident/{incidentId}/Retry", RetryIncidentAsync)
                .RequirePermission(ProcessInstanceService.IncidentPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("ProcessInstanceRetryIncident");

            group.MapPost("{instanceId:long}/Cancel", CancelAsync)
                .RequirePermission(ProcessInstanceService.IncidentPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessInstanceCancel");

            group.MapPost("Start", StartAsync)
                .RequirePermission(ProcessInstanceService.RequiredPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ProcessInstanceStartResultDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("ProcessInstanceStart");
        }

        private static Task<IResult> ListAsync([FromBody] ProcessInstanceSearchDto request,
            HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/Search", context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.ListAsync(request.BusinessKey,
                    request.DefinitionKey, token)), token);
        }

        private static Task<IResult> GetAsync(long instanceId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{instanceId}", context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(await service.GetAsync(instanceId, token)), token);
        }

        private static Task<IResult> RetryIncidentAsync(long instanceId, string incidentId, HttpContext context,
            ILog log, DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/{instanceId}/Incident/Retry", context, log, environment,
                stringLocalizerFactory, bus,
                async service =>
                {
                    await service.RetryIncidentAsync(instanceId, incidentId, token);

                    return TypedResults.NoContent();
                }, token);
        }

        private static Task<IResult> CancelAsync(long instanceId, [FromBody] ProcessInstanceCancelDto request,
            HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/{instanceId}/Cancel", context, log, environment,
                stringLocalizerFactory, bus,
                async service =>
                {
                    await service.CancelAsync(instanceId, request?.Reason, token);

                    return TypedResults.NoContent();
                }, token);
        }

        private static Task<IResult> StartAsync([FromBody] ProcessInstanceStartRequestDto request, HttpContext context,
            ILog log, DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory,
            Engine.Helpers.JsonSerializationHelper jsonSerializationHelper, CancellationToken token)
        {
            return ExecuteAsync("POST", $"{Base}/Start", context, log, environment, stringLocalizerFactory, bus,
                async (service, dbContext) => TypedResults.Ok(await service.StartFromAsync(request,
                    CookieSessionRequest.IsCookieSessionOnly(context.Request)
                        ? ProcessInstanceService.UiStartedVia
                        : ProcessInstanceService.ApiStartedVia, async entry =>
                    {
                        var forms = await CaseWorkflowFormEntryService.CreateAsync(dbContext,
                            context.User.Identity?.Name, log, stringLocalizerFactory, bus, environment,
                            jsonSerializationHelper, token);

                        return await forms.InsertAsync(entry, token);
                    }, token)), token);
        }

        private static Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Func<ProcessInstanceService, Task<IResult>> action, CancellationToken token)
        {
            return ExecuteAsync(method, route, httpContext, log, dynamicEnvironment, stringLocalizerFactory,
                serviceChangeBus, (service, _) => action(service), token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Func<ProcessInstanceService, DbContext, Task<IResult>> action, CancellationToken token)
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
                var service = await ProcessInstanceService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, engine, tenants, dynamicEnvironment, token);

                return await action(service, dbContext);
            }
            catch (FormExceptions.DtoValidationException ex)
            {
                return TypedResults.BadRequest(ex.Result);
            }
            catch (Jube.Service.Exceptions.Repository.Case.DecisionPendingException ex)
            {
                return DecisionResults.Pending(ex, route, user, log);
            }
            catch (FormExceptions.CaseLockedException ex)
            {
                return TypedResults.Conflict(new { code = ex.Code, message = ex.Message });
            }
            catch (FormExceptions.NotFoundException ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }
            catch (Exception ex) when (ex is FormExceptions.ForbiddenException
                                           or FormExceptions.NotAuthenticatedException)
            {
                return TypedResults.Forbid();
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