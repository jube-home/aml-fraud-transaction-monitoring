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
using System.Net;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using LinqToDB.Data;
using Xunit;
using EngineContext = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Context;
using EngineModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Workers.Counters
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class StoreRuleCounterValuesAuditTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private ModelScaffold scaffold = null!;
        private int activationRuleId;
        private int gatewayRuleId;

        public async Task InitializeAsync()
        {
            scaffold = await ModelScaffold.CreateAsync(ModelScaffoldOptions.Isolated);
            await using var dbContext = fx.GetDbContext();
            activationRuleId = (await dbContext.QueryToListAsync<int>(
                    $"SELECT \"Id\" FROM \"EntityAnalysisModelActivationRule\" WHERE \"EntityAnalysisModelId\" = {scaffold.ModelId} ORDER BY \"Id\" LIMIT 1"))
                .Single();
            gatewayRuleId = (await dbContext.QueryToListAsync<int>(
                    $"SELECT \"Id\" FROM \"EntityAnalysisModelGatewayRule\" WHERE \"EntityAnalysisModelId\" = {scaffold.ModelId} ORDER BY \"Id\" LIMIT 1"))
                .Single();
        }

        public async Task DisposeAsync()
        {
            await scaffold.DisposeAsync();
        }

        private static (EngineContext Context, EntityAnalysisModelActivationRule Rule, EntityModelGatewayRule Gateway)
            Build(DatabaseFixture fx, TestLog log, int modelId, int activationId, int gatewayId)
        {
            var rule = new EntityAnalysisModelActivationRule { Id = activationId };
            var gateway = new EntityModelGatewayRule { EntityAnalysisModelGatewayRuleId = gatewayId };
            var model = new EngineModel();
            model.PublishSnapshot(new ModelSnapshot { ModelActivationRules = [rule], ModelGatewayRules = [gateway] });
            var context = new EngineContext { Services = { Log = log, DbContext = fx.GetDbContext() } };
            context.EntityAnalysisModels.ActiveEntityAnalysisModels[modelId] = model;

            return (context, rule, gateway);
        }

        private async Task SetDatabaseCountersAsync(long activation, long evaluation, long forced)
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.ExecuteAsync(
                "UPDATE \"EntityAnalysisModelActivationRule\" SET \"ActivationCounter\" = @a, \"EvaluationCounter\" = @e, " +
                $"\"ForcedActivationCounter\" = @f, \"ActivationCounterDate\" = NULL WHERE \"Id\" = {activationRuleId}",
                new DataParameter("a", activation), new DataParameter("e", evaluation), new DataParameter("f", forced));
        }

        private async Task<(long Activation, long Evaluation, long Forced, DateTime? Date)> DatabaseCountersAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var rows = await dbContext.QueryToListAsync<CounterRow>(
                "SELECT \"ActivationCounter\" AS a, \"EvaluationCounter\" AS e, \"ForcedActivationCounter\" AS f, " +
                $"\"ActivationCounterDate\" AS d FROM \"EntityAnalysisModelActivationRule\" WHERE \"Id\" = {activationRuleId}");
            var row = rows.Single();

            return (row.A, row.E, row.F, row.D);
        }

        private async Task<List<HistoryRow>> HistoryAsync()
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.QueryToListAsync<HistoryRow>(
                "SELECT \"EvaluationCounter\" AS e, \"ActivationCounter\" AS a, \"ForcedActivationCounter\" AS f, " +
                $"\"Instance\" AS i FROM \"EntityAnalysisModelActivationRuleCounterHistory\" WHERE \"EntityAnalysisModelActivationRuleId\" = {activationRuleId}");
        }

        [Fact]
        public async Task TheInMemoryCountersAreAddedToTheDatabaseRecordedInHistoryAndSubtractedAsync()
        {
            await SetDatabaseCountersAsync(10, 20, 1);
            var date = new DateTime(2031, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var (context, rule, _) = Build(fx, TestLog.NoOp, scaffold.ModelId, activationRuleId, gatewayRuleId);
            rule.Counters.EvaluationCounter = 5;
            rule.Counters.ActivationCounter = 3;
            rule.Counters.ForcedActivationCounter = 2;
            rule.Counters.ActivationCounterDate = date;

            await context.StoreRuleCounterValuesAsync();

            var stored = await DatabaseCountersAsync();
            stored.Activation.Should().Be(13);
            stored.Evaluation.Should().Be(25);
            stored.Forced.Should().Be(3);
            stored.Date.Should().Be(date);
            var history = (await HistoryAsync()).Should().ContainSingle().Subject;
            (history.E, history.A, history.F).Should().Be((5L, 3L, 2L));
            history.I.Should().Be(Dns.GetHostName());
            (rule.Counters.EvaluationCounter, rule.Counters.ActivationCounter, rule.Counters.ForcedActivationCounter)
                .Should().Be((0L, 0L, 0L));
        }

        [Fact]
        public async Task ASecondFlushAddsOnlyWhatWasCountedSinceTheFirstAsync()
        {
            await SetDatabaseCountersAsync(0, 0, 0);
            var (context, rule, _) = Build(fx, TestLog.NoOp, scaffold.ModelId, activationRuleId, gatewayRuleId);
            rule.Counters.EvaluationCounter = 5;
            await context.StoreRuleCounterValuesAsync();

            rule.Counters.EvaluationCounter += 3;
            await context.StoreRuleCounterValuesAsync();

            (await DatabaseCountersAsync()).Evaluation.Should().Be(8);
            rule.Counters.EvaluationCounter.Should().Be(0);
            (await HistoryAsync()).Select(h => h.E).Should().BeEquivalentTo([5L, 3L]);
        }

        [Fact]
        public async Task ARuleWithBothCountersAtZeroIsNotWrittenAndLeavesNoHistoryAsync()
        {
            await SetDatabaseCountersAsync(4, 9, 0);
            var (context, _, _) = Build(fx, TestLog.NoOp, scaffold.ModelId, activationRuleId, gatewayRuleId);

            await context.StoreRuleCounterValuesAsync();

            var stored = await DatabaseCountersAsync();
            (stored.Activation, stored.Evaluation).Should().Be((4L, 9L));
            (await HistoryAsync()).Should().BeEmpty();
        }

        [Fact]
        public async Task AGatewayRuleCounterIsAddedToTheDatabaseAndSubtractedFromMemoryAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.ExecuteAsync(
                    "UPDATE \"EntityAnalysisModelGatewayRule\" SET \"ActivationCounter\" = 4, \"EvaluationCounter\" = 9 " +
                    $"WHERE \"Id\" = {gatewayRuleId}");
            }

            var (context, _, gateway) = Build(fx, TestLog.NoOp, scaffold.ModelId, activationRuleId, gatewayRuleId);
            gateway.Counters.EvaluationCounter = 6;
            gateway.Counters.ActivationCounter = 2;
            gateway.Counters.ActivationCounterDate = DateTime.UtcNow;

            await context.StoreRuleCounterValuesAsync();

            await using var verify = fx.GetDbContext();
            var rows = await verify.QueryToListAsync<CounterRow>(
                "SELECT \"ActivationCounter\" AS a, \"EvaluationCounter\" AS e, 0 AS f, NULL::timestamp AS d " +
                $"FROM \"EntityAnalysisModelGatewayRule\" WHERE \"Id\" = {gatewayRuleId}");
            (rows.Single().A, rows.Single().E).Should().Be((6L, 15L));
            (gateway.Counters.EvaluationCounter, gateway.Counters.ActivationCounter).Should().Be((0L, 0L));
        }

        [Fact]
        public async Task AFailedUpdateIsLoggedAndTheCountIsKeptForTheNextFlushAsync()
        {
            await SetDatabaseCountersAsync(10, 20, 1);
            var log = new TestLog();
            var (context, rule, _) = Build(fx, log, scaffold.ModelId, activationRuleId, gatewayRuleId);
            rule.Counters.ActivationCounter = 3;
            var name = $"wp3_counter_history_{Guid.NewGuid():N}";
            await using var dbContext = fx.GetDbContext();
            await dbContext.ExecuteAsync(
                $"CREATE FUNCTION \"{name}\"() RETURNS trigger LANGUAGE plpgsql AS " +
                "$$ BEGIN RAISE EXCEPTION 'rejected' USING ERRCODE = '23514'; END $$; " +
                $"CREATE TRIGGER \"{name}\" BEFORE INSERT ON \"EntityAnalysisModelActivationRuleCounterHistory\" " +
                $"FOR EACH ROW EXECUTE FUNCTION \"{name}\"()");

            try
            {
                await context.StoreRuleCounterValuesAsync();
            }
            finally
            {
                await dbContext.ExecuteAsync(
                    $"DROP TRIGGER \"{name}\" ON \"EntityAnalysisModelActivationRuleCounterHistory\"; DROP FUNCTION \"{name}\"()");
            }

            log.Entries.Where(e => e.Level == "ERROR").Should().ContainSingle().Which.Message.Should()
                .StartWith(
                    $"UpdateActivationRuleCounterAsync: Activation Rule ID {activationRuleId} has created an error as");
            (await DatabaseCountersAsync()).Activation.Should().Be(10);
            rule.Counters.ActivationCounter.Should().Be(3);
        }

        // ReSharper disable once ClassNeverInstantiated.Local
        private sealed class CounterRow
        {
            // ReSharper disable once UnusedAutoPropertyAccessor.Local
            public long A { get; set; }

            // ReSharper disable once UnusedAutoPropertyAccessor.Local
            public long E { get; set; }

            // ReSharper disable once UnusedAutoPropertyAccessor.Local
            public long F { get; set; }

            // ReSharper disable once UnusedAutoPropertyAccessor.Local
            public DateTime? D { get; set; }
        }

        // ReSharper disable once ClassNeverInstantiated.Local
        private sealed class HistoryRow
        {
            // ReSharper disable once UnusedAutoPropertyAccessor.Local
            public long E { get; set; }

            // ReSharper disable once UnusedAutoPropertyAccessor.Local
            public long A { get; set; }

            // ReSharper disable once UnusedAutoPropertyAccessor.Local
            public long F { get; set; }

            // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Local
            public string I { get; set; } = string.Empty;
        }
    }
}