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

using System.Text;
using System.Text.RegularExpressions;
using Jube.Schema.Fold.Models;
using Jube.Schema.Rendering;
using Jube.Schema.Rendering.Models;

namespace Jube.Schema.Reading
{
    public static class SchemaPageReader
    {
        private static readonly Regex opening = new("^(`{3,})sql$", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        private static readonly Regex tableName = new(
            "^(?:CREATE TABLE|ALTER TABLE) (?<name>(?:\"(?:[^\"]|\"\")+\"\\.)?\"(?:[^\"]|\"\")+\")",
            RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        private static readonly Regex createColumn = new("^    (?<column>\"(?:[^\"]|\"\")+\") ", RegexOptions.Compiled,
            TimeSpan.FromSeconds(1));

        private static readonly Regex addColumn = new(" ADD COLUMN (?<column>\"(?:[^\"]|\"\")+\") ",
            RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        public static IReadOnlyList<FoldStatement> Statements(IEnumerable<GeneratedPage> pages)
        {
            var statements = new List<FoldStatement>();
            var ordinal = 0;

            foreach (var page in pages.OrderBy(p => p.Path == PagePath.Overview ? 0 : 1)
                         .ThenBy(p => p.Path, StringComparer.Ordinal))
            {
                foreach (var text in Statements(page))
                {
                    ordinal++;

                    statements.Add(new FoldStatement(0, page.Path, ordinal, text));
                }
            }

            return statements;
        }

        public static IReadOnlyList<string> Statements(GeneratedPage page)
        {
            var result = new List<string>();

            foreach (var block in Blocks(page.Content))
            {
                result.AddRange(Split(block));
            }

            return result;
        }

        public static IReadOnlyList<string> Blocks(string content)
        {
            var end = content.IndexOf("\n---\n", 4, StringComparison.Ordinal);
            var body = MarkdownTextBody(end < 0 ? content : content[(end + 5)..]);
            var blocks = new List<string>();
            var lines = body.Split('\n');
            var position = 0;

            while (position < lines.Length)
            {
                var match = opening.Match(lines[position]);

                if (!match.Success)
                {
                    position++;

                    continue;
                }

                var fence = match.Groups[1].Value;
                var block = new List<string>();

                position++;

                while (position < lines.Length && lines[position] != fence)
                {
                    block.Add(lines[position]);
                    position++;
                }

                position++;

                blocks.Add(string.Join("\n", block));
            }

            return blocks;
        }

        private static string MarkdownTextBody(string body)
        {
            return MarkdownText.RemoveLiquidProtection(body);
        }

        private static List<string> Split(string block)
        {
            var clean = new List<string>();
            var comments = new List<(string Table, string Column, string Text)>();
            var inLiteral = false;
            string? table = null;
            string? column = null;
            List<string>? pending = null;

            foreach (var line in block.Split('\n'))
            {
                if (!inLiteral && line.TrimStart().StartsWith("--", StringComparison.Ordinal))
                {
                    var text = line.TrimStart()[2..];

                    pending ??= [];
                    pending.Add(text.StartsWith(' ') ? text[1..] : text);

                    continue;
                }

                if (pending != null && table != null && column != null)
                {
                    comments.Add((table, column, string.Join("\n", pending)));
                }

                pending = null;

                if (!inLiteral)
                {
                    var name = tableName.Match(line);

                    if (name.Success)
                    {
                        table = name.Groups["name"].Value;
                    }

                    var created = createColumn.Match(line);
                    var added = addColumn.Match(line);

                    if (created.Success && !line.StartsWith("    CONSTRAINT", StringComparison.Ordinal))
                    {
                        column = created.Groups["column"].Value;
                    }
                    else if (added.Success)
                    {
                        column = added.Groups["column"].Value;
                    }
                }

                if (line.Count(c => c == '\'') % 2 == 1)
                {
                    inLiteral = !inLiteral;
                }

                clean.Add(line);
            }

            if (pending != null && table != null && column != null)
            {
                comments.Add((table, column, string.Join("\n", pending)));
            }

            var text2 = string.Join("\n", clean);

            var statements = SplitStatements(text2).ToList();

            statements.AddRange(comments.Select(comment =>
                $"COMMENT ON COLUMN {comment.Table}.{comment.Column} IS {SqlSyntax.Literal(comment.Text)}"));

            return statements;
        }

        private static IEnumerable<string> SplitStatements(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                yield break;
            }

            var parsed = PgSqlParser.Parser.Parse(text);

            if (parsed.Error is not null)
            {
                throw new InvalidDataException($"A schema page statement does not parse: {parsed.Error.Message}");
            }

            var bytes = Encoding.UTF8.GetBytes(text);

            foreach (var raw in parsed.Value!.Stmts)
            {
                var start = raw.StmtLocation;
                var length = raw.StmtLen == 0 ? bytes.Length - start : raw.StmtLen;

                yield return Encoding.UTF8.GetString(bytes, start, length).Trim();
            }
        }
    }
}
