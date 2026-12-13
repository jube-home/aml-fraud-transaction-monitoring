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

using ActivationWatcher = Jube.Data.Poco.ActivationWatcher;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.RespMessageQueue.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.Helpers;
using Jube.Test.Infrastructure;
using Jube.Test.Engine.InlineScriptEvents;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class ActivationRuleActivationWatcherExtensionsTests
    {
        private static Task<List<ActivationWatcher>> WatchersAsync(Context context)
        {
            return TestRespMessageQueues.TakeAllAsync(
                context.EntityAnalysisModel.ConcurrentQueues.PersistToActivationWatcherAsync, context.QueueOwner());
        }

        private static Context NewContext(double randomDraw = 0.1,
            IReadOnlyDictionary<string, string>? environmentOverrides = null)
        {
            var entityAnalysisModel = new EntityAnalysisModel
            {
                JsonSerializationHelper = new JsonSerializationHelper(),
                Instance =
                {
                    TenantRegistryId = 7,
                    Guid = Guid.NewGuid()
                },
                Flags =
                {
                    EnableActivationWatcher = true
                },
                Counters =
                {
                    MaxActivationWatcherThreshold = 100,
                    ActivationWatcherSample = 1
                }
            };

            entityAnalysisModel.ConcurrentQueues.PersistToActivationWatcherAsync =
                TestRespMessageQueues.Queue<ActivationWatcher>(RespMessageQueueName.ActivationWatcher,
                    new RespMessageQueueOwner(7, entityAnalysisModel.Instance.Guid));

            return new Context
            {
                EntityAnalysisModel = entityAnalysisModel,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>()
                },
                Random = new FixedRandom(randomDraw),
                Environment = TestDynamicEnvironment.Create(environmentOverrides),
                Stopwatch = Stopwatch.StartNew(),
                Log = TestLog.NoOp,
                LogSampled = true
            };
        }

        private static EntityAnalysisModelActivationRule NewRule(bool sendToActivationWatcher = true)
        {
            return new EntityAnalysisModelActivationRule
            {
                Name = "HighValueTransaction",
                SendToActivationWatcher = sendToActivationWatcher,
                ResponseElevationKey = "AccountId",
                ResponseElevation = 50,
                ResponseElevationContent = "Blocked",
                ResponseElevationForeColor = "#000000",
                ResponseElevationBackColor = "#ff0000"
            };
        }

        [RespFact]
        public async Task DoesNothingWhenTheRuleIsNotFlaggedForTheWatcherAsync()
        {
            var context = NewContext();
            var rule = NewRule(false);

            await context.ActivationRuleActivationWatcherAsync(rule, false, null);

            (await WatchersAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task DoesNothingWhenSuppressedAsync()
        {
            var context = NewContext();
            var rule = NewRule();

            await context.ActivationRuleActivationWatcherAsync(rule, true, null);

            (await WatchersAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task DoesNothingWhenThisIsAReprocessingRunAsync()
        {
            var context = NewContext();
            context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelReprocessingRuleInstanceId = 3;
            var rule = NewRule();

            await context.ActivationRuleActivationWatcherAsync(rule, false, null);

            (await WatchersAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task DoesNothingWhenTheModelHasActivationWatcherDisabledAsync()
        {
            var context = NewContext();
            context.EntityAnalysisModel.Flags.EnableActivationWatcher = false;
            var rule = NewRule();

            await context.ActivationRuleActivationWatcherAsync(rule, false, null);

            (await WatchersAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task DoesNothingWhenTheWatchCountHasReachedTheThresholdAsync()
        {
            var context = NewContext();
            context.EntityAnalysisModel.Counters.MaxActivationWatcherThreshold = 1;
            context.EntityAnalysisModel.Counters.ActivationWatcherCount = 1;
            var rule = NewRule();

            await context.ActivationRuleActivationWatcherAsync(rule, false, null);

            (await WatchersAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task DoesNothingWhenTheRandomSampleDrawFailsAsync()
        {
            var context = NewContext(0.99);
            context.EntityAnalysisModel.Counters.ActivationWatcherSample = 0.1;
            var rule = NewRule();

            await context.ActivationRuleActivationWatcherAsync(rule, false, null);

            (await WatchersAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task PersistsToTheWatcherQueueWithFieldsCopiedFromTheRuleWhenPersistIsAllowedAsync()
        {
            var context = NewContext(environmentOverrides: new Dictionary<string, string>
            {
                ["ActivationWatcherAllowPersist"] = "True",
                ["StreamingActivationWatcher"] = "False"
            });

            var rule = NewRule();

            await context.ActivationRuleActivationWatcherAsync(rule, false, null);

            var watcher = (await WatchersAsync(context)).Single();
            watcher.ActivationRuleSummary.Should().Be("HighValueTransaction");
            watcher.ResponseElevation.Should().Be(50);
            watcher.ResponseElevationContent.Should().Be("Blocked");
            watcher.ForeColor.Should().Be("#000000");
            watcher.BackColor.Should().Be("#ff0000");
            watcher.TenantRegistryId.Should().Be(7);
        }

        [RespFact]
        public async Task DoesNotPersistToTheWatcherQueueWhenPersistIsDisallowedAsync()
        {
            var context = NewContext(environmentOverrides: new Dictionary<string, string>
            {
                ["ActivationWatcherAllowPersist"] = "False",
                ["StreamingActivationWatcher"] = "False"
            });

            var rule = NewRule();

            await context.ActivationRuleActivationWatcherAsync(rule, false, null);

            (await WatchersAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task UsesTheResponseElevationKeyValueFromThePayloadWhenPresentAsync()
        {
            var context = NewContext(environmentOverrides: new Dictionary<string, string>
            {
                ["ActivationWatcherAllowPersist"] = "True",
                ["StreamingActivationWatcher"] = "False"
            });
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("AccountId", "Test5");
            var rule = NewRule();

            await context.ActivationRuleActivationWatcherAsync(rule, false, null);

            var watcher = (await WatchersAsync(context)).Single();
            watcher.Key.Should().Be("AccountId");
            watcher.KeyValue.Should().Be("Test5");
        }

        [RespFact]
        public async Task FallsBackToMissingForTheKeyValueWhenThePayloadDoesNotHaveItAsync()
        {
            var context = NewContext(environmentOverrides: new Dictionary<string, string>
            {
                ["ActivationWatcherAllowPersist"] = "True",
                ["StreamingActivationWatcher"] = "False"
            });

            var rule = NewRule();

            await context.ActivationRuleActivationWatcherAsync(rule, false, null);

            var watcher = (await WatchersAsync(context)).Single();
            watcher.Key.Should().Be("AccountId");
            watcher.KeyValue.Should().Be("Missing");
        }

        [RespFact]
        public async Task PublishesToRespAndIncrementsTheCounterWhenStreamingIsEnabledAsync()
        {
            var context = NewContext(environmentOverrides: new Dictionary<string, string>
            {
                ["ActivationWatcherAllowPersist"] = "False",
                ["StreamingActivationWatcher"] = "True"
            });

            var rule = NewRule();
            var cacheService = TestCacheService.Create(out var resp);

            await context.ActivationRuleActivationWatcherAsync(rule, false, cacheService);

            resp.PublishedMessages.Should().ContainSingle();
            resp.PublishedMessages.Single().Channel.ToString().Should().Be("ActivationWatcher:7");
            context.EntityAnalysisModel.Counters.ActivationWatcherCount.Should().Be(1);
        }

        [RespFact]
        public async Task DoesNotPublishToRespOrIncrementTheCounterWhenStreamingIsDisabledAsync()
        {
            var context = NewContext(environmentOverrides: new Dictionary<string, string>
            {
                ["ActivationWatcherAllowPersist"] = "False",
                ["StreamingActivationWatcher"] = "False"
            });

            var rule = NewRule();
            var cacheService = TestCacheService.Create(out var resp);

            await context.ActivationRuleActivationWatcherAsync(rule, false, cacheService);

            resp.PublishedMessages.Should().BeEmpty();
            context.EntityAnalysisModel.Counters.ActivationWatcherCount.Should().Be(0);
        }

        [RespFact]
        public async Task ARespFailureIsSwallowedInsideTheCacheRepositorySoTheCounterStillIncrementsAsync()
        {
            var context = NewContext(environmentOverrides: new Dictionary<string, string>
            {
                ["ActivationWatcherAllowPersist"] = "False",
                ["StreamingActivationWatcher"] = "True"
            });

            var rule = NewRule();
            var cacheService = TestCacheService.Create(out var resp);
            resp.ThrowOnMethod = "PublishAsync";

            var act = async () => await context.ActivationRuleActivationWatcherAsync(rule, false,
                cacheService);

            await act.Should().NotThrowAsync();

            context.EntityAnalysisModel.Counters.ActivationWatcherCount.Should().Be(1,
                "CacheActivationWatcherPublishSubscribe.PublishAsync swallows and logs RESP failures like every " +
                "other Jube.Cache repository, so the engine never sees the exception and the counter still moves");
        }

        private sealed class FixedRandom(double fixedNextDouble) : Random
        {
            public override double NextDouble()
            {
                return fixedNextDouble;
            }
        }

        private static Context LocatedContext(double latitude, double longitude, string accountId = "ACC-1",
            double randomDraw = 0.1, double sample = 1)
        {
            var context = NewContext(randomDraw, new Dictionary<string, string>
            {
                ["ActivationWatcherAllowPersist"] = "True",
                ["StreamingActivationWatcher"] = "False"
            });

            context.EntityAnalysisModel.Counters.ActivationWatcherSample = sample;
            context.Snapshot.EntityAnalysisModelRequestXPaths.Add(
                new EntityAnalysisModelRequestXPath { Name = "Lat", DataTypeId = 6 });
            context.Snapshot.EntityAnalysisModelRequestXPaths.Add(
                new EntityAnalysisModelRequestXPath { Name = "Lon", DataTypeId = 7 });
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("Lat", latitude);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("Lon", longitude);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("AccountId", accountId);

            return context;
        }

        [RespFact]
        public async Task CarriesTheEntitysPreviousLocationOntoTheNextRecordedActivationAsync()
        {
            var cacheService = TestCacheService.Create(out _);
            var rule = NewRule();
            var firstContext = LocatedContext(51.5, -0.12);
            var secondContext = LocatedContext(48.86, 2.35);

            await firstContext.ActivationRuleActivationWatcherAsync(rule, false, cacheService);
            await secondContext.ActivationRuleActivationWatcherAsync(rule, false, cacheService);

            var first = (await WatchersAsync(firstContext)).Single();
            var second = (await WatchersAsync(secondContext)).Single();

            first.PreviousLatitude.Should().BeNull();
            second.PreviousLatitude.Should().Be(51.5);
            second.PreviousLongitude.Should().Be(-0.12);
            second.PreviousCreatedDate.Should().NotBeNull();
        }

        [RespFact]
        public async Task EveryRuleMatchingOneTransactionCarriesTheSamePreviousLocationAsync()
        {
            var cacheService = TestCacheService.Create(out _);
            var firstRule = NewRule();
            var secondRule = NewRule();
            var firstContext = LocatedContext(51.5, -0.12);
            var secondContext = LocatedContext(48.86, 2.35);

            await firstContext.ActivationRuleActivationWatcherAsync(firstRule, false, cacheService);
            await firstContext.ActivationRuleActivationWatcherAsync(secondRule, false, cacheService);
            await secondContext.ActivationRuleActivationWatcherAsync(firstRule, false, cacheService);
            await secondContext.ActivationRuleActivationWatcherAsync(secondRule, false, cacheService);

            (await WatchersAsync(firstContext)).Should().HaveCount(2)
                .And.OnlyContain(w => w.PreviousLatitude == null,
                    "the second rule of the first transaction does not take the first rule as where the entity was before");

            (await WatchersAsync(secondContext)).Should().HaveCount(2)
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                .And.OnlyContain(w => w.PreviousLatitude == 51.5 && w.PreviousLongitude == -0.12,
                    "both rules of the second transaction show the journey from the first");
        }

        [RespFact]
        public async Task RemembersTheLocationEvenWhenTheSampleDeclinesToRecordTheActivationAsync()
        {
            var cacheService = TestCacheService.Create(out _);
            var rule = NewRule();
            var unsampled = LocatedContext(51.5, -0.12, randomDraw: 0.99, sample: 0.1);
            var sampled = LocatedContext(48.86, 2.35);

            await unsampled.ActivationRuleActivationWatcherAsync(rule, false, cacheService);
            await sampled.ActivationRuleActivationWatcherAsync(rule, false, cacheService);

            (await WatchersAsync(unsampled)).Should().BeEmpty();
            (await WatchersAsync(sampled)).Single().PreviousLatitude
                .Should().Be(51.5);
        }

        [RespFact]
        public async Task KeepsEntitiesApartAndIgnoresAnActivationWithNoLocationOrNoKeyValueAsync()
        {
            var cacheService = TestCacheService.Create(out var resp);
            var rule = NewRule();

            await LocatedContext(51.5, -0.12).ActivationRuleActivationWatcherAsync(rule, false, cacheService);
            await LocatedContext(0, 0, "ACC-2").ActivationRuleActivationWatcherAsync(rule, false, cacheService);

            var other = LocatedContext(40.7, -74, "ACC-2");

            await other.ActivationRuleActivationWatcherAsync(rule, false, cacheService);

            (await WatchersAsync(other)).Single().PreviousLatitude
                .Should().BeNull();

            var missing = LocatedContext(40.7, -74);

            missing.EntityAnalysisModelInstanceEntryPayload.Payload.Remove("AccountId");

            await missing.ActivationRuleActivationWatcherAsync(rule, false, cacheService);

            (await resp.StringGetAsync("ActivationWatcherLastLocation:7:AccountId:Missing")).HasValue.Should()
                .BeFalse();
            (await resp.StringGetAsync("ActivationWatcherLastLocation:7:AccountId:ACC-2")).HasValue.Should().BeTrue();
        }

        [RespFact]
        public async Task AnEventMethodCanAlterTheActivationWatcherDispatchAsync()
        {
            var context = LocatedContext(51.50735, -0.12776);

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Coarse", """
                    [ActivationWatcherEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<Jube.Data.Poco.ActivationWatcher> e) { e.Value.Latitude = Math.Round(e.Value.Latitude.Value, 1); return Task.FromResult(true); }
                """));

            await context.ActivationRuleActivationWatcherAsync(NewRule(), false, TestCacheService.Create(out _));

            (await WatchersAsync(context)).Should().ContainSingle()
                .Which.Latitude.Should().Be(51.5);
        }

        [RespFact]
        public async Task AnEventMethodCanVetoTheActivationWatcherDispatchAsync()
        {
            var context = LocatedContext(51.50735, -0.12776);

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Veto", """
                    [ActivationWatcherEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent e) { e.Cancel = true; return Task.FromResult(true); }
                """));

            await context.ActivationRuleActivationWatcherAsync(NewRule(), false, TestCacheService.Create(out _));

            (await WatchersAsync(context)).Should().BeEmpty();
        }
    }
}