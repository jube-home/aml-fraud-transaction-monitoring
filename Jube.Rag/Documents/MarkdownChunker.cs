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
using Jube.Rag.Chunking;
using Jube.Rag.Documents.Models;
using Jube.Rag.Links;

namespace Jube.Rag.Documents
{
    internal static partial class MarkdownChunker
    {
        private const int MaxSectionChars = 1000;

        public static List<DocChunk> Chunk(string relativePath, string text, SourceLinks? links = null,
            string? caveat = null)
        {
            links ??= SourceLinks.None;

            var chunks = new List<DocChunk>();
            var lines = text.Replace("\r\n", "\n").Split('\n');

            var bodyStart = 0;
            var frontMatter = new Dictionary<string, string>();
            var docTitle = Path.GetFileNameWithoutExtension(relativePath);
            var hasFrontMatter = false;

            if (lines.Length > 0 && lines[0].Trim() == "---")
            {
                var end = Array.FindIndex(lines, 1, l => l.Trim() == "---");
                if (end > 0)
                {
                    foreach (var line in lines[1..end])
                    {
                        var idx = line.IndexOf(':');
                        if (idx <= 0)
                        {
                            continue;
                        }

                        var key = line[..idx].Trim();
                        var value = line[(idx + 1)..].Trim().Trim('"');
                        if (key.Length > 0 && value.Length > 0)
                        {
                            frontMatter[key] = value;
                        }
                    }

                    if (frontMatter.TryGetValue("title", out var title))
                    {
                        docTitle = title;
                    }

                    hasFrontMatter = true;
                    bodyStart = end + 1;
                }
            }

            var isFaqPage = IsFaqPage(frontMatter);
            var pageBreadcrumb = BuildPageBreadcrumb(frontMatter);
            var outline = BuildOutline(lines, bodyStart, docTitle, pageBreadcrumb);

            var pageBody = BuildPageBody(frontMatter, outline);
            var pageHash = CreateChunk(chunks, relativePath, pageBreadcrumb, "Page", docTitle, pageBody, 1,
                lines.Length, null, links, isMatchTarget: false, anchorHeading: null, caveat);

            if (hasFrontMatter)
            {
                CreateChunk(chunks, relativePath, pageBreadcrumb, "FrontMatter", docTitle,
                    RenderFrontMatter(frontMatter), 1, bodyStart, pageHash, links, isMatchTarget: false,
                    anchorHeading: null, caveat);
            }

            var effectiveHash = new Dictionary<int, string>();

            for (var i = 0; i < outline.Count; i++)
            {
                var node = outline[i];
                var childStart = outline.Where(n => n.ParentIndex == i).Select(n => (int?)n.StartLine).Min();
                var hasChildren = childStart.HasValue;
                var ownEnd = childStart ?? node.EndLine;

                string sectionParentHash;

                if (node.Level == 0)
                {
                    sectionParentHash = pageHash;
                    effectiveHash[i] = pageHash;
                }
                else
                {
                    var parentEffective = effectiveHash[node.ParentIndex];
                    if (hasChildren)
                    {
                        var groupText = string.Join("\n", lines[node.StartLine..node.EndLine]);
                        var groupHash = CreateChunk(
                            chunks, relativePath, node.ParentBreadcrumb, "SectionGroup", node.Text, groupText,
                            node.StartLine + 1, node.EndLine, parentEffective, links, isMatchTarget: false,
                            anchorHeading: node.Text, caveat);
                        sectionParentHash = groupHash;
                        effectiveHash[i] = groupHash;
                    }
                    else
                    {
                        sectionParentHash = parentEffective;
                        effectiveHash[i] = parentEffective;
                    }
                }

                var ownLines = lines[node.StartLine..ownEnd].ToList();
                EmitSection(chunks, relativePath, node.ParentBreadcrumb, node.Text, ownLines, links, caveat,
                    node.StartLine + 1,
                    sectionParentHash, isFaqPage);
            }

            return chunks;
        }

        private static List<OutlineNode> BuildOutline(string[] lines, int bodyStart, string docTitle,
            string pageBreadcrumb)
        {
            var outline = new List<OutlineNode>
            {
                new()
                {
                    Level = 0, Text = docTitle, ParentBreadcrumb = pageBreadcrumb, ParentIndex = -1,
                    StartLine = bodyStart, EndLine = lines.Length
                }
            };
            var stack = new List<int> { 0 };

            var inFence = false;
            string? fenceMarker = null;

            for (var i = bodyStart; i < lines.Length; i++)
            {
                var line = lines[i];
                var trimmed = line.TrimStart();

                if (inFence)
                {
                    if (trimmed.StartsWith(fenceMarker!, StringComparison.Ordinal))
                    {
                        inFence = false;
                        fenceMarker = null;
                    }

                    continue;
                }

                var fenceMatch = FenceRegex().Match(trimmed);
                if (fenceMatch.Success)
                {
                    inFence = true;
                    fenceMarker = fenceMatch.Groups[1].Value;
                    continue;
                }

                var headingMatch = HeadingRegex().Match(line);
                if (!headingMatch.Success)
                {
                    continue;
                }

                var level = headingMatch.Groups[1].Value.Length;
                var headingText = headingMatch.Groups[2].Value.Trim();

                while (outline[stack[^1]].Level >= level)
                {
                    outline[stack[^1]].EndLine = i;
                    stack.RemoveAt(stack.Count - 1);
                }

                var parentIndex = stack[^1];
                var parent = outline[parentIndex];
                var breadcrumb = Combine(parent.ParentBreadcrumb, parent.Text);

                outline.Add(new OutlineNode
                {
                    Level = level, Text = headingText, ParentBreadcrumb = breadcrumb, ParentIndex = parentIndex,
                    StartLine = i, EndLine = lines.Length
                });
                stack.Add(outline.Count - 1);
            }

            return outline;
        }

        private static void EmitSection(
            List<DocChunk> chunks, string relativePath, string parentBreadcrumb, string headingText,
            List<string> lines, SourceLinks links, string? caveat, int startLine, string parentHash, bool isFaqPage)
        {
            if (lines.Count == 0)
            {
                return;
            }

            var endLine = startLine + lines.Count - 1;
            var ownBreadcrumb = Combine(parentBreadcrumb, headingText);

            var proseOutput = new List<string>();
            var proseLineAbs = new List<int>();
            var pendingTables =
                new List<(List<string> Header, List<(List<string> Cells, string RawLine, int AbsLine)> Rows)>();

            var inFence = false;
            string? fenceMarker = null;

            var i = 0;
            while (i < lines.Count)
            {
                var line = lines[i];
                var trimmed = line.TrimStart();

                if (inFence)
                {
                    proseOutput.Add(line);
                    proseLineAbs.Add(startLine + i);
                    if (trimmed.StartsWith(fenceMarker!, StringComparison.Ordinal))
                    {
                        inFence = false;
                        fenceMarker = null;
                    }

                    i++;
                    continue;
                }

                var fenceMatch = FenceRegex().Match(trimmed);
                if (fenceMatch.Success)
                {
                    inFence = true;
                    fenceMarker = fenceMatch.Groups[1].Value;
                    proseOutput.Add(line);
                    proseLineAbs.Add(startLine + i);
                    i++;
                    continue;
                }

                if (line.Contains('|') && i + 1 < lines.Count && IsTableSeparator(lines[i + 1]))
                {
                    var header = SplitRow(line);
                    var rows = new List<(List<string> Cells, string RawLine, int AbsLine)>();
                    var j = i + 2;
                    while (j < lines.Count && lines[j].Contains('|') && lines[j].Trim().Length > 0)
                    {
                        rows.Add((SplitRow(lines[j]), lines[j], startLine + j));
                        j++;
                    }

                    var tableStartAbs = startLine + i;
                    var tableEndAbs = startLine + j - 1;
                    proseOutput.Add(
                        $"*(Table with {rows.Count} row(s) extracted below as separate chunks — " +
                        $"originally {MarkdownEscape.InlineCode(relativePath)} lines {tableStartAbs}-{tableEndAbs}.)*");
                    proseLineAbs.Add(tableStartAbs);
                    pendingTables.Add((header, rows));

                    i = j;
                    continue;
                }

                proseOutput.Add(line);
                proseLineAbs.Add(startLine + i);
                i++;
            }

            var proseText = string.Join("\n", proseOutput).Trim('\n', ' ', '\t');
            if (proseText.Length == 0)
            {
                foreach (var (header, rows) in pendingTables)
                {
                    EmitTableRows(chunks, relativePath, ownBreadcrumb, headingText, links, caveat, header, rows,
                        parentHash);
                }

                return;
            }

            if (isFaqPage)
            {
                var boundaries = FindFaqBoundaries(proseOutput);
                if (boundaries.Count > 0)
                {
                    EmitFaqEntries(chunks, relativePath, parentBreadcrumb, ownBreadcrumb, headingText, proseOutput,
                        proseLineAbs, proseText, boundaries, startLine, endLine, parentHash, links, caveat,
                        pendingTables);
                    return;
                }
            }

            if (proseText.Length <= MaxSectionChars)
            {
                var sectionHash = CreateChunk(chunks, relativePath, parentBreadcrumb, "Section", headingText, proseText,
                    startLine, endLine, parentHash, links, isMatchTarget: true, anchorHeading: headingText, caveat);

                foreach (var (header, rows) in pendingTables)
                {
                    EmitTableRows(chunks, relativePath, ownBreadcrumb, headingText, links, caveat, header, rows,
                        sectionHash);
                }

                return;
            }

            var paragraphs = SplitIntoParagraphs(proseOutput, proseLineAbs);
            if (paragraphs.Count <= 1)
            {
                var sectionHash = CreateChunk(chunks, relativePath, parentBreadcrumb, "Section", headingText, proseText,
                    startLine, endLine, parentHash, links, isMatchTarget: true, anchorHeading: headingText, caveat);

                foreach (var (header, rows) in pendingTables)
                {
                    EmitTableRows(chunks, relativePath, ownBreadcrumb, headingText, links, caveat, header, rows,
                        sectionHash);
                }

                return;
            }

            var wholeHash = CreateChunk(chunks, relativePath, parentBreadcrumb, "Section", headingText, proseText,
                startLine, endLine, parentHash, links, isMatchTarget: false, anchorHeading: headingText, caveat);

            var parts = PackParagraphs(paragraphs);
            for (var p = 0; p < parts.Count; p++)
            {
                var partName = $"{headingText} (part {p + 1} of {parts.Count})";
                CreateChunk(chunks, relativePath, parentBreadcrumb, "SectionPart", partName, parts[p].Text,
                    parts[p].StartLine, parts[p].EndLine, wholeHash, links, isMatchTarget: true,
                    anchorHeading: headingText, caveat);
            }

            foreach (var (header, rows) in pendingTables)
            {
                EmitTableRows(chunks, relativePath, ownBreadcrumb, headingText, links, caveat, header, rows, wholeHash);
            }
        }

        private static bool IsFaqPage(Dictionary<string, string> frontMatter) =>
            frontMatter.TryGetValue("parent", out var parent) &&
            string.Equals(parent.Trim(), "FAQ", StringComparison.OrdinalIgnoreCase);

        private static List<int> FindFaqBoundaries(List<string> proseOutput)
        {
            var boundaries = new List<int>();
            for (var i = 0; i < proseOutput.Count; i++)
            {
                if (FaqQuestionLine().IsMatch(proseOutput[i].Trim()))
                {
                    boundaries.Add(i);
                }
            }

            return boundaries;
        }

        private static void EmitFaqEntries(
            List<DocChunk> chunks, string relativePath, string parentBreadcrumb, string ownBreadcrumb,
            string headingText, List<string> proseOutput, List<int> proseLineAbs, string containerText,
            List<int> boundaries, int startLine, int endLine, string parentHash, SourceLinks links, string? caveat,
            List<(List<string> Header, List<(List<string> Cells, string RawLine, int AbsLine)> Rows)> pendingTables)
        {
            var wholeHash = CreateChunk(chunks, relativePath, parentBreadcrumb, "Section", headingText, containerText,
                startLine, endLine, parentHash, links, isMatchTarget: false, anchorHeading: headingText, caveat);

            for (var i = 0; i < boundaries.Count; i++)
            {
                var from = boundaries[i];
                var to = i + 1 < boundaries.Count ? boundaries[i + 1] - 1 : proseOutput.Count - 1;

                var entryText = string.Join("\n", proseOutput.GetRange(from, to - from + 1)).Trim('\n', ' ', '\t');
                var question = FaqQuestionLine().Match(proseOutput[from].Trim()).Groups["q"].Value.Trim();
                var questionLabel = Truncate(StripInlineMarkdown(question), 60);
                var partName = $"{headingText} (Q {i + 1} of {boundaries.Count}: {questionLabel})";

                CreateChunk(chunks, relativePath, parentBreadcrumb, "SectionPart", partName, entryText,
                    proseLineAbs[from], proseLineAbs[to], wholeHash, links, isMatchTarget: true,
                    anchorHeading: headingText, caveat);
            }

            foreach (var (header, rows) in pendingTables)
            {
                EmitTableRows(chunks, relativePath, ownBreadcrumb, headingText, links, caveat, header, rows, wholeHash);
            }
        }

        private static List<Paragraph> SplitIntoParagraphs(List<string> lines, List<int> lineAbs)
        {
            var paragraphs = new List<Paragraph>();
            var buffer = new List<string>();
            var bufferStart = -1;
            var bufferEnd = -1;

            var inFence = false;
            string? fenceMarker = null;

            for (var k = 0; k < lines.Count; k++)
            {
                var line = lines[k];
                var trimmed = line.TrimStart();

                if (inFence)
                {
                    if (buffer.Count == 0)
                    {
                        bufferStart = lineAbs[k];
                    }

                    buffer.Add(line);
                    bufferEnd = lineAbs[k];
                    if (trimmed.StartsWith(fenceMarker!, StringComparison.Ordinal))
                    {
                        inFence = false;
                        fenceMarker = null;
                    }

                    continue;
                }

                var fenceMatch = FenceRegex().Match(trimmed);
                if (fenceMatch.Success)
                {
                    inFence = true;
                    fenceMarker = fenceMatch.Groups[1].Value;
                    if (buffer.Count == 0)
                    {
                        bufferStart = lineAbs[k];
                    }

                    buffer.Add(line);
                    bufferEnd = lineAbs[k];
                    continue;
                }

                if (line.Trim().Length == 0)
                {
                    Flush();
                    continue;
                }

                if (buffer.Count == 0)
                {
                    bufferStart = lineAbs[k];
                }

                buffer.Add(line);
                bufferEnd = lineAbs[k];
            }

            Flush();
            return paragraphs;

            void Flush()
            {
                if (buffer.Count == 0)
                {
                    return;
                }

                paragraphs.Add(new Paragraph(string.Join("\n", buffer).Trim('\n', ' ', '\t'), bufferStart, bufferEnd));
                buffer.Clear();
                bufferStart = -1;
            }
        }

        private static List<Paragraph> PackParagraphs(List<Paragraph> paragraphs)
        {
            var parts = new List<Paragraph>();
            var current = new List<string>();
            var currentLen = 0;
            var currentStart = -1;
            var currentEnd = -1;

            foreach (var paragraph in paragraphs)
            {
                var addedLen = paragraph.Text.Length + (current.Count > 0 ? 2 : 0);
                if (current.Count > 0 && currentLen + addedLen > MaxSectionChars)
                {
                    Flush();
                }

                if (current.Count == 0)
                {
                    currentStart = paragraph.StartLine;
                }

                current.Add(paragraph.Text);
                currentLen += paragraph.Text.Length + (current.Count > 1 ? 2 : 0);
                currentEnd = paragraph.EndLine;
            }

            Flush();
            return parts;

            void Flush()
            {
                if (current.Count == 0)
                {
                    return;
                }

                parts.Add(new Paragraph(string.Join("\n\n", current), currentStart, currentEnd));
                current.Clear();
                currentLen = 0;
                currentStart = -1;
            }
        }

        private static void EmitTableRows(
            List<DocChunk> chunks, string relativePath, string sectionBreadcrumb, string? anchorHeading,
            SourceLinks links, string? caveat,
            List<string> header, List<(List<string> Cells, string RawLine, int AbsLine)> rows, string parentHash)
        {
            string? groupLabel = null;
            var rowNumber = 0;

            foreach (var (cells, rawLine, absLine) in rows)
            {
                var padded = PadOrTruncate(cells, header.Count);
                var populated = new List<(string Header, string Value)>();
                for (var c = 0; c < padded.Count; c++)
                {
                    var value = padded[c].Trim();
                    if (value.Length > 0)
                    {
                        populated.Add((c < header.Count ? header[c].Trim() : "", value));
                    }
                }

                if (populated.Count == 1)
                {
                    var boldMatch = BoldOnly().Match(populated[0].Value);
                    if (boldMatch.Success)
                    {
                        groupLabel = boldMatch.Groups[1].Value.Trim();
                        continue;
                    }
                }

                rowNumber++;
                var breadcrumb = groupLabel is null ? sectionBreadcrumb : Combine(sectionBreadcrumb, groupLabel);
                var name = populated.Count > 0
                    ? Truncate(StripInlineMarkdown(populated[0].Value), 60)
                    : $"Row {rowNumber}";

                var sb = new StringBuilder();
                foreach (var (colHeader, value) in populated)
                {
                    sb.AppendLine($"- **{(colHeader.Length > 0 ? colHeader : "Value")}:** {value}");
                }

                sb.AppendLine();
                sb.AppendLine("Raw row:");
                MarkdownEscape.AppendCodeBlock(sb, rawLine, language: null);

                CreateChunk(chunks, relativePath, breadcrumb, "TableRow", name, sb.ToString().TrimEnd(), absLine,
                    absLine, parentHash, links, isMatchTarget: true, anchorHeading, caveat);
            }
        }

        private static string CreateChunk(
            List<DocChunk> chunks, string relativePath, string breadcrumb, string kind, string name, string body,
            int startLine, int endLine, string? parentHash, SourceLinks links, bool isMatchTarget,
            string? anchorHeading, string? caveat = null)
        {
            var draft = new DocChunk(relativePath, breadcrumb, kind, name, body, startLine, endLine, parentHash,
                IsMatchTarget: isMatchTarget, Hash: "", Markdown: "",
                SourceUrl: links.ForDoc(relativePath, anchorHeading), Caveat: caveat);
            var markdown = DocChunkRenderer.Render(draft);
            var hash = Hashing.Md5Hex(markdown);
            var final = draft with { Hash = hash, Markdown = markdown };
            chunks.Add(final);
            return hash;
        }

        private static bool IsTableSeparator(string line)
        {
            var cells = SplitRow(line);
            return cells.Count > 0 && cells.All(c => TableSeparatorCell().IsMatch(c.Trim()));
        }

        private static List<string> SplitRow(string line)
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith('|'))
            {
                trimmed = trimmed[1..];
            }

            if (trimmed.EndsWith('|') && !trimmed.EndsWith("\\|", StringComparison.Ordinal))
            {
                trimmed = trimmed[..^1];
            }

            return [.. CellSeparator().Split(trimmed).Select(c => c.Replace("\\|", "|").Trim())];
        }

        private static List<string> PadOrTruncate(List<string> cells, int count)
        {
            if (cells.Count == count)
            {
                return cells;
            }

            if (cells.Count > count)
            {
                return cells[..count];
            }

            var padded = new List<string>(cells);
            while (padded.Count < count)
            {
                padded.Add("");
            }

            return padded;
        }

        private static string BuildPageBreadcrumb(Dictionary<string, string> frontMatter)
        {
            var parts = new List<string>();
            if (frontMatter.TryGetValue("grand_parent", out var gp))
            {
                parts.Add(gp);
            }

            if (frontMatter.TryGetValue("parent", out var p))
            {
                parts.Add(p);
            }

            return string.Join(" > ", parts);
        }

        private static string BuildPageBody(Dictionary<string, string> frontMatter, List<OutlineNode> outline)
        {
            var sb = new StringBuilder();
            if (frontMatter.Count > 0)
            {
                sb.AppendLine("Front matter:");
                foreach (var (key, value) in frontMatter)
                {
                    sb.AppendLine($"- **{key}:** {value}");
                }

                sb.AppendLine();
            }

            var headings = outline.Skip(1).ToList();
            if (headings.Count <= 0)
            {
                return sb.ToString();
            }

            sb.AppendLine("Headings in this page:");
            foreach (var h in headings)
            {
                sb.AppendLine($"- {new string('#', h.Level)} {h.Text}");
            }

            return sb.ToString();
        }

        private static string RenderFrontMatter(Dictionary<string, string> frontMatter)
        {
            var sb = new StringBuilder();
            foreach (var (key, value) in frontMatter)
            {
                sb.AppendLine($"- **{key}:** {value}");
            }

            return sb.ToString();
        }

        private static string Combine(string parent, string child) =>
            string.IsNullOrEmpty(parent) ? child : $"{parent} > {child}";

        private static string StripInlineMarkdown(string text) => InlineMarkdownCharacters().Replace(text, "");

        private static string Truncate(string text, int max) =>
            text.Length <= max ? text : text[..max].TrimEnd() + "…";

        [GeneratedRegex(@"^(#{1,4})(?!#)\s+(.*?)\s*#*\s*$")]
        private static partial Regex HeadingRegex();

        [GeneratedRegex("^(```+|~~~+)")]
        private static partial Regex FenceRegex();

        [GeneratedRegex("^:?-{1,}:?$")]
        private static partial Regex TableSeparatorCell();

        [GeneratedRegex(@"^\*\*(.+)\*\*$")]
        private static partial Regex BoldOnly();

        [GeneratedRegex(@"^\*{0,2}Q:\s*(?<q>.*?)\*{0,2}\s*$")]
        private static partial Regex FaqQuestionLine();

        [GeneratedRegex(@"(?<!\\)\|")]
        private static partial Regex CellSeparator();

        [GeneratedRegex("[`*_]")]
        private static partial Regex InlineMarkdownCharacters();
    }
}