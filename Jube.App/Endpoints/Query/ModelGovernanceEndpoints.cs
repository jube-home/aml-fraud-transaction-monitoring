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
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Query.ModelGovernance;
using Jube.Resources;
using Jube.Service.Charts;
using Jube.Service.Exceptions.Query.Charts;
using Jube.Service.Exceptions.Query.ModelGovernance;
using Jube.Service.Query.ModelGovernance;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Query
{
    public static class ModelGovernanceEndpoints
    {
        private const string Base = "/api/ModelGovernance";

        public static void MapModelGovernanceEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base).RequireAuthorization().WithTags("ModelGovernance");

            group.MapGet("", InventoryAsync)
                .RequirePermission(ModelGovernanceService.RequiredPermissions)
                .Produces<List<ModelGovernanceInventoryRowDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ModelGovernanceInventory");
            group.MapGet("ByKindIdModelGuid/{kindId:int}/{modelGuid:guid}", GetAsync)
                .RequirePermission(ModelGovernanceService.RequiredPermissions)
                .Produces<ModelGovernanceHistoryDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ModelGovernanceByModel");
            group.MapGet("Owners", OwnersAsync)
                .RequirePermission(ModelGovernanceService.RequiredPermissions)
                .Produces<List<string>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ModelGovernanceListOwners");
            group.MapGet("Monitoring/ByEntityAnalysisModelGuid/{modelGuid:guid}", DriftObservationsAsync)
                .RequirePermission(ModelGovernanceService.RequiredPermissions)
                .Produces<List<ModelGovernanceDriftObservationDto>>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ModelGovernanceDriftObservations");
            group.MapGet("Signals/ByEntityAnalysisModelGuid/{modelGuid:guid}/{days:int}", SignalAnalysisAsync)
                .RequirePermission(ModelGovernanceService.RequiredPermissions)
                .Produces<ModelGovernanceSignalAnalysisDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ModelGovernanceSignalAnalysis");
            group.MapPost("Signals/Chart", SignalChartAsync)
                .RequirePermission(ModelGovernanceService.RequiredPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<string>(contentType: "image/svg+xml")
                .Produces<string>(contentType: "text/plain")
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ModelGovernanceSignalChart");
            group.MapPost("Set", SetAsync).ValidateAntiforgeryForCookieSessions()
                .RequirePermission(ModelGovernanceService.RequiredPermissions)
                .Produces<ModelGovernanceRecordDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ModelGovernanceSet");
        }

        private static Task<IResult> InventoryAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, bus,
                async service => TypedResults.Ok(await service.InventoryAsync(token)), token);
        }

        private static Task<IResult> GetAsync(int kindId, Guid modelGuid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, bus,
                async service => TypedResults.Ok(await service.GetAsync(kindId, modelGuid, token)), token);
        }

        private static Task<IResult> OwnersAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, bus,
                async service => TypedResults.Ok(await service.ListOwnersAsync(token)), token);
        }

        private static Task<IResult> DriftObservationsAsync(Guid modelGuid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, bus,
                async service => TypedResults.Ok(await service.DriftObservationsAsync(modelGuid, token)), token);
        }

        private static Task<IResult> SignalAnalysisAsync(Guid modelGuid, int days, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, bus,
                async service => TypedResults.Ok(await service.SignalAnalysisAsync(modelGuid, days, token)), token);
        }

        private static Task<IResult> SignalChartAsync([FromBody] ModelGovernanceSignalChartRequestDto request,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IServiceChangeBus bus, CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, bus, async service =>
            {
                var analysis = await service.SignalAnalysisAsync(request.ModelGuid, request.Days, token);

                return ChartResponse.Svg(httpContext,
                    ModelSignalChartRenderer.Render(analysis, request.SourceId, request.Name, request.Dark,
                        httpContext.RequestServices.GetRequiredService<IStringLocalizerFactory>()
                            .Create(typeof(ModelGovernanceResources))));
            }, token);
        }

        private static Task<IResult> SetAsync([FromBody] ModelGovernanceRecordDto model, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus bus,
            CancellationToken token)
        {
            return ExecuteAsync(httpContext, log, dynamicEnvironment, bus,
                async service => TypedResults.Ok(await service.SetAsync(model, token)), token);
        }

        private static async Task<IResult> ExecuteAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus bus,
            Func<ModelGovernanceService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                return await action(await ModelGovernanceService.CreateAsync(dbContext, user, log,
                    httpContext.RequestServices.GetRequiredService<IStringLocalizerFactory>(), bus,
                    token));
            }
            catch (NotAuthenticatedException)
            {
                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                return TypedResults.Forbid();
            }
            catch (DtoValidationException ex)
            {
                return TypedResults.BadRequest(ex.Result);
            }
            catch (ArgumentNullException)
            {
                return TypedResults.BadRequest();
            }
            catch (NothingToChartException ex)
            {
                return Results.Text(ex.Message, "text/plain");
            }
            catch (NotFoundException)
            {
                return TypedResults.NotFound();
            }
            catch (ConflictException ex)
            {
                return TypedResults.Conflict(ex.Message);
            }
        }
    }
}