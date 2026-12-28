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
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Test.UploadScan.Models
{
    public sealed class FakeScannerListener : IAsyncDisposable
    {
        private readonly X509Certificate2? certificate;
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private readonly Task loop;
        private readonly bool requireClientCertificate;
        private readonly Func<Stream, CancellationToken, Task> serve;
        private readonly CancellationTokenSource stop = new();

        public FakeScannerListener(Func<Stream, CancellationToken, Task> serve, X509Certificate2? certificate = null,
            bool requireClientCertificate = false)
        {
            this.serve = serve;
            this.certificate = certificate;
            this.requireClientCertificate = requireClientCertificate;

            listener.Start();
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            loop = Task.Run(RunAsync);
        }

        public int Port { get; }

        public ConcurrentQueue<string> ClientCertificates { get; } = new();

        public async ValueTask DisposeAsync()
        {
            await stop.CancelAsync();
            listener.Stop();
#pragma warning disable VSTHRD003
            await loop;
#pragma warning restore VSTHRD003
            stop.Dispose();
        }

        private async Task RunAsync()
        {
            while (!stop.IsCancellationRequested)
            {
                TcpClient client;

                try
                {
                    client = await listener.AcceptTcpClientAsync(stop.Token);
                }
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                    return;
                }

                _ = Task.Run(() => ServeAsync(client));
            }
        }

        private async Task ServeAsync(TcpClient client)
        {
            using (client)
            {
                try
                {
                    Stream stream = client.GetStream();

                    if (certificate is not null)
                    {
                        // codeql[cs/local-not-disposed]
                        var secured = new SslStream(stream, false);

                        await secured.AuthenticateAsServerAsync(new SslServerAuthenticationOptions
                        {
                            ServerCertificate = certificate,
                            ClientCertificateRequired = requireClientCertificate,
                            RemoteCertificateValidationCallback = (_, presented, _, _) =>
                            {
                                if (presented is not null)
                                {
                                    ClientCertificates.Enqueue(presented.Subject);
                                }

                                return !requireClientCertificate || presented is not null;
                            }
                        }, stop.Token);

                        stream = secured;
                    }

                    await serve(stream, stop.Token);
                    await stream.FlushAsync(stop.Token);
                    client.Client.Shutdown(SocketShutdown.Send);

                    var sink = new byte[4096];

                    while (await stream.ReadAsync(sink, stop.Token) > 0)
                    // codeql[cs/empty-block]
                    {
                    }
                }
                // codeql[cs/empty-catch-block]
                catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException
                                               or System.Security.Authentication.AuthenticationException
                                               or ObjectDisposedException)
                {
                }
            }
        }
    }
}