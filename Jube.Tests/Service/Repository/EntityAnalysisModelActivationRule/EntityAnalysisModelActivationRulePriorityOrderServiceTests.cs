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
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Service.Repository.CaseNote;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Repository.EntityAnalysisModelActivationRule
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityAnalysisModelActivationRulePriorityOrderServiceTests(DatabaseFixture fx)
    {
        private static string Name(string letter)
        {
            var name = $"{DatabaseFixture.Prefix}{letter}{Guid.NewGuid():N}";

            return name[..Math.Min(name.Length, 40)];
        }

        private static async Task<List<int>> InsertApprovedAsync(DatabaseFixture fx, CaseNoteSeed seed,
            params (string Name, double Priority, byte Notification)[] rules)
        {
            await using var db = fx.GetDbContext();

            var tenantId = await db.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId).FirstAsync().ConfigureAwait(false);

            var repository = new EntityAnalysisModelActivationRuleRepository(db, fx.Seed.UserWithPermission);
            var ids = new List<int>();

            foreach (var (name, priority, notification) in rules)
            {
                var rule = await repository.InsertAsync(new Data.Poco.EntityAnalysisModelActivationRule
                {
                    EntityAnalysisModelId = seed.ModelId, Name = name, Active = 1, Locked = 0, Deleted = 0,
                    Priority = priority, EnableResponseElevation = 1, ResponseElevation = 1, EnableCaseWorkflow = 1,
                    CaseWorkflowGuid = seed.CaseWorkflowGuid, CaseWorkflowStatusGuid = seed.CaseWorkflowStatusGuid,
                    EnableNotification = notification
                }).ConfigureAwait(false);

                await db.InsertAsync(new Data.Poco.EntityApproval
                {
                    TenantRegistryId = tenantId,
                    EntityApprovalKindId = (int)EntityApprovalKind.EntityAnalysisModelActivationRule,
                    EntityId = rule.Id, EntityVersion = rule.Version, StateId = (int)EntityApprovalState.Approved,
                    CreatedUser = fx.Seed.UserWithPermission, CreatedDate = DateTime.UtcNow
                }).ConfigureAwait(false);

                ids.Add(rule.Id);
            }

            return ids;
        }

        private static async Task RemoveAsync(DatabaseFixture fx, List<int> ids)
        {
            await using var db = fx.GetDbContext();

            await db.EntityApproval.Where(w => ids.Contains(w.EntityId ?? 0)
                                               && w.EntityApprovalKindId ==
                                               (int)EntityApprovalKind.EntityAnalysisModelActivationRule)
                .DeleteAsync().ConfigureAwait(false);
            await db.GetTable<EntityAnalysisModelActivationRuleVersion>()
                .Where(w => ids.Contains(w.EntityAnalysisModelActivationRuleId ?? 0)).DeleteAsync()
                .ConfigureAwait(false);
            await db.GetTable<Data.Poco.EntityAnalysisModelActivationRule>().Where(w => ids.Contains(w.Id))
                .DeleteAsync().ConfigureAwait(false);
        }

        private async Task<List<string>> ApprovedNamesAsync(CaseNoteSeed seed)
        {
            await using var db = fx.GetDbContext();

            return
            [
                .. (await new EntityAnalysisModelActivationRuleRepository(db, fx.Seed.UserWithPermission)
                    .GetApprovedByEntityAnalysisModelIdInPriorityOrderAsync(seed.ModelId).ConfigureAwait(false))
                .Select(s => s.Name)
            ];
        }

        [Fact]
        public async Task DistinctPrioritiesAreReturnedLowestFirstWhateverTheInsertionOrderAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var (third, first, second) = (Name("C"), Name("A"), Name("B"));
            var ids = await InsertApprovedAsync(fx, seed, (third, 3, 0), (first, 1, 0), (second, 2, 0));

            try
            {
                (await ApprovedNamesAsync(seed)).Should().Equal(first, second, third);
            }
            finally
            {
                await RemoveAsync(fx, ids);
            }
        }

        [Fact]
        public async Task ARuleThatNotifiesComesBeforeOneThatDoesNotWhenEverythingElseIsEqualAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var (quiet, notifying) = (Name("A"), Name("Z"));
            var ids = await InsertApprovedAsync(fx, seed, (quiet, 0, 0), (notifying, 0, 1));

            try
            {
                (await ApprovedNamesAsync(seed)).Should().Equal(notifying, quiet);
            }
            finally
            {
                await RemoveAsync(fx, ids);
            }
        }

        [Fact]
        public async Task RulesEqualInEveryRespectAreReturnedByNameWhateverTheInsertionOrderAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var names = new[]
            {
                $"{DatabaseFixture.Prefix}C{suffix}", $"{DatabaseFixture.Prefix}B{suffix}",
                $"{DatabaseFixture.Prefix}A{suffix}"
            };
            var ids = await InsertApprovedAsync(fx, seed, [.. names.Select(n => (n, 0d, (byte)0))]);

            try
            {
                (await ApprovedNamesAsync(seed)).Should().Equal(names.OrderBy(n => n, StringComparer.Ordinal));
            }
            finally
            {
                await RemoveAsync(fx, ids);
            }
        }
    }
}