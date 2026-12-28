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
using System.IO;
using System.Net;
using System.Threading.Tasks;
using Jube.Test.Infrastructure.Transient;

namespace Jube.Test.Engine.Outage
{
    public sealed class WebhookRecordingEndpoint : IDisposable
    {
        private readonly HttpListener listener;

        public WebhookRecordingEndpoint()
        {
            listener = LoopbackHttpListener.Start(out var port);

            Url = $"http://127.0.0.1:{port}/hook";
            _ = ServeAsync();
        }

        public string Url { get; }

        public ConcurrentQueue<string> Bodies { get; } = new();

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

                    using (var reader = new StreamReader(context.Request.InputStream))
                    {
                        Bodies.Enqueue(await reader.ReadToEndAsync());
                    }

                    context.Response.StatusCode = 200;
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