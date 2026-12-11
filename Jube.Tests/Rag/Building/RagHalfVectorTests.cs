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

using System.IO;
using FluentAssertions;
using Jube.Rag.Building;
using Xunit;

namespace Jube.Test.Rag.Building
{
    [Trait("Category", "Unit")]
    public sealed class RagHalfVectorTests
    {
        [Fact]
        public void AVectorRoundTripsThroughHalfPrecisionWithinTheToleranceOfHalfPrecision()
        {
            var vector = RagTestVectors.Vector(11);

            var decoded = RagHalfVector.Decode(RagHalfVector.Encode(vector));

            decoded.Should().HaveCount(vector.Length);

            for (var i = 0; i < vector.Length; i++)
            {
                decoded[i].Should().BeApproximately(vector[i], 1e-3f, $"dimension {i}");
            }
        }

        [Fact]
        public void ValuesHalfPrecisionHoldsExactlyRoundTripExactly()
        {
            var vector = RagTestVectors.EdgeVector();

            RagHalfVector.Decode(RagHalfVector.Encode(vector)).Should().Equal(vector);
        }

        [Fact]
        public void EveryDimensionTakesTwoBytesLittleEndian()
        {
            var bytes = RagHalfVector.Encode([1f, -2f]);

            bytes.Should().Equal(0x00, 0x3C, 0x00, 0xC0);
        }

        [Fact]
        public void AnOddNumberOfBytesCannotBeDecoded()
        {
            var act = () => RagHalfVector.Decode([0x00, 0x3C, 0x00]);

            act.Should().Throw<InvalidDataException>();
        }

        [Fact]
        public void AVectorOfTheRightWidthAndFiniteValuesIsUsable()
        {
            RagHalfVector.IsUsable(RagHalfVector.Encode(RagTestVectors.Vector(3)), RagTestVectors.Width)
                .Should().BeTrue();
        }

        [Fact]
        public void NoVectorAnOddLengthOrTheWrongWidthIsNotUsable()
        {
            var vector = RagHalfVector.Encode(RagTestVectors.Vector(4));

            RagHalfVector.IsUsable(null, RagTestVectors.Width).Should().BeFalse();
            RagHalfVector.IsUsable([], RagTestVectors.Width).Should().BeFalse();
            RagHalfVector.IsUsable(vector[..^1], RagTestVectors.Width).Should().BeFalse();
            RagHalfVector.IsUsable(vector[..^2], RagTestVectors.Width).Should().BeFalse();
            RagHalfVector.IsUsable(vector, RagTestVectors.Width / 2).Should().BeFalse();
        }

        [Theory]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        [InlineData(float.NegativeInfinity)]
        [InlineData(70000f)]
        public void AVectorHoldingAValueThatIsNotFiniteAtHalfPrecisionIsNotUsable(float value)
        {
            var vector = RagTestVectors.Vector(5);
            vector[17] = value;

            RagHalfVector.IsUsable(RagHalfVector.Encode(vector), RagTestVectors.Width).Should().BeFalse();
        }
    }
}
