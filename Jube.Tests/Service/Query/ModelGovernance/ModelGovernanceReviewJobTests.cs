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
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Service.Query.ModelGovernance;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Query.ModelGovernance
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelGovernanceReviewJobTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly List<int> models = [];
        private readonly List<Guid> guids = [];
        private readonly DateTime now = new(2031, 3, 4, 12, 0, 0, DateTimeKind.Unspecified);
        private int tenant;

        private string DedupeKey => $"model-governance-review:{tenant}:{now:yyyyMMdd}";

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            tenant = await dbContext.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId).FirstAsync();
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.UserNotification.Where(w => w.DedupeKey == DedupeKey).DeleteAsync();
            await dbContext.ModelGovernanceRecord.Where(w => guids.Contains(w.ModelGuid)).DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(w => models.Contains(w.Id)).DeleteAsync();
        }

        private async Task OverdueModelAsync(string owner)
        {
            await using var dbContext = fx.GetDbContext();
            var guid = Guid.NewGuid();
            models.Add(await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}Review{guid:N}"[..40], Guid = guid, Active = 1, Locked = 0,
                Deleted = 0, TenantRegistryId = tenant
            }));
            guids.Add(guid);
            await dbContext.InsertAsync(new ModelGovernanceRecord
            {
                TenantRegistryId = tenant, KindId = (short)ModelGovernanceKind.EntityAnalysisModel, ModelGuid = guid,
                Version = 1, OwnerUser = owner, IntendedPurpose = "p", RiskTierId = 1, HumanOversight = "h",
                NextReviewDate = now.AddDays(-1), CreatedUser = fx.Seed.UserWithPermission, CreatedDate = now
            });
        }

        [Fact]
        public async Task TheOwnerIsToldOfTheirModelsAndEveryHolderOfThoseWithoutAnOwnerAsync()
        {
            await OverdueModelAsync(fx.Seed.UserWithPermission);
            await OverdueModelAsync($"{DatabaseFixture.Prefix}Removed");

            await using var dbContext = fx.GetDbContext();
            await ModelGovernanceReviewJob.RunOnceAsync(dbContext, now);

            var counts = (await dbContext.UserNotification.Where(w => w.DedupeKey == DedupeKey).ToListAsync())
                .ToDictionary(n => n.RecipientUser,
                    n => JsonDocument.Parse(n.ArgumentsJson).RootElement.GetProperty("count").GetInt32());

            counts[fx.Seed.UserWithPermission].Should().Be(2);
            counts[fx.Seed.UserWithPermissionNoApproval].Should().Be(1);
        }
    }
}
