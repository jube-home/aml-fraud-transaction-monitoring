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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Settings;
using Jube.Data.Poco;
using Jube.Data.Query.GetAskJoobyAutomatedSpendQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Service.Query.AskJoobyAutomatedBudget;
using Jube.Service.Query.CaseNarrative;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Service.Query.CaseNarrative;
using Jube.Test.Service.Repository.CaseNote;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyAutomatedBudget
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobyAutomatedBudgetServiceTests(DatabaseFixture fx)
    {
        private async Task<int> TenantAsync(string user)
        {
            await using var dbContext = fx.GetDbContext();

            return (await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, user))!.Value;
        }

        private async Task<int> SpendAsync(string user, AskJoobyConversationOrigin origin, int inputTokens,
            int outputTokens = 0, int? cachedInputTokens = null, double? cost = null)
        {
            await using var dbContext = fx.GetDbContext();
            var tenant = (await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, user))!.Value;

            var conversation = await new AskJoobyConversationRepository(dbContext, tenant, user)
                .InsertAsync(new AskJoobyConversation { OriginId = (byte)origin });

            var run = await new AskJoobyRunRepository(dbContext).InsertAsync(new AskJoobyRun
            {
                AskJoobyConversationId = conversation.Id,
                TenantRegistryId = tenant,
                AgentType = "general",
                Depth = 0,
                CreatedUser = user
            });

            await new AskJoobyModelCallRepository(dbContext).InsertAsync(new AskJoobyModelCall
            {
                AskJoobyRunId = run.Id,
                InputTokens = inputTokens,
                OutputTokens = outputTokens,
                CachedInputTokens = cachedInputTokens
            });

            if (cost is not null)
            {
                await new AskJoobyTurnCostRepository(dbContext).InsertAsync(new AskJoobyTurnCost
                {
                    AskJoobyRunId = run.Id,
                    InputTokens = inputTokens,
                    OutputTokens = outputTokens,
                    TotalCost = cost
                });
            }

            return conversation.Id;
        }

        private async Task AgeAsync(params int[] conversationIds)
        {
            await using var dbContext = fx.GetDbContext();
            var old = DateTime.UtcNow.AddDays(-3);

            var runIds = await dbContext.AskJoobyRun
                .Where(w => w.AskJoobyConversationId != null &&
                            conversationIds.Contains(w.AskJoobyConversationId.Value))
                .Select(s => s.Id).ToListAsync();

            await dbContext.AskJoobyModelCall
                .Where(w => w.AskJoobyRunId != null && runIds.Contains(w.AskJoobyRunId.Value))
                .Set(s => s.CreatedDate, old).UpdateAsync();

            await dbContext.AskJoobyTurnCost
                .Where(w => w.AskJoobyRunId != null && runIds.Contains(w.AskJoobyRunId.Value))
                .Set(s => s.CreatedDate, old).UpdateAsync();

            await dbContext.AskJoobyConversation.Where(w => conversationIds.Contains(w.Id))
                .Set(s => s.CreatedDate, old).UpdateAsync();
        }

        private async Task<GetAskJoobyAutomatedSpendQueryDto> SpentAsync(int tenant, AskJoobyConversationOrigin origin)
        {
            await using var dbContext = fx.GetDbContext();

            return await new GetAskJoobyAutomatedSpendQuery(dbContext)
                .ExecuteAsync(tenant, (byte)origin, DateTime.UtcNow.AddHours(-24));
        }

        [Fact]
        public async Task SpendIsSummedForTheTenantTheOriginAndTheLastDayOnlyAsync()
        {
            var user = fx.Seed.UserWithPermission;
            var tenant = await TenantAsync(user);
            var before = await SpentAsync(tenant, AskJoobyConversationOrigin.CaseTriage);

            var counted = await SpendAsync(user, AskJoobyConversationOrigin.CaseTriage, 1000, 200, 400, 0.25);
            var alsoCounted = await SpendAsync(user, AskJoobyConversationOrigin.CaseTriage, 50, 5);
            var otherOrigin = await SpendAsync(user, AskJoobyConversationOrigin.ProcessStep, 7000, 700, cost: 9);
            var otherTenant = await SpendAsync(fx.Seed.UserTenantB, AskJoobyConversationOrigin.CaseTriage, 8000, 800,
                cost: 9);
            var tooOld = await SpendAsync(user, AskJoobyConversationOrigin.CaseTriage, 9000, 900, cost: 9);

            try
            {
                await AgeAsync(tooOld);

                var after = await SpentAsync(tenant, AskJoobyConversationOrigin.CaseTriage);

                (after.InputTokens - before.InputTokens).Should().Be(1050);
                (after.OutputTokens - before.OutputTokens).Should().Be(205);
                (after.CachedInputTokens - before.CachedInputTokens).Should().Be(400);
                (after.Cost - before.Cost).Should().BeApproximately(0.25, 0.000001);
                (after.CostedTurns - before.CostedTurns).Should().Be(1);
            }
            finally
            {
                await AgeAsync(counted, alsoCounted, otherOrigin, otherTenant, tooOld);
            }
        }

        [Fact]
        public async Task ATenantThatHasSpentNothingReadsAsZeroAsync()
        {
            var spend = await SpentAsync(int.MaxValue, AskJoobyConversationOrigin.CaseNarrative);

            spend.InputTokens.Should().Be(0);
            spend.OutputTokens.Should().Be(0);
            spend.Cost.Should().Be(0);
            spend.CostedTurns.Should().Be(0);
        }

        [Fact]
        public async Task TheNarrativeJobStartsNoTurnOnceTheDailyBudgetIsSpentAndStartsAgainWhenTheSpendIsOldAsync()
        {
            var user = fx.Seed.UserWithPermission;
            await using var seed = await CaseNoteSeed.CreateAsync(fx, user, true);
            var agent = new FakeCaseNarrativeAgent();

            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["CaseNarrativeUsers"] = user,
                ["CaseNarrativeMaximumCases"] = "25",
                ["AskJoobyAutomatedDailyTokenBudget"] = "10000"
            });

            var job = new CaseNarrativeJob(fx.ConnectionString, environment, agent, TestLog.NoOp);
            var spent = await SpendAsync(user, AskJoobyConversationOrigin.CaseNarrative, 9000, 1000);

            try
            {
                await job.RunNarrativesAsync();

                // ReSharper disable once AccessToDisposedClosure
                agent.Calls.Should().NotContain(c => c.PageContext.Contains(seed.CaseKeyValue));
            }
            finally
            {
                await AgeAsync(spent);
            }

            await job.RunNarrativesAsync();

            // ReSharper disable once AccessToDisposedClosure
            agent.Calls.Should().ContainSingle(c => c.PageContext.Contains(seed.CaseKeyValue));
        }

        [Fact]
        public async Task AStartWithinTheIntervalIsSeenAndAnOlderOneIsNotAsync()
        {
            var user = fx.Seed.UserWithPermission;
            var conversation = await SpendAsync(user, AskJoobyConversationOrigin.ProcessStep, 1);

            try
            {
                await using var dbContext = fx.GetDbContext();
                var service = new AskJoobyAutomatedBudgetService(dbContext);

                (await service.StartedWithinAsync([user], AskJoobyConversationOrigin.ProcessStep,
                    TimeSpan.FromHours(1))).Should().BeTrue();

                (await service.StartedWithinAsync([fx.Seed.UserNoTenant], AskJoobyConversationOrigin.ProcessStep,
                    TimeSpan.FromHours(1))).Should().BeFalse();
            }
            finally
            {
                await AgeAsync(conversation);
            }

            await using var later = fx.GetDbContext();

            (await new AskJoobyAutomatedBudgetService(later).StartedWithinAsync([user],
                AskJoobyConversationOrigin.ProcessStep, TimeSpan.FromHours(1))).Should().BeFalse();
        }

        [Fact]
        public async Task TheCheckReadsTheSpendOfTheLastDayAgainstTheSettingsAsync()
        {
            var user = fx.Seed.UserWithPermission;
            var tenant = await TenantAsync(user);
            var spent = await SpendAsync(user, AskJoobyConversationOrigin.CaseTriage, 20000, 5000);

            try
            {
                await using var dbContext = fx.GetDbContext();

                var tight = AskJoobySettingsSnapshot.FromEnvironment(key =>
                    key == "AskJoobyAutomatedDailyTokenBudget" ? "25000" : null);

                var state = await new AskJoobyAutomatedBudgetService(dbContext)
                    .CheckAsync(tenant, AskJoobyConversationOrigin.CaseTriage, tight);

                state.Spent.Should().BeTrue();
                state.Used.Should().BeGreaterThanOrEqualTo(25000);
            }
            finally
            {
                await AgeAsync(spent);
            }
        }
    }
}