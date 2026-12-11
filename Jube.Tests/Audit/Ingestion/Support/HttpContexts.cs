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
using Microsoft.AspNetCore.Http.Features;

namespace Jube.Test.Audit.Ingestion.Support
{
    public static class HttpContexts
    {
        public static (DefaultHttpContext Context, FiringResponseFeature Response) Create(string method, string path,
            string query = "", string? contentType = null, byte[]? body = null, long? contentLength = -1)
        {
            var context = new DefaultHttpContext();
            var response = new FiringResponseFeature();
            context.Features.Set<IHttpResponseFeature>(response);
            context.Request.Method = method;
            context.Request.Scheme = "https";
            context.Request.Host = new HostString("app.example.com");
            context.Request.Path = path;
            context.Request.QueryString = new QueryString(query);
            context.Response.Body = new MemoryStream();

            if (contentType != null)
            {
                context.Request.ContentType = contentType;
            }

            context.Request.Body = new MemoryStream(body ?? []);
            context.Request.ContentLength = contentLength == -1 ? body?.Length : contentLength;

            return (context, response);
        }
    }
}
