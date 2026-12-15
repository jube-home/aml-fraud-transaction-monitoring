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
using Jube.AskJooby.Governance.Models;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.AskJooby.TurnControl
{
    public abstract class AskJoobyTurnControlFixtureBase(DatabaseFixture fx) : IAsyncLifetime
    {
        public const int ControlPermission = 90;
        public const string WrapUpMarker = "WRAPPED-UP-FROM-EVIDENCE";

        protected DatabaseFixture Fixture { get; } = fx;
        protected TurnScenario Scenario { get; } = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await Scenario.DisposeAsync();
        }

        protected static Dictionary<string, string> Env(int wrapUpSeconds = 5, int pollSeconds = 1)
        {
            return new Dictionary<string, string>
            {
                ["AskJoobyWrapUpSeconds"] = wrapUpSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["AskJoobyStopPollSeconds"] = pollSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)
            };
        }

        protected static ScriptStep.ToolCall DifferentSql(int call)
        {
            return ScriptedModelClient.Sql($"SELECT {call} AS \"V\"");
        }

        protected async Task<(int Tenant, string Owner, string Administrator, int Conversation)> SeedAsync()
        {
            var (tenant, owner) = await Scenario.SeedTenantAsync();
            var administrator = await Scenario.SeedUserAsync(tenant, ControlPermission);
            var conversation = await Scenario.SeedConversationAsync(tenant, owner);

            return (tenant, owner, administrator, conversation);
        }

        protected async Task<int> RootRunAsync(int conversation)
        {
            var found = await TransientStep.HoldsAsync(async () =>
            {
                await using var db = Fixture.GetDbContext();

                return await db.AskJoobyRun.AnyAsync(w => w.AskJoobyConversationId == conversation
                                                          && w.ParentAskJoobyRunId == null);
            }, TimeSpan.FromSeconds(30));

            found.Should().BeTrue("the turn should have started a root run");

            await using var read = Fixture.GetDbContext();

            return await read.AskJoobyRun
                .Where(w => w.AskJoobyConversationId == conversation && w.ParentAskJoobyRunId == null)
                .OrderBy(o => o.Id).Select(s => s.Id).FirstAsync();
        }

        protected async Task<AskJoobyRun> RunRowAsync(int id)
        {
            await using var db = Fixture.GetDbContext();

            return await db.AskJoobyRun.Where(w => w.Id == id).FirstAsync();
        }

        protected async Task<List<AskJoobyTurnEvent>> EventsAsync(int root)
        {
            await using var db = Fixture.GetDbContext();

            return await db.AskJoobyTurnEvent.Where(w => w.AskJoobyRunId == root).OrderBy(o => o.Id).ToListAsync();
        }

        protected async Task<List<AskJoobyTurnCommand>> CommandsAsync(int conversation)
        {
            await using var db = Fixture.GetDbContext();

            return await db.AskJoobyTurnCommand.Where(w => w.AskJoobyConversationId == conversation)
                .OrderBy(o => o.Id).ToListAsync();
        }

        protected async Task<int> StillRunningAsync(int conversation)
        {
            await using var db = Fixture.GetDbContext();

            var runs = await db.AskJoobyRun.Where(w => w.AskJoobyConversationId == conversation).Select(s => s.Id)
                .ToListAsync();

            var running = await db.AskJoobyRun.CountAsync(w => runs.Contains(w.Id)
                                                               && w.StatusId == (byte)AskJoobyRunStatus.Running);

            var tools = await db.AskJoobyToolCall.CountAsync(w => runs.Contains(w.AskJoobyRunId!.Value)
                                                                  && w.StatusId ==
                                                                  (byte)AskJoobyToolCallStatus.Running);

            return running + tools;
        }

        protected async Task<int> LiveRunAsync(int tenant, string user, int conversation,
            DateTime? lastActivity = null, AskJoobyRunStatus status = AskJoobyRunStatus.Running, byte? stop = null)
        {
            await using var db = Fixture.GetDbContext();

            return await db.InsertWithInt32IdentityAsync(new AskJoobyRun
            {
                AskJoobyConversationId = conversation, TenantRegistryId = tenant, AgentType = "general", Depth = 0,
                Task = "a seeded turn", StatusId = (byte)status, CreatedDate = DateTime.UtcNow.AddMinutes(-10),
                LastActivityDate = lastActivity ?? DateTime.UtcNow, CreatedUser = user, StopReasonId = stop
            });
        }

        protected static byte Reason(TurnStopReason reason)
        {
            return (byte)reason;
        }
    }
}