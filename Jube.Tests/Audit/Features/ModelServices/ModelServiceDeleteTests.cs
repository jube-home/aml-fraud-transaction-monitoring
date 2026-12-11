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

namespace Jube.Test.Audit.Features.ModelServices
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelServiceDeleteTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly ModelServiceHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        [Theory]
        [MemberData(nameof(ModelServiceRows.LabelsThatHideDeletedRows), MemberType = typeof(ModelServiceRows))]
        public async Task ADeleteIsLogicalHidesTheRowFromReadsAndASecondDeleteIsNotFoundAsync(string label)
        {
            await using var dbContext = fx.GetDbContext();
            var row = ModelServiceRows.Of(label);
            var parent = await harness.CreateParentAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await harness.BuildAsync(row, dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync((dynamic)row.NewDto(parent, ModelServiceHarness.UniqueName("D")));
            var id = (int)saved.Id;

            await service.DeleteAsync(id);

            (await ModelServiceHarness.TableStringAsync(dbContext, row, id, "Deleted")).Should().Be("1");
            var all = await service.GetAsync();
            ((IEnumerable<dynamic>)all).Select(s => (int)s.Id).Should().NotContain(id);
            Func<Task> second = async () => await service.DeleteAsync(id);
            (await second.Should().ThrowAsync<Exception>()).Which.GetType().Name.Should().Be("NotFoundException");
        }

        [Theory]
        [InlineData("Dictionary")]
        [InlineData("List")]
        public async Task ADeletedDictionaryOrListIsHiddenFromTheListAsync(string label)
        {
            await using var dbContext = fx.GetDbContext();
            var row = ModelServiceRows.Of(label);
            var parent = await harness.CreateParentAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await harness.BuildAsync(row, dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync((dynamic)row.NewDto(parent, ModelServiceHarness.UniqueName("D")));
            var id = (int)saved.Id;

            await service.DeleteAsync(id);

            var all = await service.GetAsync();
            ((IEnumerable<dynamic>)all).Select(s => (int)s.Id).Should().NotContain(id);
        }

        [Fact]
        public async Task DeletingAGatewayRuleWritesItsPriorStateAndItsDeletedStateToTheHistoryOnceAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var row = ModelServiceRows.Of("GatewayRule");
            var parent = await harness.CreateParentAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await harness.BuildAsync(row, dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync((dynamic)row.NewDto(parent, ModelServiceHarness.UniqueName("D1")));
            var id = (int)saved.Id;
            saved.Name = ModelServiceHarness.UniqueName("D2");
            saved.Version = 0;
            await service.UpdateAsync(saved);
            (await ModelServiceHarness.VersionRowsAsync(dbContext, row, id)).Should().Be(1);

            await service.DeleteAsync(id);

            (await ModelServiceHarness.VersionRowsAsync(dbContext, row, id)).Should().Be(3);
            Func<Task> second = async () => await service.DeleteAsync(id);
            await second.Should().ThrowAsync<Exception>();
            (await ModelServiceHarness.VersionRowsAsync(dbContext, row, id)).Should().Be(3);
        }
    }
}
