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
using Jube.Data.Security;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Audit.Platform.Security
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class TokenValiditySessionStateAuditTests(DatabaseFixture fixture)
    {
        private static string Unique(string stem)
        {
            return $"ZzTest{stem}{Guid.NewGuid():N}";
        }

        [Fact]
        public async Task AnActiveUserIsNotBlockedAndHasNoCutOffAsync()
        {
            var name = Unique("Active");
            await AuditUsers.InsertAsync(fixture, name);
            await using var db = fixture.GetDbContext();

            var state = await TokenValidity.GetSessionStateAsync(db, name);

            state.Blocked.Should().BeFalse();
            state.ValidFromMilliseconds.Should().BeNull();
        }

        [Fact]
        public async Task APasswordLockedUserIsBlockedAsync()
        {
            var name = Unique("Locked");
            await AuditUsers.InsertAsync(fixture, name, passwordLocked: 1);
            await using var db = fixture.GetDbContext();

            (await TokenValidity.GetSessionStateAsync(db, name)).Blocked.Should().BeTrue();
        }

        [Fact]
        public async Task AnInactiveUserIsBlockedAsync()
        {
            var name = Unique("Inactive");
            await AuditUsers.InsertAsync(fixture, name, 0);
            await using var db = fixture.GetDbContext();

            (await TokenValidity.GetSessionStateAsync(db, name)).Blocked.Should().BeTrue();
        }

        [Fact]
        public async Task ASoftDeletedUserIsBlockedAsync()
        {
            var name = Unique("Deleted");
            await AuditUsers.InsertAsync(fixture, name, deleted: 1);
            await using var db = fixture.GetDbContext();

            (await TokenValidity.GetSessionStateAsync(db, name)).Blocked.Should().BeTrue();
        }

        [Fact]
        public async Task AnUnknownNameIsReportedAsNotBlockedWithNoCutOffAsMasterDidAsync()
        {
            await using var db = fixture.GetDbContext();

            var state = await TokenValidity.GetSessionStateAsync(db, Unique("Nobody"));

            state.Blocked.Should().BeFalse();
            state.ValidFromMilliseconds.Should().BeNull();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task ANullOrEmptyNameReturnsNoStateWithoutAQueryAsync(string? name)
        {
            await using var db = fixture.GetDbContext();

            var state = await TokenValidity.GetSessionStateAsync(db, name!);

            state.Should().Be((null, false));
        }

        [Fact]
        public async Task TheBatchLookupReturnsOnlyKnownNamesWithTheirBlockedStateAsync()
        {
            var active = Unique("BatchA");
            var locked = Unique("BatchL");
            await AuditUsers.InsertAsync(fixture, active);
            await AuditUsers.InsertAsync(fixture, locked, passwordLocked: 1);
            await using var db = fixture.GetDbContext();

            var states = await TokenValidity.GetSessionStatesAsync(db, [active, locked, Unique("BatchNobody")]);

            states.Should().HaveCount(2);
            states[active].Blocked.Should().BeFalse();
            states[locked].Blocked.Should().BeTrue();
        }
    }
}
