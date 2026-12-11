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

using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.App.Endpoints.AskJoobyAnalytics.Models;
using Jube.Dto.EntityApproval;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.AskJoobyAnalyticsInstance;
using Jube.Service.Repository.AdvancedAnalyticsOperation;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using Jube.Service.Repository.AskJoobyAnalyticsInstance.Models;

namespace Jube.App.Endpoints.AskJoobyAnalytics
{
    public static class AskJoobyAnalyticsInstanceEndpoints
    {
        private const string Base = "/api/AskJoobyAnalyticsInstance";

        public static void MapAskJoobyAnalyticsInstanceEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("AskJoobyAnalyticsInstance");

            group.MapGet("", ListAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.Analytics])
                .Produces<List<AskJoobyAnalyticsInstanceDto>>()
                .WithName("AskJoobyAnalyticsInstanceList");

            group.MapGet("{id:int}", GetByIdAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.Analytics])
                .Produces<AskJoobyAnalyticsInstanceDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyAnalyticsInstanceGetById");

            group.MapDelete("{id:int}", DeleteAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.Analytics])
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.OK)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyAnalyticsInstanceDelete");

            group.MapPut("{id:int}/active", SetActiveAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.PromoteModel])
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyAnalyticsInstanceDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyAnalyticsInstanceSetActive");

            group.MapPost("{id:int}/Resubmit", ResubmitAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.PromoteModel])
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyAnalyticsInstanceDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyAnalyticsInstanceResubmit");

            group.MapPost("{id:int}/Retract", RetractAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.PromoteModel])
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyAnalyticsInstanceDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("AskJoobyAnalyticsInstanceRetract");

            var legacy = endpoints.MapGroup("/api/AdvancedAnalyticsInstance")
                .RequireAuthorization()
                .WithTags("AskJoobyAnalyticsInstance");

            legacy.MapGet("", ListAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.Analytics])
                .Produces<List<AskJoobyAnalyticsInstanceDto>>()
                .ExcludeFromDescription().WithName("AdvancedAnalyticsInstanceList");

            legacy.MapGet("{id:int}", GetByIdAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.Analytics])
                .Produces<AskJoobyAnalyticsInstanceDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .ExcludeFromDescription().WithName("AdvancedAnalyticsInstanceGetById");

            legacy.MapDelete("{id:int}", DeleteAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.Analytics])
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.OK)
                .Produces((int)HttpStatusCode.NotFound)
                .ExcludeFromDescription().WithName("AdvancedAnalyticsInstanceDelete");

            legacy.MapPut("{id:int}/active", SetActiveAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.PromoteModel])
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyAnalyticsInstanceDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .ExcludeFromDescription().WithName("AdvancedAnalyticsInstanceSetActive");

            legacy.MapPost("{id:int}/Resubmit", ResubmitAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.PromoteModel])
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyAnalyticsInstanceDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.NotFound)
                .ExcludeFromDescription().WithName("AdvancedAnalyticsInstanceResubmit");

            legacy.MapPost("{id:int}/Retract", RetractAsync)
                .RequirePermission([AdvancedAnalyticsPermissionSpecifications.PromoteModel])
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyAnalyticsInstanceDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.NotFound)
                .ExcludeFromDescription().WithName("AdvancedAnalyticsInstanceRetract");
        }

        private static Task<IResult> ListAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token, int take = 200, int? afterId = null,
            int? entityAnalysisModelId = null, bool includeDeleted = false)
        {
            return AskJoobyAnalyticsEndpointRunner.RunAsync("GET", Base, httpContext, log, dynamicEnvironment,
                async dbContext =>
                {
                    var service = await AskJoobyAnalyticsInstanceService.CreateAsync(dbContext,
                        httpContext.User.Identity?.Name, log, stringLocalizerFactory, serviceChangeBus, token);

                    var result = await service.ListAsync(take, afterId, entityAnalysisModelId, includeDeleted,
                        token);

                    return TypedResults.Ok(result.Items);
                });
        }

        private static Task<IResult> GetByIdAsync(int id, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return AskJoobyAnalyticsEndpointRunner.RunAsync("GET", $"{Base}/{id}", httpContext, log,
                dynamicEnvironment, async dbContext =>
                {
                    var service = await AskJoobyAnalyticsInstanceService.CreateAsync(dbContext,
                        httpContext.User.Identity?.Name, log, stringLocalizerFactory, serviceChangeBus, token);

                    var result = await service.GetByIdAsync(id, token);

                    return result == null ? TypedResults.NotFound() : TypedResults.Ok(result);
                });
        }

        private static Task<IResult> DeleteAsync(int id, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return AskJoobyAnalyticsEndpointRunner.RunAsync("DELETE", $"{Base}/{id}", httpContext, log,
                dynamicEnvironment, async dbContext =>
                {
                    var service = await AskJoobyAnalyticsInstanceService.CreateAsync(dbContext,
                        httpContext.User.Identity?.Name, log, stringLocalizerFactory, serviceChangeBus, token);

                    await service.DeleteAsync(id, token);

                    return TypedResults.Ok();
                });
        }

        private static Task<IResult> SetActiveAsync(int id, SetActiveRequest request, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            return AskJoobyAnalyticsEndpointRunner.RunAsync("PUT", $"{Base}/{id}/active", httpContext, log,
                dynamicEnvironment, async dbContext =>
                {
                    if (request?.Active == null)
                    {
                        return TypedResults.BadRequest();
                    }

                    var service = await AskJoobyAnalyticsInstanceService.CreateAsync(dbContext,
                        httpContext.User.Identity?.Name, log, stringLocalizerFactory, serviceChangeBus, token);

                    var result = await service.SetActiveAsync(id, request.Active.Value, token);

                    return TypedResults.Ok(result);
                });
        }

        private static Task<IResult> ResubmitAsync(int id, EntityApprovalActionRequestDto body,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            return AskJoobyAnalyticsEndpointRunner.RunAsync("POST", $"{Base}/{id}/Resubmit", httpContext, log,
                dynamicEnvironment, async dbContext =>
                {
                    var service = await AskJoobyAnalyticsInstanceService.CreateAsync(dbContext,
                        httpContext.User.Identity?.Name, log, stringLocalizerFactory, serviceChangeBus, token);

                    var result = await service.ResubmitAsync(id, body?.Note, token);

                    return TypedResults.Ok(result);
                });
        }

        private static Task<IResult> RetractAsync(int id, EntityApprovalActionRequestDto body,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
        {
            return AskJoobyAnalyticsEndpointRunner.RunAsync("POST", $"{Base}/{id}/Retract", httpContext, log,
                dynamicEnvironment, async dbContext =>
                {
                    var service = await AskJoobyAnalyticsInstanceService.CreateAsync(dbContext,
                        httpContext.User.Identity?.Name, log, stringLocalizerFactory, serviceChangeBus, token);

                    var result = await service.RetractAsync(id, body?.Note, token);

                    return TypedResults.Ok(result);
                });
        }
    }
}