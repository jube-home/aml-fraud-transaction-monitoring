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
using Jube.App.Code.Authorization;
using Jube.Data.Context;
using Jube.Dto.EntityAnalysisModelReprocessingRuleInstance;
using Jube.Service.EntityAnalysisModelReprocessingRuleInstance;
using Jube.Service.Exceptions.EntityAnalysisModelReprocessingRuleInstance;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints
{
    public static class EntityAnalysisModelReprocessingRuleInstanceEndpoints
    {
        private const string Base = "/api/EntityAnalysisModelReprocessingRuleInstance";

        public static void MapEntityAnalysisModelReprocessingRuleInstanceEndpoints(
            this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("EntityAnalysisModelReprocessingRuleInstance");

            group.MapGet("", GetAsync)
                .RequirePermission(EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions)
                .Produces<List<EntityAnalysisModelReprocessingRuleInstanceDto>>()
                .WithName("EntityAnalysisModelReprocessingRuleInstanceGetAll");

            group.MapGet("ByEntityAnalysisModelReprocessingId", GetByEntityAnalysisModelReprocessingIdAsync)
                .RequirePermission(EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions)
                .Produces<List<EntityAnalysisModelReprocessingRuleInstanceDto>>()
                .WithName("EntityAnalysisModelReprocessingRuleInstanceGetByEntityAnalysisModelReprocessingId");

            group.MapGet("ByEntityAnalysisModelReprocessingId/{entityAnalysisModelReprocessingId:int}",
                    GetByEntityAnalysisModelReprocessingIdAsync)
                .RequirePermission(EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions)
                .Produces<List<EntityAnalysisModelReprocessingRuleInstanceDto>>()
                .WithName("EntityAnalysisModelReprocessingRuleInstanceGetByEntityAnalysisModelReprocessingIdPath");

            group.MapGet("{id:int}", GetByIdAsync)
                .RequirePermission(EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions)
                .Produces<EntityAnalysisModelReprocessingRuleInstanceDto>()
                .WithName("EntityAnalysisModelReprocessingRuleInstanceGetById");

            group.MapPost("ByExistingUpdateUncompleted", CreateByExistingUpdateUncompletedAsync)
                .RequirePermission(EntityAnalysisModelReprocessingRuleInstanceService.TriggerPermissions)
                .Produces((int)HttpStatusCode.OK)
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("EntityAnalysisModelReprocessingRuleInstanceCreateByExistingUpdateUncompleted");

            group.MapPost("", CreateAsync)
                .RequirePermission(EntityAnalysisModelReprocessingRuleInstanceService.TriggerPermissions)
                .Produces((int)HttpStatusCode.OK)
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .WithName("EntityAnalysisModelReprocessingRuleInstanceCreate");

            group.MapDelete("{id:int}", DeleteAsync)
                .RequirePermission(EntityAnalysisModelReprocessingRuleInstanceService.StopPermissions)
                .Produces((int)HttpStatusCode.OK)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("EntityAnalysisModelReprocessingRuleInstanceDelete");
        }

        private static async Task<IResult> GetAsync(
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"GET {Base}: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await EntityAnalysisModelReprocessingRuleInstanceService.CreateAsync(dbContext, user,
                    log, stringLocalizerFactory, serviceChangeBus, token);

                var result = await service.GetAsync(token);

                return TypedResults.Ok(result);
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"GET {Base}: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {Base}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> GetByEntityAnalysisModelReprocessingIdAsync(
            int entityAnalysisModelReprocessingId, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"GET {Base}/ByEntityAnalysisModelReprocessingId: entry entityAnalysisModelReprocessingId={entityAnalysisModelReprocessingId} user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await EntityAnalysisModelReprocessingRuleInstanceService.CreateAsync(dbContext, user,
                    log, stringLocalizerFactory, serviceChangeBus, token);

                var result = await service.GetByEntityAnalysisModelReprocessingIdAsync(
                    entityAnalysisModelReprocessingId, token);

                return TypedResults.Ok(result);
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/ByEntityAnalysisModelReprocessingId: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/ByEntityAnalysisModelReprocessingId: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"GET {Base}/ByEntityAnalysisModelReprocessingId: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {Base}/ByEntityAnalysisModelReprocessingId: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> GetByIdAsync(
            int id, HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"GET {Base}/{id}: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await EntityAnalysisModelReprocessingRuleInstanceService.CreateAsync(dbContext, user,
                    log, stringLocalizerFactory, serviceChangeBus, token);

                var result = await service.GetByIdAsync(id, token: token);

                return TypedResults.Ok(result);
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/{id}: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/{id}: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"GET {Base}/{id}: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {Base}/{id}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> CreateByExistingUpdateUncompletedAsync(
            [FromBody] EntityAnalysisModelReprocessingRuleInstanceDto model, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"POST {Base}/ByExistingUpdateUncompleted: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await EntityAnalysisModelReprocessingRuleInstanceService.CreateAsync(dbContext, user,
                    log, stringLocalizerFactory, serviceChangeBus, token);

                var result = await service.InsertByExistingUpdateUncompletedAsync(model, token);

                return TypedResults.Ok(result);
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/ByExistingUpdateUncompleted: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/ByExistingUpdateUncompleted: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ConflictException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/ByExistingUpdateUncompleted: 409 user={user}");
                }

                return TypedResults.Conflict(new { code = ex.Code, message = ex.Message });
            }
            catch (DtoValidationException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"POST {Base}/ByExistingUpdateUncompleted: 400 user={user} errors={ex.Result.Errors.Count}");
                }

                return TypedResults.BadRequest(ex.Result);
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"POST {Base}/ByExistingUpdateUncompleted: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"POST {Base}/ByExistingUpdateUncompleted: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> CreateAsync(
            [FromBody] EntityAnalysisModelReprocessingRuleInstanceDto model, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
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
                var service = await EntityAnalysisModelReprocessingRuleInstanceService.CreateAsync(dbContext, user,
                    log, stringLocalizerFactory, serviceChangeBus, token);

                var result = await service.InsertByExistingUpdateUncompletedAsync(model, token);

                return TypedResults.Ok(result);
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
            catch (ConflictException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}: 409 user={user}");
                }

                return TypedResults.Conflict(new { code = ex.Code, message = ex.Message });
            }
            catch (DtoValidationException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}: 400 user={user} errors={ex.Result.Errors.Count}");
                }

                return TypedResults.BadRequest(ex.Result);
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

        private static async Task<IResult> DeleteAsync(
            int id, HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"DELETE {Base}/{id}: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await EntityAnalysisModelReprocessingRuleInstanceService.CreateAsync(dbContext, user,
                    log, stringLocalizerFactory, serviceChangeBus, token);

                await service.DeleteAsync(id, token);

                return TypedResults.Ok();
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"DELETE {Base}/{id}: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"DELETE {Base}/{id}: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (NotFoundException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"DELETE {Base}/{id}: 404 (not found) user={user}");
                }

                return TypedResults.NotFound();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"DELETE {Base}/{id}: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"DELETE {Base}/{id}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}