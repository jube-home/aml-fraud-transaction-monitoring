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

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Governance.Models;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Service.Query.AskJoobyRunMonitor;
using Jube.Service.Query.AskJoobyRunMonitor.Models;
using Jube.Service.AskJoobyTurnControl;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery.Models;

namespace Jube.Test.AskJooby.TurnControl
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyAbandonedTurnSweepTests(DatabaseFixture fx) : AskJoobyTurnControlFixtureBase(fx)
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        [Fact]
        public async Task ATurnWhoseHeartbeatLapsedIsClosedAsAbandonedWithItsChildrenAndOpenToolCallsAsync()
        {
            var (tenant, owner, administrator, conversation) = await SeedAsync();
            var stale = DateTime.UtcNow.AddMinutes(-10);
            var dead = await LiveRunAsync(tenant, owner, conversation, stale);
            var alive = await LiveRunAsync(tenant, owner, conversation, DateTime.UtcNow);

            int child;
            int grandchild;
            int tool;

            await using (var db = Fixture.GetDbContext())
            {
                child = await db.InsertWithInt32IdentityAsync(new AskJoobyRun
                {
                    AskJoobyConversationId = conversation, ParentAskJoobyRunId = dead, TenantRegistryId = tenant,
                    AgentType = "child", Depth = 1, StatusId = (byte)AskJoobyRunStatus.Running,
                    CreatedDate = stale, CreatedUser = owner
                });

                grandchild = await db.InsertWithInt32IdentityAsync(new AskJoobyRun
                {
                    AskJoobyConversationId = conversation, ParentAskJoobyRunId = child, TenantRegistryId = tenant,
                    AgentType = "grandchild", Depth = 2, StatusId = (byte)AskJoobyRunStatus.Running,
                    CreatedDate = stale, CreatedUser = owner
                });

                tool = await db.InsertWithInt32IdentityAsync(new AskJoobyToolCall
                {
                    AskJoobyRunId = grandchild, ToolName = "RunSqlQuery", StatusId = (byte)AskJoobyToolCallStatus.Running,
                    CreatedDate = stale
                });
            }

            await using var sweepDb = Fixture.GetApplicationDbContext();

            var closed = await AskJoobyAbandonedTurnSweep.RunAsync(sweepDb);

            closed.Should().BeGreaterOrEqualTo(1);

            var deadRow = await RunRowAsync(dead);

            deadRow.StopReasonId.Should().Be(Reason(TurnStopReason.Abandoned));
            deadRow.StatusId.Should().Be((byte)AskJoobyRunStatus.Failed);
            (await RunRowAsync(child)).StatusId.Should().Be((byte)AskJoobyRunStatus.Failed);
            (await RunRowAsync(grandchild)).StatusId.Should().Be((byte)AskJoobyRunStatus.Failed);

            await using var read = Fixture.GetDbContext();

            (await read.AskJoobyToolCall.Where(w => w.Id == tool).Select(s => s.StatusId).FirstAsync())
                .Should().Be((byte)AskJoobyToolCallStatus.Failed);

            var liveRow = await RunRowAsync(alive);

            liveRow.StatusId.Should().Be((byte)AskJoobyRunStatus.Running, "a turn with a fresh heartbeat is left alone");
            liveRow.StopReasonId.Should().BeNull();

            await using var monitorDb = Fixture.GetApplicationDbContext();
            var monitor = await AskJoobyRunMonitorService.CreateAsync(monitorDb, administrator, TestLog.NoOp, localizers);
            var listed = await monitor.ListAsync(null);
            var states = listed.Rows.ToDictionary(k => k.RootRunId, v => v.StateId);

            states[dead].Should().Be((int)AskJoobyRunMonitorState.Abandoned);
            states[alive].Should().Be((int)AskJoobyRunMonitorState.Live);
        }

        [Fact]
        public async Task ASweepIsIdempotentAndLeavesFinishedTurnsAloneAsync()
        {
            var (tenant, owner, _, conversation) = await SeedAsync();
            var finished = await LiveRunAsync(tenant, owner, conversation, DateTime.UtcNow.AddMinutes(-30),
                AskJoobyRunStatus.Completed, 1);
            var dead = await LiveRunAsync(tenant, owner, conversation, DateTime.UtcNow.AddMinutes(-30));

            await using var sweepDb = Fixture.GetApplicationDbContext();

            await AskJoobyAbandonedTurnSweep.RunAsync(sweepDb);
            await AskJoobyAbandonedTurnSweep.RunAsync(sweepDb);

            (await RunRowAsync(finished)).StopReasonId.Should().Be((byte)1);
            (await RunRowAsync(dead)).StopReasonId.Should().Be(Reason(TurnStopReason.Abandoned));
        }
    }
}
