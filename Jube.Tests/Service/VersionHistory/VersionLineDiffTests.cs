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

namespace Jube.Test.Service.VersionHistory
{
    using System.Linq;
    using Data.Query;
    using FluentAssertions;
    using Xunit;

    [Trait("Category", "Unit")]
    public class VersionLineDiffTests
    {
        [Fact]
        public void OnlyTheLinesThatDifferAreMarked()
        {
            var lines = VersionLineDiff.Compare("a\nb\nc", "a\nB\nc");

            lines.Select(l => (l.Kind, l.Text)).Should().Equal(
                (VersionLineDiff.Same, "a"), (VersionLineDiff.Removed, "b"), (VersionLineDiff.Added, "B"),
                (VersionLineDiff.Same, "c"));
        }

        [Fact]
        public void LineEndingsOfEitherKindAreTheSame()
        {
            VersionLineDiff.Compare("a\r\nb", "a\nb").Should()
                .NotContain(l => l.Kind == VersionLineDiff.Added || l.Kind == VersionLineDiff.Removed);
        }

        [Fact]
        public void AnEmptySideIsAllAddedOrAllRemoved()
        {
            VersionLineDiff.Compare("", "x\ny").Should().OnlyContain(l => l.Kind == VersionLineDiff.Added);
            VersionLineDiff.Compare("x", "").Should().OnlyContain(l => l.Kind == VersionLineDiff.Removed);
        }

        [Fact]
        public void UnchangedLinesFarFromAChangeFoldIntoOneGapEachSide()
        {
            var before = string.Join('\n', Enumerable.Range(0, 20).Select(i => $"line {i}"));
            var after = before.Replace("line 10", "changed");

            VersionLineDiff.Compare(before, after).Select(l => l.Kind).Should().Equal(VersionLineDiff.Gap,
                VersionLineDiff.Same, VersionLineDiff.Same, VersionLineDiff.Removed, VersionLineDiff.Added,
                VersionLineDiff.Same, VersionLineDiff.Same, VersionLineDiff.Gap);
        }
    }
}
