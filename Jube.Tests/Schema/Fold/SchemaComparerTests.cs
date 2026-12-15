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
using Jube.Schema.Fold.Comparison;
using Jube.Schema.Fold.Comparison.Models;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class SchemaComparerTests
    {
        private const string Create =
            """CREATE TABLE "T" ("Id" int PRIMARY KEY, "a" varchar(10) DEFAULT 'x', "b" text)""";

        private static DifferenceFacet[] Facets(string[] expected, string[] actual)
        {
            return [.. SchemaComparer.Compare(FoldSql.Fold(expected), FoldSql.Fold(actual)).Select(d => d.Facet)];
        }

        [Fact]
        public void IdenticalHistoriesDifferInNothing()
        {
            SchemaComparer.Compare(FoldSql.Fold(Create, """CREATE INDEX "IX" ON "T" ("a")"""),
                FoldSql.Fold(Create, """CREATE INDEX "IX" ON "T" ("a")""")).Should().BeEmpty();
        }

        [Fact]
        public void SpellingDifferencesInExpressionsAreNotDifferences()
        {
            SchemaComparer.Compare(
                    FoldSql.Fold("""CREATE TABLE "T" ("a" text DEFAULT 'x', "Deleted" int)""",
                        """CREATE INDEX "IX" ON "T" (lower("a")) WHERE "Deleted" IN (0, 1)"""),
                    FoldSql.Fold("""CREATE TABLE "T" ("a" text DEFAULT 'x'::text, "Deleted" int)""",
                        """CREATE INDEX "IX" ON "T" (lower(("a")::text)) WHERE ("Deleted" = ANY (ARRAY[0, 1]))"""))
                .Should().BeEmpty();
        }

        [Fact]
        public void AMissingAndAnExtraRelationAreReportedFromBothSides()
        {
            var differences =
                SchemaComparer.Compare(FoldSql.Fold(Create), FoldSql.Fold("""CREATE TABLE "U" ("x" int)"""));

            differences.Should().HaveCount(2).And.OnlyContain(d => d.Facet == DifferenceFacet.Relation);
            differences.Single(d => d.Relation == "public.T").Actual.Should().Be(SchemaDifference.Absent);
            differences.Single(d => d.Relation == "public.U").Expected.Should().Be(SchemaDifference.Absent);
        }

        [Fact]
        public void ColumnFactsAreComparedOnePerFacet()
        {
            var facets = Facets([Create],
            [
                """CREATE TABLE "T" ("Id" int PRIMARY KEY, "a" varchar(20) NOT NULL DEFAULT 'y', "b" text GENERATED ALWAYS AS IDENTITY, "c" int)"""
            ]);

            facets.Should().BeEquivalentTo([
                DifferenceFacet.ColumnType, DifferenceFacet.ColumnNullability,
                DifferenceFacet.ColumnDefault, DifferenceFacet.ColumnIdentity, DifferenceFacet.ColumnNullability,
                DifferenceFacet.Column
            ]);
        }

        [Fact]
        public void AColumnOrderDifferenceIsReportedOnce()
        {
            var facets = Facets(["""CREATE TABLE "T" ("a" int, "b" int)"""],
                ["""CREATE TABLE "T" ("b" int, "a" int)"""]);

            facets.Should().Equal(DifferenceFacet.ColumnOrder);
        }

        [Fact]
        public void CommentsConstraintsAndIndexesAreCompared()
        {
            var facets = Facets(
                [
                    Create, """COMMENT ON TABLE "T" IS 'x'""", """CREATE INDEX "IX" ON "T" ("a")""",
                    """ALTER TABLE "T" ADD CONSTRAINT "CK" CHECK ("Id" > 0)"""
                ],
                [
                    Create, """COMMENT ON TABLE "T" IS 'y'""", """CREATE UNIQUE INDEX "IX" ON "T" ("a")""",
                    """ALTER TABLE "T" ADD CONSTRAINT "CK" CHECK ("Id" > 1)"""
                ]);

            facets.Should().BeEquivalentTo([
                DifferenceFacet.RelationComment, DifferenceFacet.IndexDefinition,
                DifferenceFacet.ConstraintDefinition
            ]);
        }

        [Fact]
        public void AnIndexOnlyOneSideHasAndAConstraintOnlyOneSideHasAreReportedAsPresenceDifferences()
        {
            var facets = Facets([Create, """CREATE INDEX "IX" ON "T" ("a")"""],
                [Create, """ALTER TABLE "T" ADD CONSTRAINT "UQ" UNIQUE ("a")"""]);

            facets.Should().BeEquivalentTo([DifferenceFacet.Index, DifferenceFacet.Constraint]);
        }

        [Fact]
        public void TheKeyOfADifferenceIsStableAndNamesTheFacetTheRelationAndTheSubject()
        {
            var difference = SchemaComparer.Compare(FoldSql.Fold("""CREATE TABLE "T" ("a" int)"""),
                FoldSql.Fold("""CREATE TABLE "T" ("a" bigint)""")).Single();

            difference.Key.Should().Be("ColumnType|public.T|a");
        }

        [Fact]
        public void SchemasAndExtensionsAreComparedAsSets()
        {
            var facets = Facets(["CREATE EXTENSION pg_trgm", "CREATE SCHEMA s"], ["CREATE EXTENSION vector"]);

            facets.Should()
                .BeEquivalentTo([DifferenceFacet.Extension, DifferenceFacet.Extension, DifferenceFacet.Schema]);
        }

        [Fact]
        public void PartitionsAreComparedByParentAndBoundOnly()
        {
            const string parent = """CREATE TABLE "P" ("k" text) PARTITION BY HASH ("k")""";

            var facets = Facets([
                    parent, """CREATE TABLE "P_0" PARTITION OF "P" FOR VALUES WITH (MODULUS 2, REMAINDER 0)""",
                    """CREATE INDEX "IX" ON "P_0" ("k")"""
                ],
                [parent, """CREATE TABLE "P_0" PARTITION OF "P" FOR VALUES WITH (modulus 2, remainder 0)"""]);

            facets.Should().BeEmpty();
        }
    }
}