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
using System;
using FluentAssertions;
using Jube.Data.Query;
using Jube.Data.Repository.Models;
using Xunit;

namespace Jube.Test.Audit.Platform.EntityApproval
{
    [Trait("Category", "Unit")]
    public sealed class ApprovalRequirementsAuditTests
    {
        private static Func<string, string> Settings(Dictionary<string, string> values)
        {
            return key => values.GetValueOrDefault(key)!;
        }

        [Theory]
        [InlineData(null, 1)]
        [InlineData("2", 2)]
        [InlineData("10", 10)]
        public void TheGlobalSettingAppliesToEveryKindAndDefaultsToOne(string? global, int expected)
        {
            var values = new Dictionary<string, string>();

            if (global != null)
            {
                values["ApprovalsRequired"] = global;
            }

            var requirements = ApprovalRequirements.FromSettings(Settings(values));

            foreach (var kind in Enum.GetValues<EntityApprovalKind>())
            {
                requirements.For(kind).Should().Be(expected, kind.ToString());
            }
        }

        [Fact]
        public void APerKindSettingOverridesTheGlobalOneForThatKindOnly()
        {
            var requirements = ApprovalRequirements.FromSettings(Settings(new Dictionary<string, string>
            {
                ["ApprovalsRequired"] = "2", ["ApprovalsRequiredEntityAnalysisModel"] = "3"
            }));

            requirements.For(EntityApprovalKind.EntityAnalysisModel).Should().Be(3);
            requirements.For(EntityApprovalKind.EntityAnalysisModelList).Should().Be(2);
        }

        [Theory]
        [InlineData("{\"1\":0}", 0, true)]
        [InlineData("{\"1\":11}", 2, false)]
        [InlineData("{\"99\":2}", 2, false)]
        [InlineData("{\"x\":2}", 2, false)]
        [InlineData("not json", 2, false)]
        [InlineData(null, 2, false)]
        public void AModelRequirementIsAppliedOnlyWhenWellFormedAndInRange(string? json, int expectedForKindOne,
            bool anyWithout)
        {
            var requirements = ApprovalRequirements
                .FromSettings(Settings(new Dictionary<string, string> { ["ApprovalsRequired"] = "2" }))
                .WithModel(json!);

            requirements.For(EntityApprovalKind.EntityAnalysisModel).Should().Be(expectedForKindOne);
            requirements.For(EntityApprovalKind.EntityAnalysisModelList).Should().Be(2);
            requirements.AnyWithoutApproval().Should().Be(anyWithout);
        }

        [Fact]
        public void FormatWritesTheKindIdsInOrderAndAnEmptyMapAsNull()
        {
            ApprovalRequirements.Format(new Dictionary<EntityApprovalKind, int>
            {
                [EntityApprovalKind.EntityAnalysisModelList] = 0, [EntityApprovalKind.EntityAnalysisModel] = 2
            }).Should().Be("{\"1\":2,\"2\":0}");

            ApprovalRequirements.Format(new Dictionary<EntityApprovalKind, int>()).Should().BeNull();
        }
    }
}
