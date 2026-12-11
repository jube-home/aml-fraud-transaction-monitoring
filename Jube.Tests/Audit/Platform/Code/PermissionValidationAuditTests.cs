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
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;
using AppPermissionValidation = Jube.App.Code.PermissionValidation;

namespace Jube.Test.Audit.Platform.Code
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PermissionValidationAuditTests(DatabaseFixture fixture)
    {
        [Fact]
        public async Task ValidateIsAnyOfAndAnEmptyRequestMatchesNothingAsync()
        {
            var role = await AuditRoles.InsertAsync(fixture, [1, 44]);
            await using var db = fixture.GetDbContext();

            var validation = new AppPermissionValidation(db, role.UserName, TestLog.NoOp);

            validation.Validate([44]).Should().BeTrue();
            validation.Validate([7, 44]).Should().BeTrue();
            validation.Validate([7]).Should().BeFalse();
            validation.Validate([]).Should().BeFalse();
            validation.Landlord.Should().BeFalse();
        }

        [Fact]
        public async Task ALandlordPassesEveryRequestThatNamesAtLeastOneSpecificationAsync()
        {
            await using var db = fixture.GetDbContext();

            var validation = new AppPermissionValidation(db, fixture.Seed.LandlordUser, TestLog.NoOp);

            validation.Landlord.Should().BeTrue();
            validation.Validate([7]).Should().BeTrue();
        }
    }
}
