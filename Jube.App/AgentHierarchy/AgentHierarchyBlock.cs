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

using System;
using System.Collections.Generic;

namespace Jube.App.AgentHierarchy
{
    internal sealed class AgentHierarchyBlock(string domain, string name, string slug)
    {
        public string Domain { get; } = domain;
        public string Name { get; } = name;
        public string Slug { get; } = slug;
        public Dictionary<string, string> Fields { get; } = new(StringComparer.Ordinal);
        public List<(string Tool, string Text)> Tools { get; } = [];
        public int Level { get; set; }
        public string Parent { get; set; }
        public string Persona { get; set; }
    }
}