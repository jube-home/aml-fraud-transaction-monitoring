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
    public sealed class ModelServiceParentReassignmentTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly ModelServiceHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        [Theory]
        [MemberData(nameof(ModelServiceRows.Labels), MemberType = typeof(ModelServiceRows))]
        public async Task AnUpdateNamingAnotherTenantsModelIsRefusedAndTheRowStaysUnderItsModelAsync(string label)
        {
            await using var dbContext = fx.GetDbContext();
            var row = ModelServiceRows.Of(label);
            var own = await harness.CreateParentAsync(dbContext, fx.Seed.UserWithPermission);
            var foreign = await harness.CreateParentAsync(dbContext, fx.Seed.UserTenantB);
            var service = await harness.BuildAsync(row, dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync((dynamic)row.NewDto(own, ModelServiceHarness.UniqueName("P")));
            var original = (string)saved.Name;
            var type = ((object)saved).GetType();
            var idProperty = type.GetProperty("EntityAnalysisModelId");
            var guidProperty = type.GetProperty("EntityAnalysisModelGuid");

            if (idProperty is { CanWrite: true })
            {
                idProperty.SetValue(saved, foreign.Id);
            }
            else
            {
                guidProperty!.SetValue(saved, foreign.Guid);
            }

            saved.Name = ModelServiceHarness.UniqueName("Moved");
            saved.Version = 1;

            Func<Task> act = async () => await service.UpdateAsync(saved);

            await act.Should().ThrowAsync<Exception>();
            var byGuid = await ModelServiceHarness.ScalarAsync(dbContext,
                $"select count(*)::int from information_schema.columns where table_name = '{row.Table}' " +
                "and column_name = 'EntityAnalysisModelId'") == 0;
            var parentColumn = byGuid ? "EntityAnalysisModelGuid" : "EntityAnalysisModelId";
            var ownValue = byGuid ? $"'{own.Guid}'" : own.Id.ToString();
            var foreignValue = byGuid ? $"'{foreign.Guid}'" : foreign.Id.ToString();

            (await ModelServiceHarness.ScalarAsync(dbContext,
                    $"select count(*)::int from \"{row.Table}\" where \"Id\" = {(int)saved.Id} and \"{parentColumn}\" = {ownValue}"))
                .Should().Be(1);
            (await ModelServiceHarness.TableStringAsync(dbContext, row, (int)saved.Id, "Name")).Should().Be(original);
            (await ModelServiceHarness.ScalarAsync(dbContext,
                    $"select count(*)::int from \"{row.Table}\" where \"{parentColumn}\" = {foreignValue}"))
                .Should().Be(0);
        }
    }
}