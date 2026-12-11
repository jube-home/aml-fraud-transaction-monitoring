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

using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using Jube.UploadScan.Models;

namespace Jube.UploadScan
{
    public static class UploadScanTransport
    {
        public static async Task<Stream> OpenAsync(UploadScanSettings settings, CancellationToken token)
        {
            using var connect = CancellationTokenSource.CreateLinkedTokenSource(token);
            connect.CancelAfter(settings.ConnectTimeout);

            var client = new TcpClient();
            Stream? stream = null;

            try
            {
                await client.ConnectAsync(settings.Host, settings.Port, connect.Token).ConfigureAwait(false);
                stream = client.GetStream();

                if (!settings.Tls)
                {
                    return stream;
                }

                var secured = new SslStream(stream, false);
                stream = secured;

                await secured.AuthenticateAsClientAsync(Options(settings), connect.Token).ConfigureAwait(false);

                return secured;
            }
            catch (OperationCanceledException ex) when (!token.IsCancellationRequested)
            {
                await DisposeAsync(client, stream).ConfigureAwait(false);

                throw new IOException("The connection to the upload scanner was not established in time.", ex);
            }
            catch
            {
                await DisposeAsync(client, stream).ConfigureAwait(false);

                throw;
            }
        }

        private static async Task DisposeAsync(TcpClient client, Stream? stream)
        {
            if (stream is not null)
            {
                await stream.DisposeAsync().ConfigureAwait(false);
            }

            client.Dispose();
        }

        private static SslClientAuthenticationOptions Options(UploadScanSettings settings)
        {
            var options = new SslClientAuthenticationOptions
            {
                TargetHost = settings.TlsServerName ?? settings.Host
            };

            if (settings.TlsCaFile is not null)
            {
                var policy = new X509ChainPolicy
                {
                    TrustMode = X509ChainTrustMode.CustomRootTrust,
                    RevocationMode = X509RevocationMode.NoCheck
                };

                policy.CustomTrustStore.ImportFromPemFile(settings.TlsCaFile);
                options.CertificateChainPolicy = policy;
            }

            if (settings.TlsClientCertificateFile is null)
            {
                return options;
            }

            var certificate = X509CertificateLoader.LoadPkcs12FromFile(settings.TlsClientCertificateFile,
                settings.TlsClientCertificatePassword);

            options.ClientCertificateContext = SslStreamCertificateContext.Create(certificate, null, true);

            return options;
        }
    }
}
