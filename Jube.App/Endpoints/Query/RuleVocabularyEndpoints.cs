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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Dto.Query.RuleVocabulary;
using Jube.Service.Exceptions.Query.RuleVocabulary;
using Jube.Service.Query.RuleVocabulary;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Query
{
    public static class RuleVocabularyEndpoints
    {
        private const string Base = "/api/RuleVocabulary";

        public static void MapRuleVocabularyEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("RuleVocabulary");

            group.MapGet("", GetAllAsync)
                .RequirePermission(RuleVocabularyService.RequiredPermissions)
                .Produces<System.Collections.Generic.List<RuleVocabularyWordDto>>()
                .WithName("RuleVocabularyGetAll");

            group.MapGet("ByRuleParseTypeId/{ruleParseTypeId:int}", GetByRuleParseTypeIdAsync)
                .RequirePermission(RuleVocabularyService.RequiredPermissions)
                .Produces<System.Collections.Generic.List<RuleVocabularyWordDto>>()
                .WithName("RuleVocabularyGetByRuleParseTypeId");
        }

        private static Task<IResult> GetAllAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return GetAsync(null, httpContext, log, dynamicEnvironment, localizers, bus, token);
        }

        private static Task<IResult> GetByRuleParseTypeIdAsync(int ruleParseTypeId, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return GetAsync(ruleParseTypeId, httpContext, log, dynamicEnvironment, localizers, bus, token);
        }

        private static async Task<IResult> GetAsync(int? ruleParseTypeId, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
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
                var service = await RuleVocabularyService.CreateAsync(dbContext, user, log, localizers, bus, token);

                return TypedResults.Ok(await service.GetAllAsync(ruleParseTypeId, token));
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

                return TypedResults.StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}