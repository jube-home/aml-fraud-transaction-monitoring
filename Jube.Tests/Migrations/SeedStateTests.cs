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
using FluentAssertions.Execution;
using Jube.Test.Infrastructure.SeedStateDatabase;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "SeedState")]
    public sealed class SeedStateTests
    {
        public static IEnumerable<object[]> States()
        {
            return SeedState.All.Select(s => new object[] { s.Name });
        }

        [Theory]
        [MemberData(nameof(States))]
        public async Task EveryStateEndsWithTheSeedsAppliedAndNothingAPersonChangedAlteredAsync(string name)
        {
            var state = SeedState.Named(name);

            await using var database = await SeedStateDatabase.CreateAsync(state);

            await database.MigrateAsync();

            var target = await database.TargetAsync();
            var untouched = await database.UntouchedViolationsAsync();
            var applied = await database.AppliedFailuresAsync();

            using var scope = new AssertionScope();

            target.Should().Be(state.ExpectedTarget, "the bring-in decides the target once for the database");

            untouched.Should().BeEmpty("a row a person changed is never updated, revived or merged into");

            applied.Should().BeEmpty(
                "every seed ends applied: a unit row with target 1 or 2, its rows approved, its content present");
        }

        [Fact]
        public async Task ARenamedExampleModelReceivesNoWorkflowOrStatusFromTheSeedsAsync()
        {
            await using var database = await SeedStateDatabase.CreateAsync(SeedState.Named("model-renamed"));

            await database.MigrateAsync();

            (await database.ScalarAsync<int>("""
                                             select count(*)::int from "CaseWorkflow" w
                                             join "EntityAnalysisModel" m on m."Id" = w."EntityAnalysisModelId"
                                             where m."Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc' and coalesce(w."Deleted", 0) = 0
                                               and w."Name" <> 'Card Payment Cases'
                                             """)).Should()
                .Be(0, "nothing is created under the model a person renamed");

            (await database.ScalarAsync<int>("""
                                             select count(*)::int from "CaseWorkflow" w
                                             join "EntityAnalysisModel" m on m."Id" = w."EntityAnalysisModelId"
                                             where m."Name" like '%(Demonstration)' and coalesce(w."Deleted", 0) = 0
                                             """)).Should().BeGreaterThan(0,
                "the demonstration copy still receives its workflow");
        }

        [Fact]
        public async Task ARowAPersonSeededByHandIsNeverDuplicatedBySeedingAsync()
        {
            await using var database = await SeedStateDatabase.CreateAsync(SeedState.Named("seeded-by-hand"));

            await database.MigrateAsync();

            (await database.ScalarAsync<int>("""
                                             select count(*)::int from "VisualisationRegistry"
                                             where "Name" = 'Rules: Gateway and Sampling' and coalesce("Deleted", 0) = 0
                                             """)).Should().Be(1);

            (await database.ScalarAsync<int>("""
                                             select count(*)::int from "EntityAnalysisModelList"
                                             where "Name" = 'HighRiskCountries' and coalesce("Deleted", 0) = 0
                                             """)).Should().Be(1);

            (await database.ScalarAsync<int>("""
                                             select count(*)::int from "CaseWorkflowStatus"
                                             where "Name" = 'Smoke: Admin Only' and coalesce("Deleted", 0) = 0
                                             """)).Should().Be(1);
        }
    }
}