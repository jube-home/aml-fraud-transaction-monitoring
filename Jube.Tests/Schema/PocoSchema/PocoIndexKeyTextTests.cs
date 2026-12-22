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

using System;
using FluentAssertions;
using Jube.Schema.Fold.Models;
using Jube.Schema.Poco;
using Xunit;

namespace Jube.Test.Schema.PocoSchema
{
    [Trait("Category", "Unit")]
    public sealed class PocoIndexKeyTextTests
    {
        private static void RoundTrips(IndexKeyDescription key, string text)
        {
            PocoIndexKeyText.Format(key).Should().Be(text);
            PocoIndexKeyText.Parse(text).Should().Be(key);
        }

        [Fact]
        public void APlainColumnIsItsExactNameWithNoQuotes()
        {
            RoundTrips(new IndexKeyDescription("CreatedDate", null, false, false, null, null), "CreatedDate");
        }

        [Fact]
        public void DescendingNullsPlacementOperatorClassAndCollationRoundTripInOneFixedOrder()
        {
            RoundTrips(new IndexKeyDescription("A", null, true, true, null, null), "A DESC");
            RoundTrips(new IndexKeyDescription("A", null, true, false, null, null), "A DESC NULLS LAST");
            RoundTrips(new IndexKeyDescription("A", null, false, true, null, null), "A NULLS FIRST");
            RoundTrips(new IndexKeyDescription("A", null, false, false, "jsonb_path_ops", null), "A jsonb_path_ops");
            RoundTrips(new IndexKeyDescription("A", null, false, false, null, "C"), "A COLLATE C");
            RoundTrips(new IndexKeyDescription("A", null, true, true, "text_pattern_ops", "en-GB-x-icu"),
                "A COLLATE en-GB-x-icu text_pattern_ops DESC");
        }

        [Fact]
        public void AnExpressionIsInParenthesesAndMayContainParenthesesAndQuotesOfItsOwn()
        {
            RoundTrips(new IndexKeyDescription(null, "lower(\"Name\")", false, false, "gin_trgm_ops", null),
                "(lower(\"Name\")) gin_trgm_ops");
            RoundTrips(new IndexKeyDescription(null, "\"Doc\" ->> 'a)b'", true, true, null, null),
                "(\"Doc\" ->> 'a)b') DESC");
            RoundTrips(new IndexKeyDescription(null, "(\"Id\" + 1)::bigint", false, false, null, null),
                "((\"Id\" + 1)::bigint)");
        }

        [Fact]
        public void ANameWithASpaceAQuoteOrAParenthesisIsDoubleQuotedWithQuotesDoubled()
        {
            RoundTrips(new IndexKeyDescription("Weird Col", null, false, false, null, null), "\"Weird Col\"");
            RoundTrips(new IndexKeyDescription("c\"d", null, true, true, null, null), "\"c\"\"d\" DESC");
            RoundTrips(new IndexKeyDescription("e(f)", null, false, false, null, null), "\"e(f)\"");
        }

        [Fact]
        public void AscAndLowerCaseKeywordsAreAcceptedOnReadingAndAnUnclosedExpressionOrBadNullsPlacementIsRefused()
        {
            PocoIndexKeyText.Parse("A asc nulls last").Should()
                .Be(new IndexKeyDescription("A", null, false, false, null, null));
            PocoIndexKeyText.Parse("A desc").Should().Be(new IndexKeyDescription("A", null, true, true, null, null));

            ((Action)(() => PocoIndexKeyText.Parse("(lower(\"A\")"))).Should().Throw<FormatException>();
            ((Action)(() => PocoIndexKeyText.Parse("A NULLS SOMETIMES"))).Should().Throw<FormatException>();
            ((Action)(() => PocoIndexKeyText.Parse("\"A"))).Should().Throw<FormatException>();
        }
    }
}