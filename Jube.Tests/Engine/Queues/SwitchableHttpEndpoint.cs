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
using System.Net;
using System.Threading.Tasks;
using Jube.Test.Infrastructure.Transient;

namespace Jube.Test.Engine.Queues
{
    public sealed class SwitchableHttpEndpoint : IDisposable
    {
        private readonly HttpListener listener;
        private volatile int status = 503;

        public SwitchableHttpEndpoint()
        {
            listener = LoopbackHttpListener.Start(out var port);

            Url = $"http://127.0.0.1:{port}/hook";
            _ = ServeAsync();
        }

        public string Url { get; }

        public ConcurrentQueue<(int Status, string? IdempotencyKey)> Requests { get; } = new();

        public void Recover()
        {
            status = 200;
        }

        public void Answer(int answer)
        {
            status = answer;
        }

        public void Dispose()
        {
            listener.Close();
        }

        private async Task ServeAsync()
        {
            try
            {
                while (listener.IsListening)
                {
                    var context = await listener.GetContextAsync();
                    var answer = status;
                    Requests.Enqueue((answer, context.Request.Headers["Idempotency-Key"]));
                    context.Response.StatusCode = answer;
                    context.Response.Close();
                }
            }
            // codeql[cs/empty-catch-block]
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
            {
            }
        }
    }
}