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

using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.DefaultTemplates.Provision
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultProvisionPermissionSeedTests(DatabaseFixture fx)
    {
        private static readonly Dictionary<int, string> expected = new()
        {
            [93] = "Provision Default Visualisations",
            [94] = "Provision Default Processes",
            [95] = "Provision Default Security Roles",
            [96] = "Provision Default Working Calendar"
        };

        [Fact]
        public async Task TheFourPermissionsExistWithTheNamesOfThePlanAsync()
        {
            foreach (var (id, name) in expected)
            {
                var names = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                    "SELECT \"Name\" FROM \"PermissionSpecification\" WHERE \"Id\" = @id", ("id", id));

                names.Should().Equal(name);
            }
        }

        [Fact]
        public async Task EachPermissionIsGrantedOnlyToRolesNamedAdministratorAndOncePerRoleAsync()
        {
            foreach (var id in expected.Keys)
            {
                var strangers = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                    """
                    SELECT r."Name" FROM "RoleRegistryPermission" p JOIN "RoleRegistry" r ON r."Id" = p."RoleRegistryId"
                    WHERE p."PermissionSpecificationId" = @id AND coalesce(p."Deleted", 0) = 0
                      AND r."Name" <> 'Administrator' AND r."Name" NOT LIKE @prefix
                    """, ("id", id), ("prefix", DatabaseFixture.Prefix + "%"));

                var duplicates = await DefaultTemplateCatalogue.ListAsync<long>(fx.ConnectionString,
                    """
                    SELECT count(*) FROM "RoleRegistryPermission" p
                    WHERE p."PermissionSpecificationId" = @id AND coalesce(p."Deleted", 0) = 0
                    GROUP BY p."RoleRegistryId" HAVING count(*) > 1
                    """, ("id", id));

                strangers.Should().BeEmpty($"permission {id} must be closed by default");
                duplicates.Should().BeEmpty();
            }
        }

        [Fact]
        public async Task EveryAdministratorRoleHoldsEachPermissionAsync()
        {
            foreach (var id in expected.Keys)
            {
                var without = await DefaultTemplateCatalogue.ListAsync<int>(fx.ConnectionString,
                    """
                    SELECT r."Id" FROM "RoleRegistry" r
                    WHERE r."Name" = 'Administrator' AND coalesce(r."Deleted", 0) = 0
                      AND NOT EXISTS (SELECT 1 FROM "RoleRegistryPermission" p
                                      WHERE p."RoleRegistryId" = r."Id" AND p."PermissionSpecificationId" = @id
                                        AND coalesce(p."Deleted", 0) = 0)
                    """, ("id", id));

                without.Should().BeEmpty();
            }
        }

        [Fact]
        public async Task ThePermissionNumbersCollideWithNothingElseInThePermissionTableAsync()
        {
            var ids = await DefaultTemplateCatalogue.ListAsync<int>(fx.ConnectionString,
                "SELECT \"Id\" FROM \"PermissionSpecification\" WHERE \"Id\" > 92 ORDER BY \"Id\"");

            ids.Should().Equal(93, 94, 95, 96, 97);
        }
    }
}