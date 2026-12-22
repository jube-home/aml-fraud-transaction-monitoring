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

using Jube.Rag.Chunking.Models;

namespace Jube.Rag.Chunking
{
    public static class OversizedChunkSplitter
    {
        internal const int MaxMatchTargetChars = 3500;

        public static List<RenderedChunk> Apply(List<RenderedChunk> chunks)
        {
            var result = new List<RenderedChunk>(chunks.Count);

            foreach (var chunk in chunks)
            {
                if (!chunk.IsMatchTarget || chunk.Markdown.Length <= MaxMatchTargetChars)
                {
                    result.Add(chunk);
                    continue;
                }

                var pieces = PackBody(chunk, MaxMatchTargetChars);

                result.Add(chunk with { IsMatchTarget = false, Embedding = null });

                for (var i = 0; i < pieces.Count; i++)
                {
                    var markdown = PartHeader(chunk, i + 1, pieces.Count) + pieces[i];
                    var suffix = $" (continued {i + 1} of {pieces.Count})";

                    result.Add(chunk with
                    {
                        Name = chunk.Name + suffix,
                        QualifiedName = WithSuffixCapped(chunk.QualifiedName, suffix, 1024),
                        Hash = Hashing.Md5Hex(markdown),
                        ParentHash = chunk.Hash,
                        Markdown = markdown,
                        IsMatchTarget = true,
                        Embedding = null
                    });
                }
            }

            return result;
        }

        private static List<string> PackBody(RenderedChunk chunk, int maxChars)
        {
            var headerBudget = PartHeader(chunk, 9999, 9999).Length;
            return PackLines(chunk.Markdown, Math.Max(1, maxChars - headerBudget));
        }

        private static string PartHeader(RenderedChunk chunk, int partIndex, int partCount) =>
            $"# {chunk.QualifiedName} (continued {partIndex} of {partCount})\n\n" +
            $"- **Category:** {chunk.Category}\n" +
            $"- **File:** `{chunk.RelativePath}`\n" +
            $"- **Kind:** {chunk.Kind}\n\n" +
            $"*(Mechanical, line-packed continuation of an oversized {chunk.Kind} chunk — too large to " +
            "match or embed whole. The sibling pieces share this one's ParentHash; promote one hop for " +
            "the full, self-describing original.)*\n\n";

        private static string WithSuffixCapped(string name, string suffix, int maxLength) =>
            name.Length + suffix.Length <= maxLength ? name + suffix : name[..(maxLength - suffix.Length)] + suffix;

        internal static List<string> PackLines(string text, int maxChars)
        {
            var lines = text.Replace("\r\n", "\n").Split('\n');
            var pieces = new List<string>();
            var current = new List<string>();
            var length = 0;

            foreach (var line in lines)
            {
                var addedLength = line.Length + (current.Count > 0 ? 1 : 0);
                if (current.Count > 0 && length + addedLength > maxChars)
                {
                    pieces.Add(string.Join('\n', current));
                    current.Clear();
                    length = 0;
                }

                current.Add(line);
                length += line.Length + (current.Count > 1 ? 1 : 0);
            }

            if (current.Count > 0)
            {
                pieces.Add(string.Join('\n', current));
            }

            return pieces;
        }
    }
}