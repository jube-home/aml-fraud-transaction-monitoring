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

namespace Jube.Service.Charts.Datasource.Template.Models
{
    internal sealed class TemplateFrame(
        string? tag,
        List<TemplateAttribute> attributes,
        IReadOnlySet<string> names,
        int start)
    {
        public string? Tag { get; } = tag;
        public List<TemplateAttribute> Attributes { get; } = attributes;
        public IReadOnlySet<string> Names { get; } = names;
        public int Start { get; } = start;
        public List<TemplateNode> Children { get; } = [];
        public TemplateBranch Branch { get; init; }
        public TemplateExpression? Condition { get; init; }
        public TemplateLoop? Loop { get; init; }
    }
}