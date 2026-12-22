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
using Jube.Dictionary;
using Jube.Engine.AdvancedAnalytics.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.HttpAdaptationProtocol;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Pipeline.Snapshots
{
    [Trait("Category", "Unit")]
    public sealed class SnapshotPinningStageAuditTests
    {
        private static readonly IReadOnlyDictionary<int, EntityAnalysisModel> noAvailableModels =
            new Dictionary<int, EntityAnalysisModel>();

        [Fact]
        public async Task AnInvocationPinnedBeforeAPublishActivatesTheOldRuleSetWhileALaterOneActivatesTheNewAsync()
        {
            var model = new EntityAnalysisModel();
            model.Snapshot.ModelActivationRules.Add(AuditContextBuilder.Rule("Old", true));
            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());
            var pinned = AuditContextBuilder.Create();
            var pinnedContext = Pin(pinned, model, model.Snapshot);

            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot)
            {
                ModelActivationRules = [AuditContextBuilder.Rule("New", true)]
            }.Build());

            await pinnedContext.IterateAndProcessAsync(TestCacheService.Create(out _), noAvailableModels);

            var later = Pin(AuditContextBuilder.Create(), model, null);
            await later.IterateAndProcessAsync(TestCacheService.Create(out _), noAvailableModels);

            using var scope = new AssertionScope();
            pinnedContext.EntityAnalysisModelInstanceEntryPayload.Activation.Keys.Should().BeEquivalentTo("Old");
            later.EntityAnalysisModelInstanceEntryPayload.Activation.Keys.Should().BeEquivalentTo("New");
        }

        [Fact]
        public async Task AnInvocationPinnedBeforeAnAdvancedAnalyticsModelIsPublishedProducesNoAdaptationAsync()
        {
            var model = new EntityAnalysisModel();
            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());
            var pinnedContext = Pin(AuditContextBuilder.Create(), model, model.Snapshot);
            pinnedContext.EntityAnalysisModelInstanceEntryPayload.AdvancedAnalyticsAdaptation =
                new PooledDictionary<string, double>();
            pinnedContext.EntityAnalysisModelInstanceEntryPayload.AdvancedAnalyticsAdaptationDetail =
                new PooledDictionary<string, Adaptation>();

            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot)
            {
                AdvancedAnalyticsModels =
                [
                    new AdvancedAnalyticsModel { Id = 1, Name = "Published", Recall = _ => [0.7] }
                ]
            }.Build());

            await pinnedContext.ExecuteAdvancedAnalyticsAdaptationAsync();

            pinnedContext.EntityAnalysisModelInstanceEntryPayload.AdvancedAnalyticsAdaptation.Should().BeEmpty();
        }

        private static Context Pin(Context template, EntityAnalysisModel model, ModelSnapshot? snapshot)
        {
            return new Context
            {
                EntityAnalysisModel = model,
                Snapshot = snapshot!,
                EntityAnalysisModelInstanceEntryPayload = template.EntityAnalysisModelInstanceEntryPayload,
                Random = template.Random,
                Environment = template.Environment,
                Stopwatch = template.Stopwatch,
                Log = template.Log,
                LogSampled = true
            };
        }
    }
}