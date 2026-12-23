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
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Dto.Query.CaseWorkflowDisplayExecution;
using Jube.Service.Exceptions.Query.CaseWorkflowDisplayExecution;
using Jube.Service.CaseDispatch;
using Jube.Service.Query.CaseWorkflowDisplayExecution;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Query
{
    public static class CaseWorkflowDisplayExecutionEndpoints
    {
        private const string Base = "/api/CaseWorkflowDisplayExecution";

        public static void MapCaseWorkflowDisplayExecutionEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("CaseWorkflowDisplayExecution");

            group.MapPost("", ExecuteAsync)
                .RequirePermission(CaseWorkflowDisplayExecutionService.RequiredPermissions)
                .Produces<string>()
                .WithName("CaseWorkflowDisplayExecutionExecute");

            group.MapPost("TestSql", TestSqlAsync)
                .RequirePermission(CaseWorkflowDisplayExecutionService.RequiredPermissions)
                .RequirePermission(CaseSqlGuard.RequiredPermissions)
                .Produces<CaseWorkflowDisplayExecutionSqlTestResultDto>()
                .WithName("CaseWorkflowDisplayExecutionTestSql");

            group.MapPost("Dispatches", ListDispatchesAsync)
                .RequirePermission(CaseWorkflowDisplayExecutionService.RequiredPermissions)
                .Produces<List<CaseWorkflowDisplayExecutionDispatchDto>>()
                .WithName("CaseWorkflowDisplayExecutionListDispatches");

            group.MapPost("FormEntries", RenderFormEntriesAsync)
                .RequirePermission(CaseWorkflowDisplayExecutionService.RequiredPermissions)
                .Produces<List<CaseWorkflowDisplayExecutionFormEntryViewDto>>()
                .WithName("CaseWorkflowDisplayExecutionRenderFormEntries");

            group.MapPost("Form", RenderFormAsync)
                .RequirePermission(CaseWorkflowDisplayExecutionService.RequiredPermissions)
                .Produces<CaseWorkflowDisplayExecutionFormRenderResultDto>()
                .WithName("CaseWorkflowDisplayExecutionRenderForm");
        }

        private static async Task<IResult> ExecuteAsync([FromBody] CaseWorkflowDisplayExecutionDto model,
            HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, Engine.Helpers.JsonSerializationHelper jsonSerializationHelper,
            CancellationToken token)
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
                var service = await CaseWorkflowDisplayExecutionService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                return TypedResults.Ok(await service.ExecuteAsync(model, token));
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
            catch (TemplateInvalidException e)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}: 422 (template invalid) user={user}");
                }

                return TypedResults.UnprocessableEntity(e.Message);
            }
            catch (NotFoundException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}: 400 (case, display or status not found) user={user}");
                }

                return TypedResults.BadRequest();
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

        private static async Task<IResult> RenderFormAsync([FromBody] CaseWorkflowDisplayExecutionFormRenderDto model,
            HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, Engine.Helpers.JsonSerializationHelper jsonSerializationHelper,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"POST {Base}/Form: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseWorkflowDisplayExecutionService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                return TypedResults.Ok(await service.RenderFormAsync(model, token));
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Form: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Form: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (TemplateInvalidException e)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Form: 422 (template invalid) user={user}");
                }

                return TypedResults.UnprocessableEntity(e.Message);
            }
            catch (NotFoundException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Form: 400 (case, display or status not found) user={user}");
                }

                return TypedResults.BadRequest();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"POST {Base}/Form: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"POST {Base}/Form: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> RenderFormEntriesAsync(
            [FromBody] CaseWorkflowDisplayExecutionFormEntriesRenderDto model,
            HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, Engine.Helpers.JsonSerializationHelper jsonSerializationHelper,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"POST {Base}/FormEntries: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseWorkflowDisplayExecutionService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                return TypedResults.Ok(await service.RenderFormEntriesAsync(model, token));
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/FormEntries: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/FormEntries: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (TemplateInvalidException e)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/FormEntries: 422 (template invalid) user={user}");
                }

                return TypedResults.UnprocessableEntity(e.Message);
            }
            catch (NotFoundException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/FormEntries: 400 (case, display or status not found) user={user}");
                }

                return TypedResults.BadRequest();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"POST {Base}/FormEntries: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"POST {Base}/FormEntries: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> ListDispatchesAsync(
            [FromBody] CaseWorkflowDisplayExecutionDispatchesDto model,
            HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, Engine.Helpers.JsonSerializationHelper jsonSerializationHelper,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"POST {Base}/Dispatches: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseWorkflowDisplayExecutionService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                return TypedResults.Ok(await service.ListDispatchesAsync(model, token));
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Dispatches: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Dispatches: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (TemplateInvalidException e)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Dispatches: 422 (template invalid) user={user}");
                }

                return TypedResults.UnprocessableEntity(e.Message);
            }
            catch (NotFoundException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Dispatches: 400 (case, display or status not found) user={user}");
                }

                return TypedResults.BadRequest();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"POST {Base}/Dispatches: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"POST {Base}/Dispatches: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static async Task<IResult> TestSqlAsync([FromBody] CaseWorkflowDisplayExecutionSqlTestDto model,
            HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, Engine.Helpers.JsonSerializationHelper jsonSerializationHelper,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"POST {Base}/TestSql: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseWorkflowDisplayExecutionService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                return TypedResults.Ok(await service.TestSqlAsync(model, token));
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/TestSql: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/TestSql: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (TemplateInvalidException e)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/TestSql: 422 (template invalid) user={user}");
                }

                return TypedResults.UnprocessableEntity(e.Message);
            }
            catch (NotFoundException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/TestSql: 400 (case, display or status not found) user={user}");
                }

                return TypedResults.BadRequest();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"POST {Base}/TestSql: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"POST {Base}/TestSql: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}