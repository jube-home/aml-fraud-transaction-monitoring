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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Audit.Features.ModelServices
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelServiceUndeleteByUpdateTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly ModelServiceHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        [Theory]
        [MemberData(nameof(ModelServiceRows.VersionedLabels), MemberType = typeof(ModelServiceRows))]
        public async Task UpdatingADeletedRowRestoresItAndWritesNoVersionRowForTheDeletedPredecessorAsync(
            string label)
        {
            await using var dbContext = fx.GetDbContext();
            var row = ModelServiceRows.Of(label);
            var parent = await harness.CreateParentAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await harness.BuildAsync(row, dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync((dynamic)row.NewDto(parent, ModelServiceHarness.UniqueName("U")));
            var id = (int)saved.Id;
            await service.DeleteAsync(id);
            var deletedVersion = int.Parse(await ModelServiceHarness.TableStringAsync(dbContext, row, id, "Version"));
            var versionRowsBefore = row.Versioned ? await ModelServiceHarness.VersionRowsAsync(dbContext, row, id) : 0;
            saved.Name = ModelServiceHarness.UniqueName("Restored");
            saved.Version = 0;

            var updated = await service.UpdateAsync(saved);

            ((int)updated.Version).Should().Be(deletedVersion + 1);
            (await ModelServiceHarness.TableStringAsync(dbContext, row, id, "Deleted")).Should().Be("0");

            if (row.Versioned)
            {
                (await ModelServiceHarness.VersionRowsAsync(dbContext, row, id)).Should().Be(versionRowsBefore);
            }
        }
    }
}
