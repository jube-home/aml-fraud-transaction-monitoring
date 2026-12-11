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


using System.Threading;
using System.Threading.Tasks;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed class MaxOutputTokensProbe : CompatibilityProbe
    {
        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.MaxOutputTokens;

        public override bool Blocking => false;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var short16 = ProbeSupport.Options(context, thinking: false, maxOutputTokens: 16);
            var first = await ProbeSupport.SendAsync(context,
                ProbeSupport.User("Write a long and detailed essay on the history of banking, at least five paragraphs."),
                short16, token).ConfigureAwait(false);

            var limited = first.FinishReason == ChatFinishReason.Length;

            try
            {
                var platform = ProbeSupport.Options(context, thinking: false);
                await ProbeSupport.SendAsync(context, ProbeSupport.User("Reply with the single word: ready"), platform,
                    token).ConfigureAwait(false);
            }
            catch (System.ClientModel.ClientResultException ex) when (ex.Status is 400 or 422)
            {
                return Of(AskJoobyProbeOutcome.Failed);
            }

            return Of(limited ? AskJoobyProbeOutcome.Passed : AskJoobyProbeOutcome.Warning);
        }
    }
}
