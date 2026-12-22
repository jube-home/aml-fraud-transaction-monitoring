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
using Xunit;

namespace Jube.Test.Schema.DoBlocks
{
    [Trait("Category", "Unit")]
    public sealed class ExpressionSemanticsTests
    {
        private static string Truth(string condition, string declarations = "")
        {
            var executed = DoBlockHarness.Executed($"""
                                                    DECLARE {declarations} flag boolean;
                                                    BEGIN
                                                        IF {condition} THEN
                                                            EXECUTE 'T';
                                                        ELSE
                                                            EXECUTE 'F';
                                                        END IF;
                                                    END
                                                    """);

            return executed.Single();
        }

        [Theory]
        [InlineData("1 = 1", "T")]
        [InlineData("1 = 2", "F")]
        [InlineData("1 <> 2", "T")]
        [InlineData("2 > 1 AND 1 < 2", "T")]
        [InlineData("2 >= 2 AND 2 <= 2", "T")]
        [InlineData("'a' = 'a'", "T")]
        [InlineData("'a' = 'A'", "F")]
        [InlineData("'a' || 'b' = 'ab'", "T")]
        [InlineData("1 + 2 = 3", "T")]
        [InlineData("5 - 2 = 3", "T")]
        [InlineData("-7 < 0", "T")]
        public void ComparisonsAndArithmeticFollowPostgres(string condition, string expected)
        {
            Truth(condition).Should().Be(expected);
        }

        [Theory]
        [InlineData("NULL = NULL", "F")]
        [InlineData("NULL IS NULL", "T")]
        [InlineData("1 IS NOT NULL", "T")]
        [InlineData("NULL = 1 OR true", "T")]
        [InlineData("NULL = 1 AND false", "F")]
        [InlineData("NOT (NULL = 1)", "F")]
        [InlineData("(NULL = 1) IS NULL", "T")]
        [InlineData("true AND NULL = 1", "F")]
        public void AnUnknownConditionTakesTheElseBranchAndThreeValuedLogicHolds(string condition, string expected)
        {
            Truth(condition).Should().Be(expected);
        }

        [Theory]
        [InlineData("'b' IN ('a', 'b')", "T")]
        [InlineData("'c' IN ('a', 'b')", "F")]
        [InlineData("'c' NOT IN ('a', 'b')", "T")]
        [InlineData("'a' NOT IN ('a', 'b')", "F")]
        [InlineData("'c' NOT IN ('a', NULL)", "F")]
        [InlineData("'a' IN ('a', NULL)", "T")]
        public void InListsFollowPostgresIncludingNulls(string condition, string expected)
        {
            Truth(condition).Should().Be(expected);
        }

        [Theory]
        [InlineData("'Redis' LIKE '%edi%'", "T")]
        [InlineData("'Redis' NOT LIKE '%edi%'", "F")]
        [InlineData("'Redis' ~ '^Redis'", "T")]
        [InlineData("'Redis' !~ 'x'", "T")]
        [InlineData("position('b' IN 'abc') = 2", "T")]
        [InlineData("position('z' IN 'abc') = 0", "T")]
        [InlineData("left('abcdef', 2) = 'ab'", "T")]
        [InlineData("left('abcdef', -2) = 'abcd'", "T")]
        [InlineData("left('abc', 10) = 'abc'", "T")]
        [InlineData("left('abc', -10) = ''", "T")]
        [InlineData("lower('AbC') = 'abc'", "T")]
        [InlineData("upper('AbC') = 'ABC'", "T")]
        [InlineData("replace('aaa', 'a', 'bb') = 'bbbbbb'", "T")]
        [InlineData("replace('abc', '', 'x') = 'abc'", "T")]
        [InlineData("replace(NULL, 'a', 'b') IS NULL", "T")]
        [InlineData("coalesce(NULL, 'x') = 'x'", "T")]
        [InlineData("greatest(1, 5, 3) = 5", "T")]
        [InlineData("least(4, 2, 3) = 2", "T")]
        [InlineData("current_schema() = 'public'", "T")]
        [InlineData("regexp_replace('RedisX', 'Redis', 'Resp') = 'RespX'", "T")]
        [InlineData("regexp_replace('aXbX', 'X', '-', 'g') = 'a-b-'", "T")]
        [InlineData("format('%s-%s', 'a', 'b') = 'a-b'", "T")]
        [InlineData("'12'::integer = 12", "T")]
        [InlineData("12::text = '12'", "T")]
        public void TheFunctionsTheMigrationsUseGiveWhatPostgresGives(string condition, string expected)
        {
            Truth(condition).Should().Be(expected);
        }

        [Fact]
        public void AnArrayLiteralHoldsItsElementsInOrder()
        {
            DoBlockHarness.Executed("""
                                    DECLARE a text[] := ARRAY['x', 'y']; item text;
                                    BEGIN
                                        FOREACH item IN ARRAY a LOOP EXECUTE item; END LOOP;
                                    END
                                    """).Should().Equal("x", "y");
        }

        [Fact]
        public void AStrictFunctionGivenANullGivesNullWithoutRunning()
        {
            Truth("left(NULL, 2) IS NULL AND lower(NULL) IS NULL AND position(NULL IN 'a') IS NULL").Should().Be("T");
        }

        [Theory]
        [InlineData("1 = 'a'")]
        [InlineData("'a' < 'b'")]
        [InlineData("true < 1")]
        [InlineData("unknown_function(1) = 1")]
        [InlineData("1 / 0 = 1")]
        public void ComparisonsAcrossKindsOrOfUnsupportedKindAreRefusedNotGuessed(string condition)
        {
            var act = () => Truth(condition);

            act.Should().Throw<Xunit.Sdk.XunitException>();
        }

        [Fact]
        public void ToRegclassParsesQuotedNamesWithDoubledQuotesAndRefusesMoreThanTwoParts()
        {
            DoBlockHarness.Executed("""
                                    BEGIN
                                        IF to_regclass('public."A""B"') IS NOT NULL THEN EXECUTE 'found'; END IF;
                                        IF to_regclass('"public"."A""B"') IS NOT NULL THEN EXECUTE 'found2'; END IF;
                                        IF to_regclass('  public."A""B"  ') IS NOT NULL THEN EXECUTE 'found3'; END IF;
                                    END
                                    """, """CREATE TABLE "A""B" ("Id" int)""").Should()
                .Equal("found", "found2", "found3");

            DoBlockHarness.Reason("BEGIN IF to_regclass('a.b.c') IS NOT NULL THEN EXECUTE 'x'; END IF; END")
                .Should().Contain("relation name");
        }

        [Fact]
        public void ToRegclassOfASchemaQualifiedNameLooksOnlyInThatSchema()
        {
            const string body = """
                                BEGIN
                                    IF to_regclass('s1."T"') IS NOT NULL THEN EXECUTE 's1'; END IF;
                                    IF to_regclass('s2."T"') IS NOT NULL THEN EXECUTE 's2'; END IF;
                                    IF to_regclass('"T"') IS NOT NULL THEN EXECUTE 'search'; END IF;
                                END
                                """;

            DoBlockHarness.Executed(body, "CREATE SCHEMA s1", "CREATE SCHEMA s2", """CREATE TABLE s1."T" ("Id" int)""")
                .Should().Equal("s1");
        }
    }
}