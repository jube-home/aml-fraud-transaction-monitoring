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

using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.RespMessageQueue.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.Helpers;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Test.Infrastructure;
using Newtonsoft.Json;
using Jube.Test.Engine.InlineScriptEvents;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class ActivationRuleProcessExtensionsTests
    {
        // ReSharper disable once CollectionNeverUpdated.Local
        private static readonly Dictionary<int, EntityAnalysisModel> noAvailableModels = new();

        private static Context NewContext(string enableProcess = "True", string idempotency = "False",
            string amqp = "False", int? reprocessingRuleInstanceId = null)
        {
            var model = new EntityAnalysisModel
            {
                Instance = { TenantRegistryId = 7, Id = 41, Guid = Guid.NewGuid(), Name = "Payments" },
                JsonSerializationHelper = new JsonSerializationHelper(),
                Counters = { MaxResponseElevation = 100 }
            };
            model.ConcurrentQueues.PendingProcesses = TestRespMessageQueues.Queue<ActivationProcess>(
                RespMessageQueueName.Process, new RespMessageQueueOwner(7, model.Instance.Guid));

            return new Context
            {
                EntityAnalysisModel = model,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>(),
                    Activation = new PooledDictionary<string, EntityModelActivationRulePayload>(),
                    TtlCounter = new PooledDictionary<string, double>(),
                    Dictionary = new PooledDictionary<string, double>(),
                    Abstraction = new PooledDictionary<string, double>(),
                    AbstractionCalculation = new PooledDictionary<string, double>(),
                    Sanction = new PooledDictionary<string, double>(),
                    HttpAdaptation = new PooledDictionary<string, Jube.HttpAdaptationProtocol.Adaptation>(),
                    ExhaustiveAdaptation = new PooledDictionary<string, double>(),
                    ArchiveKeys = [],
                    ResponseElevation = new ResponseElevation(),
                    ResponseElevationLimit = 100,
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                    ReferenceDate = new DateTime(2026, 11, 20, 8, 30, 0, DateTimeKind.Utc),
                    EntityAnalysisModelReprocessingRuleInstanceId = reprocessingRuleInstanceId
                },
                Random = new FixedRandom(0.1),
                Environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                {
                    ["EnableProcess"] = enableProcess,
                    ["ActivationRuleIdempotency"] = idempotency,
                    ["AMQP"] = amqp
                }),
                Stopwatch = Stopwatch.StartNew(),
                Log = TestLog.NoOp,
                LogSampled = true
            };
        }

        private static EntityAnalysisModelActivationRule NewRule(string name = "HighValue", bool enableProcess = true,
            string? key = "review", bool shadow = false, int responseElevation = 0, bool matched = true)
        {
            return new EntityAnalysisModelActivationRule
            {
                EnableOverride = true,
                EnableForce = true,
                Shadow = shadow,
                EnableProcess = enableProcess,
                ProcessDefinitionKey = key,
                Id = 9,
                Guid = Guid.NewGuid(),
                Name = name,
                Visible = true,
                ActivationSample = 1,
                EnableReprocessing = true,
                EnableResponseElevation = responseElevation > 0,
                ResponseElevation = responseElevation,
                ActivationRuleCompileDelegate = (_, _, _, _, _, _, _, _, _, _, _, _, _, _, _) => matched
            };
        }

        [RespFact]
        public async Task AReleasedClaimLetsARetryOfTheSameEntryQueueItsProcessAgainAsync()
        {
            var context = NewContext(idempotency: "True");
            context.Snapshot.ModelActivationRules.Add(NewRule());
            var cacheService = TestCacheService.Create(out _);

            await IterateAsync(context, cacheService);
            (await ProcessesAsync(context)).Should().ContainSingle();
            context.ActivationClaims.Should().ContainSingle();

            await context.ReleaseActivationClaimsAsync();
            context.EntityAnalysisModelInstanceEntryPayload.Activation.Clear();
            await IterateAsync(context, cacheService);

            (await ProcessesAsync(context)).Should().ContainSingle();
        }

        [RespFact]
        public async Task WithoutActivationRuleIdempotencyNothingIsClaimedAsync()
        {
            var context = NewContext(idempotency: "False");
            context.Snapshot.ModelActivationRules.Add(NewRule());

            await IterateAsync(context);

            (await ProcessesAsync(context)).Should().ContainSingle();
            context.ActivationClaims.Should().BeEmpty();
        }

        private static Task<List<ActivationProcess>> ProcessesAsync(Context context)
        {
            return TestRespMessageQueues.TakeAllAsync(context.EntityAnalysisModel.ConcurrentQueues.PendingProcesses,
                context.QueueOwner());
        }

        private static void AddOverride(Context context, EntityAnalysisModelOverrideKind kind)
        {
            context.Snapshot.EntityAnalysisModelRequestXPaths.Add(
                new EntityAnalysisModelRequestXPath { Name = "Country", EnableOverride = true });
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("Country", "IR");

            var binding = new EntityAnalysisModelOverride();
            binding.Promote(null, kind);
            context.Snapshot.EntityAnalysisModelOverrides.Add("Country",
                new Dictionary<string, EntityAnalysisModelOverride> { ["IR"] = binding });
        }

        private static Task<(int, CreateCase, int?, Dictionary<string, ActivationRuleTiming>)> IterateAsync(
            Context context,
            CacheService? cacheService = null)
        {
            return context.IterateAndProcessAsync(cacheService ?? TestCacheService.Create(out _), noAvailableModels);
        }

        [RespFact]
        public async Task AMatchingRuleWithAProcessQueuesOneProcessCarryingTheRuleModelEntryAndFinalElevationAsync()
        {
            var context = NewContext();
            var rule = NewRule(responseElevation: 7);
            context.Snapshot.ModelActivationRules.Add(rule);

            await IterateAsync(context);

            var process = (await ProcessesAsync(context)).Should().ContainSingle().Subject;
            process.TenantRegistryId.Should().Be(7);
            process.EntityAnalysisModelId.Should().Be(41);
            process.EntityAnalysisModelGuid.Should().Be(context.EntityAnalysisModel.Instance.Guid);
            process.EntityAnalysisModelName.Should().Be("Payments");
            process.ActivationRuleId.Should().Be(9);
            process.ActivationRuleGuid.Should().Be(rule.Guid);
            process.ActivationRuleName.Should().Be("HighValue");
            process.ProcessDefinitionKey.Should().Be("review");
            process.EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid);
            process.ResponseElevation.Should().Be(7);
            process.Forced.Should().BeFalse();
            process.ReferenceDate.Should().Be(new DateTime(2026, 11, 20, 8, 30, 0, DateTimeKind.Utc));
        }

        [RespFact]
        public async Task AForcedRuleQueuesAProcessMarkedAsForcedAsync()
        {
            var context = NewContext();
            AddOverride(context, EntityAnalysisModelOverrideKind.Force);
            context.Snapshot.ModelActivationRules.Add(NewRule(matched: false));

            await IterateAsync(context);

            (await ProcessesAsync(context)).Should().ContainSingle()
                .Which.Forced.Should().BeTrue();
        }

        [RespFact]
        public async Task TheFinalElevationIsTheHighestAcrossAllRulesNotTheElevationAtTheTimeOfTheMatchAsync()
        {
            var context = NewContext();
            context.Snapshot.ModelActivationRules.Add(NewRule("Low", responseElevation: 3));
            context.Snapshot.ModelActivationRules.Add(NewRule("High", enableProcess: false, responseElevation: 9));

            await IterateAsync(context);

            (await ProcessesAsync(context)).Should().ContainSingle()
                .Which.ResponseElevation.Should().Be(9);
        }

        [RespTheory]
        [InlineData(false, "review")]
        [InlineData(true, "")]
        public async Task ARuleWithoutTheSwitchOrWithABlankKeyQueuesNothingAsync(bool enableProcess, string key)
        {
            var context = NewContext();
            context.Snapshot.ModelActivationRules.Add(NewRule(enableProcess: enableProcess && key != "", key: key));

            await IterateAsync(context);

            (await ProcessesAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task AShadowRuleNeverQueuesAProcessAsync()
        {
            var context = NewContext();
            context.Snapshot.ModelActivationRules.Add(NewRule(shadow: true));

            await IterateAsync(context);

            (await ProcessesAsync(context)).Should().BeEmpty();
            context.EntityAnalysisModelInstanceEntryPayload.ShadowActivation.Should().ContainKey("HighValue");
        }

        [RespFact]
        public async Task ASuppressedRuleQueuesNothingAsync()
        {
            var context = NewContext();
            AddOverride(context, EntityAnalysisModelOverrideKind.Suppress);
            context.Snapshot.ModelActivationRules.Add(NewRule());

            await IterateAsync(context);

            context.EntityAnalysisModelInstanceEntryPayload.Activation.Should().ContainKey("HighValue");
            (await ProcessesAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task AReprocessingRunQueuesNothingAsync()
        {
            var context = NewContext(reprocessingRuleInstanceId: 99);
            context.Snapshot.ModelActivationRules.Add(NewRule());

            await IterateAsync(context);

            context.EntityAnalysisModelInstanceEntryPayload.Activation.Should().ContainKey("HighValue");
            (await ProcessesAsync(context)).Should().BeEmpty();
        }

        [RespTheory]
        [InlineData("False")]
        [InlineData("")]
        public async Task ADisabledProcessAppSettingQueuesNothingAsync(string enableProcess)
        {
            var context = NewContext(enableProcess);
            context.Snapshot.ModelActivationRules.Add(NewRule());

            await IterateAsync(context);

            (await ProcessesAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task ASecondInvokeOfTheSameEntryFailsTheIdempotencyClaimAndQueuesNothingMoreAsync()
        {
            var context = NewContext(idempotency: "True");
            context.Snapshot.ModelActivationRules.Add(NewRule());
            var cacheService = TestCacheService.Create(out _);

            await IterateAsync(context, cacheService);
            context.EntityAnalysisModelInstanceEntryPayload.Activation.Clear();
            await IterateAsync(context, cacheService);

            (await ProcessesAsync(context)).Should().ContainSingle();
        }

        [RespFact]
        public async Task AClaimedIdempotencyEntryQueuesNothingEvenForTheFirstInvokeInThisProcessAsync()
        {
            var context = NewContext(idempotency: "True");
            var rule = NewRule();
            context.Snapshot.ModelActivationRules.Add(rule);
            var cacheService = TestCacheService.Create(out _);

            (await cacheService.CacheActivationNotificationIdempotencyRepository.CheckAndClaimIdempotencyAsync(7,
                    context.EntityAnalysisModel.Instance.Guid, rule.Guid,
                    context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid)).Should()
                .BeTrue();

            await IterateAsync(context, cacheService);

            (await ProcessesAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task TheAmqpBranchPublishesTheProcessToTheJubeProcessesQueueAsync()
        {
            var context = NewContext(amqp: "True");
            var rule = NewRule(responseElevation: 5);
            context.Snapshot.ModelActivationRules.Add(rule);
            var published = new List<(string Exchange, string RoutingKey, byte[] Body)>();
            context.EntityAnalysisModel.Services.RabbitMqChannel =
                ActivationRuleProcessExtensionsChannelRecorder.Create(published);

            await IterateAsync(context);

            (await ProcessesAsync(context)).Should().BeEmpty();
            var message = published.Should().ContainSingle().Subject;
            message.Exchange.Should().BeEmpty();
            message.RoutingKey.Should().Be("jubeProcesses");

            var process = JsonConvert.DeserializeObject<ActivationProcess>(Encoding.UTF8.GetString(message.Body))!;
            process.ActivationRuleGuid.Should().Be(rule.Guid);
            process.ProcessDefinitionKey.Should().Be("review");
            process.ResponseElevation.Should().Be(5);
            process.EntityAnalysisModelGuid.Should().Be(context.EntityAnalysisModel.Instance.Guid);
            process.ReferenceDate.Should().Be(new DateTime(2026, 11, 20, 8, 30, 0, DateTimeKind.Utc));
        }

        [RespFact]
        public async Task AFailureQueueingAProcessIsLoggedAndNeverBreaksTheInvokeAsync()
        {
            var context = NewContext(amqp: "True");
            context.Snapshot.ModelActivationRules.Add(NewRule());
            context.EntityAnalysisModel.Services.RabbitMqChannel = null;

            var act = () => IterateAsync(context);

            await act.Should().NotThrowAsync();
            context.EntityAnalysisModelInstanceEntryPayload.Activation.Should().ContainKey("HighValue");
        }

        [RespFact]
        public async Task AnEventMethodCanVetoTheProcessOfAnActivationRuleAsync()
        {
            var context = NewContext();
            context.Snapshot.ModelActivationRules.Add(NewRule(responseElevation: 3));

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Threshold", """
                    [ProcessEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<ActivationProcess> e) { e.Cancel = e.Value.ResponseElevation < 5; return Task.FromResult(true); }
                """));

            await IterateAsync(context);

            (await ProcessesAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task AnEventMethodThatDoesNotVetoLeavesTheProcessQueuedAsync()
        {
            var context = NewContext();
            context.Snapshot.ModelActivationRules.Add(NewRule(responseElevation: 7));

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Threshold", """
                    [ProcessEvent(Name = "HighValue")]
                    public Task<bool> Run(Context context, InlineScriptEvent<ActivationProcess> e) { e.Cancel = e.Value.ResponseElevation < 5; return Task.FromResult(true); }
                """));

            await IterateAsync(context);

            (await ProcessesAsync(context)).Should().ContainSingle();
        }
    }
}