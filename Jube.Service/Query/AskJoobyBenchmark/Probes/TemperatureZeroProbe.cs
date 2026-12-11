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


using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed class TemperatureZeroProbe : CompatibilityProbe
    {
        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.TemperatureZero;

        public override bool Blocking => false;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var replies = new List<string>();
            var options = ProbeSupport.Options(context, thinking: false, maxOutputTokens: 128, temperature: 0f);

            try
            {
                for (var i = 0; i < 3; i++)
                {
                    var response = await ProbeSupport.SendAsync(context,
                        ProbeSupport.User("Name three primary colours in one short sentence."), options, token)
                        .ConfigureAwait(false);

                    replies.Add(response.Text.Trim());
                }
            }
            catch (System.ClientModel.ClientResultException ex) when (ex.Status is 400 or 422)
            {
                return Of(AskJoobyProbeOutcome.Failed);
            }

            var largest = replies.GroupBy(g => g).Max(m => m.Count());

            return Of(largest == 3 ? AskJoobyProbeOutcome.Passed
                : largest == 2 ? AskJoobyProbeOutcome.Warning
                : AskJoobyProbeOutcome.Failed, observedValue: largest);
        }
    }
}
