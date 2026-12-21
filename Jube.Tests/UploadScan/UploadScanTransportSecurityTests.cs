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
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Jube.Test.UploadScan.Models;
using Jube.UploadScan;
using Jube.UploadScan.Models;
using Xunit;

namespace Jube.Test.UploadScan
{
    [Trait("Category", "Unit")]
    [Collection("WallClock")]
    public sealed class UploadScanTransportSecurityTests : IDisposable
    {
        private const string PfxPassword = "pfx-password";

        private readonly string directory = Directory.CreateTempSubdirectory("upload-scan-tls").FullName;

        public void Dispose()
        {
            Directory.Delete(directory, true);
        }

        private static X509Certificate2 SelfSigned(string name, string usage)
        {
            using var key = RSA.Create(2048);
            var request = new CertificateRequest($"CN={name}", key, HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);
            var names = new SubjectAlternativeNameBuilder();
            names.AddDnsName(name);
            request.CertificateExtensions.Add(names.Build());
            request.CertificateExtensions.Add(
                new X509EnhancedKeyUsageExtension([new Oid(usage)], false));

            return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        }

        private string Pem(X509Certificate2 certificate)
        {
            var path = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".pem");
            File.WriteAllText(path, certificate.ExportCertificatePem());

            return path;
        }

        private static Task<UploadScanOutcome> ScanAsync(UploadScanSettings settings)
        {
            var gate = new UploadScanGate(() => settings, UploadScanners.For, new RecordingUploadScanEventWriter(),
                TestLog.NoOp, TestLog.NoOp);

            return gate.RefusalAsync([1, 2, 3]).WaitAsync(TimeSpan.FromMinutes(3));
        }

        private static UploadScanSettings Secured(int port, string? caFile, string serverName,
            string? clientFile = null)
        {
            return new UploadScanSettings
            {
                Enabled = true, Host = "127.0.0.1", Port = port, Timeout = TimeSpan.FromMinutes(2),
                ConnectTimeout = TimeSpan.FromMinutes(1), Tls = true, TlsCaFile = caFile,
                TlsServerName = serverName, TlsClientCertificateFile = clientFile,
                TlsClientCertificatePassword = clientFile is null ? null : PfxPassword
            };
        }

        [Fact]
        public async Task ACertificateTrustedThroughTheCertificateAuthorityFileIsAcceptedAsync()
        {
            using var certificate = SelfSigned("scanner.test", "1.3.6.1.5.5.7.3.1");
            await using var server = new FakeClamdServer(certificate);

            (await ScanAsync(Secured(server.Port, Pem(certificate), "scanner.test"))).Should()
                .Be(UploadScanOutcome.Clean);
        }

        [Fact]
        public async Task AnUntrustedCertificateOrAWrongNameFailsClosedAsync()
        {
            using var certificate = SelfSigned("scanner.test", "1.3.6.1.5.5.7.3.1");
            await using var server = new FakeClamdServer(certificate);

            (await ScanAsync(Secured(server.Port, null, "scanner.test"))).Should()
                .Be(UploadScanOutcome.Unavailable);
            (await ScanAsync(Secured(server.Port, Pem(certificate), "other.test"))).Should()
                .Be(UploadScanOutcome.Unavailable);
            server.Content.Should().BeEmpty("nothing is sent over a connection that was not trusted");
        }

        [Fact]
        public async Task AServerThatSpeaksPlainTextFailsClosedAsync()
        {
            using var certificate = SelfSigned("scanner.test", "1.3.6.1.5.5.7.3.1");
            await using var server = new FakeClamdServer { Reply = "stream: OK" };

            (await ScanAsync(Secured(server.Port, Pem(certificate), "scanner.test"))).Should()
                .NotBe(UploadScanOutcome.Clean);
        }

        [Fact]
        public async Task TheClientCertificateIsPresentedForMutualAuthenticationAsync()
        {
            using var serverCertificate = SelfSigned("scanner.test", "1.3.6.1.5.5.7.3.1");
            using var clientCertificate = SelfSigned("jube.test", "1.3.6.1.5.5.7.3.2");
            var clientFile = Path.Combine(directory, "client.pfx");
            await File.WriteAllBytesAsync(clientFile,
                clientCertificate.Export(X509ContentType.Pkcs12, PfxPassword));
            await using var server = new FakeClamdServer(serverCertificate, true);

            (await ScanAsync(Secured(server.Port, Pem(serverCertificate), "scanner.test", clientFile))).Should()
                .Be(UploadScanOutcome.Clean);
            server.ClientCertificates.Distinct().Should().Equal("CN=jube.test");
        }
    }
}