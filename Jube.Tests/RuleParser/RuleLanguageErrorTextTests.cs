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
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Parser;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed partial class RuleLanguageErrorTextTests
    {
        private static readonly Regex[] forbidden =
        [
            PathPattern(), JubeFramePattern(), SystemExceptionPattern(), NpgsqlPattern(), ConnectionPattern(),
            WrapperSourcePattern(), LineMarkerPattern()
        ];

        [GeneratedRegex(@"[A-Za-z]:\\|/home/|/usr/|\.cs\b|\.dll\b")]
        private static partial Regex PathPattern();

        [GeneratedRegex(@"\bat Jube\.")]
        private static partial Regex JubeFramePattern();

        [GeneratedRegex(@"System\.[A-Za-z.]*Exception")]
        private static partial Regex SystemExceptionPattern();

        [GeneratedRegex("Npgsql|PostgresException")]
        private static partial Regex NpgsqlPattern();

        [GeneratedRegex("(?i)(Host|Password|Username)=")]
        private static partial Regex ConnectionPattern();

        [GeneratedRegex(@"Public (Shared )?Function Match|Public Class \w+|CursorPass")]
        private static partial Regex WrapperSourcePattern();

        [GeneratedRegex(@"^Line -\d+:", RegexOptions.Multiline)]
        private static partial Regex LineMarkerPattern();

        public static IEnumerable<object[]> Refusals()
        {
            List<(string Id, int Type, string Text)> texts =
            [
                .. RuleLanguageRejectionTests.RefusedWords()
                    .Select(r => ((string)r[0], RuleParse.ActivationRule, (string)r[1])),
                .. RuleLanguageRejectionTests.OddWhitespace()
                    .Select(r => ((string)r[0], RuleParse.ActivationRule, (string)r[1])),
                .. RuleLanguageRejectionTests.OptionStrict()
                    .Select(r => ((string)r[0], (int)r[1], (string)r[2])),
                .. RuleLanguageRejectionTests.UnknownNames()
                    .Select(r => ((string)r[0], RuleParse.ActivationRule, (string)r[1])),
                .. RuleLanguageRejectionTests.Structures()
                    .Select(r => ((string)r[0], RuleParse.ActivationRule, (string)r[1])),
                .. RuleLanguageRejectionTests.DanglingReferences()
                    .Select(r => ((string)r[0], RuleParse.ActivationRule, (string)r[1])),
                .. RuleLanguageSmugglingTests.HostileLiterals()
                    .Select(r => ((string)r[0], RuleParse.ActivationRule, (string)r[1])),
                .. RuleLanguageSmugglingTests.WrapperEscapes()
                    .Select(r => ((string)r[0], (int)r[1], (string)r[2])),
                .. RuleLanguageSmugglingTests.AllowedWordAbuse()
                    .Select(r => ((string)r[0], (int)r[1], (string)r[2])),
                .. RuleLanguageTokenEdgeTests.Encodings()
                    .Select(r => ((string)r[0], RuleParse.ActivationRule, (string)r[1])),
                .. RuleLanguageLoopTests.LoopsInEveryKind()
                    .Select(r => ((string)r[0], (int)r[1], (string)r[2]))
            ];

            return texts.Select(t => new object[] { t.Id, t.Type, t.Text });
        }

        [Fact]
        public void TheSweepCoversEveryRefusalGroup()
        {
            Refusals().Count().Should().BeGreaterThan(120);
        }

        [Theory]
        [MemberData(nameof(Refusals))]
        public void ARefusalNeverCarriesInternalDetail(string id, int type, string text)
        {
            var result = RuleLanguageRunner.Parse(text, type);

            result.Compiled.Should().BeFalse(id);

            foreach (var message in result.ErrorSpans.Select(e => e.Message).Append(result.Message))
            {
                foreach (var pattern in forbidden)
                {
                    pattern.IsMatch(message ?? string.Empty).Should().BeFalse($"{id}: {message} matches {pattern}");
                }
            }

            result.ErrorSpans.Should().OnlyContain(e => e.Line >= 0, id);
        }
    }
}