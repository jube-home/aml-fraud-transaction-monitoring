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
using Jube.Service.EntityAnalysisModelGatewayRule;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddEntityAnalysisModelGatewayRule(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleList", OperationKind.Read, true, false,
                    "Lists Gateway Rules for the caller's tenant, keyset-paged and capped.",
                    EntityAnalysisModelGatewayRuleService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleFilterFields", OperationKind.Read, true, false,
                    "Lists the fields a query builder JSON filter over Gateway Rules may use.",
                    EntityAnalysisModelGatewayRuleService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleFilter", OperationKind.Read, true, false,
                    "Returns the Gateway Rules matching query builder JSON, keyset-paged and capped.",
                    EntityAnalysisModelGatewayRuleService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleCount", OperationKind.Read, true, false,
                    "Counts the Gateway Rules matching query builder JSON, optionally grouped by a field.",
                    EntityAnalysisModelGatewayRuleService.ListPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleGet", OperationKind.Read, true, false,
                    "Returns one Gateway Rule by id, scoped to the caller's tenant.",
                    EntityAnalysisModelGatewayRuleService.ReadPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleGetByGuid", OperationKind.Read, true, false,
                    "Returns one Gateway Rule by Guid, scoped to the caller's tenant.",
                    EntityAnalysisModelGatewayRuleService.ReadPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleGetByEntityAnalysisModelId", OperationKind.Read, true,
                    false,
                    "Lists Gateway Rules belonging to a given Model, scoped to the caller's tenant.",
                    EntityAnalysisModelGatewayRuleService.ReadPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleCreate", OperationKind.Write, false, false,
                    "Registers a Gateway Rule under a Model in the caller's tenant; calling twice creates two.",
                    EntityAnalysisModelGatewayRuleService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleValidate", OperationKind.Read, true, false,
                    "Validates a Gateway Rule without saving it and returns every failure.",
                    EntityAnalysisModelGatewayRuleService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleParseRule", OperationKind.Read, true, false,
                    "Parses and compiles a Gateway Rule's rule text as the engine would and returns each located error.",
                    EntityAnalysisModelGatewayRuleService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleExecute", OperationKind.Read, true, false,
                    "Runs a Gateway Rule against an invocation context as the engine would and returns the result.",
                    EntityAnalysisModelGatewayRuleService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleBuildRuleFromBuilderJson", OperationKind.Read, true, false,
                    "Turns query builder JSON into a Gateway Rule's rule text as the browser builder would, and parses it.",
                    EntityAnalysisModelGatewayRuleService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleUpdate", OperationKind.Write, true, false,
                    "Updates a Gateway Rule in the caller's tenant by id.",
                    EntityAnalysisModelGatewayRuleService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleDelete", OperationKind.Delete, true, true,
                    "Soft-deletes a Gateway Rule in the caller's tenant by id.",
                    EntityAnalysisModelGatewayRuleService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleResetCounter", OperationKind.Write, true, true,
                    "Resets the activation and evaluation counters for a Gateway Rule in the caller's tenant to zero.",
                    EntityAnalysisModelGatewayRuleService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleResubmit", OperationKind.Write, false, false,
                    "Resubmits a rejected Gateway Rule for approval again, unchanged, opening a fresh approval cycle.",
                    EntityAnalysisModelGatewayRuleService.WritePermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelGatewayRuleRetract", OperationKind.Write, false, false,
                    "Retracts a rejected Gateway Rule, restoring it to its last approved version without a new approval cycle.",
                    EntityAnalysisModelGatewayRuleService.WritePermissions)
            ]);
        }
    }
}