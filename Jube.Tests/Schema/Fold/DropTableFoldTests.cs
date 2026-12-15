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
    public sealed class DropTableFoldTests
    {
        [Fact]
        public void DroppingATableRemovesItWithItsCommentsIndexesAndKeys()
        {
            var description = FoldSql.Fold("""CREATE TABLE "T" ("a" int PRIMARY KEY)""",
                """COMMENT ON TABLE "T" IS 'x'""",
                """CREATE INDEX "IX" ON "T" ("a")""", """DROP TABLE "T" """);

            description.Relations.Should().BeEmpty();
        }

        [Fact]
        public void ATableDroppedAndRecreatedCarriesNothingOfTheOldOne()
        {
            var relation = FoldSql.Fold("""CREATE TABLE "T" ("a" int PRIMARY KEY, "old" text)""",
                """COMMENT ON TABLE "T" IS 'old comment'""", """COMMENT ON COLUMN "T"."a" IS 'old column comment'""",
                """CREATE INDEX "IX" ON "T" ("a")""", """DROP TABLE "public"."T" """,
                """CREATE TABLE "T" ("a" bigint, "b" text)""").Relation("T");

            relation.ColumnNames().Should().Equal("a", "b");
            relation.Column("a").Type.Should().Be("bigint");
            relation.Column("a").Comment.Should().BeNull();
            relation.Comment.Should().BeNull();
            relation.Indexes.Should().BeEmpty();
            relation.Constraints.Should().BeEmpty();
        }

        [Fact]
        public void DroppingATableDropsTheForeignKeysOtherTablesHaveToIt()
        {
            var description = FoldSql.Fold("""CREATE TABLE "P" ("Id" int PRIMARY KEY)""",
                """CREATE TABLE "C" ("PId" int REFERENCES "P" ("Id"), "Other" int CHECK ("Other" > 0))""",
                """DROP TABLE "P" """);

            description.Relation("C").Constraints.Select(c => c.Kind).Should().Equal(ConstraintKind.Check);
        }

        [Fact]
        public void DroppingAMissingTableIsReportedUnlessIfExists()
        {
            var description = FoldSql.Fold("""DROP TABLE IF EXISTS "Nope" """, """DROP TABLE "Nope" """);

            description.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.UnknownRelation);
        }

        [Fact]
        public void SeveralTablesInOneDropAreAllDropped()
        {
            FoldSql.Fold("""CREATE TABLE "A" ("x" int)""", """CREATE TABLE "B" ("x" int)""",
                """CREATE TABLE "C" ("x" int)""",
                """DROP TABLE "A", "B" """).Relations.Select(r => r.Name).Should().Equal("C");
        }

        [Fact]
        public void DroppingAPartitionedTableDropsItsPartitions()
        {
            var description = FoldSql.Fold("""CREATE TABLE "P" ("k" text) PARTITION BY HASH ("k")""",
                """CREATE TABLE "P_0" PARTITION OF "P" FOR VALUES WITH (MODULUS 2, REMAINDER 0)""",
                """DROP TABLE "P" """);

            description.Relations.Should().BeEmpty();
        }
    }
}