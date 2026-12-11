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

using System.IO;
using Microsoft.AspNetCore.Http;

namespace Jube.Test.Audit.Platform.Support
{
    public sealed class MiddlewareProbe
    {
        public bool NextCalled { get; private set; }

        public byte[] BodySeenByNext { get; private set; } = [];

        public RequestDelegate Next => async context =>
        {
            NextCalled = true;

            using var memory = new MemoryStream();
            await context.Request.Body.CopyToAsync(memory);
            BodySeenByNext = memory.ToArray();
        };

        public static DefaultHttpContext Request(string method, string path, string? query = null,
            byte[]? body = null, string? contentType = null, bool setContentLength = true)
        {
            var context = new DefaultHttpContext
            {
                Request =
                {
                    Method = method,
                    Path = path,
                    Host = new HostString("app.test"),
                    Scheme = "https"
                }
            };

            if (query != null)
            {
                context.Request.QueryString = new QueryString(query);
            }

            if (contentType != null)
            {
                context.Request.ContentType = contentType;
            }

            if (body == null)
            {
                return context;
            }

            context.Request.Body = new MemoryStream(body);

            if (setContentLength)
            {
                context.Request.ContentLength = body.Length;
            }

            return context;
        }
    }
}
