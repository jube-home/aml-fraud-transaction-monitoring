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
        [InlineData("${1 == 1}", true)]
        [InlineData("${1 == 2}", false)]
        [InlineData("${'a' == 'a'}", true)]
        [InlineData("${\"a\" != 'b'}", true)]
        [InlineData("${x == 'y'}", true)]
        [InlineData("${x eq 'z'}", false)]
        [InlineData("${x ne 'z'}", true)]
        [InlineData("${!empty x}", true)]
        [InlineData("${not empty x}", true)]
        [InlineData("${empty blank}", true)]
        [InlineData("${empty nothing}", true)]
        [InlineData("${empty list}", true)]
        [InlineData("${empty items}", false)]
        [InlineData("${empty missing}", true)]
        [InlineData("${!empty missing && missing == 'a'}", false)]
        [InlineData("${true || missing}", true)]
        [InlineData("${false && missing}", false)]
        [InlineData("${true || false && false}", true)]
        [InlineData("${(true || false) && false}", false)]
        [InlineData("${true and not false}", true)]
        [InlineData("${false or false}", false)]
        [InlineData("${n > 3}", true)]
        [InlineData("${n gt 5}", false)]
        [InlineData("${n >= 5}", true)]
        [InlineData("${n le 4}", false)]
        [InlineData("${n lt 6}", true)]
        [InlineData("${n <= 5}", true)]
        [InlineData("${n < 5}", false)]
        [InlineData("${n == '5'}", true)]
        [InlineData("${numberText == 7}", true)]
        [InlineData("${d >= 2.5}", true)]
        [InlineData("${d > 2.5}", false)]
        [InlineData("${flag}", true)]
        [InlineData("${flagText}", true)]
        [InlineData("${flag == true}", true)]
        [InlineData("${nothing == null}", true)]
        [InlineData("${x == null}", false)]
        [InlineData("${'b' > 'a'}", true)]
        [InlineData("#{n == 5}", true)]
        [InlineData("  ${ n == 5 }  ", true)]
        [InlineData("${!(n == 5)}", false)]
        [InlineData("${!!flag}", true)]
        public void ConditionsAreEvaluatedWithTheSamePrecedenceAsTheEngine(string expression, bool expected)
        {
            var result = ProcessExpressionEvaluator.EvaluateCondition(expression, variables);

            result.Succeeded.Should().BeTrue(result.Problem);
            result.Value.Should().Be(expected);
        }

        [Fact]
        public void AnUnknownVariableIsReportedByNameUnlessItIsTestedForEmptiness()
        {
            var result = ProcessExpressionEvaluator.Evaluate("${missing == 'a'}", variables);

            result.Succeeded.Should().BeFalse();
            result.Problem.Should().Contain("missing");
        }

        [Theory]
        [InlineData("plain text", "single")]
        [InlineData("${foo.bar}", "not permitted")]
        [InlineData("${execution.getVariable('x')}", "not permitted")]
        [InlineData("${execution}", "engine")]
        [InlineData("${x + 1}", "not permitted")]
        [InlineData("${f(1)}", "method call")]
        [InlineData("${${x}}", "nested")]
        [InlineData("${(x == 'y'}", "brackets")]
        [InlineData("${x == 'y')}", "brackets")]
        [InlineData("${}", "single")]
        [InlineData("${x ==}", "ends")]
        [InlineData("${== 1}", "expected")]
        [InlineData("${x y}", "expected")]
        public void ExpressionsOutsideTheGrammarAreRefusedWithAReason(string expression, string reason)
        {
            var result = ProcessExpressionEvaluator.Evaluate(expression, variables);

            result.Succeeded.Should().BeFalse();
            result.Problem.Should().Contain(reason);
        }

        [Fact]
        public void AConditionThatIsNotTrueOrFalseIsRefusedAndNullIsFalse()
        {
            ProcessExpressionEvaluator.EvaluateCondition("${'abc'}", variables).Succeeded.Should().BeFalse();
            ProcessExpressionEvaluator.EvaluateCondition("${n}", variables).Succeeded.Should().BeFalse();

            var empty = ProcessExpressionEvaluator.EvaluateCondition("${nothing}", variables);

            empty.Succeeded.Should().BeTrue();
            empty.Value.Should().Be(false);
        }

        [Fact]
        public void ANumberCompareAgainstNonNumericTextExplainsItself()
        {
            var result = ProcessExpressionEvaluator.Evaluate("${n == 'abc'}", variables);

            result.Succeeded.Should().BeFalse();
            result.Problem.Should().Contain("not a number");
        }

        [Fact]
        public void ValuesAreReturnedAsTheirOwnTypes()
        {
            ProcessExpressionEvaluator.Evaluate("${x}", variables).Value.Should().Be("y");
            ProcessExpressionEvaluator.Evaluate("${n}", variables).Value.Should().Be(5L);
            ProcessExpressionEvaluator.Evaluate("${'lit'}", variables).Value.Should().Be("lit");
            ProcessExpressionEvaluator.Evaluate("${3}", variables).Value.Should().Be(3d);
            ProcessExpressionEvaluator.Evaluate("${null}", variables).Value.Should().BeNull();
        }

        [Fact]
        public void ContainsExpressionRecognisesBothMarkers()
        {
            ProcessExpressionEvaluator.ContainsExpression("a ${b}").Should().BeTrue();
            ProcessExpressionEvaluator.ContainsExpression("#{b}").Should().BeTrue();
            ProcessExpressionEvaluator.ContainsExpression("plain").Should().BeFalse();
        }
    }
}
