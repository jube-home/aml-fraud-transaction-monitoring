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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Service.Invoke;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Service.Reprocessing
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ReprocessingReplayDecisionTests(ReprocessingReplayFixture fixture)
        : IClassFixture<ReprocessingReplayFixture>
    {
        [Fact]
        public async Task AFlaggedRuleThatNoLongerMatchesLowersTheElevationOnlyByItsOwnContributionAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup(), 5000);
            var before = await model.ArchiveAsync(entry);

            before.ResponseElevation.Should().Be(6);
            before.ActivationRuleCount.Should().Be(2);

            model.Rule("VelocityDecline").EnableReprocessing = true;
            model.Rule("CustomerGroupReview").EnableReprocessing = false;
            model.StopMatching("VelocityDecline");

            await model.ReplayAsync();

            var after = await model.ArchiveAsync(entry);

            after.ResponseElevation.Should().Be(2, "only the 6 that VelocityDecline contributed is lost");
            after.ActivationRuleCount.Should().Be(1);
            after.ActivationRuleId.Should().Be(model.Rule("CustomerGroupReview").Id);
            after.Json["activation"]!.Children<JProperty>().Select(p => p.Name).Should()
                .BeEquivalentTo("CustomerGroupReview", "CountLargePayment");
        }

        [Fact]
        public async Task AFlaggedRuleThatHasChangedOrWasDeletedKeepsTheArchivedElevationAsAFloorAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup(), 5000);

            model.Rule("CustomerGroupReview").EnableReprocessing = true;
            model.StopMatching("CustomerGroupReview");
            model.Rule("VelocityDecline").LastChangedDate = DateTime.UtcNow.AddHours(1);

            await model.ReplayAsync();

            var after = await model.ArchiveAsync(entry);

            after.ResponseElevation.Should().Be(6,
                "VelocityDecline changed after the archive, so what it contributed is unknown");
            after.Json["activation"]!.Children<JProperty>().Select(p => p.Name).Should()
                .Contain("VelocityDecline").And.NotContain("CustomerGroupReview");
        }

        [Fact]
        public async Task ARuleDeletedSinceKeepsItsArchivedOutcomeAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup(), 5000);
            var before = await model.ArchiveAsync(entry);

            model.Engine.Snapshot.ModelActivationRules.Remove(model.Rule("VelocityDecline"));

            await model.ReplayAsync();

            var after = await model.ArchiveAsync(entry);

            after.ResponseElevation.Should().Be(before.ResponseElevation);
            after.ActivationRuleCount.Should().Be(before.ActivationRuleCount);
            after.ActivationRuleId.Should().Be(before.ActivationRuleId);
            after.Json["activation"]!.Children<JProperty>().Select(p => p.Name).Should()
                .Contain("VelocityDecline");
        }

        [Fact]
        public async Task ANewlyAddedFlaggedRuleThatMatchesRaisesTheElevationAndIsListedAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup(), 50);
            var before = await model.ArchiveAsync(entry);

            before.ResponseElevation.Should().Be(2);

            var added = model.AddRule("NewFlaggedRule", true, 4);

            await model.ReplayAsync();

            var after = await model.ArchiveAsync(entry);

            after.ResponseElevation.Should().Be(4);
            after.ActivationRuleCount.Should().Be(2);
            after.ActivationRuleId.Should().Be(added.Id);
            after.Json["activation"]!.Children<JProperty>().Select(p => p.Name).Should()
                .Contain("NewFlaggedRule");
        }

        [Fact]
        public async Task AnUnflaggedRuleThatWouldMatchTodayButDidNotThenIsNotAddedAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup(), 50);
            var before = await model.ArchiveAsync(entry);

            model.AddRule("NewUnflaggedRule", false, 9);

            await model.ReplayAsync();

            var after = await model.ArchiveAsync(entry);

            after.ResponseElevation.Should().Be(before.ResponseElevation);
            after.ActivationRuleCount.Should().Be(before.ActivationRuleCount);
            after.Json["activation"]!.Children<JProperty>().Select(p => p.Name).Should()
                .NotContain("NewUnflaggedRule");
        }

        [Fact]
        public async Task AnUnflaggedRulesActivationEntryAndArchiveKeySurviveAReplayAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            model.Rule("VelocityDecline").ReportTable = true;

            var entry = await model.InvokeAsync(ReplayModel.NewGroup(), 5000);

            const string keySql =
                "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid AND \"Key\" = 'VelocityDecline' AND \"Deleted\" = 0";

            (await model.WaitForCountAsync(keySql, 1, ("guid", entry))).Should().Be(1);

            await model.ReplayAsync();

            var after = await model.ArchiveAsync(entry);

            after.Json["activation"]!["VelocityDecline"].Should().NotBeNull();
            after.Json["activation"]!["VelocityDecline"]!["visible"]!.Value<bool>().Should().BeTrue();
            (await model.CountAsync(keySql, ("guid", entry))).Should().Be(1);
        }

        [Fact]
        public async Task TheActivationCountIsTheKeptRulesPlusTheReevaluatedRulesAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup(), 5000);

            (await model.ArchiveAsync(entry)).ActivationRuleCount.Should().Be(2);

            model.AddRule("NewFlaggedRule", true, 1);

            await model.ReplayAsync();

            var after = await model.ArchiveAsync(entry);

            after.ActivationRuleCount.Should().Be(3,
                "VelocityDecline is kept, CustomerGroupReview and the new rule are re-evaluated, and CountLargePayment is kept but not visible");
            after.ResponseElevation.Should().Be(6);
        }

        [Fact]
        public async Task AReplayRunTwiceOverAKeptDecisionChangesNothingTheSecondTimeAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup(), 5000);

            await model.ReplayAsync();

            var second = await model.ReplayAsync();

            second.Rewritten.Should().Be(0);
            second.Unchanged.Should().Be(1);

            (await model.ArchiveVersionCountAsync(entry)).Should().BeLessThanOrEqualTo(1);
        }

        [Fact]
        public async Task ACoveredAbstractionIsRecomputedAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var group = ReplayModel.NewGroup();
            await model.InvokeAsync(group);
            var entry = await model.InvokeAsync(group);

            await ArchiveKeyEngineProbe.ScalarAsync(
                "WITH u AS (UPDATE \"Archive\" SET \"Json\" = jsonb_set(\"Json\", '{abstraction,VolumeIn24h}', '99') WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid RETURNING 1) SELECT count(*) FROM u",
                ("guid", entry));

            var result = await model.ReplayAsync();

            (await model.ArchiveAsync(entry)).Json.SelectToken("abstraction.VolumeIn24h")!.ToObject<double>().Should()
                .Be(2);
            result.PartialHistory.Should().Be(0);
        }

        [Fact]
        public async Task
            AnAbstractionRuleWithNoArchivedValueIsWrittenAndCountedAsPartialHistoryWhenTheCacheDoesNotCoverItAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var group = ReplayModel.NewGroup();
            await model.InvokeAsync(group);
            var entry = await model.InvokeAsync(group);

            await ArchiveKeyEngineProbe.ScalarAsync(
                "WITH u AS (UPDATE \"Archive\" SET \"Json\" = \"Json\" #- '{abstraction,VolumeIn24h}' WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid RETURNING 1) SELECT count(*) FROM u",
                ("guid", entry));

            await ReplayRespSnapshot.DeleteAsync(model.Scaffold, "");

            var result = await model.ReplayAsync();

            (await model.ArchiveAsync(entry)).Json.SelectToken("abstraction.VolumeIn24h").Should().NotBeNull();
            result.PartialHistory.Should().BeGreaterThan(0);
        }
    }
}