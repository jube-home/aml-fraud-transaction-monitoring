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
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.Data.Context;
using Jube.Dto.Query.EntityAnalysisModelInvokeExample;
using Jube.Service.Exceptions.Query.EntityAnalysisModelInvokeExample;
using Jube.Service.Query.EntityAnalysisModelInvokeExample;
using Jube.Service.Query.EntityAnalysisModelInvokeExample.Models;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Query
{
    public static class EntityAnalysisModelInvokeExampleEndpoints
    {
        private const string Base = "/api/EntityAnalysisModelInvokeExample";
        private const string AuthenticationModeHeader = "X-Relay-Authentication";
        private const string ApiKeyHeader = "X-Relay-Api-Key";

        public static void MapEntityAnalysisModelInvokeExampleEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("EntityAnalysisModelInvokeExample");

            group.MapGet("{entityAnalysisModelId:int}", GetAsync)
                .RequirePermission(EntityAnalysisModelInvokeExampleService.RequiredPermissions)
                .Produces<EntityAnalysisModelInvokeExampleDto>()
                .WithName("EntityAnalysisModelInvokeExampleGet");

            group.MapPost("{entityAnalysisModelId:int}/Relay", RelayAsync)
                .RequirePermission(EntityAnalysisModelInvokeExampleService.RequiredPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<EntityAnalysisModelInvokeExampleRelayResponseDto>()
                .WithName("EntityAnalysisModelInvokeExampleRelay");

            group.MapGet("{entityAnalysisModelId:int}/Relay/Callback/{entryGuid:guid}", RelayCallbackAsync)
                .RequirePermission(EntityAnalysisModelInvokeExampleService.RequiredPermissions)
                .Produces<EntityAnalysisModelInvokeExampleRelayResponseDto>()
                .WithName("EntityAnalysisModelInvokeExampleRelayCallback");
        }

        private static Task<IResult> GetAsync(int entityAnalysisModelId, HttpContext httpContext,
            CancellationToken token)
        {
            return ExecuteAsync(httpContext,
                (service, t) => service.GetAsync(entityAnalysisModelId, t), token);
        }

        private static Task<IResult> RelayAsync(int entityAnalysisModelId,
            EntityAnalysisModelInvokeExampleRelayRequestDto model, HttpContext httpContext, CancellationToken token)
        {
            var credential = CredentialOf(httpContext.Request);

            return ExecuteAsync(httpContext,
                (service, t) => service.RelayAsync(entityAnalysisModelId, model, credential, t), token);
        }

        private static Task<IResult> RelayCallbackAsync(int entityAnalysisModelId, Guid entryGuid,
            HttpContext httpContext, CancellationToken token)
        {
            var credential = CredentialOf(httpContext.Request);

            return ExecuteAsync(httpContext,
                (service, t) => service.RelayCallbackAsync(entityAnalysisModelId, entryGuid, credential, t), token);
        }

        private static InvokeRelayCredential CredentialOf(HttpRequest request)
        {
            if (!"Session".Equals(request.Headers[AuthenticationModeHeader].ToString(),
                    StringComparison.OrdinalIgnoreCase))
            {
                return new InvokeRelayCredential(false, request.Headers[ApiKeyHeader].ToString());
            }

            var authorization = request.Headers.Authorization.ToString();

            var token = authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? authorization["Bearer ".Length..].Trim()
                : request.Cookies[CookieSessionRequest.AuthenticationCookieName];

            return new InvokeRelayCredential(true, token);
        }

        private static async Task<IResult> ExecuteAsync<T>(HttpContext httpContext,
            Func<EntityAnalysisModelInvokeExampleService, CancellationToken, Task<T>> operation,
            CancellationToken token)
        {
            var services = httpContext.RequestServices;
            var log = services.GetRequiredService<ILog>();
            var dynamicEnvironment = services.GetRequiredService<DynamicEnvironment.DynamicEnvironment>();
            var user = httpContext.User.Identity?.Name;
            var route = $"{httpContext.Request.Method} {httpContext.Request.Path}";

            if (log.IsDebugEnabled)
            {
                log.Debug($"{route}: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await EntityAnalysisModelInvokeExampleService.CreateAsync(dbContext, user, log,
                    services.GetRequiredService<IStringLocalizerFactory>(),
                    services.GetRequiredService<IServiceChangeBus>(), dynamicEnvironment, token);

                return TypedResults.Ok(await operation(service, token));
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{route}: 403 (not authenticated) user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (ForbiddenException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{route}: 403 user={user}");
                }

                return TypedResults.Forbid();
            }
            catch (DtoValidationException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{route}: 400 user={user} errors={ex.Result.Errors.Count}");
                }

                return TypedResults.BadRequest(ex.Result);
            }
            catch (NotFoundException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{route}: 404 user={user}");
                }

                return TypedResults.NotFound();
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"{route}: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"{route}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}