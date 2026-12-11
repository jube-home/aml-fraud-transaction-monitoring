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
using Jube.Schema.DoBlocks.Exceptions;
using Jube.Schema.DoBlocks.Functions;
using Xunit;

namespace Jube.Test.Schema.DoBlocks
{
    [Trait("Category", "Unit")]
    public sealed class PostgresFormatTests
    {
        private static string Format(string format, params object?[] arguments)
        {
            return PostgresFormat.Format(format, arguments);
        }

        [Fact]
        public void APercentSignDoublesToALiteralPercentSign()
        {
            Format("100%% of %s", "x").Should().Be("100% of x");
        }

        [Fact]
        public void TextWithNoSpecifierIsReturnedAsItIs()
        {
            Format("COMMENT ON TABLE t IS 'x'").Should().Be("COMMENT ON TABLE t IS 'x'");
        }

        [Fact]
        public void SStandsForTheTextOfTheArgumentAndANullGivesNothing()
        {
            Format("[%s][%s][%s]", "text", 7L, null).Should().Be("[text][7][]");
        }

        [Fact]
        public void SRendersABooleanAsPostgresDoesWithTAndF()
        {
            Format("%s%s", true, false).Should().Be("tf");
        }

        [Theory]
        [InlineData("plain", "plain")]
        [InlineData("under_score1", "under_score1")]
        [InlineData("Mixed", "\"Mixed\"")]
        [InlineData("has space", "\"has space\"")]
        [InlineData("1leading", "\"1leading\"")]
        [InlineData("with\"quote", "\"with\"\"quote\"")]
        [InlineData("", "\"\"")]
        [InlineData("user", "\"user\"")]
        [InlineData("order", "\"order\"")]
        [InlineData("table", "\"table\"")]
        [InlineData("name", "name")]
        [InlineData("key", "key")]
        [InlineData("text", "text")]
        [InlineData("café", "\"café\"")]
        public void IQuotesAnIdentifierExactlyWhenPostgresQuoteIdentWould(string identifier, string expected)
        {
            Format("%I", identifier).Should().Be(expected);
        }

        [Fact]
        public void INeverQuotesAnUnreservedKeywordButQuotesAReservedOne()
        {
            Format("%I.%I", "key", "select").Should().Be("key.\"select\"");
        }

        [Fact]
        public void IGivenANullRefusesAsPostgresDoes()
        {
            var act = () => Format("%I", [null]);

            act.Should().Throw<NotEvaluableException>().WithMessage("*identifier*");
        }

        [Theory]
        [InlineData("plain", "'plain'")]
        [InlineData("it's", "'it''s'")]
        [InlineData("two''quotes", "'two''''quotes'")]
        [InlineData("back\\slash", "E'back\\\\slash'")]
        [InlineData("both\\'", "E'both\\\\'''")]
        [InlineData("", "''")]
        public void LQuotesALiteralDoublingQuotesAndPrefixingEWhenThereIsABackslash(string value, string expected)
        {
            Format("%L", value).Should().Be(expected);
        }

        [Fact]
        public void LGivenANullWritesTheKeywordNullUnquoted()
        {
            Format("IS %L", [null]).Should().Be("IS NULL");
        }

        [Fact]
        public void LRendersANumberAsAQuotedLiteralAsPostgresDoes()
        {
            Format("%L", 5L).Should().Be("'5'");
        }

        [Fact]
        public void AnExplicitPositionPicksTheArgumentAndMayRepeatOrReorderIt()
        {
            Format("%2$s %1$s %2$s", "a", "b").Should().Be("b a b");
        }

        [Fact]
        public void NumberedAndUnnumberedSpecifiersMixedAreRefusedRatherThanGuessed()
        {
            var act = () => Format("%1$s %s", "a", "b");

            act.Should().Throw<NotEvaluableException>().WithMessage("*mixes*");
        }

        [Fact]
        public void AWidthPadsOnTheLeftAndTheMinusFlagPadsOnTheRight()
        {
            Format("[%5s][%-5s]", "ab", "cd").Should().Be("[   ab][cd   ]");
        }

        [Fact]
        public void AWidthDoesNotTruncateALongerValue()
        {
            Format("%2s", "abcd").Should().Be("abcd");
        }

        [Fact]
        public void TooFewArgumentsIsAnErrorAsInPostgres()
        {
            var act = () => Format("%s %s", "a");

            act.Should().Throw<NotEvaluableException>().WithMessage("*too few arguments*");
        }

        [Fact]
        public void ExtraArgumentsAreIgnoredAsInPostgres()
        {
            Format("%s", "a", "b").Should().Be("a");
        }

        [Fact]
        public void AnUnknownConversionIsRefused()
        {
            var act = () => Format("%d", 1L);

            act.Should().Throw<NotEvaluableException>().WithMessage("*unrecognized*");
        }

        [Fact]
        public void AFormatThatEndsInsideASpecifierIsRefused()
        {
            var act = () => Format("abc %");

            act.Should().Throw<NotEvaluableException>();
        }

        [Fact]
        public void AWidthTakenFromAnArgumentIsRefusedRatherThanGuessed()
        {
            var act = () => Format("%*s", 3L, "a");

            act.Should().Throw<NotEvaluableException>().WithMessage("*width*");
        }

        [Fact]
        public void ARealCommentStatementIsBuiltWithTheDocumentedQuoting()
        {
            Format("COMMENT ON COLUMN public.%I.\"Deleted\" IS %L", "AskJoobyThing", "It's a flag")
                .Should().Be("COMMENT ON COLUMN public.\"AskJoobyThing\".\"Deleted\" IS 'It''s a flag'");
        }
    }
}
