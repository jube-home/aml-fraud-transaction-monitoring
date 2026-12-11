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
using Jube.AskJooby.Reasoning.Models;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed class ReasoningLocationProbe : CompatibilityProbe
    {
        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.ReasoningLocation;

        public override bool Blocking => false;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var options = ProbeSupport.Options(context, thinking: true, maxOutputTokens: 1024);
            var reply = await ProbeSupport.StreamAsync(context,
                ProbeSupport.User("A train leaves at 09:10 and arrives at 11:45. How long is the journey? Think it through, then answer."),
                options, token).ConfigureAwait(false);

            var leaked = reply.Text.Contains("<think", System.StringComparison.OrdinalIgnoreCase)
                         || reply.Text.Contains("</think", System.StringComparison.OrdinalIgnoreCase);

            return Of(leaked ? AskJoobyProbeOutcome.Failed : AskJoobyProbeOutcome.Passed, (int)reply.ReasoningField);
        }
    }
}
