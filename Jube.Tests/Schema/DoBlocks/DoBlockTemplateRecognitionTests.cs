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
using Jube.Schema.DoBlocks.Models;
using Xunit;

namespace Jube.Test.Schema.DoBlocks
{
    [Trait("Category", "Unit")]
    public sealed class DoBlockTemplateRecognitionTests
    {
        [Fact]
        public void AnIfThatGuardsAFormattedExecuteIsTheGuardedDynamicStatementTemplate()
        {
            DoBlockHarness.Evaluate("""
                                    BEGIN
                                        IF to_regclass('public."T"') IS NOT NULL THEN
                                            EXECUTE format('COMMENT ON TABLE public."T" IS %L', 'x');
                                        END IF;
                                    END
                                    """, out _).Template.Should().Be(DoBlockTemplate.GuardedDynamicStatement);
        }

        [Fact]
        public void AnIfThatGuardsLiteralDdlIsTheGuardedLiteralStatementTemplate()
        {
            DoBlockHarness.Evaluate("""
                                    BEGIN
                                        IF to_regclass('public."T"') IS NOT NULL THEN
                                            COMMENT ON TABLE public."T" IS 'x';
                                        END IF;
                                    END
                                    """, out _).Template.Should().Be(DoBlockTemplate.GuardedLiteralStatement);
        }

        [Fact]
        public void LiteralDdlWithNoGuardIsTheLiteralStatementsTemplate()
        {
            DoBlockHarness.Evaluate("""BEGIN COMMENT ON TABLE public."T" IS 'x'; END""", out _).Template
                .Should().Be(DoBlockTemplate.LiteralStatements);
        }

        [Fact]
        public void AnyLoopIsTheCatalogueLoopTemplate()
        {
            DoBlockHarness.Evaluate("""
                                    DECLARE r record;
                                    BEGIN
                                        FOR r IN SELECT table_name FROM information_schema.columns WHERE column_name = 'Deleted' LOOP
                                            EXECUTE format('COMMENT ON COLUMN public.%I."Deleted" IS %L', r.table_name, 'x');
                                        END LOOP;
                                    END
                                    """, out _).Template.Should().Be(DoBlockTemplate.CatalogueLoop);

            DoBlockHarness.Evaluate("""
                                    DECLARE known text[] := ARRAY['a']; item text;
                                    BEGIN
                                        FOREACH item IN ARRAY known LOOP
                                            EXECUTE item;
                                        END LOOP;
                                    END
                                    """, out _).Template.Should().Be(DoBlockTemplate.CatalogueLoop);
        }

        [Fact]
        public void ASelectIntoAVariableIsTheScalarLookupTemplate()
        {
            DoBlockHarness.Evaluate("""
                                    DECLARE existing text;
                                    BEGIN
                                        SELECT col_description('public."T"'::regclass, a.attnum) INTO existing
                                        FROM pg_attribute a WHERE a.attrelid = 'public."T"'::regclass AND a.attname = 'A';
                                        IF existing IS NOT NULL THEN
                                            EXECUTE format('COMMENT ON COLUMN public."T"."A" IS %L', existing || '!');
                                        END IF;
                                    END
                                    """, out _, """CREATE TABLE "T" ("A" int)""",
                    """COMMENT ON COLUMN "T"."A" IS 'x'""")
                .Template.Should().Be(DoBlockTemplate.ScalarLookup);
        }

        [Fact]
        public void TheTemplateIsDecidedByTheShapeOfTheBlockNotByWhetherTheGuardHeld()
        {
            const string body = """
                                BEGIN
                                    IF to_regclass('public."T"') IS NOT NULL THEN
                                        EXECUTE format('COMMENT ON TABLE public."T" IS %L', 'x');
                                    END IF;
                                END
                                """;

            DoBlockHarness.Evaluate(body, out var executed, """CREATE TABLE "T" ("A" int)""").Template
                .Should().Be(DoBlockTemplate.GuardedDynamicStatement);

            executed.Should().HaveCount(1);

            DoBlockHarness.Evaluate(body, out var none).Template.Should().Be(DoBlockTemplate.GuardedDynamicStatement);

            none.Should().BeEmpty();
        }
    }
}