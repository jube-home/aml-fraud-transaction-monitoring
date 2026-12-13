/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Text;
using System.Text.RegularExpressions;

namespace Jube.Service.AskJoobyConversation
{
    public static partial class CompactionSummary
    {
        public const string NoneRecorded = "None recorded.";

        public static readonly IReadOnlyList<string> Headings =
        [
            "Current goal",
            "Constraints and user instructions",
            "Established facts",
            "Tried and failed",
            "Open threads and next step",
            "Last user ask (verbatim)"
        ];

        public static string BuildPrompt(string transcript, bool structured)
        {
            if (!structured)
            {
                return "Summarise the following conversation turns into a compact but complete brief " +
                       "that preserves every fact, decision, and open thread someone would need to " +
                       "continue this conversation -- plain prose, no preamble:\n\n" + transcript;
            }

            var builder = new StringBuilder();

            builder.AppendLine("Summarise the conversation below so that someone can pick it up and carry on " +
                               "without reading it. Write it under exactly these markdown headings, in this " +
                               "order, with nothing before the first heading:");
            builder.AppendLine();

            foreach (var heading in Headings.Take(Headings.Count - 1))
            {
                builder.Append("## ").AppendLine(heading);
            }

            builder.AppendLine();
            builder.AppendLine("Current goal: what the user is trying to achieve now, in one or two sentences.");
            builder.AppendLine("Constraints and user instructions: every constraint, preference or instruction " +
                               "the user stated and that still applies, such as a date range, a model, a tenant " +
                               "or a format, in the user's own terms.");
            builder.AppendLine("Established facts: what has been found or decided, each with the identifiers " +
                               "(ids, names, keys) and any data pointer it rests on, copied exactly as written.");
            builder.AppendLine("Tried and failed: what was attempted and did not work, and why, so it is not " +
                               "repeated.");
            builder.AppendLine("Open threads and next step: what is unanswered or half done, and the single " +
                               "next step.");
            builder.AppendLine();
            builder.AppendLine("Write \"None recorded.\" under a heading with nothing to say. Do not write a " +
                               "section for the user's last request, which is added separately. No preamble.");
            builder.AppendLine();
            builder.Append(transcript);

            return builder.ToString();
        }

        public static string Finish(string modelText, string lastAsk, bool structured)
        {
            var text = modelText.Trim();

            if (!structured)
            {
                return text;
            }

            var sections = Parse(text);

            if (sections.Count == 0 && text.Length > 0)
            {
                sections[Headings[2]] = text;
            }

            var builder = new StringBuilder();

            foreach (var heading in Headings.Take(Headings.Count - 1))
            {
                builder.Append("## ").AppendLine(heading);
                builder.AppendLine(sections.TryGetValue(heading, out var body) && body.Length > 0
                    ? body
                    : NoneRecorded);
                builder.AppendLine();
            }

            builder.Append("## ").AppendLine(Headings[^1]);
            builder.Append(string.IsNullOrWhiteSpace(lastAsk) ? NoneRecorded : lastAsk);

            return builder.ToString();
        }

        private static Dictionary<string, string> Parse(string text)
        {
            var sections = new Dictionary<string, string>(StringComparer.Ordinal);
            string? current = null;
            var body = new StringBuilder();

            foreach (var line in text.Split('\n'))
            {
                var match = HeadingLine().Match(line);
                var heading = match.Success ? Match(match.Groups["h"].Value) : null;

                if (heading is not null)
                {
                    Close();
                    current = heading;

                    continue;
                }

                if (current is not null)
                {
                    body.AppendLine(line.TrimEnd());
                }
            }

            Close();

            sections.Remove(Headings[^1]);

            return sections;

            void Close()
            {
                if (current is not null)
                {
                    sections[current] = body.ToString().Trim();
                }

                body.Clear();
            }
        }

        private static string? Match(string candidate)
        {
            var cleaned = candidate.Trim().Trim('*', ':', ' ');

            return Headings.FirstOrDefault(h => cleaned.StartsWith(h, StringComparison.OrdinalIgnoreCase)
                                                || (h == Headings[^1]
                                                    && cleaned.StartsWith("Last user ask",
                                                        StringComparison.OrdinalIgnoreCase)));
        }

        [GeneratedRegex(@"^\s{0,3}#{1,4}\s*(?:\d+[.)]\s*)?(?<h>.+?)\s*$")]
        private static partial Regex HeadingLine();
    }
}