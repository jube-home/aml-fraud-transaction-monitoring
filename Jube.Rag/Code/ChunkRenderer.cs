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
using Jube.Rag.Code.Models;

namespace Jube.Rag.Code
{
    internal static class ChunkRenderer
    {
        public static string Render(CodeChunk chunk)
        {
            var category = ChunkCategory.Infer("Code");
            var sb = new StringBuilder();

            sb.AppendLine($"# {chunk.QualifiedName}");
            sb.AppendLine();
            sb.AppendLine($"- **Category:** {category}");
            sb.AppendLine($"- **File:** {MarkdownEscape.InlineCode(chunk.RelativeSourcePath)}");

            if (chunk.SourceUrl is not null)
            {
                sb.AppendLine($"- **Link:** {chunk.SourceUrl}");
            }

            sb.AppendLine($"- **Kind:** {chunk.MemberKind}");

            if (!string.IsNullOrEmpty(chunk.Namespace))
            {
                sb.AppendLine($"- **Namespace:** {chunk.Namespace}");
            }

            if (chunk.TypeChain.Count > 0)
            {
                var innermost = chunk.TypeChain[^1];
                var typePath = string.Join(".", chunk.TypeChain.Select(t => t.Name));
                var baseSuffix = string.IsNullOrEmpty(innermost.BaseList) ? "" : $" : {innermost.BaseList}";
                sb.AppendLine($"- **Type:** {innermost.Kind} {MarkdownEscape.InlineCode(typePath)}{baseSuffix}");
            }

            if (chunk.Attributes.Count > 0)
            {
                sb.AppendLine($"- **Attributes:** {string.Join(" ", chunk.Attributes)}");
            }

            if (!string.IsNullOrWhiteSpace(chunk.Signature))
            {
                sb.AppendLine();
                sb.AppendLine(chunk.MemberKind == "MemberBlock" ? "## Enclosing member" : "## Signature");
                MarkdownEscape.AppendCodeBlock(sb, chunk.Signature, "csharp");
            }

            if (!string.IsNullOrWhiteSpace(chunk.XmlDoc))
            {
                sb.AppendLine();
                sb.AppendLine("## Documentation");
                sb.AppendLine(chunk.XmlDoc);
            }

            var isFile = chunk.MemberKind == "File";
            sb.AppendLine();
            sb.AppendLine(isFile ? "## Contents" : "## Source");
            MarkdownEscape.AppendCodeBlock(sb, chunk.SourceText, isFile ? null : "csharp");

            return sb.ToString();
        }
    }
}