/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Collections.Generic;
using FluentAssertions;
using Jube.Process.Guard;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessExpressionEvaluatorTests
    {
        private static readonly IReadOnlyDictionary<string, object?> variables = new Dictionary<string, object?>
        {
            ["x"] = "y",
            ["n"] = 5L,
            ["d"] = 2.5,
            ["flag"] = true,
            ["flagText"] = "true",
            ["blank"] = "",
            ["nothing"] = null,
            ["list"] = new JArray(),
            ["items"] = new JArray(1),
            ["numberText"] = "7"
        };

        [Theory]
        [InlineData("1 eq 1", true)]
        [InlineData("1 eq 2", false)]
        [InlineData("'a' eq 'a'", true)]
        [InlineData("x eq 'y'", true)]
        [InlineData("x eq 'z'", false)]
        [InlineData("x ne 'z'", true)]
        [InlineData("not empty x", true)]
        [InlineData("empty blank", true)]
        [InlineData("empty nothing", true)]
        [InlineData("empty list", true)]
        [InlineData("empty items", false)]
        [InlineData("empty missing", true)]
        [InlineData("not empty missing and missing eq 'a'", false)]
        [InlineData("true or missing", true)]
        [InlineData("false and missing", false)]
        [InlineData("true or false and false", true)]
        [InlineData("(true or false) and false", false)]
        [InlineData("true and not false", true)]
        [InlineData("false or false", false)]
        [InlineData("n gt 3", true)]
        [InlineData("n gt 5", false)]
        [InlineData("n ge 5", true)]
        [InlineData("n le 4", false)]
        [InlineData("n lt 6", true)]
        [InlineData("n le 5", true)]
        [InlineData("n lt 5", false)]
        [InlineData("n eq '5'", true)]
        [InlineData("numberText eq 7", true)]
        [InlineData("d ge 2.5", true)]
        [InlineData("d gt 2.5", false)]
        [InlineData("flag", true)]
        [InlineData("flagText", true)]
        [InlineData("flag eq true", true)]
        [InlineData("nothing eq null", true)]
        [InlineData("x eq null", false)]
        [InlineData("'b' gt 'a'", true)]
        [InlineData("  n eq 5  ", true)]
        [InlineData("not (n eq 5)", false)]
        [InlineData("not not flag", true)]
        public void ConditionsAreEvaluatedWithTheSamePrecedenceAsTheEngine(string expression, bool expected)
        {
            var result = ProcessExpressionEvaluator.EvaluateCondition(expression, variables);

            result.Succeeded.Should().BeTrue(result.Problem);
            result.Value.Should().Be(expected);
        }

        [Fact]
        public void AnUnknownVariableIsReportedByNameUnlessItIsTestedForEmptiness()
        {
            var result = ProcessExpressionEvaluator.EvaluateCondition("missing eq 'a'", variables);

            result.Succeeded.Should().BeFalse();
            result.Problem.Should().Contain("missing");
        }

        [Theory]
        [InlineData("plain text")]
        [InlineData("${n eq 5}")]
        [InlineData("foo.bar")]
        [InlineData("execution")]
        [InlineData("x + 1")]
        [InlineData("x == 'y'")]
        public void ExpressionsOutsideTheGrammarAreRefusedWithAReason(string expression)
        {
            var result = ProcessExpressionEvaluator.EvaluateCondition(expression, variables);

            result.Succeeded.Should().BeFalse();
            result.Problem.Should().NotBeNullOrWhiteSpace();
        }

        [Fact]
        public void AConditionThatIsNotTrueOrFalseIsRefusedAndNullIsFalse()
        {
            ProcessExpressionEvaluator.EvaluateCondition("'abc'", variables).Succeeded.Should().BeFalse();
            ProcessExpressionEvaluator.EvaluateCondition("n", variables).Succeeded.Should().BeFalse();

            var empty = ProcessExpressionEvaluator.EvaluateCondition("nothing", variables);

            empty.Succeeded.Should().BeTrue();
            empty.Value.Should().Be(false);
        }

        [Fact]
        public void ANumberCompareAgainstNonNumericTextExplainsItself()
        {
            var result = ProcessExpressionEvaluator.EvaluateCondition("n eq 'abc'", variables);

            result.Succeeded.Should().BeFalse();
            result.Problem.Should().Contain("not a number");
        }

        [Fact]
        public void ABoundVariableIsReturnedAsItsOwnTypeAndAMissingOneIsReported()
        {
            ProcessExpressionEvaluator.EvaluateVariable("x", variables).Value.Should().Be("y");
            ProcessExpressionEvaluator.EvaluateVariable("n", variables).Value.Should().Be(5L);
            ProcessExpressionEvaluator.EvaluateVariable("missing", variables).Succeeded.Should().BeFalse();
        }
    }
}
