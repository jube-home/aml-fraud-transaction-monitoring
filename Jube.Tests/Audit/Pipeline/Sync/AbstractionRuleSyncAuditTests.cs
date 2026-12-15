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
using FluentAssertions.Execution;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Sync
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AbstractionRuleSyncAuditTests(ModelScaffoldFixture fixture)
        : IClassFixture<ModelScaffoldFixture>
    {
        [Fact]
        public async Task
            ActiveAbstractionRulesCountAndSumTheAccountsHistoryAndInactiveDeletedAndBrokenRulesAreAbsentAsync()
        {
            await using var scaffold = await fixture.CreateIsolatedAsync(null, async s =>
            {
                await AuditSyncRows.SoftDeleteAllAsync(s.ModelId, "EntityAnalysisModelAbstractionRule");
                await AuditSyncRows.InsertAbstractionAsync(s.ModelId, "ZzTest Count", "Return True", 1, null);
                await AuditSyncRows.InsertAbstractionAsync(s.ModelId, "ZzTest Sum", "Return True", 3,
                    "CurrencyAmount");
                await AuditSyncRows.InsertAbstractionAsync(s.ModelId, "ZzTest Inactive", "Return True", 1, null,
                    active: 0);
                await AuditSyncRows.InsertAbstractionAsync(s.ModelId, "ZzTest Deleted", "Return True", 1, null,
                    deleted: 1);
                await AuditSyncRows.InsertAbstractionAsync(s.ModelId, "ZzTest Broken", "Return Payload.Amount >", 1,
                    null);
                await AuditSyncRows.ApproveAsync(s.ModelId);
            });
            var account = AuditSyncRows.Unique();

            var first = await fixture.Api.InvokeAsync(scaffold,
                AuditSyncRows.Payload(account).With("CurrencyAmount", "10"));
            var second = await fixture.Api.InvokeAsync(scaffold,
                AuditSyncRows.Payload(account).With("CurrencyAmount", "15"));
            var snapshot = AuditSyncRows.Snapshot(fixture.Engine, scaffold);

            using var scope = new AssertionScope();
            second.NumberOf("Abstraction", "ZzTest_Count").Should().Be(2);
            second.NumberOf("Abstraction", "ZzTest_Sum").Should().Be(25);
            first.NumberOf("Abstraction", "ZzTest_Count").Should().Be(1);
            second.Find("Abstraction", "ZzTest_Inactive").Should().BeNull();
            second.Find("Abstraction", "ZzTest_Deleted").Should().BeNull();
            second.Find("Abstraction", "ZzTest_Broken").Should().BeNull();
            snapshot.DistinctSearchKeys.Keys.Count(k => k == "AccountId").Should().Be(1);
        }
    }
}