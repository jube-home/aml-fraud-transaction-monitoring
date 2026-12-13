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
using System.Text;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis;

namespace Jube.Rag.Code
{
    internal static partial class DocCommentFormatter
    {
        public static string? Extract(SyntaxTriviaList leadingTrivia)
        {
            var docTrivia = leadingTrivia.FirstOrDefault(t =>
                t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) ||
                t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia));

            if (docTrivia == default)
            {
                return null;
            }

            string raw;
            if (docTrivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
            {
                raw = docTrivia.ToFullString().Trim();
                if (raw.StartsWith("/**", StringComparison.Ordinal))
                {
                    raw = raw[3..];
                }

                if (raw.EndsWith("*/", StringComparison.Ordinal))
                {
                    raw = raw[..^2];
                }

                raw = StarPrefix().Replace(raw, string.Empty).Trim();
            }
            else
            {
                raw = TripleSlash().Replace(docTrivia.ToFullString(), string.Empty).Trim();
            }

            if (raw.Length == 0)
            {
                return null;
            }

            raw = raw.Replace("<summary>", "\n<summary>").Trim();

            var sb = new StringBuilder();

            var summary = SimpleTag().Matches(raw).Where(m => m.Groups[1].Value == "summary");
            AppendSection(sb, "Summary", summary);

            var remarks = SimpleTag().Matches(raw).Where(m => m.Groups[1].Value == "remarks");
            AppendSection(sb, "Remarks", remarks);

            foreach (Match m in TypeParamTag().Matches(raw))
            {
                sb.AppendLine($"Type Param {m.Groups["name"].Value}: {Clean(m.Groups["body"].Value)}");
            }

            foreach (Match m in ParamTag().Matches(raw))
            {
                sb.AppendLine($"Param {m.Groups["name"].Value}: {Clean(m.Groups["body"].Value)}");
            }

            var returns = SimpleTag().Matches(raw).Where(m => m.Groups[1].Value == "returns");
            AppendSection(sb, "Returns", returns);

            foreach (Match m in ExceptionTag().Matches(raw))
            {
                sb.AppendLine($"Throws {m.Groups["cref"].Value}: {Clean(m.Groups["body"].Value)}");
            }

            var text = sb.ToString().Trim();
            if (text.Length > 0)
            {
                return text;
            }

            var fallback = Clean(raw);
            return fallback.Length == 0 ? null : fallback;
        }

        private static void AppendSection(StringBuilder sb, string label, IEnumerable<Match> matches)
        {
            foreach (var m in matches)
            {
                var body = Clean(m.Groups["body"].Value);
                if (body.Length > 0)
                {
                    sb.AppendLine($"{label}: {body}");
                }
            }
        }

        private static string Clean(string text)
        {
            text = SeeCref().Replace(text, m => m.Groups["cref"].Value);
            text = AnyTag().Replace(text, string.Empty);
            text = System.Net.WebUtility.HtmlDecode(text);
            var lines = text.Split('\n').Select(l => l.Trim());
            return string.Join(" ", lines.Where(l => l.Length > 0)).Trim();
        }

        [GeneratedRegex(@"^\s*///\s?", RegexOptions.Multiline)]
        private static partial Regex TripleSlash();

        [GeneratedRegex(@"^[ \t]*\*[ \t]?", RegexOptions.Multiline)]
        private static partial Regex StarPrefix();

        [GeneratedRegex("<param name=\"(?<name>[^\"]*)\"\\s*/?>(?<body>.*?)</param>", RegexOptions.Singleline)]
        private static partial Regex ParamTag();

        [GeneratedRegex("<typeparam name=\"(?<name>[^\"]*)\"\\s*/?>(?<body>.*?)</typeparam>", RegexOptions.Singleline)]
        private static partial Regex TypeParamTag();

        [GeneratedRegex(@"<(summary|remarks|returns|value|example)>(?<body>.*?)</\1>", RegexOptions.Singleline)]
        private static partial Regex SimpleTag();

        [GeneratedRegex("<exception cref=\"(?<cref>[^\"]*)\"\\s*/?>(?<body>.*?)</exception>", RegexOptions.Singleline)]
        private static partial Regex ExceptionTag();

        [GeneratedRegex("<see(also)? cref=\"(?<cref>[^\"]*)\"\\s*/>")]
        private static partial Regex SeeCref();

        [GeneratedRegex("<[^>]+>")]
        private static partial Regex AnyTag();
    }
}