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
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Schema.Diagrams;
using Jube.Schema.Relationships.Models;
using Jube.Schema.Rendering;
using Xunit;

namespace Jube.Test.Schema.Diagrams
{
    [Trait("Category", "Unit")]
    public sealed class ErdRealSchemaTests
    {
        private const int MaximumChunkCharacters = 3500;

        private readonly RealErdModel model = RealErdModel.For();

        [Fact]
        public void TheRelationshipsOfTheRealSchemaByOriginAndByDirectionArePinned()
        {
            model.Analysis.Count(RelationshipOrigin.Declared).Should().Be(314);
            model.Analysis.Count(RelationshipOrigin.MappedInCode).Should().Be(45);
            model.Analysis.Count(RelationshipOrigin.ByName).Should().Be(224);
            model.Analysis.DirectionUnknown.Should().Be(42);
            model.Analysis.NameInference.Inferred.Should().Be(224);
            model.Analysis.NameInference.ParentKeyUnsuitable.Should().Be(2);
            model.Analysis.NameInference.Ambiguous.Should().Be(0);
        }

        [Fact]
        public void NoRelationshipIsListedTwiceAndEveryOneJoinsTwoTablesThatHaveAPage()
        {
            var keys = model.Analysis.Relationships.Select(r => r.Key).ToList();

            keys.Should().OnlyHaveUniqueItems();
            model.Analysis.Relationships.All(r => model.Graph.Tables.ContainsKey(r.ChildTable) &&
                                                  model.Graph.Tables.ContainsKey(r.ParentTable)).Should().BeTrue();
        }

        [Fact]
        public void EveryRelationshipInTheCatalogueAppearsAsAnExactJoinLineOnBothTablesPages()
        {
            var missing = (from relationship in model.Graph.Relationships
                let line = JoinLines.Render(relationship, model.Graph.Denied)
                from table in new[] { relationship.ChildTable, relationship.ParentTable }.Distinct()
                where !model.RelationshipsSection(table).Contains(line, StringComparison.Ordinal)
                select $"{table}: {line}").ToList();

            missing.Should().BeEmpty();
        }

        [Fact]
        public void EveryMermaidBlockOnEveryPageIsWellFormedAndNamesOnlyEntitiesThatStandForATableOrAnArea()
        {
            var tableIds = model.Graph.Tables.Keys.Select(model.Graph.Names.Id).ToHashSet(StringComparer.Ordinal);

            var areaIds = SchemaAreas.WithOther.Select(a => MermaidIdentifiers.Entity(a.Directory))
                .ToHashSet(StringComparer.Ordinal);

            var problems = new List<string>();
            var blocks = 0;

            foreach (var page in model.Pages)
            {
                var allowed = page.Path == PagePath.Overview ? areaIds : tableIds;

                foreach (var block in MermaidStrictCheck.Blocks(page.Content))
                {
                    blocks++;

                    problems.AddRange(MermaidStrictCheck.Problems(block).Select(p => $"{page.Path}: {p}"));

                    problems.AddRange(Regex.Matches(block, "(?m)^    ([A-Za-z_][A-Za-z0-9_]*)(?:\\[|\\s|$)",
                            RegexOptions.None,
                            TimeSpan.FromSeconds(5))
                        .Select(m => m.Groups[1].Value).Where(id => !allowed.Contains(id))
                        .Select(id => $"{page.Path}: entity {id} stands for no table or area"));
                }
            }

            problems.Should().BeEmpty();
            blocks.Should().Be(371);
        }

        [Fact]
        public void TheNeighbourhoodOfEveryTableHoldsExactlyItsDirectRelationsAndNeverMoreThanTheCapOfNeighbours()
        {
            var atCap = new List<string>();

            foreach (var table in model.Graph.Tables.Keys)
            {
                var hood = TableNeighbourhoods.For(table, model.Graph);
                var touching = model.Graph.Touching(table).ToList();

                hood.Drawn.Length.Should().BeLessThanOrEqualTo(TableNeighbourhoods.Cap, table);
                hood.Links.All(l => l.ChildTable == table || l.ParentTable == table).Should().BeTrue(table);
                hood.Links.Should().BeSubsetOf(touching, table);

                var expected = touching.Where(l => l.ChildTable == l.ParentTable ||
                                                   hood.Drawn.Contains(RelationshipGraph.Other(l, table))).ToList();

                hood.Links.Should().BeEquivalentTo(expected, table);

                var related = touching.Where(l => l.ChildTable != l.ParentTable)
                    .Select(l => RelationshipGraph.Other(l, table)).Distinct().Count();

                hood.Related.Should().Be(related, table);

                if (hood.Omitted > 0)
                {
                    atCap.Add(table);
                }
            }

            atCap.Count.Should().Be(14);
            atCap.Should().Contain(["TenantRegistry", "EntityAnalysisModel"]);
        }

        [Fact]
        public void EveryTableThatHitsTheCapSaysHowManyRelatedTablesTheDiagramLeavesOutAndPointsToTheJoinLists()
        {
            foreach (var table in model.Graph.Tables.Keys)
            {
                var hood = TableNeighbourhoods.For(table, model.Graph);
                var section = model.RelationshipsSection(table);

                if (hood.Omitted > 0)
                {
                    section.Should().Contain($"shows it with {TableNeighbourhoods.Cap} of the {hood.Related} tables");
                    section.Should().Contain($"does not draw the other {hood.Omitted} related table");
                }
                else
                {
                    section.Should().NotContain("does not draw the other");
                }
            }
        }

        [Fact]
        public void ARelationshipsSectionOfOrdinarySizeStaysWithinOneChunk()
        {
            var tooLarge = model.Graph.Tables.Keys
                .Where(t => model.Graph.Touching(t).Count() <= 6)
                .Where(t => model.RelationshipsSection(t).Length > MaximumChunkCharacters)
                .ToList();

            tooLarge.Should().BeEmpty();
        }

        [Fact]
        public void EveryJoinThatReachesATableDeniedToDynamicSqlSaysSoOnBothPagesAndEveryDiagramWithThatTableMarksIt()
        {
            model.Graph.Denied.Should().NotBeEmpty();

            var problems = new List<string>();

            foreach (var relationship in model.Graph.Relationships)
            {
                var denied = new[] { relationship.ChildTable, relationship.ParentTable }
                    .Where(model.Graph.Denied.Contains)
                    .ToList();

                if (denied.Count == 0)
                {
                    continue;
                }

                foreach (var table in new[] { relationship.ChildTable, relationship.ParentTable }.Distinct())
                {
                    var section = model.RelationshipsSection(table);

                    foreach (var name in denied)
                    {
                        if (!section.Contains($"\"{name}\" not readable by dynamic SQL", StringComparison.Ordinal))
                        {
                            problems.Add($"{table}: the join to {name} is not marked");
                        }

                        if (!section.Contains($"\"{name} (not readable by dynamic SQL)\"", StringComparison.Ordinal) &&
                            TableNeighbourhoods.For(table, model.Graph).Drawn.Append(table).Contains(name))
                        {
                            problems.Add($"{table}: the diagram does not mark {name}");
                        }
                    }
                }
            }

            problems.Should().BeEmpty();
        }

        [Fact]
        public void TheOverviewDiagramAggregatesExactlyTheJoinsThatCrossAreasAndAgreesWithTheListOnTheSamePage()
        {
            var areaOf = model.Graph.Tables.Keys.ToDictionary(t => t, t => SchemaAreas.For(t).Title);

            var expected = model.Graph.Relationships.Where(r => areaOf[r.ChildTable] != areaOf[r.ParentTable])
                .GroupBy(r => (areaOf[r.ChildTable], areaOf[r.ParentTable]))
                .ToDictionary(g => g.Key, g => g.Count());

            var diagram = MermaidStrictCheck.Blocks(model.Overview).Single();

            var drawn = Regex.Matches(diagram, "^    (\\w+) \\S+ (\\w+) : \"(\\d+) joins? from", RegexOptions.Multiline,
                    TimeSpan.FromSeconds(5))
                .Sum(m => int.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture));

            drawn.Should().Be(expected.Values.Sum());

            Regex.Count(diagram, "^    \\w+ \\S+ \\w+ : ", RegexOptions.Multiline, TimeSpan.FromSeconds(5))
                .Should().Be(expected.Count);

            foreach (var ((child, parent), count) in expected)
            {
                model.Overview.Should().Contain($"{child} to {parent}: {count}");
            }
        }

        [Fact]
        public void EveryAreaDiagramDrawsTheJoinsWithinTheAreaAndTheLeavingJoinsUpToItsCapWhileItsListHoldsAll()
        {
            foreach (var area in SchemaAreas.WithOther.Where(a =>
                         model.Graph.Tables.Keys.Any(t => SchemaAreas.For(t) == a)))
            {
                var members = model.Graph.Tables.Keys.Where(t => SchemaAreas.For(t) == area).ToHashSet();

                var touching = model.Graph.Relationships
                    .Where(r => members.Contains(r.ChildTable) || members.Contains(r.ParentTable))
                    .ToList();

                var leaving = touching.Count(r => !members.Contains(r.ChildTable) || !members.Contains(r.ParentTable));
                var page = model.AreaPage(area);
                var diagram = MermaidStrictCheck.Blocks(page).Single();

                var links = diagram.Split('\n').Count(l => Regex.IsMatch(l, "^    \\w+ \\S+ \\w+ : \"",
                    RegexOptions.None,
                    TimeSpan.FromSeconds(1)));

                links.Should().Be(touching.Count - leaving + Math.Min(leaving, AreaDiagramRenderer.LeavingCap),
                    area.Title);

                touching.Select(r => JoinLines.Render(r, model.Graph.Denied))
                    .Where(line => !page.Contains(line, StringComparison.Ordinal)).Should().BeEmpty(area.Title);
            }
        }

        [Fact]
        public void TheRelationshipPartOfThePagesIsTheSameEveryTimeTheyAreBuilt()
        {
            var again = SchemaPageBuilder.Build(model.Joined);

            again.Select(p => (p.Path, p.Content)).Should().Equal(model.Pages.Select(p => (p.Path, p.Content)));
        }

        [Fact]
        public void TheOverviewExplainsTheByNameLabelAndNoPageStillCarriesAnUnfilledDiagramMarker()
        {
            model.Pages.Where(p => p.Content.Contains("schema-erd:", StringComparison.Ordinal)).Should().BeEmpty();
            model.Overview.Should().Contain("by name");
        }
    }
}