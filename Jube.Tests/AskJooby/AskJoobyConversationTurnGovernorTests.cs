/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Security;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Service.AskJoobyConversation;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyConversationTurnGovernorTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string WrapUpMarker = "WRAPPED-UP-FROM-EVIDENCE";

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly string connectionString =
            Environment.GetEnvironmentVariable("JubeTestConnectionString")
            ?? Environment.GetEnvironmentVariable("ConnectionString")
            ?? throw new InvalidOperationException(
                "Set JubeTestConnectionString (or ConnectionString) to run database-backed tests.");

        private readonly List<int> createdConversationIds = [];
        private readonly List<int> createdRoleIds = [];
        private readonly List<int> createdTenantIds = [];
        private readonly List<string> createdUsers = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            if (createdConversationIds.Count > 0)
            {
                var runIds = await dbContext.AskJoobyRun
                    .Where(w => createdConversationIds.Contains(w.AskJoobyConversationId!.Value))
                    .Select(w => w.Id).ToListAsync();

                await dbContext.AskJoobyTurnCost.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).DeleteAsync();
                await dbContext.AskJoobyModelCall.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).DeleteAsync();
                await dbContext.AskJoobyToolCall.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).DeleteAsync();
                await dbContext.AskJoobyRun
                    .Where(w => createdConversationIds.Contains(w.AskJoobyConversationId!.Value)).DeleteAsync();
                await dbContext.AskJoobyMessage
                    .Where(w => createdConversationIds.Contains(w.AskJoobyConversationId!.Value)).DeleteAsync();
                await dbContext.AskJoobyDataCache
                    .Where(w => createdConversationIds.Contains(w.AskJoobyConversationId!.Value)).DeleteAsync();
                await dbContext.DynamicSqlQueryLog
                    .Where(w => createdConversationIds.Contains(w.AskJoobyConversationId!.Value)).DeleteAsync();

                await dbContext.AskJoobyConversation.Where(w => createdConversationIds.Contains(w.Id))
                    .DeleteAsync();
            }

            if (createdUsers.Count > 0)
            {
                await dbContext.UserInTenant.Where(w => createdUsers.Contains(w.User)).DeleteAsync();
                await dbContext.UserRegistry.Where(w => createdUsers.Contains(w.Name)).DeleteAsync();
            }

            if (createdRoleIds.Count > 0)
            {
                await dbContext.RoleRegistryPermission.Where(w => createdRoleIds.Contains(w.RoleRegistryId!.Value))
                    .DeleteAsync();

                await dbContext.RoleRegistry.Where(w => createdRoleIds.Contains(w.Id)).DeleteAsync();
            }

            if (createdTenantIds.Count > 0)
            {
                await dbContext.TenantRegistry.Where(w => createdTenantIds.Contains(w.Id)).DeleteAsync();
            }
        }

        [Fact]
        public async Task AModelThatNeverStopsCallingToolsIsWrappedUpWithAnAnswerAtTheModelCallLimitAsync()
        {
            var client = new PoisonedChatClient(Poison.KeepCallingWithDifferentSql);

            var turn = await RunTurnAsync(client,
                new Dictionary<string, string> { ["AskJoobyMaxModelCallsPerTurn"] = "5" });

            turn.Text.Should().Contain(WrapUpMarker,
                "the turn must end with an answer, not with silence or the canned empty-reply text");

            client.CallsWithoutTools.Should().Be(1,
                "the governor takes the tools away for exactly the final model call");

            client.StreamingCalls.Should().BeLessOrEqualTo(6);
            turn.Steps.Should().Contain(s => s.Contains("Answered from the evidence gathered so far"));
            turn.StopReasonId.Should().Be((byte)TurnStopReason.IterationCap);
        }

        [Fact]
        public async Task ARunThatHangsIsStoppedAtTheWallClockAndStillAnswersFromWhatWasGatheredAsync()
        {
            var client = new PoisonedChatClient(Poison.HangAfterOneToolCall);

            var clock = Stopwatch.StartNew();

            var turn = await RunTurnAsync(client, new Dictionary<string, string>
            {
                ["AskJoobyRootWallClockSeconds"] = "2", ["AskJoobyRootIdleSeconds"] = "0"
            });

            clock.Stop();

            clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(30),
                "a hung run must not hold the turn open: the wall clock is the whole point of the limit");

            turn.Text.Should().Contain(WrapUpMarker, turn.Describe());
            turn.Kinds.Should().NotContain("Error");
            turn.StopReasonId.Should().Be((byte)TurnStopReason.WallClock);
        }

        [Fact]
        public async Task ARunThatGoesQuietIsStoppedAtTheIdleLimitAsync()
        {
            var client = new PoisonedChatClient(Poison.HangAfterOneToolCall);

            var turn = await RunTurnAsync(client, new Dictionary<string, string>
            {
                ["AskJoobyRootWallClockSeconds"] = "0", ["AskJoobyRootIdleSeconds"] = "2"
            });

            turn.Text.Should().Contain(WrapUpMarker, turn.Describe());
            turn.StopReasonId.Should().Be((byte)TurnStopReason.Idle);
        }

        [Fact]
        public async Task AHangWithNothingGatheredStillEndsPromptlyAndNeverAsAnErrorAsync()
        {
            var client = new PoisonedChatClient(Poison.HangImmediately);

            var clock = Stopwatch.StartNew();

            var turn = await RunTurnAsync(client, new Dictionary<string, string>
            {
                ["AskJoobyRootWallClockSeconds"] = "2", ["AskJoobyRootIdleSeconds"] = "0"
            });

            clock.Stop();

            clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(30), turn.Describe());
            turn.Kinds.Should().NotContain("Error", turn.Describe());
            turn.Text.Should().NotContain(WrapUpMarker, "there was nothing to write an answer from");
            turn.StopReasonId.Should().Be((byte)TurnStopReason.WallClock);

            turn.Steps.Should().Contain(s => s.Contains("time limit"),
                "the caller is told why the turn ended rather than left to guess");
        }

        [Fact]
        public async Task RepeatingTheSameCallIsSteeredAndThenStoppedWithAnAnswerAsync()
        {
            var client = new PoisonedChatClient(Poison.KeepCallingWithTheSameSql);

            var turn = await RunTurnAsync(client, new Dictionary<string, string>());

            turn.Text.Should().Contain(WrapUpMarker, turn.Describe());
            client.StreamingCalls.Should().BeLessOrEqualTo(8, "the loop is cut off within a few repeats");
            turn.StopReasonId.Should().Be((byte)TurnStopReason.LoopDetected);
        }

        [Fact]
        public async Task AFailurePartWayThroughKeepsTheEvidenceAndAnswersInsteadOfJustErroringAsync()
        {
            var client = new PoisonedChatClient(Poison.ThrowOnTheSecondCall);

            var turn = await RunTurnAsync(client, new Dictionary<string, string>());

            turn.Kinds.Should().NotContain("Error",
                "evidence had already been gathered, so the caller should get an answer from it");

            turn.Text.Should().Contain(WrapUpMarker, turn.Describe());
            turn.StopReasonId.Should().Be((byte)TurnStopReason.Error);
        }

        [Fact]
        public async Task ATurnThatFinishesNormallyIsRecordedAsCompletedAndNeverWrappedUpAsync()
        {
            var client = new PoisonedChatClient(Poison.AnswerStraightAway);

            var turn = await RunTurnAsync(client, new Dictionary<string, string>());

            turn.Text.Should().Contain("Plain answer", turn.Describe());
            turn.Text.Should().NotContain(WrapUpMarker);
            turn.Steps.Should().NotContain(s => s.Contains("Answered from the evidence gathered so far"));
            client.CallsWithoutTools.Should().Be(0);
            turn.StopReasonId.Should().Be((byte)TurnStopReason.Completed);
        }

        private async Task<TurnResult> RunTurnAsync(
            PoisonedChatClient client, IReadOnlyDictionary<string, string> settings)
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, userName) = await SeedPermittedUserAsync(dbContext);
            var conversationId = await SeedConversationAsync(dbContext, tenantId, userName);

            var service = await AskJoobyConversationService.CreateAsync(dbContext, userName, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), client, null,
                connectionString: connectionString,
                dynamicEnvironment: TestDynamicEnvironment.Create(settings));

            var kinds = new List<string>();
            var steps = new List<string>();
            var text = new List<string>();

            await foreach (var item in service.SendMessageAsync(
                               conversationId, "How many EntityAnalysisModel rows are there?", null, null,
                               CancellationToken.None))
            {
                kinds.Add(item.Kind);

                if (item.Kind == "Step")
                {
                    steps.Add(item.Text);
                }

                if (item.Kind == "Text" && !string.IsNullOrEmpty(item.Text))
                {
                    text.Add(item.Text);
                }
            }

            var replayed = await service.GetMessagesAsync(conversationId);

            var rootRun = await dbContext.AskJoobyRun
                .Where(w => w.AskJoobyConversationId == conversationId && w.ParentAskJoobyRunId == null)
                .FirstOrDefaultAsync();

            var saved = string.Join("\n", replayed
                .Where(entry => entry.Kind == "Text" && !string.IsNullOrEmpty(entry.Text))
                .Select(entry => entry.Text));

            return new TurnResult(kinds, steps, string.Join("\n", text) + "\n" + saved, rootRun?.StopReasonId);
        }

        private async Task<(int TenantId, string UserName)> SeedPermittedUserAsync(DbContext dbContext)
        {
            var suffix = Guid.NewGuid().ToString("N")[..8];

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}AskJoobyTurnGovernorTenant{suffix}", Active = 1, Locked = 0,
                Deleted = 0, Landlord = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            createdTenantIds.Add(tenantId);

            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid, Name = $"{DatabaseFixture.Prefix}AskJoobyTurnGovernorRole{suffix}", Active = 1,
                Locked = 0, Deleted = 0, TenantRegistryId = tenantId, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            createdRoleIds.Add(roleId);

            await dbContext.InsertAsync(new RoleRegistryPermission
            {
                Guid = Guid.NewGuid(), PermissionSpecificationId = AskJoobyPermissions.Access, RoleRegistryId = roleId,
                Active = 1, Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var userName = $"{DatabaseFixture.Prefix}AskJoobyTurnGovernorUser{suffix}";
            createdUsers.Add(userName);

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid, Name = userName,
                Email = $"{userName}@example.invalid", Password = "not-used-by-permission-checks", Active = 1,
                PasswordLocked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new UserInTenant { User = userName, TenantRegistryId = tenantId });

            return (tenantId, userName);
        }

        private async Task<int> SeedConversationAsync(DbContext dbContext, int tenantRegistryId, string createdUser)
        {
            var id = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyConversation
            {
                TenantRegistryId = tenantRegistryId, Guid = Guid.NewGuid(), Title = null,
                CreatedDate = DateTime.UtcNow, CreatedUser = createdUser, Version = 1
            });
            createdConversationIds.Add(id);

            return id;
        }

        private sealed record TurnResult(
            IReadOnlyList<string> Kinds, IReadOnlyList<string> Steps, string Text, byte? StopReasonId)
        {
            public string Describe()
            {
                return $"kinds=[{string.Join(",", Kinds)}] steps=[{string.Join(" || ", Steps)}] stop={StopReasonId}";
            }
        }

        private enum Poison
        {
            KeepCallingWithDifferentSql,
            KeepCallingWithTheSameSql,
            HangImmediately,
            HangAfterOneToolCall,
            ThrowOnTheSecondCall,
            AnswerStraightAway
        }

        private sealed class PoisonedChatClient(Poison poison) : IChatClient
        {
            private int streamingCalls;
            private int callsWithoutTools;

            public int StreamingCalls => Volatile.Read(ref streamingCalls);
            public int CallsWithoutTools => Volatile.Read(ref callsWithoutTools);

            public Task<ChatResponse> GetResponseAsync(
                IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                CancellationToken cancellationToken = default)
            {
                var wrapUp = messages.Any(m => (m.Text ?? string.Empty).Contains("no more tools are available"));

                return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant,
                    wrapUp ? WrapUpMarker + ": the best answer from what was gathered." : "general")));
            }

            public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
                IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                [EnumeratorCancellation] CancellationToken cancellationToken = default)
            {
                var call = Interlocked.Increment(ref streamingCalls);
                var hasTools = options?.Tools is { Count: > 0 };

                if (!hasTools)
                {
                    Interlocked.Increment(ref callsWithoutTools);

                    yield return new ChatResponseUpdate(ChatRole.Assistant, WrapUpMarker + " without tools.");

                    yield break;
                }

                await Task.Yield();

                switch (poison)
                {
                    case Poison.HangImmediately:
                    case Poison.HangAfterOneToolCall when call >= 2:
                        await Task.Delay(Timeout.Infinite, cancellationToken);

                        yield break;
                    case Poison.AnswerStraightAway:
                        yield return new ChatResponseUpdate(ChatRole.Assistant, "Plain answer, no tools needed.");

                        yield break;
                    case Poison.ThrowOnTheSecondCall when call >= 2:
                        throw new InvalidOperationException("The provider fell over part way through.");
                }

                var sql = poison == Poison.KeepCallingWithTheSameSql
                    ? "SELECT 1 AS \"V\""
                    : $"SELECT {call} AS \"V\"";

                yield return new ChatResponseUpdate(ChatRole.Assistant,
                [
                    new FunctionCallContent($"call-{call}", "RunSqlQuery", new Dictionary<string, object?>
                    {
                        ["sql"] = sql, ["label"] = "poisoned"
                    })
                ]);
            }

            public object? GetService(Type serviceType, object? serviceKey = null)
            {
                return null;
            }

            public void Dispose()
            {
            }
        }
    }
}
