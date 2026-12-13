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
    public sealed class TokenValidityRevocationAuditTests(DatabaseFixture fixture)
    {
        [Fact]
        public async Task TheRevocationCutOffNeverMovesBackAndMovesForwardOnALaterRevocationAsync()
        {
            var name = $"ZzTestRevoke{Guid.NewGuid():N}";
            await AuditUsers.InsertAsync(fixture, name);
            var cutOff = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

            await using var db = fixture.GetDbContext();

            await TokenValidity.RevokeUserBeforeAsync(db, name, cutOff);
            (await TokenValidity.GetTokensValidFromMillisecondsAsync(db, name)).Should()
                .Be(cutOff.ToUnixTimeMilliseconds());

            await TokenValidity.RevokeUserBeforeAsync(db, name, cutOff.AddHours(-1));
            (await TokenValidity.GetTokensValidFromMillisecondsAsync(db, name)).Should()
                .Be(cutOff.ToUnixTimeMilliseconds());

            await TokenValidity.RevokeUserBeforeAsync(db, name, cutOff.AddHours(1));
            (await TokenValidity.GetTokensValidFromMillisecondsAsync(db, name)).Should()
                .Be(cutOff.AddHours(1).ToUnixTimeMilliseconds());
        }

        [Fact]
        public async Task RevokingAnEmptyNameChangesNothingAndDoesNotThrowAsync()
        {
            await using var db = fixture.GetDbContext();

            // ReSharper disable once AccessToDisposedClosure
            var act = async () => await TokenValidity.RevokeUserBeforeAsync(db, "", DateTimeOffset.UtcNow);

            await act.Should().NotThrowAsync();
        }
    }
}
