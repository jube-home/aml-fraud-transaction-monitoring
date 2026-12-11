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
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Dto.Query.CaseWorkflowRiskSummary;
using Jube.Service.Exceptions.Query.CaseWorkflowRiskSummary;
using Jube.Service.Query.CaseWorkflowRiskSummary;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Query
{
    public static class CaseWorkflowRiskSummaryEndpoints
    {
        private const string Base = "/api/CaseWorkflowRiskSummary";

        public static void MapCaseWorkflowRiskSummaryEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base).RequireAuthorization().WithTags("CaseWorkflowRiskSummary");

            group.MapGet("ByCaseWorkflowGuid/{caseWorkflowGuid:guid}", GetAsync)
                .RequirePermission(CaseWorkflowRiskSummaryService.RequiredPermissions)
                .Produces<CaseWorkflowRiskSummaryDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("CaseWorkflowRiskSummaryByCaseWorkflowGuid");
        }

        private static async Task<IResult> GetAsync(Guid caseWorkflowGuid, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceChangeBus bus, CancellationToken token)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await CaseWorkflowRiskSummaryService.CreateAsync(dbContext,
                    httpContext.User.Identity?.Name, dynamicEnvironment, log,
                    httpContext.RequestServices.GetRequiredService<IStringLocalizerFactory>(), bus, token);

                return TypedResults.Ok(await service.GetAsync(caseWorkflowGuid, token));
            }
            catch (NotAuthenticatedException)
            {
                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                return TypedResults.Forbid();
            }
            catch (NotFoundException)
            {
                return TypedResults.NotFound();
            }
        }
    }
}
