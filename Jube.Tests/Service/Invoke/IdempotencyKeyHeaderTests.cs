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

using Jube.Service.Invoke;
using Xunit;

namespace Jube.Test.Service.Invoke
{
    [Trait("Category", "Unit")]
    public sealed class IdempotencyKeyHeaderTests
    {
        [Fact]
        public void AnAbsentHeaderIsValidAndCarriesNoKey()
        {
            Assert.True(IdempotencyKeyHeader.TryParse(null, out var none));
            Assert.Null(none);
            Assert.True(IdempotencyKeyHeader.TryParse([], out var empty));
            Assert.Null(empty);
        }

        [Theory]
        [InlineData("8e03978e-40d5-43e8-bc93-6894a57f9324", "8e03978e-40d5-43e8-bc93-6894a57f9324")]
        [InlineData("\"8e03978e-40d5-43e8-bc93-6894a57f9324\"", "8e03978e-40d5-43e8-bc93-6894a57f9324")]
        [InlineData("  order 42  ", "order 42")]
        [InlineData("\"a, b\"", "a, b")]
        public void AKeyIsReadWithOrWithoutTheStructuredFieldQuotes(string value, string expected)
        {
            Assert.True(IdempotencyKeyHeader.TryParse([value], out var key));
            Assert.Equal(expected, key);
        }

        [Theory]
        [InlineData("")]
        [InlineData("\"\"")]
        [InlineData("a\"b")]
        [InlineData("a\\b")]
        [InlineData("caf\u00e9")]
        [InlineData("a\tb")]
        [InlineData("a, b")]
        [InlineData("\"a\", \"b\"")]
        public void AMalformedKeyIsRefused(string value)
        {
            Assert.False(IdempotencyKeyHeader.TryParse([value], out _));
        }

        [Fact]
        public void AKeyLongerThanTheMaximumOrSentTwiceIsRefused()
        {
            Assert.True(IdempotencyKeyHeader.TryParse([new string('k', IdempotencyKeyHeader.MaximumLength)], out _));
            Assert.False(
                IdempotencyKeyHeader.TryParse([new string('k', IdempotencyKeyHeader.MaximumLength + 1)], out _));
            Assert.False(IdempotencyKeyHeader.TryParse(["a", "b"], out _));
        }
    }
}