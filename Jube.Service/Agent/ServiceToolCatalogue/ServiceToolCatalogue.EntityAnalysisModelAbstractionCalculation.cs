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
using Jube.Service.EntityAnalysisModelAbstractionCalculation;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddEntityAnalysisModelAbstractionCalculation(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationList", OperationKind.Read, true, false,
                    "Lists Abstraction Calculations for the caller's tenant, keyset-paged and capped.",
                    EntityAnalysisModelAbstractionCalculationService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationFilterFields", OperationKind.Read, true, false,
                    "Lists the fields a query builder JSON filter over Abstraction Calculations may use.",
                    EntityAnalysisModelAbstractionCalculationService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationFilter", OperationKind.Read, true, false,
                    "Returns the Abstraction Calculations matching query builder JSON, keyset-paged and capped.",
                    EntityAnalysisModelAbstractionCalculationService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationCount", OperationKind.Read, true, false,
                    "Counts the Abstraction Calculations matching query builder JSON, optionally grouped by a field.",
                    EntityAnalysisModelAbstractionCalculationService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationGet", OperationKind.Read, true, false,
                    "Returns one Abstraction Calculation by id, scoped to the caller's tenant.",
                    EntityAnalysisModelAbstractionCalculationService.ReadPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationGetByGuid", OperationKind.Read, true, false,
                    "Returns one Abstraction Calculation by Guid, scoped to the caller's tenant.",
                    EntityAnalysisModelAbstractionCalculationService.ReadPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationGetByEntityAnalysisModelId", OperationKind.Read, true,
                    false,
                    "Lists Abstraction Calculations belonging to a given Model, scoped to the caller's tenant.",
                    EntityAnalysisModelAbstractionCalculationService.ReadPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationCreate", OperationKind.Write, false, false,
                    "Registers an Abstraction Calculation under a Model in the caller's tenant; calling twice creates two.",
                    EntityAnalysisModelAbstractionCalculationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationValidate", OperationKind.Read, true, false,
                    "Validates an Abstraction Calculation without saving it and returns every failure.",
                    EntityAnalysisModelAbstractionCalculationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationParseRule", OperationKind.Read, true, false,
                    "Parses and compiles an Abstraction Calculation's rule text as the engine would and returns each located error.",
                    EntityAnalysisModelAbstractionCalculationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationExecute", OperationKind.Read, true, false,
                    "Runs an Abstraction Calculation against an invocation context as the engine would and returns the result.",
                    EntityAnalysisModelAbstractionCalculationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationUpdate", OperationKind.Write, true, false,
                    "Updates an Abstraction Calculation in the caller's tenant by id.",
                    EntityAnalysisModelAbstractionCalculationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationDelete", OperationKind.Delete, true, true,
                    "Soft-deletes an Abstraction Calculation in the caller's tenant by id.",
                    EntityAnalysisModelAbstractionCalculationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationResubmit", OperationKind.Write, false, false,
                    "Resubmits a rejected Abstraction Calculation for approval again, unchanged, opening a fresh approval cycle.",
                    EntityAnalysisModelAbstractionCalculationService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelAbstractionCalculationRetract", OperationKind.Write, false, false,
                    "Retracts a rejected Abstraction Calculation, restoring it to its last approved version without a new approval cycle.",
                    EntityAnalysisModelAbstractionCalculationService.WritePermissions)
            ]);
        }
    }
}