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
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Test.Infrastructure
{
    public sealed class TcpOutageProxy : IDisposable
    {
        private readonly CancellationTokenSource stopping = new();
        private readonly ConcurrentDictionary<TcpClient, byte> clients = new();
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private readonly string host;
        private readonly int port;
        private volatile bool down;

        public TcpOutageProxy(string host, int port)
        {
            this.host = host;
            this.port = port;
            listener.Start();
            _ = AcceptAsync();
        }

        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

        public void Cut()
        {
            down = true;

            foreach (var client in clients.Keys)
            {
                client.Dispose();
            }

            clients.Clear();
        }

        public void Restore()
        {
            down = false;
        }

        public void Dispose()
        {
            stopping.Cancel();
            Cut();
            listener.Stop();
            stopping.Dispose();
        }

        private async Task AcceptAsync()
        {
            var token = stopping.Token;

            while (!token.IsCancellationRequested)
            {
                try
                {
                    var client = await listener.AcceptTcpClientAsync(token).ConfigureAwait(false);

                    if (down)
                    {
                        client.Dispose();

                        continue;
                    }

                    _ = RelayAsync(client, token);
                }
                catch (Exception ex) when (ex is OperationCanceledException or SocketException
                                               or ObjectDisposedException)
                {
                    return;
                }
            }
        }

        private async Task RelayAsync(TcpClient client, CancellationToken token)
        {
            using var ownedClient = client;
            using var server = new TcpClient();
            clients.TryAdd(client, 0);
            clients.TryAdd(server, 0);

            try
            {
                await server.ConnectAsync(host, port, token).ConfigureAwait(false);

                await Task.WhenAny(client.GetStream().CopyToAsync(server.GetStream(), token),
                    server.GetStream().CopyToAsync(client.GetStream(), token)).ConfigureAwait(false);
            }
            // ReSharper disable once EmptyGeneralCatchClause
            // codeql[cs/empty-catch-block]
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
            }
        }
    }
}