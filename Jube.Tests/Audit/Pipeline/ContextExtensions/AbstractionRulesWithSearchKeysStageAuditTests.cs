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
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Test.Audit.Pipeline.Support;
using Xunit;

namespace Jube.Test.Audit.Pipeline.ContextExtensions
{
    [Trait("Category", "Unit")]
    public sealed class AbstractionRulesWithSearchKeysStageAuditTests
    {
        private static readonly DateTime now = AbstractionStageHarness.Now;

        private static AbstractionStageHarness CountAndSum(string interval = "d", int intervalValue = 1)
        {
            var harness = new AbstractionStageHarness();
            harness.AddRule("Count", 1, interval: interval, intervalValue: intervalValue);
            harness.AddRule("Sum", 3, interval: interval, intervalValue: intervalValue, functionKey: "Amount");

            return harness;
        }

        [Fact]
        public async Task TheCurrentTransactionIsCountedAndSummedWithTheCachedHistoryAsync()
        {
            var harness = CountAndSum();
            await harness.SeedAsync("AccountId", "A1", 10, now.AddHours(-3));
            await harness.SeedAsync("AccountId", "A1", 20, now.AddHours(-2));
            await harness.SeedAsync("AccountId", "A1", 30, now.AddHours(-1));
            var context = harness.NewAccountContext("A1", 40);

            await context.ExecuteAbstractionRulesWithSearchKeysAsync();

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Count"].Should().Be(4);
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Sum"].Should().Be(100);
        }

        [Fact]
        public async Task
            BothEndsOfTheWindowAreInclusiveSoAnEntryExactlyOnTheStartIsCountedAndOneMillisecondOlderIsNotAsync()
        {
            var harness = CountAndSum("h", 2);
            await harness.SeedAsync("AccountId", "A1", 1, now.AddHours(-2));
            await harness.SeedAsync("AccountId", "A1", 100, now.AddHours(-2).AddMilliseconds(-1));
            var context = harness.NewAccountContext("A1", 10);

            await context.ExecuteAbstractionRulesWithSearchKeysAsync();

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Count"].Should().Be(2);
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Sum"].Should().Be(11);
        }

        [Fact]
        public async Task TheFirstTransactionOfAnAccountIsStillCountedAndItsJournalWriteIsQueuedAsync()
        {
            var harness = CountAndSum();
            var context = harness.NewAccountContext("A-new", 40);

            await context.ExecuteAbstractionRulesWithSearchKeysAsync();

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Count"].Should().Be(1);
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Sum"].Should().Be(40);
            context.PendingWriteTasks.Should().NotBeEmpty();

            await Task.WhenAll(context.PendingWriteTasks);
            (await harness.Cache.CachePayloadRepository.JournalHoldsEntryAsync(7, harness.Model.Instance.Guid,
                    "AccountId", "A-new", now,
                    context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid))
                .Should().BeTrue();
        }

        [Fact]
        public async Task AJournalEntryWhosePayloadIsNoLongerStoredIsSkippedWithoutAnErrorAsync()
        {
            var harness = CountAndSum();
            await harness.SeedAsync("AccountId", "A1", 10, now.AddHours(-3));
            await harness.SeedAsync("AccountId", "A1", 20, now.AddHours(-2));
            await harness.SeedAsync("AccountId", "A1", 30, now.AddHours(-1), false);
            var context = harness.NewAccountContext("A1", 40);

            await context.ExecuteAbstractionRulesWithSearchKeysAsync();

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Count"].Should().Be(3);
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Sum"].Should().Be(70);
            harness.Log.Entries.Should().NotContain(e => e.Level == "ERROR");
        }

        [Fact]
        public async Task WithTheCacheDisabledNothingIsReadOrWrittenAndNoAbstractionIsProducedAsync()
        {
            var harness = new AbstractionStageHarness(false);
            harness.AddRule("Count", 1);
            var calls = 0;
            harness.Resp.OnCall = _ => calls++;
            var context = harness.NewAccountContext("A1", 40);

            await context.ExecuteAbstractionRulesWithSearchKeysAsync();

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction.Should().BeEmpty();
            context.PendingWriteTasks.Should().BeEmpty();
            calls.Should().Be(0);
        }

        [Fact]
        public async Task OnlyTheSearchKeysPresentInThePayloadAreReadAndRulesOnAnAbsentKeyAggregateToZeroAsync()
        {
            var harness = new AbstractionStageHarness(true, "AccountId", "DeviceId");
            harness.AddRule("AccountCount", 1);
            harness.AddRule("DeviceCount", 1, searchKey: "DeviceId");
            await harness.SeedAsync("AccountId", "A1", 10, now.AddHours(-1));
            await harness.SeedAsync("DeviceId", "D1", 10, now.AddHours(-1));
            var context = harness.NewAccountContext("A1", 40);

            await context.ExecuteAbstractionRulesWithSearchKeysAsync();

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["AccountCount"].Should().Be(2);
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["DeviceCount"].Should().Be(0);
        }

        [Fact]
        public async Task ARuleWhoseDelegateThrowsDoesNotStopTheNextRuleOrTheInvocationAsync()
        {
            var harness = new AbstractionStageHarness();
            harness.AddRule("Broken", 1, match: (_, _, _, _, _, _) => throw new InvalidOperationException("boom"));
            harness.AddRule("Count", 1);
            await harness.SeedAsync("AccountId", "A1", 10, now.AddHours(-1));
            var context = harness.NewAccountContext("A1", 40);

            await context.ExecuteAbstractionRulesWithSearchKeysAsync();

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Count"].Should().Be(2);
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Broken"].Should().Be(0);
        }

        [Fact]
        public async Task AFailedSortedSetReadForOneKeyZeroesItsRulesLogsTheKeyAndLeavesTheOtherKeyAsync()
        {
            var harness = new AbstractionStageHarness(true, "AccountId", "DeviceId");
            harness.AddRule("AccountCount", 1);
            harness.AddRule("DeviceCount", 1, searchKey: "DeviceId");
            await harness.SeedAsync("DeviceId", "D1", 10, now.AddHours(-1));
            var context = harness.NewContext(p =>
            {
                p.Add("AccountId", "A1");
                p.Add("DeviceId", "D1");
                p.Add("Amount", 40d);
                p.Add(AbstractionStageHarness.DateName, now);
            });
            harness.Resp.ThrowOnMethod = "SortedSetRangeByRankWithScoresAsync";

            await context.ExecuteAbstractionRulesWithSearchKeysAsync();

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["AccountCount"].Should().Be(0);
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["DeviceCount"].Should().Be(2);
            harness.Log.Entries.Should().ContainSingle(e => e.Level == "ERROR" && e.Message.Contains("AccountId"));
        }

        [Fact]
        public async Task ACacheBackedRuleTakesItsValueFromTheCacheAndACacheMissMeansZeroAsync()
        {
            var harness = new AbstractionStageHarness(true, "AccountId");
            harness.CacheBackedKey("AccountId");
            harness.AddRule("Stored", 1);
            harness.AddRule("Missing", 1);
            harness.Cache.CacheAbstractionRepository =
                new Jube.Cache.Resp.CacheAbstractionRepository(harness.Resp, harness.Log);
            await harness.Cache.CacheAbstractionRepository.UpsertAsync(harness.Model.Instance.TenantRegistryId,
                harness.Model.Instance.Guid, "AccountId", "A1", "Stored", 12.5);
            var context = harness.NewAccountContext("A1", 40);

            await context.ExecuteAbstractionRulesWithSearchKeysAsync();

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Stored"].Should().Be(12.5);
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Missing"].Should().Be(0);
        }
    }
}