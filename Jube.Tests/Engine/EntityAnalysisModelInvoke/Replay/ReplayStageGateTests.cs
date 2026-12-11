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
using System.Diagnostics;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel;
using Jube.HttpAdaptationProtocol;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Replay
{
    [Trait("Category", "Unit")]
    public sealed class ReplayStageGateTests
    {
        private static Context NewContext(bool replay)
        {
            return new Context
            {
                EntityAnalysisModel = new EntityAnalysisModel
                {
                    Instance =
                    {
                        TenantRegistryId = 42,
                        Guid = Guid.NewGuid()
                    }
                },
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>(),
                    HttpAdaptation = new PooledDictionary<string, Adaptation>(),
                    ArchiveKeys = [],
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                    EntityAnalysisModelReprocessingRuleInstanceId = replay ? 7 : null
                },
                Environment = TestDynamicEnvironment.Create(),
                Stopwatch = Stopwatch.StartNew(),
                Log = TestLog.NoOp,
                LogSampled = true
            };
        }

        [Fact]
        public async Task AReplayExecutesNoHttpAdaptationAndWritesNoValueAsync()
        {
            var context = NewContext(true);

            await context.ExecuteHttpAdaptationsAsync();

            context.EntityAnalysisModelInstanceEntryPayload.HttpAdaptation.Should().BeEmpty();
            context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Should().BeEmpty();
        }

        [Fact]
        public void AReplayDoesNotConsultTheLiveResponseElevationLimit()
        {
            var replay = NewContext(true);
            var live = NewContext(false);

            replay.EntityAnalysisModel.Flags.EnableResponseElevationLimit = true;
            replay.EntityAnalysisModel.Counters.MaxResponseElevationThreshold = 1;
            live.EntityAnalysisModel.Flags.EnableResponseElevationLimit = true;
            live.EntityAnalysisModel.Counters.MaxResponseElevationThreshold = 1;

            replay.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Enqueue(
                new ResponseElevation { CreatedDate = DateTime.UtcNow, Value = 5 });

            live.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Enqueue(
                new ResponseElevation { CreatedDate = DateTime.UtcNow, Value = 5 });

            replay.CheckSuppressedResponseElevation().Should().BeFalse();
            live.CheckSuppressedResponseElevation().Should().BeTrue();
        }

        [Fact]
        public void AReplayAddsNothingToTheLiveResponseElevationLimitQueue()
        {
            var replay = NewContext(true);
            var live = NewContext(false);

            replay.EntityAnalysisModel.Flags.EnableResponseElevationLimit = true;
            live.EntityAnalysisModel.Flags.EnableResponseElevationLimit = true;
            replay.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value = 3;
            live.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value = 3;

            replay.ActivationRuleResponseElevationAddToCounters();
            live.ActivationRuleResponseElevationAddToCounters();

            replay.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Should().BeEmpty();
            live.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Should().ContainSingle();
        }

        [Fact]
        public void AReplayLeavesTheModelCountersAndTheBillingJournalAlone()
        {
            var replay = NewContext(true);
            var live = NewContext(false);

            replay.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value = 3;
            live.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value = 3;

            replay.ActivationRuleFinishResponseElevation(3);
            replay.ActivationRuleResponseElevationAddToCounters();
            live.ActivationRuleFinishResponseElevation(3);
            live.ActivationRuleResponseElevationAddToCounters();

            replay.EntityAnalysisModel.Counters.ModelResponseElevationCounter.Should().Be(0);
            replay.EntityAnalysisModel.Counters.ResponseElevationCount.Should().Be(0);
            replay.EntityAnalysisModel.ConcurrentQueues.BillingResponseElevationJournal.Should().BeEmpty();

            live.EntityAnalysisModel.Counters.ModelResponseElevationCounter.Should().Be(1);
            live.EntityAnalysisModel.Counters.ResponseElevationCount.Should().Be(1);
            live.EntityAnalysisModel.ConcurrentQueues.BillingResponseElevationJournal.Should().HaveCount(1);
        }
    }
}
