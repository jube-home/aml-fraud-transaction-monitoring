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
using Jube.Data.Query.GetPostgresSchemaDescriptionQuery.Models;
using Jube.Schema.Fold.Catalogue;
using Jube.Schema.Fold.Catalogue.Models;
using Jube.Schema.Fold.Comparison;
using Jube.Schema.Fold.Comparison.Models;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class CatalogueSnapshotFolderTests
    {
        private static CatalogueSnapshot Snapshot()
        {
            return new CatalogueSnapshot(["public", "fluxnova"], ["plpgsql"],
                [
                    new CatalogueRelationRow("public", "T", 'r', null, null, null, null, [], "the table"),
                    new CatalogueRelationRow("public", "P", 'p', null, null, null, "HASH (\"k\")", [], null),
                    new CatalogueRelationRow("public", "P_0", 'r', "public", "P",
                        "FOR VALUES WITH (modulus 2, remainder 0)", null, ["fillfactor=70"], null)
                ],
                [
                    new CatalogueColumnRow("public", "T", 1, "Id", "bigint", true, null, 'a', '\0', "identity"),
                    new CatalogueColumnRow("public", "T", 2, "Name", "character varying(64)", true,
                        "'x'::character varying", '\0', '\0', null),
                    new CatalogueColumnRow("public", "T", 3, "Calc", "integer", false, "(\"Id\" * 2)", '\0', 's', null),
                    new CatalogueColumnRow("public", "P", 1, "k", "text", false, null, '\0', '\0', null)
                ],
                [
                    new CatalogueConstraintRow("public", "T", "PK_T", "PRIMARY KEY (\"Id\")"),
                    new CatalogueConstraintRow("public", "T", "CK_T", "CHECK ((\"Id\" > 0))")
                ],
                [
                    new CatalogueIndexRow("public", "T", "IX_T_Name",
                        "CREATE INDEX \"IX_T_Name\" ON public.\"T\" USING btree (\"Name\") WHERE (\"Id\" > 0)",
                        true, "index comment")
                ]);
        }

        private static PostgresSchemaDescriptionRows Rows(string application)
        {
            return new PostgresSchemaDescriptionRows(
                application == "public" ? ["public", "fluxnova"] : [application, "public", "fluxnova"], ["plpgsql"],
                [
                    new PostgresSchemaDescriptionRelationRow(application, "T", "r", null, null, null, null, null,
                        "the table"),
                    new PostgresSchemaDescriptionRelationRow(application, "P", "p", null, null, null, "HASH (\"k\")",
                        null, null),
                    new PostgresSchemaDescriptionRelationRow(application, "P_0", "r", application, "P",
                        "FOR VALUES WITH (modulus 2, remainder 0)", null, "fillfactor=70", null)
                ],
                [
                    new PostgresSchemaDescriptionColumnRow(application, "T", 1, "Id", "bigint", true, null, "a", "",
                        "identity"),
                    new PostgresSchemaDescriptionColumnRow(application, "P", 1, "k", "text", false, null, "", "", null)
                ],
                [new PostgresSchemaDescriptionConstraintRow(application, "T", "PK_T", "PRIMARY KEY (\"Id\")")],
                [
                    new PostgresSchemaDescriptionIndexRow(application, "T", "IX_T_Id",
                        $"CREATE INDEX \"IX_T_Id\" ON {application}.\"T\" USING btree (\"Id\") WHERE (\"Id\" > 0)",
                        true,
                        "index comment")
                ],
                application);
        }

        [Fact]
        public void ADatabaseInTheJubeSchemaFoldsToTheSameDescriptionAsOneInPublic()
        {
            var logical = CatalogueSnapshotFolder.Fold(CatalogueSnapshotMapper.Map(Rows("public")));
            var renamed = CatalogueSnapshotFolder.Fold(CatalogueSnapshotMapper.Map(Rows("jube")));

            renamed.Unhandled.Should().BeEmpty();
            renamed.Schemas.Should().Equal(logical.Schemas);
            SchemaComparer.Compare(logical, renamed).Should().BeEmpty();
            SchemaComparer.Compare(renamed, logical).Should().BeEmpty();
        }

        [Fact]
        public void ACatalogueSnapshotFoldsToTheDescriptionTheSameFactsWouldHaveGivenFromMigrations()
        {
            var live = CatalogueSnapshotFolder.Fold(Snapshot());

            var migrated = FoldSql.Fold("CREATE SCHEMA fluxnova", "CREATE EXTENSION plpgsql",
                """CREATE TABLE "T" ("Id" bigint GENERATED ALWAYS AS IDENTITY, "Name" varchar(64) NOT NULL DEFAULT 'x', "Calc" integer GENERATED ALWAYS AS ("Id" * 2) STORED)""",
                """ALTER TABLE "T" ADD CONSTRAINT "PK_T" PRIMARY KEY ("Id")""",
                """ALTER TABLE "T" ADD CONSTRAINT "CK_T" CHECK ("Id" > 0)""",
                """CREATE INDEX "IX_T_Name" ON "T" ("Name") WHERE "Id" > 0""",
                """COMMENT ON INDEX "IX_T_Name" IS 'index comment'""", """COMMENT ON TABLE "T" IS 'the table'""",
                """COMMENT ON COLUMN "T"."Id" IS 'identity'""",
                """CREATE TABLE "P" ("k" text) PARTITION BY HASH ("k")""",
                """CREATE TABLE "P_0" PARTITION OF "P" FOR VALUES WITH (MODULUS 2, REMAINDER 0) WITH (fillfactor = 70)""");

            live.Unhandled.Should().BeEmpty();
            SchemaComparer.Compare(migrated, live).Should().BeEmpty();
        }

        [Fact]
        public void AnIndexTheCatalogueHasAndTheMigrationsLackIsADifference()
        {
            var live = CatalogueSnapshotFolder.Fold(Snapshot());

            var differences =
                SchemaComparer.Compare(FoldSql.Fold("CREATE SCHEMA fluxnova", "CREATE EXTENSION plpgsql"), live);

            differences.Select(d => d.Facet).Should().Contain(DifferenceFacet.Relation);
            differences.Should().OnlyContain(d => d.Expected == "(absent)" || d.Facet != DifferenceFacet.Relation);
        }
    }
}