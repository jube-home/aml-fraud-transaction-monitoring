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

using System.Net.Mime;
using System.Text.Json;
using System.Threading.Tasks;
using Jube.App.Middlewares.Models;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;

namespace Jube.App.Middlewares
{
    public class PlatformHoldMiddleware(RequestDelegate next)
    {
        public const string HeaderName = "X-Platform-Hold";
        public const string Code = "PlatformHold";
        private const string RetryAfterSeconds = "5";
        private static readonly JsonSerializerOptions options = new(JsonSerializerDefaults.Web);

        public async Task InvokeAsync(HttpContext context, IStringLocalizerFactory localizerFactory)
        {
            if (!PlatformHoldGate.IsHeld()
                || !context.Request.Path.StartsWithSegments("/api")
                || context.GetEndpoint()?.Metadata.GetMetadata<AllowDuringPlatformHoldMetadata>() is not null)
            {
                await next(context);

                return;
            }

            var message = localizerFactory.Create(typeof(PlatformHoldResources))[PlatformHoldResources.HoldInProgress]
                .Value;

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.Headers.RetryAfter = RetryAfterSeconds;
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers[HeaderName] = "true";
            context.Response.ContentType = MediaTypeNames.Application.Json;

            await context.Response.WriteAsync(JsonSerializer.Serialize(new { code = Code, message }, options));
        }
    }
}
