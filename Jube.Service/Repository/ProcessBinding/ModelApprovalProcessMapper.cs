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

using Jube.Dto.Repository.ModelApprovalProcess;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Process;

namespace Jube.Service.Repository.ProcessBinding
{
    public static class ModelApprovalProcessMapper
    {
        private const int ApproveChange = 9;

        public static ProcessBindingDto ToBinding(ModelApprovalProcessDto approval)
        {
            return new ProcessBindingDto
            {
                Id = approval.Id,
                EntityKind = (int)ProcessBindingEntityKind.Model,
                EntityGuid = approval.EntityGuid,
                DecisionKindId = ApproveChange,
                Mode = ProcessBindingCatalogue.Mode(ApproveChange),
                DefinitionKey = approval.DefinitionKey,
                Enabled = approval.Enabled,
                RequiredApprovers = approval.RequiredApprovers,
                AllowOutside = approval.AllowOutside
            };
        }

        public static bool IsModelApproval(ProcessBindingDto binding)
        {
            return binding is { EntityKind: (int)ProcessBindingEntityKind.Model, DecisionKindId: ApproveChange };
        }

        public static ModelApprovalProcessDto ToModelApproval(ProcessBindingDto binding)
        {
            if (!IsModelApproval(binding))
            {
                throw new NotFoundException(string.Empty);
            }

            return new ModelApprovalProcessDto
            {
                Id = binding.Id,
                EntityGuid = binding.EntityGuid,
                DefinitionKey = binding.DefinitionKey ?? string.Empty,
                Enabled = binding.Enabled,
                RequiredApprovers = binding.RequiredApprovers,
                AllowOutside = binding.AllowOutside,
                DefinitionName = binding.DefinitionName
            };
        }
    }
}