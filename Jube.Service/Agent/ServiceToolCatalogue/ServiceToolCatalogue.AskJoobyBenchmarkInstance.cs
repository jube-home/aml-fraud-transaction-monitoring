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
using Jube.Service.Repository.AskJoobyBenchmarkInstance;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddAskJoobyBenchmarkInstance(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "AskJoobyBenchmarkInstanceStart", OperationKind.Write, false, false,
                    "Queues a compatibility check, a benchmark or a load sweep of a model profile. The prompts of the run are sent to the endpoint of the profile and tokens are spent, so ConfirmExternalEgress must be true. Landlord only.",
                    AskJoobyBenchmarkInstanceService.RequiredPermissions,
                    AskJoobyBenchmarkInstanceService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyBenchmarkInstanceList", OperationKind.Read, true, false,
                    "Lists the compatibility checks, benchmark runs and load sweeps, newest first, with status, progress and counts. Landlord only.",
                    AskJoobyBenchmarkInstanceService.RequiredPermissions,
                    AskJoobyBenchmarkInstanceService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyBenchmarkInstanceGet", OperationKind.Read, true, false,
                    "Returns one run with its status, progress, stop cause and tokens, optionally waiting up to 30 seconds for it to finish. Landlord only.",
                    AskJoobyBenchmarkInstanceService.RequiredPermissions,
                    AskJoobyBenchmarkInstanceService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyBenchmarkInstanceListProbeResults", OperationKind.Read, true, false,
                    "Lists the probes of a compatibility check with their outcome, what was observed and what to change. Landlord only.",
                    AskJoobyBenchmarkInstanceService.RequiredPermissions,
                    AskJoobyBenchmarkInstanceService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyBenchmarkInstanceListAskResults", OperationKind.Read, true, false,
                    "Lists the asks of a benchmark run with pass or fail, tools called against expected, tokens, time and failures. Landlord only.",
                    AskJoobyBenchmarkInstanceService.RequiredPermissions,
                    AskJoobyBenchmarkInstanceService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyBenchmarkInstanceSummary", OperationKind.Read, true, false,
                    "Summarises a benchmark run per capability area, the roles a model can fill for a compatibility check, or the levels of a load sweep. Landlord only.",
                    AskJoobyBenchmarkInstanceService.RequiredPermissions,
                    AskJoobyBenchmarkInstanceService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyBenchmarkInstanceCompare", OperationKind.Read, true, false,
                    "Compares benchmark runs side by side and recommends the smallest model that clears the bar per role and memory tier. Landlord only.",
                    AskJoobyBenchmarkInstanceService.RequiredPermissions,
                    AskJoobyBenchmarkInstanceService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyBenchmarkInstanceCancel", OperationKind.Write, true, false,
                    "Stops a pending or running run, keeping any partial result. Landlord only.",
                    AskJoobyBenchmarkInstanceService.RequiredPermissions,
                    AskJoobyBenchmarkInstanceService.RequiresLandlord)
            ]);
        }
    }
}