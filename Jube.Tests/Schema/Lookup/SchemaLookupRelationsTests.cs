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
using FluentAssertions;
using Jube.Schema.Diagrams;
using Jube.Schema.Rendering;
using Xunit;

namespace Jube.Test.Schema.Lookup
{
    [Trait("Category", "Unit")]
    public sealed class SchemaLookupRelationsTests
    {
        public static IEnumerable<object[]> HubTables()
        {
            return new[]
            {
                ("TenantRegistry", 102), ("Import", 94), ("EntityAnalysisModel", 77), ("Case", 30),
                ("CaseWorkflow", 22),
                ("RoleRegistry", 17), ("AskJoobyConversation", 16), ("AskJoobyRun", 15), ("VisualisationRegistry", 11),
                ("ExhaustiveSearchInstanceVariable", 12), ("AskJoobyAnalyticsInstance", 11),
                ("ExhaustiveSearchInstanceTrialInstance", 9), ("ExhaustiveSearchInstance", 9),
                ("AdvancedAnalyticsTrainingRun", 9)
            }.Select(t => new object[] { t.Item1, t.Item2 });
        }

        private static List<string> JoinLinesOf(string text)
        {
            return [.. text.Split('\n').Where(l => l.StartsWith('"'))];
        }

        [Theory]
        [MemberData(nameof(HubTables))]
        public void ARelationsAnswerForAHubTableIsExactlyTheCataloguesSetForThatTableWithNoneLeftOut(string table,
            int count)
        {
            var expected = SchemaLookupRealSchema.Catalogue
                .Where(r => r.ChildTable == table || r.ParentTable == table)
                .Select(r => JoinLines.Render(r, SchemaLookupRealSchema.Index.Denied)).ToList();

            var actual = JoinLinesOf(SchemaLookupRealSchema.Index.Relations(table));

            expected.Should().HaveCount(count);
            actual.Should().HaveCount(count);
            actual.Should().BeEquivalentTo(expected);
            actual.Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void EveryRelationshipOfTheCatalogueIsReturnedFromBothOfItsTables()
        {
            SchemaLookupRealSchema.Catalogue.Should().HaveCount(583);

            foreach (var relationship in SchemaLookupRealSchema.Catalogue)
            {
                var line = JoinLines.Render(relationship, SchemaLookupRealSchema.Index.Denied);

                JoinLinesOf(SchemaLookupRealSchema.Index.Relations(relationship.ChildTable)).Should().Contain(line);
                JoinLinesOf(SchemaLookupRealSchema.Index.Relations(relationship.ParentTable)).Should().Contain(line);
            }
        }

        [Fact]
        public void TheHeaderCountsTheJoinsByHowEachIsKnownAndTheTotalAgreesWithTheLines()
        {
            var text = SchemaLookupRealSchema.Index.Relations("TenantRegistry");

            text.Should()
                .StartWith("JOINS of \"TenantRegistry\": 102 in all (38 declared, 1 mapped in code, 63 by name)");
            JoinLinesOf(text).Count(l => l.Contains("(declared", System.StringComparison.Ordinal)).Should().Be(38);
            JoinLinesOf(text).Count(l => l.Contains("(mapped in code", System.StringComparison.Ordinal)).Should().Be(1);
            JoinLinesOf(text).Count(l => l.Contains("(by name", System.StringComparison.Ordinal)).Should().Be(63);
        }

        [Fact]
        public void TheLinesAreOrderedDeclaredThenMappedThenByNameAndThenByTheOtherTable()
        {
            var lines = JoinLinesOf(SchemaLookupRealSchema.Index.Relations("TenantRegistry"));
            var rank = lines.Select(l => l.Contains("(declared", System.StringComparison.Ordinal) ? 1
                : l.Contains("(mapped in code", System.StringComparison.Ordinal) ? 2 : 3).ToList();

            rank.Should().BeInAscendingOrder();
            lines[0].Should()
                .Be(
                    "\"ActivationWatcher\".\"TenantRegistryId\" = \"TenantRegistry\".\"Id\" (declared, many to zero or one, \"TenantRegistry\" not readable by dynamic SQL)");
        }

        [Fact]
        public void ADeniedTableIsAnsweredAsDeniedAndNeverHidden()
        {
            var text = SchemaLookupRealSchema.Index.Relations("TenantRegistry");

            text.Should().Contain("DENIED to dynamic SQL");
            text.Should().NotContain("not on the protected list");
            JoinLinesOf(text).Should().OnlyContain(l => l.Contains("\"TenantRegistry\" not readable by dynamic SQL",
                System.StringComparison.Ordinal));
        }

        [Fact]
        public void ATableThatDynamicSqlMayReadIsNotMarkedAndShowsTheCallersAccessNoteWhenOneIsGiven()
        {
            var plain = SchemaLookupRealSchema.Index.Relations("Case");
            var noted = SchemaLookupRealSchema.Index.Relations("Case", _ => "a note from the caller");

            plain.Should().NotContain("DENIED").And.Contain("dynamic SQL: not on the protected list");
            noted.Should().Contain("dynamic SQL: a note from the caller");
        }

        [Fact]
        public void ATableWithTwoJoinsToTheSameTableReturnsBothAndASelfJoinIsReturnedOnce()
        {
            var edge = JoinLinesOf(SchemaLookupRealSchema.Index.Relations("GraphEdge"))
                .Where(l => l.Contains("\"GraphNode\"", System.StringComparison.Ordinal)).ToList();

            edge.Should().HaveCount(2);

            var run = JoinLinesOf(SchemaLookupRealSchema.Index.Relations("AskJoobyRun"))
                .Where(l => l.StartsWith("\"AskJoobyRun\".", System.StringComparison.Ordinal) &&
                            l.Contains("= \"AskJoobyRun\".", System.StringComparison.Ordinal)).ToList();

            run.Should().ContainSingle();
        }

        [Fact]
        public void ATableWithNoJoinsSaysSoPlainlyAndAPartitionPointsAtItsParent()
        {
            SchemaLookupRealSchema.Index.Relations("CacheSetHash").Should().Contain("No join of any kind");
            SchemaLookupRealSchema.Index.Relations("CacheSetHash_0").Should()
                .Contain("is a partition of \"CacheSetHash\"");
        }

        [Fact]
        public void TheAnswerIsIdenticalOnEveryCall()
        {
            SchemaLookupRealSchema.Index.Relations("EntityAnalysisModel").Should()
                .Be(SchemaLookupRealSchema.Index.Relations("EntityAnalysisModel"));
        }

        [Fact]
        public void EveryJoinLineIsAConditionOfExistingColumns()
        {
            var columns = SchemaLookupRealSchema.Joined.Relations.ToDictionary(r => r.Relation.Name,
                r => r.Relation.Columns.Select(c => c.Name).ToHashSet(System.StringComparer.Ordinal));

            foreach (var relationship in SchemaLookupRealSchema.Catalogue)
            {
                relationship.ChildColumns.Should().OnlyContain(c => columns[relationship.ChildTable].Contains(c),
                    relationship.JoinLine);

                relationship.ParentColumns.Should().OnlyContain(c => columns[relationship.ParentTable].Contains(c),
                    relationship.JoinLine);

                relationship.JoinLine.Should().Contain(SqlSyntax.Identifier(relationship.ChildTable));
            }
        }
    }
}