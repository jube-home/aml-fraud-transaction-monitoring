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
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Data.Query;
using Jube.Data.Repository.Models;
using Xunit;

namespace Jube.Test.Repository
{
    [Trait("Category", "Unit")]
    public class ApprovalRequirementsTests
    {
        private static ApprovalRequirements From(Dictionary<string, string> settings)
        {
            return ApprovalRequirements.FromSettings(settings.GetValueOrDefault);
        }

        [Fact]
        public void WithNothingConfiguredEveryKindNeedsOneApproval()
        {
            var requirements = From([]);

            using var scope = new AssertionScope();
            requirements.For(EntityApprovalKind.EntityAnalysisModel).Should().Be(1);
            requirements.For(EntityApprovalKind.EntityAnalysisModelHoldDecision).Should().Be(1);
            requirements.AnyWithoutApproval().Should().BeFalse();
            ApprovalRequirements.Defaults.For(EntityApprovalKind.EntityAnalysisModelOverride).Should().Be(1);
        }

        [Fact]
        public void TheSettingForOneKindOverridesTheSettingForEveryKind()
        {
            var requirements = From(new Dictionary<string, string>
            {
                ["ApprovalsRequired"] = "2",
                ["ApprovalsRequiredEntityAnalysisModelOverride"] = "0"
            });

            using var scope = new AssertionScope();
            requirements.For(EntityApprovalKind.EntityAnalysisModelListValue).Should().Be(2);
            requirements.For(EntityApprovalKind.EntityAnalysisModelOverride).Should().Be(0);
            requirements.AnyWithoutApproval().Should().BeTrue();
        }

        [Theory]
        [InlineData("-1")]
        [InlineData("two")]
        [InlineData("")]
        [InlineData(" 0")]
        [InlineData("+0")]
        public void ASettingThatCannotBeReadResolvesToOneNeverToNone(string value)
        {
            From(new Dictionary<string, string> { ["ApprovalsRequired"] = value })
                .For(EntityApprovalKind.EntityAnalysisModel).Should().Be(1);
        }

        [Theory]
        [InlineData("11", 11)]
        [InlineData("50", 50)]
        [InlineData(" 2", 2)]
        [InlineData("+2", 2)]
        public void ASettingAboveTenOrWithWhitespaceOrASignIsTakenAsWrittenAndNeverLowered(string value,
            int expected)
        {
            From(new Dictionary<string, string> { ["ApprovalsRequired"] = value })
                .For(EntityApprovalKind.EntityAnalysisModel).Should().Be(expected);
        }

        [Fact]
        public void AModelsOwnNumbersOverrideTheSettingsForTheKindsItNames()
        {
            var requirements = From(new Dictionary<string, string> { ["ApprovalsRequired"] = "2" })
                .WithModel("{\"22\":0,\"7\":3}");

            using var scope = new AssertionScope();
            requirements.For(EntityApprovalKind.EntityAnalysisModelOverride).Should().Be(0);
            requirements.For((EntityApprovalKind)7).Should().Be(3);
            requirements.For(EntityApprovalKind.EntityAnalysisModelActivationRuleOverride).Should().Be(2);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("{\"22\":11}")]
        [InlineData("{\"22\":-1}")]
        [InlineData("{\"22\":null}")]
        [InlineData("{\"999\":0}")]
        [InlineData("{\"override\":0}")]
        public void AModelValueThatCannotBeReadLeavesTheSettingInForce(string modelRequirements)
        {
            ApprovalRequirements.Defaults.WithModel(modelRequirements)
                .For(EntityApprovalKind.EntityAnalysisModelOverride).Should().Be(1);
        }

        [Fact]
        public void TheStoredFormIsOrderedByKindAndReadsBackTheSame()
        {
            var stored = ApprovalRequirements.Format(new Dictionary<EntityApprovalKind, int>
            {
                [EntityApprovalKind.EntityAnalysisModelActivationRuleOverride] = 2,
                [EntityApprovalKind.EntityAnalysisModelOverride] = 0
            });

            using var scope = new AssertionScope();
            stored.Should().Be("{\"22\":0,\"23\":2}");
            ApprovalRequirements.Parse(stored).Should().HaveCount(2);
            ApprovalRequirements.Format(new Dictionary<EntityApprovalKind, int>()).Should().BeNull();
        }
    }
}
