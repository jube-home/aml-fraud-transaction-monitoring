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
using Jube.Data.Security;
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "Service")]
    [Collection(MasterUpgradeCollection.Name)]
    public sealed class UpgradeKeepsSignInDataAuditTests(MasterUpgradeFixture fixture)
    {
        [Fact]
        public async Task ThePasswordHashIsByteIdenticalAndStillVerifiesAsync()
        {
            var stored = await fixture.Database.ScalarAsync<string>(
                $"select \"Password\" from \"UserRegistry\" where \"Name\" = '{MasterUpgradeFixture.UserName}'");

            stored.Should().Be(fixture.PasswordHash);
            HashPassword.Verify(stored!, MasterUpgradeFixture.Password, MasterUpgradeFixture.HashKey).Should().BeTrue();
        }

        [Fact]
        public async Task TheUserIsNotLockedAndKeepsItsTwoRolePermissionsAsync()
        {
            var db = fixture.Database;

            (await db.ScalarAsync<int>(
                    $"select \"PasswordLocked\" from \"UserRegistry\" where \"Name\" = '{MasterUpgradeFixture.UserName}'"))
                .Should().Be(0);

            (await db.ScalarAsync<int>($"""
                                        select count(*) from "RoleRegistryPermission" p
                                        join "RoleRegistry" r on r."Id" = p."RoleRegistryId"
                                        join "UserRegistry" u on u."RoleRegistryGuid" = r."Guid"
                                        where u."Name" = '{MasterUpgradeFixture.UserName}' and coalesce(p."Deleted", 0) = 0
                                        """)).Should().Be(2);
        }

        [Fact]
        public async Task TheApiKeyRowIsLiveWithTheSameHashAsync()
        {
            (await fixture.Database.ScalarAsync<int>($"""
                                                      select count(*) from "UserRegistryApiKey"
                                                      where "ApiKey" = '{MasterUpgradeFixture.ApiKeyHash}' and coalesce("Deleted", 0) = 0
                                                      """)).Should().Be(1);
        }
    }
}