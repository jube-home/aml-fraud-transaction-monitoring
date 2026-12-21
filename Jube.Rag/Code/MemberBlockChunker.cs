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
using Jube.Rag.Code.Models;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis;

namespace Jube.Rag.Code
{
    internal static partial class MemberBlockChunker
    {
        private const int MinSplitChars = 1200;

        private const int MaxBlockChars = 1000;

        private const int MinBlockChars = 300;

        private const int MaxDepth = 3;

        private const int MaxLabelChars = 60;

        public static IReadOnlyList<MemberBlock> Split(SyntaxNode member)
        {
            var body = BodyOf(member);
            if (body is null || body.Statements.Count == 0 || Size(body) <= MinSplitChars)
            {
                return [];
            }

            return SplitStatements(body.Statements, depth: 1, allowSingle: false);
        }

        private static BlockSyntax? BodyOf(SyntaxNode member) => member switch
        {
            BaseMethodDeclarationSyntax m => m.Body,
            AccessorDeclarationSyntax a => a.Body,
            _ => null
        };

        private static List<MemberBlock> SplitStatements(
            IReadOnlyList<StatementSyntax> statements, int depth, bool allowSingle)
        {
            if (depth > MaxDepth || statements.Count == 0)
            {
                return [];
            }

            var groups = Pack(statements);

            var keepSingle = allowSingle && groups.Count == 1 && groups[0].Sum(Size) >= MinBlockChars;

            if (groups.Count < 2 && !keepSingle)
            {
                return statements is [{ } only] && IsOversized(only) ? DescendInto(only, depth) : [];
            }

            var blocks = new List<MemberBlock>(groups.Count);
            foreach (var group in groups)
            {
                var children = group is [{ } single] && IsOversized(single)
                    ? DescendInto(single, depth + 1)
                    : [];

                blocks.Add(new MemberBlock(Label(group[0]), group[0], group[^1], children));
            }

            return blocks;
        }

        private static List<MemberBlock> DescendInto(StatementSyntax statement, int depth)
        {
            var lists = InnerStatementLists(statement).Where(list => list.Count > 0).ToList();
            return [.. lists.SelectMany(list => SplitStatements(list, depth, allowSingle: lists.Count > 1))];
        }

        private static IEnumerable<IReadOnlyList<StatementSyntax>> InnerStatementLists(StatementSyntax statement)
        {
            switch (statement)
            {
                case BlockSyntax block:
                    yield return block.Statements;
                    break;

                case IfStatementSyntax ifStatement:
                    yield return Branch(ifStatement.Statement);
                    if (ifStatement.Else is { } elseClause)
                    {
                        yield return Branch(elseClause.Statement);
                    }

                    break;

                case TryStatementSyntax tryStatement:
                    yield return tryStatement.Block.Statements;
                    foreach (var catchClause in tryStatement.Catches)
                    {
                        yield return catchClause.Block.Statements;
                    }

                    if (tryStatement.Finally is { Block: { } finallyBlock })
                    {
                        yield return finallyBlock.Statements;
                    }

                    break;

                case SwitchStatementSyntax switchStatement:
                    foreach (var section in switchStatement.Sections)
                    {
                        yield return section.Statements;
                    }

                    break;

                default:
                    foreach (var block in statement.ChildNodes().OfType<BlockSyntax>())
                    {
                        yield return block.Statements;
                    }

                    break;
            }
        }

        private static IReadOnlyList<StatementSyntax> Branch(StatementSyntax branch) =>
            branch is BlockSyntax block ? block.Statements : new[] { branch };

        private static List<List<StatementSyntax>> Pack(IReadOnlyList<StatementSyntax> statements)
        {
            var groups = new List<List<StatementSyntax>>();
            var current = new List<StatementSyntax>();
            var length = 0;

            foreach (var statement in statements)
            {
                var size = Size(statement);
                if (current.Count > 0 && length + size > MaxBlockChars)
                {
                    groups.Add(current);
                    current = [];
                    length = 0;
                }

                current.Add(statement);
                length += size;
            }

            if (current.Count > 0)
            {
                groups.Add(current);
            }

            MergeRunts(groups);
            return groups;
        }

        private static void MergeRunts(List<List<StatementSyntax>> groups)
        {
            for (var i = groups.Count - 1; i > 0; i--)
            {
                if (groups[i].Sum(Size) >= MinBlockChars)
                {
                    continue;
                }

                groups[i - 1].AddRange(groups[i]);
                groups.RemoveAt(i);
            }

            if (groups.Count <= 1 || groups[0].Sum(Size) >= MinBlockChars)
            {
                return;
            }

            groups[1].InsertRange(0, groups[0]);
            groups.RemoveAt(0);
        }

        private static bool IsOversized(StatementSyntax statement) => Size(statement) > MinSplitChars;

        private static int Size(SyntaxNode node) => node.FullSpan.Length;

        private static string Label(StatementSyntax statement)
        {
            var comment = statement.GetLeadingTrivia()
                .Where(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) ||
                            t.IsKind(SyntaxKind.MultiLineCommentTrivia))
                .Select(t => CleanComment(t.ToString()))
                .FirstOrDefault(text => text.Length > 0);

            var label = Shorten(comment ?? OpeningLine(statement));
            return label.Length > 0 ? label : "statements";
        }

        private static string CleanComment(string comment)
        {
            var text = comment.Trim();
            text = text.StartsWith("//", StringComparison.Ordinal) ? text[2..] : text;
            text = text.StartsWith("/*", StringComparison.Ordinal) ? text[2..] : text;
            text = text.EndsWith("*/", StringComparison.Ordinal) ? text[..^2] : text;
            return Whitespace().Replace(text.Replace("*", " "), " ").Trim();
        }

        private static string OpeningLine(StatementSyntax statement)
        {
            var line = statement.ToString().Replace("\r\n", "\n").Split('\n')[0].Trim();
            return Whitespace().Replace(line.TrimEnd('{', ' '), " ").Trim();
        }

        private static string Shorten(string text)
        {
            var clean = Whitespace().Replace(text.Replace("`", ""), " ").Trim();
            if (clean.Length <= MaxLabelChars)
            {
                return clean;
            }

            var cut = clean[..MaxLabelChars];
            var lastSpace = cut.LastIndexOf(' ');
            return (lastSpace > MaxLabelChars / 2 ? cut[..lastSpace] : cut).TrimEnd() + "...";
        }

        [GeneratedRegex(@"\s+")]
        private static partial Regex Whitespace();
    }
}