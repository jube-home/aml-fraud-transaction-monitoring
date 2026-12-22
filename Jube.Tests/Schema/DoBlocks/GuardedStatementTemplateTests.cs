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
using Jube.Schema.DoBlocks.Models;
using Xunit;

namespace Jube.Test.Schema.DoBlocks
{
    [Trait("Category", "Unit")]
    public sealed class GuardedStatementTemplateTests
    {
        private const string TableGuard = """
                                          BEGIN
                                            IF EXISTS (SELECT 1 FROM information_schema.tables
                                                       WHERE table_schema = 'public' AND table_name = 'EntityThing') THEN
                                              EXECUTE format('COMMENT ON TABLE public."EntityThing" IS %L', 'It''s a thing.');
                                            END IF;
                                          END
                                          """;

        private const string ColumnGuard = """
                                           BEGIN
                                             IF EXISTS (SELECT 1 FROM information_schema.columns
                                                        WHERE table_schema = 'public' AND table_name = 'EntityThing'
                                                          AND column_name = 'Flag') THEN
                                               EXECUTE format('COMMENT ON COLUMN public."EntityThing"."Flag" IS %L', 'A flag.');
                                             END IF;
                                           END
                                           """;

        [Fact]
        public void AStatementGuardedByAnExistingTableIsExecutedWithItsFormatEvaluated()
        {
            var executed = DoBlockHarness.Executed(TableGuard, """CREATE TABLE "EntityThing" ("Id" int)""");

            executed.Should().Equal("COMMENT ON TABLE public.\"EntityThing\" IS 'It''s a thing.'");
        }

        [Fact]
        public void TheSameStatementGuardedByAMissingTableIsNotExecutedAndTheBlockStillEvaluates()
        {
            var evaluation =
                DoBlockHarness.Evaluate(TableGuard, out var executed, """CREATE TABLE "Other" ("Id" int)""");

            evaluation.Status.Should().Be(DoBlockStatus.Evaluated);
            executed.Should().BeEmpty();
        }

        [Fact]
        public void ATableInAnotherSchemaDoesNotSatisfyAGuardOnThePublicSchema()
        {
            var executed = DoBlockHarness.Executed(TableGuard, "CREATE SCHEMA other",
                """CREATE TABLE other."EntityThing" ("Id" int)""");

            executed.Should().BeEmpty();
        }

        [Fact]
        public void AColumnGuardIsTrueOnlyForTheNamedColumnOfTheNamedTable()
        {
            DoBlockHarness.Executed(ColumnGuard, """CREATE TABLE "EntityThing" ("Id" int, "Flag" smallint)""").Should()
                .Equal("COMMENT ON COLUMN public.\"EntityThing\".\"Flag\" IS 'A flag.'");

            DoBlockHarness.Executed(ColumnGuard, """CREATE TABLE "EntityThing" ("Id" int)""").Should().BeEmpty();
            DoBlockHarness.Executed(ColumnGuard, """CREATE TABLE "Other" ("Id" int, "Flag" smallint)""").Should()
                .BeEmpty();
        }

        [Fact]
        public void ARenameGuardedByTheOldNameExistingAndTheNewNameNotExistingRunsOnlyThen()
        {
            const string body = """
                                BEGIN
                                    IF EXISTS (SELECT 1 FROM information_schema.tables
                                               WHERE table_schema = current_schema() AND table_name = 'Old')
                                       AND NOT EXISTS (SELECT 1 FROM information_schema.tables
                                                       WHERE table_schema = current_schema() AND table_name = 'New') THEN
                                        ALTER TABLE "Old" RENAME TO "New";
                                    END IF;
                                END
                                """;

            DoBlockHarness.Executed(body, """CREATE TABLE "Old" ("Id" int)""").Should()
                .Equal("ALTER TABLE \"Old\" RENAME TO \"New\"");

            DoBlockHarness.Executed(body, """CREATE TABLE "Old" ("Id" int)""", """CREATE TABLE "New" ("Id" int)""")
                .Should().BeEmpty();

            DoBlockHarness.Executed(body, """CREATE TABLE "New" ("Id" int)""").Should().BeEmpty();
        }

        [Fact]
        public void ToRegclassIsNullForAMissingRelationAndFoldsUnquotedNamesToLowerCase()
        {
            const string body = """
                                BEGIN
                                    IF to_regclass('public."Thing"') IS NOT NULL THEN
                                        EXECUTE 'SELECT 1';
                                    END IF;
                                    IF to_regclass('public.Thing') IS NOT NULL THEN
                                        EXECUTE 'SELECT 2';
                                    END IF;
                                    IF to_regclass('public.thing') IS NOT NULL THEN
                                        EXECUTE 'SELECT 3';
                                    END IF;
                                END
                                """;

            DoBlockHarness.Executed(body, """CREATE TABLE "Thing" ("Id" int)""").Should().Equal("SELECT 1");
            DoBlockHarness.Executed(body, "CREATE TABLE thing (id int)").Should().Equal("SELECT 2", "SELECT 3");
        }

        [Fact]
        public void ToRegclassFindsAnIndexAsWellAsATable()
        {
            const string body = """
                                BEGIN
                                    IF to_regclass('public."IX_Thing_Id"') IS NOT NULL THEN
                                        EXECUTE 'SELECT 1';
                                    END IF;
                                END
                                """;

            DoBlockHarness.Executed(body, """CREATE TABLE "Thing" ("Id" int)""",
                """CREATE INDEX "IX_Thing_Id" ON "Thing" ("Id")""").Should().Equal("SELECT 1");
        }

        [Fact]
        public void LiteralStatementsWithNoGuardAreExecutedInOrder()
        {
            const string body = """
                                BEGIN
                                    ALTER TABLE "Thing" ADD COLUMN "A" int;
                                    CREATE INDEX "IX_Thing_A" ON "Thing" ("A");
                                END
                                """;

            DoBlockHarness.Executed(body).Should().Equal("ALTER TABLE \"Thing\" ADD COLUMN \"A\" int",
                "CREATE INDEX \"IX_Thing_A\" ON \"Thing\" (\"A\")");
        }

        [Fact]
        public void DataStatementsAreNotExecutedAgainstTheFold()
        {
            const string body = """
                                BEGIN
                                    UPDATE "Thing" SET "A" = 1;
                                    INSERT INTO "Thing" ("A") VALUES (1);
                                    DELETE FROM "Thing";
                                    COMMENT ON COLUMN "Thing"."A" IS 'x';
                                END
                                """;

            DoBlockHarness.Executed(body).Should().Equal("COMMENT ON COLUMN \"Thing\".\"A\" IS 'x'");
        }

        [Fact]
        public void TheBranchOfAnIfElsifElseChainThatHoldsIsTheOneRun()
        {
            const string body = """
                                DECLARE n integer := 2;
                                BEGIN
                                    IF n = 1 THEN
                                        EXECUTE 'SELECT 1';
                                    ELSIF n = 2 THEN
                                        EXECUTE 'SELECT 2';
                                    ELSE
                                        EXECUTE 'SELECT 3';
                                    END IF;
                                END
                                """;

            DoBlockHarness.Executed(body).Should().Equal("SELECT 2");
        }

        [Fact]
        public void ANullConditionTakesTheElseBranchAsPostgresDoes()
        {
            const string body = """
                                DECLARE n integer;
                                BEGIN
                                    IF n = 1 THEN
                                        EXECUTE 'SELECT 1';
                                    ELSE
                                        EXECUTE 'SELECT 2';
                                    END IF;
                                END
                                """;

            DoBlockHarness.Executed(body).Should().Equal("SELECT 2");
        }

        [Fact]
        public void ReturnEndsTheBlockAtOnce()
        {
            const string body = """
                                BEGIN
                                    EXECUTE 'SELECT 1';
                                    RETURN;
                                    EXECUTE 'SELECT 2';
                                END
                                """;

            DoBlockHarness.Executed(body).Should().Equal("SELECT 1");
        }

        [Fact]
        public void VariablesAreDeclaredAssignedAndUsedInTheStatementText()
        {
            const string body = """
                                DECLARE
                                    old_name text := 'RedisThing';
                                    new_name text;
                                BEGIN
                                    new_name := replace(old_name, 'Redis', 'Resp');
                                    EXECUTE format('ALTER TABLE public.%I RENAME TO %I', old_name, new_name);
                                    new_name := 'x' || new_name || 1;
                                    EXECUTE new_name;
                                END
                                """;

            DoBlockHarness.Executed(body).Should().Equal("ALTER TABLE public.\"RedisThing\" RENAME TO \"RespThing\"",
                "xRespThing1");
        }

        [Fact]
        public void RaiseNoticeIsIgnoredAndRaiseExceptionIsNotEvaluable()
        {
            DoBlockHarness.Executed("BEGIN RAISE NOTICE 'hello %', 1; EXECUTE 'SELECT 1'; END").Should()
                .Equal("SELECT 1");

            DoBlockHarness.Reason("BEGIN RAISE EXCEPTION 'no'; END").Should().Contain("exception");
        }

        [Fact]
        public void ALocalStatementDoesNotChangeTheFoldItIsOnlyReportedInExecuted()
        {
            var evaluation = DoBlockHarness.Evaluate(TableGuard, out var executed,
                """CREATE TABLE "EntityThing" ("Id" int)""");

            evaluation.Executed.Should().Equal(executed);
            evaluation.Template.Should().Be(DoBlockTemplate.GuardedDynamicStatement);
        }

        [Fact]
        public void TheOutcomeIsTheSameOnEveryEvaluation()
        {
            var first = DoBlockHarness.Executed(ColumnGuard,
                """CREATE TABLE "EntityThing" ("Id" int, "Flag" smallint)""");
            var second = DoBlockHarness.Executed(ColumnGuard,
                """CREATE TABLE "EntityThing" ("Id" int, "Flag" smallint)""");

            second.Should().Equal(first);
            first.Should().NotBeEmpty();
            first.Select(s => s.Length).Should().OnlyContain(l => l > 0);
        }
    }
}