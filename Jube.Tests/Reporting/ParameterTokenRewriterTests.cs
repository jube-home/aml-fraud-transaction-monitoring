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

using System;
using FluentAssertions;
using Jube.Data.Reporting;
using Xunit;

namespace Jube.Test.Reporting
{
    [Trait("Category", "Unit")]
    public sealed class ParameterTokenRewriterTests
    {
        [Fact]
        public void AReferenceIsReplaced()
        {
            ParameterTokenRewriter.Rewrite("SELECT * FROM t WHERE d > @from", "from", "since")
                .Should().Be("SELECT * FROM t WHERE d > @since");
        }

        [Fact]
        public void EveryOccurrenceIsReplacedAndTheRestOfTheTextIsUntouched()
        {
            const string sql = "SELECT a,\n  b -- keep this\nFROM t\nWHERE d BETWEEN @from AND @to OR e = @FROM";

            ParameterTokenRewriter.Rewrite(sql, "from", "since")
                .Should().Be("SELECT a,\n  b -- keep this\nFROM t\nWHERE d BETWEEN @since AND @to OR e = @since");
        }

        [Fact]
        public void AStringLiteralIsLeftAlone()
        {
            ParameterTokenRewriter.Rewrite("SELECT '@from' AS a, @from AS b", "from", "since")
                .Should().Be("SELECT '@from' AS a, @since AS b");
        }

        [Fact]
        public void ALineCommentIsLeftAlone()
        {
            ParameterTokenRewriter.Rewrite("SELECT @from -- uses @from\n", "from", "since")
                .Should().Be("SELECT @since -- uses @from\n");
        }

        [Fact]
        public void ABlockCommentIsLeftAlone()
        {
            ParameterTokenRewriter.Rewrite("SELECT /* @from */ @from", "from", "since")
                .Should().Be("SELECT /* @from */ @since");
        }

        [Fact]
        public void ADollarQuotedStringIsLeftAlone()
        {
            ParameterTokenRewriter.Rewrite("SELECT $$@from$$ AS a, $q$ @from $q$ AS b, @from AS c", "from", "since")
                .Should().Be("SELECT $$@from$$ AS a, $q$ @from $q$ AS b, @since AS c");
        }

        [Fact]
        public void ALongerTokenSharingThePrefixIsLeftAlone()
        {
            ParameterTokenRewriter.Rewrite("SELECT @from, @from_date, @fromage", "from", "since")
                .Should().Be("SELECT @since, @from_date, @fromage");
        }

        [Fact]
        public void NoOccurrenceLeavesTheTextAsItWas()
        {
            const string sql = "SELECT @to FROM t";

            ParameterTokenRewriter.Rewrite(sql, "from", "since").Should().Be(sql);
        }

        [Fact]
        public void UnicodeTokensAreRewritten()
        {
            ParameterTokenRewriter.Rewrite("SELECT @date_début", "date_début", "تاريخ")
                .Should().Be("SELECT @تاريخ");
        }

        [Fact]
        public void ReferencesListsOnlyRealParametersInOrder()
        {
            ParameterTokenRewriter.References("SELECT '@a', @b /* @c */, @a -- @d\n")
                .Should().Equal("b", "a");
        }

        [Fact]
        public void ATextThatDoesNotParseIsRefused()
        {
            var act = () => ParameterTokenRewriter.Rewrite("SELECT @from FROM", "from", "since");

            act.Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public void PositionalParametersMixedWithNamedOnesAreRefused()
        {
            var act = () => ParameterTokenRewriter.Rewrite("SELECT @from, $1", "from", "since");

            act.Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public void MentionsMatchesTheTokenTextWithoutRegardToCase()
        {
            ParameterTokenRewriter.Mentions("select '@FROM'", "from").Should().BeTrue();
            ParameterTokenRewriter.Mentions("select @from_date", "from").Should().BeFalse();
            ParameterTokenRewriter.Mentions(null, "from").Should().BeFalse();
        }

        [Theory]
        [InlineData("from_date", true)]
        [InlineData("تاريخ", true)]
        [InlineData("_1", true)]
        [InlineData("from date", false)]
        [InlineData("1st", false)]
        [InlineData("a;b", false)]
        [InlineData("", false)]
        public void IsReferableHoldsForEveryTokenAndNothingElse(string name, bool expected)
        {
            ParameterReference.IsReferable(name).Should().Be(expected);
        }

        [Fact]
        public void TheSubstitutionPatternFindsUnicodeTokens()
        {
            var act = () => PostgresSqlValidator.AssertSelectOnly("SELECT @تاريخ, @date_début");

            act.Should().NotThrow();
        }
    }
}
