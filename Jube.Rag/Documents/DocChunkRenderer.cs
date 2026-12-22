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
using Jube.Rag.Chunking;
using Jube.Rag.Documents.Models;

namespace Jube.Rag.Documents
{
    internal static class DocChunkRenderer
    {
        public static string Render(DocChunk chunk)
        {
            var category = ChunkCategory.Infer("Doc");
            var sb = new StringBuilder();

            sb.AppendLine($"# {chunk.QualifiedName}");
            sb.AppendLine();
            sb.AppendLine($"- **Category:** {category}");
            sb.AppendLine($"- **File:** {MarkdownEscape.InlineCode(chunk.RelativeSourcePath)}");

            if (chunk.SourceUrl is not null)
            {
                sb.AppendLine($"- **Link:** {chunk.SourceUrl}");
            }

            sb.AppendLine($"- **Kind:** {chunk.Kind}");

            if (!string.IsNullOrEmpty(chunk.Breadcrumb))
            {
                sb.AppendLine($"- **Section path:** {chunk.Breadcrumb}");
            }

            if (chunk.Caveat is not null)
            {
                sb.AppendLine();
                sb.AppendLine(chunk.Caveat);
            }

            sb.AppendLine();
            sb.AppendLine(chunk.Body.Trim());
            sb.AppendLine();

            return sb.ToString();
        }
    }
}