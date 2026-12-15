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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Audit.Features.VersionHistory
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class VersionHistoryTableTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly ModelServiceHarness harness = new(fx);

        public static IEnumerable<object[]> VersionedLabels()
        {
            return ModelServiceRows.All.Where(w => w.Versioned).Select(s => new object[] { s.Label });
        }

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        private async Task<(dynamic Saved, string V1, string V2, string V3)> ThreeVersionsAsync(ModelServiceRow row,
            Data.Context.DbContext dbContext, ModelParent? parent = null)
        {
            parent ??= await harness.CreateParentAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await harness.BuildAsync(row, dbContext, fx.Seed.UserWithPermission);
            var v1 = ModelServiceHarness.UniqueName("V1");
            var v2 = ModelServiceHarness.UniqueName("V2");
            var v3 = ModelServiceHarness.UniqueName("V3");
            var saved = await service.InsertAsync((dynamic)row.NewDto(parent, v1));
            saved.Name = v2;
            saved.Version = 0;
            await service.UpdateAsync(saved);
            saved.Name = v3;
            saved.Version = 0;
            await service.UpdateAsync(saved);

            return (saved, v1, v2, v3);
        }

        [Theory]
        [MemberData(nameof(VersionedLabels))]
        public async Task TheHistoryHoldsTheTwoSupersededVersionsNewestFirstAndTheLatestAndByIdLookupsAgreeAsync(
            string label)
        {
            await using var dbContext = fx.GetDbContext();
            var row = ModelServiceRows.Of(label);
            var (saved, v1, v2, _) = await ThreeVersionsAsync(row, dbContext);
            var history = await ModelServiceHarness.BuildHistoryAsync(row, dbContext, fx.Seed.UserWithPermission);

            IEnumerable<dynamic> versions = await history.GetByParentIdAsync((int)saved.Id);
            var list = versions.ToList();

            list.Select(s => (string)s.Name).Should().Equal(v2, v1);
            list.Select(s => (int)s.Version).Should().Equal(2, 1);
            var latest = await history.GetLatestAsync((int)saved.Id);
            ((string)latest.Name).Should().Be(v2);
            var byId = await history.GetByIdAsync((int)list[1].Id);
            ((string)byId.Name).Should().Be(v1);
        }

        [Theory]
        [MemberData(nameof(VersionedLabels))]
        public async Task AnotherTenantSeesNothingOfTheHistoryAndAUserWithoutThePermissionIsForbiddenAsync(
            string label)
        {
            await using var dbContext = fx.GetDbContext();
            var row = ModelServiceRows.Of(label);
            var (saved, _, _, _) = await ThreeVersionsAsync(row, dbContext);
            var own = await ModelServiceHarness.BuildHistoryAsync(row, dbContext, fx.Seed.UserWithPermission);
            IEnumerable<dynamic> ownVersions = await own.GetByParentIdAsync((int)saved.Id);
            var versionId = (int)ownVersions.First().Id;
            var foreign = await ModelServiceHarness.BuildHistoryAsync(row, dbContext, fx.Seed.UserTenantB);
            var unprivileged =
                await ModelServiceHarness.BuildHistoryAsync(row, dbContext, fx.Seed.UserWithoutPermission);

            IEnumerable<dynamic> foreignList = await foreign.GetByParentIdAsync((int)saved.Id);
            object? foreignLatest = await foreign.GetLatestAsync((int)saved.Id);
            object? foreignById = await foreign.GetByIdAsync(versionId);
            Func<Task> denied = async () => await unprivileged.GetByParentIdAsync((int)saved.Id);

            foreignList.Should().BeEmpty();
            foreignLatest.Should().BeNull();
            foreignById.Should().BeNull();
            (await denied.Should().ThrowAsync<Exception>()).Which.GetType().Name.Should().Be("ForbiddenException");
        }

        [Theory]
        [InlineData("GatewayRule")]
        [InlineData("List")]
        [InlineData("Tag")]
        public async Task TheDateRangeIsInclusiveAtBothEndsAndEmptyWhenReversedOrOutsideAsync(string label)
        {
            await using var dbContext = fx.GetDbContext();
            var row = ModelServiceRows.Of(label);
            var (saved, _, _, _) = await ThreeVersionsAsync(row, dbContext);
            var history = await ModelServiceHarness.BuildHistoryAsync(row, dbContext, fx.Seed.UserWithPermission);
            IEnumerable<dynamic> all = await history.GetByParentIdAsync((int)saved.Id);
            var dates = all.Select(s => (DateTime)s.CreatedDate).OrderBy(o => o).ToList();
            var t0 = dates[0];
            var t1 = dates[1];

            var ms = TimeSpan.FromMilliseconds(1);

            var counts = (await CountAsync(t0 - ms, t0 + ms), await CountAsync(t0 - ms, t1 + ms),
                await CountAsync(t1 + TimeSpan.FromSeconds(1), t1 + TimeSpan.FromSeconds(2)), await CountAsync(t1, t0));

            counts.Should().Be((1, 2, 0, 0));

            return;

            async Task<int> CountAsync(DateTime from, DateTime to)
            {
                IEnumerable<dynamic> found = await history.GetByDateRangeAsync((int)saved.Id, from, to);

                return found.Count();
            }
        }

        [Theory]
        [InlineData("GatewayRule")]
        [InlineData("List")]
        [InlineData("Tag")]
        public async Task TheDateRangeIncludesAVersionStampedExactlyOnEitherEndAsync(string label)
        {
            await using var dbContext = fx.GetDbContext();
            var row = ModelServiceRows.Of(label);
            var (saved, _, _, _) = await ThreeVersionsAsync(row, dbContext);
            var history = await ModelServiceHarness.BuildHistoryAsync(row, dbContext, fx.Seed.UserWithPermission);
            IEnumerable<dynamic> all = await history.GetByParentIdAsync((int)saved.Id);
            var dates = all.Select(s => (DateTime)s.CreatedDate).OrderBy(o => o).ToList();

            IEnumerable<dynamic> found = await history.GetByDateRangeAsync((int)saved.Id, dates[0], dates[0]);

            found.Should().ContainSingle();
        }
    }
}