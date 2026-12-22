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
using Jube.Schema.Reading;
using Jube.Schema.Rendering;
using Jube.Schema.Rendering.Models;
using Xunit;

namespace Jube.Test.Schema.Diagrams
{
    [Trait("Category", "Unit")]
    public sealed class DiagramRenderingTests
    {
        private const string Widget = """CREATE TABLE "Widget" ("Id" integer PRIMARY KEY, "Name" text)""";

        private const string Part =
            """CREATE TABLE "Part" ("Id" integer PRIMARY KEY, "WidgetId" integer NOT NULL REFERENCES "Widget" ("Id"))""";

        private static string[] HubAndSpokes(int spokes, bool declared = true)
        {
            var sql = new List<string> { """CREATE TABLE "Hub" ("Id" integer PRIMARY KEY)""" };

            for (var i = 1; i <= spokes; i++)
            {
                sql.Add(declared
                    ? $"CREATE TABLE \"Spoke{i:00}\" (\"Id\" integer PRIMARY KEY, \"HubId\" integer REFERENCES \"Hub\" (\"Id\"))"
                    : $"CREATE TABLE \"Spoke{i:00}\" (\"Id\" integer PRIMARY KEY, \"HubId\" integer)");
            }

            return [.. sql];
        }

        private static string Page(IEnumerable<GeneratedPage> pages, string table)
        {
            return pages.Single(p => p.Path == PagePath.Table(SchemaAreas.For(table).Directory, table)).Content;
        }

        private static string Section(string page, string table)
        {
            var start = page.IndexOf($"## {table} relationships", System.StringComparison.Ordinal);
            var end = page.IndexOf($"## {table} code", System.StringComparison.Ordinal);

            return page[start..end];
        }

        [Fact]
        public void ATableWithOneDeclaredRelationshipGetsADiagramOfItselfAndItsNeighbourWithKeysAndALabelledLine()
        {
            var graph = ErdHarness.Graph(ErdHarness.Joined([Widget, Part]));

            var text = TableDiagramRenderer.Render("Part", graph);

            text.Should().Contain("""
                                  ```mermaid
                                  erDiagram
                                      Part {
                                          int Id PK
                                          int WidgetId FK
                                      }
                                      Widget {
                                          int Id PK
                                      }
                                      Part }o--|| Widget : "WidgetId = Id, declared"
                                  ```
                                  """.ReplaceLineEndings("\n"));

            text.Should().Contain("Every entity in the diagram is named exactly as its table.");
        }

        [Fact]
        public void ADottedLineMarksAJoinTheDatabaseDoesNotDeclare()
        {
            var graph = ErdHarness.Graph(ErdHarness.Joined(
                [Widget, """CREATE TABLE "Part" ("Id" integer PRIMARY KEY, "WidgetId" integer NOT NULL)"""]));

            var text = TableDiagramRenderer.Render("Widget", graph);

            text.Should().Contain("Part }o..|| Widget : \"WidgetId = Id, by name\"");
        }

        [Fact]
        public void ATableWithNoRelationshipsGetsNoDiagramAndSaysSo()
        {
            var joined = ErdHarness.Joined(["""CREATE TABLE "Lonely" ("Id" integer PRIMARY KEY)"""]);
            var pages = SchemaPageBuilder.Build(joined);

            TableDiagramRenderer.Render("Lonely", ErdHarness.Graph(joined)).Should().BeEmpty();
            Section(Page(pages, "Lonely"), "Lonely").Should()
                .Contain("The Lonely table has no declared, mapped or by name relationships.")
                .And.NotContain("mermaid");
        }

        [Fact]
        public void AHubDrawsOnlyTheCapOfItsNeighboursWhileEveryJoinStaysInTheJoinList()
        {
            var joined = ErdHarness.Joined(HubAndSpokes(15));
            var graph = ErdHarness.Graph(joined);
            var hood = TableNeighbourhoods.For("Hub", graph);

            hood.Related.Should().Be(15);
            hood.Drawn.Should().HaveCount(TableNeighbourhoods.Cap);
            hood.Omitted.Should().Be(15 - TableNeighbourhoods.Cap);
            hood.Links.Should().HaveCount(TableNeighbourhoods.Cap);
            hood.Drawn.Should().Equal(Enumerable.Range(1, TableNeighbourhoods.Cap).Select(i => $"Spoke{i:00}"));

            var section = Section(Page(SchemaPageBuilder.Build(joined), "Hub"), "Hub");

            for (var i = 1; i <= 15; i++)
            {
                section.Should().Contain($"\"Spoke{i:00}\".\"HubId\" = \"Hub\".\"Id\" (declared, many to zero or one)");
            }

            section.Should().Contain($"shows it with {TableNeighbourhoods.Cap} of the 15 tables");
            section.Should().Contain($"does not draw the other {15 - TableNeighbourhoods.Cap} related tables");
            section.Should().NotContain("Spoke15 {").And.NotContain("Spoke15 }o");
        }

        [Fact]
        public void ATableWithFewerNeighboursThanTheCapDrawsAllOfThemAndOmitsNothing()
        {
            var hood = TableNeighbourhoods.For("Hub",
                ErdHarness.Graph(ErdHarness.Joined(HubAndSpokes(TableNeighbourhoods.Cap))));

            hood.Omitted.Should().Be(0);
            hood.Drawn.Should().HaveCount(TableNeighbourhoods.Cap);
        }

        [Fact]
        public void WhenTheCapForcesAChoiceDeclaredNeighboursAreDrawnBeforeOthersWhateverTheirNames()
        {
            var sql = HubAndSpokes(TableNeighbourhoods.Cap, false).Append(
                    """CREATE TABLE "ZDeclared" ("Id" integer PRIMARY KEY, "HubId" integer REFERENCES "Hub" ("Id"))""")
                .ToArray();

            var hood = TableNeighbourhoods.For("Hub", ErdHarness.Graph(ErdHarness.Joined(sql)));

            hood.Drawn.Should().Contain("ZDeclared");
            hood.Drawn.Should().NotContain($"Spoke{TableNeighbourhoods.Cap:00}");
        }

        [Fact]
        public void ASpokeSeesOnlyTheHubAndTheHubIsDrawnWithJustTheJoinColumnsAndItsKey()
        {
            var graph = ErdHarness.Graph(ErdHarness.Joined(HubAndSpokes(15)));
            var hood = TableNeighbourhoods.For("Spoke07", graph);

            hood.Drawn.Should().Equal("Hub");
            hood.Links.Should().ContainSingle();
            hood.Links.All(l => l.ChildTable == "Spoke07" || l.ParentTable == "Spoke07").Should().BeTrue();
        }

        [Fact]
        public void ASelfReferenceIsDrawnAsALineFromTheTableToItselfAndIsNotCountedAsANeighbour()
        {
            var graph = ErdHarness.Graph(ErdHarness.Joined(
                ["""CREATE TABLE "Tree" ("Id" integer PRIMARY KEY, "ParentId" integer REFERENCES "Tree" ("Id"))"""]));

            var hood = TableNeighbourhoods.For("Tree", graph);

            hood.Related.Should().Be(0);
            hood.Links.Should().ContainSingle();

            var text = TableDiagramRenderer.Render("Tree", graph);

            text.Should().Contain("Tree }o--o| Tree : \"ParentId = Id, declared\"");
            MermaidStrictCheck.Problems(MermaidStrictCheck.Blocks(text).Single()).Should().BeEmpty();
        }

        [Fact]
        public void HostileTableNamesProduceWellFormedDiagramsAndTheMappingToTheQuotedNameIsStated()
        {
            string[] sql =
            [
                """CREATE TABLE "My Table" ("Id" integer PRIMARY KEY)""",
                """CREATE TABLE "select" ("Id" integer PRIMARY KEY, "Parent Ref" integer REFERENCES "My Table" ("Id"))""",
                """CREATE TABLE "a""b" ("Id" integer PRIMARY KEY, "To" integer REFERENCES "My Table" ("Id"))""",
                """CREATE TABLE "PK" ("Id" integer PRIMARY KEY, "x" integer REFERENCES "My Table" ("Id"))""",
                $"CREATE TABLE \"{new string('L', 90)}\" (\"Id\" integer PRIMARY KEY, \"x\" integer REFERENCES \"My Table\" (\"Id\"))"
            ];

            var graph = ErdHarness.Graph(ErdHarness.Joined(sql));

            foreach (var table in graph.Tables.Keys)
            {
                var text = TableDiagramRenderer.Render(table, graph);
                var blocks = MermaidStrictCheck.Blocks(text);

                blocks.Should().ContainSingle($"the table [{table}]");
                MermaidStrictCheck.Problems(blocks[0]).Should().BeEmpty($"the table [{table}]");
            }

            var hub = TableDiagramRenderer.Render("My Table", graph);

            hub.Should().Contain("My_Table[\"My Table\"]");
            hub.Should().Contain("My_Table = \"My Table\"");
            hub.Should().Contain("a_b = \"a\"\"b\"");
            hub.Should().Contain("PK_t = \"PK\"");
            hub.Should().Contain("a'b");
        }

        [Fact]
        public void TablesThatDifferOnlyByCaseKeepDistinctEntityNamesInTheSameDiagram()
        {
            var graph = ErdHarness.Graph(ErdHarness.Joined(
            [
                """CREATE TABLE "Core" ("Id" integer PRIMARY KEY)""",
                """CREATE TABLE "HAProxy" ("Id" integer PRIMARY KEY, "CoreId" integer REFERENCES "Core" ("Id"))""",
                """CREATE TABLE "HaProxy" ("Id" integer PRIMARY KEY, "CoreId" integer REFERENCES "Core" ("Id"))"""
            ]));

            var text = TableDiagramRenderer.Render("Core", graph);

            MermaidStrictCheck.Problems(MermaidStrictCheck.Blocks(text).Single()).Should().BeEmpty();
            text.Should().Contain("HAProxy {").And.Contain("HaProxy_2[\"HaProxy\"] {");
            text.Should().Contain("HaProxy_2 = \"HaProxy\"");
        }

        [Fact]
        public void ATableDeniedToDynamicSqlIsMarkedOnTheDiagramTheJoinLinesAndInAnOwnSentenceOnBothPages()
        {
            var joined = ErdHarness.Joined([Widget, Part], null, ["Widget"]);
            var pages = SchemaPageBuilder.Build(joined);

            foreach (var table in new[] { "Widget", "Part" })
            {
                var section = Section(Page(pages, table), table);

                section.Should().Contain("\"Widget\" not readable by dynamic SQL");
                section.Should().Contain("Widget[\"Widget (not readable by dynamic SQL)\"]");
                section.Should().Contain("\"WidgetId = Id, declared, not readable by dynamic SQL\"");
                section.Should().Contain("Not readable by dynamic SQL: \"Widget\".");
                section.Should().NotContain("\"Part\" not readable by dynamic SQL");
            }
        }

        [Fact]
        public void AJoinWhoseDirectionTheKeysDoNotShowIsListedSeparatelyAndDrawnWithNoCardinalityClaim()
        {
            string[] sql =
            [
                """CREATE TABLE "Alpha" ("Id" integer PRIMARY KEY, "ModelGuid" uuid)""",
                """CREATE TABLE "Beta" ("Id" integer PRIMARY KEY, "ModelGuid" uuid)"""
            ];

            var joined = ErdHarness.Joined(sql, [ErdHarness.Mapped("Alpha", ["ModelGuid"], "Beta", ["ModelGuid"])]);
            var section = Section(Page(SchemaPageBuilder.Build(joined), "Beta"), "Beta");

            section.Should()
                .Contain("the keys do not show which table holds the reference, so no cardinality is stated");
            section.Should()
                .Contain(
                    "\"Alpha\".\"ModelGuid\" = \"Beta\".\"ModelGuid\" (mapped in code, no cardinality stated, direction unknown)");
            section.Should()
                .Contain("Alpha }o..o{ Beta : \"ModelGuid = ModelGuid, mapped in code, direction unknown\"");
            section.Should().NotContain("joins to these tables").And.NotContain("join to the Beta table");
        }

        [Fact]
        public void TheAreaDiagramHoldsEveryTableOfTheAreaAndOneBareStubForEachTableAtTheFarEndOfALeavingJoin()
        {
            string[] sql =
            [
                """CREATE TABLE "UserRegistry" ("Id" integer PRIMARY KEY)""",
                """CREATE TABLE "Case" ("Id" integer PRIMARY KEY, "UserRegistryId" integer REFERENCES "UserRegistry" ("Id"))""",
                """CREATE TABLE "CaseNote" ("Id" integer PRIMARY KEY, "CaseId" integer REFERENCES "Case" ("Id"))""",
                """CREATE TABLE "CaseOrphan" ("Id" integer PRIMARY KEY)"""
            ];

            var pages = SchemaPageBuilder.Build(ErdHarness.Joined(sql));
            var area = pages.Single(p => p.Path == PagePath.Area("Cases")).Content;
            var diagram = MermaidStrictCheck.Blocks(area).Single();

            MermaidStrictCheck.Problems(diagram).Should().BeEmpty();
            diagram.Should().Contain("    Case\n").And.Contain("    CaseNote\n").And.Contain("    CaseOrphan\n")
                .And.Contain("    UserRegistry\n");

            diagram.Should().Contain("CaseNote }o--o| Case : \"declared\"");
            diagram.Should().Contain("Case }o--o| UserRegistry : \"declared\"");
            area.Should().Contain("A table that is not in the table list above belongs to another area.");
        }

        [Fact]
        public void AnAreaWithMoreLeavingJoinsThanItsCapDrawsTheCapAndTheJoinListStillHoldsThemAll()
        {
            var sql = new List<string> { """CREATE TABLE "Case" ("Id" integer PRIMARY KEY)""" };

            for (var i = 1; i <= 6; i++)
            {
                sql.Add(
                    $"CREATE TABLE \"UserRegistry{i:00}\" (\"Id\" integer PRIMARY KEY, \"CaseId\" integer REFERENCES \"Case\" (\"Id\"))");
            }

            var joined = ErdHarness.Joined([.. sql]);
            var graph = ErdHarness.Graph(joined);
            var area = SchemaAreas.For("Case");

            var text = AreaDiagramRenderer.Render(area, ["Case"], graph, 4);

            text.Should().Contain("4 of the 6 joins that leave the area");
            text.Should().Contain("does not draw the other 2 joins");
            MermaidStrictCheck.Blocks(text).Single().Split('\n').Count(l => l.Contains("}o--o|")).Should().Be(4);

            var page = Page2(SchemaPageBuilder.Build(joined), "Cases");

            for (var i = 1; i <= 6; i++)
            {
                page.Should().Contain($"\"UserRegistry{i:00}\".\"CaseId\" = \"Case\".\"Id\"");
            }
        }

        [Fact]
        public void TheOverviewDrawsOneLinePerPairOfAreasWithTheNumberOfJoinsAndNoCardinality()
        {
            string[] sql =
            [
                """CREATE TABLE "UserRegistry" ("Id" integer PRIMARY KEY)""",
                """CREATE TABLE "Case" ("Id" integer PRIMARY KEY, "UserRegistryId" integer REFERENCES "UserRegistry" ("Id"))""",
                """CREATE TABLE "CaseNote" ("Id" integer PRIMARY KEY, "UserRegistryId" integer REFERENCES "UserRegistry" ("Id"))"""
            ];

            var overview = SchemaPageBuilder.Build(ErdHarness.Joined(sql)).Single(p => p.Path == PagePath.Overview)
                .Content;
            var diagram = MermaidStrictCheck.Blocks(overview).Single();

            MermaidStrictCheck.Problems(diagram).Should().BeEmpty();
            diagram.Should().Contain("Cases }o..o{ Security : \"2 joins from child tables to parent tables\"");
            overview.Should().Contain("Cases to Security and Tenancy: 2");
        }

        [Fact]
        public void TheAreaFolderNameOfTheGraphAreaIsRenamedSoItIsNeverAReservedWord()
        {
            var overview = SchemaPageBuilder.Build(ErdHarness.Joined(
                [
                    """CREATE TABLE "GraphNode" ("Id" integer PRIMARY KEY)""",
                    """CREATE TABLE "Case" ("Id" integer PRIMARY KEY, "GraphNodeId" integer REFERENCES "GraphNode" ("Id"))"""
                ]))
                .Single(p => p.Path == PagePath.Overview).Content;

            MermaidStrictCheck.Problems(MermaidStrictCheck.Blocks(overview).Single()).Should().BeEmpty();
        }

        [Fact]
        public void PagesAreIdenticalWhateverOrderTheTablesAreDeclaredIn()
        {
            var statements = HubAndSpokes(4).Concat([Widget, Part]).ToArray();

            var forward = SchemaPageBuilder.Build(ErdHarness.Joined(statements));
            var backward = SchemaPageBuilder.Build(ErdHarness.Joined([.. statements.Reverse()]));

            forward.Select(p => (p.Path, p.Content)).Should().Equal(backward.Select(p => (p.Path, p.Content)));
        }

        [Fact]
        public void TheDiagramsAreNotSqlSoTheReaderThatFoldsPagesBackToTheSchemaIgnoresThemCleanly()
        {
            var pages = SchemaPageBuilder.Build(ErdHarness.Joined(HubAndSpokes(3)));

            foreach (var page in pages)
            {
                var without = page with
                {
                    Content = System.Text.RegularExpressions.Regex.Replace(page.Content,
                        "(?s)```mermaid\n.*?\n```\n", string.Empty, System.Text.RegularExpressions.RegexOptions.None,
                        System.TimeSpan.FromSeconds(2))
                };

                SchemaPageReader.Statements(page).Should().Equal(SchemaPageReader.Statements(without), page.Path);
            }
        }

        [Fact]
        public void ATableNameThatLooksLikeLiquidDoesNotBreakTheRawWrapperOrTheDiagram()
        {
            string[] sql =
            [
                """CREATE TABLE "Base" ("Id" integer PRIMARY KEY)""",
                """CREATE TABLE "a{{b}}" ("Id" integer PRIMARY KEY, "BaseId" integer REFERENCES "Base" ("Id"))"""
            ];

            var pages = SchemaPageBuilder.Build(ErdHarness.Joined(sql));
            var page = Page(pages, "Base");

            page.Should().Contain("{% raw %}").And.Contain("{% endraw %}");

            var blocks = MermaidStrictCheck.Blocks(
                MarkdownText.RemoveLiquidProtection(
                    page[page.IndexOf("\n---\n", 4, System.StringComparison.Ordinal)..]));

            blocks.Should().ContainSingle();
            MermaidStrictCheck.Problems(blocks[0]).Should().BeEmpty();
        }

        private static string Page2(IEnumerable<GeneratedPage> pages, string directory)
        {
            return pages.Single(p => p.Path == PagePath.Area(directory)).Content;
        }
    }
}