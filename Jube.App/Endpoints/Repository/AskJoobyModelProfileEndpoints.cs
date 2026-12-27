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
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.Cryptography.Interfaces;
using Jube.Data.Context;
using Jube.Data.Helpers.Exceptions;
using Jube.Dto.Repository.AskJoobyModelProfile;
using Jube.Service.Exceptions.Repository.AskJoobyModelProfile;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.AskJoobyModelProfile;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class AskJoobyModelProfileEndpoints
    {
        private const string Base = "/api/AskJoobyModelProfile";
        private const long MaxJsonBodyBytes = 32 * 1024;

        public static void MapAskJoobyModelProfileEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequireLandlord()
                .WithTags("AskJoobyModelProfile");

            group.MapGet("", (HttpContext c, ILog l, DynamicEnvironment.DynamicEnvironment e,
                        IStringLocalizerFactory f, IServiceChangeBus b, IModelProfileKeyStore k, CancellationToken t) =>
                    RunAsync("GET", c, l, e, f, b, k, async s => TypedResults.Ok(await s.ListAsync(t)), t))
                .Produces<List<AskJoobyModelProfileDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyModelProfileList");

            group.MapGet("ByGuid/{guid:guid}", (Guid guid, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e,
                        IStringLocalizerFactory f, IServiceChangeBus b, IModelProfileKeyStore k, CancellationToken t) =>
                    RunAsync("GET", c, l, e, f, b, k, async s => TypedResults.Ok(await s.GetByGuidAsync(guid, t)), t))
                .Produces<AskJoobyModelProfileDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyModelProfileGetByGuid");

            group.MapPost("", (AskJoobyModelProfileDto model, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        IModelProfileKeyStore k, CancellationToken t) =>
                    RunAsync("POST", c, l, e, f, b, k, async s => TypedResults.Ok(await s.CreateAsync(model, t)), t))
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<AskJoobyModelProfileDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyModelProfileCreate");

            group.MapPut("", (AskJoobyModelProfileDto model, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        IModelProfileKeyStore k, CancellationToken t) =>
                    RunAsync("PUT", c, l, e, f, b, k, async s => TypedResults.Ok(await s.UpdateAsync(model, t)), t))
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<AskJoobyModelProfileDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyModelProfileUpdate");

            group.MapPut("ByGuid/{guid:guid}/Key", (Guid guid, AskJoobyModelProfileKeyDto model, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        IModelProfileKeyStore k, CancellationToken t) =>
                    RunAsync("PUT", c, l, e, f, b, k,
                        async s => TypedResults.Ok(await s.SetApiKeyAsync(guid, model, t)),
                        t))
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<AskJoobyModelProfileDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyModelProfileSetApiKey");

            group.MapDelete("ByGuid/{guid:guid}/Key", (Guid guid, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        IModelProfileKeyStore k, CancellationToken t) =>
                    RunAsync("DELETE", c, l, e, f, b, k, async s => TypedResults.Ok(await s.ClearApiKeyAsync(guid, t)),
                        t))
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyModelProfileDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyModelProfileClearApiKey");

            group.MapDelete("ByGuid/{guid:guid}", (Guid guid, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        IModelProfileKeyStore k, CancellationToken t) =>
                    RunAsync("DELETE", c, l, e, f, b, k, async s =>
                    {
                        await s.DeleteAsync(guid, t);

                        return TypedResults.NoContent();
                    }, t))
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyModelProfileDelete");
        }

        private static async Task<IResult> RunAsync(string verb, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, IModelProfileKeyStore keys,
            Func<AskJoobyModelProfileService, Task<IResult>> body, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await AskJoobyModelProfileService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, keys, token);

                return await body(service);
            }
            catch (NotAuthenticatedException)
            {
                return Refuse(log, verb, "403 (not authenticated)", user, TypedResults.Forbid());
            }
            catch (ForbiddenException)
            {
                return Refuse(log, verb, "403", user, TypedResults.Forbid());
            }
            catch (NotFoundException ex)
            {
                return Refuse(log, verb, "404", user, TypedResults.NotFound(ex.Message));
            }
            catch (DtoValidationException ex)
            {
                return Refuse(log, verb, "400 (validation)", user, TypedResults.BadRequest(ex.Result));
            }
            catch (ConflictException ex)
            {
                return Refuse(log, verb, "409", user, TypedResults.Conflict(ex.Message));
            }
            catch (VersionConflictException ex)
            {
                return Refuse(log, verb, "409 (version)", user, TypedResults.Conflict(new
                {
                    code = "VersionConflict",
                    message = ex.Message,
                    suppliedVersion = ex.SuppliedVersion,
                    currentVersion = ex.CurrentVersion
                }));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"{verb} {Base}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static IResult Refuse(ILog log, string verb, string outcome, string user, IResult result)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{verb} {Base}: {outcome} user={user}");
            }

            return result;
        }
    }
}