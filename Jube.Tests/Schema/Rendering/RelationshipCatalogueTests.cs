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
using Jube.Schema.Poco;
using Jube.Schema.Relationships;
using Jube.Schema.Relationships.Models;
using Jube.Test.Schema.Fold;
using Xunit;

namespace Jube.Test.Schema.Rendering
{
    [Trait("Category", "Unit")]
    public sealed class RelationshipCatalogueTests
    {
        private const string Parent =
            """CREATE TABLE "SyntheticParent" ("Id" integer PRIMARY KEY, "Name" text, "Required" text, "Kind" smallint, "Plain" integer)""";

        private const string Child =
            """CREATE TABLE "SyntheticChildTable" ("ParentId" integer, "Renamed" integer, "OptionalKind" smallint)""";

        private static Jube.Schema.Poco.Models.JoinedSchema Join(params string[] statements)
        {
            return SchemaPocoJoin.Join(FoldSql.Fold(statements),
                PocoReader.Read(typeof(RelationshipCatalogueTests).Assembly, "Jube.Test.Schema.Poco.Synthetic"));
        }

        [Fact]
        public void AnAssociationWithNoForeignKeyIsOneRelationshipLabelledMappedInCodeEvenThoughItIsMappedFromBothEnds()
        {
            var relationships = RelationshipCatalogue.Build(Join(Parent, Child));

            relationships.Should().ContainSingle();
            relationships[0].Origin.Should().Be(RelationshipOrigin.MappedInCode);
            relationships[0].ChildTable.Should().Be("SyntheticChildTable");
            relationships[0].ParentTable.Should().Be("SyntheticParent");
            relationships[0].JoinLine.Should().Be("\"SyntheticChildTable\".\"ParentId\" = \"SyntheticParent\".\"Id\"");
            relationships[0].Label.Should().Be("mapped in code");
        }

        [Fact]
        public void ADeclaredForeignKeyIsLabelledDeclaredAndTheSameJoinMappedInCodeIsNotListedAgain()
        {
            var relationships = RelationshipCatalogue.Build(Join(Parent,
                """CREATE TABLE "SyntheticChildTable" ("ParentId" integer REFERENCES "SyntheticParent" ("Id"), "Renamed" integer, "OptionalKind" smallint)"""));

            relationships.Should().ContainSingle().Which.Origin.Should().Be(RelationshipOrigin.Declared);
            relationships[0].Label.Should().Be("declared");
        }

        [Fact]
        public void AForeignKeyThatNamesNoColumnsTakesTheReferencedPrimaryKey()
        {
            var relationships = RelationshipCatalogue.Build(Join(Parent,
                """CREATE TABLE "SyntheticChildTable" ("ParentId" integer REFERENCES "SyntheticParent", "Renamed" integer, "OptionalKind" smallint)"""));

            relationships.Single().ParentColumns.Should().Equal("Id");
        }

        [Fact]
        public void AMultiColumnJoinIsOneLineJoinedByAnd()
        {
            var relationship = new SchemaRelationship("C", ["a", "b"], "P", ["x", "y"], RelationshipOrigin.Declared);

            relationship.JoinLine.Should().Be("\"C\".\"a\" = \"P\".\"x\" AND \"C\".\"b\" = \"P\".\"y\"");
        }

        [Fact]
        public void ARelationshipToATableWithNoPageIsLeftOutOfTheCatalogue()
        {
            var relationships = RelationshipCatalogue.Build(Join(Child));

            relationships.Should().BeEmpty();
        }
    }
}