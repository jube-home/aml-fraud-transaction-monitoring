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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Service.Query.ArchiveKeyReindex;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Service.Query.ArchiveKeyReindex
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyReindexReconcilerTests(DatabaseFixture fx)
    {
        private const int Settle = 600;

        [Fact]
        public async Task AFieldEveryLiveNodeDeclaresIsQueuedPendingAfterTheSettlePeriodAsync()
        {
            await using var scenario = await ArchiveKeyReindexScenario.CreateAsync(fx);

            var source = Guid.NewGuid();
            var instance = scenario.Instance("A");

            await scenario.NodeAsync(instance);
            await scenario.SnapshotAsync(instance, ArchiveKeyReindexScenario.Declare("AccountId", 1, source));

            var now = DateTime.UtcNow;
            var summary = await scenario.Reconciler().ReconcileAsync(now, Settle);
            var row = await scenario.RowAsync(source);

            summary.Inserted.Should().BeGreaterThanOrEqualTo(1);
            row.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Pending);
            row.RequestKindId.Should().Be((short)ArchiveKeyReindexRequestKind.FlagApproved);
            row.EligibleDate.Should().BeCloseTo(now.AddSeconds(Settle), TimeSpan.FromSeconds(2));
            row.Key.Should().Be("AccountId");
            row.ProcessingTypeId.Should().Be(1);
            row.JsonPath.Should().Equal("payload", "AccountId");
            row.RequestedUser.Should().Be(ArchiveKeyReindexReconciler.RequestedUser);
        }

        [Fact]
        public async Task AFieldOnlyOneOfTwoLiveNodesDeclaresStaysAwaitingSynchronisationUntilTheOtherDoesAsync()
        {
            await using var scenario = await ArchiveKeyReindexScenario.CreateAsync(fx);

            var source = Guid.NewGuid();
            var first = scenario.Instance("A");
            var second = scenario.Instance("B");
            var declared = ArchiveKeyReindexScenario.Declare("AccountId", 1, source);

            await scenario.NodeAsync(first);
            await scenario.NodeAsync(second);
            await scenario.SnapshotAsync(first, declared);
            await scenario.SnapshotAsync(second);

            var reconciler = scenario.Reconciler();

            await reconciler.ReconcileAsync(DateTime.UtcNow, Settle);

            var waiting = await scenario.RowAsync(source);

            await scenario.SnapshotAsync(second, declared);

            var summary = await reconciler.ReconcileAsync(DateTime.UtcNow, Settle);
            var promoted = await scenario.RowAsync(source);

            waiting.StatusId.Should().Be((short)ArchiveKeyReindexStatus.AwaitingSynchronisation);
            waiting.EligibleDate.Should().BeNull();
            summary.Promoted.Should().BeGreaterThanOrEqualTo(1);
            promoted.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Pending);
            promoted.EligibleDate.Should().NotBeNull();
        }

        [Fact]
        public async Task ANodeWithAStaleHeartbeatIsIgnoredWhenDecidingWhetherEveryNodeDeclaresAFieldAsync()
        {
            await using var scenario = await ArchiveKeyReindexScenario.CreateAsync(fx);

            var source = Guid.NewGuid();
            var live = scenario.Instance("A");
            var stale = scenario.Instance("B");

            await scenario.NodeAsync(live);
            await scenario.NodeAsync(stale, false);
            await scenario.SnapshotAsync(live, ArchiveKeyReindexScenario.Declare("AccountId", 1, source));
            await scenario.SnapshotAsync(stale);

            await scenario.Reconciler().ReconcileAsync(DateTime.UtcNow, Settle);

            (await scenario.RowAsync(source)).StatusId.Should().Be((short)ArchiveKeyReindexStatus.Pending);
        }

        [Fact]
        public async Task ARenamedFieldIsQueuedAgainAsDefinitionChangedWhileAnUnchangedIndexedFieldIsLeftAloneAsync()
        {
            await using var scenario = await ArchiveKeyReindexScenario.CreateAsync(fx);

            var renamed = Guid.NewGuid();
            var unchanged = Guid.NewGuid();
            var instance = scenario.Instance("A");

            await scenario.NodeAsync(instance);

            await scenario.SnapshotAsync(instance, ArchiveKeyReindexScenario.Declare("AccountId", 1, renamed),
                ArchiveKeyReindexScenario.Declare("Amount", 3, unchanged));

            await scenario.Reconciler().ReconcileAsync(DateTime.UtcNow, Settle);

            foreach (var source in new[] { renamed, unchanged })
            {
                await scenario.UpdateRowAsync(source,
                    "\"StatusId\" = 4, \"StartedDate\" = now() at time zone 'utc', \"CompletedDate\" = now() at time zone 'utc', \"HighWaterMarkId\" = 99, \"LastArchiveId\" = 99, \"Scanned\" = 7");
            }

            await scenario.SnapshotAsync(instance, ArchiveKeyReindexScenario.Declare("CustomerId", 1, renamed),
                ArchiveKeyReindexScenario.Declare("Amount", 3, unchanged));

            var summary = await scenario.Reconciler().ReconcileAsync(DateTime.UtcNow, Settle);
            var requeued = await scenario.RowAsync(renamed);
            var left = await scenario.RowAsync(unchanged);

            summary.Requeued.Should().BeGreaterThanOrEqualTo(1);
            requeued.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Pending);
            requeued.RequestKindId.Should().Be((short)ArchiveKeyReindexRequestKind.DefinitionChanged);
            requeued.Key.Should().Be("CustomerId");
            requeued.JsonPath.Should().Equal("payload", "CustomerId");
            requeued.StartedDate.Should().BeNull();
            requeued.CompletedDate.Should().BeNull();
            requeued.LastArchiveId.Should().Be(0);
            requeued.Scanned.Should().Be(0);
            left.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Indexed);
            left.Scanned.Should().Be(7);
            left.LastArchiveId.Should().Be(99);
        }

        [Fact]
        public async Task AFieldNoLiveNodeDeclaresAnyMoreIsRetiredAndAFreshFlagQueuesItAgainAsync()
        {
            await using var scenario = await ArchiveKeyReindexScenario.CreateAsync(fx);

            var source = Guid.NewGuid();
            var instance = scenario.Instance("A");

            await scenario.NodeAsync(instance);
            await scenario.SnapshotAsync(instance, ArchiveKeyReindexScenario.Declare("AccountId", 1, source));
            await scenario.Reconciler().ReconcileAsync(DateTime.UtcNow, Settle);
            await scenario.UpdateRowAsync(source, "\"StatusId\" = 4, \"CompletedDate\" = now() at time zone 'utc'");
            await scenario.SnapshotAsync(instance);

            var summary = await scenario.Reconciler().ReconcileAsync(DateTime.UtcNow, Settle);
            var retired = await scenario.RowAsync(source);

            await scenario.SnapshotAsync(instance, ArchiveKeyReindexScenario.Declare("AccountId", 1, source));
            await scenario.Reconciler().ReconcileAsync(DateTime.UtcNow, Settle);

            var queued = await scenario.RowAsync(source);

            summary.Retired.Should().BeGreaterThanOrEqualTo(1);
            retired.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Retired);
            queued.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Pending);
            queued.RequestKindId.Should().Be((short)ArchiveKeyReindexRequestKind.FlagApproved);
            queued.CompletedDate.Should().BeNull();
        }

        [Fact]
        public async Task NothingIsRetiredForAModelWhenNoLiveNodeHasLoadedItAsync()
        {
            await using var scenario = await ArchiveKeyReindexScenario.CreateAsync(fx);

            var source = Guid.NewGuid();
            var instance = scenario.Instance("A");

            await scenario.NodeAsync(instance);
            await scenario.SnapshotAsync(instance, ArchiveKeyReindexScenario.Declare("AccountId", 1, source));
            await scenario.Reconciler().ReconcileAsync(DateTime.UtcNow, Settle);
            await scenario.NodeAsync(instance, false);

            await scenario.Reconciler().ReconcileAsync(DateTime.UtcNow, Settle);

            (await scenario.RowAsync(source)).StatusId.Should().Be((short)ArchiveKeyReindexStatus.Pending);
        }

        [Fact]
        public async Task AGuardedUpdateLeavesARowAClaimMovedUnderneathTheReaderUntouchedAsync()
        {
            await using var scenario = await ArchiveKeyReindexScenario.CreateAsync(fx);

            var source = Guid.NewGuid();
            var instance = scenario.Instance("A");

            await scenario.NodeAsync(instance);
            await scenario.SnapshotAsync(instance, ArchiveKeyReindexScenario.Declare("AccountId", 1, source));
            await scenario.Reconciler().ReconcileAsync(DateTime.UtcNow, Settle);

            var read = await scenario.RowAsync(source);

            await scenario.UpdateRowAsync(source,
                "\"StatusId\" = 3, \"ClaimedBy\" = 'OtherNode', \"HeartbeatDate\" = now() at time zone 'utc', \"LastArchiveId\" = 500, \"Scanned\" = 500");

            read.StatusId = (short)ArchiveKeyReindexStatus.Retired;
            read.ClaimedBy = null;
            read.LastArchiveId = 0;
            read.Scanned = 0;

            await using var dbContext = fx.GetDbContext();

            var written = await new ArchiveKeyReindexRepository(dbContext)
                .UpdateGuardedAsync(read, (short)ArchiveKeyReindexStatus.Pending, null);

            var after = await scenario.RowAsync(source);

            written.Should().Be(0);
            after.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Running);
            after.ClaimedBy.Should().Be("OtherNode");
            after.LastArchiveId.Should().Be(500);
            after.Scanned.Should().Be(500);
        }

        [Fact]
        public async Task ARunningFieldWithALiveClaimIsNeitherRequeuedNorRetiredUntilTheWalkReleasesItAsync()
        {
            await using var scenario = await ArchiveKeyReindexScenario.CreateAsync(fx);

            var source = Guid.NewGuid();
            var instance = scenario.Instance("A");

            await scenario.NodeAsync(instance);
            await scenario.SnapshotAsync(instance, ArchiveKeyReindexScenario.Declare("AccountId", 1, source));
            await scenario.Reconciler().ReconcileAsync(DateTime.UtcNow, Settle);

            await scenario.UpdateRowAsync(source,
                "\"StatusId\" = 3, \"ClaimedBy\" = 'OtherNode', \"HeartbeatDate\" = now() at time zone 'utc', \"HighWaterMarkId\" = 900, \"LastArchiveId\" = 400, \"Scanned\" = 400");

            var reconciler = scenario.Reconciler();

            await scenario.SnapshotAsync(instance, ArchiveKeyReindexScenario.Declare("CustomerId", 1, source));
            await reconciler.ReconcileAsync(DateTime.UtcNow, Settle);

            var renamed = await scenario.RowAsync(source);

            await scenario.SnapshotAsync(instance);
            await reconciler.ReconcileAsync(DateTime.UtcNow, Settle);

            var retiring = await scenario.RowAsync(source);

            await scenario.UpdateRowAsync(source,
                "\"StatusId\" = 4, \"ClaimedBy\" = NULL, \"CompletedDate\" = now() at time zone 'utc'");

            await reconciler.ReconcileAsync(DateTime.UtcNow, Settle);

            var released = await scenario.RowAsync(source);

            renamed.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Running);
            renamed.Key.Should().Be("AccountId");
            renamed.LastArchiveId.Should().Be(400);
            retiring.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Running);
            retiring.ClaimedBy.Should().Be("OtherNode");
            released.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Retired);
        }
    }
}
