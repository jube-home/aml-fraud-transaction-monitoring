/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Exceptions.Repository.DefaultProvision;
using Jube.Service.Security;
using Jube.Test.Infrastructure;
using Jube.Service.Repository.DefaultProvision;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.DefaultTemplates.Role
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultRoleProvisionTests(DatabaseFixture fx)
    {
        private async Task<int> TemplateCountAsync()
        {
            var counts = await DefaultTemplateCatalogue.ListAsync<long>(fx.ConnectionString,
                "SELECT count(*) FROM \"DefaultRoleRegistry\" WHERE \"Deleted\" = 0");

            return (int)counts[0];
        }

        private async Task<int[]> TemplatePermissionsAsync(string key)
        {
            return
            [
                .. await DefaultTemplateCatalogue.ListAsync<int>(fx.ConnectionString,
                    """
                    SELECT p."PermissionSpecificationId" FROM "DefaultRoleRegistryPermission" p
                    JOIN "DefaultRoleRegistry" r ON r."Id" = p."DefaultRoleRegistryId" WHERE r."Key" = @key AND p."Deleted" = 0
                    ORDER BY 1
                    """, ("key", key))
            ];
        }

        [Fact]
        public async Task ProvisionCreatesEveryTemplateRoleWithItsMarkerAndPermissionSetAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);

            var outcome = await tenant.ProvisionAsync();

            outcome.GetProperty("copied").GetInt32().Should().Be(await TemplateCountAsync());
            var roles = await tenant.RolesAsync();
            roles.Should().HaveCount(await TemplateCountAsync());
            roles.Should().OnlyContain(o => o.DefaultTemplateGuid != null);
            (await tenant.PermissionsAsync((await tenant.RoleAsync("Process Analyst")).Id)).Should()
                .Equal(await TemplatePermissionsAsync("ProcessAnalyst"));
            (await tenant.PermissionsAsync((await tenant.RoleAsync("Case Supervisor")).Id)).Should()
                .Equal(await TemplatePermissionsAsync("CaseSupervisor"));
        }

        [Fact]
        public async Task TheAdministratorRoleHoldsEveryLivePermissionIncludingTheProvisionOnesAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await tenant.ProvisionAsync();

            var held = await tenant.PermissionsAsync((await tenant.RoleAsync("Administrator")).Id);

            held.Should().Contain([93, 94, 95, 96]);
            held.Should().NotContain([27, 41, 42, 43]);
        }

        [Fact]
        public async Task OnlyTheAdministratorRoleOfTheTenantHoldsAProvisionPermissionAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await tenant.ProvisionAsync();

            foreach (var role in (await tenant.RolesAsync()).Where(w => w.Name != "Administrator"))
            {
                (await tenant.PermissionsAsync(role.Id)).Should().NotContain([93, 94, 95, 96], role.Name);
            }
        }

        [Fact]
        public async Task ASameNamedRoleIsAdoptedByNameWithoutCaseKeepingItsGuidAndPermissionsAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            var own = await tenant.InsertRoleAsync("process analyst", 0, 1, 2);

            var outcome = await tenant.ProvisionAsync();

            outcome.GetProperty("kept").EnumerateArray().Select(s => s.GetString()).Should().Contain("process analyst");
            var adopted = await tenant.RoleAsync("Process Analyst");
            adopted.Guid.Should().Be(own.Guid);
            adopted.DefaultTemplateGuid.Should().NotBeNull();
            (await tenant.PermissionsAsync(own.Id)).Should().Equal(1, 2);
            (await tenant.RolesAsync()).Should().HaveCount(await TemplateCountAsync());
        }

        [Fact]
        public async Task ADuplicateSameNamedRoleIsReportedAsSkippedAndLeftAloneAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await tenant.InsertRoleAsync("Case Analyst", 0, 1);
            var second = await tenant.InsertRoleAsync("CASE ANALYST", 0, 2);

            var outcome = await tenant.ProvisionAsync();

            outcome.GetProperty("skipped").EnumerateArray().Select(s => s.GetString()).Should().Contain("CASE ANALYST");
            (await tenant.RolesAsync()).Single(s => s.Id == second.Id).DefaultTemplateGuid.Should().BeNull();
        }

        [Fact]
        public async Task TheProvisionedRolesAreTenantScopedAndAnotherTenantIsUntouchedAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            var other = await DefaultRoleScratchTenant.CreateAsync(fx);

            await tenant.ProvisionAsync();

            (await tenant.RolesAsync(other.TenantId)).Should().BeEmpty();
        }

        [Fact]
        public async Task TheCopyGuidIsTheDocumentedHashOfTenantGenerationAndTemplateAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await tenant.ProvisionAsync(3);

            var expected = await DefaultTemplateCatalogue.ListAsync<Guid>(fx.ConnectionString,
                """
                SELECT md5('jube-default:' || @tenant || ':3:' || "Guid")::uuid FROM "DefaultRoleRegistry" WHERE "Key" = 'FraudAnalyst'
                """, ("tenant", tenant.TenantId));

            (await tenant.RoleAsync("Fraud Analyst")).Guid.Should().Be(expected.Single());
        }

        [Fact]
        public async Task PreviewCountsPristineEditedAndMissingAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await tenant.ProvisionAsync();
            var analyst = await tenant.RoleAsync("Fraud Analyst");
            var officerId = (await tenant.RoleAsync("Sanctions Officer")).Id;
            await tenant.AddPermissionAsync(analyst.Id, 5);
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.RoleRegistry.Where(w => w.Id == officerId).Set(s => s.Deleted, (byte?)1).UpdateAsync();
            }

            var preview = await tenant.PreviewAsync();

            preview.GetProperty("edited").GetInt32().Should().Be(1);
            preview.GetProperty("missing").GetInt32().Should().Be(1);
            preview.GetProperty("pristine").GetInt32().Should().Be(await TemplateCountAsync() - 2);
            preview.GetProperty("editedNames").EnumerateArray().Select(s => s.GetString()).Should()
                .Equal("Fraud Analyst");
        }

        [Fact]
        public async Task ResetRestoresTheEditedPermissionSetInPlaceAndWritesVersionRowsAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await tenant.ProvisionAsync();
            var analyst = await tenant.RoleAsync("Fraud Analyst");
            await tenant.AddPermissionAsync(analyst.Id, 5);
            await tenant.RemovePermissionAsync(analyst.Id, 1);

            var outcome = await tenant.ResetAsync();

            outcome.GetProperty("replaced").GetInt32().Should().Be(1);
            (await tenant.RoleAsync("Fraud Analyst")).Id.Should().Be(analyst.Id);
            (await tenant.PermissionsAsync(analyst.Id)).Should().Equal(await TemplatePermissionsAsync("FraudAnalyst"));
            (await DefaultTemplateCatalogue.ListAsync<long>(fx.ConnectionString,
                "SELECT count(*) FROM \"RoleRegistryPermissionVersion\" WHERE \"RoleRegistryPermissionId\" IN (SELECT \"Id\" FROM \"RoleRegistryPermission\" WHERE \"RoleRegistryId\" = @id)",
                ("id", analyst.Id)))[0].Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task ResetPutsARenamedRoleBackToItsDefaultNameAndKeepsItsUsersAttachedAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await tenant.ProvisionAsync();
            var role = await tenant.RoleAsync("Compliance Officer");
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.RoleRegistry.Where(w => w.Id == role.Id).Set(s => s.Name, "Renamed By Me")
                    .UpdateAsync();
            }

            await tenant.ResetAsync();

            var after = (await tenant.RolesAsync()).Single(s => s.Id == role.Id);
            after.Name.Should().Be("Compliance Officer");
            after.Guid.Should().Be(role.Guid);
        }

        [Fact]
        public async Task ResetSkipsALockedRoleAndNeverTouchesARoleTheTenantCreatedAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await tenant.ProvisionAsync();
            var locked = await tenant.RoleAsync("Model Designer");
            await tenant.AddPermissionAsync(locked.Id, 1);
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.RoleRegistry.Where(w => w.Id == locked.Id).Set(s => s.Locked, (byte?)1).UpdateAsync();
            }

            var own = await tenant.InsertRoleAsync("Our Own Role", 0, 1, 2, 3);

            var outcome = await tenant.ResetAsync();

            outcome.GetProperty("skipped").EnumerateArray().Select(s => s.GetString()).Should()
                .Contain("Model Designer");
            (await tenant.PermissionsAsync(locked.Id)).Should().Contain(1);
            (await tenant.PermissionsAsync(own.Id)).Should().Equal(1, 2, 3);
        }

        [Fact]
        public async Task ResetRecreatesAMissingRoleUnderTheNewGenerationAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await tenant.ProvisionAsync();
            var gone = await tenant.RoleAsync("Platform Operator");
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.RoleRegistry.Where(w => w.Id == gone.Id).Set(s => s.Deleted, (byte?)1).UpdateAsync();
            }

            var outcome = await tenant.ResetAsync(2);

            outcome.GetProperty("copied").GetInt32().Should().Be(1);
            var back = await tenant.RoleAsync("Platform Operator");
            back.Id.Should().NotBe(gone.Id);
            back.Guid.Should().NotBe(gone.Guid);
        }

        [Fact]
        public async Task ResetAdoptsAnUnmarkedSameNamedRoleInsteadOfDuplicatingItAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await tenant.ProvisionAsync();
            var gone = await tenant.RoleAsync("Dashboard Viewer");
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.RoleRegistry.Where(w => w.Id == gone.Id).Set(s => s.Deleted, (byte?)1).UpdateAsync();
            }

            var mine = await tenant.InsertRoleAsync("dashboard viewer", 0, 28, 29);

            var outcome = await tenant.ResetAsync(2);

            outcome.GetProperty("kept").EnumerateArray().Select(s => s.GetString()).Should()
                .Contain("dashboard viewer");
            (await tenant.RolesAsync())
                .Count(c => c.Name.Equals("dashboard viewer", StringComparison.OrdinalIgnoreCase))
                .Should().Be(1);
            (await tenant.RolesAsync()).Single(s => s.Id == mine.Id).DefaultTemplateGuid.Should().NotBeNull();
        }

        [Fact]
        public async Task TheCarriedPermissionsExcludeTheRetiredOnesAndIncludeEveryProvisionOneAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var carried = await DefaultRoleProvisionGuard.CarriedPermissionsAsync(dbContext, CancellationToken.None);

            carried.Should().Contain([1, 28, 93, 94, 95, 96]);
            carried.Should().NotContain([27, 41, 42, 43]);
        }

        [Fact]
        public async Task AnOrdinaryUserWhoLacksPermissionsATemplateGrantsIsRefusedByTheGuardAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var validation =
                await PermissionValidation.CreateAsync(dbContext, fx.Seed.UserWithPermission, TestLog.NoOp);

            // ReSharper disable once AccessToDisposedClosure
            var act = () => DefaultRoleProvisionGuard.EnsureAsync(dbContext, 1, validation, CancellationToken.None);

            await act.Should().ThrowAsync<ForbiddenException>();
        }

        [Fact]
        public async Task TheLandlordPassesTheGuardWithoutHoldingEveryPermissionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var validation = await PermissionValidation.CreateAsync(dbContext, fx.Seed.LandlordUser, TestLog.NoOp);

            // ReSharper disable once AccessToDisposedClosure
            var act = () => DefaultRoleProvisionGuard.EnsureAsync(dbContext, 1, validation, CancellationToken.None);

            await act.Should().NotThrowAsync();
        }
    }
}