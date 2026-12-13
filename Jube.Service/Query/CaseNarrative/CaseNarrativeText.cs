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

using System.Text.RegularExpressions;

namespace Jube.Service.Query.CaseNarrative
{
    public static partial class CaseNarrativeText
    {
        public const int TargetWords = 350;
        public const double DefaultSlippage = 0.2;

        [GeneratedRegex(@"^\s*([-*_]\s*){3,}\s*$",
            RegexOptions.CultureInvariant | RegexOptions.Multiline)]
        private static partial Regex Rule();

        [GeneratedRegex(@"^\s{0,3}#{1,6}\s+",
            RegexOptions.CultureInvariant | RegexOptions.Multiline)]
        private static partial Regex Heading();

        [GeneratedRegex(@"(\*\*|__)(.+?)\1",
            RegexOptions.CultureInvariant)]
        private static partial Regex Emphasis();

        [GeneratedRegex(@"\n{3,}",
            RegexOptions.CultureInvariant)]
        private static partial Regex Blanks();

        [GeneratedRegex(@"^\s*([-*•]|\d+[.)])\s+",
            RegexOptions.CultureInvariant | RegexOptions.Multiline)]
        private static partial Regex Bullet();

        private const string SpeakerVerb =
            "am|have|will|would|could|cannot|found|used|think|believe|see|saw|need|want|looked|checked|reviewed|ran|asked|noticed|recommend|suggest|assume|don't|didn't|haven't|can't|couldn't|won't|wouldn't|should|also|then";

        [GeneratedRegex(
            @"^\s*(here'?s|here is|below is|sure\b|certainly|of course|i(?:['\u2019]\p{L}+|\s+(?:" + SpeakerVerb +
            @")\b)|let me|note:|worth flagging|next step|one practical|a practical next|the analyst came back|the analyst returned|the specialist (?:agent|found|returned|reported|came back))",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Multiline)]
        private static partial Regex Aside();

        [GeneratedRegex(
            @"\bI['\u2019](?:m|ve|ll|d)\b|\bI\s+(?:" + SpeakerVerb +
            @")\b|(?<![\p{L}'\u2019-])(?:me|my|myself|we|our)\b|(?:^|(?<=[.!?:]\s+))(?:Me|My|Myself|We|Our)\b",
            RegexOptions.CultureInvariant | RegexOptions.Multiline)]
        private static partial Regex FirstPerson();

        [GeneratedRegex(
            @"\b(case analyst|tool call|tool result|as an AI|the tools? (returned|reported|gave|found|showed|did not|could not)|tools? (returned|reported|gave)|specialist agent|the specialist (found|returned|reported|said|gave|came back|replied))\b",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
        private static partial Regex Machinery();

        public static string Clean(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            var cleaned = text.Replace("\r\n", "\n").Replace('\r', '\n');

            cleaned = Rule().Replace(cleaned, string.Empty);
            cleaned = Heading().Replace(cleaned, string.Empty);
            cleaned = Emphasis().Replace(cleaned, "$2");
            cleaned = string.Join('\n', cleaned.Split('\n').Select(line => line.TrimEnd()));
            cleaned = Blanks().Replace(cleaned, "\n\n");

            return cleaned.Trim();
        }

        public static int AllowedWords(double slippage)
        {
            var share = double.IsNaN(slippage) ? DefaultSlippage : Math.Clamp(slippage, 0, 1);

            return (int)Math.Floor(TargetWords * (1 + share));
        }

        public static IReadOnlyList<string> Problems(string text, double slippage = DefaultSlippage)
        {
            var problems = new List<string>();

            if (string.IsNullOrWhiteSpace(text))
            {
                problems.Add("it was empty");

                return problems;
            }

            var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

            if (words > AllowedWords(slippage))
            {
                problems.Add($"it ran to {words} words where under {TargetWords} were asked for");
            }

            if (text.Contains("```", StringComparison.Ordinal))
            {
                problems.Add("it contained a code block");
            }

            if (Bullet().IsMatch(text))
            {
                problems.Add("it used bullet points or numbered lists");
            }

            if (FirstPerson().IsMatch(text) || Machinery().IsMatch(text))
            {
                problems.Add(
                    "it spoke in the first person or described the tools or the analyst agent instead of describing the case");
            }

            if (Aside().IsMatch(text))
            {
                problems.Add(
                    "it contained a greeting, a comment on the work or a note to the reader instead of only the narrative");
            }

            return problems;
        }
    }
}