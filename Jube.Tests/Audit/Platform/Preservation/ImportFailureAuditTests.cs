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
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Preservation;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Audit.Platform.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ImportFailureAuditTests(DatabaseFixture fixture)
    {
        private readonly PreservationHarness harness = new(fixture);

        [Fact]
        public async Task ACorruptedPackageIsRefusedAndTheTenantKeepsEveryRowItHadAsync()
        {
            var source = await harness.CreateTenantAsync("AuditIfS");
            var target = await harness.CreateTenantAsync("AuditIfT");
            await harness.CreateModelAsync(source, "AuditIf");
            await harness.CreateModelAsync(target, "AuditIfKeep");

            var bytes = await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(advancedAnalytics: false));
            bytes[^20] ^= 0x01;

            await using var before = fixture.GetDbContext();
            var modelsBefore = await before.EntityAnalysisModel.Where(w => w.TenantRegistryId == target.Id)
                .Select(s => s.Name).ToListAsync();
            var rolesBefore = await before.RoleRegistry.CountAsync(w => w.TenantRegistryId == target.Id);

            var act = () => harness.ImportAsync(target, bytes);

            await act.Should().ThrowAsync<Exception>();

            await using var after = fixture.GetDbContext();
            (await after.EntityAnalysisModel.Where(w => w.TenantRegistryId == target.Id).Select(s => s.Name)
                    .ToListAsync())
                .Should().BeEquivalentTo(modelsBefore);
            (await after.RoleRegistry.CountAsync(w => w.TenantRegistryId == target.Id)).Should().Be(rolesBefore);
        }
    }
}