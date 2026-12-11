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
    public sealed class ModelServiceGuidStabilityTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly ModelServiceHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        [Theory]
        [MemberData(nameof(ModelServiceRows.GuidLabels), MemberType = typeof(ModelServiceRows))]
        public async Task TheRowGuidNeverChangesOnUpdateWhateverGuidTheClientSendsAsync(string label)
        {
            await using var dbContext = fx.GetDbContext();
            var row = ModelServiceRows.Of(label);
            var parent = await harness.CreateParentAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await harness.BuildAsync(row, dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync((dynamic)row.NewDto(parent, ModelServiceHarness.UniqueName("G")));
            var atInsert = await ModelServiceHarness.TableGuidAsync(dbContext, row, (int)saved.Id);
            atInsert.Should().NotBe(Guid.Empty);

            saved.Name = ModelServiceHarness.UniqueName("G1");
            saved.Version = 0;
            await service.UpdateAsync(saved);
            saved.Name = ModelServiceHarness.UniqueName("G2");
            saved.Version = 0;
            var guidProperty = ((object)saved).GetType().GetProperty("Guid");

            if (guidProperty is { CanWrite: true } && guidProperty.PropertyType == typeof(Guid))
            {
                guidProperty.SetValue(saved, Guid.NewGuid());
            }

            await service.UpdateAsync(saved);

            (await ModelServiceHarness.TableGuidAsync(dbContext, row, (int)saved.Id)).Should().Be(atInsert);

            if (row is { Versioned: true, VersionHasGuid: true })
            {
                var differing = await ModelServiceHarness.ScalarAsync(dbContext,
                    $"select count(*)::int from \"{row.Table}Version\" where \"{row.Table}Id\" = {(int)saved.Id} and \"Guid\" <> '{atInsert}'");
                differing.Should().Be(0);
            }
        }
    }
}
