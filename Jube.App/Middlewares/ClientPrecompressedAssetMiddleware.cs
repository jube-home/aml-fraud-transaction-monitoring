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
using System.Linq;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.App.Code.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Headers;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Net.Http.Headers;

namespace Jube.App.Middlewares
{
    public class ClientPrecompressedAssetMiddleware(RequestDelegate next, ClientAssetCompressor compressor)
    {
        private static readonly FileExtensionContentTypeProvider contentTypes = new();

        public async Task InvokeAsync(HttpContext context)
        {
            var request = context.Request;

            if (!compressor.Enabled
                || !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method)
                || request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
                || request.Headers.ContainsKey(HeaderNames.Range)
                || request.Headers.ContainsKey(HeaderNames.IfRange))
            {
                await next(context);

                return;
            }

            var path = request.Path.Value?.TrimStart('/') ?? string.Empty;

            var encoding = Negotiate(request.Headers.AcceptEncoding.ToString());

            if (encoding == null
                || !contentTypes.TryGetContentType(path, out var contentType)
                || !compressor.TryGet(path, encoding, out var variant))
            {
                await next(context);

                return;
            }

            var response = context.Response;
            var typed = new ResponseHeaders(response.Headers);

            response.Headers.Vary = AppendVary(response.Headers.Vary.ToString());
            response.Headers.ContentEncoding = encoding;
            response.Headers.ETag = variant.ETag;
            typed.LastModified = variant.LastModified;
            response.Headers.CacheControl =
                request.Path.StartsWithSegments("/assets", StringComparison.OrdinalIgnoreCase)
                    ? "public, max-age=31536000, immutable"
                    : "no-cache";

            if (NotModified(request, variant))
            {
                response.StatusCode = StatusCodes.Status304NotModified;
                response.Headers.Remove(HeaderNames.ContentEncoding);

                return;
            }

            response.ContentType = contentType;
            response.ContentLength = variant.Bytes.Length;

            if (HttpMethods.IsHead(request.Method))
            {
                return;
            }

            await response.Body.WriteAsync(variant.Bytes, context.RequestAborted);
        }

        public static string Negotiate(string acceptEncoding)
        {
            if (string.IsNullOrWhiteSpace(acceptEncoding))
            {
                return null;
            }

            var best = (Encoding: (string)null, Quality: 0d, Rank: 0);

            foreach (var token in acceptEncoding.Split(','))
            {
                var parts = token.Split(';', 2, StringSplitOptions.TrimEntries);
                var name = parts[0].ToLowerInvariant();
                var quality = 1d;

                if (parts.Length == 2 && parts[1].StartsWith("q=", StringComparison.OrdinalIgnoreCase)
                                      && !double.TryParse(parts[1][2..], System.Globalization.NumberStyles.Float,
                                          System.Globalization.CultureInfo.InvariantCulture, out quality))
                {
                    continue;
                }

                var rank = name switch
                {
                    ClientAssetCompressor.Brotli => 2,
                    ClientAssetCompressor.Gzip or "x-gzip" => 1,
                    _ => 0
                };

                if (rank == 0 || quality <= 0)
                {
                    continue;
                }

                // ReSharper disable once CompareOfFloatsByEqualityOperator
                if (quality > best.Quality || quality == best.Quality && rank > best.Rank)
                {
                    best = (rank == 2 ? ClientAssetCompressor.Brotli : ClientAssetCompressor.Gzip, quality, rank);
                }
            }

            return best.Encoding;
        }

        private static string AppendVary(string existing)
        {
            if (string.IsNullOrEmpty(existing))
            {
                return HeaderNames.AcceptEncoding;
            }

            return existing.Split(',', StringSplitOptions.TrimEntries)
                .Any(v => v == "*" || v.Equals(HeaderNames.AcceptEncoding, StringComparison.OrdinalIgnoreCase))
                ? existing
                : existing + ", " + HeaderNames.AcceptEncoding;
        }

        private static bool NotModified(HttpRequest request, ClientAssetVariant variant)
        {
            var headers = new RequestHeaders(request.Headers);

            if (headers.IfNoneMatch is { Count: > 0 } noneMatch)
            {
                return noneMatch.Any(tag => tag.Equals(EntityTagHeaderValue.Any)
                                            || tag.Tag.Value == variant.ETag);
            }

            return headers.IfModifiedSince is { } since &&
                   variant.LastModified.AddTicks(-(variant.LastModified.Ticks % TimeSpan.TicksPerSecond)) <= since;
        }
    }
}