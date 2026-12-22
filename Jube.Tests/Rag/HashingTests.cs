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
    public sealed class HashingTests
    {
        [Fact]
        public void SameContentAlwaysProducesTheSameHash()
        {
            Hashing.Md5Hex("hello world").Should().Be(Hashing.Md5Hex("hello world"));
        }

        [Fact]
        public void DifferentContentProducesDifferentHashes()
        {
            Hashing.Md5Hex("hello world").Should().NotBe(Hashing.Md5Hex("hello world!"));
        }

        [Fact]
        public void HashIsThirtyTwoLowercaseHexCharacters()
        {
            var hash = Hashing.Md5Hex("anything");

            hash.Should().MatchRegex("^[0-9a-f]{32}$");
        }

        [Fact]
        public void EmptyStringHashesWithoutThrowing()
        {
            var act = () => Hashing.Md5Hex("");

            act.Should().NotThrow();
        }

        [Fact]
        public void UnicodeContentHashesConsistently()
        {
            const string text = "héllo 世界 🎉";

            Hashing.Md5Hex(text).Should().Be(Hashing.Md5Hex(text));
        }
    }
}