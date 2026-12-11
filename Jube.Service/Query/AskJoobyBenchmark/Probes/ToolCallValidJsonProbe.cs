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


using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed class ToolCallValidJsonProbe : CompatibilityProbe
    {
        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.ToolCallValidJson;

        public override bool Blocking => true;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var (tool, required) = ProbeSupport.WithRequired(context.Toolbox, 2).FirstOrDefault();

            if (tool is null)
            {
                (tool, required) = ProbeSupport.WithRequired(context.Toolbox, 1).First();
            }

            var arguments = ProbeSupport.SampleArguments(tool, out _);
            var options = ProbeSupport.Options(context, context.Toolbox, false);
            var response = await ProbeSupport.SendAsync(context,
                ProbeSupport.User($"Call the function {tool.Name} now with exactly these arguments: {arguments}. Do not reply in text."),
                options, token).ConfigureAwait(false);

            var call = response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().FirstOrDefault();

            if (call is null || call.Name != tool.Name || !ProbeSupport.ArgumentsCarry(call, required))
            {
                return Of(AskJoobyProbeOutcome.Failed);
            }

            return Of(AskJoobyProbeOutcome.Passed);
        }
    }
}
