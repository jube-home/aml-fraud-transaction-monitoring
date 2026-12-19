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
using System.Diagnostics;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class ActivationRulesHelperExtensionsTests
    {
        private static Context NewContext()
        {
            return new Context
            {
                EntityAnalysisModel = new EntityAnalysisModel(),
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>()
                },
                Stopwatch = Stopwatch.StartNew(),
                Log = TestLog.NoOp,
                LogSampled = true
            };
        }

        private static Context NewLimitContext(bool enabled, int threshold, int entries)
        {
            var context = NewContext();
            context.EntityAnalysisModel.Flags.EnableResponseElevationLimit = enabled;
            context.EntityAnalysisModel.Counters.MaxResponseElevationThreshold = threshold;

            for (var i = 0; i < entries; i++)
            {
                context.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Enqueue(new ResponseElevation());
            }

            return context;
        }

        private static EntityAnalysisModelActivationRule NewRule(int id = 1, bool visible = true,
            bool enableResponseElevation = true, int responseElevation = 0)
        {
            return new EntityAnalysisModelActivationRule
            {
                Id = id,
                Visible = visible,
                EnableResponseElevation = enableResponseElevation,
                ResponseElevation = responseElevation
            };
        }

        [Fact]
        public void ActivationRuleFinishResponseElevationIncrementsCounterWhenElevationIsPositive()
        {
            var context = NewContext();

            context.ActivationRuleFinishResponseElevation(5);
            context.ActivationRuleFinishResponseElevation(2.5);

            context.EntityAnalysisModel.Counters.ModelResponseElevationCounter.Should().Be(2);
            context.EntityAnalysisModel.Counters.ModelResponseElevationSum.Should().Be(7.5);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void ActivationRuleFinishResponseElevationDoesNotIncrementCounterWhenElevationIsZeroOrNegative(
            double responseElevation)
        {
            var context = NewContext();

            context.ActivationRuleFinishResponseElevation(responseElevation);

            context.EntityAnalysisModel.Counters.ModelResponseElevationCounter.Should().Be(0);
        }

        [Fact]
        public void ActivationRuleResponseElevationAddToCountersIncrementsAndJournalsWhenElevationIsPositive()
        {
            var context = NewContext();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value = 10;

            context.ActivationRuleResponseElevationAddToCounters();

            context.EntityAnalysisModel.Counters.ResponseElevationCount.Should().Be(1);
            context.EntityAnalysisModel.ConcurrentQueues.BillingResponseElevationJournal.Should().ContainSingle();
        }

        [Fact]
        public void ActivationRuleResponseElevationAddToCountersDoesNothingWhenElevationIsZero()
        {
            var context = NewContext();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value = 0;

            context.ActivationRuleResponseElevationAddToCounters();

            context.EntityAnalysisModel.Counters.ResponseElevationCount.Should().Be(0);
            context.EntityAnalysisModel.ConcurrentQueues.BillingResponseElevationJournal.Should().BeEmpty();
        }

        [Fact]
        public void UpdateContextStateWithActivationRulesOutcomeSetsAllThreeFieldsOnThePayload()
        {
            var context = NewContext();
            var createCase = new CreateCase();

            context.UpdateContextStateWithActivationRulesOutcome(3, 42, createCase);

            context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelActivationRuleCount.Should().Be(3);
            context.EntityAnalysisModelInstanceEntryPayload.PrevailingEntityAnalysisModelActivationRuleId.Should()
                .Be(42);

            context.EntityAnalysisModelInstanceEntryPayload.CreateCase.Should().BeSameAs(createCase);
        }

        [Fact]
        public void UpdateContextStateWithActivationRulesOutcomeAllowsANullPrevailingId()
        {
            var context = NewContext();

            context.UpdateContextStateWithActivationRulesOutcome(0, null, null);

            context.EntityAnalysisModelInstanceEntryPayload.PrevailingEntityAnalysisModelActivationRuleId.Should()
                .BeNull();
            context.EntityAnalysisModelInstanceEntryPayload.CreateCase.Should().BeNull();
        }

        [Fact]
        public void CheckSuppressedResponseElevationIsFalseWhenTheLimitIsNotEnabled()
        {
            var context = NewLimitContext(false, 1, 2);

            context.CheckSuppressedResponseElevation().Should().BeFalse();
        }

        [Fact]
        public void CheckSuppressedResponseElevationIsFalseWhileTheQueueIsUnderTheThreshold()
        {
            var context = NewLimitContext(true, 3, 2);

            context.CheckSuppressedResponseElevation().Should().BeFalse();
        }

        [Fact]
        public void CheckSuppressedResponseElevationIsTrueOnceTheQueueReachesTheThreshold()
        {
            var context = NewLimitContext(true, 3, 3);

            context.CheckSuppressedResponseElevation().Should().BeTrue();
        }

        [Fact]
        public void CheckSuppressedResponseElevationDoesNotReadTheFrequencyLimitStatistic()
        {
            var context = NewLimitContext(true, 1, 1);
            context.EntityAnalysisModel.Counters.ResponseElevationFrequencyLimitCounter = 50;

            context.CheckSuppressedResponseElevation().Should().BeTrue();
        }

        [Fact]
        public void CheckSuppressedResponseElevationIsTrueForEveryTransactionWhenTheThresholdIsZero()
        {
            var context = NewLimitContext(true, 0, 0);

            context.CheckSuppressedResponseElevation().Should().BeTrue();
        }

        [Fact]
        public void ProcessResponseElevationDoesNothingWhenSuppressed()
        {
            var context = NewContext();
            var rule = NewRule(responseElevation: 50);
            double highWaterMark = 0;

            context.ProcessResponseElevation(rule, ref highWaterMark, true);

            highWaterMark.Should().Be(0);
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value.Should().Be(0);
        }

        [Fact]
        public void ProcessResponseElevationDoesNothingWhenResponseElevationIsDisabledOnTheRule()
        {
            var context = NewContext();
            var rule = NewRule(enableResponseElevation: false, responseElevation: 50);
            double highWaterMark = 0;

            context.ProcessResponseElevation(rule, ref highWaterMark, false);

            highWaterMark.Should().Be(0);
        }

        [Fact]
        public void ProcessResponseElevationDoesNothingWhenTheRulesElevationDoesNotExceedTheCurrentHighWaterMark()
        {
            var context = NewContext();
            var rule = NewRule(responseElevation: 10);
            double highWaterMark = 20;

            context.ProcessResponseElevation(rule, ref highWaterMark, false);

            highWaterMark.Should().Be(20);
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value.Should().Be(0);
        }

        [Fact]
        public void ProcessResponseElevationRaisesTheHighWaterMarkAndCarriesTheValueForwardWithinAllLimits()
        {
            var context = NewContext();
            context.EntityAnalysisModel.Counters.MaxResponseElevation = 1000;
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit = 1000;
            var rule = NewRule(responseElevation: 30);
            double highWaterMark = 10;

            context.ProcessResponseElevation(rule, ref highWaterMark, false);

            highWaterMark.Should().Be(30);
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value.Should().Be(30);
        }

        [Fact]
        public void ProcessResponseElevationTruncatesToTheModelsMaxResponseElevationAndIncrementsThatCounter()
        {
            var context = NewContext();
            context.EntityAnalysisModel.Counters.MaxResponseElevation = 25;
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit = 1000;
            var rule = NewRule(responseElevation: 100);
            double highWaterMark = 0;

            context.ProcessResponseElevation(rule, ref highWaterMark, false);

            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value.Should().Be(25);
            context.EntityAnalysisModel.Counters.ResponseElevationValueLimitCounter.Should().Be(1);
        }

        [Fact]
        public void ProcessResponseElevationTruncatesToTheGatewaysResponseElevationLimitAndIncrementsThatCounter()
        {
            var context = NewContext();
            context.EntityAnalysisModel.Counters.MaxResponseElevation = 1000;
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit = 15;
            var rule = NewRule(responseElevation: 100);
            double highWaterMark = 0;

            context.ProcessResponseElevation(rule, ref highWaterMark, false);

            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value.Should().Be(15);
            context.EntityAnalysisModel.Counters.ResponseElevationFrequencyLimitCounter.Should().Be(1);
            context.EntityAnalysisModel.Counters.ResponseElevationValueGatewayLimitCounter.Should().Be(1);
        }

        [Fact]
        public void ProcessResponseElevationCopiesContentRedirectAndColoursFromTheRule()
        {
            var context = NewContext();
            context.EntityAnalysisModel.Counters.MaxResponseElevation = 1000;
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit = 1000;
            var rule = NewRule(responseElevation: 10);
            rule.ResponseElevationContent = "Blocked";
            rule.ResponseElevationRedirect = "https://example.test/blocked";
            rule.ResponseElevationForeColor = "#000000";
            rule.ResponseElevationBackColor = "#ff0000";
            double highWaterMark = 0;

            context.ProcessResponseElevation(rule, ref highWaterMark, false);

            var elevation = context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation;
            elevation.Content.Should().Be("Blocked");
            elevation.Redirect.Should().Be("https://example.test/blocked");
            elevation.ForeColor.Should().Be("#000000");
            elevation.BackColor.Should().Be("#ff0000");
        }

        [Fact]
        public void ProcessResponseElevationDoesNotAddToTheResponseElevationLimitQueue()
        {
            var context = NewContext();
            context.EntityAnalysisModel.Counters.MaxResponseElevation = 1000;
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit = 1000;
            context.EntityAnalysisModel.Flags.EnableResponseElevationLimit = true;
            var rule = NewRule(responseElevation: 10);
            double highWaterMark = 0;

            context.ProcessResponseElevation(rule, ref highWaterMark, false);

            context.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Should().BeEmpty();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value.Should().Be(10);
        }

        [Fact]
        public void ActivationRuleResponseElevationAddToCountersAddsOneLimitEntryWhenTheLimitIsEnabled()
        {
            var context = NewContext();
            context.EntityAnalysisModel.Flags.EnableResponseElevationLimit = true;
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value = 10;

            context.ActivationRuleResponseElevationAddToCounters();

            context.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Should().ContainSingle()
                .Which.Value.Should().Be(10);
        }

        [Fact]
        public void ActivationRuleResponseElevationAddToCountersAddsNoLimitEntryWhenTheLimitIsNotEnabled()
        {
            var context = NewContext();
            context.EntityAnalysisModel.Flags.EnableResponseElevationLimit = false;
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value = 10;

            context.ActivationRuleResponseElevationAddToCounters();

            context.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Should().BeEmpty();
            context.EntityAnalysisModel.ConcurrentQueues.BillingResponseElevationJournal.Should().ContainSingle();
        }

        [Fact]
        public void ActivationRuleResponseElevationAddToCountersAddsNoLimitEntryWhenElevationIsZero()
        {
            var context = NewContext();
            context.EntityAnalysisModel.Flags.EnableResponseElevationLimit = true;
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value = 0;

            context.ActivationRuleResponseElevationAddToCounters();

            context.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Should().BeEmpty();
        }

        [Fact]
        public void ActivationRuleCountsAndArchiveHighWatermarkDoesNothingWhenSuppressed()
        {
            var context = NewContext();
            var rule = NewRule(7);
            var count = 0;
            int? prevailingId = null;
            string prevailingName = null!;

            context.ActivationRuleCountsAndArchiveHighWatermark(rule, true, ref count, ref prevailingId,
                ref prevailingName);

            count.Should().Be(0);
            prevailingId.Should().BeNull();
        }

        [Fact]
        public void ActivationRuleCountsAndArchiveHighWatermarkIncrementsCountAndSetsPrevailingWhenVisible()
        {
            var context = NewContext();
            var rule = NewRule(7);
            rule.Name = "Rule7";
            var count = 0;
            int? prevailingId = null;
            string prevailingName = null!;

            context.ActivationRuleCountsAndArchiveHighWatermark(rule, false, ref count, ref prevailingId,
                ref prevailingName);

            count.Should().Be(1);
            prevailingId.Should().Be(7);
            prevailingName.Should().Be("Rule7");
        }

        [Fact]
        public void ActivationRuleCountsAndArchiveHighWatermarkDoesNotIncrementCountWhenNotVisible()
        {
            var context = NewContext();
            var rule = NewRule(7, false);
            var count = 0;
            int? prevailingId = null;
            string prevailingName = null!;

            context.ActivationRuleCountsAndArchiveHighWatermark(rule, false, ref count, ref prevailingId,
                ref prevailingName);

            count.Should().Be(0);
            prevailingId.Should().BeNull();
            prevailingName.Should().BeNull();
        }

        [Fact]
        public void ActivationRuleCountsAndArchiveHighWatermarkAccumulatesAcrossMultipleVisibleRules()
        {
            var context = NewContext();
            var first = NewRule();
            var second = NewRule(2);
            var count = 0;
            int? prevailingId = null;
            string prevailingName = null!;

            context.ActivationRuleCountsAndArchiveHighWatermark(first, false, ref count, ref prevailingId,
                ref prevailingName);
            context.ActivationRuleCountsAndArchiveHighWatermark(second, false, ref count, ref prevailingId,
                ref prevailingName);

            count.Should().Be(2);
            prevailingId.Should().Be(2);
        }

        private static void AddOverrideKey(Context context, string name)
        {
            context.Snapshot.EntityAnalysisModelRequestXPaths.Add(
                new EntityAnalysisModelRequestXPath
                {
                    Name = name,
                    EnableOverride = true
                });
        }

        [Fact]
        public void ActivationRuleGetOverridesIgnoresARuleThatIsNotEnabledForOverride()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddRule(context, "RuleA", enableOverride: false);
            AddOverride(context, "CardFingerprint", "cdb7", "RuleA", EntityAnalysisModelOverrideKind.Suppress);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.ActivationRules.Should().BeEmpty(
                "a rule that has not opted in to being overridden must not be overridable by data alone");
        }

        [Fact]
        public void ActivationRuleGetOverridesIgnoresAForceOnARuleThatIsNotEnabledForForce()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddRule(context, "RuleA", enableForce: false);
            AddOverride(context, "CardFingerprint", "cdb7", "RuleA", EntityAnalysisModelOverrideKind.Force);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.ActivationRules.Should().BeEmpty(
                "forcing a rule that is not enabled for force would fire consequences the rule never permitted");
        }

        [Fact]
        public void ActivationRuleGetOverridesStillSuppressesARuleThatIsNotEnabledForForce()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddRule(context, "RuleA", enableForce: false);
            AddOverride(context, "CardFingerprint", "cdb7", "RuleA", EntityAnalysisModelOverrideKind.Suppress);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.KindFor("RuleA").Should().Be(EntityAnalysisModelOverrideKind.Suppress,
                "refusing force must not refuse suppression, which is the weaker action");
        }

        [Fact]
        public void ActivationRuleGetOverridesIgnoresARuleBoundToADifferentOverrideKey()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddOverrideKey(context, "UserId");
            AddRule(context, "BlacklistCard", overrideKey: "CardFingerprint");
            AddOverride(context, "UserId", "U123", "BlacklistCard", EntityAnalysisModelOverrideKind.Force);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("UserId", "U123");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.ActivationRules.Should().BeEmpty(
                "a rule declares the one key its overrides relate to, so a binding on another key is meaningless");
        }

        [Fact]
        public void ActivationRuleGetOverridesHonoursARuleBoundToItsOwnOverrideKey()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddRule(context, "BlacklistCard", overrideKey: "CardFingerprint");

            AddOverride(context, "CardFingerprint", "cdb7", "BlacklistCard",
                EntityAnalysisModelOverrideKind.Force);

            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.KindFor("BlacklistCard").Should().Be(EntityAnalysisModelOverrideKind.Force);
        }

        [Fact]
        public void ActivationRuleGetOverridesIgnoresARuleTheModelDoesNotHave()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");

            AddOverride(context, "CardFingerprint", "cdb7", "GoneAway",
                EntityAnalysisModelOverrideKind.Force);

            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.ActivationRules.Should().BeEmpty(
                "an override naming a rule that no longer exists must not resurrect anything");
        }

        private static void AddRule(Context context, string name, bool enableOverride = true,
            bool enableForce = true, string? overrideKey = null)
        {
            context.Snapshot.ModelActivationRules.Add(
                new EntityAnalysisModelActivationRule
                {
                    Name = name,
                    EnableOverride = enableOverride,
                    EnableForce = enableForce,
                    OverrideKey = overrideKey
                });
        }

        private static void AddOverride(Context context, string overrideKey, string overrideKeyValue,
            string? activationRuleName, EntityAnalysisModelOverrideKind kind)
        {
            var overrides = context.Snapshot.EntityAnalysisModelOverrides;

            if (!overrides.TryGetValue(overrideKey, out var values))
            {
                values = new Dictionary<string, EntityAnalysisModelOverride>();
                overrides.Add(overrideKey, values);
            }

            if (!values.TryGetValue(overrideKeyValue, out var overrideBinding))
            {
                overrideBinding = new EntityAnalysisModelOverride();
                values.Add(overrideKeyValue, overrideBinding);
            }

            overrideBinding.Promote(activationRuleName, kind);
        }

        [Fact]
        public void ActivationRuleGetOverridesReturnsNoOverridesWhenNoOverrideXPathsAreConfigured()
        {
            var context = NewContext();

            var outcome = context.ActivationRuleGetOverrides();

            outcome.AllActivationRules.Should().BeNull();
            outcome.ActivationRules.Should().BeEmpty();
        }

        [Fact]
        public void ActivationRuleGetOverridesReturnsNoOverridesWhenTheOverrideKeyIsNotInThePayload()
        {
            var context = NewContext();
            AddOverrideKey(context, "Country");
            AddOverride(context, "Country", "IR", null, EntityAnalysisModelOverrideKind.Suppress);

            var outcome = context.ActivationRuleGetOverrides();

            outcome.AllActivationRules.Should().BeNull();
        }

        [Fact]
        public void ActivationRuleGetOverridesSuppressesAllActivationRulesWhenTheValueIsOverridden()
        {
            var context = NewContext();
            AddOverrideKey(context, "Country");
            AddOverride(context, "Country", "IR", null, EntityAnalysisModelOverrideKind.Suppress);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("Country", "IR");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.AllActivationRules.Should().Be(EntityAnalysisModelOverrideKind.Suppress);
            outcome.KindFor("AnyRule").Should().Be(EntityAnalysisModelOverrideKind.Suppress);
        }

        [Fact]
        public void ActivationRuleGetOverridesStaysSuppressedWhenALaterKeyIsNotSuppressed()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddOverrideKey(context, "UserId");
            AddOverride(context, "CardFingerprint", "cdb7", null, EntityAnalysisModelOverrideKind.Suppress);
            AddOverride(context, "UserId", "U999", null, EntityAnalysisModelOverrideKind.Suppress);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("UserId", "U123");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.AllActivationRules.Should().Be(EntityAnalysisModelOverrideKind.Suppress);
        }

        [Fact]
        public void ActivationRuleGetOverridesIsSuppressedWhenOnlyALaterKeyIsSuppressed()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddOverrideKey(context, "UserId");
            AddOverride(context, "CardFingerprint", "cdb7", null, EntityAnalysisModelOverrideKind.Suppress);
            AddOverride(context, "UserId", "U999", null, EntityAnalysisModelOverrideKind.Suppress);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "aaaa");
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("UserId", "U999");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.AllActivationRules.Should().Be(EntityAnalysisModelOverrideKind.Suppress);
        }

        [Fact]
        public void ActivationRuleGetOverridesIsNotSuppressedWhenNoKeyIsSuppressed()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddOverrideKey(context, "UserId");
            AddOverride(context, "CardFingerprint", "cdb7", null, EntityAnalysisModelOverrideKind.Suppress);
            AddOverride(context, "UserId", "U999", null, EntityAnalysisModelOverrideKind.Suppress);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "aaaa");
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("UserId", "U123");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.AllActivationRules.Should().BeNull();
        }

        [Fact]
        public void ActivationRuleGetOverridesUnionsActivationRuleOverridesAcrossKeys()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddOverrideKey(context, "UserId");
            AddRule(context, "RuleA");
            AddRule(context, "RuleB");
            AddRule(context, "RuleC");
            AddOverride(context, "CardFingerprint", "cdb7", "RuleA", EntityAnalysisModelOverrideKind.Suppress);
            AddOverride(context, "CardFingerprint", "cdb7", "RuleB", EntityAnalysisModelOverrideKind.Suppress);
            AddOverride(context, "UserId", "U123", "RuleB", EntityAnalysisModelOverrideKind.Suppress);
            AddOverride(context, "UserId", "U123", "RuleC", EntityAnalysisModelOverrideKind.Suppress);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("UserId", "U123");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.ActivationRules.Keys.Should().BeEquivalentTo("RuleA", "RuleB", "RuleC");
        }

        [Fact]
        public void ActivationRuleGetOverridesLetsForceWinOverSuppressAcrossKeys()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddOverrideKey(context, "UserId");
            AddRule(context, "RuleA");
            AddOverride(context, "CardFingerprint", "cdb7", "RuleA", EntityAnalysisModelOverrideKind.Suppress);
            AddOverride(context, "UserId", "U123", "RuleA", EntityAnalysisModelOverrideKind.Force);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("UserId", "U123");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.KindFor("RuleA").Should().Be(EntityAnalysisModelOverrideKind.Force);
        }

        [Fact]
        public void ActivationRuleGetOverridesLetsForceWinOverAnAllActivationRulesSuppress()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddOverride(context, "CardFingerprint", "cdb7", null, EntityAnalysisModelOverrideKind.Suppress);
            AddRule(context, "RuleA");
            AddRule(context, "RuleB");
            AddOverride(context, "CardFingerprint", "cdb7", "RuleA", EntityAnalysisModelOverrideKind.Force);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.KindFor("RuleA").Should().Be(EntityAnalysisModelOverrideKind.Force);
            outcome.KindFor("RuleB").Should().Be(EntityAnalysisModelOverrideKind.Suppress);
        }

        [Fact]
        public void ActivationRuleGetOverridesFallsBackToTheAllActivationRulesOverride()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddOverride(context, "CardFingerprint", "cdb7", null, EntityAnalysisModelOverrideKind.Force);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.KindFor("AnyRule").Should().Be(EntityAnalysisModelOverrideKind.Force);
        }

        [Fact]
        public void ActivationRuleGetOverridesDoesNotLetAModelLevelForceReachARuleThatIsNotEnabledForForce()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddRule(context, "OptedIn");
            AddRule(context, "NotOptedIn", enableForce: false);
            AddOverride(context, "CardFingerprint", "cdb7", null, EntityAnalysisModelOverrideKind.Force);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.KindFor("OptedIn").Should().Be(EntityAnalysisModelOverrideKind.Force);
            outcome.KindFor("NotOptedIn").Should().BeNull(
                "Enable Force is opt in at the rule, and a model level Force must not bypass it");
        }

        [Fact]
        public void ActivationRuleGetOverridesDoesNotLetAModelLevelOverrideReachARuleBoundToAnotherOverrideKey()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddRule(context, "Unbound");
            AddRule(context, "BoundElsewhere", overrideKey: "UserId");
            AddOverride(context, "CardFingerprint", "cdb7", null, EntityAnalysisModelOverrideKind.Suppress);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.KindFor("Unbound").Should().Be(EntityAnalysisModelOverrideKind.Suppress);
            outcome.KindFor("BoundElsewhere").Should().BeNull(
                "a rule declares the one key its overrides relate to, which a model level override on another key must respect");
        }

        [Fact]
        public void ActivationRuleGetOverridesDoesNotLetAModelLevelOverrideReachARuleThatIsNotEnabledForOverride()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");
            AddRule(context, "Open");
            AddRule(context, "Closed", enableOverride: false);
            AddOverride(context, "CardFingerprint", "cdb7", null, EntityAnalysisModelOverrideKind.Suppress);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.KindFor("Open").Should().Be(EntityAnalysisModelOverrideKind.Suppress);
            outcome.KindFor("Closed").Should().BeNull();
        }

        [Fact]
        public void ActivationRuleGetOverridesIgnoresXPathsThatDoNotHaveOverrideEnabled()
        {
            var context = NewContext();

            context.Snapshot.EntityAnalysisModelRequestXPaths.Add(
                new EntityAnalysisModelRequestXPath
                {
                    Name = "Country",
                    EnableOverride = false
                });

            AddOverride(context, "Country", "IR", null, EntityAnalysisModelOverrideKind.Suppress);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("Country", "IR");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.AllActivationRules.Should().BeNull();
        }

        [Fact]
        public void ActivationRuleGetOverridesDoesNotThrowWhenDependenciesHaveNotSynchronised()
        {
            var context = NewContext();
            AddOverrideKey(context, "CardFingerprint");

            context.EntityAnalysisModel.PublishSnapshot(
                new ModelSnapshotBuilder(context.Snapshot) { EntityAnalysisModelOverrides = null }.Build());

            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("CardFingerprint", "cdb7");

            var outcome = context.ActivationRuleGetOverrides();

            outcome.AllActivationRules.Should().BeNull();
            outcome.ActivationRules.Should().BeEmpty();
        }
    }
}