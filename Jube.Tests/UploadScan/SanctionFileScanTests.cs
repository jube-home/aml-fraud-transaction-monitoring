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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.Sanctions;
using Jube.Test.UploadScan.Models;
using Jube.UploadScan;
using Jube.UploadScan.Exceptions;
using Jube.UploadScan.Models;
using Xunit;

namespace Jube.Test.UploadScan
{
    [Trait("Category", "Unit")]
    public sealed class SanctionFileScanTests : IDisposable
    {
        private readonly string path = Path.Combine(Path.GetTempPath(), $"sanction-scan-{Guid.NewGuid():N}.csv");

        public void Dispose()
        {
            File.Delete(path);
        }

        [Fact]
        public async Task AClearedFileIsHandedBackAtItsStartAndARefusedOneIsLeftInPlaceAsync()
        {
            await File.WriteAllTextAsync(path, "name,reference");

            await using (var cleared = await SanctionFileScan.OpenCleanAsync(new DelegateUploadScanGate(), path,
                             CancellationToken.None))
            {
                cleared.Position.Should().Be(0);
            }

            var refusing = new DelegateUploadScanGate((_, _) => UploadScanOutcome.Infected);

            await FluentActions.Awaiting(() =>
                    SanctionFileScan.OpenCleanAsync(refusing, path, CancellationToken.None))
                .Should().ThrowAsync<UploadScanRefusedException>();

            File.Exists(path).Should().BeTrue();
            var subject = refusing.Requests.Single().Subject;
            subject.Source.Should().Be(UploadScanSource.SanctionDirectory);
            subject.Extension.Should().Be(".csv");
            subject.UserName.Should().BeNull();
        }

        [Fact]
        public async Task ADownloadIsRefusedBeforeItCanBeReadAsync()
        {
            using var content = new MemoryStream([1, 2, 3]);

            await FluentActions.Awaiting(() => SanctionFileScan.EnsureDownloadCleanAsync(
                    // ReSharper disable once AccessToDisposedClosure
                    new DelegateUploadScanGate((_, _) => UploadScanOutcome.Unavailable), content,
                    CancellationToken.None))
                .Should().ThrowAsync<UploadScanRefusedException>();

            await SanctionFileScan.EnsureDownloadCleanAsync(DisabledUploadScanGate.Instance, content,
                CancellationToken.None);

            content.Position.Should().Be(0);
        }
    }
}
