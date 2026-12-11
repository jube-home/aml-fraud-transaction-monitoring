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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.UploadScan.Models;
using Jube.UploadScan;
using Jube.UploadScan.Models;
using LinqToDB;
using Xunit;

namespace Jube.Test.UploadScan
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class UploadScanEventStoreTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly string user = $"{DatabaseFixture.Prefix}Scan{Guid.NewGuid():N}";

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.UploadScanEvent.Where(w => w.CreatedUser == user).DeleteAsync();
        }

        [Fact]
        public async Task ARefusalIsStoredThroughTheWriterOnAConnectionOfItsOwnAsync()
        {
            var settings = UploadScanTestSettings.For(1);
            var scanner = new StubUploadScanner(_ =>
                Task.FromResult(new UploadScanVerdict(UploadScanOutcome.Infected, "A.Threat")));
            var gate = new UploadScanGate(() => settings, _ => scanner,
                new UploadScanEventWriter(() => fx.ConnectionString, TestLog.NoOp), TestLog.NoOp, TestLog.NoOp);

            await using var dbContext = fx.GetDbContext();
            await using var transaction = await dbContext.BeginTransactionAsync();

            await FluentActions.Awaiting(() => gate.EnsureCleanAsync(
                    new UploadScanSubject(UploadScanSource.ListCsv, 3, user, "values.csv"), new byte[] { 1, 2 },
                    CancellationToken.None))
                .Should().ThrowAsync<Jube.UploadScan.Exceptions.UploadScanRefusedException>();

            await transaction.RollbackAsync();

            var stored = (await new UploadScanEventRepository(dbContext).GetAfterIdOrderByIdAsync(0))
                .Single(w => w.CreatedUser == user);

            stored.Should().BeEquivalentTo(new
            {
                TenantRegistryId = (int?)3, SourceId = (short)8, OutcomeId = (short)2, ProviderId = (short)1,
                SignatureName = "A.Threat", SizeBytes = (long?)2, Extension = ".csv"
            });
            stored.ContentSha256.Should().HaveLength(64);
            stored.Instance.Should().NotBeNullOrEmpty();
            stored.CreatedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(5));
        }
    }
}
