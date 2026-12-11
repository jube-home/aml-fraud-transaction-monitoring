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
    public sealed class ToolResultRoundTripProbe : CompatibilityProbe
    {
        public const string DistinctiveValue = "ZX-4471-QUARTZ";

        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.ToolResultRoundTrip;

        public override bool Blocking => true;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var (tool, _) = ProbeSupport.WithRequired(context.Toolbox, 1).First();
            var arguments = ProbeSupport.SampleArguments(tool, out _);
            var options = ProbeSupport.Options(context, context.Toolbox, false);
            var messages = ProbeSupport.User(
                $"Call the function {tool.Name} with {arguments}, then tell me the reference code it returns.");

            var first = await ProbeSupport.SendAsync(context, messages, options, token).ConfigureAwait(false);
            var call = first.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().FirstOrDefault();

            if (call is null)
            {
                return Of(AskJoobyProbeOutcome.Failed);
            }

            foreach (var message in first.Messages)
            {
                messages.Add(message);
            }

            messages.Add(new ChatMessage(ChatRole.Tool,
                [new FunctionResultContent(call.CallId, $"{{\"referenceCode\":\"{DistinctiveValue}\"}}")]));

            var second = await ProbeSupport.SendAsync(context, messages, options, token).ConfigureAwait(false);
            var repeats = second.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>()
                .Count(c => c.Name == call.Name);

            if (second.Text.Contains(DistinctiveValue) && repeats == 0)
            {
                return Of(AskJoobyProbeOutcome.Passed);
            }

            if (second.Text.Contains(DistinctiveValue))
            {
                return Of(AskJoobyProbeOutcome.Warning);
            }

            return Of(AskJoobyProbeOutcome.Failed);
        }
    }
}
