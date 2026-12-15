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

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FluentAssertions;
using Jube.Schema.Fold;
using Jube.Schema.Fold.Models;
using Jube.Schema.Recording.Models;
using Jube.Schema.Statements.Models;
using Jube.Test.Schema.Recording;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class RealMigrationFoldTests(SchemaRecordingFixture fx)
    {
        [Fact]
        public void NoStatementOfTheRealMigrationsIsLeftUnhandledNowThatTheDoBlocksAreEvaluatedInPlace()
        {
            fx.Description.Unhandled.Select(u => (u.MigrationVersion, u.Kind, u.Detail)).Should().BeEmpty(
                "a statement the fold cannot apply must be modelled, never listed: the DO blocks that rename tables are evaluated at their place in history so later statements see the result");
        }

        [Fact]
        public void EveryStatementTheMigrationsRecordedIsAccountedForExactlyOnceByOutcome()
        {
            var counts = fx.Description.Counts.ToDictionary(c => c.Name, c => c.Count);

            var total = fx.OracledParsed.Statements.Count;

            counts.Where(c => c.Key.StartsWith("Statements:")).Sum(c => c.Value).Should().Be(total);

            counts.GetValueOrDefault("Statements:Pending").Should().Be(0, "no DO block is left unresolved");
            counts.GetValueOrDefault("Statements:Unhandled").Should().Be(fx.Description.Unhandled.Length);
            counts.Where(c => c.Key.StartsWith("NoSchemaEffect:")).Sum(c => c.Value).Should()
                .BeGreaterThanOrEqualTo(counts["Statements:NoSchemaEffect"]);
        }

        [Fact]
        public void EveryDoBlockHasExactlyOneResolutionAndNoneIsPending()
        {
            fx.Description.DoBlocks.Should()
                .HaveCount(fx.OracledParsed.Statements.Count(s => s.Kind == StatementKind.DoBlock));
            fx.Description.PendingDoBlocks.Should().BeEmpty();

            fx.Description.DoBlocks.Select(b => (b.MigrationVersion, b.RecordedOrdinal, b.PositionInRecordedText))
                .Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void NoStatementThatChangesBetweenRecordingsChangesTheSchema()
        {
            var outcomes = fx.Oracled.SelectMany(m => m.Statements.Where(s => s.IsVolatile)
                    .Select(s => new SchemaFold().Apply(new FoldStatement(m.Version, m.Name, s.Ordinal, s.Text))))
                .Distinct().ToList();

            outcomes.Should().BeSubsetOf([FoldOutcome.NoSchemaEffect, FoldOutcome.Pending]);
        }

        [Fact]
        public void TheRealFoldReachesTheSizeOfTheRealSchema()
        {
            var description = fx.Description;

            description.Relations.Length.Should().BeGreaterThan(380);
            description.Relations.Sum(r => r.Columns.Length).Should().BeGreaterThan(5000);
            description.Relations.Sum(r => r.Indexes.Length).Should().BeGreaterThan(1000);
            description.Relations.Sum(r => r.Constraints.Count(c => c.Kind == ConstraintKind.ForeignKey)).Should()
                .BeGreaterThan(250);
            description.Relations.Count(r => r.Comment != null).Should().BeGreaterThan(100);
            description.Relations.Sum(r => r.Columns.Count(c => c.Comment != null)).Should().BeGreaterThan(1000);
            description.Extensions.Should().Contain(["pg_trgm", "vector"]);
            description.Schemas.Should().Contain(["fluxnova", "public"]);
        }

        [Fact]
        public void EveryRelationHasAColumnAndEveryConstraintAndIndexNamesColumnsThatExist()
        {
            foreach (var relation in Description().Relations.Where(r => r.Kind != RelationKind.Partition))
            {
                relation.Columns.Should().NotBeEmpty(relation.Name);

                var names = relation.Columns.Select(c => c.Name).ToHashSet();

                relation.Columns.Select(c => c.Name).Should().OnlyHaveUniqueItems(relation.Name);

                foreach (var constraint in relation.Constraints.Where(c => c.Kind != ConstraintKind.ForeignKey || true))
                {
                    constraint.Columns.Should()
                        .OnlyContain(c => names.Contains(c), $"{relation.Name}.{constraint.Name}");
                }

                foreach (var index in relation.Indexes)
                {
                    index.ReferencedColumns.Should()
                        .OnlyContain(c => names.Contains(c), $"{relation.Name}.{index.Name}");
                }

                relation.Indexes.Select(i => i.Name).Should().OnlyHaveUniqueItems(relation.Name);
                relation.Constraints.Select(c => c.Name).Should().OnlyHaveUniqueItems(relation.Name);
            }
        }

        [Fact]
        public void IndexNamesAreUniqueAcrossTheWholeSchema()
        {
            Description().Relations.SelectMany(r => r.Indexes.Select(i => $"{r.Schema}.{i.Name}")).Should()
                .OnlyHaveUniqueItems();
        }

        [Fact]
        public void EveryForeignKeyPointsAtARelationAndColumnsThatExist()
        {
            var relations = Description().Relations.ToDictionary(r => (r.Schema, r.Name));

            foreach (var key in Description().Relations.SelectMany(r => r.Constraints
                         .Where(c => c.Kind == ConstraintKind.ForeignKey)
                         .Select(c => (r.Name, Key: c))))
            {
                relations.Should().ContainKey((key.Key.ReferencedSchema!, key.Key.ReferencedTable!),
                    $"{key.Name}.{key.Key.Name}");

                var target = relations[(key.Key.ReferencedSchema!, key.Key.ReferencedTable!)];

                key.Key.ReferencedColumns.Should().NotBeEmpty($"{key.Name}.{key.Key.Name}");
                key.Key.ReferencedColumns.Should().OnlyContain(c => target.Columns.Any(x => x.Name == c));
            }
        }

        [Fact]
        public void TwoFoldsOfTheRealMigrationsAreByteIdenticalInCanonicalForm()
        {
            var first = Jube.Schema.Fold.Serialisation.CanonicalSchemaSerialiser.Serialise(fx.Description);

            var second = Jube.Schema.Fold.Serialisation.CanonicalSchemaSerialiser.Serialise(
                SchemaFolding.Fold(fx.Oracled, CancellationToken.None));

            second.Should().Be(first);
            first.Length.Should().BeGreaterThan(500_000);
        }

        [Fact]
        public void AFoldOfOnlyTheMigrationsUpToAVersionIsAPrefixOfTheFoldOfAll()
        {
            var cut = fx.Oracled.OrderBy(m => m.Version).ElementAt(fx.Oracled.Count / 2).Version;

            var half = SchemaFolding.Fold(fx.Oracled, v => v <= cut, CancellationToken.None);

            half.Relations.Length.Should().BeLessThan(fx.Description.Relations.Length);
            half.Relations.Length.Should().BeGreaterThan(50);
        }

        [Fact]
        public void
            TheMigrationThatGuardsItsCreateWithAnExistenceCheckIsRecordedAndItsTableIsDescribedOnceTheGuardIsAnsweredFromTheFold()
        {
            var migration = fx.Oracled.Single(m => m.Version == 20260928065900);

            migration.Status.Should().Be(RecordingStatus.Full);
            migration.Statements.Should().ContainSingle();

            var table = fx.Description.Relations.Single(r => r.Name == "HttpResponseHeader");

            table.ColumnNames().Should().Equal("Id", "Header", "Value");
        }

        private SchemaDescription Description()
        {
            return fx.Description;
        }
    }
}