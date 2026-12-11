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
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Svirfd
{
    /// <summary>
    /// Why a call to the service or its feed failed, in a form a host can act on. They derive from <see cref="HttpRequestException"/>, so code that
    /// already catches that keeps working and <see cref="HttpRequestException.StatusCode"/> is still set. A failure with no response at all (DNS,
    /// refused connection, timeout) stays a plain <see cref="HttpRequestException"/>: the network, not the service, said no.
    /// </summary>
    public class SvirfdException(string message, HttpStatusCode status, string reason, TimeSpan? retryAfter)
        : HttpRequestException(message, null, status)
    {
        /// <summary>What the service said, when it said anything ("monthly quota reached", "no snapshot yet"); empty otherwise.</summary>
        public string Reason { get; } = reason;

        /// <summary>How long the service asked callers to wait (the Retry-After header); null when it did not say.</summary>
        public TimeSpan? RetryAfter { get; } = retryAfter;

        /// <summary>The exception for a failed response, or null when it succeeded. Reads at most the start of the body for the reason.</summary>
        internal static async Task<SvirfdException?> FromAsync(HttpResponseMessage res, string what, CancellationToken ct)
        {
            if (res.IsSuccessStatusCode)
            {
                return null;
            }

            var reason = await ReasonAsync(res, ct);
            var wait = res.Headers.RetryAfter is { } ra
                ? ra.Delta ?? (ra.Date is { } d ? d - DateTimeOffset.UtcNow : null)
                : null;
            if (wait is { } w && w < TimeSpan.Zero)
            {
                wait = TimeSpan.Zero;
            }

            var tail = reason.Length > 0 ? $": {reason}" : "";
            return res.StatusCode switch
            {
                HttpStatusCode.TooManyRequests => new SvirfdRateLimitedException($"svirfd: rate limited on {what}{tail}", reason, wait),
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    new SvirfdUnauthorizedException(res.StatusCode, $"svirfd: {what} refused the key ({(int)res.StatusCode}){tail}", reason),
                HttpStatusCode.ServiceUnavailable => new SvirfdUnavailableException($"svirfd: {what} is not ready{tail}", reason, wait),
                _ => new SvirfdException($"svirfd: {what} answered {(int)res.StatusCode} {res.ReasonPhrase}{tail}", res.StatusCode, reason, wait)
            };
        }

        private static async Task<string> ReasonAsync(HttpResponseMessage res, CancellationToken ct)
        {
            try
            {
                var text = await res.Content.ReadAsStringAsync(ct);
                if (text.Length is 0 or > 4096)
                {
                    return "";
                }

                using var doc = JsonDocument.Parse(text);
                return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("error", out var e) &&
                       e.ValueKind == JsonValueKind.String
                    ? e.GetString() ?? ""
                    : "";
            }
            catch (Exception ex) when (ex is JsonException or HttpRequestException or InvalidOperationException)
            {
                return "";
            }
        }
    }

    /// <summary>429: the open tier's one lookup a second, a quota, or the feed's limit on full snapshots. Wait <see cref="SvirfdException.RetryAfter"/>, do not retry sooner.</summary>
    public sealed class SvirfdRateLimitedException(string message, string reason, TimeSpan? retryAfter)
        : SvirfdException(message, HttpStatusCode.TooManyRequests, reason, retryAfter);

    /// <summary>401 or 403: the key is missing, wrong, or its account has no feed grant. Retrying cannot help; Auto mode answers from the service instead.</summary>
    public sealed class SvirfdUnauthorizedException(HttpStatusCode status, string message, string reason)
        : SvirfdException(message, status, reason, null);

    /// <summary>503: the service is up but not ready (its index is still loading, or the feed is off on that node). Retry after <see cref="SvirfdException.RetryAfter"/>, or soon if absent.</summary>
    public sealed class SvirfdUnavailableException(string message, string reason, TimeSpan? retryAfter)
        : SvirfdException(message, HttpStatusCode.ServiceUnavailable, reason, retryAfter);
}
