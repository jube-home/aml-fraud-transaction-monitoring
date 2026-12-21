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
    public sealed class PreservationRoundTripAuditTests(DatabaseFixture fixture)
    {
        private readonly PreservationHarness harness = new(fixture);

        [Fact]
        public async Task AModelExportedFromOneTenantIsImportedIntoAnotherWithTheSameNameAndANewIdAndGuidAsync()
        {
            var source = await harness.CreateTenantAsync("AuditRtS");
            var target = await harness.CreateTenantAsync("AuditRtT");
            var sourceModelId = await harness.CreateModelAsync(source, "AuditRt");

            await using var before = fixture.GetDbContext();
            var original = await before.EntityAnalysisModel.FirstAsync(f => f.Id == sourceModelId);

            var bytes = await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(advancedAnalytics: false));
            await harness.ImportAsync(target, bytes);

            await using var db = fixture.GetDbContext();
            var imported = await db.EntityAnalysisModel
                .Where(w => w.TenantRegistryId == target.Id && w.Name == original.Name)
                .ToListAsync();

            imported.Should().ContainSingle();
            imported[0].Id.Should().NotBe(sourceModelId);
            imported[0].Guid.Should().NotBe(original.Guid, "the import rekeys a guid already present in the database");

            var stillThere = await db.EntityAnalysisModel
                .Where(w => w.TenantRegistryId == source.Id && w.Name == original.Name)
                .CountAsync();
            stillThere.Should().Be(1);
        }
    }
}