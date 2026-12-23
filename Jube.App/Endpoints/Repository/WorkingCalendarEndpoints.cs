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

using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.Data.Context;
using Jube.Dto.Repository.WorkingCalendar;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.WorkingCalendar;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class WorkingCalendarEndpoints
    {
        private const string Base = "/api/WorkingCalendar";

        public static void MapWorkingCalendarEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(WorkingCalendarService.RequiredPermissions)
                .WithTags("WorkingCalendar");

            group.MapGet("", GetAsync)
                .Produces<WorkingCalendarDto>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("WorkingCalendarGet");

            group.MapPut("", ReplaceAsync)
                .ValidateAntiforgeryForCookieSessions()
                .Produces<WorkingCalendarDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("WorkingCalendarReplace");
        }

        private static Task<IResult> GetAsync(HttpContext context, ILog log,
            DynamicEnvironment.DynamicEnvironment environment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("GET", Base, context, log, environment, stringLocalizerFactory, serviceChangeBus,
                async service => TypedResults.Ok(await service.GetAsync(token)), token);
        }

        private static Task<IResult> ReplaceAsync([FromBody] WorkingCalendarDto request, HttpContext context,
            ILog log, DynamicEnvironment.DynamicEnvironment environment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, CancellationToken token)
        {
            return ExecuteAsync("PUT", Base, context, log, environment, stringLocalizerFactory, serviceChangeBus,
                async service => TypedResults.Ok(await service.ReplaceAsync(request, token)), token);
        }

        private static async Task<IResult> ExecuteAsync(string method, string route, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            Func<WorkingCalendarService, Task<IResult>> action, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await WorkingCalendarService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, token);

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