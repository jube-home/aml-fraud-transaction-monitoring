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
using Jube.Dto.Repository.ProcessOffer;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessOffer;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class ProcessOfferEndpoints
    {
        private const string Base = "/api/ProcessOffer";

        public static void MapProcessOfferEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ProcessOffer");

            group.MapGet("ForCase/{caseId:int}", ForCaseAsync)
                .RequirePermission(ProcessOfferService.StartPermissions)
                .Produces<List<ProcessOfferCaseDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessOfferForCase");

            group.MapGet("ByEntityKindEntityGuid/{entityKind:int}/{entityGuid:guid}", ListAsync)
                .RequirePermission(ProcessOfferService.RequiredPermissions)
                .Produces<List<ProcessOfferDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("ProcessOfferList");

            group.MapPut("", ReplaceAsync)
                .RequirePermission(ProcessOfferService.RequiredPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<List<ProcessOfferDto>>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("ProcessOfferReplace");
        }

        private static Task<IResult> ForCaseAsync(int caseId, HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/ForCase/{caseId}", context, log, environment, stringLocalizerFactory,
                serviceChangeBus,
                async service => TypedResults.Ok(await service.ForCaseAsync(caseId, token)), token);
        }

        private static Task<IResult> ListAsync(int entityKind, Guid entityGuid,
            HttpContext context, ILog log, DynamicEnvironment.DynamicEnvironment environment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", $"{Base}/ByEntityKindEntityGuid/{entityKind}/{entityGuid}", context, log,
                environment, stringLocalizerFactory, serviceChangeBus,
                async service => TypedResults.Ok(await service.ListAsync(entityKind, entityGuid, token)),
                token);
        }

        private static Task<IResult> ReplaceAsync([FromBody] ProcessOfferReplaceDto request, HttpContext context,
            ILog log, DynamicEnvironment.DynamicEnvironment environment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("PUT", Base, context, log, environment, stringLocalizerFactory, serviceChangeBus,
                async service => TypedResults.Ok(await service.ReplaceAsync(request.EntityKind,
                    request.EntityGuid, request.DefinitionKeys, token)), token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Func<ProcessOfferService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await ProcessOfferService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, dynamicEnvironment, token);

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