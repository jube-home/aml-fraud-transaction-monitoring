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
using Jube.Data.Poco;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class TokenNamePreservationTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly PreservationHarness harness = new(fx);
        private readonly List<int> tenantIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var modelIds = await dbContext.EntityAnalysisModel
                .Where(w => tenantIds.Contains(w.TenantRegistryId ?? 0)).Select(s => s.Id).ToListAsync();

            await dbContext.EntityAnalysisModelTag.Where(w => modelIds.Contains(w.EntityAnalysisModelId ?? 0))
                .DeleteAsync();

            await dbContext.EntityAnalysisModelInlineFunction
                .Where(w => modelIds.Contains(w.EntityAnalysisModelId ?? 0)).DeleteAsync();
        }

        private async Task<PreservationTenant> TenantAsync(string label)
        {
            var tenant = await harness.CreateTenantAsync(label);
            tenantIds.Add(tenant.Id);

            return tenant;
        }

        [Fact]
        public async Task NamesSavedBeforeVersionTwoArriveAsTheirTokensOnImportAsync()
        {
            var source = await TenantAsync("TkS");
            var target = await TenantAsync("TkT");
            var modelId = await harness.CreateModelAsync(source, "Tk");

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.InsertAsync(new EntityAnalysisModelTag
                {
                    EntityAnalysisModelId = modelId,
                    Name = "Reviewed by compliance",
                    Guid = Guid.NewGuid(),
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = source.UserName
                });

                await dbContext.InsertAsync(new EntityAnalysisModelInlineFunction
                {
                    EntityAnalysisModelId = modelId,
                    Name = "Country-code.v1",
                    FunctionScript = "Return 1",
                    ReturnDataTypeId = 1,
                    Guid = Guid.NewGuid(),
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = source.UserName
                });

                await dbContext.InsertAsync(new EntityAnalysisModelGraphRecall
                {
                    EntityAnalysisModelId = modelId,
                    Name = "Pay ee",
                    RequestXPathName = "To Account Id",
                    CounterpartName = "Pay-er",
                    ResponsePayload = 0,
                    ReportTable = 1,
                    Guid = Guid.NewGuid(),
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = source.UserName
                });

                await dbContext.InsertAsync(new EntityAnalysisModelSvirfd
                {
                    EntityAnalysisModelId = modelId,
                    Name = "Customer device",
                    RequestXPathName = "Ip",
                    Narrative = 0,
                    ResponsePayload = 0,
                    ReportTable = 1,
                    Guid = Guid.NewGuid(),
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = source.UserName
                });

                await dbContext.InsertAsync(new EntityAnalysisModelActivationRule
                {
                    EntityAnalysisModelId = modelId,
                    Name = "HighValue",
                    OverrideKey = "Account Id",
                    CaseKey = "Account-Id",
                    ResponseElevationKey = "Account.Id",
                    Guid = Guid.NewGuid(),
                    Active = 1,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = source.UserName
                });
            }

            await harness.ImportAsync(target,
                await harness.ExportAsync(source, PreservationHarness.ExportOptionsFor()));

            await using var check = fx.GetDbContext();

            var importedModelId = await check.EntityAnalysisModel
                .Where(w => w.TenantRegistryId == target.Id && (w.Deleted ?? 0) == 0).Select(s => s.Id)
                .SingleAsync();

            (await check.EntityAnalysisModelTag.Where(w => w.EntityAnalysisModelId == importedModelId)
                .Select(s => s.Name).SingleAsync()).Should().Be("Reviewed_by_compliance");

            (await check.EntityAnalysisModelInlineFunction.Where(w => w.EntityAnalysisModelId == importedModelId)
                .Select(s => s.Name).SingleAsync()).Should().Be("Country_code_v1");

            var recall = await check.EntityAnalysisModelGraphRecall
                .Where(w => w.EntityAnalysisModelId == importedModelId).SingleAsync();

            recall.Name.Should().Be("Pay_ee");
            recall.RequestXPathName.Should().Be("To_Account_Id");
            recall.CounterpartName.Should().Be("Pay_er");

            (await check.EntityAnalysisModelSvirfd.Where(w => w.EntityAnalysisModelId == importedModelId)
                .Select(s => s.Name).SingleAsync()).Should().Be("Customer_device");

            var rule = await check.EntityAnalysisModelActivationRule
                .Where(w => w.EntityAnalysisModelId == importedModelId).SingleAsync();

            rule.OverrideKey.Should().Be("Account_Id");
            rule.CaseKey.Should().Be("Account_Id");
            rule.ResponseElevationKey.Should().Be("Account_Id");
        }
    }
}
