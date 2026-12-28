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
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Reprocessing;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Service.Invoke;
using Jube.Test.Service.Reprocessing.Models;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Newtonsoft.Json.Linq;
using InstanceRow = Jube.Data.Poco.EntityAnalysisModelReprocessingRuleInstance;
using RuleRow = Jube.Data.Poco.EntityAnalysisModelReprocessingRule;

namespace Jube.Test.Service.Reprocessing
{
// ReSharper disable MemberCanBeMadeStatic.Global, MemberCanBeMadeStatic.Local
    public sealed class ReplayModel(ReprocessingReplayFixture fixture, ModelScaffold scaffold) : IAsyncDisposable
    {
        private readonly List<Guid> entries = [];

        public ModelScaffold Scaffold => scaffold;

        public ReprocessingReplayFixture Fixture => fixture;

        public IReadOnlyList<Guid> Entries => entries;

        public Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel Engine =>
            fixture.Engine.FindActiveModel(scaffold.ModelGuid)
            ?? throw new InvalidOperationException("The replay model is not loaded into the engine.");

        public static async Task ConfigureAsync(ModelScaffold model, ReplayModelOptions options)
        {
            await ArchiveKeyEngineProbe.ScalarAsync(
                "WITH u AS (UPDATE \"EntityAnalysisModelActivationRule\" SET \"EnableReprocessing\" = 0 WHERE \"EntityAnalysisModelId\" = @model AND \"Name\" = 'VelocityDecline' RETURNING 1) SELECT count(*) FROM u",
                ("model", model.ModelId));

            await ArchiveKeyEngineProbe.ScalarAsync(
                "WITH u AS (UPDATE \"EntityAnalysisModelInlineScript\" SET \"Active\" = 0 WHERE \"EntityAnalysisModelId\" = @model AND \"Name\" = 'Event example: Activation Rule Skip' RETURNING 1) SELECT count(*) FROM u",
                ("model", model.ModelId));

            if (options.CounterRule)
            {
                await ArchiveKeyEngineProbe.ScalarAsync(
                    "WITH u AS (UPDATE \"EntityAnalysisModelActivationRule\" SET \"CoderRuleScript\" = E'If (TTLCounter(\"DeclinesByAccount\") >= 1) Then\\n    Return True\\nEnd If\\nReturn False' WHERE \"EntityAnalysisModelId\" = @model AND \"Name\" = 'CustomerGroupReview' RETURNING 1) SELECT count(*) FROM u",
                    ("model", model.ModelId));
            }

            if (options.Trace)
            {
                await ArchiveKeyEngineProbe.ScalarAsync(
                    "WITH u AS (UPDATE \"EntityAnalysisModel\" SET \"EnableTrace\" = 1, \"EnableLogs\" = 1, \"EnableLogsInfo\" = 1, \"EnableSampling\" = 0 WHERE \"Id\" = @model RETURNING 1) SELECT count(*) FROM u",
                    ("model", model.ModelId));
            }

            if (options.EnableResponseElevationLimit)
            {
                await ArchiveKeyEngineProbe.ScalarAsync(
                    "WITH u AS (UPDATE \"EntityAnalysisModel\" SET \"EnableResponseElevationLimit\" = 1, \"MaxResponseElevationInterval\" = 'h', \"MaxResponseElevationValue\" = 1, \"MaxResponseElevationThreshold\" = @threshold WHERE \"Id\" = @model RETURNING 1) SELECT count(*) FROM u",
                    ("model", model.ModelId), ("threshold", options.ResponseElevationLimitThreshold));
            }
        }

        public Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.
            EntityAnalysisModelActivationRule
            Rule(string name)
        {
            return Engine.Snapshot.ModelActivationRules.Single(r => r.Name == name);
        }

        public void StopMatching(string name)
        {
            Rule(name).ActivationRuleCompileDelegate = (_, _, _, _, _, _, _, _, _, _, _, _, _, _, _) => false;
        }

        public Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.
            EntityAnalysisModelActivationRule
            AddRule(string name, bool flagged, double elevation, bool visible = true)
        {
            var rule =
                new Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.
                    EntityAnalysisModelActivationRule
                    {
                        Id = 900000 + Engine.Snapshot.ModelActivationRules.Count,
                        Guid = Guid.NewGuid(),
                        Name = name,
                        Visible = visible,
                        EnableReprocessing = flagged,
                        EnableResponseElevation = elevation > 0,
                        ResponseElevation = (int)elevation,
                        ResponseElevationForeColor = "#000000",
                        ResponseElevationBackColor = "#ffffff",
                        ActivationSample = 1,
                        LastChangedDate = DateTime.UtcNow,
                        ActivationRuleCompileDelegate = (_, _, _, _, _, _, _, _, _, _, _, _, _, _, _) => true
                    };

            Engine.Snapshot.ModelActivationRules.Add(rule);

            return rule;
        }

        public static byte[] Request(string group, double amount, string channel = "CardNotPresent",
            string accountType = "Personal", DateTime? at = null)
        {
            return Encoding.UTF8.GetBytes($$"""
                                            {
                                              "TxnId": "{{Guid.NewGuid():N}}",
                                              "TxnDateTime": "{{at ?? DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ}}",
                                              "AccountId": "{{group}}-000123",
                                              "AccountType": "{{accountType}}",
                                              "Currency": "usd",
                                              "CurrencyAmount": {{amount.ToString(CultureInfo.InvariantCulture)}},
                                              "Channel": "{{channel}}",
                                              "Trusted": false,
                                              "IP": "10.1.2.3",
                                              "BusinessName": "Robert Mugabe",
                                              "PrecomputedScore": 0.42,
                                              "RelationshipManagerEmail": "manager@example.com",
                                              "Region": "EMEA",
                                              "AccountLatitude": 51.5074,
                                              "AccountLongitude": -0.1278
                                            }
                                            """);
        }

        public static string NewGroup()
        {
            return "G" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
        }

        public static DbContext Db()
        {
            return DataConnectionDbContext.GetResilientDbContextDataConnection(ModelScaffold.ConnectionString,
                TestLog.NoOp);
        }

        public async Task<Guid> InvokeAsync(string group, double amount = 50, string channel = "CardNotPresent",
            string accountType = "Personal", DateTime? at = null)
        {
            var response = await fixture.Api.InvokeAsync(scaffold, Request(group, amount, channel, accountType, at));

            response.Status.Should().Be(200, response.Body);

            var guid = Guid.Parse(response.String("EntityAnalysisModelInstanceEntryGuid")!);
            entries.Add(guid);

            await ArchiveKeyEngineProbe.ArchivedJsonAsync(guid);

            return guid;
        }

        public async Task<ReplayArchiveRow> ArchiveAsync(Guid entryGuid)
        {
            await using var dbContext = Db();

            var row = await dbContext.Archive.SingleAsync(s => s.EntityAnalysisModelInstanceEntryGuid == entryGuid);

            return new ReplayArchiveRow(row.Id, row.EntityAnalysisModelInstanceEntryGuid, JObject.Parse(row.Json),
                row.ResponseElevation, row.EntityAnalysisModelActivationRuleId, row.ActivationRuleCount,
                row.CreatedDate, row.Version, row.EntityAnalysisModelsReprocessingRuleInstanceId);
        }

        public async Task<DateTime?> LastRewrittenDateAsync(Guid entryGuid)
        {
            await using var dbContext = Db();

            return await dbContext.Archive.Where(w => w.EntityAnalysisModelInstanceEntryGuid == entryGuid)
                .Select(s => s.LastRewrittenDate).SingleAsync();
        }

        public async Task<ReprocessingRunResult> ReplayResultAsync(string coderRule = "Return True",
            double sample = 100)
        {
            await CreateInstanceAsync(coderRule, sample);

            var result = await TryRunNextAsync();

            result.Should().NotBeNull("an instance was queued for the model");

            return result!;
        }

        public async Task<int> ArchiveVersionCountAsync(Guid entryGuid)
        {
            await using var dbContext = Db();

            return await dbContext.ArchiveVersion.CountAsync(w => w.EntityAnalysisModelInstanceEntryGuid == entryGuid);
        }

        public async Task<IReadOnlyList<ReplayArchiveRow>> PreviousVersionsAsync(Guid entryGuid)
        {
            await using var dbContext = Db();

            return
            [
                .. (await dbContext.ArchiveVersion.Where(w => w.EntityAnalysisModelInstanceEntryGuid == entryGuid)
                    .OrderBy(o => o.Id).ToListAsync())
                .Select(row => new ReplayArchiveRow(row.Id, row.EntityAnalysisModelInstanceEntryGuid,
                    JObject.Parse(row.Json), row.ResponseElevation, row.EntityAnalysisModelActivationRuleId,
                    row.ActivationRuleCount, row.CreatedDate, row.Version,
                    row.EntityAnalysisModelsReprocessingRuleInstanceId))
            ];
        }

        public async Task TagAsync(Guid entryGuid, params string[] tags)
        {
            await using var dbContext = Db();

            var tenantRegistryId = await dbContext.EntityAnalysisModel.Where(w => w.Id == scaffold.ModelId)
                .Select(s => s.TenantRegistryId).SingleAsync();

            await new ArchiveRepository(dbContext).UpdateTagsByEntityAnalysisModelInstanceEntryGuidAsync(entryGuid,
                tags, tenantRegistryId!.Value);
        }

        public Task SetPayloadFieldAsync(Guid entryGuid, string name, string value)
        {
            return ArchiveKeyEngineProbe.ScalarAsync(
                "WITH u AS (UPDATE \"Archive\" SET \"Json\" = jsonb_set(\"Json\", ARRAY['payload', @name], to_jsonb(@value::text)) WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid RETURNING 1) SELECT count(*) FROM u",
                ("name", name), ("value", value), ("guid", entryGuid));
        }

        public async Task<Guid> InsertArchiveRowWithPayloadValueAsync(Guid sourceEntry, string field, string value,
            DateTime referenceDate)
        {
            var guid = Guid.NewGuid();

            await ArchiveKeyEngineProbe.ScalarAsync(
                "WITH i AS (INSERT INTO \"Archive\" (\"Json\", \"EntityAnalysisModelInstanceEntryGuid\", \"EntryKeyValue\", \"ResponseElevation\", \"EntityAnalysisModelId\", \"ActivationRuleCount\", \"CreatedDate\", \"ReferenceDate\") SELECT jsonb_set(\"Json\", ARRAY['payload', @field], to_jsonb(@value::text)), @guid, \"EntryKeyValue\", \"ResponseElevation\", \"EntityAnalysisModelId\", \"ActivationRuleCount\", \"CreatedDate\", @reference FROM \"Archive\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @source RETURNING 1) SELECT count(*) FROM i",
                ("field", field), ("value", value), ("guid", guid), ("source", sourceEntry),
                ("reference", referenceDate));

            entries.Add(guid);

            return guid;
        }

        public async Task<IReadOnlyList<Guid>> SeedPlainArchiveRowsAsync(int count, int secondsBeforeNow = 600)
        {
            var guids = Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToList();

            await using var dbContext = Db();

            await dbContext.ExecuteAsync(
                "INSERT INTO \"Archive\" (\"Json\", \"EntityAnalysisModelInstanceEntryGuid\", \"EntryKeyValue\", \"ResponseElevation\", \"EntityAnalysisModelId\", \"ActivationRuleCount\", \"CreatedDate\", \"ReferenceDate\") " +
                "SELECT jsonb_build_object('payload', jsonb_build_object('AccountId', 'Acc' || i, 'TxnId', 'Txn' || g, 'CurrencyAmount', 20 + i, " +
                "'TxnDateTime', to_char(((now() at time zone 'utc') - (@seconds - i) * interval '1 second'), 'YYYY-MM-DD\"T\"HH24:MI:SS'))), " +
                "g, 'Txn' || g, 0, @model, 0, (now() at time zone 'utc') - interval '1 hour', (now() at time zone 'utc') - (@seconds - i) * interval '1 second' " +
                "FROM unnest(@guids) WITH ORDINALITY AS t(g, i)",
                new DataParameter("model", scaffold.ModelId), new DataParameter("seconds", secondsBeforeNow),
                new DataParameter("guids", guids.ToArray()));

            entries.AddRange(guids);

            return guids;
        }

        public async Task<int> CreateInstanceAsync(string coderRule = "Return True", double sample = 100)
        {
            await using var dbContext = Db();

            var ruleId = await dbContext.InsertWithInt32IdentityAsync(new RuleRow
            {
                EntityAnalysisModelId = scaffold.ModelId, Name = "Replay" + Guid.NewGuid().ToString("N")[..8],
                RuleScriptTypeId = 2, CoderRuleScript = coderRule, BuilderRuleScript = "", Json = "{}",
                ReprocessingInterval = "y", ReprocessingValue = 10, ReprocessingSample = sample, Active = 1,
                Deleted = 0, Priority = 1, Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = "Test"
            });

            return await dbContext.InsertWithInt32IdentityAsync(new InstanceRow
            {
                EntityAnalysisModelReprocessingRuleId = ruleId, StatusId = 0, CreatedDate = DateTime.UtcNow,
                CreatedUser = "Test", Deleted = 0, Version = 1
            });
        }

        public async Task<InstanceRow> InstanceAsync(int instanceId)
        {
            await using var dbContext = Db();

            return await dbContext.EntityAnalysisModelReprocessingRuleInstance.SingleAsync(w => w.Id == instanceId);
        }

        public ReprocessingTaskStarter NewStarter(TimeSpan? progressInterval = null,
            Action<ReprocessingPageTiming>? pageCompleted = null)
        {
            return new ReprocessingTaskStarter(fixture.Engine.Engine.Context.Tasks.EntityAnalysisModelManager.Context)
            {
                ProgressInterval = progressInterval ?? TimeSpan.FromSeconds(10),
                PageCompleted = pageCompleted
            };
        }

        public async Task<ReprocessingRunResult?> TryRunNextAsync(ReprocessingTaskStarter? starter = null,
            CancellationToken token = default)
        {
            var active = Engine;

            await using var dbContext = Db();

            return await (starter ?? NewStarter()).RunNextAsync(dbContext,
                new KeyValuePair<int, Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel>(
                    active.Instance.Id, active), token);
        }

        public async Task<ReprocessingRunResult> ReplayAsync(string coderRule = "Return True", double sample = 100)
        {
            await CreateInstanceAsync(coderRule, sample);

            var result = await TryRunNextAsync();

            result.Should().NotBeNull("an instance was queued for the model");
            result!.Outcome.Should().Be(ReprocessingRunOutcome.Completed, result.Failure);

            return result;
        }

        public LiveModelState LiveState()
        {
            var engine = Engine;

            return new LiveModelState(
                engine.Counters.ModelInvokeCounter,
                engine.Counters.ModelInvokeGatewayCounter,
                engine.Counters.ModelResponseElevationCounter,
                engine.Counters.ResponseElevationCount,
                engine.ConcurrentQueues.ResponseElevationEntries.Count,
                engine.ConcurrentQueues.BillingResponseElevationJournal.Count,
                engine.Snapshot.ModelGatewayRules.Sum(s => s.ActivationCounter),
                engine.Snapshot.ModelGatewayRules.Sum(s => s.EvaluationCounter));
        }

        public void PrimeModelCounters(int value)
        {
            var counters = Engine.Counters;

            Interlocked.Exchange(ref counters.ModelInvokeCounter, value);
            Interlocked.Exchange(ref counters.ModelInvokeGatewayCounter, value);
            Interlocked.Exchange(ref counters.ModelResponseElevationCounter, value);
            Interlocked.Exchange(ref counters.ResponseElevationCount, value);
        }

        public void DrainResponseElevationQueue()
        {
            var queue = Engine.ConcurrentQueues.ResponseElevationEntries;

            while (queue.TryDequeue(out _))
            // codeql[cs/empty-block]
            {
            }
        }

        public void SampleGatewayAt(double sample)
        {
            foreach (var rule in Engine.Snapshot.ModelGatewayRules)
            {
                rule.GatewaySample = sample;
            }
        }

        public Task<long> CountAsync(string sql, params (string Name, object Value)[] parameters)
        {
            return ArchiveKeyEngineProbe.ScalarAsync(sql, parameters);
        }

        public async Task<long> WaitForCountAsync(string sql, long atLeast,
            params (string Name, object Value)[] parameters)
        {
            var deadline = DateTime.UtcNow.AddSeconds(60);
            long count;

            while ((count = await ArchiveKeyEngineProbe.ScalarAsync(sql, parameters)) < atLeast
                   && DateTime.UtcNow < deadline)
            {
                await Task.Delay(250);
            }

            return count;
        }

        public async ValueTask DisposeAsync()
        {
            await using var dbContext = Db();
            var id = new DataParameter("id", scaffold.ModelId);

            await dbContext.ExecuteAsync(
                "delete from \"ArchiveKeyVersion\" v using \"ArchiveKey\" k, \"Archive\" a where v.\"ArchiveKeyId\" = k.\"Id\" and k.\"EntityAnalysisModelInstanceEntryGuid\" = a.\"EntityAnalysisModelInstanceEntryGuid\" and a.\"EntityAnalysisModelId\" = @id",
                id);
            await dbContext.ExecuteAsync(
                "delete from \"ArchiveKey\" k using \"Archive\" a where k.\"EntityAnalysisModelInstanceEntryGuid\" = a.\"EntityAnalysisModelInstanceEntryGuid\" and a.\"EntityAnalysisModelId\" = @id",
                id);
            await dbContext.ExecuteAsync(
                "delete from \"ArchiveVersion\" v using \"Archive\" a where v.\"ArchiveId\" = a.\"Id\" and a.\"EntityAnalysisModelId\" = @id",
                id);
            await dbContext.ExecuteAsync("delete from \"Archive\" where \"EntityAnalysisModelId\" = @id", id);

            await dbContext.EntityAnalysisModelReprocessingRuleInstance
                .Where(w => w.EntityAnalysisModelReprocessingRule.EntityAnalysisModelId == scaffold.ModelId)
                .DeleteAsync();

            await dbContext.EntityAnalysisModelReprocessingRule.Where(w => w.EntityAnalysisModelId == scaffold.ModelId)
                .DeleteAsync();
        }
    }
}
// ReSharper restore MemberCanBeMadeStatic.Local, MemberCanBeMadeStatic.Global