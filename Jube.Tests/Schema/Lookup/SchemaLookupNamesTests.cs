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
using Xunit;

namespace Jube.Test.Schema.Lookup
{
    [Trait("Category", "Unit")]
    public sealed class SchemaLookupNamesTests
    {
        [Fact]
        public void AnExactNameIsMatchedFirstAndSaysNothingAboutCase()
        {
            var match = SchemaLookupRealSchema.Index.Find("EntityAnalysisModel");

            match.Table!.Relation.Name.Should().Be("EntityAnalysisModel");
            match.MatchedIgnoringCase.Should().BeFalse();
            SchemaLookupRealSchema.Index.Table("EntityAnalysisModel").Should().NotContain("ignoring case");
        }

        [Fact]
        public void ADifferentCaseIsMatchedAndTheAnswerSaysWhichExactNameToUse()
        {
            var text = SchemaLookupRealSchema.Index.Table("entityanalysismodel");

            text.Should()
                .StartWith(
                    "TABLE \"EntityAnalysisModel\" (matched \"entityanalysismodel\" ignoring case; use this exact name)");
        }

        [Fact]
        public void AQuotedNameIsAcceptedBecauseThatIsHowSqlWritesIt()
        {
            SchemaLookupRealSchema.Index.Find("\"Case\"").Table!.Relation.Name.Should().Be("Case");
        }

        [Fact]
        public void ANearMissIsAnsweredWithTheNearestNamesAndNothingIsGuessed()
        {
            var text = SchemaLookupRealSchema.Index.Table("EntityAnalysisModle");

            text.Should().StartWith("No such table: \"EntityAnalysisModle\". Did you mean ").And
                .Contain("\"EntityAnalysisModel\"")
                .And.Contain("Nothing was guessed");

            SchemaLookupRealSchema.Index.Find("EntityAnalysisModle").Suggestions[0].Should().Be("EntityAnalysisModel");
        }

        [Fact]
        public void APartOfANameSuggestsTheTablesThatContainItShortestFirst()
        {
            var suggestions = SchemaLookupRealSchema.Index.Find("CaseWorkflowDisp").Suggestions;

            suggestions.Should().HaveCount(5);
            suggestions[0].Should().Be("CaseWorkflowDisplay");

            var containing = suggestions.TakeWhile(s => s.Contains("CaseWorkflowDisp", System.StringComparison.Ordinal))
                .ToList();

            containing.Should().HaveCountGreaterThan(1);
            suggestions.Skip(containing.Count).Should()
                .OnlyContain(s => !s.Contains("CaseWorkflowDisp", System.StringComparison.Ordinal));
            containing.Select(s => s.Length).Should().BeInAscendingOrder();
        }

        [Fact]
        public void ANameLikeNothingSaysSoWithoutInventingSuggestions()
        {
            var match = SchemaLookupRealSchema.Index.Find("zzzzqqqqxxxx");

            match.Table.Should().BeNull();
            match.Suggestions.Should().BeEmpty();
            SchemaLookupRealSchema.Index.Table("zzzzqqqqxxxx").Should().Contain("No table has a similar name");
        }

        [Fact]
        public void SuggestionsAreDeterministicAndAtMostFive()
        {
            SchemaNameMatcher.Suggest("Cas", SchemaLookupRealSchema.Index.TableNames).Should()
                .Equal(SchemaNameMatcher.Suggest("Cas", SchemaLookupRealSchema.Index.TableNames.Reverse()));

            SchemaNameMatcher.Suggest("Cas", SchemaLookupRealSchema.Index.TableNames).Length.Should()
                .BeLessThanOrEqualTo(5);
        }

        [Fact]
        public void TheEditDistanceIsTheUsualOneAndIgnoresCase()
        {
            SchemaNameMatcher.Distance("kitten", "sitting").Should().Be(3);
            SchemaNameMatcher.Distance("Case", "case").Should().Be(0);
            SchemaNameMatcher.Distance(string.Empty, "abc").Should().Be(3);
        }

        [Fact]
        public void TwoTablesThatDifferOnlyByCaseAreAmbiguousWhenAskedForInTheWrongCase()
        {
            var tables =
                new[] { "Thing", "THING" }.ToDictionary(t => t, _ => SchemaLookupRealSchema.Index.Tables.First());

            SchemaNameMatcher.Match("thing", tables).Ambiguous.Should().BeTrue();
            SchemaNameMatcher.Match("Thing", tables).Table.Should().NotBeNull();
        }
    }
}