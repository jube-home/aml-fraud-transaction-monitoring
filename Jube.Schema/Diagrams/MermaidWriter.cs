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
using Jube.Schema.Diagrams.Models;
using Jube.Schema.Rendering;

namespace Jube.Schema.Diagrams
{
    public static class MermaidWriter
    {
        public static string Write(ErdDiagram diagram)
        {
            var builder = new StringBuilder("erDiagram");

            foreach (var entity in diagram.Entities.OrderBy(e => e.Id, StringComparer.Ordinal))
            {
                builder.Append("\n    ").Append(entity.Id);

                if (entity.Alias != null)
                {
                    builder.Append("[\"").Append(MermaidIdentifiers.Quoted(entity.Alias)).Append("\"]");
                }

                if (entity.Attributes.Length == 0)
                {
                    continue;
                }

                builder.Append(" {");

                foreach (var attribute in entity.Attributes)
                {
                    builder.Append("\n        ").Append(attribute.Type).Append(' ').Append(attribute.Name);

                    if (attribute.Keys.Length > 0)
                    {
                        builder.Append(' ').Append(attribute.Keys);
                    }
                }

                builder.Append("\n    }");
            }

            foreach (var link in diagram.Links)
            {
                builder.Append("\n    ").Append(link.LeftId).Append(' ').Append(link.LeftMarker).Append(link.Line)
                    .Append(link.RightMarker).Append(' ').Append(link.RightId).Append(" : \"")
                    .Append(MermaidIdentifiers.Quoted(link.Label)).Append('"');
            }

            return MarkdownText.Fence("mermaid", builder.ToString());
        }
    }
}
