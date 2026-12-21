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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Security;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.Exceptions.AskJoobyConversation;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.AskJooby.Resume
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyAnswerFlagTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly TurnScenario scenario = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        private async Task<(int Tenant, string User, TurnScenarioResult Turn, int MessageId)> AnsweredAsync()
        {
            var (tenant, _) = await scenario.SeedTenantAsync();
            var user = await scenario.SeedUserAsync(tenant, AskJoobyPermissions.Access, 44);

            var turn = await scenario.RunAsync(
                ScriptedModelClient.FromSteps(ScriptedModelClient.Sql("SELECT 1 AS \"V\"")),
                new Dictionary<string, string>(), tenantId: tenant, userName: user);

            await using var db = fx.GetDbContext();

            var message = await db.AskJoobyMessage
                .Where(w => w.AskJoobyConversationId == turn.ConversationId && w.RoleId == 2)
                .OrderByDescending(o => o.Id).FirstAsync();

            return (tenant, user, turn, message.Id);
        }

        private async Task<List<(short Kind, string Json)>> FlagEventsAsync(int rootRunId)
        {
            await using var db = fx.GetDbContext();

            return
            [
                .. (await db.AskJoobyTurnEvent
                    .Where(w => w.AskJoobyRunId == rootRunId && w.KindId == (short)AskJoobyTurnEventKind.UserFlag)
                    .ToListAsync())
                .Select(r => (r.KindId, r.DetailJson))
            ];
        }

        [Fact]
        public async Task FlaggingAnAnswerRecordsAUserFlagEventAndRaisesTheBadgeAsync()
        {
            var (_, user, turn, messageId) = await AnsweredAsync();

            var confirmation = await scenario.FlagAsync(user, turn.ConversationId!.Value, messageId);

            confirmation.Should().NotBeNullOrWhiteSpace();

            var events = await FlagEventsAsync(turn.RootRunId!.Value);

            events.Should().ContainSingle();
            events[0].Json.Should().Contain($"\"messageId\":{messageId}").And.Contain("NotWhatIAsked");

            await using var db = fx.GetDbContext();

            var flags = (await db.AskJoobyRun.FirstAsync(w => w.Id == turn.RootRunId)).HealthFlags!.Value;

            ((AskJoobyRunHealthFlag)flags).Should().HaveFlag(AskJoobyRunHealthFlag.NotWhatIAsked);
        }

        [Fact]
        public async Task FlaggingTheSameAnswerTwiceRecordsOneEventAsync()
        {
            var (_, user, turn, messageId) = await AnsweredAsync();

            await scenario.FlagAsync(user, turn.ConversationId!.Value, messageId);
            await scenario.FlagAsync(user, turn.ConversationId.Value, messageId);

            (await FlagEventsAsync(turn.RootRunId!.Value)).Should().ContainSingle();
        }

        [Fact]
        public async Task AnotherTenantsUserCannotFlagAnswersTheyDoNotOwnAsync()
        {
            var (_, _, turn, messageId) = await AnsweredAsync();

            var (otherTenant, _) = await scenario.SeedTenantAsync();
            var outsider = await scenario.SeedUserAsync(otherTenant, AskJoobyPermissions.Access);

            var act = () => scenario.FlagAsync(outsider, turn.ConversationId!.Value, messageId);

            await act.Should().ThrowAsync<NotFoundException>();
            (await FlagEventsAsync(turn.RootRunId!.Value)).Should().BeEmpty();
        }

        [Fact]
        public async Task AMessageThatIsNotAnAnswerOrDoesNotExistIsNotFoundAsync()
        {
            var (_, user, turn, _) = await AnsweredAsync();

            await using var db = fx.GetDbContext();

            var userMessage = await db.AskJoobyMessage
                .Where(w => w.AskJoobyConversationId == turn.ConversationId && w.RoleId == 1)
                .FirstAsync();

            var asUser = () => scenario.FlagAsync(user, turn.ConversationId!.Value, userMessage.Id);
            var missing = () => scenario.FlagAsync(user, turn.ConversationId!.Value, int.MaxValue);

            await asUser.Should().ThrowAsync<NotFoundException>();
            await missing.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task AUserWithoutTheAskJoobyPermissionIsForbiddenAsync()
        {
            var (tenant, _, turn, messageId) = await AnsweredAsync();

            var unpermitted = await scenario.SeedUserAsync(tenant);

            var act = () => scenario.FlagAsync(unpermitted, turn.ConversationId!.Value, messageId);

            await act.Should().ThrowAsync<ForbiddenException>();
        }
    }
}