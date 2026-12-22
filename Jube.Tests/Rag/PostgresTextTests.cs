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
using Jube.Rag.Chunking;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class PostgresTextTests
    {
        [Fact]
        public void TextWithoutANulIsHandedBackUntouched()
        {
            const string text = "nothing to do here";

            var (result, replaced) = PostgresText.ReplaceNul(text);

            replaced.Should().Be(0);
            result.Should().BeSameAs(text, "the overwhelmingly common case must not allocate a copy");
        }

        [Fact]
        public void EveryNulIsReplacedAndCounted()
        {
            var (result, replaced) = PostgresText.ReplaceNul("a\0b\0c");

            replaced.Should().Be(2);
            result.Should().Be("a�b�c");
            result.Should().NotContain("\0");
        }

        [Fact]
        public void TheRealFixtureThatBrokeASyncIsNeutralised()
        {
            var (result, replaced) = PostgresText.ReplaceNul("\"a\\0b\", \"a%00b\", \"a\0b.jpg\"");

            replaced.Should().Be(1);
            result.Should().Be("\"a\\0b\", \"a%00b\", \"a�b.jpg\"");
        }

        [Theory]
        [InlineData('\u0007')]
        [InlineData('\u001b')]
        [InlineData('﻿')]
        [InlineData('​')]
        public void OtherControlAndInvisibleCharactersAreLeftAlone(char legal)
        {
            var text = $"a{legal}b";

            var (result, replaced) = PostgresText.ReplaceNul(text);

            replaced.Should().Be(0);
            result.Should().Be(text);
        }

        [Fact]
        public void EmptyTextIsNotASpecialCase()
        {
            var (result, replaced) = PostgresText.ReplaceNul("");

            replaced.Should().Be(0);
            result.Should().BeEmpty();
        }
    }
}