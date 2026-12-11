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

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed class ThinkingOffProbe : CompatibilityProbe
    {
        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.ThinkingOff;

        public override bool Blocking => false;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var own = await ThinkingTrial.RunAsync(context, context.ThinkingDialect, false, token).ConfigureAwait(false);

            if (own is { Rejected: false, Reply: { } reply } && !ThinkingTrial.Reasoned(reply))
            {
                return Of(AskJoobyProbeOutcome.Passed, (int)context.ThinkingDialect);
            }

            var accepted = !own.Rejected;

            foreach (var dialect in ThinkingTrial.TryOrder)
            {
                if (dialect == context.ThinkingDialect)
                {
                    continue;
                }

                var other = await ThinkingTrial.RunAsync(context, dialect, false, token).ConfigureAwait(false);

                if (other is { Rejected: false, Reply: { } silent } && !ThinkingTrial.Reasoned(silent))
                {
                    return Of(accepted ? AskJoobyProbeOutcome.Warning : AskJoobyProbeOutcome.Failed, (int)dialect);
                }
            }

            return Of(accepted ? AskJoobyProbeOutcome.Warning : AskJoobyProbeOutcome.Failed, 0);
        }
    }
}
