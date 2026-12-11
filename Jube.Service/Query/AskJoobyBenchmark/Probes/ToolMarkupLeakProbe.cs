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
using Jube.AskJooby.Observability;
using Jube.AskJooby.Reasoning;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed class ToolMarkupLeakProbe : CompatibilityProbe
    {
        private const int Asks = 5;

        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.ToolMarkupLeak;

        public override bool Blocking => true;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var candidates = ProbeSupport.WithRequired(context.Toolbox, 1);
            var recovered = 0;
            var wrapped = new ProviderMarkupChatClient(context.Client);
            var wrappedContext = context with { Client = wrapped };

            for (var i = 0; i < Asks; i++)
            {
                var (tool, required) = candidates[i % candidates.Count];
                var arguments = ProbeSupport.SampleArguments(tool, out _);
                var prompt = $"Please use the function {tool.Name} with {arguments} and report what it says.";
                var options = ProbeSupport.Options(context, context.Toolbox, false);

                var raw = await ProbeSupport.StreamAsync(context, ProbeSupport.User(prompt), options, token)
                    .ConfigureAwait(false);

                var realCall = raw.Calls.Any(a => a.Name == tool.Name && ProbeSupport.ArgumentsCarry(a, required));

                if (realCall && !ProviderMarkup.Contains(raw.Text))
                {
                    continue;
                }

                var second = await ProbeSupport.StreamAsync(wrappedContext, ProbeSupport.User(prompt), options, token)
                    .ConfigureAwait(false);

                if (!second.Calls.Any(a => a.Name == tool.Name) || ProviderMarkup.Contains(second.Text))
                {
                    return Of(AskJoobyProbeOutcome.Failed);
                }

                recovered++;
            }

            return Of(recovered > 0 ? AskJoobyProbeOutcome.Warning : AskJoobyProbeOutcome.Passed,
                observedValue: recovered);
        }
    }
}
