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
    public sealed class AlterTableStructureFoldTests
    {
        private const string Create = """CREATE TABLE "T" ("Id" integer PRIMARY KEY, "a" integer, "b" integer)""";

        [Fact]
        public void AColumnAddedLaterIsLastInOrder()
        {
            var relation = FoldSql.Fold(Create, """ALTER TABLE "T" ADD COLUMN "c" text""",
                """ALTER TABLE "T" ADD "d" text NOT NULL DEFAULT ''""").Relation("T");

            relation.ColumnNames().Should().Equal("Id", "a", "b", "c", "d");
            relation.Column("d").NotNull.Should().BeTrue();
            relation.Column("d").Default.Should().Be("''");
        }

        [Fact]
        public void AddColumnIfNotExistsOnAnExistingColumnChangesNothingAndAPlainDuplicateIsReported()
        {
            var quiet = FoldSql.Fold(Create, """ALTER TABLE "T" ADD COLUMN IF NOT EXISTS "a" text""");
            var reported = FoldSql.Fold(Create, """ALTER TABLE "T" ADD COLUMN "a" text""");

            quiet.Relation("T").Column("a").Type.Should().Be("integer");
            quiet.Unhandled.Should().BeEmpty();
            reported.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.ObjectAlreadyExists);
        }

        [Fact]
        public void AColumnAddedWithAReferencesClauseGetsItsForeignKey()
        {
            var relation = FoldSql
                .Fold(Create, """ALTER TABLE "T" ADD COLUMN "ParentId" integer REFERENCES "T" ("Id")""")
                .Relation("T");

            relation.Constraints.Should()
                .Contain(c => c.Kind == ConstraintKind.ForeignKey && c.Name == "T_ParentId_fkey");
        }

        [Fact]
        public void DroppingAColumnRemovesItsCommentIndexesAndConstraintsIncludingMultiColumnOnes()
        {
            var relation = FoldSql.Fold(Create, """COMMENT ON COLUMN "T"."a" IS 'about a'""",
                """CREATE INDEX "IX_a" ON "T" ("a")""", """CREATE INDEX "IX_ab" ON "T" ("a", "b")""",
                """CREATE INDEX "IX_b" ON "T" ("b")""", """CREATE INDEX "IX_b_where_a" ON "T" ("b") WHERE "a" > 0""",
                """CREATE INDEX "IX_b_inc_a" ON "T" ("b") INCLUDE ("a")""",
                """CREATE INDEX "IX_expr" ON "T" (lower("a"::text))""",
                """ALTER TABLE "T" ADD CONSTRAINT "UQ_ab" UNIQUE ("a", "b")""",
                """ALTER TABLE "T" ADD CONSTRAINT "CK_a" CHECK ("a" > 0)""",
                """ALTER TABLE "T" ADD CONSTRAINT "CK_b" CHECK ("b" > 0)""",
                """ALTER TABLE "T" DROP COLUMN "a" """).Relation("T");

            relation.ColumnNames().Should().Equal("Id", "b");
            relation.Indexes.Select(i => i.Name).Should().BeEquivalentTo("IX_b", "T_pkey");
            relation.Constraints.Select(c => c.Name).Should().BeEquivalentTo("CK_b", "T_pkey");
        }

        [Fact]
        public void DroppingAColumnThatAnotherTablesForeignKeyReferencesDropsThatKey()
        {
            var description = FoldSql.Fold("""CREATE TABLE "P" ("Id" int PRIMARY KEY, "Alt" int UNIQUE)""",
                """CREATE TABLE "C" ("PId" int, "PAlt" int)""",
                """ALTER TABLE "C" ADD CONSTRAINT "FK_Id" FOREIGN KEY ("PId") REFERENCES "P" ("Id")""",
                """ALTER TABLE "C" ADD CONSTRAINT "FK_Alt" FOREIGN KEY ("PAlt") REFERENCES "P" ("Alt")""",
                """ALTER TABLE "P" DROP COLUMN "Alt" CASCADE""");

            description.Relation("C").Constraints.Select(c => c.Name).Should().Equal("FK_Id");
        }

        [Fact]
        public void DropColumnIfExistsOnAMissingColumnChangesNothingAndAPlainOneIsReported()
        {
            var quiet = FoldSql.Fold(Create, """ALTER TABLE "T" DROP COLUMN IF EXISTS "zzz" """);
            var reported = FoldSql.Fold(Create, """ALTER TABLE "T" DROP COLUMN "zzz" """);

            quiet.Unhandled.Should().BeEmpty();
            reported.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.UnknownColumn);
        }

        [Fact]
        public void AnAlterTableOnAMissingTableIsReportedUnlessIfExists()
        {
            var quiet = FoldSql.Fold("""ALTER TABLE IF EXISTS "Nope" ADD COLUMN "a" int""");
            var reported = FoldSql.Fold("""ALTER TABLE "Nope" ADD COLUMN "a" int""");

            quiet.Unhandled.Should().BeEmpty();

            var item = reported.Unhandled.Should().ContainSingle().Subject;

            item.Kind.Should().Be(UnhandledKind.UnknownRelation);
            item.Detail.Should().Be("public.Nope");
        }

        [Fact]
        public void AnAlterCommandTheFoldDoesNotModelIsReportedWithItsSubtype()
        {
            var description = FoldSql.Fold(Create, """ALTER TABLE "T" ENABLE ROW LEVEL SECURITY""",
                """ALTER TABLE "T" SET (fillfactor = 70)""");

            description.Unhandled.Select(u => u.Kind).Should()
                .OnlyContain(k => k == UnhandledKind.UnsupportedAlterCommand);
            description.Unhandled.Should().HaveCount(2);
        }
    }
}