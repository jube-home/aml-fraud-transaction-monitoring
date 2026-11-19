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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Control;
using Jube.Service.AskJoobyTurnControl;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.AskJooby.TurnControl
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyTurnClaimTests(DatabaseFixture fx) : AskJoobyTurnControlFixtureBase(fx)
    {
        private string connectionString => Fixture.ApplicationConnectionString;

        private Task<AskJoobyTurnSupervisor?> BeginAsync(LiveTurnRegistry registry, int tenant, string user,
            int conversation)
        {
            return AskJoobyTurnSupervisor.TryBeginAsync(connectionString, registry, TestLog.NoOp, conversation, tenant,
                user, 1);
        }

        [Fact]
        public async Task OnlyOneOfManyConcurrentStartersClaimsTheConversationAsync()
        {
            var (tenant, owner, _, conversation) = await SeedAsync();
            var registry = new LiveTurnRegistry();

            var attempts = await Task.WhenAll(Enumerable.Range(0, 8)
                .Select(_ => Task.Run(() => BeginAsync(registry, tenant, owner, conversation))));

            try
            {
                attempts.Count(c => c is not null).Should().Be(1, "the claim is one conditional update");
            }
            finally
            {
                foreach (var attempt in attempts.Where(w => w is not null))
                {
                    await attempt!.DisposeAsync();
                }
            }
        }

        [Fact]
        public async Task AHeldClaimIsVisibleToOtherNodesAndReleasedWhenTheTurnEndsAsync()
        {
            var (tenant, owner, _, conversation) = await SeedAsync();
            var registry = new LiveTurnRegistry();

            (await AskJoobyTurnSupervisor.IsHeldAsync(connectionString, TestLog.NoOp, conversation, tenant))
                .Should().BeFalse();

            var held = await BeginAsync(registry, tenant, owner, conversation);

            held.Should().NotBeNull();
            (await AskJoobyTurnSupervisor.IsHeldAsync(connectionString, TestLog.NoOp, conversation, tenant))
                .Should().BeTrue();
            (await BeginAsync(new LiveTurnRegistry(), tenant, owner, conversation)).Should().BeNull();

            await held!.DisposeAsync();

            (await AskJoobyTurnSupervisor.IsHeldAsync(connectionString, TestLog.NoOp, conversation, tenant))
                .Should().BeFalse();

            var again = await BeginAsync(registry, tenant, owner, conversation);

            again.Should().NotBeNull();

            await again!.DisposeAsync();
        }

        [Fact]
        public async Task AClaimWhoseHolderStoppedHeartbeatingCanBeTakenOverAsync()
        {
            var (tenant, owner, _, conversation) = await SeedAsync();

            await using (var db = Fixture.GetDbContext())
            {
                await db.AskJoobyConversation.Where(w => w.Id == conversation)
                    .Set(s => s.TurnClaimToken, "deadnode")
                    .Set(s => s.TurnClaimDate, Sql.CurrentTimestampUtc.AddSeconds(-(TurnLiveness.StaleSeconds + 5)))
                    .UpdateAsync();
            }

            (await AskJoobyTurnSupervisor.IsHeldAsync(connectionString, TestLog.NoOp, conversation, tenant))
                .Should().BeFalse("a claim past the stale threshold is not a live turn");

            var taken = await BeginAsync(new LiveTurnRegistry(), tenant, owner, conversation);

            taken.Should().NotBeNull();

            await taken!.DisposeAsync();
        }

        [Fact]
        public async Task AnotherTenantCannotClaimOrSeeAConversationsTurnAsync()
        {
            var (tenant, owner, _, conversation) = await SeedAsync();
            var (otherTenant, otherUser) = await Scenario.SeedTenantAsync();

            (await BeginAsync(new LiveTurnRegistry(), otherTenant, otherUser, conversation)).Should().BeNull();

            var held = await BeginAsync(new LiveTurnRegistry(), tenant, owner, conversation);

            (await AskJoobyTurnSupervisor.IsHeldAsync(connectionString, TestLog.NoOp, conversation, otherTenant))
                .Should().BeFalse();

            await held!.DisposeAsync();
        }

        [Fact]
        public async Task EndingTheTurnConsumesCommandsLeftBehindAsync()
        {
            var (tenant, owner, _, conversation) = await SeedAsync();
            var registry = new LiveTurnRegistry();
            var held = await BeginAsync(registry, tenant, owner, conversation);

            await using (var db = Fixture.GetDbContext())
            {
                await db.InsertAsync(new Jube.Data.Poco.AskJoobyTurnCommand
                {
                    TenantRegistryId = tenant, AskJoobyConversationId = conversation,
                    KindId = (short)Jube.Data.Repository.Models.AskJoobyTurnCommandKind.Stop,
                    CreatedDate = DateTime.UtcNow, CreatedUser = owner, Deleted = 0
                });
            }

            await held!.DisposeAsync();

            (await CommandsAsync(conversation)).Should().OnlyContain(c => c.ConsumedDate != null,
                "a stop that arrives as the turn ends must not stop the next turn");
        }
    }
}
