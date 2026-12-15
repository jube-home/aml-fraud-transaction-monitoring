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
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Test.Cache.Orchestrator.Models;
using Newtonsoft.Json.Linq;

namespace Jube.Test.Cache.Orchestrator.Fakes
{
    public sealed class FakeEtcdHttpHandler(
        Func<FakeEtcdHttpRequest, CancellationToken, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        public List<FakeEtcdHttpRequest> Requests { get; } = [];

        public static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK)
        {
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var text = request.Content == null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            var recorded = new FakeEtcdHttpRequest(
                request.RequestUri!.Authority,
                request.RequestUri.AbsolutePath,
                text == null ? null : JObject.Parse(text),
                request.Headers.TryGetValues("Authorization", out var values) ? string.Join(",", values) : null,
                request.RequestUri.Scheme);

            lock (Requests)
            {
                Requests.Add(recorded);
            }

            return await respond(recorded, cancellationToken);
        }
    }
}