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
using FluentAssertions;
using Jube.Dto.EntityAnalysisModelReprocessingRuleInstance;
using Jube.Service.EntityAnalysisModelReprocessingRuleInstance;
using Xunit;

namespace Jube.Test.Service.EntityAnalysisModelReprocessingRuleInstance
{
    using ReprocessingRuleInstancePoco = Data.Poco.EntityAnalysisModelReprocessingRuleInstance;

    [Trait("Category", "Unit")]
    public sealed class EntityAnalysisModelReprocessingRuleInstanceMapperTests
    {
        private const long Large = int.MaxValue + 10L;

        [Fact]
        public void ACountAboveTheIntegerRangeSurvives()
        {
            var dto = EntityAnalysisModelReprocessingRuleInstanceMapper.ToDto(new ReprocessingRuleInstancePoco
            {
                AvailableCount = Large, SampledCount = Large, MatchedCount = Large, ProcessedCount = Large,
                ErrorCount = Large, RewrittenCount = Large, UnchangedCount = Large, NoGatewayMatchCount = Large,
                PartialHistoryCount = Large
            });

            new[]
            {
                dto.AvailableCount, dto.SampledCount, dto.MatchedCount, dto.ProcessedCount, dto.ErrorCount,
                dto.RewrittenCount, dto.UnchangedCount, dto.NoGatewayMatchCount, dto.PartialHistoryCount
            }.Should().AllBeEquivalentTo(Large);
        }

        [Fact]
        public void TheRunRecordIsMapped()
        {
            var date = new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Unspecified);

            var dto = EntityAnalysisModelReprocessingRuleInstanceMapper.ToDto(new ReprocessingRuleInstancePoco
            {
                WindowFromDate = date, WindowToDate = date.AddDays(1), SnapshotDate = date.AddDays(2),
                RuleScriptTypeId = 2, RuleScript = "Return True", ReprocessingSample = 12.5, FailureCategoryId = 4
            });

            dto.WindowFromDate!.Value.UtcDateTime.Should().Be(date);
            dto.WindowToDate!.Value.UtcDateTime.Should().Be(date.AddDays(1));
            dto.SnapshotDate!.Value.UtcDateTime.Should().Be(date.AddDays(2));
            dto.RuleScriptTypeId.Should().Be(2);
            dto.RuleScript.Should().Be("Return True");
            dto.ReprocessingSample.Should().Be(12.5);
            dto.FailureCategoryId.Should().Be(4);
        }

        [Fact]
        public void ARunWithoutARecordMapsToNullsAndZeroCounts()
        {
            var dto = EntityAnalysisModelReprocessingRuleInstanceMapper.ToDto(new ReprocessingRuleInstancePoco());

            dto.WindowFromDate.Should().BeNull();
            dto.WindowToDate.Should().BeNull();
            dto.SnapshotDate.Should().BeNull();
            dto.RuleScriptTypeId.Should().BeNull();
            dto.RuleScript.Should().BeNull();
            dto.ReprocessingSample.Should().BeNull();
            dto.FailureCategoryId.Should().BeNull();
            dto.RewrittenCount.Should().Be(0);
            dto.UnchangedCount.Should().Be(0);
            dto.NoGatewayMatchCount.Should().Be(0);
            dto.PartialHistoryCount.Should().Be(0);
        }

        [Fact]
        public void NothingTheClientSuppliesForTheRecordReachesTheRow()
        {
            var poco = EntityAnalysisModelReprocessingRuleInstanceMapper.ToPoco(
                new EntityAnalysisModelReprocessingRuleInstanceDto
                {
                    WindowFromDate = DateTimeOffset.UtcNow, WindowToDate = DateTimeOffset.UtcNow,
                    SnapshotDate = DateTimeOffset.UtcNow, RuleScriptTypeId = 2, RuleScript = "Return True",
                    ReprocessingSample = 50, RewrittenCount = 1, UnchangedCount = 1, NoGatewayMatchCount = 1,
                    PartialHistoryCount = 1, FailureCategoryId = 1, FailureReason = "supplied"
                });

            poco.WindowFromDate.Should().BeNull();
            poco.WindowToDate.Should().BeNull();
            poco.SnapshotDate.Should().BeNull();
            poco.RuleScriptTypeId.Should().BeNull();
            poco.RuleScript.Should().BeNull();
            poco.ReprocessingSample.Should().BeNull();
            poco.RewrittenCount.Should().BeNull();
            poco.UnchangedCount.Should().BeNull();
            poco.NoGatewayMatchCount.Should().BeNull();
            poco.PartialHistoryCount.Should().BeNull();
            poco.FailureCategoryId.Should().BeNull();
        }

        [Fact]
        public void TheRowHasNoMemberForAFailureReasonTheClientSupplies()
        {
            typeof(ReprocessingRuleInstancePoco).GetProperty("FailureReason").Should().BeNull();
        }

        [Fact]
        public void TheAuditUsersTheClientSuppliesNeverReachTheRow()
        {
            var poco = EntityAnalysisModelReprocessingRuleInstanceMapper.ToPoco(
                new EntityAnalysisModelReprocessingRuleInstanceDto
                {
                    CreatedUser = "Administrator AND 1=1 --", UpdatedUser = "null ASC --",
                    DeletedUser = "null%' --"
                });

            poco.CreatedUser.Should().BeNull();
            poco.DeletedUser.Should().BeNull();
        }
    }
}