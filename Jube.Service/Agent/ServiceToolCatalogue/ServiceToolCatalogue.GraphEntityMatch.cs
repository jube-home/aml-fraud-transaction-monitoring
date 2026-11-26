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

using Jube.Service.Agent.Models;
using Jube.Service.Query.Graph;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddGraphEntityMatch(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "GraphEntityMatchList", OperationKind.Read, true, false,
                    "Lists candidate matches between graph entities that the platform has suggested may be the " +
                    "same real-world entity, optionally filtered to one decision state and capped.",
                    GraphEntityMatchService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "GraphEntityMatchListByNodeId", OperationKind.Read, true, false,
                    "Lists the candidate entity matches that involve one graph node, whatever their decision " +
                    "state.",
                    GraphEntityMatchService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "GraphEntityMatchDecide", OperationKind.Write, true, false,
                    "Records the decision on a candidate entity match: confirm it as the same entity, reject " +
                    "it, or undo an earlier decision back to pending.",
                    GraphEntityMatchService.RequiredPermissions)
            ]);
        }
    }
}
