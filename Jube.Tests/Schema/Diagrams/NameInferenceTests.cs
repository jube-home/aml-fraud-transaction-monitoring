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
using Jube.Schema.Poco.Models;
using Jube.Schema.Relationships;
using Jube.Schema.Relationships.Models;
using Xunit;

namespace Jube.Test.Schema.Diagrams
{
    [Trait("Category", "Unit")]
    public sealed class NameInferenceTests
    {
        private const string Widget = """CREATE TABLE "Widget" ("Id" integer PRIMARY KEY, "Name" text)""";

        private const string Part =
            """CREATE TABLE "Part" ("Id" integer PRIMARY KEY, "WidgetId" integer, "StatusId" smallint, "Note" text)""";

        private static string[] Describe(System.Collections.Immutable.ImmutableArray<SchemaRelationship> relationships)
        {
            return
            [
                .. relationships.Select(r =>
                    $"{r.JoinLine}|{r.Label}|{r.CardinalityText}|{r.DirectionKnown}|{r.ParentOptional}")
            ];
        }

        [Fact]
        public void AnIntegerColumnNamedForExactlyOneTableWithAnIntegerIdKeyIsInferredAndLabelledByName()
        {
            var analysis = RelationshipCatalogue.Analyse(ErdHarness.Joined([Widget, Part]));

            var relationship = analysis.Relationships.Should().ContainSingle().Subject;

            relationship.Origin.Should().Be(RelationshipOrigin.ByName);
            relationship.Label.Should().Be("by name");
            relationship.JoinLine.Should().Be("\"Part\".\"WidgetId\" = \"Widget\".\"Id\"");
            relationship.Cardinality.Should().Be(RelationshipCardinality.ManyToOne);
            relationship.ParentOptional.Should().BeTrue();
            relationship.DirectionKnown.Should().BeTrue();
            analysis.NameInference.Inferred.Should().Be(1);
        }

        [Fact]
        public void AnEnumerationColumnSuchAsStatusIdProducesNothingEvenWhenItIsAnIntegerColumnEndingInId()
        {
            var analysis = RelationshipCatalogue.Analyse(ErdHarness.Joined([Widget, Part]));

            analysis.Relationships.Any(r => r.ChildColumns.Contains("StatusId")).Should().BeFalse();
            analysis.NameInference.ParentKeyUnsuitable.Should().Be(0);
        }

        [Fact]
        public void ADeclaredForeignKeyIsNotRepeatedAsAByNameJoin()
        {
            var analysis = RelationshipCatalogue.Analyse(ErdHarness.Joined([
                Widget,
                """CREATE TABLE "Part" ("Id" integer PRIMARY KEY, "WidgetId" integer NOT NULL REFERENCES "Widget" ("Id"))"""
            ]));

            var relationship = analysis.Relationships.Should().ContainSingle().Subject;

            relationship.Origin.Should().Be(RelationshipOrigin.Declared);
            relationship.ParentOptional.Should().BeFalse();
            analysis.NameInference.Inferred.Should().Be(0);
        }

        [Fact]
        public void AJoinMappedInCodeIsNotRepeatedAsAByNameJoin()
        {
            var analysis = RelationshipCatalogue.Analyse(ErdHarness.Joined([Widget, Part],
                [ErdHarness.Mapped("Part", ["WidgetId"], "Widget", ["Id"])]));

            analysis.Relationships.Should().ContainSingle().Which.Origin.Should().Be(RelationshipOrigin.MappedInCode);
            analysis.NameInference.Inferred.Should().Be(0);
        }

        [Fact]
        public void TwoTablesThatDifferOnlyByCaseMakeTheNameAmbiguousSoNothingIsInferredAndItIsCounted()
        {
            var analysis = RelationshipCatalogue.Analyse(ErdHarness.Joined([
                Widget,
                """CREATE TABLE "WIDGET" ("Id" integer PRIMARY KEY)""", Part
            ]));

            analysis.Relationships.Should().BeEmpty();
            analysis.NameInference.AmbiguousCaseCollision.Should().Be(1);
            analysis.NameInference.Ambiguous.Should().Be(1);
        }

        [Fact]
        public void AColumnNamedForItsOwnTableIsAmbiguousAndLeftOut()
        {
            var analysis = RelationshipCatalogue.Analyse(ErdHarness.Joined(
                ["""CREATE TABLE "Node" ("Id" integer PRIMARY KEY, "NodeId" integer)"""]));

            analysis.Relationships.Should().BeEmpty();
            analysis.NameInference.AmbiguousOwnTableName.Should().Be(1);
        }

        [Fact]
        public void ThePrimaryKeyOfATableNamedForAnotherTableIsLeftOutBecauseItMayBeItsOwnIdentity()
        {
            var analysis = RelationshipCatalogue.Analyse(ErdHarness.Joined([
                Widget,
                """CREATE TABLE "Extension" ("WidgetId" integer PRIMARY KEY)"""
            ]));

            analysis.Relationships.Should().BeEmpty();
            analysis.NameInference.AmbiguousOwnKey.Should().Be(1);
        }

        [Theory]
        [InlineData("""CREATE TABLE "Widget" ("Id" uuid PRIMARY KEY)""")]
        [InlineData("""CREATE TABLE "Widget" ("Guid" uuid PRIMARY KEY, "Id" integer)""")]
        [InlineData("""CREATE TABLE "Widget" ("Id" integer, "Other" integer, PRIMARY KEY ("Id", "Other"))""")]
        [InlineData("""CREATE TABLE "Widget" ("Id" integer UNIQUE, "Name" text)""")]
        public void ATableWhoseKeyIsNotASingleIntegerColumnNamedIdIsNeverTheTargetOfAByNameJoin(string widget)
        {
            var analysis = RelationshipCatalogue.Analyse(ErdHarness.Joined([widget, Part]));

            analysis.Relationships.Should().BeEmpty();
            analysis.NameInference.ParentKeyUnsuitable.Should().Be(1);
        }

        [Fact]
        public void ATextColumnEndingInIdThatMatchesATableIsNotInferred()
        {
            var analysis = RelationshipCatalogue.Analyse(ErdHarness.Joined([
                Widget,
                """CREATE TABLE "Part" ("Id" integer PRIMARY KEY, "WidgetId" text)"""
            ]));

            analysis.Relationships.Should().BeEmpty();
            analysis.NameInference.ParentKeyUnsuitable.Should().Be(1);
        }

        [Fact]
        public void AGuidColumnIsNeverInferred()
        {
            var analysis = RelationshipCatalogue.Analyse(ErdHarness.Joined(
            [
                """CREATE TABLE "Widget" ("Id" integer PRIMARY KEY, "Guid" uuid UNIQUE)""",
                """CREATE TABLE "Part" ("Id" integer PRIMARY KEY, "WidgetGuid" uuid)"""
            ]));

            analysis.Relationships.Should().BeEmpty();
        }

        [Fact]
        public void ASelfReferenceThatIsDeclaredIsOneRelationshipFromATableToItself()
        {
            var relationships = RelationshipCatalogue.Build(ErdHarness.Joined(
                ["""CREATE TABLE "Tree" ("Id" integer PRIMARY KEY, "ParentId" integer REFERENCES "Tree" ("Id"))"""]));

            var relationship = relationships.Should().ContainSingle().Subject;

            relationship.ChildTable.Should().Be("Tree");
            relationship.ParentTable.Should().Be("Tree");
            relationship.Origin.Should().Be(RelationshipOrigin.Declared);
        }

        [Fact]
        public void ACompositeDeclaredKeyIsOneRelationshipWithBothColumnPairsInOneJoinLine()
        {
            var relationships = RelationshipCatalogue.Build(ErdHarness.Joined(
            [
                """CREATE TABLE "Parent" ("A" integer, "B" integer, PRIMARY KEY ("A", "B"))""",
                """CREATE TABLE "Child" ("Id" integer PRIMARY KEY, "A" integer NOT NULL, "B" integer NOT NULL, FOREIGN KEY ("A", "B") REFERENCES "Parent" ("A", "B"))"""
            ]));

            relationships.Should().ContainSingle().Which.JoinLine.Should()
                .Be("\"Child\".\"A\" = \"Parent\".\"A\" AND \"Child\".\"B\" = \"Parent\".\"B\"");
        }

        [Fact]
        public void ADeclaredKeyOnAUniqueColumnIsOneToOneWithTheDirectionKnown()
        {
            var relationship = RelationshipCatalogue.Build(ErdHarness.Joined([
                    Widget,
                    """CREATE TABLE "Part" ("Id" integer PRIMARY KEY, "WidgetId" integer NOT NULL UNIQUE REFERENCES "Widget" ("Id"))"""
                ]))
                .Single();

            relationship.Cardinality.Should().Be(RelationshipCardinality.OneToOne);
            relationship.DirectionKnown.Should().BeTrue();
            relationship.CardinalityText.Should().Be("one to one");
        }

        [Fact]
        public void AMappedJoinWhereOnlyOneSideIsUniqueIsOrientedFromTheUniqueSideAndTheDirectionIsKnown()
        {
            const string owner = """CREATE TABLE "Owner" ("Id" integer PRIMARY KEY, "Guid" uuid NOT NULL UNIQUE)""";
            const string item = """CREATE TABLE "Item" ("Id" integer PRIMARY KEY, "OwnerGuid" uuid NOT NULL)""";

            var fromItem = RelationshipCatalogue.Build(ErdHarness.Joined([owner, item],
                [ErdHarness.Mapped("Item", ["OwnerGuid"], "Owner", ["Guid"], AssociationCardinality.ToMany)]));

            var fromOwner = RelationshipCatalogue.Build(ErdHarness.Joined([owner, item],
                [ErdHarness.Mapped("Owner", ["Guid"], "Item", ["OwnerGuid"])]));

            fromItem.Should().ContainSingle().Which.ChildTable.Should().Be("Item");
            fromOwner.Should().ContainSingle().Which.ChildTable.Should().Be("Item");
            fromItem[0].DirectionKnown.Should().BeTrue();
            fromItem[0].CardinalityText.Should().Be("many to one");
        }

        [Fact]
        public void AMappedJoinWhereNeitherSideIsUniqueHasNoDirectionNoCardinalityAndTheSameOrientationFromEitherEnd()
        {
            string[] tables =
            [
                """CREATE TABLE "Alpha" ("Id" integer PRIMARY KEY, "ModelGuid" uuid)""",
                """CREATE TABLE "Beta" ("Id" integer PRIMARY KEY, "ModelGuid" uuid)"""
            ];

            var one = RelationshipCatalogue.Build(ErdHarness.Joined(tables,
                [ErdHarness.Mapped("Alpha", ["ModelGuid"], "Beta", ["ModelGuid"])]));

            var other = RelationshipCatalogue.Build(ErdHarness.Joined(tables,
                [ErdHarness.Mapped("Beta", ["ModelGuid"], "Alpha", ["ModelGuid"], AssociationCardinality.ToMany)]));

            var both = RelationshipCatalogue.Build(ErdHarness.Joined(tables,
            [
                ErdHarness.Mapped("Alpha", ["ModelGuid"], "Beta", ["ModelGuid"]),
                ErdHarness.Mapped("Beta", ["ModelGuid"], "Alpha", ["ModelGuid"])
            ]));

            Describe(one).Should().Equal(Describe(other));
            Describe(both).Should().Equal(Describe(one));
            both.Should().ContainSingle();
            both[0].DirectionKnown.Should().BeFalse();
            both[0].Cardinality.Should().Be(RelationshipCardinality.Unspecified);
            both[0].CardinalityText.Should().Be("no cardinality stated");
            both[0].ChildTable.Should().Be("Alpha");
        }

        [Fact]
        public void AMappedJoinWhereBothSidesAreUniqueIsOneToOneWithTheDirectionUnknown()
        {
            var relationship = RelationshipCatalogue.Build(ErdHarness.Joined(
                [
                    """CREATE TABLE "Alpha" ("Id" integer PRIMARY KEY, "Key" uuid UNIQUE)""",
                    """CREATE TABLE "Beta" ("Id" integer PRIMARY KEY, "Key" uuid UNIQUE)"""
                ],
                [ErdHarness.Mapped("Beta", ["Key"], "Alpha", ["Key"])])).Single();

            relationship.Cardinality.Should().Be(RelationshipCardinality.OneToOne);
            relationship.DirectionKnown.Should().BeFalse();
            relationship.ChildTable.Should().Be("Alpha");
        }

        [Fact]
        public void ATableDeniedToDynamicSqlStillHasItsRelationshipsAndTheGraphRemembersItIsDenied()
        {
            var joined = ErdHarness.Joined([Widget, Part], null, ["Widget"]);
            var graph = ErdHarness.Graph(joined);

            graph.Relationships.Should().ContainSingle();
            graph.Denied.Should().BeEquivalentTo("Widget");
        }

        [Fact]
        public void TheCatalogueIsInTheSameOrderWhateverOrderTheTablesWereDeclaredIn()
        {
            var forward = RelationshipCatalogue.Build(ErdHarness.Joined([Widget, Part]));
            var backward = RelationshipCatalogue.Build(ErdHarness.Joined([Part, Widget]));

            Describe(forward).Should().Equal(Describe(backward));
        }
    }
}