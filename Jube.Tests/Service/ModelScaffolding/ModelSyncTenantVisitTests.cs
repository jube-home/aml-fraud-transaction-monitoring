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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.ModelSynchronisation;
using Jube.Engine.ModelSynchronisation.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Service.ModelScaffolding.Models;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.ModelScaffolding
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelSyncTenantVisitTests(ModelScaffoldFixture fixture, DatabaseFixture database)
        : IClassFixture<ModelScaffoldFixture>
    {
        private static readonly TimeSpan patience = TimeSpan.FromSeconds(60);

        private static async Task<bool> WaitForAsync(Func<bool> condition, TimeSpan? limit = null)
        {
            var deadline = DateTime.UtcNow + (limit ?? patience);

            while (DateTime.UtcNow < deadline)
            {
                if (condition())
                {
                    return true;
                }

                await Task.Delay(250);
            }

            return condition();
        }

        private async Task<int> ScheduleRowsAsync(int tenantRegistryId)
        {
            await using var dbContext = database.GetDbContext();

            return await dbContext.EntityAnalysisModelSynchronisationSchedule
                .CountAsync(w => w.TenantRegistryId == tenantRegistryId);
        }

        [Fact]
        public async Task ANewTenantWithAnApprovedModelIsLoadedWithoutAnyScheduleRowAsync()
        {
            await using var model = await ModelScaffold.CreateAsync(new ModelScaffoldOptions
            {
                ModelGuid = null,
                ExcludeTables = ["EntityAnalysisModelSynchronisationSchedule"]
            });

            (await ScheduleRowsAsync(model.TenantRegistryId)).Should().Be(0);

            var loaded = await WaitForAsync(() =>
                fixture.Engine.FindActiveModel(model.ModelGuid)?.Snapshot.Users.Contains(model.UserName) == true);

            loaded.Should().BeTrue(
                "the engine visits every active tenant that holds a model, so the approved model and the holder of a key on it are loaded without Synchronise having been pressed");
            fixture.Engine.FindActiveModel(model.ModelGuid)!.Snapshot.Users.Should().NotContain(model.OtherUserName);
        }

        [Fact]
        public async Task ANewTenantsUnapprovedModelIsNotLoadedAsync()
        {
            await using var model = await ModelScaffold.CreateAsync(new ModelScaffoldOptions
            {
                ModelGuid = null,
                Approve = false
            });

            var signal = new CapturingModelSynchronisationSignal();
            var previous = ModelSynchronisationSignalRegistry.Current;
            ModelSynchronisationSignalRegistry.Current = signal;

            try
            {
                await WaitForAsync(() => signal.Notices.Any(a => a.TenantRegistryId == model.TenantRegistryId
                                                                && a.Phase == ModelSynchronisationPhase.Finished));
            }
            finally
            {
                ModelSynchronisationSignalRegistry.Current = previous;
            }

            fixture.Engine.FindActiveModel(model.ModelGuid).Should().BeNull();
        }

        [Fact]
        public async Task AnInactiveTenantIsNotVisitedAsync()
        {
            await using var model = await ModelScaffold.CreateAsync(ModelScaffoldOptions.Isolated);

            await using (var dbContext = database.GetDbContext())
            {
                // ReSharper disable once AccessToDisposedClosure
                await dbContext.TenantRegistry.Where(w => w.Id == model.TenantRegistryId)
                    .Set(s => s.Active, (byte)0).UpdateAsync();
            }

            var signal = new CapturingModelSynchronisationSignal();
            var previous = ModelSynchronisationSignalRegistry.Current;
            ModelSynchronisationSignalRegistry.Current = signal;

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(25));
            }
            finally
            {
                ModelSynchronisationSignalRegistry.Current = previous;
            }

            // ReSharper disable once AccessToDisposedClosure
            signal.Notices.Should().NotContain(c => c.TenantRegistryId == model.TenantRegistryId);
            fixture.Engine.FindActiveModel(model.ModelGuid).Should().BeNull();
        }

        [Fact]
        public async Task AFirstSynchronisationOfATenantStartsAndFinishesWithOneNoticeEachAsync()
        {
            var signal = new CapturingModelSynchronisationSignal();
            var previous = ModelSynchronisationSignalRegistry.Current;
            ModelSynchronisationSignalRegistry.Current = signal;

            try
            {
                await using var model = await ModelScaffold.CreateAsync(ModelScaffoldOptions.Isolated);

                var finished = await WaitForAsync(() => signal.Notices.Any(a =>
                    a.TenantRegistryId == model.TenantRegistryId && a.Phase == ModelSynchronisationPhase.Finished));

                finished.Should().BeTrue();

                var ours = signal.Notices.Where(w => w.TenantRegistryId == model.TenantRegistryId)
                    .Select(s => s.Phase).ToList();

                ours.Should().Equal(ModelSynchronisationPhase.Started, ModelSynchronisationPhase.Finished);
            }
            finally
            {
                ModelSynchronisationSignalRegistry.Current = previous;
            }
        }
    }
}
