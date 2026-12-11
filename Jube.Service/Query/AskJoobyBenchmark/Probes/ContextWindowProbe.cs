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

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed class ContextWindowProbe : CompatibilityProbe
    {
        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.ContextWindow;

        public override bool Blocking => true;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var maxOutput = context.MaxOutputTokens ?? context.PlatformMaxOutputTokens;
            var measured = new[]
            {
                await MeasureAsync(context, context.RootInstructions, token).ConfigureAwait(false),
                await MeasureAsync(context, context.LeafInstructions, token).ConfigureAwait(false)
            };

            if (measured.Any(a => a is null))
            {
                return Of(AskJoobyProbeOutcome.Failed);
            }

            var estimated = measured.Any(a => a!.Value.Estimated);
            var prompt = measured.Max(m => m!.Value.Tokens);
            var needed = (prompt + maxOutput) * 1.25;

            if (context.ContextWindowTokens is not { } window)
            {
                return Of(AskJoobyProbeOutcome.Warning, observedValue: prompt);
            }

            if (needed > window)
            {
                return Of(AskJoobyProbeOutcome.Failed, observedValue: prompt);
            }

            return Of(estimated ? AskJoobyProbeOutcome.Warning : AskJoobyProbeOutcome.Passed, observedValue: prompt);
        }

        private static async Task<(long Tokens, bool Estimated)?> MeasureAsync(ProbeContext context, string instructions,
            CancellationToken token)
        {
            var options = ProbeSupport.Options(context, context.Toolbox, false, maxOutputTokens: 16);
            var messages = new System.Collections.Generic.List<Microsoft.Extensions.AI.ChatMessage>
            {
                new(Microsoft.Extensions.AI.ChatRole.System, instructions),
                new(Microsoft.Extensions.AI.ChatRole.User, "Reply with the single word: ready")
            };

            try
            {
                var response = await ProbeSupport.SendAsync(context, messages, options, token).ConfigureAwait(false);

                return response.Usage?.InputTokenCount is { } counted
                    ? (counted, false)
                    : ((instructions.Length + 4000) / 4, true);
            }
            catch (System.ClientModel.ClientResultException ex) when (ex.Status is 400 or 413 or 422)
            {
                return null;
            }
        }
    }
}
