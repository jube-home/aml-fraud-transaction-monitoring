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
    public sealed class ActivationRuleSyncAuditTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        private static Task<ModelScaffold> IsolatedAsync(ModelScaffoldFixture fixture,
            System.Func<ModelScaffold, Task> rows)
        {
            return fixture.CreateIsolatedAsync(null, async scaffold =>
            {
                await AuditSyncRows.SoftDeleteAllAsync(scaffold.ModelId, "EntityAnalysisModelActivationRule");
                await rows(scaffold);
                await AuditSyncRows.ApproveAsync(scaffold.ModelId);
            });
        }

        [Fact]
        public async Task RulesAreOrderedByPriorityAndOnlyThoseThatMatchActivateWithTheHighestElevationAsync()
        {
            await using var scaffold = await IsolatedAsync(fixture, async s =>
            {
                await AuditSyncRows.InsertActivationAsync(s.ModelId, "ZzTest Second", "Return True", 2, true, 5, true);
                await AuditSyncRows.InsertActivationAsync(s.ModelId, "ZzTest First", "Return True", 1, true, 3, true);
                await AuditSyncRows.InsertActivationAsync(s.ModelId, "ZzTest Never", "Return False", 3, true, 9, true);
            });

            var rules = AuditSyncRows.Snapshot(fixture.Engine, scaffold).ModelActivationRules;
            var response = await fixture.Api.InvokeAsync(scaffold, AuditSyncRows.Payload(AuditSyncRows.Unique()));

            using var scope = new AssertionScope();
            rules.Select(r => r.Name).Should().Equal("ZzTest_First", "ZzTest_Second", "ZzTest_Never");
            response.ActivatedRules.Should().BeEquivalentTo("ZzTest_First", "ZzTest_Second");
            response.ResponseElevationValue.Should().Be(5);
        }

        [Fact]
        public async Task ARuleWithEveryNullableColumnNullTakesTheDocumentedDefaultsAsync()
        {
            await using var scaffold = await IsolatedAsync(fixture, async s =>
            {
                await AuditSyncRows.ScalarAsync("""
                                                INSERT INTO "EntityAnalysisModelActivationRule" ("EntityAnalysisModelId","CoderRuleScript","RuleScriptTypeId",
                                                    "Active","Deleted","Version","Guid")
                                                VALUES (@m,'Return True',2,1,0,1,gen_random_uuid()) RETURNING "Id"
                                                """, ("m", s.ModelId));
            });

            var rule = AuditSyncRows.Snapshot(fixture.Engine, scaffold).ModelActivationRules.Single();

            using var scope = new AssertionScope();
            rule.Name.Should().Be($"Activation_Rule_{rule.Id}");
            rule.Visible.Should().BeFalse();
            rule.ReportTable.Should().BeFalse();
            rule.EnableReprocessing.Should().BeFalse();
            rule.ResponseElevationForeColor.Should().Be("#000000");
            rule.ResponseElevationBackColor.Should().Be("#ffffff");
            rule.BypassSuspendInterval.Should().Be('d');
            rule.BypassSuspendValue.Should().Be(1);
            rule.BypassSuspendSample.Should().Be(0);
            rule.ActivationSample.Should().Be(0);
            rule.Priority.Should().Be(0);
            rule.ResponseElevation.Should().Be(0);
            rule.ResponseElevationContent.Should().Be("");
        }

        [Fact]
        public async Task ARuleWhoseAbstractionDoesNotExistIsLeftOutWhileTheGoodRuleStillActivatesAsync()
        {
            await using var scaffold = await IsolatedAsync(fixture, async s =>
            {
                await AuditSyncRows.InsertActivationAsync(s.ModelId, "ZzTest Broken",
                    "Return Abstraction.DoesNotExist > 1", 1);
                await AuditSyncRows.InsertActivationAsync(s.ModelId, "ZzTest Good", "Return True", 2);
            });

            var rules = AuditSyncRows.Snapshot(fixture.Engine, scaffold).ModelActivationRules;
            var response = await fixture.Api.InvokeAsync(scaffold, AuditSyncRows.Payload(AuditSyncRows.Unique()));

            using var scope = new AssertionScope();
            rules.Select(r => r.Name).Should().Equal("ZzTest_Good");
            response.ActivatedRules.Should().Equal("ZzTest_Good");
        }
    }
}