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
using System.Linq;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Jube.UploadScan;
using Jube.UploadScan.Models;
using Xunit;

namespace Jube.Test.UploadScan
{
    [Trait("Category", "Unit")]
    public sealed class UploadScanSettingsReaderTests
    {
        private static UploadScanSettings Read(params (string Key, string Value)[] settings)
        {
            return new UploadScanSettingsReader(
                    TestDynamicEnvironment.Create(settings.ToDictionary(s => s.Key, s => s.Value)))
                .Read();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("False")]
        [InlineData("1")]
        public void ScanningIsOffUnlessSwitchedOnWithTrue(string? value)
        {
            var settings = value is null ? Read() : Read(("EnableUploadScan", value));

            settings.Enabled.Should().BeFalse();
        }

        [Fact]
        public void TheDefaultsApplyWhereOnlyTheHostIsGiven()
        {
            var settings = Read(("EnableUploadScan", "True"), ("UploadScanHost", "scanner"));

            settings.InvalidReason.Should().BeNull();
            settings.Provider.Should().Be(UploadScanProvider.ClamAv);
            settings.Port.Should().Be(3310);
            settings.Timeout.Should().Be(TimeSpan.FromSeconds(60));
            settings.ConnectTimeout.Should().Be(TimeSpan.FromSeconds(3));
            settings.MaxBytes.Should().Be(26_214_400);
            settings.MaxConcurrent.Should().Be(4);
            settings.Tls.Should().BeFalse();
            settings.IcapService.Should().Be("avscan");
            settings.IcapMethod.Should().Be("RESPMOD");
        }

        [Fact]
        public void TheIcapProviderHasItsOwnPort()
        {
            Read(("EnableUploadScan", "True"), ("UploadScanHost", "gateway"), ("UploadScanProvider", "icap")).Port
                .Should().Be(1344);
        }

        [Theory]
        [InlineData("UploadScanHost", "")]
        [InlineData("UploadScanProvider", "Other")]
        [InlineData("UploadScanProvider", "2")]
        [InlineData("UploadScanPort", "99999")]
        [InlineData("UploadScanIcapMethod", "OPTIONS")]
        [InlineData("UploadScanIcapService", "av scan")]
        [InlineData("UploadScanIcapHeaderName", "X-Api-Key")]
        [InlineData("UploadScanIcapHeaderValue", "[@NoSuchSecret@]")]
        public void ASettingThatCannotBeUsedLeavesScanningOnAndInvalid(string key, string value)
        {
            var values = new Dictionary<string, string>
            {
                ["EnableUploadScan"] = "True", ["UploadScanHost"] = "scanner", ["UploadScanProvider"] = "Icap"
            };

            values[key] = value;

            if (key == "UploadScanIcapHeaderValue")
            {
                values["UploadScanIcapHeaderName"] = "X-Api-Key";
            }

            var settings = new UploadScanSettingsReader(TestDynamicEnvironment.Create(values)).Read();

            settings.Enabled.Should().BeTrue();

            if (key == "UploadScanHost")
            {
                settings.Host.Should().BeEmpty();
            }

            settings.InvalidReason.Should().NotBeNull();
        }

        [Theory]
        [InlineData("UploadScanTlsCaFile")]
        [InlineData("UploadScanTlsClientCertificateFile")]
        public void AMissingCertificateFileIsInvalid(string key)
        {
            Read(("EnableUploadScan", "True"), ("UploadScanHost", "scanner"), ("UploadScanTls", "True"),
                (key, "/no/such/file")).InvalidReason.Should().Contain(key);
        }
    }
}
