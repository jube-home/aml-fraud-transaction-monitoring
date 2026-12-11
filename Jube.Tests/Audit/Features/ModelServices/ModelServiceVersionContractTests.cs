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
using Jube.Data.Helpers.Exceptions;
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;
using CapturingBus = Jube.Test.Service.EntityAnalysisModel.CapturingBus.CapturingBus;

namespace Jube.Test.Audit.Features.ModelServices
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelServiceVersionContractTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly ModelServiceHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        private async Task<(dynamic Service, dynamic Saved, ModelServiceRow Row)> InsertedAsync(string label,
            Data.Context.DbContext dbContext, CapturingBus? bus = null)
        {
            var row = ModelServiceRows.Of(label);
            var parent = await harness.CreateParentAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await harness.BuildAsync(row, dbContext, fx.Seed.UserWithPermission, bus);
            var saved = await service.InsertAsync((dynamic)row.NewDto(parent, ModelServiceHarness.UniqueName("V")));

            return (service, saved, row);
        }

        [Theory]
        [MemberData(nameof(ModelServiceRows.VersionedLabels), MemberType = typeof(ModelServiceRows))]
        public async Task AClientThatNeverSendsAVersionStillUpdatesAndTheVersionAdvancesToTwoAsync(string label)
        {
            await using var dbContext = fx.GetDbContext();
            var (service, saved, _) = await InsertedAsync(label, dbContext);
            var renamed = ModelServiceHarness.UniqueName("Renamed");
            saved.Name = renamed;
            saved.Version = 0;

            var updated = await service.UpdateAsync(saved);

            ((int)updated.Version).Should().Be(2);
            ((string)updated.Name).Should().Be(renamed);
            var read = await service.GetByIdAsync((int)saved.Id);
            ((string)read.Name).Should().Be(renamed);
        }

        [Theory]
        [MemberData(nameof(ModelServiceRows.Labels), MemberType = typeof(ModelServiceRows))]
        public async Task AClientEchoingTheVersionItReadIsAcceptedAsync(string label)
        {
            await using var dbContext = fx.GetDbContext();
            var (service, saved, _) = await InsertedAsync(label, dbContext);
            saved.Name = ModelServiceHarness.UniqueName("Echo");
            saved.Version = 1;

            var updated = await service.UpdateAsync(saved);

            ((int)updated.Version).Should().Be(2);
        }

        [Theory]
        [MemberData(nameof(ModelServiceRows.VersionedLabels), MemberType = typeof(ModelServiceRows))]
        public async Task AStaleVersionIsRefusedWithBothVersionsAndTheStoredRowStaysAsTheFirstUpdateLeftItAsync(
            string label)
        {
            await using var dbContext = fx.GetDbContext();
            var bus = new CapturingBus();
            var (service, saved, row) = await InsertedAsync(label, dbContext, bus);
            var firstName = ModelServiceHarness.UniqueName("First");
            saved.Name = firstName;
            saved.Version = 1;
            await service.UpdateAsync(saved);
            var publishedAfterFirst = bus.Published.Count;
            saved.Name = ModelServiceHarness.UniqueName("Stale");
            saved.Version = 1;

            Func<Task> act = async () => await service.UpdateAsync(saved);

            var thrown = (await act.Should().ThrowAsync<VersionConflictException>()).Which;
            thrown.SuppliedVersion.Should().Be(1);
            thrown.CurrentVersion.Should().Be(2);
            var read = await service.GetByIdAsync((int)saved.Id);
            ((string)read.Name).Should().Be(firstName);
            ((int)read.Version).Should().Be(2);
            bus.Published.Should().HaveCount(publishedAfterFirst);

            if (row.Versioned)
            {
                (await ModelServiceHarness.VersionRowsAsync(dbContext, row, (int)saved.Id)).Should().Be(1);
            }
        }

        [Theory]
        [MemberData(nameof(ModelServiceRows.VersionedLabels), MemberType = typeof(ModelServiceRows))]
        public async Task ANonPositiveVersionIsTreatedAsNoVersionAndTheUpdateSucceedsAsync(string label)
        {
            await using var dbContext = fx.GetDbContext();
            var (service, saved, _) = await InsertedAsync(label, dbContext);

            foreach (var version in new[] { -1, int.MinValue })
            {
                saved.Name = ModelServiceHarness.UniqueName("NonPositive");
                saved.Version = version;

                var updated = await service.UpdateAsync(saved);

                ((int)updated.Version).Should().BeGreaterThan(1);
            }
        }

        [Fact]
        public async Task ATamperedVersionIsAConflictWhereMasterIgnoredItAndTheRowKeepsItsVersionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (service, saved, _) = await InsertedAsync("GatewayRule", dbContext);
            var original = (string)saved.Name;
            saved.Name = ModelServiceHarness.UniqueName("Tampered");
            saved.CreatedUser = "someone-else";
            saved.Version = 999;

            Func<Task> act = async () => await service.UpdateAsync(saved);

            await act.Should().ThrowAsync<VersionConflictException>();
            var read = await service.GetByIdAsync((int)saved.Id);
            ((string)read.Name).Should().Be(original);
            ((int)read.Version).Should().Be(1);
            ((string)read.CreatedUser).Should().Be(fx.Seed.UserWithPermission);
        }
    }
}
