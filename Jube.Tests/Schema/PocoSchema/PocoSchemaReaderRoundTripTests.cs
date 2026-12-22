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

using System;
using System.Linq;
using FluentAssertions;
using Jube.Schema.Fold.Comparison;
using Jube.Schema.Fold.Models;
using Jube.Schema.Fold.Serialisation;
using Jube.Schema.Poco;
using Jube.Test.Schema.Fold;
using Jube.Test.Schema.PocoSchema.Fixtures;
using Jube.Test.Schema.PocoSchema.Fixtures.Silent;
using Jube.Test.Schema.PocoSchema.Support;
using Xunit;

namespace Jube.Test.Schema.PocoSchema
{
    [Trait("Category", "Unit")]
    public sealed class PocoSchemaReaderRoundTripTests
    {
        private const string FixtureNamespace = "Jube.Test.Schema.PocoSchema.Fixtures";

        private static readonly SchemaDescription folded = FoldSql.Fold(FixtureSql.Statements);

        private static readonly SchemaDescription read =
            PocoSchemaReader.Read(typeof(RtColumns).Assembly, FixtureNamespace);

        private static void AssertRelationRoundTrips(string schema, string name)
        {
            var expected = folded with
            {
                Relations = [folded.Relations.Single(r => r.Schema == schema && r.Name == name)]
            };
            var actual = read with { Relations = [read.Relations.Single(r => r.Schema == schema && r.Name == name)] };

            SchemaComparer.Compare(expected with { Schemas = [], Extensions = [] },
                    actual with { Schemas = [], Extensions = [] })
                .Should().BeEmpty();

            CanonicalSchemaSerialiser.SerialiseRelations(CanonicalOrder.Of(actual)).Should().Be(
                CanonicalSchemaSerialiser.SerialiseRelations(CanonicalOrder.Of(expected)));
        }

        [Fact]
        public void ExactColumnTypesDefaultsGeneratedExpressionsIdentityAndCommentsRoundTrip()
        {
            AssertRelationRoundTrips("public", "RtColumns");

            var relation = read.Relations.Single(r => r.Name == "RtColumns");

            relation.Columns.Select(c => c.Type).Should().Contain(
            [
                "bigint", "character varying(255)", "numeric(18,4)", "timestamp without time zone",
                "timestamp with time zone", "vector(1024)", "text[]", "bigint[]", "jsonb", "character varying",
                "time without time zone"
            ]);

            relation.Columns.Select(c => c.Identity).Should().Contain([IdentityKind.Always, IdentityKind.ByDefault]);
            relation.Comment.Should().Contain("{{").And.Contain("\n").And.Contain("\"table\"").And.Contain("it's");
            relation.Columns.Single(c => c.Name == "Name").Comment.Should().Contain("{{x}}").And.Contain("\n");
            relation.Columns.Single(c => c.Name == "Doubled").GeneratedExpression.Should().Be("\"Seq\" * 2");
        }

        [Fact]
        public void CompositeAndOrderedPrimaryKeysUniqueConstraintsIncludeColumnsAndDeferrabilityRoundTrip()
        {
            AssertRelationRoundTrips("public", "RtComposite");

            var key = read.Relations.Single(r => r.Name == "RtComposite").Constraints
                .Single(c => c.Kind == ConstraintKind.PrimaryKey);

            key.Columns.Should().Equal("B", "A");
            key.Deferrable.Should().BeTrue();
            key.InitiallyDeferred.Should().BeTrue();
        }

        [Fact]
        public void SelfReferencingCompositeCrossSchemaAndNotValidForeignKeysWithActionsRoundTrip()
        {
            AssertRelationRoundTrips("public", "RtForeign");

            var keys = read.Relations.Single(r => r.Name == "RtForeign").Constraints
                .Where(c => c.Kind == ConstraintKind.ForeignKey).ToList();

            keys.Should().HaveCount(4);
            keys.Single(k => k.Name == "FK_RtForeign_Parent").OnDelete.Should().Be(ForeignKeyAction.Cascade);
            keys.Single(k => k.Name == "FK_RtForeign_Composite").MatchFull.Should().BeTrue();
            keys.Single(k => k.Name == "FK_RtForeign_Other").ReferencedSchema.Should().Be("fluxnova");
            keys.Single(k => k.Name == "FK_RtForeign_NotValid").Validated.Should().BeFalse();
        }

        [Fact]
        public void CheckConstraintsIncludingOneWithAParenthesisInAStringAndANotValidOneRoundTrip()
        {
            var checks = read.Relations.Single(r => r.Name == "RtForeign").Constraints
                .Where(c => c.Kind == ConstraintKind.Check).ToList();

            checks.Should().HaveCount(2);
            checks.Single(c => c.Name == "CK_RtForeign_Range").Columns.Should().Equal("A", "B");
            checks.Single(c => c.Name == "CK_RtForeign_NotValid").Validated.Should().BeFalse();
        }

        [Fact]
        public void ExpressionPartialIncludingOperatorClassCollationAndNullsPlacementIndexesRoundTrip()
        {
            AssertRelationRoundTrips("public", "RtIndexes");

            var indexes = read.Relations.Single(r => r.Name == "RtIndexes").Indexes
                .Where(i => i.BackingConstraint == null).ToList();

            indexes.Single(i => i.Name == "UX_RtIndexes_Name").Predicate.Should().Contain("'a)b'");
            indexes.Single(i => i.Name == "UX_RtIndexes_Name").Include.Should().Equal("Created");
            indexes.Single(i => i.Name == "IX_RtIndexes_Lower_Trgm").Keys.Single().Expression.Should()
                .Be("lower(\"Name\")");
            indexes.Single(i => i.Name == "IX_RtIndexes_Nulls").Keys.Select(k => k.NullsFirst).Should()
                .Equal(true, false);
            indexes.Single(i => i.Name == "IX_RtIndexes_Collate").Keys.Single().Collation.Should().Be("C");
            indexes.Single(i => i.Name == "UX_RtIndexes_NullsNotDistinct").NullsNotDistinct.Should().BeTrue();
            indexes.Single(i => i.Name == "IX_RtIndexes_Created_Desc").Comment.Should().Contain("{{").And.Contain("\n");
            indexes.Single(i => i.Name == "IX_RtIndexes_Vec").Method.Should().Be("hnsw");
        }

        [Fact]
        public void QuotedAndCaseSensitiveNamesWithQuotesSpacesAndParenthesesRoundTrip()
        {
            AssertRelationRoundTrips("public", "Odd \"Name\" (x)");

            var relation = read.Relations.Single(r => r.Name == "Odd \"Name\" (x)");

            relation.Columns.Select(c => c.Name).Should().Equal("A b", "c\"d", "e(f)", "lower");
            relation.Indexes.Single(i => i.BackingConstraint == null).Name.Should().Be("IX ''odd'' \"idx\"");
        }

        [Fact]
        public void
            PartitionedParentsRangeAndHashAndStorageOptionsRoundTripAndTheirPartitionChildrenAreDescribedByTheParent()
        {
            AssertRelationRoundTrips("public", "RtPartitioned");
            AssertRelationRoundTrips("public", "RtRange");
            AssertRelationRoundTrips("public", "RtStorage");

            read.Relations.Single(r => r.Name == "RtPartitioned").Kind.Should().Be(RelationKind.PartitionedTable);
            read.Relations.Single(r => r.Name == "RtPartitioned").PartitionKey.Should().Be("HASH (\"Key\")");
            read.Relations.Single(r => r.Name == "RtStorage").StorageOptions.Should()
                .Equal("fillfactor=70", "autovacuum_enabled=false");

            var children = read.Relations.Where(r => r.Kind == RelationKind.Partition)
                .OrderBy(r => r.Name, StringComparer.Ordinal).ToList();

            children.Select(c => c.Name).Should().Equal("RtPartitioned_0", "RtPartitioned_1");
            children.Should().OnlyContain(c => c.PartitionOf == "RtPartitioned");
            children[0].PartitionBound.Should().Be("FOR VALUES WITH (MODULUS 2, REMAINDER 0)");
            children[0].StorageOptions.Should().Equal("fillfactor=70");
            children[0].Comment.Should().Be("The first half.");
            children[0].Indexes.Single().Name.Should().Be("RtPartitioned_0_Key_idx");
            children[1].Indexes.Should().BeEmpty();
        }

        [Fact]
        public void ATableInAnotherSchemaAndTheDatabaseLevelSchemasAndExtensionsRoundTrip()
        {
            AssertRelationRoundTrips("fluxnova", "RtOtherSchema");

            read.Schemas.Should().Equal("fluxnova", "public");
            read.Extensions.Should().Equal("pg_trgm", "vector");
            read.Schemas.Should().Equal(folded.Schemas);
            read.Extensions.Should().Equal(folded.Extensions);
        }

        [Fact]
        public void TheWholeFixtureDescriptionIsIdenticalToTheOneFoldedFromTheEquivalentSql()
        {
            SchemaComparer.Compare(folded, read).Should().BeEmpty();

            CanonicalSchemaSerialiser.Serialise(CanonicalOrder.Of(read) with { Counts = [] }).Should().Be(
                CanonicalSchemaSerialiser.Serialise(CanonicalOrder.Of(folded) with { Counts = [] }));

            read.Relations.Should().HaveCount(11);
        }

        [Fact]
        public void ATypeDescribedAsNothingIsReportedAsAnUnstatedTypeSoThatSilenceIsNeverTakenForAgreement()
        {
            var silent = PocoSchemaReader.Read(typeof(SilentFixture).Assembly, FixtureNamespace + ".Silent");

            var column = silent.Relations.Single().Columns.Single();

            column.Type.Should().BeEmpty();
            column.NotNull.Should().BeFalse();
            column.Default.Should().BeNull();
            column.Comment.Should().BeNull();
            column.Identity.Should().Be(IdentityKind.None);
        }
    }
}