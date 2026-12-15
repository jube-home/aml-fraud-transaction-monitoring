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
using Jube.Schema.Fold;
using Jube.Schema.Fold.Models;
using Jube.Schema.Fold.Serialisation;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class CanonicalSchemaSerialiserTests
    {
        private static readonly string[] history =
        [
            """CREATE TABLE "B" ("Id" bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, "Name" varchar(64) NOT NULL DEFAULT 'x', "At" timestamp)""",
            """CREATE TABLE "A" ("Id" int, "BId" bigint REFERENCES "B" ("Id") ON DELETE CASCADE)""",
            """CREATE UNIQUE INDEX "UX_A" ON "A" ("Id") WHERE "BId" IS NOT NULL""",
            "COMMENT ON TABLE \"A\" IS 'line one\nline two'",
            """COMMENT ON COLUMN "B"."Name" IS 'the name'""",
            "CREATE EXTENSION pg_trgm"
        ];

        [Fact]
        public void TwoFoldsOfTheSameHistoryAreByteIdenticalInCanonicalForm()
        {
            var first = CanonicalSchemaSerialiser.Serialise(FoldSql.Fold(history));
            var second = CanonicalSchemaSerialiser.Serialise(FoldSql.Fold(history));

            second.Should().Be(first);
            first.Should().NotBeEmpty();
        }

        [Fact]
        public void RelationsAreOrderedByNameAndNotByCreation()
        {
            var text = CanonicalSchemaSerialiser.SerialiseRelations(FoldSql.Fold(history));

            text.IndexOf("relation \"public\".\"A\"", System.StringComparison.Ordinal).Should()
                .BeLessThan(text.IndexOf("relation \"public\".\"B\"", System.StringComparison.Ordinal));
        }

        [Fact]
        public void TheCanonicalFormSaysEveryFactOfARelationOnItsOwnLine()
        {
            var text = CanonicalSchemaSerialiser.SerialiseRelation(FoldSql.Fold(history).Relation("B"));

            text.Should().Contain("column 1 \"Id\" bigint not null identity=always")
                .And.Contain("column 2 \"Name\" character varying(64) not null")
                .And.Contain("default 'x'::text".Replace("'x'::text", "'x'"))
                .And.Contain("comment the name")
                .And.Contain("constraint primary key \"B_pkey\" (\"Id\")")
                .And.Contain("index unique btree \"B_pkey\" (\"Id\") backs \"B_pkey\"");
        }

        [Fact]
        public void ConstraintsIndexesAndMultiLineCommentsAreEscapedOntoOneLine()
        {
            var text = CanonicalSchemaSerialiser.SerialiseRelation(FoldSql.Fold(history).Relation("A"));

            text.Should()
                .Contain(
                    "constraint foreign key \"A_BId_fkey\" (\"BId\") references \"public\".\"B\" (\"Id\") on delete cascade on update no action")
                .And.Contain("index unique btree \"UX_A\" (\"Id\") where (\"BId\" IS NOT NULL)")
                .And.Contain("comment line one\\n");

            text.Split('\n').Should().NotContain(l => l.Trim() == "line two");
        }

        [Fact]
        public void ADifferentHistoryGivesADifferentCanonicalForm()
        {
            var changed = history.Concat(["""ALTER TABLE "A" ADD COLUMN "Extra" int"""]).ToArray();

            CanonicalSchemaSerialiser.Serialise(FoldSql.Fold(changed)).Should()
                .NotBe(CanonicalSchemaSerialiser.Serialise(FoldSql.Fold(history)));
        }

        [Fact]
        public void SchemasExtensionsAndDiagnosticsAreSerialisedToo()
        {
            var fold = new SchemaFold();

            fold.Apply(new FoldStatement(1, "M", 1, "CREATE EXTENSION pg_trgm"));
            fold.Apply(new FoldStatement(1, "M", 2, """ALTER TABLE "Ghost" ADD COLUMN a int"""));
            fold.Apply(new FoldStatement(1, "M", 3, "DO $$ BEGIN NULL; END $$"));

            var text = CanonicalSchemaSerialiser.Serialise(fold.Describe());

            text.Should().Contain("schema \"public\"").And.Contain("extension \"pg_trgm\"")
                .And.Contain("unhandled 1 M 2.1 UnknownRelation public.Ghost")
                .And.Contain("pending do 1 M 3.1")
                .And.Contain("count Statements:Unhandled 1");
        }
    }
}