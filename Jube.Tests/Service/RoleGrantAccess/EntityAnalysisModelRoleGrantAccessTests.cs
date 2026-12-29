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

// ReSharper disable once RedundantUsingDirective

using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using LinqToDB;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;
using Jube.Data.Query.GetEntityAnalysisModelApiUsersQuery;

namespace Jube.Test.Service.RoleGrantAccess
{
    public sealed class EntityAnalysisModelRoleGrantAccessTests(DatabaseFixture fx) : RoleGrantAccessBase(fx)
    {
        private async Task<(RoleGrantWorld World, ArrangedSubject Subject)> ArrangeAsync()
        {
            var world = await CreateWorldAsync();
            var (modelId, modelGuid) = await CreateModelAsync();

            return (world, new ArrangedSubject("EntityAnalysisModelRole", modelGuid, async userName =>
            {
                await using var dbContext = Fx.GetDbContext();

                return (await new GetEntityAnalysisModelApiUsersQuery(dbContext).ExecuteAsync(modelId))
                    .Any(w => w.Username == userName);
            }));
        }

        [Fact]
        public async Task NoGrantMeansNoAccessAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await ScenarioNoGrantMeansNoAccessAsync(arranged, world);
        }

        [Fact]
        public async Task GrantGivesAccessToThatRoleOnlyAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await ScenarioGrantGivesAccessToThatRoleOnlyAsync(arranged, world);
        }

        [Fact]
        public async Task RevokeRemovesAccessAtOnceAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await ScenarioRevokeRemovesAccessAtOnceAsync(arranged, world);
        }

        [Fact]
        public async Task RegrantAfterRevokeRestoresAccessAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await ScenarioRegrantAfterRevokeRestoresAccessAsync(arranged, world);
        }

        [Fact]
        public async Task EachRoleKeepsItsOwnAccessAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await ScenarioEachRoleKeepsItsOwnAccessAsync(arranged, world);
        }

        [Fact]
        public async Task DeletedRoleLosesAccessWithoutErrorsAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await ScenarioDeletedRoleLosesAccessWithoutErrorsAsync(arranged, world);
        }

        [Fact]
        public async Task MovingAUserToAnotherRoleMovesTheirAccessAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await ScenarioMovingAUserToAnotherRoleMovesTheirAccessAsync(arranged, world);
        }

        [Fact]
        public async Task AnotherTenantsRoleNeverGrantsAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await ScenarioAnotherTenantsRoleNeverGrantsAsync(arranged, world);
        }

        [Fact]
        public async Task AUserWhoHoldsAnApiKeyKeepsAccessAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await AddApiKeyAsync(world.UserA);
            await GrantAsync(arranged.GrantName, arranged.ParentGuid, world.RoleAGuid);

            (await arranged.HasAccessAsync(world.UserA)).Should().BeTrue();
        }

        [Fact]
        public async Task OnlyAHolderOfALiveApiKeyIsMarkedAsHoldingOneAsync()
        {
            var world = await CreateWorldAsync();
            var (modelId, modelGuid) = await CreateModelAsync();
            await GrantAsync("EntityAnalysisModelRole", modelGuid, world.RoleAGuid);
            await GrantAsync("EntityAnalysisModelRole", modelGuid, world.RoleBGuid);
            await AddApiKeyAsync(world.UserA);

            await using var dbContext = Fx.GetDbContext();
            var users = (await new GetEntityAnalysisModelApiUsersQuery(dbContext).ExecuteAsync(modelId)).ToList();

            users.Single(w => w.Username == world.UserA).HoldsApiKey.Should().BeTrue();
            users.Single(w => w.Username == world.UserB).HoldsApiKey.Should().BeFalse();
        }

        [Fact]
        public async Task ADeactivatedUserHasNoAccessAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await GrantAsync(arranged.GrantName, arranged.ParentGuid, world.RoleAGuid);

            await using var dbContext = Fx.GetDbContext();
            await dbContext.UserRegistry.Where(u => u.Name == world.UserA).Set(u => u.Active, (byte)0)
                .UpdateAsync();

            (await arranged.HasAccessAsync(world.UserA)).Should().BeFalse();
        }

        [Fact]
        public async Task ADeletedUserHasNoAccessEvenWhileStillMarkedActiveAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await GrantAsync(arranged.GrantName, arranged.ParentGuid, world.RoleAGuid);

            await using var dbContext = Fx.GetDbContext();
            await dbContext.UserRegistry.Where(u => u.Name == world.UserA).Set(u => u.Deleted, (byte)1)
                .UpdateAsync();

            (await arranged.HasAccessAsync(world.UserA)).Should().BeFalse();
        }

        [Fact]
        public async Task ADeactivatedRoleGivesNoAccessWithoutAnApiKeyAsync()
        {
            var (world, arranged) = await ArrangeAsync();
            await AddApiKeyAsync(world.UserB);
            await GrantAsync(arranged.GrantName, arranged.ParentGuid, world.RoleAGuid);
            await GrantAsync(arranged.GrantName, arranged.ParentGuid, world.RoleBGuid);

            await using var dbContext = Fx.GetDbContext();
            await dbContext.RoleRegistry.Where(r => r.Guid == world.RoleAGuid || r.Guid == world.RoleBGuid)
                .Set(r => r.Active, (byte)0).UpdateAsync();

            (await arranged.HasAccessAsync(world.UserA)).Should().BeFalse("the role is not active");
            (await arranged.HasAccessAsync(world.UserB)).Should()
                .BeTrue("an API key holder is admitted as before");
        }
    }
}