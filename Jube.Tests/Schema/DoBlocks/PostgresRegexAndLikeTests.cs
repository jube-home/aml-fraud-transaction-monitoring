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
using Jube.Schema.DoBlocks.Exceptions;
using Jube.Schema.DoBlocks.Functions;
using Xunit;

namespace Jube.Test.Schema.DoBlocks
{
    [Trait("Category", "Unit")]
    public sealed class PostgresRegexAndLikeTests
    {
        [Fact]
        public void WithoutTheGlobalFlagOnlyTheFirstMatchIsReplaced()
        {
            PostgresRegex.Replace("RedisRedis", "Redis", "Resp", null).Should().Be("RespRedis");
        }

        [Fact]
        public void WithTheGlobalFlagEveryMatchIsReplaced()
        {
            PostgresRegex.Replace("RedisRedis", "Redis", "Resp", "g").Should().Be("RespResp");
        }

        [Fact]
        public void ABackslashDigitInTheReplacementIsTheCapturedGroup()
        {
            PostgresRegex.Replace("AdvancedAnalyticsInstanceVersion", "AdvancedAnalytics(Instance|TrainedModel)",
                "AskJoobyAnalytics\\1", "g").Should().Be("AskJoobyAnalyticsInstanceVersion");
        }

        [Fact]
        public void ABackslashAmpersandInTheReplacementIsTheWholeMatch()
        {
            PostgresRegex.Replace("ab", "a", "[\\&]", "g").Should().Be("[a]b");
        }

        [Fact]
        public void ADollarSignInTheReplacementIsLiteralAsItIsInPostgres()
        {
            PostgresRegex.Replace("ab", "a", "$1", "g").Should().Be("$1b");
        }

        [Fact]
        public void ADoubledBackslashInTheReplacementIsOneBackslash()
        {
            PostgresRegex.Replace("ab", "a", "\\\\", "g").Should().Be("\\b");
        }

        [Fact]
        public void ALookaheadPatternReplacesOnlyWhereItHolds()
        {
            PostgresRegex.Replace("RedisCallCounter Redisson Redis_x", "Redis(?=[A-Z_])", "Resp", "g")
                .Should().Be("RespCallCounter Redisson Resp_x");
        }

        [Fact]
        public void TheDotMatchesANewlineAsAPostgresAdvancedRegularExpressionDoesByDefault()
        {
            PostgresRegex.IsMatch("a\nb", "a.b").Should().BeTrue();
        }

        [Fact]
        public void TheTildeOperatorMatchesAnywhereInTheText()
        {
            PostgresRegex.IsMatch("xxAdvancedAnalyticsInstancexx", "AdvancedAnalytics(Instance|TrainedModel)").Should()
                .BeTrue();
            PostgresRegex.IsMatch("AdvancedAnalyticsOther", "AdvancedAnalytics(Instance|TrainedModel)").Should()
                .BeFalse();
        }

        [Theory]
        [InlineData("[[:alpha:]]")]
        [InlineData("\\mword")]
        [InlineData("a$")]
        [InlineData("(?i)abc")]
        public void APatternWhoseMeaningDiffersBetweenPostgresAndTheModelIsRefusedNotGuessed(string pattern)
        {
            var act = () => PostgresRegex.IsMatch("abc", pattern);

            act.Should().Throw<NotEvaluableException>();
        }

        [Fact]
        public void AnEscapedDollarIsAcceptedAsALiteral()
        {
            PostgresRegex.IsMatch("a$", "a\\$").Should().BeTrue();
        }

        [Fact]
        public void AnUnsupportedReplaceFlagIsRefused()
        {
            var act = () => PostgresRegex.Replace("a", "a", "b", "n");

            act.Should().Throw<NotEvaluableException>().WithMessage("*flag*");
        }

        [Theory]
        [InlineData("CacheSetHash_0", "CacheSetHash\\_%", true)]
        [InlineData("CacheSetHashX0", "CacheSetHash\\_%", false)]
        [InlineData("anything", "%", true)]
        [InlineData("abc", "a_c", true)]
        [InlineData("abbc", "a_c", false)]
        [InlineData("xRedisx", "%Redis%", true)]
        [InlineData("xRedx", "%Redis%", false)]
        [InlineData("a.c", "a.c", true)]
        [InlineData("abc", "a.c", false)]
        [InlineData("50%", "50\\%", true)]
        [InlineData("500", "50\\%", false)]
        [InlineData("line1\nline2", "line1%line2", true)]
        public void LikeFollowsPostgresWildcardsAndBackslashEscapes(string text, string pattern, bool expected)
        {
            PostgresLike.IsMatch(text, pattern).Should().Be(expected);
        }

        [Fact]
        public void LikeMatchesTheWholeTextNotAPart()
        {
            PostgresLike.IsMatch("abc", "b").Should().BeFalse();
        }

        [Fact]
        public void ALikePatternEndingInALoneEscapeIsRefused()
        {
            var act = () => PostgresLike.IsMatch("a", "a\\");

            act.Should().Throw<NotEvaluableException>();
        }
    }
}