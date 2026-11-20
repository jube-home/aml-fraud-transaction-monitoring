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

using FluentAssertions;
using Jube.AskJooby.Planning.Models;
using Jube.AskJooby.Validation;
using Jube.AskJooby.Validation.Models;
using Xunit;

namespace Jube.Test.AskJooby.Relevance
{
    [Trait("Category", "AskJooby")]
    public sealed class ResponseValidatorOnTaskTests
    {
        [Fact]
        public void ThePromptAsksForAddressesOnlyWhenTheCheckIsOn()
        {
            ResponseValidator.BuildTask("q", "", "r").Should().NotContain("ADDRESSES");

            var task = ResponseValidator.BuildTask("q", "", "r", onTaskCheck: true);

            task.Should().Contain("ADDRESSES: [YES, PARTIAL or NO").And.NotContain("UNADDRESSED");
        }

        [Fact]
        public void APlanIsListedAndTheUnaddressedLineIsRequestedOnlyWhenOneExists()
        {
            var task = ResponseValidator.BuildTask("q", "", "r", onTaskCheck: true,
                planSteps: "1. Find the model\n2. Count the rows");

            task.Should().Contain("1. Find the model").And.Contain("2. Count the rows");
            task.Should().Contain("UNADDRESSED:");
        }

        [Theory]
        [InlineData("STATUS: PASSED\nREASON:\nADDRESSES: YES", AskAddressed.Yes)]
        [InlineData("STATUS: PASSED\nREASON:\naddresses: partial", AskAddressed.Partial)]
        [InlineData("STATUS: PASSED\nREASON:\nADDRESSES: NO", AskAddressed.No)]
        [InlineData("STATUS: PASSED\nREASON:", AskAddressed.Unknown)]
        public void ParsesTheVerdictOnAPassedCheck(string output, AskAddressed expected)
        {
            var result = ResponseValidator.ParseResult(output);

            result.Approved.Should().BeTrue();
            result.AddressesAsk.Should().Be(expected);
        }

        [Fact]
        public void TheVerdictIsParsedOnAFailedCheckWithoutSwallowingTheReason()
        {
            var result = ResponseValidator.ParseResult(
                "STATUS: FAILED\nREASON: The key AskJoobyFoo is invented.\nKIND: ERROR\nADDRESSES: PARTIAL\nUNADDRESSED: 2, 3");

            result.Approved.Should().BeFalse();
            result.Feedback.Should().Be("The key AskJoobyFoo is invented.");
            result.FailureKind.Should().Be(ValidationFailureKind.Error);
            result.AddressesAsk.Should().Be(AskAddressed.Partial);
            result.UnaddressedSteps.Should().Equal(2, 3);
        }

        [Fact]
        public void TheReasonStopsAtTheVerdictLineWhenThereIsNoKind()
        {
            var result = ResponseValidator.ParseResult("STATUS: FAILED\nREASON: Something off.\nADDRESSES: NO");

            result.Feedback.Should().Be("Something off.");
            result.AddressesAsk.Should().Be(AskAddressed.No);
        }

        [Fact]
        public void UnaddressedStepsAreOnlyReadFromTheUnaddressedLine()
        {
            var result = ResponseValidator.ParseResult(
                "STATUS: PASSED\nREASON:\nADDRESSES: PARTIAL\nUNADDRESSED: Step 2 and step 4.");

            result.UnaddressedSteps.Should().Equal(2, 4);
            ResponseValidator.ParseResult("STATUS: PASSED\nREASON:\nADDRESSES: PARTIAL\nUNADDRESSED:")
                .UnaddressedSteps.Should().BeNull();
        }

        [Fact]
        public void TheNoteNamesTheUnaddressedStepsAndSaysItIsNotAFindingOfError()
        {
            var plan = new PlanSnapshot(1,
            [
                new PlanStepState(1, "Find the model", null, null, "found", PlanStepStatus.Done),
                new PlanStepState(2, "Count the rows", null, null, "counted", PlanStepStatus.Pending)
            ], null);

            var steps = OnTaskNote.UnaddressedStepTexts(plan, [2, 9]);

            steps.Should().Equal("2. Count the rows");

            var note = OnTaskNote.Build(AskAddressed.Partial, steps);

            note.Should().Contain("only part of what was asked").And.Contain("2. Count the rows")
                .And.Contain("not a finding that anything stated is wrong");
            OnTaskNote.Build(AskAddressed.No, []).Should().Contain("does not address what was asked")
                .And.NotContain("Steps of the plan");
        }
    }
}
