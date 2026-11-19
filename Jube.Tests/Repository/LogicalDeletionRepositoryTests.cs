/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Repository
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class LogicalDeletionRepositoryTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const int TenantRegistryId = 2_000_000_011;
        private readonly List<int> caseIds = [];
        private readonly List<string> instances = [];
        private readonly List<string> tags = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.CaseLink.Where(w => caseIds.Contains(w.CaseIdLow)).DeleteAsync();
            await dbContext.GraphNodeTag.Where(w => tags.Contains(w.Tag)).DeleteAsync();

            await dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                .Where(w => instances.Contains(w.Instance)).DeleteAsync();
        }

        private int NewCaseId()
        {
            var id = Random.Shared.Next(1_500_000_000, 2_000_000_000);
            caseIds.Add(id);

            return id;
        }

        [Fact]
        public async Task AnUnlinkedCaseLinkIsLogicallyDeletedHiddenFromTheListAndCanBeLinkedAgainAsync()
        {
            var low = NewCaseId();
            var high = low + 1;
            await using var dbContext = fx.GetDbContext();
            var repository = new CaseLinkRepository(dbContext);

            (await repository.InsertAsync(low, high, "same device", "ZzTestUser")).Should().BeTrue();
            (await repository.InsertAsync(high, low, "again", "ZzTestUser")).Should().BeFalse();

            (await repository.DeleteAsync(high, low, "ZzTestUnlinker")).Should().Be(1);
            (await repository.DeleteAsync(low, high, "ZzTestUnlinker")).Should().Be(0);
            (await repository.ListForCaseAsync(low)).Should().BeEmpty();

            var kept = await dbContext.CaseLink.SingleAsync(w => w.CaseIdLow == low && w.CaseIdHigh == high);
            kept.Deleted.Should().Be(1);
            kept.DeletedUser.Should().Be("ZzTestUnlinker");
            kept.DeletedDate.Should().NotBeNull();

            (await repository.InsertAsync(low, high, "relinked", "ZzTestUser")).Should().BeTrue();

            var live = await repository.ListForCaseAsync(low);
            live.Should().ContainSingle().Which.Reason.Should().Be("relinked");
            (await dbContext.CaseLink.CountAsync(w => w.CaseIdLow == low && w.CaseIdHigh == high)).Should().Be(2);
        }

        [Fact]
        public async Task ReplacingATagLogicallyDeletesTheNodesItNoLongerHoldsAndRevivesTheOnesThatReturnAsync()
        {
            var tag = $"{DatabaseFixture.Prefix}Tag{Guid.NewGuid():N}"[..24];
            tags.Add(tag);
            var first = Random.Shared.NextInt64(1_000_000_000_000, 2_000_000_000_000);
            var second = first + 1;
            await using var dbContext = fx.GetDbContext();
            var repository = new GraphNodeTagRepository(dbContext);

            await repository.ReplaceTagAsync(TenantRegistryId, tag,
            [
                new GraphNodeTag { GraphNodeId = first, Distance = 1, Within1 = 1, Within2 = 1, Within3 = 1 },
                new GraphNodeTag { GraphNodeId = second, Distance = 2, Within1 = 0, Within2 = 1, Within3 = 1 }
            ]);

            var firstId = (await dbContext.GraphNodeTag.SingleAsync(w => w.Tag == tag && w.GraphNodeId == first)).Id;

            await repository.ReplaceTagAsync(TenantRegistryId, tag,
                [new GraphNodeTag { GraphNodeId = second, Distance = 3, Within1 = 0, Within2 = 0, Within3 = 1 }]);

            var retired = await dbContext.GraphNodeTag.SingleAsync(w => w.Tag == tag && w.GraphNodeId == first);
            retired.Deleted.Should().Be(1);
            retired.DeletedUser.Should().Be("GraphDistanceJob");
            retired.DeletedDate.Should().NotBeNull();

            var visible = await repository.GetByNodeIdsAsync(TenantRegistryId, [first, second]);
            visible.Should().ContainSingle().Which.Distance.Should().Be(3);

            await repository.ReplaceTagAsync(TenantRegistryId, tag,
                [new GraphNodeTag { GraphNodeId = first, Distance = 4, Within1 = 0, Within2 = 0, Within3 = 0 }]);

            var revived = await dbContext.GraphNodeTag.SingleAsync(w => w.Tag == tag && w.GraphNodeId == first);
            revived.Id.Should().Be(firstId);
            revived.Deleted.Should().Be(0);
            revived.DeletedDate.Should().BeNull();
            revived.Distance.Should().Be(4);
            (await dbContext.GraphNodeTag.CountAsync(w => w.Tag == tag && w.Deleted == 0)).Should().Be(1);
            (await dbContext.GraphNodeTag.CountAsync(w => w.Tag == tag)).Should().Be(2);

            (await repository.DeleteTagsNotInAsync(TenantRegistryId, ["ZzTestSomethingElse"])).Should().BeGreaterThan(0);
            (await dbContext.GraphNodeTag.CountAsync(w => w.Tag == tag && w.Deleted == 0)).Should().Be(0);
        }

        [Fact]
        public async Task ANodeThatReportsAgainAfterBeingLogicallyDeletedRevivesItsOwnRowAsync()
        {
            var instance = $"{DatabaseFixture.Prefix}Revive{Guid.NewGuid():N}";
            instances.Add(instance);
            await using var dbContext = fx.GetDbContext();
            var repository = new EntityAnalysisModelSynchronisationNodeStatusEntryRepository(dbContext);
            var tenant = await dbContext.TenantRegistry.Select(s => s.Id).FirstAsync();

            await dbContext.InsertAsync(new EntityAnalysisModelSynchronisationNodeStatusEntry
            {
                Instance = instance, TenantRegistryId = tenant, HeartbeatDate = DateTime.UtcNow.AddMinutes(-30),
                SynchronisedDate = DateTime.UtcNow.AddMinutes(-60)
            });

            await repository.DeleteSilentAsync(tenant, "ZzTestSomeoneElse", DateTime.UtcNow);

            var gone = await dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                .SingleAsync(w => w.Instance == instance);

            gone.Deleted.Should().Be(1);
            gone.DeletedUser.Should().Be("ZzTestSomeoneElse");

            await repository.UpsertHeartbeatAsync(new EntityAnalysisModelSynchronisationNodeStatusEntry
                { Instance = instance, TenantRegistryId = tenant });

            var back = await dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                .SingleAsync(w => w.Instance == instance);

            back.Id.Should().Be(gone.Id);
            back.Deleted.Should().Be(0);
            back.DeletedDate.Should().BeNull();
            back.HeartbeatDate.Should().BeAfter(DateTime.UtcNow.AddMinutes(-1));
            back.SynchronisedDate.Should().BeAfter(DateTime.UtcNow.AddMinutes(-1));
        }
    }
}
