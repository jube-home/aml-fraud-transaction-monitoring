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

using System.Globalization;
using Jube.UploadScan.Models;

namespace Jube.UploadScan
{
    public sealed class UploadScanSettingsReader(DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
    {
        private const int ClamAvPort = 3310;
        private const int IcapPort = 1344;

        public UploadScanSettings Read()
        {
            if (!Flag("EnableUploadScan"))
            {
                return UploadScanSettings.Off;
            }

            var providerKnown = TryProvider(Text("UploadScanProvider"), out var provider);
            var host = Text("UploadScanHost") ?? string.Empty;
            var portText = Text("UploadScanPort");
            var port = provider == UploadScanProvider.Icap ? IcapPort : ClamAvPort;
            var portKnown = portText is null
                            || (int.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out port)
                                && port is > 0 and <= 65535);
            var tls = Flag("UploadScanTls");
            var caFile = Text("UploadScanTlsCaFile");
            var serverName = Text("UploadScanTlsServerName");
            var certificateFile = Text("UploadScanTlsClientCertificateFile");
            var certificatePassword = Text("UploadScanTlsClientCertificatePassword");
            var service = (Text("UploadScanIcapService") ?? "avscan").TrimStart('/');
            var method = (Text("UploadScanIcapMethod") ?? "RESPMOD").ToUpperInvariant();
            var headerName = Text("UploadScanIcapHeaderName");
            var headerValue = Text("UploadScanIcapHeaderValue");

            string? invalid = null;

            if (!providerKnown)
            {
                invalid = "UploadScanProvider is not ClamAv or Icap";
            }
            else if (host.Length == 0 || !IsPlain(host) || host.Contains('/'))
            {
                invalid = "UploadScanHost is empty or is not a host name or address";
            }
            else if (!portKnown)
            {
                invalid = "UploadScanPort is not a port number";
            }
            // ReSharper disable once ConvertIfStatementToSwitchStatement
            else if (tls && caFile is not null && !File.Exists(caFile))
            {
                invalid = "UploadScanTlsCaFile does not name a file";
            }
            else if (tls && certificateFile is not null && !File.Exists(certificateFile))
            {
                invalid = "UploadScanTlsClientCertificateFile does not name a file";
            }
            else if (tls && IsUnresolved(certificatePassword))
            {
                invalid = "UploadScanTlsClientCertificatePassword refers to a secret that was not found";
            }
            else if (provider == UploadScanProvider.Icap)
            {
                invalid = IcapProblem(service, method, headerName, headerValue);
            }

            return new UploadScanSettings
            {
                Enabled = true,
                InvalidReason = invalid,
                Provider = provider,
                Host = host,
                Port = port,
                Timeout = TimeSpan.FromMilliseconds(Number("UploadScanTimeoutMilliseconds", 60000, int.MaxValue)),
                ConnectTimeout = TimeSpan.FromMilliseconds(Number("UploadScanConnectTimeoutMilliseconds", 3000,
                    int.MaxValue)),
                MaxBytes = Number("UploadScanMaxBytes", 26_214_400, long.MaxValue),
                MaxConcurrent = (int)Number("UploadScanMaxConcurrent", 4, 1024),
                Tls = tls,
                TlsCaFile = caFile,
                TlsServerName = serverName,
                TlsClientCertificateFile = certificateFile,
                TlsClientCertificatePassword = certificatePassword,
                IcapService = service,
                IcapMethod = method,
                IcapHeaderName = headerName,
                IcapHeaderValue = headerValue
            };
        }

        private static string? IcapProblem(string service, string method, string? headerName, string? headerValue)
        {
            if (!IsPlain(service))
            {
                return "UploadScanIcapService holds a space or a control character";
            }

            if (method is not ("RESPMOD" or "REQMOD"))
            {
                return "UploadScanIcapMethod is not RESPMOD or REQMOD";
            }

            if (headerName is null != headerValue is null)
            {
                return "UploadScanIcapHeaderName and UploadScanIcapHeaderValue must be set together";
            }

            if (headerName is not null && !headerName.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
            {
                return "UploadScanIcapHeaderName is not a header name";
            }

            if (headerValue is not null && headerValue.Any(char.IsControl))
            {
                return "UploadScanIcapHeaderValue holds a control character";
            }

            return IsUnresolved(headerValue)
                ? "UploadScanIcapHeaderValue refers to a secret that was not found"
                : null;
        }

        private static bool IsPlain(string value)
        {
            return !value.Any(c => char.IsControl(c) || char.IsWhiteSpace(c));
        }

        private static bool IsUnresolved(string? value)
        {
            return value is not null && value.Contains("[@", StringComparison.Ordinal);
        }

        private static bool TryProvider(string? value, out UploadScanProvider provider)
        {
            provider = UploadScanProvider.ClamAv;

            if (value is null || value.Equals(nameof(UploadScanProvider.ClamAv), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!value.Equals(nameof(UploadScanProvider.Icap), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            provider = UploadScanProvider.Icap;

            return true;
        }

        private bool Flag(string key)
        {
            return string.Equals(dynamicEnvironment.AppSettings(key), "True", StringComparison.OrdinalIgnoreCase);
        }

        private string? Text(string key)
        {
            var value = dynamicEnvironment.AppSettings(key);

            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private long Number(string key, long fallback, long maximum)
        {
            return long.TryParse(Text(key), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
                   && value > 0 && value <= maximum
                ? value
                : fallback;
        }
    }
}
