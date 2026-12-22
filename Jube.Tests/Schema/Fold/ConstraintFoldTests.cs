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
using Jube.Schema.Fold.Models;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class ConstraintFoldTests
    {
        [Fact]
        public void APrimaryKeyAppearsAsAConstraintAndAsItsOwnUniqueIndexAndMakesTheColumnNotNull()
        {
            var relation = FoldSql
                .Fold("""CREATE TABLE "T" ("Id" integer, "Name" text, CONSTRAINT "PK_T" PRIMARY KEY ("Id"))""")
                .Relation("T");

            relation.Constraints.Should().ContainSingle().Which.Should().Match<ConstraintDescription>(c =>
                c.Name == "PK_T" && c.Kind == ConstraintKind.PrimaryKey && c.Columns.SequenceEqual(new[] { "Id" }));

            var index = relation.Indexes.Should().ContainSingle().Subject;

            index.Name.Should().Be("PK_T");
            index.Unique.Should().BeTrue();
            index.BackingConstraint.Should().Be("PK_T");
            index.Keys.Select(k => k.Column).Should().Equal("Id");
            relation.Column("Id").NotNull.Should().BeTrue();
            relation.Column("Name").NotNull.Should().BeFalse();
        }

        [Fact]
        public void AColumnLevelPrimaryKeyAndAnAlterTableOneFoldTheSameWay()
        {
            var inline = FoldSql.Fold("""CREATE TABLE "T" ("Id" integer PRIMARY KEY)""").Relation("T");

            var added = FoldSql.Fold("""CREATE TABLE "T" ("Id" integer)""",
                """ALTER TABLE "T" ADD CONSTRAINT "T_pkey" PRIMARY KEY ("Id")""").Relation("T");

            inline.Constraints.Single().Name.Should().Be("T_pkey");
            inline.Constraints.Single().Should().BeEquivalentTo(added.Constraints.Single());
            added.Indexes.Single().BackingConstraint.Should().Be("T_pkey");
        }

        [Fact]
        public void AUniqueConstraintAppearsAsAUniqueIndexNamedForTheConstraint()
        {
            var relation = FoldSql.Fold("""CREATE TABLE "T" ("a" int, "b" int)""",
                """ALTER TABLE "T" ADD CONSTRAINT "UQ_T_ab" UNIQUE ("a", "b")""").Relation("T");

            relation.Constraints.Single().Kind.Should().Be(ConstraintKind.Unique);
            relation.Indexes.Should()
                .ContainSingle(i => i.Name == "UQ_T_ab" && i.Unique && i.BackingConstraint == "UQ_T_ab");
        }

        [Fact]
        public void AnUnnamedConstraintGetsTheNamePostgresChooses()
        {
            var relation = FoldSql.Fold("""CREATE TABLE "P" ("Id" int PRIMARY KEY)""",
                    """CREATE TABLE "T" ("a" int UNIQUE, "b" int REFERENCES "P" ("Id"), "c" int CHECK ("c" > 0), "d" int, "e" int, PRIMARY KEY ("d"), UNIQUE ("d", "e"), CHECK ("d" < "e"))""")
                .Relation("T");

            relation.Constraints.Select(c => c.Name).Should().BeEquivalentTo("T_pkey", "T_a_key", "T_d_e_key",
                "T_b_fkey", "T_c_check", "T_check");
        }

        [Fact]
        public void AForeignKeyKeepsItsReferencedTableColumnsAndDeleteBehaviour()
        {
            var relation = FoldSql.Fold("""CREATE TABLE "P" ("Id" int PRIMARY KEY, "Other" int)""",
                    """CREATE TABLE "T" ("PId" int)""",
                    """ALTER TABLE "T" ADD CONSTRAINT "FK_T_P" FOREIGN KEY ("PId") REFERENCES "public"."P" ("Id") ON DELETE CASCADE ON UPDATE SET NULL""")
                .Relation("T");

            var key = relation.Constraints.Single();

            key.Kind.Should().Be(ConstraintKind.ForeignKey);
            key.Columns.Should().Equal("PId");
            key.ReferencedSchema.Should().Be("public");
            key.ReferencedTable.Should().Be("P");
            key.ReferencedColumns.Should().Equal("Id");
            key.OnDelete.Should().Be(ForeignKeyAction.Cascade);
            key.OnUpdate.Should().Be(ForeignKeyAction.SetNull);
            relation.Indexes.Should().BeEmpty("a foreign key makes no index");
        }

        [Fact]
        public void AForeignKeyWithoutReferencedColumnsResolvesToThePrimaryKeyOfTheTarget()
        {
            var key = FoldSql.Fold("""CREATE TABLE "P" ("Id" int PRIMARY KEY)""",
                    """CREATE TABLE "T" ("PId" int REFERENCES "P")""")
                .Relation("T").Constraints.Single();

            key.ReferencedColumns.Should().Equal("Id");
        }

        [Fact]
        public void ACheckConstraintKeepsItsExpressionAndTheColumnsItReads()
        {
            var key = FoldSql.Fold("""CREATE TABLE "T" ("a" int, "b" int)""",
                    """ALTER TABLE "T" ADD CONSTRAINT "CK" CHECK (coalesce("a", 0) > "b")""").Relation("T").Constraints
                .Single();

            key.Kind.Should().Be(ConstraintKind.Check);
            key.Expression.Should().Be("COALESCE(a, 0) > b");
            key.Columns.Should().BeEquivalentTo("a", "b");
        }

        [Fact]
        public void ANotValidConstraintIsMarkedUntilItIsValidated()
        {
            var notValid = FoldSql.Fold("""CREATE TABLE "T" ("a" int)""",
                """ALTER TABLE "T" ADD CONSTRAINT "CK" CHECK ("a" > 0) NOT VALID""");

            var validated = FoldSql.Fold("""CREATE TABLE "T" ("a" int)""",
                """ALTER TABLE "T" ADD CONSTRAINT "CK" CHECK ("a" > 0) NOT VALID""",
                """ALTER TABLE "T" VALIDATE CONSTRAINT "CK" """);

            notValid.Relation("T").Constraints.Single().Validated.Should().BeFalse();
            validated.Relation("T").Constraints.Single().Validated.Should().BeTrue();
        }

        [Fact]
        public void DroppingAConstraintRemovesItsBackingIndexAndDroppingAMissingOneIsReportedUnlessIfExists()
        {
            var description = FoldSql.Fold("""CREATE TABLE "T" ("a" int, CONSTRAINT "UQ" UNIQUE ("a"))""",
                """ALTER TABLE "T" DROP CONSTRAINT "UQ" """, """ALTER TABLE "T" DROP CONSTRAINT IF EXISTS "UQ" """,
                """ALTER TABLE "T" DROP CONSTRAINT "UQ" """);

            description.Relation("T").Constraints.Should().BeEmpty();
            description.Relation("T").Indexes.Should().BeEmpty();
            description.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.UnknownConstraint);
        }

        [Fact]
        public void AConstraintOnAMissingColumnIsReportedAndNotAdded()
        {
            var description = FoldSql.Fold("""CREATE TABLE "T" ("a" int)""",
                """ALTER TABLE "T" ADD CONSTRAINT "UQ" UNIQUE ("nope")""");

            description.Relation("T").Constraints.Should().BeEmpty();
            description.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.UnknownColumn);
        }

        [Fact]
        public void ADuplicateConstraintNameIsReported()
        {
            var description = FoldSql.Fold("""CREATE TABLE "T" ("a" int, CONSTRAINT "UQ" UNIQUE ("a"))""",
                """ALTER TABLE "T" ADD CONSTRAINT "UQ" UNIQUE ("a")""");

            description.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.ObjectAlreadyExists);
        }
    }
}