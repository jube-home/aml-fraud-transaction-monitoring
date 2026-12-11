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
                    "Lists every model of the caller's tenant (entity analysis models, Exhaustive adaptations, " +
                    "Advanced Analytics trained models and HTTP Adaptations) with each model's parent, latest " +
                    "drift status, last approval and where its governance statement stands: whether one is " +
                    "recorded, the accountable person, the model risk tier and whether its review is current, " +
                    "due within 30 days, overdue or triggered by drift.",
                    ModelGovernanceService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ModelGovernanceGet", OperationKind.Read, true, false,
                    "Returns one model's current governance statement (owner, intended purpose, risk tier, " +
                    "human oversight and next review date) and its earlier versions, newest first.",
                    ModelGovernanceService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ModelGovernanceListOwners", OperationKind.Read, true, false,
                    "Lists the names of the users who can be the accountable owner of a model: the active users of " +
                    "the caller's tenant who hold Read Write Model.",
                    ModelGovernanceService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ModelGovernanceListDriftObservations", OperationKind.Read, true, false,
                    "Lists the drift checks of an entity analysis model's scores and of whether each activation rule " +
                    "matched, newest first, against both the " +
                    "sliding baseline and the fixed baseline of the live version.",
                    ModelGovernanceService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ModelGovernanceGetSignalAnalysis", OperationKind.Read, true, false,
                    "What an entity analysis model's signals fired on over a period of days, for the whole period " +
                    "and per month: all transactions, each activation rule (fired when it matched) and each score at " +
                    "its monitoring threshold (fired when the score breached it, which is not an activation), with " +
                    "how many fired transactions were held or declined, how many carry each transaction tag and how " +
                    "many carry none.",
                    ModelGovernanceService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ModelGovernanceSet", OperationKind.Write, false, false,
                    "Records a new version of a model's governance statement: the accountable person, what the " +
                    "model is for, its risk tier and how a person oversees it. The accountable person must be a " +
                    "name from ModelGovernanceListOwners.",
                    ModelGovernanceService.RequiredPermissions)
            ]);
        }
    }
}
