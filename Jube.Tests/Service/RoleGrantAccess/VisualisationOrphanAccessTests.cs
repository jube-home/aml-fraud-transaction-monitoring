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
using Jube.Data.Repository;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Service.RoleGrantAccess
{
    public sealed class VisualisationOrphanAccessTests(DatabaseFixture fx) : RoleGrantAccessBase(fx)
    {
        private async Task<VisualisationOrphanArrangement> ArrangeAsync(RoleGrantWorld world)
        {
            var (registryId, registryGuid) = await CreateRegistryAsync(world.TenantRegistryId);

            await using var db = Fx.GetDbContext();

            var tiles = new int[3];
            var parameters = new int[3];

            for (var i = 0; i < 3; i++)
            {
                tiles[i] = await db.InsertWithInt32IdentityAsync(new Data.Poco.VisualisationRegistryDatasource
                {
                    Name = $"{DatabaseFixture.Prefix}ORT{i}{Guid.NewGuid():N}"[..40], Guid = Guid.NewGuid(),
                    VisualisationRegistryId = registryId, Active = (byte)(i < 2 ? 1 : 0), Locked = 0, Deleted = 0,
                    Version = 1, CreatedUser = Fx.Seed.UserWithPermission, CreatedDate = DateTime.UtcNow
                });

                parameters[i] = await db.InsertWithInt32IdentityAsync(new Data.Poco.VisualisationRegistryParameter
                {
                    Name = $"{DatabaseFixture.Prefix}ORP{i}{Guid.NewGuid():N}"[..40], Guid = Guid.NewGuid(),
                    VisualisationRegistryId = registryId, Active = (byte)(i < 2 ? 1 : 0), Locked = 0, Deleted = 0,
                    Version = 1, CreatedUser = Fx.Seed.UserWithPermission, CreatedDate = DateTime.UtcNow
                });
            }

            return new VisualisationOrphanArrangement(registryId, registryGuid, tiles, parameters);
        }

        private async Task<VisualisationSight> SightAsync(string userName, VisualisationOrphanArrangement arranged)
        {
            await using var db = Fx.GetDbContext();

            var registries = new VisualisationRegistryRepository(db, userName);
            var datasources = new VisualisationRegistryDatasourceRepository(db, userName);
            var parameterRepository = new VisualisationRegistryParameterRepository(db, userName);

            var byGuid = await registries.GetByGuidActiveOnlyAsync(arranged.RegistryGuid) != null;
            var directory = (await registries.GetByDirectoryActiveOrderByIdDescAsync())
                .Any(w => w.Guid == arranged.RegistryGuid);
            var tileList = (await datasources.GetByVisualisationRegistryIdActiveOnlyAsync(arranged.RegistryId))
                .Select(s => s.Id).OrderBy(o => o).ToArray();
            var tileById = new int[arranged.Tiles.Length];

            for (var i = 0; i < arranged.Tiles.Length; i++)
            {
                tileById[i] = await datasources.GetByIdActiveOnlyAsync(arranged.Tiles[i]) == null
                    ? 0
                    : arranged.Tiles[i];
            }

            var parameterList =
                (await parameterRepository.GetByVisualisationRegistryIdActiveOnlyAsync(arranged.RegistryId))
                .Select(s => s.Id).OrderBy(o => o).ToArray();

            return new VisualisationSight(byGuid, directory, tileList, [.. tileById.Where(w => w != 0)], parameterList);
        }

        private static void ShouldSeeEverythingActive(VisualisationSight sight, VisualisationOrphanArrangement arranged,
            string because)
        {
            sight.ByGuid.Should().BeTrue(because);
            sight.Directory.Should().BeTrue(because);
            sight.TileList.Should().Equal(arranged.Tiles.Take(2), because);
            sight.TileById.Should().Equal(arranged.Tiles.Take(2), because);
            sight.ParameterList.Should().Equal(arranged.Parameters.Take(2), because);
        }

        private static void ShouldSeeNothing(VisualisationSight sight, string because)
        {
            sight.ByGuid.Should().BeFalse(because);
            sight.Directory.Should().BeFalse(because);
            sight.TileList.Should().BeEmpty(because);
            sight.TileById.Should().BeEmpty(because);
            sight.ParameterList.Should().BeEmpty(because);
        }

        [Fact]
        public async Task AGrantOnTheVisualisationAloneShowsEveryActiveTileAndParameterToThatRoleOnlyAsync()
        {
            var world = await CreateWorldAsync();
            var arranged = await ArrangeAsync(world);
            await GrantAsync("VisualisationRegistryRole", arranged.RegistryGuid, world.RoleAGuid);

            ShouldSeeEverythingActive(await SightAsync(world.UserA, arranged), arranged,
                "the role holds a grant on the visualisation, and tiles and parameters carry none of their own");
            ShouldSeeNothing(await SightAsync(world.UserB, arranged), "the role holds no grant on the visualisation");
            ShouldSeeNothing(await SightAsync(world.TenantBUser, arranged), "another tenant never sees it");
        }

        [Fact]
        public async Task AVisualisationWithNoGrantsIsHiddenFromAnOrdinaryUserAndShownToALandlordAsync()
        {
            var world = await CreateWorldAsync();
            var arranged = await ArrangeAsync(world);
            var landlord = await CreateLandlordInTenantAsync(world.TenantRegistryId);

            ShouldSeeNothing(await SightAsync(world.UserA, arranged), "an orphan is visible to nobody");
            ShouldSeeEverythingActive(await SightAsync(landlord, arranged), arranged,
                "a landlord sees an orphan so that a role can be granted to it");
        }

        [Fact]
        public async Task AVisualisationWhoseOnlyGrantIsDeletedIsAnOrphanAsync()
        {
            var world = await CreateWorldAsync();
            var arranged = await ArrangeAsync(world);
            var landlord = await CreateLandlordInTenantAsync(world.TenantRegistryId);
            var grantId = await GrantAsync("VisualisationRegistryRole", arranged.RegistryGuid, world.RoleAGuid);
            await RevokeAsync("VisualisationRegistryRole", grantId);

            ShouldSeeNothing(await SightAsync(world.UserA, arranged), "the only grant is deleted");
            ShouldSeeEverythingActive(await SightAsync(landlord, arranged), arranged, "the visualisation is an orphan");
        }

        [Fact]
        public async Task AVisualisationGrantedOnlyToDeletedRolesIsAnOrphanAsync()
        {
            var world = await CreateWorldAsync();
            var arranged = await ArrangeAsync(world);
            var landlord = await CreateLandlordInTenantAsync(world.TenantRegistryId);
            await GrantAsync("VisualisationRegistryRole", arranged.RegistryGuid, world.RoleAGuid);
            await DeleteRoleThroughServiceAsync(world.RoleAId);

            ShouldSeeNothing(await SightAsync(world.UserA, arranged), "the granted role is deleted");
            ShouldSeeNothing(await SightAsync(world.UserB, arranged), "role B was never granted");
            ShouldSeeEverythingActive(await SightAsync(landlord, arranged), arranged,
                "a grant to a deleted role is not a live grant");
        }

        [Fact]
        public async Task AVisualisationGrantedOnlyToRolesThatDoNotExistIsAnOrphanAsync()
        {
            var world = await CreateWorldAsync();
            var arranged = await ArrangeAsync(world);
            var landlord = await CreateLandlordInTenantAsync(world.TenantRegistryId);
            await ForgeGrantAsync("VisualisationRegistryRole", arranged.RegistryGuid, Guid.NewGuid());

            ShouldSeeNothing(await SightAsync(world.UserA, arranged), "no live grant names the user's role");
            ShouldSeeEverythingActive(await SightAsync(landlord, arranged), arranged,
                "a grant to a role that does not exist is not a live grant");
        }

        [Fact]
        public async Task AVisualisationGrantedOnlyToAnotherTenantsRoleIsAnOrphanAsync()
        {
            var world = await CreateWorldAsync();
            var arranged = await ArrangeAsync(world);
            var landlord = await CreateLandlordInTenantAsync(world.TenantRegistryId);
            await ForgeGrantAsync("VisualisationRegistryRole", arranged.RegistryGuid, world.TenantBRoleGuid);

            ShouldSeeNothing(await SightAsync(world.UserA, arranged), "the grant names another tenant's role");
            ShouldSeeEverythingActive(await SightAsync(landlord, arranged), arranged,
                "a grant to another tenant's role is not a live grant");
        }

        [Fact]
        public async Task AVisualisationWithOneLiveGrantIsHiddenFromALandlordWhoLacksThatRoleAsync()
        {
            var world = await CreateWorldAsync();
            var arranged = await ArrangeAsync(world);
            var landlord = await CreateLandlordInTenantAsync(world.TenantRegistryId);
            await GrantAsync("VisualisationRegistryRole", arranged.RegistryGuid, world.RoleAGuid);

            ShouldSeeNothing(await SightAsync(landlord, arranged),
                "being a landlord opens only an orphan, never a visualisation another role holds");
            ShouldSeeEverythingActive(await SightAsync(world.UserA, arranged), arranged, "role A holds the grant");
        }
    }
}