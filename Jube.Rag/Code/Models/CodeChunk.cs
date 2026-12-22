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

namespace Jube.Rag.Code.Models
{
    internal sealed record CodeChunk(
        string RelativeSourcePath,
        string Namespace,
        IReadOnlyList<TypeContext> TypeChain,
        string MemberKind,
        string MemberName,
        string Signature,
        string Modifiers,
        IReadOnlyList<string> Attributes,
        string? XmlDoc,
        string SourceText,
        int StartLine,
        int EndLine,
        string? ParentHash,
        bool IsMatchTarget,
        string Hash,
        string Markdown,
        string? SourceUrl = null)
    {
        public string QualifiedName
        {
            get
            {
                var parts = new List<string>();
                if (!string.IsNullOrEmpty(Namespace))
                {
                    parts.Add(Namespace);
                }

                parts.AddRange(TypeChain.Select(t => t.Name));
                parts.Add(MemberName);
                return string.Join(".", parts);
            }
        }
    }
}