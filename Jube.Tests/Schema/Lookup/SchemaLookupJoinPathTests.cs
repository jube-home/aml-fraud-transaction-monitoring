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
using Jube.Schema.Lookup;
using Jube.Schema.Lookup.Models;
using Jube.Schema.Relationships.Models;
using Jube.Test.Schema.Rendering;
using Xunit;

namespace Jube.Test.Schema.Lookup
{
    [Trait("Category", "Unit")]
    public sealed class SchemaLookupJoinPathTests
    {
        private static SchemaLookupIndex Synthetic(params SchemaRelationship[] relationships)
        {
            var tables = new[] { "A", "B", "C", "D", "E", "F", "G", "H", "I", "Island" }
                .Select(t => $"CREATE TABLE \"{t}\" (\"Id\" integer PRIMARY KEY, \"ParentId\" integer)").ToArray();

            return new SchemaLookupIndex(SyntheticPages.Joined(tables), [.. relationships]);
        }

        private static SchemaRelationship Join(string child, string parent, RelationshipOrigin origin)
        {
            return new SchemaRelationship(child, ["ParentId"], parent, ["Id"], origin);
        }

        private static string Chain(SchemaJoinPathResult result)
        {
            return string.Join(">", new[] { result.Steps[0].FromTable }.Concat(result.Steps.Select(s => s.ToTable)));
        }

        [Fact]
        public void AdjacentTablesAreOneStepWithTheExactJoinLine()
        {
            var result = SchemaLookupRealSchema.Index.JoinPath("Case", "CaseWorkflow");

            result.Outcome.Should().Be(SchemaJoinPathOutcome.Found);
            result.Steps.Should().ContainSingle();
            result.Steps[0].Join.JoinLine.Should().Be("\"CaseWorkflow\".\"Guid\" = \"Case\".\"CaseWorkflowGuid\"");
            result.Steps[0].Join.Origin.Should().Be(RelationshipOrigin.MappedInCode);
        }

        [Fact]
        public void TwoStepsApartIsTheHandCheckedChain()
        {
            var result = SchemaLookupRealSchema.Index.JoinPath("Case", "EntityAnalysisModel");

            Chain(result).Should().Be("Case>CaseWorkflow>EntityAnalysisModel");
            result.Steps[1].Join.JoinLine.Should()
                .Be("\"CaseWorkflow\".\"EntityAnalysisModelId\" = \"EntityAnalysisModel\".\"Id\"");
        }

        [Fact]
        public void ThreeStepsApartIsTheHandCheckedChainAndTheTextCarriesEveryExactLine()
        {
            var result = SchemaLookupRealSchema.Index.JoinPath("CaseNote", "EntityAnalysisModel");

            Chain(result).Should().Be("CaseNote>Case>CaseWorkflow>EntityAnalysisModel");
            result.Steps.Select(s => s.Join.JoinLine).Should().Equal(
                "\"CaseNote\".\"CaseId\" = \"Case\".\"Id\"",
                "\"CaseWorkflow\".\"Guid\" = \"Case\".\"CaseWorkflowGuid\"",
                "\"CaseWorkflow\".\"EntityAnalysisModelId\" = \"EntityAnalysisModel\".\"Id\"");

            var text = SchemaLookupRealSchema.Index.JoinPathText("CaseNote", "EntityAnalysisModel");

            text.Should().Contain("3 steps").And
                .Contain("chain: \"CaseNote\" -> \"Case\" -> \"CaseWorkflow\" -> \"EntityAnalysisModel\"")
                .And.Contain("1. \"CaseNote\".\"CaseId\" = \"Case\".\"Id\" (declared")
                .And.Contain("alternatives: 1 other chain of the same length exists");
        }

        [Fact]
        public void ThePathIsTheSameInBothDirectionsReversed()
        {
            var forward = SchemaLookupRealSchema.Index.JoinPath("CaseNote", "EntityAnalysisModel");
            var backward = SchemaLookupRealSchema.Index.JoinPath("EntityAnalysisModel", "CaseNote");

            Chain(backward).Should().Be(string.Join(">", Chain(forward).Split('>').Reverse()));
        }

        [Fact]
        public void ATableToItselfIsZeroStepsAndNotAnError()
        {
            var result = SchemaLookupRealSchema.Index.JoinPath("Case", "Case");

            result.Outcome.Should().Be(SchemaJoinPathOutcome.SameTable);
            result.Steps.Should().BeEmpty();
            SchemaLookupRealSchema.Index.JoinPathText("Case", "Case").Should().Contain("0 steps");
        }

        [Fact]
        public void TablesWithNoChainWithinTheLimitAreSaidToHaveNoPath()
        {
            var result = SchemaLookupRealSchema.Index.JoinPath("Case", "WafAttack");

            result.Outcome.Should().Be(SchemaJoinPathOutcome.NoPath);
            SchemaLookupRealSchema.Index.JoinPathText("Case", "WafAttack").Should().Contain(": no path.")
                .And.Contain("6 joins or fewer");
        }

        [Fact]
        public void APathThroughATableDynamicSqlMayNotReadSaysSoOnTheStepAndInAWarning()
        {
            var text = SchemaLookupRealSchema.Index.JoinPathText("Archive", "AskJoobyConversation");

            text.Should()
                .Contain(
                    "chain: \"Archive\" -> \"EntityAnalysisModel\" -> \"TenantRegistry\" -> \"AskJoobyConversation\"")
                .And.Contain("\"TenantRegistry\" not readable by dynamic SQL")
                .And.Contain("WARNING: the path passes through \"TenantRegistry\"");
        }

        [Fact]
        public void APathNotThroughADeniedTableCarriesNoWarning()
        {
            SchemaLookupRealSchema.Index.JoinPathText("Case", "EntityAnalysisModel").Should().NotContain("WARNING");
        }

        [Fact]
        public void WhenLengthsTieTheDeclaredRouteIsPreferredToTheMappedRouteAndToTheByNameRoute()
        {
            var index = Synthetic(
                Join("A", "B", RelationshipOrigin.ByName), Join("B", "D", RelationshipOrigin.ByName),
                Join("A", "C", RelationshipOrigin.MappedInCode), Join("C", "D", RelationshipOrigin.Declared),
                Join("A", "E", RelationshipOrigin.Declared), Join("E", "D", RelationshipOrigin.Declared));

            var result = index.JoinPath("A", "D");

            Chain(result).Should().Be("A>E>D");
            result.AlternativeCount.Should().Be(2);
            result.AlternativeChains.Select(c => string.Join(">", c)).Should().Equal("A>C>D", "A>B>D");
        }

        [Fact]
        public void AShorterByNameRouteBeatsALongerDeclaredRoute()
        {
            var index = Synthetic(
                Join("A", "D", RelationshipOrigin.ByName),
                Join("A", "B", RelationshipOrigin.Declared), Join("B", "C", RelationshipOrigin.Declared),
                Join("C", "D", RelationshipOrigin.Declared));

            Chain(index.JoinPath("A", "D")).Should().Be("A>D");
        }

        [Fact]
        public void EqualCostRoutesAreBrokenByTableNameSoTheAnswerIsIdenticalEveryTime()
        {
            var relationships = new[]
            {
                Join("A", "C", RelationshipOrigin.Declared), Join("C", "D", RelationshipOrigin.Declared),
                Join("A", "B", RelationshipOrigin.Declared), Join("B", "D", RelationshipOrigin.Declared)
            };

            Chain(Synthetic(relationships).JoinPath("A", "D")).Should().Be("A>B>D");
            Chain(Synthetic([.. relationships.Reverse()]).JoinPath("A", "D")).Should().Be("A>B>D");
        }

        [Fact]
        public void TwoJoinsBetweenTheSameTablesGiveTheStrongerAndNameTheOther()
        {
            var index = Synthetic(
                new SchemaRelationship("A", ["ParentId"], "B", ["Id"], RelationshipOrigin.ByName),
                new SchemaRelationship("A", ["Id"], "B", ["ParentId"], RelationshipOrigin.Declared));

            var result = index.JoinPath("A", "B");

            result.Steps[0].Join.Origin.Should().Be(RelationshipOrigin.Declared);
            result.Steps[0].OtherJoinsBetweenTheSameTables.Should().ContainSingle();
            index.JoinPathText("A", "B").Should().Contain("also joins these two");
        }

        [Fact]
        public void TheLongestPathIsSixStepsAndASeventhIsNoPath()
        {
            var index = Synthetic(
                Join("A", "B", RelationshipOrigin.Declared), Join("B", "C", RelationshipOrigin.Declared),
                Join("C", "D", RelationshipOrigin.Declared), Join("D", "E", RelationshipOrigin.Declared),
                Join("E", "F", RelationshipOrigin.Declared), Join("F", "G", RelationshipOrigin.Declared),
                Join("G", "H", RelationshipOrigin.Declared));

            index.JoinPath("A", "G").Steps.Should().HaveCount(6);
            index.JoinPath("A", "H").Outcome.Should().Be(SchemaJoinPathOutcome.NoPath);
        }

        [Fact]
        public void ATableWithNoJoinsAtAllHasNoPathToAnything()
        {
            var index = Synthetic(Join("A", "B", RelationshipOrigin.Declared));

            index.JoinPath("A", "Island").Outcome.Should().Be(SchemaJoinPathOutcome.NoPath);
            index.JoinPath("Island", "Island").Outcome.Should().Be(SchemaJoinPathOutcome.SameTable);
        }

        [Fact]
        public void AnUnknownEndIsReportedWithSuggestionsAndIsNeverGuessed()
        {
            var text = SchemaLookupRealSchema.Index.JoinPathText("Case", "Cases");

            text.Should().StartWith("to: No such table: \"Cases\"").And.Contain("Nothing was guessed");
            SchemaLookupRealSchema.Index.JoinPath("Case", "Cases").Outcome.Should()
                .Be(SchemaJoinPathOutcome.UnknownTable);
        }

        [Fact]
        public void ACaseInsensitiveNameIsMatchedAndTheExactNameIsUsedInTheAnswer()
        {
            var result = SchemaLookupRealSchema.Index.JoinPath("case", "caseworkflow");

            result.Outcome.Should().Be(SchemaJoinPathOutcome.Found);
            Chain(result).Should().Be("Case>CaseWorkflow");
        }

        [Fact]
        public void EveryRelationshipOfTheCatalogueIsItselfAOneStepPathInEitherDirectionUnlessAStrongerJoinExists()
        {
            foreach (var relationship in SchemaLookupRealSchema.Catalogue.Where(r => r.ChildTable != r.ParentTable))
            {
                var path = SchemaLookupRealSchema.Index.JoinPath(relationship.ChildTable, relationship.ParentTable);

                path.Steps.Should().ContainSingle(relationship.JoinLine);

                var all = path.Steps[0].OtherJoinsBetweenTheSameTables.Add(path.Steps[0].Join);

                all.Select(r => r.Key).Should().Contain(relationship.Key);
            }
        }

        [Fact]
        public void ASelfJoinIsNeverUsedAsAStepOfAPath()
        {
            SchemaLookupRealSchema.Index.JoinPath("AskJoobyRun", "AskJoobyConversation").Steps
                .Should().OnlyContain(s => s.FromTable != s.ToTable);
        }

        [Fact]
        public void AnEmptyOrMissingNameIsNoSuchTable()
        {
            SchemaLookupRealSchema.Index.Table(null).Should().StartWith("No such table: \"\"");
            SchemaLookupRealSchema.Index.Relations("  ").Should().StartWith("No such table");
        }
    }
}