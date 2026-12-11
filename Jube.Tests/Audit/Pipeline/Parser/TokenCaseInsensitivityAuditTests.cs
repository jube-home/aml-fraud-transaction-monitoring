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
using Jube.Parser.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Parser
{
    [Trait("Category", "Unit")]
    public sealed class TokenCaseInsensitivityAuditTests
    {
        private static List<ErrorSpan> Errors(string rule)
        {
            var parser = new Jube.Parser.Parser(TestLog.NoOp, []);
            var parsed = parser.Parse(new ParsedRule
            {
                ErrorSpans = [],
                OriginalRuleText = rule,
                ParsedRuleText = rule
            });

            return parsed.ErrorSpans;
        }

        [Theory]
        [InlineData("RETURN TRUE")]
        [InlineData("return true")]
        [InlineData("rEtUrN tRuE")]
        [InlineData("IF TRUE THEN\nRETURN TRUE\nEND IF")]
        [InlineData("if true then\nreturn true\nend if")]
        [InlineData("If True Then\nReturn True\nEnd If")]
        public void TheLanguageWordsAreAcceptedInAnySpellingOfCase(string rule)
        {
            Errors(rule).Should().BeEmpty();
        }

        [Fact]
        public void AWordOutsideTheAllowListIsRefusedWhateverItsCase()
        {
            var errors = Errors("RETURN SHUTDOWN");

            errors.Should().ContainSingle(e => e.Code == "RestrictedToken" && e.Message.Contains("'SHUTDOWN'"));
        }
    }
}
