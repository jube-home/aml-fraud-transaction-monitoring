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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Test.Audit.Workers.Support
{
    internal sealed class WorkersRecordingHttpHandler(HttpStatusCode status, Exception? failure = null)
        : HttpMessageHandler
    {
        private readonly ConcurrentQueue<HttpRequestMessage> requests = new();

        public IReadOnlyList<HttpRequestMessage> Requests => [.. requests];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            requests.Enqueue(request);

            return failure != null
                ? throw failure
                // codeql[cs/local-not-disposed]
                : Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent("ok") });
        }
    }
}