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
using System.Linq;
using Jube.Engine.GraphRecall.Models;

namespace Jube.Engine.GraphRecall
{
    public static class GraphRecallNodeKeyResolver
    {
        public static string Resolve(string field, Guid modelGuid, Guid? registryGuid,
            IReadOnlyList<GraphRecallEdgeKeys> edges)
        {
            var nodes = edges
                .Where(e => (e.EntityAnalysisModelGuid == null || e.EntityAnalysisModelGuid == modelGuid) &&
                            (registryGuid == null || e.GraphRegistryGuid == registryGuid))
                .SelectMany(e => new[]
                {
                    e.FromKey == field ? e.FromNodeKey : null,
                    e.ToKey == field ? e.ToNodeKey : null
                })
                .Where(node => !string.IsNullOrWhiteSpace(node))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            return nodes.Count == 1 ? nodes[0] : field;
        }
    }
}
