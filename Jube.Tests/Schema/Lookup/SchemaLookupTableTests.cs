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
using Jube.Schema.Rendering;
using Xunit;

namespace Jube.Test.Schema.Lookup
{
    [Trait("Category", "Unit")]
    public sealed class SchemaLookupTableTests
    {
        [Fact]
        public void TheTableAnswerEqualsTheDescriptionForEveryTableOfTheSchema()
        {
            var tables = SchemaLookupRealSchema.Joined.Relations.Where(SchemaPageBuilder.IsRendered).ToList();

            tables.Should().HaveCount(415);

            foreach (var (relation, poco, _, deniedToDynamicSql) in tables)
            {
                var text = SchemaLookupRealSchema.Index.Table(relation.Name);
                var lines = text.Split('\n').ToList();

                lines[0].Should().Be($"TABLE {SqlSyntax.Identifier(relation.Name)}");
                text.Should().Contain($"columns ({relation.Columns.Length}), in table order:", relation.Name);

                var position = 0;

                foreach (var column in relation.Columns)
                {
                    position++;

                    var expected = $"  {position}. {ColumnSqlRenderer.Definition(relation, column)}" +
                                   (column.Comment == null
                                       ? string.Empty
                                       : " -- " + column.Comment.Replace("\r\n", " ", StringComparison.Ordinal)
                                           .Replace('\n', ' ').Replace('\r', ' '));

                    lines.Should().Contain(expected, $"{relation.Name}.{column.Name}");
                }

                foreach (var constraint in relation.Constraints)
                {
                    lines.Should().Contain("  " + ConstraintSqlRenderer.Definition(relation, constraint),
                        relation.Name);
                }

                foreach (var index in relation.Indexes.Where(i => i.BackingConstraint == null))
                {
                    lines.Should().Contain("  " + IndexSqlRenderer.Statement(relation, index), relation.Name);
                }

                text.Should().Contain(
                    deniedToDynamicSql ? "DENIED to dynamic SQL" : "dynamic SQL: not on the protected list",
                    relation.Name);

                text.Should().Contain($"area: {SchemaAreas.For(relation.Name).Title}", relation.Name);
                text.Should().Contain(
                    "page: " + PagePath.Table(SchemaAreas.For(relation.Name).Directory, relation.Name),
                    relation.Name);

                text.Should().Contain(poco == null ? "class: none" : $"class: {poco.Namespace}.{poco.TypeName}",
                    relation.Name);

                if (relation.Comment != null)
                {
                    text.Should().Contain("comment: ", relation.Name);
                }
            }
        }

        [Fact]
        public void TheDocumentedExampleCarriesExactTypesDefaultsAndTheKeysOfCaseWorkflow()
        {
            var text = SchemaLookupRealSchema.Index.Table("CaseWorkflow");

            text.Should().Contain("  1. \"Id\" integer GENERATED ALWAYS AS IDENTITY NOT NULL");
            text.Should().Contain("\"TypologySeverityId\" smallint DEFAULT (3) NOT NULL -- ");
            text.Should().Contain("\"RiskImpactWeights\" character varying(200) -- ");
            text.Should().Contain("  CONSTRAINT \"PK_CaseWorkflow\" PRIMARY KEY (\"Id\")");
            text.Should().Contain("area: Case Workflows");
            text.Should().Contain("class: Jube.Data.Poco.CaseWorkflow (Jube.Data/Poco/CaseWorkflow.cs)");
            text.Should().Contain("page: docs/Schema/CaseWorkflows/CaseWorkflow.md");
        }

        [Fact]
        public void APartitionedTableListsItsPartitionsAndAPartitionNamesItsParentAndBound()
        {
            var parent = SchemaLookupRealSchema.Index.Table("CacheSetHash");
            var child = SchemaLookupRealSchema.Index.Table("CacheSetHash_2");

            parent.Should().Contain("partitioned by: HASH (\"Key\")")
                .And.Contain("partition \"CacheSetHash_0\" FOR VALUES WITH (MODULUS 4, REMAINDER 0)")
                .And.Contain("partition \"CacheSetHash_3\" FOR VALUES WITH (MODULUS 4, REMAINDER 3)");

            child.Should().Contain("kind: partition")
                .And.Contain("partition of: \"CacheSetHash\" FOR VALUES WITH (MODULUS 4, REMAINDER 2)");
        }

        [Fact]
        public void ADeniedTableIsAnsweredAsDeniedWithItsColumnsStillGiven()
        {
            var text = SchemaLookupRealSchema.Index.Table("TenantRegistry");

            text.Should().Contain("dynamic SQL: DENIED to dynamic SQL").And.Contain("columns (");
        }

        [Fact]
        public void TheCallersAccessNoteReplacesTheGenericLineForATableNotOnTheProtectedList()
        {
            SchemaLookupRealSchema.Index.Table("Case", _ => "you may query it with RunSqlQuery").Should()
                .Contain("dynamic SQL: you may query it with RunSqlQuery");

            SchemaLookupRealSchema.Index.Table("TenantRegistry", _ => "you may query it with RunSqlQuery").Should()
                .NotContain("you may query it");
        }

        [Fact]
        public void EveryTableTheDescriptionHoldsIsAnsweredIncludingPartitionChildren()
        {
            SchemaLookupRealSchema.Index.TableNames.Should().HaveCount(420);

            foreach (var name in SchemaLookupRealSchema.Index.TableNames)
            {
                SchemaLookupRealSchema.Index.Table(name).Should().StartWith($"TABLE {SqlSyntax.Identifier(name)}");
            }
        }

        [Fact]
        public void ADeniedFlagIsExactlyTheValidatorsOwnAnswerForEveryTable()
        {
            foreach (var joined in SchemaLookupRealSchema.Index.Tables)
            {
                SchemaLookupRealSchema.Index.Denied.Contains(joined.Relation.Name).Should()
                    .Be(Data.Reporting.PostgresSqlValidator.IsDeniedRelation(joined.Relation.Name),
                        joined.Relation.Name);
            }

            SchemaLookupRealSchema.Index.Denied.Should().HaveCount(219);
        }
    }
}