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
using Jube.Parser;
using Jube.Parser.Models;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class ParsedRuleLocateTests
    {
        private static ParsedRule Rule()
        {
            var rule = new ParsedRule();
            var line = new TrackedLine("Return Payload.Amount > 1");
            line.Replace("Payload.Amount", "Data(\"Amount\").AsDouble()");
            rule.LineMaps.Add(line);

            return rule;
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(1)]
        [InlineData(20)]
        public void ALineOutsideTheRuleLeavesTheSpanUnchanged(int line)
        {
            var span = new ErrorSpan { Line = line, Column = 3, EndColumn = 4 };

            Rule().Locate(line, 0, 5, span);

            span.Column.Should().Be(3);
            span.EndColumn.Should().Be(4);
        }

        [Fact]
        public void AValidLineMapsToTheTypedColumns()
        {
            var span = new ErrorSpan();

            Rule().Locate(0, 7, 32, span);

            span.Column.Should().Be(7);
            span.EndColumn.Should().Be(21);
        }

        [Fact]
        public void AMultiLineDiagnosticIsClampedToTheEndOfTheLine()
        {
            var span = new ErrorSpan();

            Rule().Locate(0, 33, int.MaxValue, span);

            span.Column.Should().Be(22);
            span.EndColumn.Should().Be(25);
        }
    }
}
