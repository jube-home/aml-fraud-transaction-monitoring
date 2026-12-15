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

using FluentAssertions;
using Xunit;

namespace Jube.Test.Schema.DoBlocks
{
    [Trait("Category", "Unit")]
    public sealed class LoopAndFlowTests
    {
        [Fact]
        public void ForeachOverAnArrayRunsTheBodyOncePerElementInOrder()
        {
            DoBlockHarness.Executed("""
                                    DECLARE
                                        known text[] := ARRAY['RedisA', 'RedisB', 'RedisC'];
                                        item text;
                                    BEGIN
                                        FOREACH item IN ARRAY known LOOP
                                            EXECUTE format('ALTER TABLE public.%I RENAME TO %I', item, replace(item, 'Redis', 'Resp'));
                                        END LOOP;
                                    END
                                    """).Should().Equal("ALTER TABLE public.\"RedisA\" RENAME TO \"RespA\"",
                "ALTER TABLE public.\"RedisB\" RENAME TO \"RespB\"",
                "ALTER TABLE public.\"RedisC\" RENAME TO \"RespC\"");
        }

        [Fact]
        public void ContinueSkipsTheRestOfTheIterationAndExitLeavesTheLoop()
        {
            DoBlockHarness.Executed("""
                                    DECLARE
                                        known text[] := ARRAY['a', 'skip', 'b', 'stop', 'c'];
                                        item text;
                                    BEGIN
                                        FOREACH item IN ARRAY known LOOP
                                            IF item = 'skip' THEN
                                                CONTINUE;
                                            END IF;
                                            IF item = 'stop' THEN
                                                EXIT;
                                            END IF;
                                            EXECUTE item;
                                        END LOOP;
                                    END
                                    """).Should().Equal("a", "b");
        }

        [Fact]
        public void ExitWhenAndContinueWhenTakeTheirConditionFromTheText()
        {
            DoBlockHarness.Executed("""
                                    DECLARE
                                        known text[] := ARRAY['a', 'skip', 'b', 'stop', 'c'];
                                        item text;
                                    BEGIN
                                        FOREACH item IN ARRAY known LOOP
                                            CONTINUE WHEN item = 'skip';
                                            EXIT WHEN item = 'stop';
                                            EXECUTE item;
                                        END LOOP;
                                    END
                                    """).Should().Equal("a", "b");
        }

        [Fact]
        public void AWhileLoopRunsUntilItsConditionFails()
        {
            DoBlockHarness.Executed("""
                                    DECLARE n integer := 0;
                                    BEGIN
                                        WHILE n < 3 LOOP
                                            n := n + 1;
                                            EXECUTE 'SELECT ' || n;
                                        END LOOP;
                                    END
                                    """).Should().Equal("SELECT 1", "SELECT 2", "SELECT 3");
        }

        [Fact]
        public void AWhileLoopThatNeverEndsIsRefusedRatherThanHung()
        {
            DoBlockHarness.Reason("DECLARE n integer := 0; BEGIN WHILE n >= 0 LOOP n := n + 1; END LOOP; END").Should()
                .Contain("did not finish");
        }

        [Fact]
        public void NestedLoopsSeeTheOuterVariable()
        {
            DoBlockHarness.Executed("""
                                    DECLARE
                                        outer_items text[] := ARRAY['x', 'y'];
                                        inner_items text[] := ARRAY['1', '2'];
                                        a text;
                                        b text;
                                    BEGIN
                                        FOREACH a IN ARRAY outer_items LOOP
                                            FOREACH b IN ARRAY inner_items LOOP
                                                EXECUTE a || b;
                                            END LOOP;
                                        END LOOP;
                                    END
                                    """).Should().Equal("x1", "x2", "y1", "y2");
        }

        [Fact]
        public void ARecordFieldNamedInTheLoopBodyIsTheColumnOfTheCurrentRow()
        {
            DoBlockHarness.Executed("""
                                    DECLARE r record;
                                    BEGIN
                                        FOR r IN SELECT table_name AS t, column_name AS c FROM information_schema.columns WHERE table_name = 'T' LOOP
                                            EXECUTE format('%s.%s', r.t, r.c);
                                        END LOOP;
                                    END
                                    """, """CREATE TABLE "T" ("A" int, "B" int)""").Should().Equal("T.A", "T.B");
        }

        [Fact]
        public void ARecordFieldThatIsNotAColumnOfTheQueryIsRefused()
        {
            DoBlockHarness.Reason("""
                                  DECLARE r record;
                                  BEGIN
                                      FOR r IN SELECT table_name FROM information_schema.columns WHERE table_name = 'T' LOOP
                                          EXECUTE r.nothing;
                                      END LOOP;
                                  END
                                  """, """CREATE TABLE "T" ("A" int)""").Should().Contain("nothing");
        }

        [Fact]
        public void ALoopOverAnEmptyResultRunsNeverButStillEvaluates()
        {
            var evaluation = DoBlockHarness.Evaluate("""
                                                     DECLARE r record;
                                                     BEGIN
                                                         FOR r IN SELECT table_name FROM information_schema.columns WHERE column_name = 'Missing' LOOP
                                                             EXECUTE r.table_name;
                                                         END LOOP;
                                                     END
                                                     """, out var executed);

            evaluation.Status.Should().Be(Jube.Schema.DoBlocks.Models.DoBlockStatus.Evaluated);
            executed.Should().BeEmpty();
        }

        [Fact]
        public void ScalarLookupIntoAVariableThenGuardedExecuteMakesTheStatementDependOnTheCommentAtThatPoint()
        {
            const string body = """
                                DECLARE existing text;
                                BEGIN
                                    SELECT col_description('public."T"'::regclass, a.attnum) INTO existing
                                    FROM pg_attribute a
                                    WHERE a.attrelid = 'public."T"'::regclass AND a.attname = 'A';

                                    IF existing IS NOT NULL AND position('new' IN existing) = 0 THEN
                                        EXECUTE format('COMMENT ON COLUMN public."T"."A" IS %L', replace(existing, 'old', 'old and new'));
                                    END IF;
                                END
                                """;

            DoBlockHarness.Executed(body, """CREATE TABLE "T" ("A" int)""",
                    """COMMENT ON COLUMN "T"."A" IS 'It is old.'""")
                .Should().Equal("COMMENT ON COLUMN public.\"T\".\"A\" IS 'It is old and new.'");

            DoBlockHarness.Executed(body, """CREATE TABLE "T" ("A" int)""",
                    """COMMENT ON COLUMN "T"."A" IS 'It is old and new.'""")
                .Should().BeEmpty();

            DoBlockHarness.Executed(body, """CREATE TABLE "T" ("A" int)""").Should().BeEmpty();
        }

        [Fact]
        public void ALookupInDataThatTheModelDoesNotHoldMakesTheVariableUnknownAndUsingItIsRefused()
        {
            DoBlockHarness.Executed("""
                                    DECLARE v integer;
                                    BEGIN
                                        SELECT "Id" INTO v FROM "CaseWorkflow" LIMIT 1;
                                        EXECUTE 'SELECT 1';
                                    END
                                    """).Should().Equal("SELECT 1");

            DoBlockHarness.Reason("""
                                  DECLARE v integer;
                                  BEGIN
                                      SELECT "Id" INTO v FROM "CaseWorkflow" LIMIT 1;
                                      EXECUTE 'SELECT ' || v;
                                  END
                                  """).Should().Contain("v");
        }

        [Fact]
        public void AnAssignmentTheModelCannotComputeMakesTheVariableUnknownAndUsingItIsRefused()
        {
            DoBlockHarness.Reason("""
                                  DECLARE v text := pg_temp.something();
                                  BEGIN
                                      EXECUTE v;
                                  END
                                  """).Should().Contain("v");
        }

        [Fact]
        public void AConditionTheModelCannotComputeIsRefusedNotSkipped()
        {
            DoBlockHarness.Reason("BEGIN IF pg_temp.seed_skip('x') THEN RETURN; END IF; EXECUTE 'SELECT 1'; END")
                .Should().Contain("pg_temp");
        }

        [Fact]
        public void ADynamicStatementThatIsNullIsRefused()
        {
            DoBlockHarness.Reason("DECLARE v text; BEGIN EXECUTE v; END").Should().Contain("EXECUTE");
        }

        [Fact]
        public void AnExceptionHandlerIsRefused()
        {
            DoBlockHarness.Reason("BEGIN EXECUTE 'SELECT 1'; EXCEPTION WHEN OTHERS THEN NULL; END").Should()
                .NotBeEmpty();
        }

        [Fact]
        public void AnIntegerForLoopIsRefusedBecauseNoSchemaBlockNeedsOne()
        {
            DoBlockHarness.Reason("BEGIN FOR i IN 1..3 LOOP EXECUTE 'SELECT 1'; END LOOP; END").Should()
                .Contain("FOR over");
        }

        [Fact]
        public void ABlockThatIsNotPlpgsqlIsRefused()
        {
            DoBlockHarness.Reason("THIS IS NOT PLPGSQL").Should().Contain("PL/pgSQL");
        }

        [Fact]
        public void GetDiagnosticsLeavesItsTargetUnknownAndDoesNotChangeTheSchema()
        {
            DoBlockHarness.Executed("""
                                    DECLARE n integer;
                                    BEGIN
                                        UPDATE "T" SET "A" = 1;
                                        GET DIAGNOSTICS n = ROW_COUNT;
                                        EXECUTE 'SELECT 1';
                                    END
                                    """).Should().Equal("SELECT 1");
        }
    }
}