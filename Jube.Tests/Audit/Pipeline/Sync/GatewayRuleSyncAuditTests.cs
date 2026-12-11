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
    public sealed class GatewayRuleSyncAuditTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        private static Task<ModelScaffold> IsolatedAsync(ModelScaffoldFixture fixture,
            System.Func<ModelScaffold, Task> rows)
        {
            return fixture.CreateIsolatedAsync(null, async scaffold =>
            {
                await AuditSyncRows.SoftDeleteAllAsync(scaffold.ModelId, "EntityAnalysisModelGatewayRule");
                await rows(scaffold);
                await AuditSyncRows.ApproveAsync(scaffold.ModelId);
            });
        }

        [Fact]
        public async Task OnlyTheActiveLiveGatewayRuleIsSynchronisedWithItsNameSampleAndMaximumElevationAsync()
        {
            await using var scaffold = await IsolatedAsync(fixture, async s =>
            {
                await AuditSyncRows.InsertGatewayAsync(s.ModelId, "ZzTest A", "Return True", 1, 7, priority: 2);
                await AuditSyncRows.InsertGatewayAsync(s.ModelId, "ZzTest B", "Return True", 1, 7, active: 0,
                    priority: 1);
                await AuditSyncRows.InsertGatewayAsync(s.ModelId, "ZzTest C", "Return True", 1, 7, deleted: 1,
                    priority: 3);
            });

            var rules = AuditSyncRows.Snapshot(fixture.Engine, scaffold).ModelGatewayRules;
            var response = await fixture.Api.InvokeAsync(scaffold, AuditSyncRows.Payload(AuditSyncRows.Unique()));

            using var scope = new AssertionScope();
            rules.Should().ContainSingle();
            rules[0].Name.Should().Be("ZzTest_A");
            rules[0].GatewaySample.Should().Be(1);
            rules[0].MaxResponseElevation.Should().Be(7);
            response.Status.Should().Be(200);
            response.Body.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task ANullSampleAndNullMaximumSynchroniseAsZeroSoNothingIsEverSampledIntoTheModelAsync()
        {
            await using var scaffold = await IsolatedAsync(fixture,
                s => AuditSyncRows.InsertGatewayAsync(s.ModelId, "ZzTest Null", "Return True", null, null));

            var rules = AuditSyncRows.Snapshot(fixture.Engine, scaffold).ModelGatewayRules;
            var response = await fixture.Api.InvokeAsync(scaffold, AuditSyncRows.Payload(AuditSyncRows.Unique()));

            using var scope = new AssertionScope();
            rules.Should().ContainSingle();
            rules[0].GatewaySample.Should().Be(0);
            rules[0].MaxResponseElevation.Should().Be(0);
            response.Status.Should().Be(200);
            response.ActivatedRules.Should().BeEmpty();
            response.ResponseElevationValue.Should().Be(0);
        }

        [Fact]
        public async Task ARuleThatDoesNotCompileIsLeftOutAndDoesNotStopTheModelAsync()
        {
            var errorsBefore = await ModelSync.ErrorRowsAsync();
            await using var scaffold = await IsolatedAsync(fixture, async s =>
            {
                await AuditSyncRows.InsertGatewayAsync(s.ModelId, "ZzTest Broken", "Return Payload.Amount >", 1, 5);
                await AuditSyncRows.InsertGatewayAsync(s.ModelId, "ZzTest Good", "Return True", 1, 5);
            });

            var rules = AuditSyncRows.Snapshot(fixture.Engine, scaffold).ModelGatewayRules;
            var response = await fixture.Api.InvokeAsync(scaffold, AuditSyncRows.Payload(AuditSyncRows.Unique()));

            using var scope = new AssertionScope();
            rules.Select(r => r.Name).Should().Equal("ZzTest_Good");
            response.Status.Should().Be(200);
            response.Body.Should().NotBeNullOrEmpty();
            (await ModelSync.ErrorRowsAsync()).Should().Be(errorsBefore);
        }

        [Fact]
        public async Task ARuleUsingRestrictedTokensIsNeverCompiledAndLeavesNoErrorRowAsync()
        {
            var errorsBefore = await ModelSync.ErrorRowsAsync();
            await using var scaffold = await IsolatedAsync(fixture, async s =>
            {
                await AuditSyncRows.InsertGatewayAsync(s.ModelId, "ZzTest Hostile",
                    "Return System.IO.File.Exists(\"/etc/passwd\")", 1, 5);
                await AuditSyncRows.InsertGatewayAsync(s.ModelId, "ZzTest Good", "Return True", 1, 5);
            });

            var rules = AuditSyncRows.Snapshot(fixture.Engine, scaffold).ModelGatewayRules;
            var response = await fixture.Api.InvokeAsync(scaffold, AuditSyncRows.Payload(AuditSyncRows.Unique()));

            using var scope = new AssertionScope();
            rules.Select(r => r.Name).Should().Equal("ZzTest_Good");
            response.Status.Should().Be(200);
            response.Body.Should().NotBeNullOrEmpty();
            (await ModelSync.ErrorRowsAsync()).Should().Be(errorsBefore);
        }
    }
}
