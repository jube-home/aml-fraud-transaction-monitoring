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
using System.IO;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Jube.Schema.Fold.Comparison;
using Jube.Schema.Fold.Comparison.Models;
using Jube.Schema.Fold.Models;
using Jube.Schema.Poco;
using Jube.Test.Schema.PocoSchema.Support;
using Jube.Test.Schema.Recording;
using Xunit;

namespace Jube.Test.Schema.PocoSchema
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class PocoSchemaEqualityTests(SchemaRecordingFixture fx)
    {
        private const int MessageLimit = 40;

        private static readonly Assembly data = typeof(Jube.Data.Poco.TenantRegistry).Assembly;

        [Fact]
        public void ThePocoDerivedDescriptionEqualsTheMigrationDerivedDescriptionOnEveryFacet()
        {
            var expected = fx.Description;
            var actual = PocoSchemaReader.Read(data);
            var differences = SchemaComparer.Compare(expected, actual);
            var advice = new PocoAttributeAdvice(expected, data);

            differences.Take(MessageLimit).Select(advice.Describe).Should().BeEmpty(
                $"the classes in Jube.Data/Poco must say exactly what the migrations build, and {differences.Count} differences remain" +
                $"{(differences.Count > MessageLimit ? $", the first {MessageLimit} listed" : string.Empty)}. " +
                "Nothing generates these attributes: a developer who adds or changes a column, index, constraint or comment in a " +
                "migration writes the same fact on the class by hand, and each item below shows the attribute text to write");
        }

        [Fact]
        public void EveryPartitionChildTheMigrationsBuildIsStatedByTheClassOfItsParent()
        {
            var expected = fx.Description.Relations.Where(r => r.Kind == RelationKind.Partition)
                .Select(r => $"{r.PartitionOf}.{r.Name}").Order(StringComparer.Ordinal).ToList();

            var actual = PocoSchemaReader.Read(data).Relations.Where(r => r.Kind == RelationKind.Partition)
                .Select(r => $"{r.PartitionOf}.{r.Name}").Order(StringComparer.Ordinal).ToList();

            expected.Should().HaveCount(5);
            actual.Should().Equal(expected);
        }

        [Fact]
        public void AFactTheClassStatesDifferentlyFromTheMigrationsIsReportedUnderItsFacet()
        {
            var expected = fx.Description;
            var actual = PocoSchemaReader.Read(DescriptionEmitter.Emit(expected));

            var relation = actual.Relations.First(r => r.Columns.Any(c => c.Default != null));
            var column = relation.Columns.First(c => c.Default != null);

            var altered = actual with
            {
                Relations =
                [
                    .. actual.Relations.Select(r => r == relation
                        ? r with
                        {
                            Columns = [.. r.Columns.Select(c => c == column ? c with { Default = "999" } : c)],
                            Comment = "changed"
                        }
                        : r)
                ]
            };

            SchemaComparer.Compare(expected, altered).Select(d => d.Facet).Should().BeEquivalentTo(
                [DifferenceFacet.ColumnDefault, DifferenceFacet.RelationComment]);
        }

        [Fact]
        public void TheAdviceForADifferenceNamesTheClassAndTheExactAttributeTextToWrite()
        {
            var expected = fx.Description;
            var advice = new PocoAttributeAdvice(expected, data);
            var relation = expected.Relations.Single(r => r.Name == "RoleRegistry");
            var column = relation.Columns.Single(c => c.Name == "Name");
            var qualified = $"{relation.Schema}.{relation.Name}";

            var typeText = advice.Describe(new SchemaDifference(DifferenceFacet.ColumnType, qualified, column.Name,
                column.Type, "other"));
            var nullText = advice.Describe(new SchemaDifference(DifferenceFacet.ColumnNullability, qualified,
                column.Name, "NOT NULL", "NULL"));
            var commentText =
                advice.Describe(
                    new SchemaDifference(DifferenceFacet.RelationComment, qualified, string.Empty, "x", "y"));
            var missingText = advice.Describe(new SchemaDifference(DifferenceFacet.Column, qualified, column.Name,
                column.Type, SchemaDifference.Absent));
            var indexName = relation.Indexes.First(i => i.BackingConstraint == null).Name;
            var indexText = advice.Describe(new SchemaDifference(DifferenceFacet.Index, qualified, indexName, "x",
                SchemaDifference.Absent));

            typeText.Should().Contain("Jube.Data.Poco.RoleRegistry").And.Contain(PocoAttributeText.ColumnType(column));
            nullText.Should().Contain(PocoAttributeText.Nullability(column));
            commentText.Should().Contain(PocoAttributeText.TableComment(relation));
            missingText.Should().Contain("[Column(Order = ").And.Contain(PocoAttributeText.ColumnType(column)).And
                .Contain("SkipOnInsert");
            indexText.Should().Contain(PocoAttributeText.Index(relation.Indexes.First(i => i.Name == indexName)));
        }

        [Fact]
        public void TheAttributeTextTheAdviceWritesIsTheTextTheClassesCarryLineForLine()
        {
            var expected = fx.Description;
            var root = Security.PenTest.PenTestPaths.RepositoryRoot;
            var types = data.GetTypes()
                .Where(t => t is { Namespace: PocoReader.PocoNamespace, IsClass: true })
                .ToDictionary(PocoReader.TableNameOf, t => t, StringComparer.Ordinal);

            var missing = new System.Collections.Generic.List<string>();

            foreach (var relation in expected.Relations.Where(r => types.ContainsKey(r.Name)))
            {
                var source = WithoutWhitespace(
                    File.ReadAllText(Path.Combine(root, "Jube.Data", "Poco", types[relation.Name].Name + ".cs")));

                string[] lines = relation.Comment == null ? [] : [PocoAttributeText.TableComment(relation)];

                lines =
                [
                    .. lines, .. relation.Constraints.Select(c => PocoAttributeText.Constraint(relation, c)),
                    .. relation.Indexes.Where(i => i.BackingConstraint == null).Select(i => PocoAttributeText.Index(i))
                ];

                lines =
                [
                    .. lines,
                    .. expected.Relations.Where(r => r.Kind == RelationKind.Partition && r.PartitionOf == relation.Name)
                        .SelectMany(partition => (string[])
                        [
                            PocoAttributeText.Partition(partition),
                            .. partition.Indexes.Select(i => PocoAttributeText.Index(i, partition.Name))
                        ])
                ];

                var position = 0;

                foreach (var column in relation.Columns)
                {
                    position++;

                    lines =
                    [
                        .. lines, .. PocoAttributeText.Column(relation, column, position)
                            .Where(l => !l.StartsWith("[Column(", StringComparison.Ordinal))
                    ];
                }

                missing.AddRange(lines.Where(l => !source.Contains(WithoutWhitespace(l), StringComparison.Ordinal))
                    .Select(l => $"{relation.Name}: {l}"));
            }

            missing.Should()
                .BeEmpty(
                    "the text shown in a failure message must be exactly what the classes carry, so a developer can paste it");
        }

        private static string WithoutWhitespace(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
    }
}