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
    public sealed class IndexFoldTests
    {
        private const string Create = """CREATE TABLE "T" ("a" integer, "b" text, "c" jsonb, "Deleted" smallint)""";

        [Fact]
        public void APlainIndexKeepsItsNameMethodAndColumnsInOrder()
        {
            var index = FoldSql.Fold(Create, """CREATE INDEX "IX_T" ON public."T" ("b", "a")""").Relation("T").Indexes
                .Single();

            index.Name.Should().Be("IX_T");
            index.Unique.Should().BeFalse();
            index.Method.Should().Be("btree");
            index.Keys.Select(k => k.Column).Should().Equal("b", "a");
            index.Predicate.Should().BeNull();
        }

        [Fact]
        public void AUniqueIndexIsUnique()
        {
            FoldSql.Fold(Create, """CREATE UNIQUE INDEX "UX" ON "T" ("a")""").Relation("T").Indexes.Single().Unique
                .Should().BeTrue();
        }

        [Fact]
        public void APartialIndexKeepsItsPredicateAndAnExpressionIndexItsExpression()
        {
            var relation = FoldSql.Fold(Create,
                    """CREATE UNIQUE INDEX "UX_Live" ON "T" ("a", lower("b")) WHERE "Deleted" = 0""")
                .Relation("T");

            var index = relation.Indexes.Single();

            index.Predicate.Should().Be("\"Deleted\" = 0");
            index.Keys[0].Column.Should().Be("a");
            index.Keys[1].Column.Should().BeNull();
            index.Keys[1].Expression.Should().Be("lower(b)");
            index.ReferencedColumns.Should().BeEquivalentTo("a", "b", "Deleted");
        }

        [Fact]
        public void TheAccessMethodOperatorClassAndIncludedColumnsAreKept()
        {
            var relation = FoldSql.Fold(Create, """CREATE INDEX "IX_G" ON "T" USING gin ("c" jsonb_path_ops)""",
                    """CREATE INDEX "IX_T" ON "T" ("a") INCLUDE ("b")""",
                    """CREATE INDEX "IX_B" ON "T" USING brin ("a")""")
                .Relation("T");

            relation.Indexes.Single(i => i.Name == "IX_G").Method.Should().Be("gin");
            relation.Indexes.Single(i => i.Name == "IX_G").Keys[0].OperatorClass.Should().Be("jsonb_path_ops");
            relation.Indexes.Single(i => i.Name == "IX_T").Include.Should().Equal("b");
            relation.Indexes.Single(i => i.Name == "IX_B").Method.Should().Be("brin");
        }

        [Fact]
        public void DescendingAndNullsOrderingAreRecordedWithPostgresDefaults()
        {
            var keys = FoldSql.Fold(Create,
                    """CREATE INDEX "IX" ON "T" ("a" DESC, "b" ASC, "Deleted" NULLS FIRST, "c" DESC NULLS LAST)""")
                .Relation("T").Indexes.Single().Keys;

            keys.Select(k => (k.Descending, k.NullsFirst)).Should().Equal((true, true), (false, false), (false, true),
                (true, false));
        }

        [Fact]
        public void ConcurrentlyAndIfNotExistsAreAcceptedAndIfNotExistsOnAnExistingNameChangesNothing()
        {
            var description = FoldSql.Fold(Create,
                """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX" ON public."T" ("a")""",
                """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX" ON public."T" ("b")""");

            description.Relation("T").Indexes.Single().Keys[0].Column.Should().Be("a");
            description.Unhandled.Should().BeEmpty();
        }

        [Fact]
        public void AnIndexCreatedThenDroppedIsAbsentAndOneRecreatedKeepsTheNewDefinition()
        {
            var dropped = FoldSql.Fold(Create, """CREATE INDEX "IX" ON "T" ("a")""", """DROP INDEX "IX" """)
                .Relation("T");

            var recreated = FoldSql.Fold(Create, """CREATE INDEX "IX" ON "T" ("a")""",
                """DROP INDEX IF EXISTS public."IX" """,
                """CREATE UNIQUE INDEX "IX" ON "T" ("b")""").Relation("T");

            dropped.Indexes.Should().BeEmpty();
            recreated.Indexes.Single().Unique.Should().BeTrue();
            recreated.Indexes.Single().Keys[0].Column.Should().Be("b");
        }

        [Fact]
        public void DroppingAMissingIndexIsReportedUnlessIfExists()
        {
            var description = FoldSql.Fold(Create, """DROP INDEX IF EXISTS "Nope" """, """DROP INDEX "Nope" """);

            description.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.UnknownIndex);
        }

        [Fact]
        public void DroppingSeveralIndexesInOneStatementDropsThemAll()
        {
            var relation = FoldSql.Fold(Create, """CREATE INDEX "I1" ON "T" ("a")""",
                """CREATE INDEX "I2" ON "T" ("b")""",
                """DROP INDEX "I1", "I2" """).Relation("T");

            relation.Indexes.Should().BeEmpty();
        }

        [Fact]
        public void AnIndexWithoutANameGetsThePostgresChosenName()
        {
            var relation = FoldSql.Fold(Create, """CREATE INDEX ON "T" ("a", "b")""",
                """CREATE INDEX ON "T" ("a", "b")""",
                """CREATE INDEX ON "T" (lower("b"))""").Relation("T");

            relation.Indexes.Select(i => i.Name).Should().BeEquivalentTo("T_a_b_idx", "T_a_b_idx1", "T_lower_idx");
        }

        [Fact]
        public void AnIndexOnAMissingTableOrColumnIsReportedAndNotAdded()
        {
            var description = FoldSql.Fold(Create, """CREATE INDEX "IX1" ON "Nope" ("a")""",
                """CREATE INDEX "IX2" ON "T" ("zzz")""", """CREATE INDEX "IX3" ON "T" ("a") WHERE "zzz" = 1""");

            description.Relation("T").Indexes.Should().BeEmpty();

            description.Unhandled.Select(u => u.Kind).Should().Equal(UnhandledKind.UnknownRelation,
                UnhandledKind.UnknownColumn, UnhandledKind.UnknownColumn);
        }

        [Fact]
        public void AnIndexWithStorageOptionsIsReportedAsUnsupported()
        {
            var description = FoldSql.Fold(Create, """CREATE INDEX "IX" ON "T" ("a") WITH (fillfactor = 50)""");

            description.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.UnsupportedConstruct);
        }
    }
}