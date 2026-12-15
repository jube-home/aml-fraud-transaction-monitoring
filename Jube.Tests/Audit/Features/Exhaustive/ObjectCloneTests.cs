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
using Jube.Engine.Exhaustive.Algorithms;
using Jube.Test.Audit.Features.Support;
using Xunit;

namespace Jube.Test.Audit.Features.Exhaustive
{
    [Trait("Category", "Unit")]
    public sealed class ObjectCloneTests
    {
        private static CloneSubject NewSubject()
        {
            var subject = new CloneSubject { Rows = [[1, 2], [3, 4]], Label = "x", BaseSecret = "kept" };
            subject.Self = subject;

            return subject;
        }

        [Fact]
        public void
            ADeepCloneDuplicatesTheJaggedArrayItsRowsAndThePrivateBaseFieldAndKeepsTheStringAndTheCycleInTheClone()
        {
            var original = NewSubject();

            var clone = (CloneSubject)original.DeepMemberwiseClone();

            clone.Should().NotBeSameAs(original);
            clone.Rows.Should().NotBeSameAs(original.Rows);
            clone.Rows[0].Should().NotBeSameAs(original.Rows[0]).And.Equal(1, 2);
            clone.Rows[1].Should().Equal(3, 4);
            clone.Label.Should().BeSameAs(original.Label);
            clone.BaseSecret.Should().Be("kept");
            clone.Self.Should().BeSameAs(clone);
            clone.Rows[0][0] = 99;
            original.Rows[0][0].Should().Be(1);
        }

        [Fact]
        public void CopyOfAnObjectReturnsAnIndependentCloneAndCopyOfNullReturnsNull()
        {
            var original = NewSubject();

            var copy = original.Copy();

            copy.Should().NotBeSameAs(original);
            copy.Rows[0].Should().NotBeSameAs(original.Rows[0]).And.Equal(1, 2);
            ((CloneSubject?)null).Copy().Should().BeNull();
        }
    }
}