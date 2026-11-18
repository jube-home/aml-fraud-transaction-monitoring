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
using Jube.Service.EntityAnalysisModelHttpAdaptation;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddEntityAnalysisModelHttpAdaptation(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationList", OperationKind.Read, true, false,
                    "Lists HTTP Adaptations for the caller's tenant, keyset-paged and capped.",
                    EntityAnalysisModelHttpAdaptationService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationFilterFields", OperationKind.Read, true, false,
                    "Lists the fields a query builder JSON filter over HTTP Adaptations may use.",
                    EntityAnalysisModelHttpAdaptationService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationFilter", OperationKind.Read, true, false,
                    "Returns the HTTP Adaptations matching query builder JSON, keyset-paged and capped.",
                    EntityAnalysisModelHttpAdaptationService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationCount", OperationKind.Read, true, false,
                    "Counts the HTTP Adaptations matching query builder JSON, optionally grouped by a field.",
                    EntityAnalysisModelHttpAdaptationService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationGet", OperationKind.Read, true, false,
                    "Returns one HTTP Adaptation by id, scoped to the caller's tenant.",
                    EntityAnalysisModelHttpAdaptationService.ReadPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationGetByGuid", OperationKind.Read, true, false,
                    "Returns one HTTP Adaptation by Guid, scoped to the caller's tenant.",
                    EntityAnalysisModelHttpAdaptationService.ReadPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationGetByEntityAnalysisModelId", OperationKind.Read, true,
                    false,
                    "Lists HTTP Adaptations belonging to a given Model, scoped to the caller's tenant.",
                    EntityAnalysisModelHttpAdaptationService.ReadPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationCreate", OperationKind.Write, false, false,
                    "Registers an HTTP Adaptation under a Model in the caller's tenant; calling twice creates two.",
                    EntityAnalysisModelHttpAdaptationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationValidate", OperationKind.Read, true, false,
                    "Validates a HTTP Adaptation without saving it and returns every failure.",
                    EntityAnalysisModelHttpAdaptationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationUpdate", OperationKind.Write, true, false,
                    "Updates an HTTP Adaptation in the caller's tenant by id.",
                    EntityAnalysisModelHttpAdaptationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationDelete", OperationKind.Delete, true, true,
                    "Soft-deletes an HTTP Adaptation in the caller's tenant by id.",
                    EntityAnalysisModelHttpAdaptationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationResubmit", OperationKind.Write, false, false,
                    "Resubmits a rejected HTTP Adaptation for approval again, unchanged, opening a fresh approval cycle.",
                    EntityAnalysisModelHttpAdaptationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelHttpAdaptationRetract", OperationKind.Write, false, false,
                    "Retracts a rejected HTTP Adaptation, restoring it to its last approved version without a new approval cycle.",
                    EntityAnalysisModelHttpAdaptationService.WritePermissions)
            ]);
        }
    }
}