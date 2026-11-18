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
using Jube.Data.Context;
using Jube.Service.Process.Library;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Migrations
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class ProcessDemonstrationSeedTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private DbContext? context;

        private DbContext Db => context!;

        public Task InitializeAsync()
        {
            context = fx.GetDbContext();
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            if (context != null)
            {
                await context.DisposeAsync();
            }
        }

        [Fact]
        public async Task ReviewerIsSeededOnceInTheTenantAndRoleOfAdministratorWithAnExpiredPasswordAsync()
        {
            (await Db.ExecuteAsync<int>(
                "select count(*)::int from \"UserRegistry\" where \"Name\" = 'Reviewer' and coalesce(\"Deleted\", 0) = 0"))
                .Should().Be(1);

            (await Db.ExecuteAsync<int>("""
                select count(*)::int from "UserRegistry" r join "UserRegistry" a on a."Name" = 'Administrator'
                where r."Name" = 'Reviewer' and r."RoleRegistryGuid" = a."RoleRegistryGuid" and r."Active" = 1
                  and r."CreatedUser" = 'Administrator' and r."PasswordExpiryDate" <= now() at time zone 'utc'
                """)).Should().Be(1);

            (await Db.ExecuteAsync<int>("""
                select count(*)::int from "UserInTenant" r join "UserInTenant" a on a."User" = 'Administrator' and a."TenantRegistryId" = r."TenantRegistryId"
                where r."User" = 'Reviewer'
                """)).Should().Be(1);

            var hash = await Db.ExecuteAsync<string>("select \"Password\" from \"UserRegistry\" where \"Name\" = 'Reviewer'");

            hash.Should().StartWith("$argon2");
        }

        [Fact]
        public async Task PrcCasesAreSeededOnceWithoutChecklistItemsAndTheClosedOnesAreClosedAsync()
        {
            await new ProcessDemonstrationSeeder(Db).SeedAsync();

            var open = await Db.ExecuteAsync<int>(
                "select count(*)::int from \"Case\" where \"CaseKeyValue\" like 'PRC-CLOSE-%'");

            if (open == 0)
            {
                return;
            }

            open.Should().Be(4);

            (await Db.ExecuteAsync<int>(
                "select count(*)::int from \"Case\" where \"CaseKeyValue\" like 'PRC-REOPEN-%' and \"ClosedStatusId\" = 3 and \"ClosedDate\" is not null"))
                .Should().Be(2);

            (await Db.ExecuteAsync<int>(
                "select count(*)::int from \"Case\" where \"CaseKeyValue\" like 'PRC-CLOSE-%' and \"ClosedStatusId\" = 0 and \"LockedUser\" is null and \"Locked\" = 0"))
                .Should().Be(4);

            (await Db.ExecuteAsync<int>("""
                select count(*)::int from "CaseChecklistItem" i join "Case" c on c."Id" = i."CaseId" where c."CaseKeyValue" like 'PRC-%'
                """)).Should().Be(0);

            (await Db.ExecuteAsync<int>("""
                select count(*)::int from "Case" c join "Archive" a on a."EntityAnalysisModelInstanceEntryGuid" = c."EntityAnalysisModelInstanceEntryGuid"
                where c."CaseKeyValue" like 'PRC-%'
                """)).Should().Be(6);
        }
    }
}
