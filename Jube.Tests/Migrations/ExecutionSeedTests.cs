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

using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Migrations
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class ExecutionSeedTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string CapturePath = "Jube.Migrations/SeedTools/captures/execution-2026-11-22.json";
        private const string CaseAiCapturePath = "Jube.Migrations/SeedTools/captures/execution-case-ai-2026-11-23.json";

        private const string ConfigurationCapturePath =
            "Jube.Migrations/SeedTools/captures/execution-configuration-2026-11-23.json";

        private const string EngineCapturePath = "Jube.Migrations/SeedTools/captures/execution-engine-2026-11-23.json";

        private const string ReplayCapturePath =
            "Jube.Migrations/SeedTools/captures/execution-agent-replay-2026-11-23.json";

        private const string CataloguePath = "docs/Developers/Testing/ExecutedSeedData.md";

        private DbContext? context;
        private bool seeded;

        private DbContext Db => context!;

        public async Task InitializeAsync()
        {
            context = fx.GetDbContext();

            var first = Replays().First()["Guid"]!.Value<string>();

            seeded = await Db.ExecuteAsync<int>(
                $"select count(*)::int from \"CaseAgentReplay\" where \"Guid\" = '{first}'") > 0;
        }

        public async Task DisposeAsync()
        {
            if (context != null)
            {
                await context.DisposeAsync();
            }
        }

        private static JObject Capture()
        {
            return JObject.Parse(File.ReadAllText(Path.Combine(SqlScriptSteps.SolutionDirectory(), CapturePath)));
        }

        private static JArray Rows(string feature, string table)
        {
            return (JArray)Capture()["features"]![feature]![table]!;
        }

        private static JArray ReplayRows(string table)
        {
            var capture =
                JObject.Parse(File.ReadAllText(Path.Combine(SqlScriptSteps.SolutionDirectory(), ReplayCapturePath)));

            return (JArray)capture["features"]!["AgentReplays"]![table]!;
        }

        private static JArray ConfigurationRows(string feature, string table)
        {
            var capture =
                JObject.Parse(File.ReadAllText(Path.Combine(SqlScriptSteps.SolutionDirectory(),
                    ConfigurationCapturePath)));

            return (JArray)capture["features"]![feature]![table]!;
        }

        private static JArray EngineRows(string feature, string table)
        {
            var capture =
                JObject.Parse(File.ReadAllText(Path.Combine(SqlScriptSteps.SolutionDirectory(), EngineCapturePath)));

            return (JArray)capture["features"]![feature]![table]!;
        }

        private static JArray CaseAiRows(string feature, string table)
        {
            var capture =
                JObject.Parse(File.ReadAllText(Path.Combine(SqlScriptSteps.SolutionDirectory(), CaseAiCapturePath)));

            return (JArray)capture["features"]![feature]![table]!;
        }

        private static string Quoted(JToken value)
        {
            return "'" + value.Value<string>()!.Replace("'", "''") + "'";
        }

        private static JArray Replays()
        {
            return ReplayRows("CaseAgentReplay");
        }

        private Task<int> CountAsync(string sql)
        {
            return Db.ExecuteAsync<int>($"select count(*)::int from {sql}");
        }

        [Fact]
        public void TheCataloguePageNamesTheCaptureAndTheMigrationItDescribes()
        {
            var catalogue = File.ReadAllText(Path.Combine(SqlScriptSteps.SolutionDirectory(), CataloguePath));

            catalogue.Should().Contain(CapturePath);
            catalogue.Should().Contain("SeedDemonstrationFromExecution");
            catalogue.Should().Contain("capture_execution.py");
            catalogue.Should().Contain(CaseAiCapturePath);
            catalogue.Should().Contain("SeedDemonstrationCaseNarrativesAndTriage");
            catalogue.Should().Contain(ConfigurationCapturePath);
            catalogue.Should().Contain("SeedDemonstrationSavedSearchesAndFormValidators");
            catalogue.Should().Contain(EngineCapturePath);
            catalogue.Should().Contain("SeedDemonstrationNotificationsWatcherAndElevationRanges");
            catalogue.Should().Contain(ReplayCapturePath);
            catalogue.Should().Contain("SeedDemonstrationAgentReplays");
        }

        [Fact]
        public async Task EveryCapturedNotificationReachesItsRecipientAndATakeOverNamesACaseLockedToWhoTookItAsync()
        {
            var notifications = EngineRows("Notifications", "UserNotification");

            notifications.Should().NotBeEmpty();

            (await CountAsync($"\"UserNotification\" where \"Guid\" = {Quoted(notifications.First()["Guid"]!)}"))
                .Should().BeGreaterThan(0,
                    "the migration seeds this on every database; nothing was found, so the seed was not applied");

            foreach (var notification in notifications)
            {
                (await CountAsync($"\"UserNotification\" where \"Guid\" = {Quoted(notification["Guid"]!)} " +
                                  $"and \"RecipientUser\" = {Quoted(notification["RecipientUser"]!)} " +
                                  $"and \"KindId\" = {notification["KindId"]!.Value<int>()}"))
                    .Should().Be(1);
            }

            var takenOver = notifications.Count(n => n["KindId"]!.Value<int>() == 12);

            (await CountAsync("\"UserNotification\" n join \"Case\" c on c.\"Id\" = n.\"CaseId\" " +
                              "where n.\"KindId\" = 12 and c.\"Locked\" = 1 and c.\"LockedUser\" = n.\"ActorUser\" " +
                              "and (n.\"ArgumentsJson\"->>'caseId')::int = c.\"Id\" " +
                              "and exists (select 1 from \"CaseEvent\" e where e.\"CaseId\" = c.\"Id\" and e.\"CaseEventTypeId\" = 38 " +
                              "and n.\"DedupeKey\" = 'takeover:' || e.\"Id\")"))
                .Should().Be(takenOver,
                    "a take over names a case of this database, locked to who took it, with the event behind it");
        }

        [Fact]
        public async Task
            TheCapturedWatcherActivationsCarryAPreviousLocationAndTheCapturedRangesHoldAndDeclineAboveEveryRuleAsync()
        {
            var watched = EngineRows("WatcherMovement", "ActivationWatcher");
            var ranges = EngineRows("ResponseElevationRanges", "EntityAnalysisModelResponseElevationRange");

            watched.Should().Contain(w => w["PreviousLatitude"]!.Type != JTokenType.Null
                                          // ReSharper disable once CompareOfFloatsByEqualityOperator
                                          && w["PreviousLatitude"]!.Value<double>() != w["Latitude"]!.Value<double>(),
                "the capture holds an activation whose key had moved");
            ranges.Should().Contain(r => r["Hold"]!.Value<int>() == 1).And
                .Contain(r => r["Decline"]!.Value<int>() == 1);

            (await CountAsync(
                    $"\"EntityAnalysisModelResponseElevationRange\" where \"Guid\" = {Quoted(ranges.First()["Guid"]!)}"))
                .Should().BeGreaterThan(0,
                    "the migration seeds this on every database; nothing was found, so the seed was not applied");

            (await CountAsync(
                    "\"ActivationWatcher\" where \"PreviousLatitude\" is not null and \"PreviousLatitude\" <> \"Latitude\""))
                .Should().BeGreaterThanOrEqualTo(watched.Count(w => w["PreviousLatitude"]!.Type != JTokenType.Null
                                                                    // ReSharper disable once CompareOfFloatsByEqualityOperator
                                                                    && w["PreviousLatitude"]!.Value<double>() !=
                                                                    w["Latitude"]!.Value<double>()));

            foreach (var range in ranges)
            {
                (await CountAsync(
                        "\"EntityAnalysisModelResponseElevationRange\" g join \"EntityAnalysisModel\" m on m.\"Id\" = g.\"EntityAnalysisModelId\" " +
                        $"where g.\"Guid\" = {Quoted(range["Guid"]!)} and m.\"Guid\" = '90c425fd-101a-420b-91d1-cb7a24a969cc' " +
                        "and not exists (select 1 from \"EntityAnalysisModelActivationRule\" r where r.\"EntityAnalysisModelId\" = m.\"Id\" " +
                        "and coalesce(r.\"Deleted\", 0) = 0 and r.\"ResponseElevation\" >= g.\"Minimum\" " +
                        "and r.\"Name\" not in ('HoldDemonstrationPayments', 'DeclineDemonstrationPayments'))"))
                    .Should().Be(1,
                        "only the two rules for the mock payment channels reach a seeded range that holds or declines, so other behaviour is unchanged");
            }
        }

        [Fact]
        public async Task EveryCapturedSavedFilterBelongsToItsOwnerOnTheExampleCaseWorkflowAsync()
        {
            var filters = ConfigurationRows("SavedCaseSearches", "CaseSearchFilter");

            filters.Should().NotBeEmpty().And.OnlyContain(f => f["CreatedUser"]!.Value<string>() == "Administrator");

            (await CountAsync($"\"CaseSearchFilter\" where \"Guid\" = {Quoted(filters.First()["Guid"]!)}")).Should()
                .BeGreaterThan(0,
                    "the migration seeds this on every database; nothing was found, so the seed was not applied");

            foreach (var filter in filters)
            {
                (await CountAsync("\"CaseSearchFilter\" f join \"CaseWorkflow\" w on w.\"Id\" = f.\"CaseWorkflowId\" " +
                                  $"where f.\"Guid\" = {Quoted(filter["Guid"]!)} and f.\"Name\" = {Quoted(filter["Name"]!)} " +
                                  "and f.\"CreatedUser\" = 'Administrator' and coalesce(f.\"Deleted\", 0) = 0 " +
                                  "and lower(w.\"Name\") like 'detailed account financial transactions cases%' " +
                                  $"and f.\"FilterJson\" = {Quoted(filter["FilterJson"]!.ToString(Newtonsoft.Json.Formatting.None))}::jsonb"))
                    .Should().Be(1,
                        "a seeded filter is its owner's, on the example Case Workflow, with the captured conditions");
            }
        }

        [Fact]
        public async Task EveryCapturedFormValidatorIsActiveOnAFormThatExistsAndNamesAFieldOfItAsync()
        {
            var validators = ConfigurationRows("FormValidators", "CaseWorkflowFormValidator");

            validators.Should().NotBeEmpty();

            (await CountAsync($"\"CaseWorkflowFormValidator\" where \"Guid\" = {Quoted(validators.First()["Guid"]!)}"))
                .Should().BeGreaterThan(0,
                    "the migration seeds this on every database; nothing was found, so the seed was not applied");

            foreach (var validator in validators)
            {
                (await CountAsync(
                        "\"CaseWorkflowFormValidator\" v join \"CaseWorkflowForm\" f on f.\"Guid\" = v.\"CaseWorkflowFormGuid\" " +
                        $"where v.\"Guid\" = {Quoted(validator["Guid"]!)} and v.\"KindId\" = {validator["KindId"]!.Value<int>()} " +
                        "and v.\"Active\" = 1 and coalesce(v.\"Deleted\", 0) = 0 and coalesce(f.\"Deleted\", 0) = 0 " +
                        "and position(lower('name=\"' || v.\"FieldName\" || '\"') in lower(f.\"Html\")) > 0"))
                    .Should().Be(1,
                        "a seeded validator is active on a form of this database and checks a field of its template");
            }
        }

        [Fact]
        public void TheCaseCaptureHoldsOnlyModelWrittenRecommendationsAndNarrativesByTheSystemUser()
        {
            var runs = CaseAiRows("CaseTriage", "CaseAgentRun");

            runs.Should().NotBeEmpty();
            runs.Should().OnlyContain(r => r["ModelName"]!.Value<string>() != "smoke-seed"
                                           && r["Rationale"]!.Value<string>()!.Length > 0
                                           && r["Evidence"]!.Type != JTokenType.Null);
            runs.Where(r => r["StateId"]!.Value<int>() != 1).Should()
                .OnlyContain(r => r["DecidedUser"]!.Value<string>() == "Reviewer",
                    "a recommendation is decided by a second person");
            runs.Where(r => r["StateId"]!.Value<int>() == 3).Should()
                .OnlyContain(r => r["OverrideReason"]!.Type != JTokenType.Null, "an override carries its reason");

            CaseAiRows("CaseNarratives", "CaseNote").Should().NotBeEmpty().And
                .OnlyContain(n =>
                    n["CreatedUser"]!.Value<string>() == "Administrator" && n["FactsHash"]!.Type != JTokenType.Null);
        }

        [Fact]
        public async Task EveryCapturedRecommendationIsOnACaseInTheStateItWasLeftInAsync()
        {
            var runs = CaseAiRows("CaseTriage", "CaseAgentRun");

            (await CountAsync($"\"CaseAgentRun\" where \"Guid\" = {Quoted(runs.First()["Guid"]!)}")).Should()
                .BeGreaterThan(0,
                    "the migration seeds this on every database; nothing was found, so the seed was not applied");

            foreach (var run in runs)
            {
                (await CountAsync("\"CaseAgentRun\" r join \"Case\" c on c.\"Id\" = r.\"CaseId\" " +
                                  $"where r.\"Guid\" = {Quoted(run["Guid"]!)} " +
                                  $"and c.\"CaseKeyValue\" = {Quoted(run["_case"]!["caseKeyValue"]!)} " +
                                  $"and r.\"RecommendedOutcomeId\" = {run["RecommendedOutcomeId"]!.Value<int>()} " +
                                  $"and r.\"StateId\" = {run["StateId"]!.Value<int>()} " +
                                  $"and r.\"Rationale\" = {Quoted(run["Rationale"]!)}"))
                    .Should().Be(1, "a seeded recommendation sits on the case it was made for, word for word");
            }

            var overridden = runs.Count(r => r["StateId"]!.Value<int>() == 3);
            var guids = string.Join(",", runs.Select(r => Quoted(r["Guid"]!)));

            (await CountAsync(
                    "\"CaseAgentRun\" r join \"CaseEvent\" e on e.\"CaseId\" = r.\"CaseId\" and e.\"CaseEventTypeId\" = 31 " +
                    $"and e.\"After\" = r.\"OverrideReason\" where r.\"Guid\" in ({guids}) and r.\"StateId\" = 3"))
                .Should().Be(overridden, "an override leaves its reason in the history of the case");
        }

        [Fact]
        public async Task EveryCapturedNarrativeIsAVersionAboveTheTextItReplacedAsync()
        {
            var notes = CaseAiRows("CaseNarratives", "CaseNote");

            (await CountAsync(
                    $"\"CaseNote\" where \"KindId\" = 2 and \"SourceId\" = 3 and \"Note\" = {Quoted(notes.First()["Note"]!)}"))
                .Should().BeGreaterThan(0,
                    "the migration seeds this on every database; nothing was found, so the seed was not applied");

            foreach (var note in notes)
            {
                (await CountAsync("\"CaseNote\" n join \"Case\" c on c.\"Id\" = n.\"CaseId\" " +
                                  $"where n.\"KindId\" = 2 and n.\"SourceId\" = 3 and n.\"Note\" = {Quoted(note["Note"]!)} " +
                                  $"and c.\"CaseKeyValue\" = {Quoted(note["_case"]!["caseKeyValue"]!)} " +
                                  $"and n.\"FactsHash\" = {Quoted(note["FactsHash"]!)} " +
                                  "and (n.\"Version\" = 1 or exists (select 1 from \"CaseNote\" o where o.\"Id\" = n.\"SupersedesNoteId\" " +
                                  "and o.\"CaseId\" = n.\"CaseId\" and o.\"Version\" = n.\"Version\" - 1))"))
                    .Should().Be(1,
                        "a seeded narrative keeps its text and facts hash and follows the version before it");
            }
        }

        [Fact]
        public void TheCaptureNamesOnlySeededUsersAndHoldsEveryFeatureOfTheMigration()
        {
            var features = ((JObject)Capture()["features"]!).Properties().Select(p => p.Name).ToList();

            features.Should().Contain([
                "AskJoobySettingHistory", "AskJoobyPromptAdditions", "ModelGovernance", "EntityRiskRatings",
                "WorkingCalendarHolidays", "SavedJournalViews", "RuleBacktests"
            ]);

            features.Should().NotContain("AgentReplays",
                "the replays are seeded from their own capture, which keeps what the model wrote");
            ReplayRows("CaseAgentReplay").Select(r => r["CreatedUser"]!.Value<string>()).Should()
                .OnlyContain(u => u == "Administrator");

            var users = Capture().Descendants().OfType<JProperty>()
                .Where(p => p.Name.EndsWith("User", System.StringComparison.Ordinal) &&
                            p.Value.Type == JTokenType.String)
                .Select(p => p.Value.Value<string>()).Distinct().ToList();

            users.Should().BeSubsetOf(["Administrator", "Reviewer", "Supervisor", "Analyst"]);
        }

        [Fact]
        public async Task EveryCapturedReplayIsCompletedAndHoldsTheResultsThatWereCapturedAsync()
        {
            seeded.Should()
                .BeTrue(
                    "the migration seeds the replays on every database; nothing was found, so the seed was not applied");

            var results = ReplayRows("CaseAgentReplayResult");

            foreach (var replay in Replays())
            {
                var guid = replay["Guid"]!.Value<string>();
                var captured = results.Count(r => r["ReplayGuid"]!.Value<string>() == guid);
                var scored = results.Count(r => r["ReplayGuid"]!.Value<string>() == guid
                                                && r["RecommendedOutcomeId"]!.Type != JTokenType.Null);

                (await CountAsync($"\"CaseAgentReplay\" where \"Guid\" = '{guid}' and \"StatusId\" = 3 " +
                                  $"and \"CasesSelected\" = {captured} and \"CasesScored\" = {scored}"))
                    .Should().Be(1, "a seeded replay is completed and its counts are those of its results");

                (await CountAsync($"\"CaseAgentReplayResult\" where \"ReplayGuid\" = '{guid}'")).Should().Be(captured);
            }
        }

        [Fact]
        public async Task EveryScoredReplayResultKeepsTheReasonTheModelGaveWordForWordAsync()
        {
            seeded.Should()
                .BeTrue(
                    "the migration seeds the replays on every database; nothing was found, so the seed was not applied");

            var results = ReplayRows("CaseAgentReplayResult");

            results.Where(r => r["RecommendedOutcomeId"]!.Type != JTokenType.Null)
                .Should().OnlyContain(r => r["Rationale"]!.Type == JTokenType.String,
                    "a scored answer was parsed, and a parsed answer always has a reason");

            foreach (var result in results.Where(r => r["Rationale"]!.Type == JTokenType.String))
            {
                var evidence = result["Evidence"]!.Type == JTokenType.Null
                    ? "is null"
                    : $"= {Quoted(result["Evidence"]!)}";

                (await CountAsync("\"CaseAgentReplayResult\" r join \"Case\" c on c.\"Id\" = r.\"CaseId\" " +
                                  $"where r.\"ReplayGuid\" = '{result["ReplayGuid"]!.Value<string>()}' " +
                                  $"and c.\"CaseKeyValue\" = {Quoted(result["CaseKeyValue"]!)} " +
                                  $"and r.\"Rationale\" = {Quoted(result["Rationale"]!)} and r.\"Evidence\" {evidence}"))
                    .Should().BeGreaterThan(0,
                        "a seeded result keeps the reason and the evidence of the run it was captured from");
            }
        }

        [Fact]
        public async Task TheReplaysSeededBeforeReasonsWereKeptAreGoneAsync()
        {
            seeded.Should()
                .BeTrue(
                    "the migration seeds the replays on every database; nothing was found, so the seed was not applied");

            (await CountAsync("\"CaseAgentReplay\" where \"Guid\" in ('745c3e03-7f11-4d5b-bab7-d87ee635abb6', " +
                              "'2702741d-e4df-4558-b629-b6d47b4c06d3')")).Should().Be(0);

            (await CountAsync(
                "\"CaseAgentReplayResult\" where \"ReplayGuid\" in ('745c3e03-7f11-4d5b-bab7-d87ee635abb6', " +
                "'2702741d-e4df-4558-b629-b6d47b4c06d3')")).Should().Be(0);
        }

        [Fact]
        public async Task EveryReplayResultPointsAtAClosedCaseAndKeepsTheOutcomeThatWasCapturedAsync()
        {
            seeded.Should()
                .BeTrue(
                    "the migration seeds the replays on every database; nothing was found, so the seed was not applied");

            var results = ReplayRows("CaseAgentReplayResult");
            var guids = string.Join(",", Replays().Select(r => $"'{r["Guid"]!.Value<string>()}'"));

            (await CountAsync("\"CaseAgentReplayResult\" r join \"Case\" c on c.\"Id\" = r.\"CaseId\" " +
                              $"where r.\"ReplayGuid\" in ({guids}) and c.\"ClosedStatusId\" = 3"))
                .Should().Be(results.Count, "every result is keyed to a closed case of this database");

            foreach (var outcome in results.GroupBy(r => (Replay: r["ReplayGuid"]!.Value<string>(),
                         Human: r["HumanOutcomeId"]!.Value<int>(),
                         Recommended: r["RecommendedOutcomeId"]!.Type == JTokenType.Null
                             ? (int?)null
                             : r["RecommendedOutcomeId"]!.Value<int>())))
            {
                var recommended = outcome.Key.Recommended is null
                    ? "is null"
                    : $"= {outcome.Key.Recommended}";

                (await CountAsync($"\"CaseAgentReplayResult\" where \"ReplayGuid\" = '{outcome.Key.Replay}' " +
                                  $"and \"HumanOutcomeId\" = {outcome.Key.Human} and \"RecommendedOutcomeId\" {recommended}"))
                    .Should().Be(outcome.Count());
            }
        }

        [Fact]
        public async Task TheSeededSettingsAndPromptAdditionsLeaveAskJoobyBehavingAsItDoesByDefaultAsync()
        {
            seeded.Should()
                .BeTrue(
                    "the migration seeds the replays on every database; nothing was found, so the seed was not applied");

            foreach (var version in Rows("AskJoobySettingHistory", "AskJoobySettingVersion"))
            {
                (await CountAsync($"\"AskJoobySettingVersion\" where \"Key\" = '{version["Key"]!.Value<string>()}' " +
                                  $"and \"Version\" = {version["Version"]!.Value<int>()} " +
                                  $"and \"ActionId\" = {version["ActionId"]!.Value<int>()}"))
                    .Should().BeGreaterThanOrEqualTo(1);
            }

            Rows("AskJoobySettingHistory", "AskJoobySetting").Should()
                .OnlyContain(r => r["Deleted"]!.Value<int>() == 1,
                    "each seeded setting ends on a reset to its default");

            Rows("AskJoobyPromptAdditions", "AskJoobyPromptAddition").Should()
                .OnlyContain(r => !r["Active"]!.Value<bool>() || r["Deleted"]!.Value<int>() == 1,
                    "no seeded prompt addition is left in force");

            var additions = string.Join(",", Rows("AskJoobyPromptAdditions", "AskJoobyPromptAddition")
                .Select(r => $"'{r["Guid"]!.Value<string>()}'"));

            (await CountAsync($"\"AskJoobyPromptAddition\" where \"Guid\" in ({additions})"))
                .Should().Be(Rows("AskJoobyPromptAdditions", "AskJoobyPromptAddition").Count);

            (await CountAsync($"\"AskJoobyPromptAdditionVersion\" where \"Guid\" in ({additions})"))
                .Should().Be(Rows("AskJoobyPromptAdditions", "AskJoobyPromptAdditionVersion").Count);
        }

        [Fact]
        public async Task TheSeededBacktestsBelongToTheirRuleAndTheirSamplesResolveToTransactionsAsync()
        {
            seeded.Should()
                .BeTrue(
                    "the migration seeds the replays on every database; nothing was found, so the seed was not applied");

            foreach (var backtest in Rows("RuleBacktests", "EntityAnalysisModelBacktestInstance"))
            {
                var guid = backtest["Guid"]!.Value<string>();
                var rule = backtest["RuleName"]!.Value<string>();
                var fired = backtest["Result"]!["Fired"]!.Value<int>();

                (await CountAsync("\"EntityAnalysisModelBacktestInstance\" b " +
                                  "join \"EntityAnalysisModelActivationRule\" r on r.\"Id\" = b.\"RuleId\" " +
                                  $"where b.\"Guid\" = '{guid}' and b.\"RuleType\" = 'ActivationRule' and b.\"Status\" = 3 " +
                                  $"and r.\"Name\" = '{rule}' and (b.\"Result\"->>'Fired')::int = {fired}"))
                    .Should().Be(1, "a seeded backtest sits in the history of the rule it was run for");

                (await CountAsync("\"EntityAnalysisModelBacktestInstance\" b, " +
                                  "jsonb_each(b.\"Result\") f, jsonb_array_elements(f.value) s " +
                                  $"where b.\"Guid\" = '{guid}' and f.key like '%Samples' and f.key <> 'ErrorSamples' " +
                                  "and jsonb_typeof(f.value) = 'array' and not exists (select 1 from \"Archive\" a " +
                                  "where a.\"EntityAnalysisModelInstanceEntryGuid\"::text = s->>'EntityAnalysisModelInstanceEntryGuid')"))
                    .Should().Be(0, "every sample of a seeded backtest names a transaction of this database");
            }
        }

        [Fact]
        public async Task TheEntityRiskProposalsAreInTheStatesTheyWereLeftInAsync()
        {
            seeded.Should()
                .BeTrue(
                    "the migration seeds the replays on every database; nothing was found, so the seed was not applied");

            foreach (var request in Rows("EntityRiskRatings", "EntityRiskRatingRequest"))
            {
                (await CountAsync(
                        $"\"EntityRiskRatingRequest\" where \"Guid\" = '{request["Guid"]!.Value<string>()}' " +
                        $"and \"StateId\" = {request["StateId"]!.Value<int>()} " +
                        $"and \"KeyValue\" = '{request["KeyValue"]!.Value<string>()}'"))
                    .Should().Be(1);
            }

            (await CountAsync("\"EntityRiskRatingRequest\" q join \"EntityRiskRating\" r " +
                              "on r.\"TenantRegistryId\" = q.\"TenantRegistryId\" and r.\"KeyName\" = q.\"KeyName\" " +
                              "and r.\"KeyValue\" = q.\"KeyValue\" and r.\"Version\" = q.\"ResultingVersion\" " +
                              "where q.\"StateId\" = 2 and q.\"RequestedUser\" <> q.\"DecidedUser\" and q.\"KeyValue\" = 'ACC-441'"))
                .Should().Be(1, "the approved proposal produced the rating and was decided by a second person");
        }
    }
}