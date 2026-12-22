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
using Jube.Schema.Fold.Normalisation;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class ExpressionNormaliserTests
    {
        [Theory]
        [InlineData("\"Deleted\" = 0", "(\"Deleted\" = 0)")]
        [InlineData("lower(\"Name\")", "lower((\"Name\")::text)")]
        [InlineData("\"ClosedStatusId\" IN (0, 1)", "(\"ClosedStatusId\" = ANY (ARRAY[0, 1]))")]
        [InlineData("\"ClosedStatusId\" NOT IN (0, 1)", "(\"ClosedStatusId\" <> ALL (ARRAY[0, 1]))")]
        [InlineData("'x'", "'x'::text")]
        [InlineData("now()", "now()")]
        [InlineData("pg_catalog.lower(\"a\")", "lower(\"a\")")]
        [InlineData("coalesce(\"a\", 'epoch'::timestamp)",
            "COALESCE(\"a\", '1970-01-01 00:00:00'::timestamp without time zone)")]
        [InlineData("\"a\" IS NOT NULL AND \"b\" > 1", "((\"a\" IS NOT NULL) AND (\"b\" > 1))")]
        public void TheSourceSpellingAndTheCatalogueSpellingOfAnExpressionNormaliseToTheSameForm(string source,
            string catalogue)
        {
            ExpressionNormaliser.Normalise(source).Should().Be(ExpressionNormaliser.Normalise(catalogue));
        }

        [Theory]
        [InlineData("\"Deleted\" = 0", "\"Deleted\" = 1")]
        [InlineData("lower(\"Name\")", "upper(\"Name\")")]
        [InlineData("\"a\" IN (0, 1)", "\"a\" IN (0, 2)")]
        [InlineData("\"a\" IN (0, 1)", "\"a\" NOT IN (0, 1)")]
        [InlineData("\"a\" > 0", "\"b\" > 0")]
        public void ExpressionsThatMeanDifferentThingsStayDifferent(string left, string right)
        {
            ExpressionNormaliser.Normalise(left).Should().NotBe(ExpressionNormaliser.Normalise(right));
        }

        [Fact]
        public void EmptyAndUnparseableInputIsNormalisedWithoutThrowing()
        {
            ExpressionNormaliser.Normalise(null).Should().BeEmpty();
            ExpressionNormaliser.Normalise("  ").Should().BeEmpty();
            ExpressionNormaliser.Normalise("a b c (").Should().StartWith("unparseable:");
        }
    }
}