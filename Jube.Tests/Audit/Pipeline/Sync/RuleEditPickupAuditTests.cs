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
using FluentAssertions.Execution;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Sync
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RuleEditPickupAuditTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        [Fact]
        public async Task AnEditedRuleIsLiveOnlyAfterTheNextSynchronisationAndTheSnapshotGenerationAdvancesAsync()
        {
            await using var scaffold = await fixture.CreateIsolatedAsync(null, async s =>
            {
                await AuditSyncRows.SoftDeleteAllAsync(s.ModelId, "EntityAnalysisModelActivationRule");
                await AuditSyncRows.InsertActivationAsync(s.ModelId, "ZzTest Edit", "Return False", 1);
                await AuditSyncRows.ApproveAsync(s.ModelId);
            });
            var generationBefore = AuditSyncRows.Snapshot(fixture.Engine, scaffold).Generation;

            var first = await fixture.Api.InvokeAsync(scaffold, AuditSyncRows.Payload(AuditSyncRows.Unique()));
            await AuditSyncRows.ExecuteAsync(
                "UPDATE \"EntityAnalysisModelActivationRule\" SET \"CoderRuleScript\" = 'Return True' WHERE \"EntityAnalysisModelId\" = @m AND \"Name\" = 'ZzTest Edit'",
                ("m", scaffold.ModelId));
            var beforeSync = await fixture.Api.InvokeAsync(scaffold, AuditSyncRows.Payload(AuditSyncRows.Unique()));
            await ModelSync.SyncAsync(fixture.Engine, scaffold);
            var after = await fixture.Api.InvokeAsync(scaffold, AuditSyncRows.Payload(AuditSyncRows.Unique()));

            using var scope = new AssertionScope();
            first.ActivatedRules.Should().BeEmpty();
            beforeSync.ActivatedRules.Should().BeEmpty();
            after.ActivatedRules.Should().Equal("ZzTest_Edit");
            AuditSyncRows.Snapshot(fixture.Engine, scaffold).Generation.Should().BeGreaterThan(generationBefore);
        }
    }
}
