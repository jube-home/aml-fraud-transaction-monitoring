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
using Jube.Service.Repository.EntityAnalysisModelReleaseHook;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddEntityAnalysisModelReleaseHook(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "EntityAnalysisModelReleaseHookList", OperationKind.Read, true, false,
                    "Lists every Model release hook visible to the caller's tenant.",
                    EntityAnalysisModelReleaseHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelReleaseHookGetByEntityAnalysisModelId", OperationKind.Read, true, false,
                    "Lists the release hooks of a Model, each chosen by a field of the payload of a held transaction.",
                    EntityAnalysisModelReleaseHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelReleaseHookGet", OperationKind.Read, true, false,
                    "Returns one Model release hook by Id.",
                    EntityAnalysisModelReleaseHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelReleaseHookCreate", OperationKind.Write, false, false,
                    "Creates the web hook of a Model called to release or refuse a held payment, with literal host " +
                    "and tokens only in the path and query; used once approved. The credential is the name of an " +
                    "environment variable.",
                    EntityAnalysisModelReleaseHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelReleaseHookValidate", OperationKind.Read, true, false,
                    "Runs every check a create or update of a Model release hook would run, storing nothing.",
                    EntityAnalysisModelReleaseHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelReleaseHookUpdate", OperationKind.Write, true, false,
                    "Updates an unlocked Model release hook; the change is used once approved.",
                    EntityAnalysisModelReleaseHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelReleaseHookDelete", OperationKind.Delete, true, true,
                    "Soft-deletes an unlocked Model release hook; it stays in use until the deletion is approved.",
                    EntityAnalysisModelReleaseHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelReleaseHookResubmit", OperationKind.Write, false, false,
                    "Resubmits a rejected Model release hook for approval again, unchanged.",
                    EntityAnalysisModelReleaseHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityAnalysisModelReleaseHookRetract", OperationKind.Write, false, false,
                    "Retracts a rejected Model release hook to its last approved version.",
                    EntityAnalysisModelReleaseHookService.RequiredPermissions)
            ]);
        }
    }
}