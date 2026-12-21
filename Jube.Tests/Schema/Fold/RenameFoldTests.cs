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
    public sealed class RenameFoldTests
    {
        [Fact]
        public void RenamingATableCarriesItsColumnsCommentsIndexesAndKeys()
        {
            var description = FoldSql.Fold("""CREATE TABLE "P" ("Id" int PRIMARY KEY)""",
                """CREATE TABLE "Old" ("Id" int PRIMARY KEY, "PId" int REFERENCES "P" ("Id"), "x" text)""",
                """COMMENT ON TABLE "Old" IS 'table'""", """COMMENT ON COLUMN "Old"."x" IS 'column'""",
                """CREATE INDEX "IX_Old_x" ON "Old" ("x")""", """ALTER TABLE "Old" RENAME TO "New" """);

            description.Relations.Select(r => r.Name).Should().Equal("New", "P");

            var relation = description.Relation("New");

            relation.ColumnNames().Should().Equal("Id", "PId", "x");
            relation.Comment.Should().Be("table");
            relation.Column("x").Comment.Should().Be("column");
            relation.Indexes.Select(i => i.Name).Should().Contain("IX_Old_x").And.Contain("Old_pkey");
            relation.Constraints.Select(c => c.Name).Should().Contain("Old_pkey");
        }

        [Fact]
        public void RenamingATableUpdatesTheForeignKeysThatReferenceIt()
        {
            var description = FoldSql.Fold("""CREATE TABLE "P" ("Id" int PRIMARY KEY)""",
                """CREATE TABLE "C" ("PId" int REFERENCES "P" ("Id"))""", """ALTER TABLE "P" RENAME TO "Q" """);

            description.Relation("C").Constraints.Single().ReferencedTable.Should().Be("Q");
        }

        [Fact]
        public void ACommentAfterARenameLandsOnTheNewNameAndOneOnTheOldNameIsReported()
        {
            var description = FoldSql.Fold("""CREATE TABLE "Old" ("a" int)""", """ALTER TABLE "Old" RENAME TO "New" """,
                """COMMENT ON TABLE "New" IS 'new'""", """COMMENT ON TABLE "Old" IS 'old'""");

            description.Relation("New").Comment.Should().Be("new");
            description.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.UnknownRelation);
        }

        [Fact]
        public void RenamingAColumnCarriesItsCommentAndRewritesIndexesConstraintsAndForeignKeysThatUseIt()
        {
            var description = FoldSql.Fold("""CREATE TABLE "T" ("Id" int PRIMARY KEY, "Old" int, "Other" int)""",
                """CREATE TABLE "C" ("TId" int)""",
                """ALTER TABLE "C" ADD CONSTRAINT "FK" FOREIGN KEY ("TId") REFERENCES "T" ("Id")""",
                """COMMENT ON COLUMN "T"."Old" IS 'about old'""",
                """CREATE INDEX "IX_a" ON "T" ("Old")""", """CREATE INDEX "IX_b" ON "T" ("Other") WHERE "Old" > 0""",
                """CREATE INDEX "IX_c" ON "T" (lower("Old"::text))""",
                """ALTER TABLE "T" ADD CONSTRAINT "CK" CHECK ("Old" > "Other")""",
                """ALTER TABLE "T" RENAME COLUMN "Old" TO "New" """,
                """ALTER TABLE "T" RENAME COLUMN "Id" TO "Key" """);

            var relation = description.Relation("T");

            relation.ColumnNames().Should().Equal("Key", "New", "Other");
            relation.Column("New").Comment.Should().Be("about old");
            relation.Indexes.Single(i => i.Name == "IX_a").Keys[0].Column.Should().Be("New");
            relation.Indexes.Single(i => i.Name == "IX_b").Predicate.Should().Be("\"New\" > 0");
            relation.Indexes.Single(i => i.Name == "IX_c").Keys[0].Expression.Should().Be("lower(\"New\"::text)");
            relation.Constraints.Single(c => c.Name == "CK").Expression.Should().Be("\"New\" > \"Other\"");
            relation.Constraints.Single(c => c.Name == "T_pkey").Columns.Should().Equal("Key");
            description.Relation("C").Constraints.Single().ReferencedColumns.Should().Equal("Key");
            description.Unhandled.Should().BeEmpty();
        }

        [Fact]
        public void RenamingALowerCaseColumnRewritesTheUnquotedUseInAnExpressionButNotInALiteral()
        {
            var relation = FoldSql.Fold("create table t (old int, other text)",
                    "create index ix on t (other) where old > 0 and other <> 'old'",
                    "alter table t rename column old to renamed")
                .Relation("t");

            relation.Indexes.Single().Predicate.Should().Be("renamed > 0 AND other <> 'old'");
        }

        [Fact]
        public void RenamingAnIndexAndAConstraintFollowEachOther()
        {
            var relation = FoldSql.Fold("""CREATE TABLE "T" ("a" int, "b" int)""",
                """ALTER TABLE "T" ADD CONSTRAINT "UQ_a" UNIQUE ("a")""", """CREATE INDEX "IX_b" ON "T" ("b")""",
                """ALTER INDEX "IX_b" RENAME TO "IX_b2" """, """ALTER INDEX "UQ_a" RENAME TO "UQ_a2" """).Relation("T");

            relation.Indexes.Select(i => i.Name).Should().BeEquivalentTo("IX_b2", "UQ_a2");
            relation.Constraints.Single().Name.Should().Be("UQ_a2");
            relation.Indexes.Single(i => i.Name == "UQ_a2").BackingConstraint.Should().Be("UQ_a2");
        }

        [Fact]
        public void RenamingAMissingConstraintOrASchemaIsReportedByKind()
        {
            var description = FoldSql.Fold("""CREATE TABLE "T" ("a" int)""",
                """ALTER TABLE "T" RENAME CONSTRAINT "x" TO "y" """,
                "ALTER SCHEMA public RENAME TO other");

            description.Unhandled.Select(u => u.Kind).Should().Equal(UnhandledKind.UnknownConstraint,
                UnhandledKind.UnsupportedRename);
        }

        [Fact]
        public void RenamingToANameInUseIsReported()
        {
            var description = FoldSql.Fold("""CREATE TABLE "A" ("x" int, "y" int)""", """CREATE TABLE "B" ("x" int)""",
                """ALTER TABLE "A" RENAME TO "B" """, """ALTER TABLE "A" RENAME COLUMN "x" TO "y" """);

            description.Unhandled.Select(u => u.Kind).Should().Equal(UnhandledKind.ObjectAlreadyExists,
                UnhandledKind.ObjectAlreadyExists);
        }
    }
}