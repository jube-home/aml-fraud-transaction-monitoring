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

namespace Jube.Engine.EntityAnalysisModelInvoke.Extraction
{
    internal sealed class FastPathPlanNode
    {
        private readonly Dictionary<string, FastPathPlanNode> children = new(StringComparer.Ordinal);
        private readonly Dictionary<int, FastPathPlanNode> items = [];

        internal List<int> Terminals { get; } = [];

        internal int ChildCount => children.Count;

        internal FastPathPlanNode ChildNamed(string name)
        {
            if (children.TryGetValue(name, out var existing))
            {
                return existing;
            }

            if (children.Count >= FastPathPlan.MaximumTrackedChildren)
            {
                return null;
            }

            var created = new FastPathPlanNode { Ordinal = children.Count };

            children.Add(name, created);

            return created;
        }

        internal FastPathPlanNode ChildIndexed(int index)
        {
            if (items.TryGetValue(index, out var existing))
            {
                return existing;
            }

            var created = new FastPathPlanNode();

            items.Add(index, created);

            return created;
        }

        internal int Ordinal { get; private init; }

        internal bool TryGetNamed(string name, out FastPathPlanNode node)
        {
            return children.TryGetValue(name, out node);
        }

        internal bool TryGetIndexed(int index, out FastPathPlanNode node)
        {
            return items.TryGetValue(index, out node);
        }
    }
}
