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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Reprocessing;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Service.Reprocessing
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ReprocessingReplayCarryOverTests(ReprocessingReplayFixture fixture)
        : IClassFixture<ReprocessingReplayFixture>
    {
        [Fact]
        public async Task ACounterWithNoArchivedValueIsAbsentFromTheRewrittenRecordNotZeroAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var rows = await model.SeedPlainArchiveRowsAsync(2);

            var result = await model.ReplayAsync();

            result.Rewritten.Should().Be(2);

            foreach (var row in rows)
            {
                var archive = await model.ArchiveAsync(row);

                (archive.Json["ttlCounter"] as JObject)?.Property("DeclinesByAccount").Should().BeNull();

                (await model.CountAsync(
                    "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid AND \"Deleted\" = 0 AND \"ProcessingTypeId\" = 13",
                    ("guid", row))).Should().Be(0);
            }
        }

        [Fact]
        public async Task ARuleThatReadsACarriedOverCounterSeesTheArchivedValueAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync(new Models.ReplayModelOptions
                { CounterRule = true });

            var group = ReplayModel.NewGroup();
            var first = await model.InvokeAsync(group, 5000);
            var second = await model.InvokeAsync(group, 5000);

            await ReplayRespSnapshot.DeleteAsync(model.Scaffold, "TtlCounter");

            await model.ReplayAsync();

            var seen = 0;

            foreach (var entry in new[] { first, second })
            {
                var archive = await model.ArchiveAsync(entry);
                var counter = archive.Json.SelectToken("ttlCounter.DeclinesByAccount")!.ToObject<double>();
                var activated = archive.Json.SelectToken("activation.CustomerGroupReview") != null;

                activated.Should().Be(counter >= 1, $"the rule reads the archived counter value {counter}");

                if (counter >= 1)
                {
                    seen++;
                }
            }

            seen.Should().BeGreaterThan(0, "the archived counter value, not the emptied live store, was read");
        }

        [Fact]
        public async Task AReplayRunTwiceLeavesTheSecondPassWithNoChangedRowsAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var group = ReplayModel.NewGroup();
            var first = await model.InvokeAsync(group, 5000);
            var second = await model.InvokeAsync(group, 50);

            var one = await model.ReplayAsync();

            one.Rewritten.Should().Be(2);
            one.Unchanged.Should().Be(0);

            var afterOne = await model.ArchiveAsync(first);
            var rewrittenDate = await model.LastRewrittenDateAsync(first);
            var keysAfterOne = await model.CountAsync(
                "SELECT count(*) FROM \"ArchiveKeyVersion\" v JOIN \"ArchiveKey\" k ON k.\"Id\" = v.\"ArchiveKeyId\" WHERE k.\"EntityAnalysisModelInstanceEntryGuid\" = @guid",
                ("guid", first));

            var two = await model.ReplayAsync();

            two.Matched.Should().Be(2);
            two.Rewritten.Should().Be(0);
            two.Unchanged.Should().Be(2);
            two.Errors.Should().Be(0);

            foreach (var entry in new[] { first, second })
            {
                (await model.ArchiveVersionCountAsync(entry)).Should().Be(1, "only the first pass wrote a version row");
            }

            var afterTwo = await model.ArchiveAsync(first);

            afterTwo.Version.Should().Be(afterOne.Version);
            afterTwo.InstanceId.Should().Be(afterOne.InstanceId);
            (await model.LastRewrittenDateAsync(first)).Should().Be(rewrittenDate);

            (await model.CountAsync(
                "SELECT count(*) FROM \"ArchiveKeyVersion\" v JOIN \"ArchiveKey\" k ON k.\"Id\" = v.\"ArchiveKeyId\" WHERE k.\"EntityAnalysisModelInstanceEntryGuid\" = @guid",
                ("guid", first))).Should().Be(keysAfterOne);
        }

        [Fact]
        public async Task ARowThatMatchesNoGatewayRuleIsLeftExactlyAsItWasAndCountedAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var group = ReplayModel.NewGroup();
            var live = await model.InvokeAsync(group);
            var silent = await model.InsertArchiveRowWithPayloadValueAsync(live, "CurrencyAmount", "0",
                DateTime.UtcNow.AddMinutes(-1));

            var before = await model.ArchiveAsync(silent);

            var result = await model.ReplayAsync();

            result.NoGatewayMatch.Should().Be(1);
            result.Rewritten.Should().Be(1);
            result.Matched.Should().Be(2);

            var after = await model.ArchiveAsync(silent);

            JToken.DeepEquals(after.Json, before.Json).Should().BeTrue();
            after.Version.Should().Be(before.Version);
            after.InstanceId.Should().BeNull();
            after.ResponseElevation.Should().Be(before.ResponseElevation);
            (await model.ArchiveVersionCountAsync(silent)).Should().Be(0);
            (await model.LastRewrittenDateAsync(silent)).Should().BeNull();
        }

        [Fact]
        public async Task TheLastRewrittenDateIsSetOnARewrittenRowAndLeftNullOnAnUntouchedOneAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var live = await model.InvokeAsync(ReplayModel.NewGroup());
            var silent = await model.InsertArchiveRowWithPayloadValueAsync(live, "CurrencyAmount", "0",
                DateTime.UtcNow.AddMinutes(-1));

            (await model.LastRewrittenDateAsync(live)).Should().BeNull();

            var started = DateTime.UtcNow.AddSeconds(-5);

            await model.ReplayAsync();

            (await model.LastRewrittenDateAsync(live)).Should().BeAfter(started);
            (await model.LastRewrittenDateAsync(silent)).Should().BeNull();
        }

        [Fact]
        public async Task AConversionErrorIsACategoryAndCarriesNoDatabaseTextAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var live = await model.InvokeAsync(ReplayModel.NewGroup());
            await model.InsertArchiveRowWithPayloadValueAsync(live, "CurrencyAmount", "not-a-number",
                DateTime.UtcNow.AddMinutes(-1));

            var instance = await model.CreateInstanceAsync();
            var result = await model.TryRunNextAsync();

            result!.Outcome.Should().Be(ReprocessingRunOutcome.Completed);
            result.Errors.Should().Be(1);
            result.Failure.Should().BeNull();

            var stored = System.Text.Json.JsonSerializer.Serialize(await model.InstanceAsync(instance));

            foreach (var text in new[] { "22P02", "invalid input syntax", "not-a-number" })
            {
                stored.Should().NotContain(text);
            }
        }

        [Fact]
        public async Task AFailedRunReportsAFixedSentenceAndNeverTheDatabaseTextAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            await model.InvokeAsync(ReplayModel.NewGroup());

            var services = fixture.Engine.Engine.Context.Tasks.EntityAnalysisModelManager.Context.Services;
            var original = services.ReportConnectionString;

            services.ReportConnectionString =
                "Host=127.0.0.1;Port=1;Database=nothing;Username=nobody;Password=nothing;Timeout=2";

            ReprocessingRunResult result;

            try
            {
                result = await model.ReplayResultAsync();
            }
            finally
            {
                services.ReportConnectionString = original;
            }

            result.Outcome.Should().Be(ReprocessingRunOutcome.Failed);
            result.Failure.Should().Be(ReprocessingFailureSentences.Unexpected);
        }
    }
}