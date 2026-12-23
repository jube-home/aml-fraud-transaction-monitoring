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
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Data.Query;
using Jube.Data.Repository.Models;
using Jube.Dto.EntityApproval;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.EntityApproval;
using Jube.Service.Exceptions.Repository.Process;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Jube.App.Endpoints.Repository
{
    public static class EntityApprovalProcessEndpoints
    {
        private const string Base = "/api/EntityApprovalProcess";

        public static void MapEntityApprovalProcessEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(ApprovalProcessService.RequiredPermissions)
                .WithTags("EntityApprovalProcess");

            group.MapPost("Start", StartAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<EntityApprovalProcessStartedDto>()
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("EntityApprovalProcessStart");
        }

        private static async Task<IResult> StartAsync([FromBody] EntityApprovalDecisionDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            CancellationToken token)
        {
            if (httpContext.RequestServices.GetService<IProcessEngine>() is null)
            {
                return TypedResults.NotFound();
            }

            if (model is null || !Enum.IsDefined(typeof(EntityApprovalKind), model.Kind))
            {
                return TypedResults.BadRequest("A declared kind of entity, its id and its version are needed.");
            }

            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ApprovalProcessService.CreateAsync(dbContext, user, log,
                    ApprovalRequirements.FromSettings(dynamicEnvironment.AppSettings), token);

                return TypedResults.Ok(await service.StartAsync((EntityApprovalKind)model.Kind, model.EntityId,
                    model.Version, token));
            }
            catch (NotAuthenticatedException)
            {
                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Start: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (NotFoundException ex)
            {
                return TypedResults.NotFound(ex.Message);
            }
            catch (ConflictException ex)
            {
                return TypedResults.Conflict(ex.Message);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"POST {Base}/Start: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}