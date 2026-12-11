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
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Security.PenTest;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Audit.Platform.Endpoints
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ChangePasswordCrossSiteAuditTests(DatabaseFixture fixture)
    {
        private const string Body = "{\"CurrentPassword\":\"ZzTestWrong1!\",\"NewPassword\":\"Abcdefgh1!xy\"}";

        private async Task<string?> HashAsync()
        {
            await using var db = fixture.GetDbContext();

            return (await db.UserRegistry.FirstAsync(f => f.Name == fixture.Seed.UserWithPermission)).Password;
        }

        [Fact]
        public async Task ACookieSessionPostWithNoOriginEvidenceOrAForeignOriginIsForbiddenAndChangesNothingAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);
            var before = await HashAsync();

            var none = await host.As(PenTestUser.WithPermission).WithoutOriginEvidence()
                .PostJsonAsync("/api/Authentication/ChangePassword", Body);
            var foreign = await host.As(PenTestUser.WithPermission).WithoutOriginEvidence()
                .PostJsonAsync("/api/Authentication/ChangePassword", Body, ("Origin", "https://evil.test"));

            none.Status.Should().Be(403);
            foreign.Status.Should().Be(403);
            (await HashAsync()).Should().Be(before);
        }
    }
}
