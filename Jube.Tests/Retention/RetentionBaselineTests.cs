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
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.Test.CaseRisk;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.BackgroundJobs;
using Jube.TaskCancellation;
using LinqToDB;
using LinqToDB.Data;
using Xunit;
using Jube.Test.CaseRisk.Models;

namespace Jube.Test.Retention
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RetentionBaselineTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly BackgroundJobRegistry registry = new();

        private const string TenYears = "3650";
        private const string FiftyYears = "18250";
        private static readonly DateTime fiftyFiveYearsAgo = new(1970, 3, 3, 12, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime old = new(1990, 3, 3, 12, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime future = new(2099, 3, 3, 12, 0, 0, DateTimeKind.Utc);
        private readonly CaseRiskSeeder seeder = new(fx);
        private readonly string marker = $"{DatabaseFixture.Prefix}{Guid.NewGuid():N}";
        private readonly List<int> conversations = [];
        private CaseRiskSeeded? workflow;

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var db = fx.GetDbContext();
            var cases = seeder.CaseIds.ToArray();
            var convs = conversations.ToArray();

            await db.ExecuteAsync("DELETE FROM \"CaseAgentRun\" WHERE \"Rationale\" = @m",
                new DataParameter("m", marker));
            await db.ExecuteAsync("DELETE FROM \"UserNotification\" WHERE \"DedupeKey\" = @m",
                new DataParameter("m", marker));
            await db.ExecuteAsync("DELETE FROM \"ProcessEmission\" WHERE \"BusinessKey\" = @m",
                new DataParameter("m", marker));
            await db.ExecuteAsync(
                "DELETE FROM \"AskJoobyToolCall\" WHERE \"AskJoobyRunId\" IN (SELECT \"Id\" FROM \"AskJoobyRun\" WHERE \"CreatedUser\" = @m)",
                new DataParameter("m", marker));
            await db.ExecuteAsync(
                "DELETE FROM \"AskJoobyRun\" WHERE \"ParentAskJoobyRunId\" IS NOT NULL AND \"CreatedUser\" = @m",
                new DataParameter("m", marker));
            await db.ExecuteAsync("DELETE FROM \"AskJoobyRun\" WHERE \"CreatedUser\" = @m",
                new DataParameter("m", marker));
            await db.ExecuteAsync("DELETE FROM \"AskJoobyRouting\" WHERE \"CreatedUser\" = @m",
                new DataParameter("m", marker));
            await db.ExecuteAsync("DELETE FROM \"AskJoobyAgentGuardRejection\" WHERE \"CreatedUser\" = @m",
                new DataParameter("m", marker));
            await db.ExecuteAsync("DELETE FROM \"WafAttack\" WHERE \"Route\" = @m", new DataParameter("m", marker));
            await db.ExecuteAsync("DELETE FROM \"UserLogin\" WHERE \"CreatedUser\" = @m",
                new DataParameter("m", marker));

            if (convs.Length > 0)
            {
                await db.ExecuteAsync("DELETE FROM \"AskJoobyMessage\" WHERE \"AskJoobyConversationId\" = ANY(@c)",
                    new DataParameter("c", convs));
            }

            if (cases.Length > 0)
            {
                await db.ExecuteAsync("DELETE FROM \"CaseRiskAssessment\" WHERE \"CaseId\" = ANY(@c)",
                    new DataParameter("c", cases));
                await db.ExecuteAsync("DELETE FROM \"CaseServiceLevelBreach\" WHERE \"CaseId\" = ANY(@c)",
                    new DataParameter("c", cases));
                await db.ExecuteAsync("DELETE FROM \"CaseChecklistEvent\" WHERE \"CaseId\" = ANY(@c)",
                    new DataParameter("c", cases));
                await db.ExecuteAsync("DELETE FROM \"CaseStatusTransition\" WHERE \"CaseId\" = ANY(@c)",
                    new DataParameter("c", cases));
                await db.ExecuteAsync("DELETE FROM \"UserNotification\" WHERE \"CaseId\" = ANY(@c)",
                    new DataParameter("c", cases));
            }

            await seeder.CleanAsync(db);

            if (convs.Length > 0)
            {
                await db.ExecuteAsync("DELETE FROM \"AskJoobyConversation\" WHERE \"Id\" = ANY(@c)",
                    new DataParameter("c", convs));
            }
        }

        private Jube.Engine.BackgroundTasks.Context.Context ContextFor(Dictionary<string, string> values,
            TestLog? log = null)
        {
            var context = new Jube.Engine.BackgroundTasks.Context.Context
            {
                Services =
                {
                    Log = log ?? new TestLog(false),
                    TaskCoordinator = new TaskCoordinator(new CancellationTokenProvider(), null, registry),
                    DynamicEnvironment = ModelEngineHost.CreateEnvironment(values)
                }
            };

            return context;
        }

        private Task RunPurgeAsync(Dictionary<string, string> settings)
        {
            var values = new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["InfrastructureHealthMetricsPurgeIntervalType"] = "d",
                ["InfrastructureHealthMetricsPurgeIntervalValue"] = TenYears,
                ["InfrastructureHealthMetricsPurgeDeleteLimit"] = "2"
            };

            foreach (var setting in InfrastructureHealthMetricsPurgeStarter.RetentionSettings)
            {
                values[setting] = "0";
            }

            foreach (var (key, value) in settings)
            {
                values[key] = value;
            }

            var starter = new InfrastructureHealthMetricsPurgeStarter(ContextFor(values));
            var purge = typeof(InfrastructureHealthMetricsPurgeStarter)
                .GetMethod("PurgeAllAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

            return (Task)purge.Invoke(starter, [CancellationToken.None])!;
        }

        private static async Task<long> CountAsync(DbContext db, string sql, params DataParameter[] parameters)
        {
            return (await db.QueryToListAsync<long>(sql, parameters)).Single();
        }

        private async Task<int> CaseAsync(DbContext db, byte closedStatusId, DateTime? closedDate, bool held = false)
        {
            workflow ??= await seeder.SeedWorkflowAsync(db);
            var id = await seeder.SeedCaseAsync(db, workflow, workflow.Neutral, closedStatusId, closedDate: closedDate);

            if (closedStatusId == 3 && closedDate == null)
            {
                await db.ExecuteAsync("UPDATE \"Case\" SET \"ClosedDate\" = NULL WHERE \"Id\" = @i",
                    new DataParameter("i", id));
            }

            if (held)
            {
                await db.ExecuteAsync("UPDATE \"Case\" SET \"LegalHold\" = 1 WHERE \"Id\" = @i",
                    new DataParameter("i", id));
            }

            return id;
        }

        private async Task HistoryAsync(DbContext db, int caseId)
        {
            var p = new DataParameter("i", caseId);
            await db.ExecuteAsync(
                "INSERT INTO \"CaseEvent\" (\"CaseId\", \"CaseEventTypeId\", \"CreatedDate\", \"CreatedUser\") VALUES (@i, 1, @d, @m)",
                p, new DataParameter("d", old), new DataParameter("m", marker));
            await db.ExecuteAsync(
                "INSERT INTO \"CaseStatusTransition\" (\"CaseId\", \"CaseWorkflowGuid\", \"CaseWorkflowStatusGuid\", \"EnterReasonId\", \"EnteredDate\", \"ExitedDate\") VALUES (@i, @w, @w, 1, @d, @d)",
                p, new DataParameter("w", Guid.NewGuid()), new DataParameter("d", old));
            await db.ExecuteAsync(
                "INSERT INTO \"CaseChecklistEvent\" (\"CaseId\", \"ActionId\", \"CreatedDate\") VALUES (@i, 1, @d)", p,
                new DataParameter("d", old));
            await db.ExecuteAsync(
                "INSERT INTO \"CaseServiceLevelBreach\" (\"CaseId\", \"DimensionId\", \"BreachedDate\") VALUES (@i, 1, @d)",
                p, new DataParameter("d", old));
            await seeder.AssessAsync(db, caseId, 1, 1);
        }

        private static async Task<long> HistoryRowsAsync(DbContext db, int caseId)
        {
            var p = new DataParameter("i", caseId);
            long total = 0;

            // ReSharper disable once LoopCanBeConvertedToQuery
            foreach (var table in new[]
                     {
                         "CaseEvent", "CaseStatusTransition", "CaseChecklistEvent", "CaseServiceLevelBreach",
                         "CaseRiskAssessment"
                     })
            {
                total += await CountAsync(db, $"SELECT count(*) FROM \"{table}\" WHERE \"CaseId\" = @i", p);
            }

            return total;
        }

        private async Task<int> ConversationAsync(DbContext db)
        {
            var tenant =
                (await db.QueryToListAsync<int>("SELECT \"Id\" FROM \"TenantRegistry\" ORDER BY \"Id\" LIMIT 1"))
                .Single();
            var id = (await db.QueryToListAsync<int>(
                "INSERT INTO \"AskJoobyConversation\" (\"TenantRegistryId\", \"Guid\", \"Title\", \"CreatedDate\", \"CreatedUser\", \"Deleted\") VALUES (@t, @g, @m, @d, @m, 0) RETURNING \"Id\"",
                new DataParameter("t", tenant), new DataParameter("g", Guid.NewGuid()), new DataParameter("m", marker),
                new DataParameter("d", old))).Single();
            conversations.Add(id);

            return id;
        }

        private async Task<int> RunAsync(DbContext db, int? conversation, DateTime created, int? parent = null)
        {
            var id = (await db.QueryToListAsync<int>(
                "INSERT INTO \"AskJoobyRun\" (\"AskJoobyConversationId\", \"ParentAskJoobyRunId\", \"CreatedUser\", \"CreatedDate\") VALUES (@c, @p, @m, @d) RETURNING \"Id\"",
                new DataParameter("c", conversation, DataType.Int32), new DataParameter("p", parent, DataType.Int32),
                new DataParameter("m", marker), new DataParameter("d", created))).Single();

            await db.ExecuteAsync(
                "INSERT INTO \"AskJoobyToolCall\" (\"AskJoobyRunId\", \"CreatedDate\") VALUES (@i, @d)",
                new DataParameter("i", id), new DataParameter("d", created));

            return id;
        }

        private Task<int> NarrativeAsync(DbContext db, int caseId, int conversation)
        {
            return db.ExecuteAsync(
                "INSERT INTO \"CaseNote\" (\"CaseId\", \"Note\", \"CreatedDate\", \"CreatedUser\", \"AskJoobyConversationId\", \"SourceId\", \"KindId\", \"IsFinding\", \"Version\") VALUES (@i, @m, @d, @m, @c, 1, 2, false, 1)",
                new DataParameter("i", caseId), new DataParameter("m", marker), new DataParameter("d", old),
                new DataParameter("c", conversation));
        }

        private async Task TriageAsync(DbContext db, int caseId, int conversation)
        {
            var tenant =
                (await db.QueryToListAsync<int>("SELECT \"Id\" FROM \"TenantRegistry\" ORDER BY \"Id\" LIMIT 1"))
                .Single();
            await db.ExecuteAsync(
                "INSERT INTO \"CaseAgentRun\" (\"Guid\", \"TenantRegistryId\", \"CaseId\", \"RecommendedOutcomeId\", \"Rationale\", \"FactsHash\", \"AgentDefinitionHash\", \"StateId\", \"CreatedDate\", \"AskJoobyConversationId\") VALUES (@g, @t, @i, 1, @m, 'f', 'a', 1, @d, @c)",
                new DataParameter("g", Guid.NewGuid()), new DataParameter("t", tenant), new DataParameter("i", caseId),
                new DataParameter("m", marker), new DataParameter("d", old), new DataParameter("c", conversation));
        }

        private static Task<List<int>> SurvivingRunsAsync(DbContext db, string marker)
        {
            return db.QueryToListAsync<int>(
                "SELECT \"Id\" FROM \"AskJoobyRun\" WHERE \"CreatedUser\" = @m ORDER BY \"Id\"",
                new DataParameter("m", marker));
        }

        [Fact]
        public void EveryChangedDefaultIsWhatTheCodeUsesWhenTheSettingIsAbsent()
        {
            var context = ContextFor(new Dictionary<string, string> { ["ConnectionString"] = fx.ConnectionString });
            var summary = new InfrastructureHealthMetricsPurgeStarter(context).RetentionSummary()
                .Split("; ").Select(s => s.Split('=')).ToDictionary(s => s[0], s => s[1]);

            summary.Should().Equal(new Dictionary<string, string>
            {
                ["CaseHistoryRetentionDays"] = "2190 days", ["SecurityEventRetentionDays"] = "2190 days",
                ["WafAttackRetentionDays"] = "365 days", ["ProcessRecordRetentionDays"] = "2190 days",
                ["AskJoobyRunRetentionDays"] = "365 days", ["AskJoobyEvidentialRunRetentionDays"] = "2190 days",
                ["AskJoobyConversationRetentionDays"] = "2190 days", ["UserNotificationRetentionDays"] = "2190 days",
                ["ActivationWatcherRetentionDays"] = "2190 days", ["RuleCounterHistoryRetentionDays"] = "2190 days",
                ["ModelActivityHistoryRetentionDays"] = "2190 days", ["CaseKeyJournalJobRetentionDays"] = "90 days",
                ["OperationalLogRetentionDays"] = "30 days", ["FirstResponderRetentionDays"] = "90 days"
            });

            var zeroed = ContextFor(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString, ["WafAttackRetentionDays"] = "0"
            });

            new InfrastructureHealthMetricsPurgeStarter(zeroed).RetentionSummary()
                .Should().Contain("WafAttackRetentionDays=keep for ever");
        }

        [Fact]
        public async Task TheStarterLogsOneInfoLineListingEveryRetentionSettingAndItsEffectiveValueAsync()
        {
            var log = new TestLog();
            var cancellation = new CancellationTokenProvider();
            cancellation.Cancel();

            var context = ContextFor(new Dictionary<string, string> { ["ConnectionString"] = fx.ConnectionString },
                log);
            context.Services.TaskCoordinator = new TaskCoordinator(cancellation, null, registry);

            await new InfrastructureHealthMetricsPurgeStarter(context).StartAsync();

            var lines = log.Entries.Where(w => w.Level == "INFO" && w.Message.Contains("retention in force")).ToList();
            lines.Should().ContainSingle();

            foreach (var setting in InfrastructureHealthMetricsPurgeStarter.RetentionSettings)
            {
                lines[0].Message.Should().Contain(setting + "=");
            }

            lines[0].Message.Should().NotContainAny("Password", "ConnectionString");
        }

        [Fact]
        public async Task
            CaseHistoryIsDeletedOnlyForACaseClosedLongAgoAndKeptForOpenReopenedRecentlyClosedAndHeldCasesAsync()
        {
            await using var db = fx.GetDbContext();
            var closedLongAgo = await CaseAsync(db, 3, old);
            var closedRecently = await CaseAsync(db, 3, future);
            var open = await CaseAsync(db, 0, null);
            var reopened = await CaseAsync(db, 0, old);
            var closedNoDate = await CaseAsync(db, 3, null);
            var held = await CaseAsync(db, 3, old, true);

            foreach (var id in new[] { closedLongAgo, closedRecently, open, reopened, closedNoDate, held })
            {
                await HistoryAsync(db, id);
                (await HistoryRowsAsync(db, id)).Should().Be(5);
            }

            await RunPurgeAsync(new Dictionary<string, string> { ["CaseHistoryRetentionDays"] = TenYears });

            (await HistoryRowsAsync(db, closedLongAgo)).Should().Be(0,
                "a case closed more than the period ago loses all five kinds of history");
            (await HistoryRowsAsync(db, closedRecently)).Should()
                .Be(5, "a case closed inside the period keeps its history");
            (await HistoryRowsAsync(db, open)).Should()
                .Be(5, "an open case keeps all its history however old the rows are");
            (await HistoryRowsAsync(db, reopened)).Should().Be(5,
                "a case that was closed and reopened is open and keeps all its history");
            (await HistoryRowsAsync(db, closedNoDate)).Should().Be(5,
                "a closed case without a closure date cannot be dated and is never selected");
            (await HistoryRowsAsync(db, held)).Should().Be(5, "legal hold keeps the history of a case closed long ago");
            (await CountAsync(db, "SELECT count(*) FROM \"Case\" WHERE \"Id\" = ANY(@c)",
                    new DataParameter("c", new[] { closedLongAgo, held }))).Should()
                .Be(2, "the case rows are never purged");
        }

        [Fact]
        public async Task ACaseHistoryRetentionOfZeroDeletesNothingAndStartsNoJobAsync()
        {
            await using var db = fx.GetDbContext();
            var closedLongAgo = await CaseAsync(db, 3, old);
            await HistoryAsync(db, closedLongAgo);
            BackgroundJobs_Reset("CaseEvent");

            await RunPurgeAsync(new Dictionary<string, string> { ["CaseHistoryRetentionDays"] = "0" });

            (await HistoryRowsAsync(db, closedLongAgo)).Should().Be(5);
            (registry.Find("Purge:CaseEvent")?.Sample().Runs ?? 0).Should().Be(0);
        }

        private void BackgroundJobs_Reset(string table)
        {
            registry.Find($"Purge:{table}")?.Sample();
        }

        [Fact]
        public async Task
            EvidentialRunsAreKeptUnderTheLongSettingAndTelemetryUnderTheShortOneAndAParentFollowsItsChildrenAsync()
        {
            await using var db = fx.GetDbContext();
            var narrativeCase = await CaseAsync(db, 3, old);
            var triageCase = await CaseAsync(db, 3, old);
            var narrative = await ConversationAsync(db);
            var triage = await ConversationAsync(db);
            var narrativeBeyond = await ConversationAsync(db);
            var plain = await ConversationAsync(db);
            var recent = await ConversationAsync(db);
            var narrativeBeyondCase = await CaseAsync(db, 3, old);
            await NarrativeAsync(db, narrativeCase, narrative);
            await TriageAsync(db, triageCase, triage);
            await NarrativeAsync(db, narrativeBeyondCase, narrativeBeyond);

            var narrativeRun = await RunAsync(db, narrative, old);
            var triageRun = await RunAsync(db, triage, old);
            var beyondRun = await RunAsync(db, narrativeBeyond, fiftyFiveYearsAgo);
            var plainParent = await RunAsync(db, plain, old);
            var plainChild = await RunAsync(db, plain, old, plainParent);
            var plainGrandchild = await RunAsync(db, plain, old, plainChild);
            var noConversation = await RunAsync(db, null, old);
            var recentRun = await RunAsync(db, recent, future);

            await RunPurgeAsync(new Dictionary<string, string>
            {
                ["AskJoobyRunRetentionDays"] = TenYears, ["AskJoobyEvidentialRunRetentionDays"] = FiftyYears
            });

            (await SurvivingRunsAsync(db, marker)).Should().Equal(new[] { narrativeRun, triageRun, recentRun }.Order(),
                "the run of a conversation a narrative or a triage recommendation recorded survives the short period, " +
                "the same run goes once it is older than the long period, and unreferenced runs with their child runs, " +
                "and a run with no conversation, are telemetry and go leaf first");
            (await CountAsync(db, "SELECT count(*) FROM \"AskJoobyToolCall\" WHERE \"AskJoobyRunId\" = ANY(@r)",
                    new DataParameter("r",
                        new[] { beyondRun, plainParent, plainChild, plainGrandchild, noConversation })))
                .Should().Be(0);
            (await CountAsync(db, "SELECT count(*) FROM \"AskJoobyToolCall\" WHERE \"AskJoobyRunId\" = ANY(@r)",
                new DataParameter("r", new[] { narrativeRun, triageRun, recentRun }))).Should().Be(3);
        }

        [Fact]
        public async Task RoutingAndGuardRejectionRowsFollowTheEvidentialRuleThroughTheirConversationAsync()
        {
            await using var db = fx.GetDbContext();
            var caseId = await CaseAsync(db, 3, old);
            var narrative = await ConversationAsync(db);
            var plain = await ConversationAsync(db);
            await NarrativeAsync(db, caseId, narrative);

            foreach (var (conversation, created) in new (int?, DateTime)[]
                         { (narrative, old), (plain, old), (null, old), (plain, future) })
            {
                await db.ExecuteAsync(
                    "INSERT INTO \"AskJoobyRouting\" (\"AskJoobyConversationId\", \"CreatedUser\", \"CreatedDate\") VALUES (@c, @m, @d)",
                    new DataParameter("c", conversation, DataType.Int32), new DataParameter("m", marker),
                    new DataParameter("d", created));
                await db.ExecuteAsync(
                    "INSERT INTO \"AskJoobyAgentGuardRejection\" (\"AskJoobyConversationId\", \"CreatedUser\", \"CreatedDate\") VALUES (@c, @m, @d)",
                    new DataParameter("c", conversation, DataType.Int32), new DataParameter("m", marker),
                    new DataParameter("d", created));
            }

            await RunPurgeAsync(new Dictionary<string, string>
            {
                ["AskJoobyRunRetentionDays"] = TenYears, ["AskJoobyEvidentialRunRetentionDays"] = FiftyYears
            });

            foreach (var table in new[] { "AskJoobyRouting", "AskJoobyAgentGuardRejection" })
            {
                (await db.QueryToListAsync<int?>(
                        $"SELECT \"AskJoobyConversationId\" FROM \"{table}\" WHERE \"CreatedUser\" = @m ORDER BY \"CreatedDate\", \"Id\"",
                        new DataParameter("m", marker)))
                    .Should().Equal([narrative, plain],
                        $"{table}: the evidential row stays, the telemetry rows with and without a conversation go, the recent one stays");
            }
        }

        [Fact]
        public async Task TheEvidentialSettingOfZeroKeepsEvidentialRunsForEverWhileTelemetryStillGoesAsync()
        {
            await using var db = fx.GetDbContext();
            var caseId = await CaseAsync(db, 3, old);
            var narrative = await ConversationAsync(db);
            var plain = await ConversationAsync(db);
            await NarrativeAsync(db, caseId, narrative);
            var kept = await RunAsync(db, narrative, fiftyFiveYearsAgo);
            await RunAsync(db, plain, fiftyFiveYearsAgo);

            await RunPurgeAsync(new Dictionary<string, string>
            {
                ["AskJoobyRunRetentionDays"] = TenYears, ["AskJoobyEvidentialRunRetentionDays"] = "0"
            });

            (await SurvivingRunsAsync(db, marker)).Should().Equal(kept);
        }

        [Fact]
        public async Task LegalHoldKeepsEvidentialRunsAndMessagesAndNotificationsAndProcessRecordsHoweverOldAsync()
        {
            await using var db = fx.GetDbContext();
            var tenant =
                (await db.QueryToListAsync<int>("SELECT \"Id\" FROM \"TenantRegistry\" ORDER BY \"Id\" LIMIT 1"))
                .Single();
            var heldCase = await CaseAsync(db, 3, old, true);
            var releasedCase = await CaseAsync(db, 3, old);
            var heldNarrative = await ConversationAsync(db);
            var heldTriage = await ConversationAsync(db);
            var releasedNarrative = await ConversationAsync(db);
            var plain = await ConversationAsync(db);
            await NarrativeAsync(db, heldCase, heldNarrative);
            await TriageAsync(db, heldCase, heldTriage);
            await NarrativeAsync(db, releasedCase, releasedNarrative);

            var heldRuns = new[]
            {
                await RunAsync(db, heldNarrative, fiftyFiveYearsAgo), await RunAsync(db, heldTriage, fiftyFiveYearsAgo)
            };
            await RunAsync(db, releasedNarrative, fiftyFiveYearsAgo);

            foreach (var conversation in new[] { heldNarrative, heldTriage, releasedNarrative, plain })
            {
                await db.ExecuteAsync(
                    "INSERT INTO \"AskJoobyMessage\" (\"AskJoobyConversationId\", \"RoleId\", \"Content\", \"CreatedDate\", \"EntryTypeId\") VALUES (@c, 1, @m, @d, 1)",
                    new DataParameter("c", conversation), new DataParameter("m", marker), new DataParameter("d", old));
            }

            foreach (var (caseRef, user) in new (int?, string)[]
                         { (heldCase, "held"), (releasedCase, "released"), (null, "nocase") })
            {
                await db.ExecuteAsync(
                    "INSERT INTO \"UserNotification\" (\"Guid\", \"TenantRegistryId\", \"RecipientUser\", \"KindId\", \"PriorityId\", \"DedupeKey\", \"CreatedDate\", \"ResolvedDate\", \"CaseId\") VALUES (@g, @t, @u, 1, 1, @m, @d, @d, @c)",
                    new DataParameter("g", Guid.NewGuid()), new DataParameter("t", tenant),
                    new DataParameter("u", user), new DataParameter("m", marker), new DataParameter("d", old),
                    new DataParameter("c", caseRef, DataType.Int32));
            }

            foreach (var (key, label) in new[] { (heldCase.ToString(), "h"), (releasedCase.ToString(), "r") })
            {
                await db.ExecuteAsync(
                    "INSERT INTO \"ProcessEmission\" (\"EventKindId\", \"StatusId\", \"BusinessKey\", \"EventJson\", \"CreatedDate\") VALUES (1, 1, @k, jsonb_build_object('l', @l), @d)",
                    new DataParameter("k", key), new DataParameter("l", label), new DataParameter("d", old));
            }

            await HistoryAsync(db, heldCase);

            try
            {
                await RunPurgeAsync(new Dictionary<string, string>
                {
                    ["AskJoobyEvidentialRunRetentionDays"] = FiftyYears,
                    ["AskJoobyConversationRetentionDays"] = TenYears,
                    ["UserNotificationRetentionDays"] = TenYears, ["ProcessRecordRetentionDays"] = TenYears,
                    ["CaseHistoryRetentionDays"] = TenYears
                });

                (await SurvivingRunsAsync(db, marker)).Should().Equal(heldRuns.Order(),
                    "runs of conversations tied to a held case by a narrative or a triage recommendation stay beyond the evidential period; the same run of a released case goes");

                (await db.QueryToListAsync<int>(
                        "SELECT \"AskJoobyConversationId\" FROM \"AskJoobyMessage\" WHERE \"Content\" = @m ORDER BY 1",
                        new DataParameter("m", marker)))
                    .Should().Equal(new[] { heldNarrative, heldTriage }.Order(),
                        "messages of conversations tied to a held case are kept, all other old messages go");

                (await db.QueryToListAsync<string>(
                        "SELECT \"RecipientUser\" FROM \"UserNotification\" WHERE \"DedupeKey\" = @m ORDER BY 1",
                        new DataParameter("m", marker)))
                    .Should().Equal(["held"],
                        "a resolved notification that carries a held case is kept, and the ones without a hold go");

                (await db.QueryToListAsync<string>(
                        "SELECT \"EventJson\"->>'l' FROM \"ProcessEmission\" WHERE \"BusinessKey\" = ANY(@k) ORDER BY 1",
                        new DataParameter("k", new[] { heldCase.ToString(), releasedCase.ToString() })))
                    .Should().Equal(["h"], "a process emission of a held case is kept");

                (await HistoryRowsAsync(db, heldCase)).Should().Be(5);
            }
            finally
            {
                await db.ExecuteAsync("DELETE FROM \"ProcessEmission\" WHERE \"BusinessKey\" = ANY(@k)",
                    new DataParameter("k", new[] { heldCase.ToString(), releasedCase.ToString() }));
            }
        }

        [Fact]
        public async Task TheTablesTheBranchAddedFollowTheirCaseAndProcessPeriodsAndANeverHeldCaseAsync()
        {
            await using var db = fx.GetDbContext();
            var tenant =
                (await db.QueryToListAsync<int>("SELECT \"Id\" FROM \"TenantRegistry\" ORDER BY \"Id\" LIMIT 1"))
                .Single();
            var definition = (await db.QueryToListAsync<int>(
                    "INSERT INTO \"ProcessDefinition\" (\"Guid\", \"TenantRegistryId\", \"DefinitionKey\", \"KindId\", \"Name\") VALUES (@g, @t, @m, 1, @m) RETURNING \"Id\"",
                    new DataParameter("g", Guid.NewGuid()), new DataParameter("t", tenant),
                    new DataParameter("m", marker)))
                .Single();
            var version = (await db.QueryToListAsync<int>(
                "INSERT INTO \"ProcessDefinitionVersion\" (\"ProcessDefinitionId\", \"VersionNumber\", \"StatusId\", \"Content\", \"ContentHash\", \"GuardVersion\") VALUES (@d, 1, 1, 'x', 'h', 1) RETURNING \"Id\"",
                new DataParameter("d", definition))).Single();
            var heldCase = await CaseAsync(db, 3, old, true);
            var releasedCase = await CaseAsync(db, 3, old);
            var openCase = await CaseAsync(db, 1, null);

            try
            {
                foreach (var caseId in new[] { heldCase, releasedCase, openCase })
                {
                    await db.ExecuteAsync(
                        "INSERT INTO \"CaseWorkflowDispatch\" (\"CaseId\", \"Subject\", \"CreatedDate\") VALUES (@i, @m, @d)",
                        new DataParameter("i", caseId), new DataParameter("m", marker), new DataParameter("d", old));
                    await db.ExecuteAsync(
                        "INSERT INTO \"ProcessStepLedger\" (\"TenantRegistryId\", \"ExternalTaskId\", \"Topic\", \"ProcessInstanceId\", \"DefinitionKey\", \"BusinessKey\", \"StatusId\", \"Attempts\", \"StartedDate\", \"FinishedDate\") VALUES (@t, @e, 'topic', 'engine', 'key', @k, 1, 1, @d, @d)",
                        new DataParameter("t", tenant), new DataParameter("e", $"{marker}-{caseId}"),
                        new DataParameter("k", caseId.ToString()), new DataParameter("d", old));
                    await db.ExecuteAsync(
                        "INSERT INTO \"ProcessInstance\" (\"Guid\", \"TenantRegistryId\", \"DefinitionKey\", \"DefinitionVersionId\", \"BusinessKey\", \"DedupKey\", \"StartedUser\", \"CreatedDate\", \"StateId\", \"EndedDate\") VALUES (@g, @t, 'key', @v, @k, @dd, @m, @d, 2, @d)",
                        new DataParameter("g", Guid.NewGuid()), new DataParameter("t", tenant),
                        new DataParameter("v", version), new DataParameter("k", caseId.ToString()),
                        new DataParameter("dd", $"{marker}-{caseId}"), new DataParameter("m", marker),
                        new DataParameter("d", old));
                }

                await db.ExecuteAsync(
                    "INSERT INTO \"ProcessStepLedger\" (\"TenantRegistryId\", \"ExternalTaskId\", \"Topic\", \"ProcessInstanceId\", \"DefinitionKey\", \"BusinessKey\", \"StatusId\", \"Attempts\", \"StartedDate\") VALUES (@t, @e, 'topic', 'engine', 'key', @k, 1, 1, @d)",
                    new DataParameter("t", tenant), new DataParameter("e", $"{marker}-unfinished"),
                    new DataParameter("k", releasedCase.ToString()), new DataParameter("d", old));
                await db.ExecuteAsync(
                    "INSERT INTO \"ProcessInstance\" (\"Guid\", \"TenantRegistryId\", \"DefinitionKey\", \"DefinitionVersionId\", \"BusinessKey\", \"DedupKey\", \"StartedUser\", \"CreatedDate\", \"StateId\") VALUES (@g, @t, 'key', @v, @k, @dd, @m, @d, 1)",
                    new DataParameter("g", Guid.NewGuid()), new DataParameter("t", tenant),
                    new DataParameter("v", version), new DataParameter("k", releasedCase.ToString()),
                    new DataParameter("dd", $"{marker}-running"), new DataParameter("m", marker),
                    new DataParameter("d", old));

                await RunPurgeAsync(new Dictionary<string, string>
                {
                    ["CaseHistoryRetentionDays"] = TenYears, ["ProcessRecordRetentionDays"] = TenYears
                });

                (await db.QueryToListAsync<int>(
                        "SELECT \"CaseId\" FROM \"CaseWorkflowDispatch\" WHERE \"Subject\" = @m ORDER BY 1",
                        new DataParameter("m", marker)))
                    .Should().Equal(new[] { heldCase, openCase }.Order(),
                        "a dispatch is case history, so it goes only with a closed case that is past the period and not held");

                (await db.QueryToListAsync<string>(
                        "SELECT \"ExternalTaskId\" FROM \"ProcessStepLedger\" WHERE \"ExternalTaskId\" LIKE @m ORDER BY 1",
                        new DataParameter("m", marker + "%")))
                    .Should().Equal(
                        new[] { $"{marker}-{heldCase}", $"{marker}-unfinished" }.Order(StringComparer.Ordinal),
                        "a finished step of a held case is kept, and a step that never finished is never purged");

                (await db.QueryToListAsync<string>(
                        "SELECT \"DedupKey\" FROM \"ProcessInstance\" WHERE \"StartedUser\" = @m ORDER BY 1",
                        new DataParameter("m", marker)))
                    .Should().Equal(new[] { $"{marker}-{heldCase}", $"{marker}-running" }.Order(StringComparer.Ordinal),
                        "an ended instance of a held case is kept, and an instance still running is never purged however old");
            }
            finally
            {
                await db.ExecuteAsync("DELETE FROM \"CaseWorkflowDispatch\" WHERE \"Subject\" = @m",
                    new DataParameter("m", marker));
                await db.ExecuteAsync("DELETE FROM \"ProcessStepLedger\" WHERE \"ExternalTaskId\" LIKE @m",
                    new DataParameter("m", marker + "%"));
                await db.ExecuteAsync("DELETE FROM \"ProcessInstance\" WHERE \"StartedUser\" = @m",
                    new DataParameter("m", marker));
                await db.ExecuteAsync("DELETE FROM \"ProcessDefinitionVersion\" WHERE \"ProcessDefinitionId\" = @d",
                    new DataParameter("d", definition));
                await db.ExecuteAsync("DELETE FROM \"ProcessDefinition\" WHERE \"Id\" = @d",
                    new DataParameter("d", definition));
            }
        }

        [Fact]
        public async Task ReleasingTheHoldLetsThePurgeProceedAsync()
        {
            await using var db = fx.GetDbContext();
            var caseId = await CaseAsync(db, 3, old, true);
            await HistoryAsync(db, caseId);

            await RunPurgeAsync(new Dictionary<string, string> { ["CaseHistoryRetentionDays"] = TenYears });
            (await HistoryRowsAsync(db, caseId)).Should().Be(5);

            await db.ExecuteAsync("UPDATE \"Case\" SET \"LegalHold\" = 0 WHERE \"Id\" = @i",
                new DataParameter("i", caseId));

            await RunPurgeAsync(new Dictionary<string, string> { ["CaseHistoryRetentionDays"] = TenYears });
            (await HistoryRowsAsync(db, caseId)).Should().Be(0);
        }

        [Fact]
        public async Task SecurityEventRetentionNoLongerTouchesWafAttackAndWafAttackRetentionDoesAsync()
        {
            await using var db = fx.GetDbContext();
            await db.ExecuteAsync("INSERT INTO \"WafAttack\" (\"Route\", \"CreatedDate\") VALUES (@m, @d)",
                new DataParameter("m", marker), new DataParameter("d", old));
            await db.ExecuteAsync("INSERT INTO \"UserLogin\" (\"CreatedUser\", \"CreatedDate\") VALUES (@m, @d)",
                new DataParameter("m", marker), new DataParameter("d", old));

            await RunPurgeAsync(new Dictionary<string, string> { ["SecurityEventRetentionDays"] = TenYears });

            (await CountAsync(db, "SELECT count(*) FROM \"UserLogin\" WHERE \"CreatedUser\" = @m",
                new DataParameter("m", marker))).Should().Be(0);
            (await CountAsync(db, "SELECT count(*) FROM \"WafAttack\" WHERE \"Route\" = @m",
                new DataParameter("m", marker))).Should().Be(1,
                "WafAttack is system monitoring and is no longer in the security group");

            await RunPurgeAsync(new Dictionary<string, string> { ["WafAttackRetentionDays"] = TenYears });

            (await CountAsync(db, "SELECT count(*) FROM \"WafAttack\" WHERE \"Route\" = @m",
                new DataParameter("m", marker))).Should().Be(0);
        }

        [Fact]
        public async Task AnUnresolvedOldNotificationIsKeptAndAResolvedOrDismissedOldOneIsDeletedAsync()
        {
            await using var db = fx.GetDbContext();
            var tenant =
                (await db.QueryToListAsync<int>("SELECT \"Id\" FROM \"TenantRegistry\" ORDER BY \"Id\" LIMIT 1"))
                .Single();

            foreach (var (user, resolved, dismissed) in new[]
                         { ("open", false, false), ("resolved", true, false), ("dismissed", false, true) })
            {
                await db.ExecuteAsync(
                    "INSERT INTO \"UserNotification\" (\"Guid\", \"TenantRegistryId\", \"RecipientUser\", \"KindId\", \"PriorityId\", \"DedupeKey\", \"CreatedDate\", \"ResolvedDate\", \"DismissedDate\") VALUES (@g, @t, @u, 1, 1, @m, @d, @r, @x)",
                    new DataParameter("g", Guid.NewGuid()), new DataParameter("t", tenant),
                    new DataParameter("u", user), new DataParameter("m", marker), new DataParameter("d", old),
                    new DataParameter("r", resolved ? old : null, DataType.DateTime2),
                    new DataParameter("x", dismissed ? old : null, DataType.DateTime2));
            }

            await RunPurgeAsync(new Dictionary<string, string> { ["UserNotificationRetentionDays"] = TenYears });

            (await db.QueryToListAsync<string>(
                    "SELECT \"RecipientUser\" FROM \"UserNotification\" WHERE \"DedupeKey\" = @m",
                    new DataParameter("m", marker)))
                .Should().Equal("open");
        }

        [Fact]
        public async Task ActivationWatcherAndRuleCounterHistoryHaveSettingsOfTheirOwnAsync()
        {
            await using var db = fx.GetDbContext();
            await db.ExecuteAsync(
                "INSERT INTO \"ActivationWatcher\" (\"Key\", \"KeyValue\", \"ActivationRuleSummary\", \"ResponseElevationContent\", \"BackColor\", \"ForeColor\", \"CreatedDate\") VALUES (@m, 'v', 's', 'c', 'b', 'f', @d)",
                new DataParameter("m", marker), new DataParameter("d", old));

            await RunPurgeAsync(new Dictionary<string, string> { ["ModelActivityHistoryRetentionDays"] = TenYears });
            (await CountAsync(db, "SELECT count(*) FROM \"ActivationWatcher\" WHERE \"Key\" = @m",
                new DataParameter("m", marker))).Should().Be(1,
                "ModelActivityHistoryRetentionDays no longer covers the activation watcher");

            try
            {
                await RunPurgeAsync(new Dictionary<string, string> { ["ActivationWatcherRetentionDays"] = TenYears });
                (await CountAsync(db, "SELECT count(*) FROM \"ActivationWatcher\" WHERE \"Key\" = @m",
                    new DataParameter("m", marker))).Should().Be(0);
            }
            finally
            {
                await db.ExecuteAsync("DELETE FROM \"ActivationWatcher\" WHERE \"Key\" = @m",
                    new DataParameter("m", marker));
            }
        }
    }
}