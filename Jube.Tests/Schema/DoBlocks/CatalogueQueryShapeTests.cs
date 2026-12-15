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
using FluentAssertions;
using Xunit;

namespace Jube.Test.Schema.DoBlocks
{
    [Trait("Category", "Unit")]
    public sealed class CatalogueQueryShapeTests
    {
        private static readonly string[] model =
        [
            """CREATE TABLE "Parent" ("Id" integer NOT NULL, "Name" text, "Deleted" smallint, CONSTRAINT "PK_Parent" PRIMARY KEY ("Id"))""",
            """CREATE TABLE "Child" ("Id" integer NOT NULL, "ParentId" integer NOT NULL, "Deleted" smallint, CONSTRAINT "PK_Child" PRIMARY KEY ("Id"), CONSTRAINT "UQ_Child_Parent" UNIQUE ("ParentId"), CONSTRAINT "FK_Child_Parent" FOREIGN KEY ("ParentId") REFERENCES "Parent" ("Id"))""",
            """CREATE UNIQUE INDEX "IX_Child_Parent" ON "Child" ("ParentId") INCLUDE ("Deleted") WHERE "Deleted" = 0""",
            """CREATE INDEX "IX_Parent_Name" ON "Parent" ("Name" DESC)""",
            """CREATE TABLE "Events" ("Id" integer NOT NULL, "At" date NOT NULL) PARTITION BY RANGE ("At")""",
            """CREATE TABLE "CacheSetHash_0" ("Key" text, "Field" text, "ByteValue" bytea, "IntValue" integer, "FloatValue" double precision)""",
            """CREATE INDEX "IX_CacheSetHash_0_Key_Field" ON "CacheSetHash_0" ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue")""",
            """COMMENT ON TABLE "Parent" IS 'The parent.'""",
            """COMMENT ON COLUMN "Parent"."Name" IS 'The name.'""",
            """COMMENT ON INDEX "IX_Parent_Name" IS 'Index comment.'"""
        ];

        private static IReadOnlyList<string> Rows(string query, string expression)
        {
            var body = $"""
                        DECLARE r record;
                        BEGIN
                            FOR r IN {query} LOOP
                                EXECUTE format('%s', {expression});
                            END LOOP;
                        END
                        """;

            return DoBlockHarness.Executed(body, model);
        }

        [Fact]
        public void InformationSchemaTablesListsTheBaseTablesOfTheNamedSchemaInNameOrder()
        {
            Rows("SELECT table_name FROM information_schema.tables WHERE table_schema = 'public'", "r.table_name")
                .Should().Equal("CacheSetHash_0", "Child", "Events", "Parent");
        }

        [Fact]
        public void InformationSchemaTablesFiltersOnTheTableType()
        {
            Rows("SELECT table_name FROM information_schema.tables WHERE table_type = 'VIEW'", "r.table_name")
                .Should().BeEmpty();
        }

        [Fact]
        public void InformationSchemaColumnsGivesOrdinalPositionAndNullabilityInColumnOrder()
        {
            Rows(
                    "SELECT column_name, ordinal_position, is_nullable FROM information_schema.columns WHERE table_schema = 'public' AND table_name = 'Parent'",
                    "r.column_name || ':' || r.ordinal_position || ':' || r.is_nullable")
                .Should().Equal("Id:1:NO", "Name:2:YES", "Deleted:3:YES");
        }

        [Fact]
        public void EveryTableThatHasAColumnOfAGivenNameIsListed()
        {
            Rows(
                "SELECT table_name FROM information_schema.columns WHERE table_schema = 'public' AND column_name = 'Deleted'",
                "r.table_name").Should().Equal("Child", "Parent");
        }

        [Fact]
        public void PgClassWithTheNamespaceGivesRelkindRForATablePForAPartitionedTableAndIForAnIndex()
        {
            Rows(
                "SELECT c.relname FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relkind = 'p'",
                "r.relname").Should().Equal("Events");

            Rows(
                "SELECT c.relname FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relkind = 'r'",
                "r.relname").Should().Equal("CacheSetHash_0", "Child", "Parent");

            Rows(
                    "SELECT c.relname FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relkind IN ('i', 'S')",
                    "r.relname").Should().Contain([
                    "IX_Child_Parent", "IX_Parent_Name", "PK_Child", "PK_Parent", "UQ_Child_Parent"
                ])
                .And.NotContain("Parent");
        }

        [Fact]
        public void PgAttributeOfARegclassGivesTheColumnsInOrderAndNeverADroppedOne()
        {
            Rows(
                "SELECT a.attname, a.attnum FROM pg_attribute a WHERE a.attrelid = 'public.\"Parent\"'::regclass AND a.attnum > 0 AND NOT a.attisdropped",
                "r.attname || '=' || r.attnum").Should().Equal("Id=1", "Name=2", "Deleted=3");
        }

        [Fact]
        public void PgAttributeOfAnIndexGivesItsKeysThenItsIncludedColumns()
        {
            Rows("SELECT a.attname FROM pg_attribute a WHERE a.attrelid = 'public.\"IX_Child_Parent\"'::regclass",
                "r.attname").Should().Equal("ParentId", "Deleted");
        }

        [Fact]
        public void PgConstraintOfARegclassGivesTheNameAndTheTypeLetter()
        {
            Rows("SELECT k.conname, k.contype FROM pg_constraint k WHERE k.conrelid = 'public.\"Child\"'::regclass",
                    "r.conname || '=' || r.contype").Should()
                .BeEquivalentTo("PK_Child=p", "UQ_Child_Parent=u", "FK_Child_Parent=f");
        }

        [Fact]
        public void PgIndexJoinedToPgClassNamesTheIndexesOfATable()
        {
            Rows(
                "SELECT c.relname FROM pg_index i JOIN pg_class c ON c.oid = i.indexrelid WHERE i.indrelid = 'public.\"Child\"'::regclass",
                "r.relname").Should().BeEquivalentTo("IX_Child_Parent", "PK_Child", "UQ_Child_Parent");
        }

        [Fact]
        public void PgIndexesGivesTheDefinitionOfAPlainIndexAsPostgresPrintsIt()
        {
            Rows(
                    "SELECT indexname, indexdef FROM pg_indexes WHERE schemaname = 'public' AND tablename = 'Parent' AND indexname = 'IX_Parent_Name'",
                    "r.indexdef").Should()
                .Equal("CREATE INDEX \"IX_Parent_Name\" ON public.\"Parent\" USING btree (\"Name\" DESC)");
        }

        [Fact]
        public void PgIndexesDefinitionMatchesALikeOnTheKeyAndIncludeListTheWayTheMigrationUsesIt()
        {
            Rows(
                "SELECT i.schemaname, i.indexname FROM pg_indexes i WHERE i.schemaname = 'public' AND i.tablename LIKE 'CacheSetHash\\_%' AND i.indexdef LIKE '%(\"Key\", \"Field\") INCLUDE (\"ByteValue\", \"IntValue\", \"FloatValue\")'",
                "r.schemaname || '.' || r.indexname").Should().Equal("public.IX_CacheSetHash_0_Key_Field");
        }

        [Fact]
        public void APartialIndexDefinitionEndsWithItsWhereClauseSoAKeyListLikeDoesNotMatchIt()
        {
            Rows(
                "SELECT indexname FROM pg_indexes WHERE tablename = 'Child' AND indexdef LIKE '%(\"ParentId\") INCLUDE (\"Deleted\")'",
                "r.indexname").Should().BeEmpty();

            Rows("SELECT indexname FROM pg_indexes WHERE tablename = 'Child' AND indexdef LIKE '%WHERE (%'",
                "r.indexname").Should().Equal("IX_Child_Parent");
        }

        [Fact]
        public void TheFoldDoesNotDescribeSequencesSoTheSequenceCatalogueIsEmpty()
        {
            Rows("SELECT sequencename FROM pg_sequences WHERE schemaname = 'public'", "r.sequencename").Should()
                .BeEmpty();

            Rows(
                "SELECT c.relname FROM pg_class c JOIN pg_depend d ON d.objid = c.oid AND d.classid = 'pg_class'::regclass AND d.refobjid = 'public.\"Parent\"'::regclass WHERE c.relkind = 'S'",
                "r.relname").Should().BeEmpty();
        }

        [Fact]
        public void PgDescriptionGivesATableCommentAtSubidZeroAndAColumnCommentAtItsAttnum()
        {
            Rows(
                "SELECT d.objsubid, d.description FROM pg_description d JOIN pg_class c ON c.oid = d.objoid AND d.classoid = 'pg_class'::regclass WHERE c.relname = 'Parent'",
                "r.objsubid || '=' || r.description").Should().Equal("0=The parent.", "2=The name.");
        }

        [Fact]
        public void PgDescriptionJoinedToPgAttributeNamesTheColumnOfEachColumnComment()
        {
            Rows(
                "SELECT c.relname AS table_name, a.attname AS column_name, d.description FROM pg_description d JOIN pg_class c ON c.oid = d.objoid AND d.objsubid > 0 JOIN pg_attribute a ON a.attrelid = c.oid AND a.attnum = d.objsubid JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relkind = 'r'",
                "r.table_name || '.' || r.column_name || '=' || r.description").Should().Equal("Parent.Name=The name.");
        }

        [Fact]
        public void AnIndexCommentIsAPgDescriptionRowOfTheIndexRelation()
        {
            Rows(
                "SELECT c.relname, d.description FROM pg_description d JOIN pg_class c ON c.oid = d.objoid WHERE c.relkind = 'i'",
                "r.relname || '=' || r.description").Should().Equal("IX_Parent_Name=Index comment.");
        }

        [Fact]
        public void ColDescriptionOfAColumnReturnsItsCommentAndNullForOneWithNone()
        {
            Rows(
                "SELECT a.attname FROM pg_attribute a WHERE a.attrelid = 'public.\"Parent\"'::regclass AND a.attnum > 0 AND col_description('public.\"Parent\"'::regclass, a.attnum) IS NOT NULL",
                "r.attname").Should().Equal("Name");

            Rows(
                "SELECT a.attname FROM pg_attribute a WHERE a.attrelid = 'public.\"Parent\"'::regclass AND a.attnum > 0 AND col_description('public.\"Parent\"'::regclass, a.attnum) IS NULL",
                "r.attname").Should().Equal("Id", "Deleted");
        }

        [Fact]
        public void AFreshlyBuiltDatabaseHoldsNoRowsSoTheStatisticsReadZero()
        {
            DoBlockHarness.Executed("""
                                    BEGIN
                                        IF (SELECT reltuples FROM pg_class WHERE oid = 'public."Parent"'::regclass) < 1000000 THEN
                                            EXECUTE 'SELECT 1';
                                        END IF;
                                        IF (SELECT greatest(coalesce(reltuples, 0), 0) FROM pg_class WHERE oid = 'public."Parent"'::regclass) = 0 THEN
                                            EXECUTE 'SELECT 2';
                                        END IF;
                                    END
                                    """, model).Should().Equal("SELECT 1", "SELECT 2");
        }

        [Fact]
        public void ARegclassIsPrintedQuotedWhenNeededAndQualifiedOnlyOutsideThePublicSchema()
        {
            DoBlockHarness.Executed("""
                                    BEGIN
                                        EXECUTE format('%s', 'public."Parent"'::regclass);
                                        EXECUTE format('%s', 'public.lower'::regclass);
                                        EXECUTE format('%s', 'fluxnova."Thing"'::regclass);
                                    END
                                    """, """CREATE TABLE "Parent" ("Id" int)""", "CREATE TABLE lower (id int)",
                    "CREATE SCHEMA fluxnova",
                    """CREATE TABLE fluxnova."Thing" ("Id" int)""").Should()
                .Equal("\"Parent\"", "lower", "fluxnova.\"Thing\"");
        }

        [Fact]
        public void CastingAMissingRelationToRegclassIsNotEvaluableBecauseThePostgresBlockWouldFail()
        {
            DoBlockHarness.Reason("BEGIN EXECUTE format('%s', 'public.\"Nothing\"'::regclass); END", model)
                .Should().Contain("does not exist");
        }

        [Fact]
        public void LimitStopsAfterTheFirstRows()
        {
            Rows("SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' LIMIT 2",
                    "r.table_name")
                .Should().Equal("CacheSetHash_0", "Child");
        }

        [Fact]
        public void ANameThatBothJoinedTablesHaveIsAmbiguousAndRefused()
        {
            DoBlockHarness
                .Reason(
                    "DECLARE r record; BEGIN FOR r IN SELECT oid FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace LOOP EXECUTE 'SELECT 1'; END LOOP; END",
                    model)
                .Should().Contain("ambiguous");
        }

        [Fact]
        public void RowsComeInOrderOfSchemaAndNameWhateverTheOrderTheFoldHoldsThem()
        {
            var first = Rows("SELECT relname FROM pg_class WHERE relkind = 'r'", "r.relname");
            var second = Rows("SELECT relname FROM pg_class WHERE relkind = 'r'", "r.relname");

            first.Should().Equal(second).And.BeInAscendingOrder(System.StringComparer.Ordinal);
        }

        [Fact]
        public void AVariableInTheQueryIsTheValueOfThatVariable()
        {
            DoBlockHarness.Executed("""
                                    DECLARE wanted text := 'Child'; r record;
                                    BEGIN
                                        FOR r IN SELECT column_name FROM information_schema.columns WHERE table_name = wanted AND column_name <> 'Id' LOOP
                                            EXECUTE r.column_name;
                                        END LOOP;
                                    END
                                    """, model).Should().Equal("ParentId", "Deleted");
        }

        [Theory]
        [InlineData("SELECT table_name FROM information_schema.tables GROUP BY table_name", "groupClause")]
        [InlineData("SELECT table_name FROM information_schema.tables ORDER BY table_name", "sortClause")]
        [InlineData("SELECT DISTINCT table_name FROM information_schema.tables", "distinctClause")]
        [InlineData("SELECT table_name FROM information_schema.tables LIMIT 1 OFFSET 1", "limitOffset")]
        [InlineData(
            "SELECT table_name FROM information_schema.tables UNION SELECT table_name FROM information_schema.tables",
            "Set operations")]
        public void AClauseTheModelDoesNotImplementIsRefusedByName(string query, string expected)
        {
            DoBlockHarness
                .Reason($"DECLARE r record; BEGIN FOR r IN {query} LOOP EXECUTE 'SELECT 1'; END LOOP; END", model)
                .Should().Contain(expected);
        }

        [Fact]
        public void AnOuterJoinIsRefused()
        {
            DoBlockHarness
                .Reason(
                    "DECLARE r record; BEGIN FOR r IN SELECT c.relname FROM pg_class c LEFT JOIN pg_namespace n ON n.oid = c.relnamespace LOOP EXECUTE 'SELECT 1'; END LOOP; END",
                    model)
                .Should().Contain("inner joins");
        }

        [Fact]
        public void AStarTargetIsRefused()
        {
            DoBlockHarness
                .Reason(
                    "DECLARE r record; BEGIN FOR r IN SELECT * FROM pg_class LOOP EXECUTE 'SELECT 1'; END LOOP; END",
                    model)
                .Should().Contain("star");
        }

        [Fact]
        public void ATableThatIsNotPartOfTheCatalogueModelIsRefusedByName()
        {
            DoBlockHarness
                .Reason(
                    "DECLARE r record; BEGIN FOR r IN SELECT \"Id\" FROM \"CaseWorkflow\" LOOP EXECUTE 'SELECT 1'; END LOOP; END",
                    model)
                .Should().Contain("CaseWorkflow");
        }

        [Fact]
        public void AColumnTheModelDoesNotCarryIsRefusedByName()
        {
            DoBlockHarness
                .Reason(
                    "DECLARE r record; BEGIN FOR r IN SELECT c.relowner FROM pg_class c LOOP EXECUTE 'SELECT 1'; END LOOP; END",
                    model)
                .Should().Contain("relowner");
        }

        [Fact]
        public void AFunctionThatReadsTheClockIsRefusedSoTheResultNeverDependsOnTheDate()
        {
            DoBlockHarness.Reason("BEGIN EXECUTE format('%s', now()); END", model).Should().Contain("clock");
            DoBlockHarness.Reason("BEGIN EXECUTE format('%s', current_date); END", model).Should().Contain("clock");
            DoBlockHarness.Reason("BEGIN EXECUTE format('%s', date_trunc('month', now())); END", model).Should()
                .Contain("clock");
            DoBlockHarness.Reason("BEGIN EXECUTE format('%s', gen_random_uuid()); END", model).Should()
                .Contain("chance");
        }
    }
}