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
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Repository.ModelApprovalProcess;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessBinding;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class ModelApprovalProcessEndpoints
    {
        private const string Base = "/api/ModelApprovalProcess";

        public static void MapModelApprovalProcessEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(ProcessBindingService.RequiredPermissions)
                .WithTags("ModelApprovalProcess");

            group.MapGet("", ListAsync)
                .Produces<List<ModelApprovalProcessDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ModelApprovalProcessList");

            group.MapGet("ByEntityGuid/{entityGuid:guid}", ListByEntityGuidAsync)
                .Produces<List<ModelApprovalProcessDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ModelApprovalProcessListByEntityGuid");

            group.MapGet("Processes", ProcessesAsync)
                .Produces<List<ProcessBindingProcessDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ModelApprovalProcessProcesses");

            group.MapGet("{id:int}", GetAsync)
                .Produces<ModelApprovalProcessDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ModelApprovalProcessGet");

            group.MapPost("", SaveAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ModelApprovalProcessDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ModelApprovalProcessSave");

            group.MapPut("", UpdateAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<ModelApprovalProcessDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ModelApprovalProcessUpdate");

            group.MapDelete("{id:int}", DeleteAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ModelApprovalProcessDelete");
        }

        private static Task<IResult> ListAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", Base, context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok((await service.ListAsync(token))
                    .Where(ModelApprovalProcessMapper.IsModelApproval)
                    .Select(ModelApprovalProcessMapper.ToModelApproval).ToList()), token);
        }

        private static Task<IResult> ListByEntityGuidAsync(Guid entityGuid, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/ByEntityGuid/{entityGuid}", context, log, environment,
                stringLocalizerFactory, bus,
                async service => TypedResults.Ok((await service.ListByEntityGuidAsync(entityGuid, token))
                    .Where(ModelApprovalProcessMapper.IsModelApproval)
                    .Select(ModelApprovalProcessMapper.ToModelApproval).ToList()), token);
        }

        private static Task<IResult> ProcessesAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/Processes", context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok((await service.ProcessesAsync(token))
                    .Where(process =>
                        ProcessTypeRules.IsOffered(process.ProcessTypeId, ProcessOfferPlace.ModelApproval))
                    .ToList()), token);
        }

        private static Task<IResult> GetAsync(int id, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/{id}", context, log, environment, stringLocalizerFactory, bus,
                async service => TypedResults.Ok(
                    ModelApprovalProcessMapper.ToModelApproval(await service.GetByIdAsync(id, token))), token);
        }

        private static Task<IResult> SaveAsync([FromBody] ModelApprovalProcessDto request, HttpContext context,
            ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("POST", Base, context, log, environment, stringLocalizerFactory, bus,
                async service =>
                {
                    request.Id = 0;

                    return TypedResults.Ok(ModelApprovalProcessMapper.ToModelApproval(
                        await service.SaveAsync(ModelApprovalProcessMapper.ToBinding(request), createOnly: true,
                            token: token)));
                }, token);
        }

        private static Task<IResult> UpdateAsync([FromBody] ModelApprovalProcessDto request, HttpContext context,
            ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("PUT", Base, context, log, environment, stringLocalizerFactory, bus,
                async service =>
                {
                    if (request.Id == 0)
                    {
                        return TypedResults.BadRequest();
                    }

                    ModelApprovalProcessMapper.ToModelApproval(await service.GetByIdAsync(request.Id, token));

                    return TypedResults.Ok(ModelApprovalProcessMapper.ToModelApproval(
                        await service.SaveAsync(ModelApprovalProcessMapper.ToBinding(request), token: token)));
                }, token);
        }

        private static Task<IResult> DeleteAsync(int id, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment, IServiceChangeBus bus,
            IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            return ExecuteAsync("DELETE", $"{Base}/{id}", context, log, environment, stringLocalizerFactory, bus,
                async service =>
                {
                    ModelApprovalProcessMapper.ToModelApproval(await service.GetByIdAsync(id, token));
                    await service.DeleteByIdAsync(id, token);

                    return TypedResults.NoContent();
                }, token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Func<ProcessBindingService, Task<IResult>> action, CancellationToken token)
        {
            if (httpContext.RequestServices.GetService<IProcessEngine>() is null)
            {
                return TypedResults.NotFound();
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessBindingService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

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