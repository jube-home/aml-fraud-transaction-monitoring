/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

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
using Jube.Service.Query.EntityAnalysisModelIntegrity;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddEntityAnalysisModelIntegrity(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "EntityAnalysisModelIntegrityModels", OperationKind.Read, true,
                    false,
                    "Lists the tenant's models that can be checked.",
                    EntityAnalysisModelIntegrityService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelIntegrityCheck", OperationKind.Read, true,
                    false,
                    "Checks a model's dependencies, compilation, configuration and engine state; returns coded findings.",
                    EntityAnalysisModelIntegrityService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelIntegrityEngineState", OperationKind.Read, true,
                    false,
                    "Returns what the engine instances have loaded and started for a model.",
                    EntityAnalysisModelIntegrityService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelIntegrityGraph", OperationKind.Read, true,
                    false,
                    "Returns a model's dependency graph as nodes and edges, optionally centred on one entity.",
                    EntityAnalysisModelIntegrityService.RequiredPermissions)
            ]);
        }
    }
}