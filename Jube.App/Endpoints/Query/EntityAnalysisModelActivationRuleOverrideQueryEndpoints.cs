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
using Jube.Dto.Query.EntityAnalysisModelActivationRuleOverrideQuery;
using Jube.Service.Exceptions.Query.EntityAnalysisModelActivationRuleOverrideQuery;
using Jube.Service.Query.EntityAnalysisModelActivationRuleOverrideQuery;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Query
{
    public static class EntityAnalysisModelActivationRuleOverrideQueryEndpoints
    {
        private const string Base = "/api/GetEntityAnalysisModelActivationRuleOverrideQuery";

        public static void MapEntityAnalysisModelActivationRuleOverrideQueryEndpoints(
            this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("EntityAnalysisModelActivationRuleOverrideQuery");

            group.MapGet("", GetAsync)
                .RequirePermission(EntityAnalysisModelActivationRuleOverrideQueryService.RequiredPermissions)
                .Produces<List<EntityAnalysisModelActivationRuleOverrideQueryDto>>()
                .WithName("EntityAnalysisModelActivationRuleOverrideQueryGet");
        }

        private static async Task<IResult> GetAsync(HttpContext httpContext, Guid? entityAnalysisModelGuid,
            string overrideKey,
            string overrideKeyValue, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token)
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
                var service = await EntityAnalysisModelActivationRuleOverrideQueryService.CreateAsync(dbContext,
                    user, log,
                    stringLocalizerFactory, serviceChangeBus, token);


                return TypedResults.Ok(await service.GetAsync(entityAnalysisModelGuid ?? Guid.Empty, overrideKey,
                    overrideKeyValue, token));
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
    }
}