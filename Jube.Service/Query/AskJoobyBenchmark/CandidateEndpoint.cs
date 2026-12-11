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
using System.Net.Http;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public static class CandidateEndpoint
    {
        public static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(15);

        public static EndpointRefusal Check(string? endpoint)
        {
            if (string.IsNullOrWhiteSpace(endpoint) || !Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out var uri))
            {
                return EndpointRefusal.NotAbsolute;
            }

            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            {
                return EndpointRefusal.Scheme;
            }

            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                return EndpointRefusal.UserInfo;
            }

            if (!string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                return EndpointRefusal.Query;
            }

            var path = uri.AbsolutePath.TrimEnd('/');

            return path.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
                   || path.EndsWith("/embeddings", StringComparison.OrdinalIgnoreCase)
                ? EndpointRefusal.Route
                : EndpointRefusal.None;
        }

        public static string Host(string endpoint)
        {
            return Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
                ? uri.IsDefaultPort ? uri.Host : $"{uri.Host}:{uri.Port}"
                : string.Empty;
        }

        public static HttpClient CreateClient()
        {
            return new HttpClient(new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false,
                UseCookies = false,
                ConnectTimeout = ConnectTimeout,
                PooledConnectionLifetime = TimeSpan.FromMinutes(2)
            }, true);
        }
    }
}
