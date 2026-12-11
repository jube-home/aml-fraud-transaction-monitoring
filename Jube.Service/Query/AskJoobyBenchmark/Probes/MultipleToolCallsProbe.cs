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
    public sealed class MultipleToolCallsProbe : CompatibilityProbe
    {
        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.MultipleToolCalls;

        public override bool Blocking => false;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var pair = ProbeSupport.WithRequired(context.Toolbox, 1).Take(2).ToList();

            if (pair.Count < 2)
            {
                return Of(AskJoobyProbeOutcome.Skipped);
            }

            var first = ProbeSupport.SampleArguments(pair[0].Tool, out _);
            var second = ProbeSupport.SampleArguments(pair[1].Tool, out _);
            var options = ProbeSupport.Options(context, context.Toolbox, false);
            var messages = ProbeSupport.User(
                $"I need two things done at once. Call the function {pair[0].Tool.Name} with {first} and also call the function {pair[1].Tool.Name} with {second}. Make both calls in this one reply. Do not reply in text.");

            var response = await ProbeSupport.SendAsync(context, messages, options, token).ConfigureAwait(false);

            var calls = response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().ToList();

            if (calls.Select(s => s.Name).Distinct().Count() >= 2)
            {
                return Of(AskJoobyProbeOutcome.Passed, observedValue: calls.Count);
            }

            if (calls.Count == 0)
            {
                return Of(AskJoobyProbeOutcome.Failed);
            }

            foreach (var message in response.Messages)
            {
                messages.Add(message);
            }

            messages.Add(new ChatMessage(ChatRole.Tool,
                [new FunctionResultContent(calls[0].CallId, "{\"status\":\"ok\"}")]));

            var next = await ProbeSupport.SendAsync(context, messages, options, token).ConfigureAwait(false);
            var later = next.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>()
                .Any(a => a.Name != calls[0].Name);

            return Of(later ? AskJoobyProbeOutcome.Warning : AskJoobyProbeOutcome.Failed);
        }
    }
}
