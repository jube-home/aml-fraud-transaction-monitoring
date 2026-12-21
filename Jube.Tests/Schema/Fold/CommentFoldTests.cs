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

using System.Linq;
using FluentAssertions;
using Jube.Schema.Fold.Models;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class CommentFoldTests
    {
        private const string Create = """CREATE TABLE "T" ("a" int, "b" int)""";

        [Fact]
        public void ATableAndAColumnCommentAreKept()
        {
            var relation = FoldSql.Fold(Create, """COMMENT ON TABLE "T" IS 'about T'""",
                """COMMENT ON COLUMN public."T"."a" IS 'about a'""").Relation("T");

            relation.Comment.Should().Be("about T");
            relation.Column("a").Comment.Should().Be("about a");
            relation.Column("b").Comment.Should().BeNull();
        }

        [Fact]
        public void ACommentSetTwiceKeepsTheLastAndNullClearsIt()
        {
            var twice = FoldSql.Fold(Create, """COMMENT ON COLUMN "T"."a" IS 'one'""",
                """COMMENT ON COLUMN "T"."a" IS 'two'""", """COMMENT ON TABLE "T" IS 'one'""",
                """COMMENT ON TABLE "T" IS 'two'""").Relation("T");

            var cleared = FoldSql.Fold(Create, """COMMENT ON COLUMN "T"."a" IS 'one'""",
                """COMMENT ON COLUMN "T"."a" IS NULL""").Relation("T");

            twice.Column("a").Comment.Should().Be("two");
            twice.Comment.Should().Be("two");
            cleared.Column("a").Comment.Should().BeNull();
        }

        [Fact]
        public void ACommentOnAColumnLaterDroppedIsGoneAndOneOnTheDroppedColumnIsReported()
        {
            var description = FoldSql.Fold(Create, """COMMENT ON COLUMN "T"."b" IS 'about b'""",
                """ALTER TABLE "T" DROP COLUMN "b" """, """COMMENT ON COLUMN "T"."b" IS 'again'""");

            description.Relation("T").ColumnNames().Should().Equal("a");
            description.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.UnknownColumn);
        }

        [Fact]
        public void ACommentWithQuotesAndNewlinesIsKeptExactly()
        {
            var relation = FoldSql.Fold(Create,
                    "COMMENT ON TABLE \"T\" IS 'it''s a \"table\"\nwith two lines; and a semicolon'")
                .Relation("T");

            relation.Comment.Should().Be("it's a \"table\"\nwith two lines; and a semicolon");
        }

        [Fact]
        public void ACommentOnAnIndexIsKept()
        {
            var relation = FoldSql.Fold(Create, """CREATE INDEX "IX" ON "T" ("a")""",
                    """COMMENT ON INDEX "IX" IS 'index comment'""")
                .Relation("T");

            relation.Indexes.Single().Comment.Should().Be("index comment");
        }

        [Fact]
        public void ACommentOnAMissingTableColumnOrIndexIsReported()
        {
            var description = FoldSql.Fold(Create, """COMMENT ON TABLE "Nope" IS 'x'""",
                """COMMENT ON COLUMN "T"."zzz" IS 'x'""",
                """COMMENT ON COLUMN "Nope"."a" IS 'x'""", """COMMENT ON INDEX "Nope" IS 'x'""");

            description.Unhandled.Select(u => u.Kind).Should().Equal(UnhandledKind.UnknownRelation,
                UnhandledKind.UnknownColumn, UnhandledKind.UnknownRelation, UnhandledKind.UnknownIndex);
        }

        [Fact]
        public void ACommentOnAnObjectKindTheFoldDoesNotModelIsReportedByKind()
        {
            var description = FoldSql.Fold(Create, """COMMENT ON CONSTRAINT "x" ON "T" IS 'x'""",
                "COMMENT ON SCHEMA public IS 'x'");

            description.Unhandled.Select(u => u.Kind).Should().OnlyContain(k => k == UnhandledKind.UnsupportedComment);
            description.Unhandled.Should().HaveCount(2);
        }

        [Fact]
        public void SeveralCommentsInOneRecordedTextAreAllApplied()
        {
            var relation = FoldSql
                .Fold(Create +
                      """; COMMENT ON TABLE "T" IS 'x'; COMMENT ON COLUMN "T"."a" IS 'y'; COMMENT ON COLUMN "T"."b" IS 'z'""")
                .Relation("T");

            relation.Comment.Should().Be("x");
            relation.Columns.Select(c => c.Comment).Should().Equal("y", "z");
        }
    }
}