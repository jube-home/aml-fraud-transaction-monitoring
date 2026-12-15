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
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Test.Audit.Platform.Support.UpgradedClient;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "SeedState")]
    [Collection(UpgradedClientCollection.Name)]
    public sealed class UpgradedClientModelLoadsAuditTests(UpgradedClientFixture fixture)
    {
        [Fact]
        public async Task TheEngineLoadsEveryRuleListDictionaryCounterAndAdaptationTheClientModelHeldAsync()
        {
            await using var engine = await ModelEngineHost.StartAsync(new Dictionary<string, string>
            {
                ["ConnectionString"] = fixture.Database.ConnectionString,
                ["ReportConnectionString"] = fixture.Database.ConnectionString
            });

            var deadline = DateTime.UtcNow.AddSeconds(90);

            while (engine.FindActiveModel(fixture.ModelGuid)?.Snapshot.ModelActivationRules.Count is null or 0
                   && DateTime.UtcNow < deadline)
            {
                await Task.Delay(250);
            }

            var model = engine.FindActiveModel(fixture.ModelGuid);

            model.Should().NotBeNull($"the engine synchronises the client's model. Errors: {engine.RecentErrors()}");

            var snapshot = model!.Snapshot;

            var live = new Dictionary<string, int>();

            foreach (var table in new[]
                     {
                         "EntityAnalysisModelActivationRule", "EntityAnalysisModelAbstractionRule",
                         "EntityAnalysisModelAbstractionCalculation", "EntityAnalysisModelTtlCounter",
                         "EntityAnalysisModelGatewayRule", "EntityAnalysisModelHttpAdaptation",
                         "EntityAnalysisModelRequestXpath", "EntityAnalysisModelInlineFunction",
                         "EntityAnalysisModelInlineScript", "EntityAnalysisModelTag", "EntityAnalysisModelList",
                         "EntityAnalysisModelDictionary"
                     })
            {
                var owner = table is "EntityAnalysisModelList" or "EntityAnalysisModelDictionary"
                    ? $"\"EntityAnalysisModelGuid\" = '{fixture.ModelGuid}'"
                    : $"\"EntityAnalysisModelId\" = {fixture.ModelId}";

                live[table] = await fixture.Database.ScalarAsync<int>($"""
                                                                       select count(*)::int from "{table}"
                                                                       where {owner} and coalesce("Deleted", 0) = 0 and coalesce("Active", 0) = 1
                                                                       """);
            }

            using var scope = new AssertionScope();

            snapshot.ModelActivationRules.Should().HaveCount(live["EntityAnalysisModelActivationRule"]);
            snapshot.ModelActivationRules.Should().OnlyContain(o => o.ActivationRuleCompileDelegate != null,
                "every activation rule compiled");
            snapshot.ModelAbstractionRules.Should().HaveCount(live["EntityAnalysisModelAbstractionRule"]);
            snapshot.EntityAnalysisModelAbstractionCalculations.Should()
                .HaveCount(live["EntityAnalysisModelAbstractionCalculation"]);
            snapshot.ModelTtlCounters.Should().HaveCount(live["EntityAnalysisModelTtlCounter"]);
            snapshot.ModelGatewayRules.Should().HaveCount(live["EntityAnalysisModelGatewayRule"]);
            snapshot.EntityAnalysisModelAdaptations.Should().HaveCount(live["EntityAnalysisModelHttpAdaptation"]);
            snapshot.EntityAnalysisModelRequestXPaths.Should().HaveCount(live["EntityAnalysisModelRequestXpath"]);
            snapshot.EntityAnalysisModelInlineFunctions.Should().HaveCount(live["EntityAnalysisModelInlineFunction"]);
            snapshot.EntityAnalysisModelInlineScripts.Should().HaveCount(live["EntityAnalysisModelInlineScript"]);
            snapshot.EntityAnalysisModelTags.Should().HaveCount(live["EntityAnalysisModelTag"]);
            snapshot.EntityAnalysisModelLists.Should().HaveCount(live["EntityAnalysisModelList"]);
            snapshot.KvpDictionaries.Should().HaveCount(live["EntityAnalysisModelDictionary"]);
            snapshot.EntityAnalysisModelOverrides.Should()
                .NotBeEmpty("the former suppressions are loaded as overrides");
        }
    }
}