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

using System.Linq;
using FluentAssertions;
using Jube.Parser;
using Jube.Parser.Models;
using Jube.Test.Infrastructure;
using Jube.Test.RuleParser;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Parser
{
    [Trait("Category", "Unit")]
    public sealed class RuleLimitsBoundaryAuditTests
    {
        private const string Nesting = "The rule nests expressions too deeply and has been refused.";

        private static RuleParseResult Run(string text)
        {
            return RuleParse.Execute(text, RuleParse.GatewayRule, RuleParseTests.Environment(), TestLog.NoOp,
                RuleParse.DefaultReferences());
        }

        [Theory]
        [InlineData(65536, false)]
        [InlineData(65537, true)]
        public void ARuleOfExactlyTheMaximumLengthIsParsedAndOneCharacterMoreIsRefused(int length, bool refused)
        {
            var result = Run("Return True".PadRight(length));

            if (refused)
            {
                result.Message.Should().Be("Error");
                result.Compiled.Should().BeFalse();
            }
            else
            {
                result.Message.Should().NotBe("Error");
            }
        }

        [Theory]
        [InlineData(64, false)]
        [InlineData(65, true)]
        public void ParenthesesNestedToTheLimitAreAcceptedAndOneDeeperIsRefused(int depth, bool refused)
        {
            var result = Run("Return " + new string('(', depth) + "True" + new string(')', depth));

            (result.ErrorSpans ?? []).Any(e => e.Message == Nesting).Should().Be(refused);
        }

        [Theory]
        [InlineData(64, false)]
        [InlineData(65, true)]
        public void AChainOfNotKeywordsToTheLimitIsAcceptedAndOneLongerIsRefused(int count, bool refused)
        {
            var result = Run("Return " + string.Concat(Enumerable.Repeat("Not ", count)) + "True");

            (result.ErrorSpans ?? []).Any(e => e.Message == Nesting).Should().Be(refused);
        }
    }
}
