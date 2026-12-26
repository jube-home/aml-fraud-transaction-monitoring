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
using Jube.App.Code.Authorization;
using Jube.Data.Context;
using Jube.Data.Helpers.Exceptions;
using Jube.Dto.Payload;
using Jube.Dto.RespConnectionMultiplexerMetric;
using Jube.Service.Exceptions.RespConnectionMultiplexerMetric;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.RespConnectionMultiplexerMetric;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints
{
    public static class RespConnectionMultiplexerMetricEndpoints
    {
        private const string Base = "/api/RespConnectionMultiplexerMetric";

        public static void MapRespConnectionMultiplexerMetricEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequireLandlord()
                .WithTags("RespConnectionMultiplexerMetric");

            group.MapGet("", GetAsync)
                .Produces<PayloadResult<RespConnectionMultiplexerMetricDto>>()
                .WithName("RespConnectionMultiplexerMetricGetAll");

            endpoints.MapGroup("/api/RedisConnectionMultiplexerMetric")
                .RequireAuthorization()
                .RequireLandlord()
                .WithTags("RespConnectionMultiplexerMetric")
                .MapGet("", GetAsync)
                .Produces<PayloadResult<RespConnectionMultiplexerMetricDto>>()
                .ExcludeFromDescription()
                .WithName("RedisConnectionMultiplexerMetricGetAll");
        }

        private static async Task<IResult> GetAsync(
            int? take, DateTime? from, DateTime? to, string search, double? samplePercentage,
            string sortField, string sortDirection, HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token)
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
                var service = await RespConnectionMultiplexerMetricService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

                var result = await service.ListAsync(take ?? 100000, from, to, search, samplePercentage,
                    sortField, sortDirection, token);

                return TypedResults.Ok(result);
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
            catch (SortNotRecognisedException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}: 400 (sort not recognised) user={user}");
                }

                return TypedResults.BadRequest(new { message = ex.Message });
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