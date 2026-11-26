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
using Jube.Service.Query.ModelGovernance;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddModelGovernance(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ModelGovernanceList", OperationKind.Read, true, false,
                    "Lists every model of the caller's tenant (entity analysis models and Exhaustive " +
                    "adaptations) with where its governance statement stands: whether one is recorded, the " +
                    "accountable person, the risk tier and whether its review is current, due within 30 days " +
                    "or overdue.",
                    ModelGovernanceService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ModelGovernanceGet", OperationKind.Read, true, false,
                    "Returns one model's current governance statement (owner, intended purpose, risk tier, " +
                    "human oversight, next review date) and its earlier versions, newest first.",
                    ModelGovernanceService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ModelGovernanceSet", OperationKind.Write, false, false,
                    "Records a new version of a model's governance statement: the accountable person, what the " +
                    "model is for, its risk tier and how a person oversees it.",
                    ModelGovernanceService.RequiredPermissions)
            ]);
        }
    }
}
