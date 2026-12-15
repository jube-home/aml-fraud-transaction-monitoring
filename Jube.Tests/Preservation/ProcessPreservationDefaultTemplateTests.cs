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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessPreservationDefaultTemplateTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly Guid templateGuid = new("5f0c7e0a-3b2d-4a57-9d41-0d1e6f2a9c11");
        private readonly PreservationHarness harness = new(fx);
        private readonly List<int> tenantIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await ProcessPreservationSeed.CleanAsync(dbContext, tenantIds);
        }

        [Fact]
        public async Task TheDefaultTemplateMarkerOfAProcessTravelsThroughAnExportAndAnImportAsync()
        {
            var source = await ProcessPreservationSeed.SeedAsync(fx, harness, "DtS");
            tenantIds.Add(source.Tenant.Id);
            var target = await harness.CreateTenantAsync("DtT");
            tenantIds.Add(target.Id);

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.ProcessDefinition
                    .Where(w => w.TenantRegistryId == source.Tenant.Id &&
                                w.DefinitionKey == ProcessPreservationSeed.ReviewKey)
                    .Set(s => s.DefaultTemplateGuid, templateGuid)
                    .UpdateAsync();
            }

            var bytes = await harness.ExportAsync(source.Tenant, PreservationHarness.ExportOptionsFor());
            await harness.ImportAsync(target, bytes);

            await using var verify = fx.GetDbContext();

            var imported = await verify.ProcessDefinition
                .Where(w => w.TenantRegistryId == target.Id && w.Deleted == 0).ToListAsync();

            imported.Single(s => s.DefinitionKey == ProcessPreservationSeed.ReviewKey).DefaultTemplateGuid.Should()
                .Be(templateGuid);
            imported.Where(w => w.DefinitionKey != ProcessPreservationSeed.ReviewKey)
                .Select(s => s.DefaultTemplateGuid).Should().OnlyContain(c => c == null);
        }
    }
}