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
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Xunit;
using CapturingBus = Jube.Test.Service.EntityAnalysisModel.CapturingBus.CapturingBus;

namespace Jube.Test.Audit.Features.ModelServices
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelServiceLockedRowTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly ModelServiceHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        [Theory]
        [InlineData("GatewayRule")]
        [InlineData("List")]
        [InlineData("Tag")]
        public async Task ALockedRowCannotBeUpdatedAndIsReportedAsNotFoundWithNothingWrittenAsync(string label)
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var row = ModelServiceRows.Of(label);
            var parent = await harness.CreateParentAsync(dbContext, user);
            var bus = new CapturingBus();
            var service = await harness.BuildAsync(row, dbContext, user, bus);
            var saved = await service.InsertAsync((dynamic)row.NewDto(parent, ModelServiceHarness.UniqueName("L")));
            var original = (string)saved.Name;
            await dbContext.ExecuteAsync($"update \"{row.Table}\" set \"Locked\" = 1 where \"Id\" = {(int)saved.Id}");
            var publishedBefore = bus.Published.Count;
            saved.Name = ModelServiceHarness.UniqueName("Edited");
            saved.Version = 1;

            Func<Task> act = async () => await service.UpdateAsync(saved);

            var thrown = await act.Should().ThrowAsync<Exception>();
            thrown.Which.GetType().Name.Should().Be("NotFoundException");
            (await ModelServiceHarness.TableStringAsync(dbContext, row, (int)saved.Id, "Name")).Should().Be(original);
            (await ModelServiceHarness.VersionRowsAsync(dbContext, row, (int)saved.Id)).Should().Be(0);
            bus.Published.Should().HaveCount(publishedBefore);
        }
    }
}
