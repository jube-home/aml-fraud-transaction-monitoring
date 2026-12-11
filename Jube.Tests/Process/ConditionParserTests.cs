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

using System.Linq;
using FluentAssertions;
using Jube.Process.Guard;
using Jube.Process.Guard.Exceptions;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ConditionParserTests
    {
        [Theory]
        [InlineData("a", "${a}")]
        [InlineData("true", "${true}")]
        [InlineData("false", "${false}")]
        [InlineData("not a", "${(not a)}")]
        [InlineData("not not a", "${(not (not a))}")]
        [InlineData("empty a", "${(empty a)}")]
        [InlineData("a eq 'x'", "${(a eq 'x')}")]
        [InlineData("a ne 1", "${(a ne 1)}")]
        [InlineData("a lt -2.5", "${(a lt -2.5)}")]
        [InlineData("a le b", "${(a le b)}")]
        [InlineData("a gt null", "${(a gt null)}")]
        [InlineData("a ge 123456789012345.123456", "${(a ge 123456789012345.123456)}")]
        [InlineData("a or b and c", "${(a or (b and c))}")]
        [InlineData("(a or b) and c", "${((a or b) and c)}")]
        [InlineData("a and b and c", "${((a and b) and c)}")]
        [InlineData("a and (b and c)", "${(a and (b and c))}")]
        [InlineData("not(a)", "${(not a)}")]
        [InlineData("not a eq b", "${(not (a eq b))}")]
        [InlineData("(a eq b) eq false", "${((a eq b) eq false)}")]
        [InlineData("a eq 'Σ 9 _.:/@+,-'", "${(a eq 'Σ 9 _.:/@+,-')}")]
        [InlineData("a eq ''", "${(a eq '')}")]
        [InlineData("not empty review_outcome and review_outcome eq 'approve'",
            "${((not (empty review_outcome)) and (review_outcome eq 'approve'))}")]
        public void EveryProductionIsParsedAndPrintedFullyBracketed(string text, string engine)
        {
            var tree = ConditionParser.Parse(text);

            ExpressionPrinter.ToEngine(tree).Should().Be(engine);

            var again = ConditionParser.Parse(ExpressionPrinter.ToNeutral(tree));

            again.Should().Be(tree);
            ExpressionPrinter.ToEngine(again).Should().Be(engine);
        }

        [Theory]
        [InlineData("")]
        [InlineData("a.b")]
        [InlineData("a[0]")]
        [InlineData("a()")]
        [InlineData("a(b)")]
        [InlineData("fn:x(a)")]
        [InlineData("a ? b : c")]
        [InlineData("a -> b")]
        [InlineData("a = b")]
        [InlineData("a == b")]
        [InlineData("a && b")]
        [InlineData("a || b")]
        [InlineData("!a")]
        [InlineData("a + b")]
        [InlineData("a;b")]
        [InlineData("''.getClass()")]
        [InlineData("T(java.lang.Runtime)")]
        [InlineData("execution")]
        [InlineData("EXECUTION eq 1")]
        [InlineData("processEngine")]
        [InlineData("jubeSecret")]
        [InlineData("a b")]
        [InlineData("eq eq")]
        [InlineData("(a")]
        [InlineData("a)")]
        [InlineData("()")]
        [InlineData("a\tand b")]
        [InlineData("a\nand b")]
        [InlineData("a and b")]
        [InlineData("＄｛a｝")]
        [InlineData("${a}")]
        [InlineData("#{a}")]
        [InlineData("a eq '${b}'")]
        [InlineData("a eq '#{b}'")]
        [InlineData("a eq '{{b'")]
        [InlineData("a eq 'b}}'")]
        [InlineData("a eq '<%'")]
        [InlineData("a eq '%>'")]
        [InlineData("a eq 'x\\'y'")]
        [InlineData("a eq \"x\"")]
        [InlineData("a eq 'x")]
        [InlineData("1and a")]
        [InlineData("a eq 1.2.3")]
        [InlineData("a eq 1234567890123456")]
        [InlineData("a eq 1e5")]
        [InlineData("empty 1")]
        [InlineData("empty (a)")]
        [InlineData("empty empty")]
        [InlineData("and")]
        [InlineData("a div b")]
        [InlineData("a mod b")]
        [InlineData("a instanceof b")]
        [InlineData("div eq 1")]
        [InlineData("a eq b eq c")]
        [InlineData("'text'")]
        [InlineData("3")]
        [InlineData("null")]
        [InlineData("('text')")]
        public void AnythingTheGrammarDoesNotProduceIsRefused(string text)
        {
            var act = () => ConditionParser.Parse(text);

            act.Should().Throw<ExpressionRefusedException>();
        }

        [Fact]
        public void TheLengthTokenAndDepthLimitsAreRefusalsAndNeverTruncations()
        {
            var text = "a eq '" + new string('x', 201) + "'";
            var tokens = string.Join(" and ", Enumerable.Repeat("a", 31));
            var longer = "a" + new string(' ', 500) + "eq 1";
            var deep = new string('(', 9) + "a" + new string(')', 9);

            foreach (var refused in new[] { text, tokens, longer, deep })
            {
                var act = () => ConditionParser.Parse(refused);

                act.Should().Throw<ExpressionRefusedException>();
            }

            ConditionParser.Parse(string.Join(" and ", Enumerable.Repeat("a", 30))).Should().NotBeNull();
            ConditionParser.Parse(new string('(', 8) + "a" + new string(')', 8)).Should().NotBeNull();
            ConditionParser.Parse("a eq '" + new string('x', 200) + "'").Should().NotBeNull();
        }
    }
}
