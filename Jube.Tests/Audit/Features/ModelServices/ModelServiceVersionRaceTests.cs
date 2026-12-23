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
using Jube.Data.Helpers.Exceptions;
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Audit.Features.ModelServices
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelServiceVersionRaceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const int Rows = 20;
        private readonly ModelServiceHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        private static async Task<Exception?> UpdateAfterAsync(Task gate, dynamic service, dynamic dto)
        {
#pragma warning disable VSTHRD003
            await gate;
#pragma warning restore VSTHRD003

            try
            {
                await service.UpdateAsync(dto);

                return null;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return ex;
            }
        }

        [Theory]
        [MemberData(nameof(ModelServiceRows.VersionedLabels), MemberType = typeof(ModelServiceRows))]
        public async Task TwoConcurrentUpdatesFromTheSameVersionLetExactlyOneWinAndTheOtherConflictAsync(string label)
        {
            var row = ModelServiceRows.Of(label);
            var outcomes = new List<string>();

            for (var i = 0; i < Rows; i++)
            {
                int id;

                await using (var seedContext = fx.GetDbContext())
                {
                    var parent = await harness.CreateParentAsync(seedContext, fx.Seed.UserWithPermission);
                    var seedService = await harness.BuildAsync(row, seedContext, fx.Seed.UserWithPermission);
                    var saved = await seedService.InsertAsync((dynamic)row.NewDto(parent,
                        ModelServiceHarness.UniqueName("Race")));
                    id = (int)saved.Id;
                }

                await using var contextA = fx.GetDbContext();
                await using var contextB = fx.GetDbContext();
                var serviceA = await harness.BuildAsync(row, contextA, fx.Seed.UserWithPermission);
                var serviceB = await harness.BuildAsync(row, contextB, fx.Seed.UserWithPermission);
                var dtoA = await serviceA.GetByIdAsync(id);
                var dtoB = await serviceB.GetByIdAsync(id);
                var nameA = ModelServiceHarness.UniqueName("A");
                var nameB = ModelServiceHarness.UniqueName("B");
                dtoA.Name = nameA;
                dtoA.Version = 1;
                dtoB.Name = nameB;
                dtoB.Version = 1;

                var gate = new TaskCompletionSource();
                var a = Task.Run(() => (Task<Exception?>)UpdateAfterAsync(gate.Task, serviceA, dtoA));
                var b = Task.Run(() => (Task<Exception?>)UpdateAfterAsync(gate.Task, serviceB, dtoB));
                gate.SetResult();
                var results = await Task.WhenAll(a, b);

                await using var readContext = fx.GetDbContext();
                var storedVersion = await ModelServiceHarness.ScalarAsync(readContext,
                    $"select \"Version\" from \"{row.Table}\" where \"Id\" = {id}");
                var storedName = await ModelServiceHarness.TableStringAsync(readContext, row, id, "Name");
                var history = await ModelServiceHarness.VersionRowsAsync(readContext, row, id);

                outcomes.Add(string.Join(",", results.Select(s => s?.GetType().Name ?? "Ok")) +
                             $" version={storedVersion} history={history}");

                results.Count(c => c is null).Should().Be(1, "row {0}: {1}", i, outcomes[^1]);
                results.Single(s => s is not null).Should().BeOfType<VersionConflictException>();
                storedVersion.Should().Be(2);
                history.Should().Be(1);
                storedName.Should().Be(results[0] is null ? nameA : nameB);
            }
        }
    }
}