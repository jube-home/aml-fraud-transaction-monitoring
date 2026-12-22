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
using Jube.Rag.Chunking.Models;
using Jube.Rag.Chunking;
using Jube.Rag.Infrastructure.Models;
using Jube.Rag.Links;

namespace Jube.Rag.Infrastructure
{
    internal static partial class InfrastructureChunker
    {
        private const int MaxWholeFileChars = 8000;

        public const string ReferenceClusterCaveat =
            """
            ## Reference Cluster

            This is the **Jube Reference Cluster** — the reference deployment topology as committed to
            source control, not an observation of any running environment. The live environment may have
            diverged: image versions, replica counts, resource limits, scaled or failed-over members,
            hand-applied fixes. Treat this as the intended design. Anything environment-specific must be
            confirmed against the running system with a tool call, or against a manually uploaded chunk
            describing the actual deployment, and the answer should say which of the two it relied on.
            """;

        public static List<RenderedChunk> Chunk(string relativePath, string text, SourceLinks links,
            bool isReferenceCluster)
        {
            var caveat = isReferenceCluster ? ReferenceClusterCaveat : null;
            var url = links.ForCode(relativePath);
            var context = Path.GetDirectoryName(relativePath)?.Replace('\\', '/') ?? "";
            var fileName = Path.GetFileName(relativePath);
            var lines = text.Replace("\r\n", "\n").Split('\n');

            var chunks = new List<RenderedChunk>();

            var blocks = IsYaml(relativePath) && text.Length > MaxWholeFileChars
                ? SplitBlocks(lines, indent: 0, prefix: "")
                : [];

            if (blocks.Count < 2)
            {
                chunks.Add(Build(relativePath, context, "Infrastructure", fileName, relativePath, caveat, url,
                    Fence(relativePath, text.TrimEnd()), 1, lines.Length, parentHash: null));
                return chunks;
            }

            var outline = new StringBuilder();
            outline.AppendLine($"Keys in this file ({blocks.Count}):");
            outline.AppendLine();
            foreach (var block in blocks)
            {
                outline.AppendLine(
                    $"- {MarkdownEscape.InlineCode(block.KeyPath)} (lines {block.StartLine}-{block.EndLine})");
            }

            var fileChunk = Build(relativePath, context, "InfrastructureFile", fileName, relativePath, caveat, url,
                outline.ToString().TrimEnd(), 1, lines.Length, parentHash: null);
            chunks.Add(fileChunk);

            chunks.AddRange(blocks.SelectMany(block => Flatten(block, lines))
                .Select(leaf => Build(relativePath, context, "ConfigBlock", leaf.KeyPath,
                    $"{relativePath} > {leaf.KeyPath}", caveat, url,
                    Fence(relativePath, leaf.Text.TrimEnd()), leaf.StartLine, leaf.EndLine, fileChunk.Hash)));

            return chunks;
        }

        private static IEnumerable<InfrastructureBlock> Flatten(InfrastructureBlock block, string[] lines)
        {
            if (block.Text.Length <= MaxWholeFileChars)
            {
                return [block];
            }

            var children = SplitBlocks(lines, block.ChildIndent, block.KeyPath, block.StartLine, block.EndLine);
            return children.Count < 2 ? [block] : children.SelectMany(c => Flatten(c, lines));
        }

        private static List<InfrastructureBlock> SplitBlocks(string[] lines, int indent, string prefix, int from = 1,
            int to = 0)
        {
            var start = from - 1;
            var end = to == 0 ? lines.Length : to;

            var starts = new List<(int Index, string Key)>();
            for (var i = start; i < end; i++)
            {
                var match = KeyLine().Match(lines[i]);
                if (match.Success && match.Groups["indent"].Value.Length == indent)
                {
                    starts.Add((i, match.Groups["key"].Value.Trim('"', '\'')));
                }
            }

            var blocks = new List<InfrastructureBlock>();
            for (var b = 0; b < starts.Count; b++)
            {
                var blockStart = starts[b].Index;
                var blockEnd = b + 1 < starts.Count ? starts[b + 1].Index : end;
                var text = string.Join("\n", lines[blockStart..blockEnd]).TrimEnd();
                if (text.Length == 0)
                {
                    continue;
                }

                var keyPath = prefix.Length == 0 ? starts[b].Key : $"{prefix}.{starts[b].Key}";
                blocks.Add(new InfrastructureBlock(keyPath, text, blockStart + 1, blockEnd, ChildIndentOf(lines,
                    blockStart, blockEnd,
                    indent)));
            }

            return blocks;
        }

        private static int ChildIndentOf(string[] lines, int blockStart, int blockEnd, int indent)
        {
            for (var i = blockStart + 1; i < blockEnd; i++)
            {
                var match = KeyLine().Match(lines[i]);
                if (match.Success && match.Groups["indent"].Value.Length > indent)
                {
                    return match.Groups["indent"].Value.Length;
                }
            }

            return indent + 2;
        }

        private static RenderedChunk Build(string relativePath, string context, string kind, string name,
            string qualifiedName, string? caveat, string? url, string body, int startLine, int endLine,
            string? parentHash)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# {qualifiedName}");
            sb.AppendLine();
            sb.AppendLine($"- **Category:** {ChunkCategory.Infrastructure}");
            sb.AppendLine($"- **File:** {MarkdownEscape.InlineCode(relativePath)}");

            if (url is not null)
            {
                sb.AppendLine($"- **Link:** {url}");
            }

            sb.AppendLine($"- **Kind:** {kind}");

            if (caveat is not null)
            {
                sb.AppendLine();
                sb.AppendLine(caveat);
            }

            sb.AppendLine();
            sb.AppendLine(kind == "InfrastructureFile" ? "## Contents" : "## Configuration");
            sb.AppendLine(body);

            var markdown = sb.ToString();

            return new RenderedChunk(
                RelativePath: relativePath,
                SourceType: "Infrastructure",
                Category: ChunkCategory.Infrastructure,
                Context: context,
                Kind: kind,
                Name: name,
                QualifiedName: qualifiedName,
                Hash: Hashing.Md5Hex(markdown),
                ParentHash: parentHash,
                Markdown: markdown,
                StartLine: startLine,
                EndLine: endLine,
                IsMatchTarget: kind != "InfrastructureFile");
        }

        private static string Fence(string relativePath, string content)
        {
            var language = Path.GetExtension(relativePath).ToLowerInvariant() switch
            {
                ".yml" or ".yaml" => "yaml",
                ".sh" => "bash",
                _ => Path.GetFileName(relativePath).Equals("Dockerfile", StringComparison.OrdinalIgnoreCase)
                    ? "dockerfile"
                    : null
            };

            var sb = new StringBuilder();
            MarkdownEscape.AppendCodeBlock(sb, content, language);
            return sb.ToString().TrimEnd();
        }

        public static bool IsYaml(string path)
        {
            var ext = Path.GetExtension(path);
            return ext.Equals(".yml", StringComparison.OrdinalIgnoreCase) ||
                   ext.Equals(".yaml", StringComparison.OrdinalIgnoreCase);
        }

        [GeneratedRegex(@"^(?<indent>[ ]*)(?<key>[A-Za-z0-9_.""'-]+):(\s|$)")]
        private static partial Regex KeyLine();
    }
}