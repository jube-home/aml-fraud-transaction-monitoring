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
using System.Globalization;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code.Authorization;
using Jube.Dto.SoakProbe;
using Jube.Service.Exceptions.SoakProbe;
using Jube.Service.SoakProbe;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Jube.App.Endpoints
{
    public static class SoakProbeEndpoints
    {
        private const string Base = "/api/SoakProbe";

        public static void MapSoakProbeEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequireLandlord()
                .WithTags("SoakProbe");

            group.MapPost("Collect", CollectAsync)
                .Produces<SoakProbeDto>()
                .WithName("SoakProbeCollect");

            group.MapPost("Retain", RetainAsync)
                .Produces<SoakProbeRetainDto>()
                .WithName("SoakProbeRetain");
        }

        private static Task<IResult> CollectAsync(HttpContext httpContext, ILog log, SoakProbeService service,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"POST {Base}/Collect: entry user={user}");
            }

            try
            {
                return Task.FromResult<IResult>(TypedResults.Ok(service.Collect(token)));
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"POST {Base}/Collect: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"POST {Base}/Collect: 500 user={user}", e);

                return Task.FromResult<IResult>(TypedResults.StatusCode((int)HttpStatusCode.InternalServerError));
            }
        }

        private static Task<IResult> RetainAsync(string bytes, HttpContext httpContext, ILog log,
            SoakProbeService service)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"POST {Base}/Retain: entry user={user}");
            }

            if (!long.TryParse(bytes, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Retain: 400 (bytes not a whole number) user={user}");
                }

                return Task.FromResult<IResult>(TypedResults.BadRequest(new
                {
                    message = "The bytes must be a whole number from " +
                              $"{SoakProbeRetention.MinimumBytesPerCall} to {SoakProbeRetention.MaximumBytesPerCall}."
                }));
            }

            try
            {
                return Task.FromResult<IResult>(TypedResults.Ok(service.Retain(parsed)));
            }
            catch (RetainBytesOutOfRangeException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Retain: 400 (bytes out of range) user={user}");
                }

                return Task.FromResult<IResult>(TypedResults.BadRequest(new { message = ex.Message }));
            }
            catch (RetainTotalExceededException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"POST {Base}/Retain: 400 (total exceeded) user={user}");
                }

                return Task.FromResult<IResult>(TypedResults.BadRequest(new { message = ex.Message }));
            }
            // codeql[cs/catch-of-all-exceptions]
            catch (Exception e)
            {
                log.Error($"POST {Base}/Retain: 500 user={user}", e);

                return Task.FromResult<IResult>(TypedResults.StatusCode((int)HttpStatusCode.InternalServerError));
            }
        }
    }
}