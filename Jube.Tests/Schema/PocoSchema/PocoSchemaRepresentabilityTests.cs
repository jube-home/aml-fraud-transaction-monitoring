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
using Jube.Test.Schema.PocoSchema.Support;
using Jube.Test.Schema.Recording;
using Xunit;

namespace Jube.Test.Schema.PocoSchema
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class PocoSchemaRepresentabilityTests(SchemaRecordingFixture fx)
    {
        private SchemaDescription Expected()
        {
            return fx.Description;
        }

        [Fact]
        public void TheMigrationDerivedDescriptionIsCompleteSoThatNothingInItIsLeftOutOfTheComparison()
        {
            fx.Description.PendingDoBlocks.Should().BeEmpty();
            fx.Description.Unhandled.Should().BeEmpty();
            fx.Description.Relations.Should().NotBeEmpty();
        }

        [Fact]
        public void EveryFactOfTheMigrationDerivedDescriptionSurvivesBeingWrittenAsAttributesAndReadBack()
        {
            var expected = Expected();

            var actual = PocoSchemaReader.Read(DescriptionEmitter.Emit(expected));

            SchemaComparer.Compare(expected, actual).Should().BeEmpty(
                "every fact of the description must be held by the attributes, so a difference here names a facet the attributes cannot state");
        }

        [Fact]
        public void TheCanonicalFormOfTheReadBackDescriptionIsIdenticalToTheOriginalIncludingBackingIndexesAndOrder()
        {
            var expected = Expected();

            var actual = PocoSchemaReader.Read(DescriptionEmitter.Emit(expected));

            CanonicalSchemaSerialiser.Serialise(CanonicalOrder.Of(actual) with { Counts = [] }).Should().Be(
                CanonicalSchemaSerialiser.Serialise(CanonicalOrder.Of(expected) with { Counts = [] }));
        }

        [Fact]
        public void TheRealDescriptionExercisesEveryFacetSoThatTheRoundTripIsNotVacuous()
        {
            var relations = Expected().Relations;

            relations.Should().Contain(r => r.Comment != null);
            relations.Should().Contain(r => r.PartitionKey != null);
            relations.SelectMany(r => r.Columns).Should().Contain(c => c.Comment != null);
            relations.SelectMany(r => r.Columns).Should().Contain(c => c.Default != null);
            relations.SelectMany(r => r.Columns).Should().Contain(c => c.Identity == IdentityKind.Always);
            relations.SelectMany(r => r.Columns).Should()
                .Contain(c => c.Type.StartsWith("vector(", StringComparison.Ordinal));
            relations.SelectMany(r => r.Columns).Should().Contain(c => c.Type.EndsWith("[]", StringComparison.Ordinal));
            relations.SelectMany(r => r.Constraints).Should()
                .Contain(c => c.Kind == ConstraintKind.PrimaryKey && c.Columns.Length > 1);
            relations.SelectMany(r => r.Constraints).Should().Contain(c => c.Kind == ConstraintKind.Unique);
            relations.SelectMany(r => r.Constraints).Should().Contain(c =>
                c.Kind == ConstraintKind.ForeignKey && c.OnDelete == ForeignKeyAction.Cascade);
            relations.SelectMany(r => r.Constraints).Should().Contain(c => c.Kind == ConstraintKind.Check);
            relations.SelectMany(r => r.Indexes).Should()
                .Contain(i => i.BackingConstraint == null && i.Predicate != null);
            relations.SelectMany(r => r.Indexes).Should()
                .Contain(i => i.BackingConstraint == null && i.Include.Length > 0);
            relations.SelectMany(r => r.Indexes).Should()
                .Contain(i => i.BackingConstraint == null && i.Method != "btree");
            relations.SelectMany(r => r.Indexes).SelectMany(i => i.Keys).Should().Contain(k => k.Expression != null);
            relations.SelectMany(r => r.Indexes).SelectMany(i => i.Keys).Should().Contain(k => k.OperatorClass != null);
            relations.SelectMany(r => r.Indexes).SelectMany(i => i.Keys).Should().Contain(k => k.Descending);
        }
    }
}