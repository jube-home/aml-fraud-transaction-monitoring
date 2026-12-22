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

using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Pipeline.ActivationRules
{
    [Trait("Category", "Unit")]
    public sealed class ActivationIterationCharacterisationAuditTests
    {
        private static readonly IReadOnlyDictionary<int, EntityAnalysisModel> noAvailableModels =
            new Dictionary<int, EntityAnalysisModel>();

        private static EntityAnalysisModelActivationRule ElevatingRule(string name, bool enableReprocessing = true)
        {
            var rule = AuditContextBuilder.Rule(name, true);
            rule.EnableReprocessing = enableReprocessing;
            rule.EnableOverride = true;
            rule.EnableResponseElevation = true;
            rule.ResponseElevation = 5;
            rule.EnableCaseWorkflow = true;
            rule.CaseWorkflowGuid = System.Guid.NewGuid();
            rule.CaseWorkflowStatusGuid = System.Guid.NewGuid();

            return rule;
        }

        private static Context ContextWithOverride(bool suppressed)
        {
            var context = AuditContextBuilder.Create();
            context.EntityAnalysisModel.Counters.MaxResponseElevation = 10;
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit = 10;
            context.Snapshot.EntityAnalysisModelRequestXPaths.Add(
                new EntityAnalysisModelRequestXPath { Name = "Country", EnableOverride = true });
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("Country", "IR");

            if (!suppressed)
            {
                return context;
            }

            var binding = new EntityAnalysisModelOverride();
            binding.Promote(null, EntityAnalysisModelOverrideKind.Suppress);
            context.Snapshot.EntityAnalysisModelOverrides["Country"] =
                new Dictionary<string, EntityAnalysisModelOverride> { ["IR"] = binding };

            return context;
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task TheReprocessingFlagOfARuleHasNoEffectOnALiveTransactionAsync(bool enableReprocessing)
        {
            var context = AuditContextBuilder.Create();
            context.Snapshot.ModelActivationRules.Add(ElevatingRule("Live", enableReprocessing));

            var (count, _, prevailing, _) = await context.IterateAndProcessAsync(
                TestCacheService.Create(out _), noAvailableModels);

            using var scope = new AssertionScope();
            count.Should().Be(1);
            prevailing.Should().NotBeNull();
            context.EntityAnalysisModelInstanceEntryPayload.Activation.Should().ContainKey("Live");
        }

        [Fact]
        public async Task
            ASuppressedRuleIsListedButElevatesNothingAndCreatesNoCaseWhileAnUnsuppressedContextIsElevatedAsync()
        {
            var suppressed = ContextWithOverride(true);
            suppressed.Snapshot.ModelActivationRules.Add(ElevatingRule("Hit"));

            var (suppressedCount, suppressedCase, suppressedPrevailing, _) = await suppressed.IterateAndProcessAsync(
                TestCacheService.Create(out _), noAvailableModels);

            var open = ContextWithOverride(false);
            open.Snapshot.ModelActivationRules.Add(ElevatingRule("Hit"));

            var (openCount, openCase, _, _) = await open.IterateAndProcessAsync(TestCacheService.Create(out _),
                noAvailableModels);

            using var scope = new AssertionScope();
            suppressed.EntityAnalysisModelInstanceEntryPayload.Activation.Should().ContainKey("Hit");
            suppressed.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value.Should().Be(0);
            suppressedCase.Should().BeNull();
            suppressedCount.Should().Be(0);
            suppressedPrevailing.Should().BeNull();
            open.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value.Should().Be(5);
            openCase.Should().NotBeNull();
            openCount.Should().Be(1);
        }
    }
}