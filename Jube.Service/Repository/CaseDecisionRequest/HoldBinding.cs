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

using BindingRow = Jube.Data.Poco.ProcessBinding;

namespace Jube.Service.Repository.CaseDecisionRequest
{
    internal static class HoldBinding
    {
        private const short Deciding = 2;

        public static BindingRow? Choose(BindingRow? releaseHook, BindingRow? workflow)
        {
            var hookRow = releaseHook is { Enabled: true, ModeId: Deciding } ? releaseHook : null;
            var workflowRow = workflow is { Enabled: true, ModeId: Deciding } ? workflow : null;

            if (hookRow is null || workflowRow is null)
            {
                return hookRow ?? workflowRow;
            }

            return new BindingRow
            {
                Id = hookRow.Id,
                Guid = hookRow.Guid,
                TenantRegistryId = hookRow.TenantRegistryId,
                EntityKindId = hookRow.EntityKindId,
                EntityGuid = hookRow.EntityGuid,
                DefinitionKey = hookRow.DefinitionKey,
                ModeId = hookRow.ModeId,
                Enabled = hookRow.Enabled,
                DecisionKindId = hookRow.DecisionKindId,
                ExpireAfterHours = hookRow.ExpireAfterHours,
                RequiredApprovers = Math.Max(hookRow.RequiredApprovers, workflowRow.RequiredApprovers)
            };
        }
    }
}
