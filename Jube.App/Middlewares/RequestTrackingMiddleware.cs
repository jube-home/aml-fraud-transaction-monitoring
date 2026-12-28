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

namespace Jube.App.Middlewares
{
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Models;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Routing;

    public class RequestTrackingMiddleware(RequestDelegate next)
    {
        private static int activeRequests;
        private static int holdRelevantRequests;
        private static long requestNumber;

        private static readonly ConcurrentDictionary<long, (string Method, Endpoint Endpoint, PathString Path)>
            inFlight = new();

        public static int ActiveRequests => Volatile.Read(ref activeRequests);

        public static int HoldRelevantRequests => Volatile.Read(ref holdRelevantRequests);

        public static IReadOnlyList<string> InFlight()
        {
            return [.. inFlight.Values.Select(s => Describe(s.Method, s.Endpoint, s.Path))];
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // codeql[cs/static-field-written-by-instance]
            Interlocked.Increment(ref activeRequests);

            // codeql[cs/static-field-written-by-instance]
            var number = Interlocked.Increment(ref requestNumber);
            inFlight[number] = (context.Request.Method, context.GetEndpoint(), context.Request.Path);

            var holdRelevant = context.Request.Path.StartsWithSegments("/api")
                               && context.GetEndpoint()?.Metadata
                                   .GetMetadata<AllowDuringPlatformHoldMetadata>() is null;

            if (holdRelevant)
            {
                // codeql[cs/static-field-written-by-instance]
                Interlocked.Increment(ref holdRelevantRequests);
            }

            try
            {
                await next(context).ConfigureAwait(false);
            }
            finally
            {
                inFlight.TryRemove(number, out _);
                // codeql[cs/static-field-written-by-instance]
                Interlocked.Decrement(ref activeRequests);

                if (holdRelevant)
                {
                    // codeql[cs/static-field-written-by-instance]
                    Interlocked.Decrement(ref holdRelevantRequests);
                }
            }
        }

        public static async Task WaitForRequestsToDrainAsync(CancellationToken cancellationToken = default)
        {
            while (activeRequests > 0 && !cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(100, cancellationToken).ConfigureAwait(false);
            }
        }

        private static string Describe(string method, Endpoint endpoint, PathString path)
        {
            var route = (endpoint as RouteEndpoint)?.RoutePattern.RawText ??
                        new string((path.Value ?? string.Empty).Where(w => !char.IsControl(w)).ToArray());

            return $"{method} {route}";
        }
    }
}