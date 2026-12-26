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
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.Dto.Query.Health;
using Jube.Resources;
using Jube.Service.Exceptions.Query.Health;
using Jube.Service.Query.Health;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Query
{
    public static class HealthEndpoints
    {
        private const string Base = "/api/health";

        public static void MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet(Base, GetAsync)
                .AllowAnonymous()
                .WithTags("Health")
                .Produces<HealthDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.TooManyRequests)
                .WithName("HealthGet");
        }

        private static async Task<IResult> GetAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, HealthGate gate, int? windowMinutes,
            int[] family, CancellationToken token)
        {
            httpContext.Response.Headers.CacheControl = "no-store";

            if (!IsTrue(dynamicEnvironment, "EnableHealth"))
            {
                return TypedResults.NotFound();
            }

            try
            {
                var strings = httpContext.RequestServices.GetRequiredService<IStringLocalizerFactory>()
                    .Create(typeof(HealthResources));

                var request = new HealthRequestDto { WindowMinutes = windowMinutes, Family = family?.ToList() };

                return TypedResults.Ok(await HealthService.EvaluateAsync(gate, request, strings,
                    IsTrue(dynamicEnvironment, "HealthIncludeSubjects"), token));
            }
            catch (DtoValidationException ex)
            {
                return TypedResults.BadRequest(ex.Result);
            }
            catch (BusyException ex)
            {
                httpContext.Response.Headers.RetryAfter =
                    ((int)Math.Ceiling(ex.RetryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

                return TypedResults.StatusCode((int)HttpStatusCode.TooManyRequests);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"GET {Base}: 500", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static bool IsTrue(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, string name)
        {
            return dynamicEnvironment.AppSettings(name).Equals("True", StringComparison.OrdinalIgnoreCase);
        }
    }
}