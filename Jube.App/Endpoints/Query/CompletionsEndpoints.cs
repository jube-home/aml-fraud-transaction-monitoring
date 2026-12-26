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
using Jube.Data.Poco;
using Jube.Dto.Query.Completions;
using Jube.Service.Exceptions.Query.Completions;
using Jube.Service.Query.Completions;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Query
{
    public static class CompletionsEndpoints
    {
        private const string Base = "/api/Completions";

        public static void MapCompletionsEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("Completions");

            group.MapGet("ByCaseWorkflowId",
                    (int caseWorkflowId, HttpContext httpContext, ILog log,
                            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
                            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token) =>
                        RunAsync("ByCaseWorkflowId", false, httpContext, log, dynamicEnvironment, localizers, bus,
                            (s, t) => s.GetByCaseWorkflowIdAsync(caseWorkflowId, t), token))
                .RequirePermission(CompletionsService.ByCaseWorkflowIdPermissions)
                .Produces<List<CompletionsDto>>()
                .WithName("CompletionsGetByCaseWorkflowId");

            group.MapGet("ByCaseWorkflowGuidIncludingDeleted",
                    (Guid caseWorkflowGuid, HttpContext httpContext, ILog log,
                            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
                            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token) =>
                        RunAsync("ByCaseWorkflowGuidIncludingDeleted", true, httpContext, log, dynamicEnvironment,
                            localizers, bus,
                            (s, t) => s.GetByCaseWorkflowGuidIncludingDeletedAsync(caseWorkflowGuid, t), token))
                .RequirePermission(CompletionsService.IncludingDeletedPermissions)
                .Produces<List<CompletionsDto>>()
                .WithName("CompletionsGetByCaseWorkflowGuidIncludingDeleted");

            group.MapGet("ByCaseWorkflowIdIncludingDeleted",
                    (int caseWorkflowId, HttpContext httpContext, ILog log,
                            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
                            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token) =>
                        RunAsync("ByCaseWorkflowIdIncludingDeleted", true, httpContext, log, dynamicEnvironment,
                            localizers, bus,
                            (s, t) => s.GetByCaseWorkflowIdIncludingDeletedAsync(caseWorkflowId, t), token))
                .RequirePermission(CompletionsService.IncludingDeletedPermissions)
                .Produces<List<CompletionsDto>>()
                .WithName("CompletionsGetByCaseWorkflowIdIncludingDeleted");

            group.MapGet("ByEntityAnalysisModelId",
                    (int entityAnalysisModelId, HttpContext httpContext, ILog log,
                            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
                            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token) =>
                        RunAsync("ByEntityAnalysisModelId", false, httpContext, log, dynamicEnvironment, localizers,
                            bus, (s, t) => s.GetByEntityAnalysisModelIdAsync(entityAnalysisModelId, t), token))
                .RequirePermission(CompletionsService.ByEntityAnalysisModelIdPermissions)
                .Produces<List<CompletionsDto>>()
                .WithName("CompletionsGetByEntityAnalysisModelId");

            group.MapGet("ByEntityAnalysisModelIdParseTypeId",
                    (int entityAnalysisModelId, int parseTypeId, HttpContext httpContext, ILog log,
                            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
                            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token) =>
                        RunAsync("ByEntityAnalysisModelIdParseTypeId", false, httpContext, log, dynamicEnvironment,
                            localizers, bus,
                            (s, t) => s.GetByEntityAnalysisModelIdParseTypeIdAsync(entityAnalysisModelId,
                                parseTypeId, t), token))
                .RequirePermission(CompletionsService.ByParseTypePermissions)
                .Produces<List<CompletionsDto>>()
                .WithName("CompletionsGetByEntityAnalysisModelIdParseTypeId");

            group.MapGet("ByExhaustiveInstanceDataset",
                    (DatasetKind kind, int id, HttpContext httpContext, ILog log,
                            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
                            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token) =>
                        RunAsync("ByExhaustiveInstanceDataset", false, httpContext, log, dynamicEnvironment,
                            localizers, bus,
                            (s, t) => s.GetByExhaustiveInstanceDatasetAsync(kind, id, t), token))
                .RequirePermission(CompletionsService.ByExhaustiveInstanceDatasetPermissions)
                .Produces<List<CompletionsDto>>()
                .WithName("CompletionsGetByExhaustiveInstanceDataset");
        }

        private static async Task<IResult> RunAsync(string route, bool keyNotFoundIsNoContent,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, IServiceChangeBus bus,
            Func<CompletionsService, CancellationToken, Task<List<CompletionsDto>>> call, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"GET {Base}/{route}: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CompletionsService.CreateAsync(dbContext, user, log, localizers, bus, token);

                return TypedResults.Ok(await call(service, token));
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/{route}: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/{route}: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (NotFoundException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/{route}: 404 user={user}");
                }

                return TypedResults.NotFound();
            }
            catch (CaseWorkflowNotFoundException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/{route}: 404 (case workflow not found) user={user}");
                }

                return TypedResults.NotFound();
            }
            catch (KeyNotFoundException) when (keyNotFoundIsNoContent)
            {
                return TypedResults.StatusCode((int)HttpStatusCode.NoContent);
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"GET {Base}/{route}: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {Base}/{route}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}