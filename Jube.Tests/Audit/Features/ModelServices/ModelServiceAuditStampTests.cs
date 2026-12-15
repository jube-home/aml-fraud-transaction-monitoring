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
using Xunit;

namespace Jube.Test.Audit.Features.ModelServices
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelServiceAuditStampTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly ModelServiceHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        [Theory]
        [MemberData(nameof(ModelServiceRows.Labels), MemberType = typeof(ModelServiceRows))]
        public async Task
            TheUpdatingUserAndTimeAreStampedWhateverTheClientSendsAndTheSupersededRowKeepsTheOriginalAsync(
                string label)
        {
            await using var dbContext = fx.GetDbContext();
            var author = fx.Seed.UserWithPermission;
            var editor = fx.Seed.UserWithPermissionNoApproval;
            var row = ModelServiceRows.Of(label);
            var parent = await harness.CreateParentAsync(dbContext, author);
            var authorService = await harness.BuildAsync(row, dbContext, author);
            var editorService = await harness.BuildAsync(row, dbContext, editor);
            var saved = await authorService.InsertAsync((dynamic)row.NewDto(parent,
                ModelServiceHarness.UniqueName("A")));
            saved.Name = ModelServiceHarness.UniqueName("B");
            saved.Version = 0;
            saved.CreatedUser = "ZzTestMallory";
            saved.CreatedDate = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            var updated = await editorService.UpdateAsync(saved);

            ((string)updated.CreatedUser).Should().Be(editor);
            ((DateTimeOffset)updated.CreatedDate).UtcDateTime.Should()
                .BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
            (await ModelServiceHarness.TableStringAsync(dbContext, row, (int)updated.Id, "CreatedUser"))
                .Should().Be(editor);

            if (row.Versioned)
            {
                var superseded = await ModelServiceHarness.ScalarTextAsync(dbContext,
                    $"select \"CreatedUser\" from \"{row.Table}Version\" where \"{row.Table}Id\" = {(int)saved.Id} order by \"Id\" limit 1");
                superseded.Should().Be(author);
            }
        }
    }
}