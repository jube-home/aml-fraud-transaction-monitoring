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
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Jube.Test.Infrastructure.Transient;
using Jube.Test.Service.Query.EntityAnalysisModelInvokeExample.Support;

namespace Jube.Test.Security.Model;

public sealed class RelayUpstream : IDisposable
{
    private readonly HttpListener listener;

    public RelayUpstream()
    {
        listener = LoopbackHttpListener.Start(out var port);
        Url = $"http://127.0.0.1:{port}";
        _ = ServeAsync();
    }

    public string Url { get; }

    public ConcurrentQueue<SentRequest> Received { get; } = new();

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
                string body;

                using (var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                {
                    body = await reader.ReadToEndAsync();
                }

                var headers = context.Request.Headers.AllKeys.OfType<string>().ToDictionary(key => key,
                    key => context.Request.Headers[key] ?? string.Empty, StringComparer.OrdinalIgnoreCase);

                Received.Enqueue(new SentRequest(context.Request.HttpMethod, context.Request.Url?.AbsoluteUri ?? "",
                    new Dictionary<string, string>(headers, StringComparer.OrdinalIgnoreCase), body));

                context.Response.StatusCode = 200;
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync("{}"u8.ToArray());
                context.Response.Close();
            }
        }
        // codeql[cs/empty-catch-block]
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
        {
        }
    }
}