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

using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Process.DryRun.Models;

namespace Jube.Service.Process.DryRun
{
    public sealed class ProcessDryRunner(IProcessToolCatalogue? tools = null)
    {
        public const int MaximumSteps = 500;

        public static ProcessDryRunPlan? Plan(string xml)
        {
            var model = ProcessDiagramParser.Parse(xml);

            return model is null ? null : new ProcessDryRunPlan(model, ProcessTaskPolicies.Parse(xml));
        }

        public ProcessDryRunResult Run(string xml, ProcessDryRunInput input)
        {
            var plan = Plan(xml);

            return plan is null ? NotReadable() : Run(plan, input);
        }

        public ProcessDryRunResult Run(ProcessDryRunPlan plan, ProcessDryRunInput input)
        {
            return new ProcessDryRunWalk(plan, input, tools).Run();
        }

        public static ProcessDryRunResult NotReadable()
        {
            return new ProcessDryRunResult(false, null, null,
                new ProcessDryRunProblem(null, "NotReadable",
                    "The diagram could not be read, or it has no start event."),
                [], [], [], [], [], []);
        }
    }
}