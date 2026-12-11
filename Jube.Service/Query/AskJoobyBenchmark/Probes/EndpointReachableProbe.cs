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
    public sealed class EndpointReachableProbe : CompatibilityProbe
    {
        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.EndpointReachable;

        public override bool Blocking => true;

        protected override AskJoobyProbeOutcome OnError => AskJoobyProbeOutcome.Failed;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var options = ProbeSupport.Options(context, thinking: false, maxOutputTokens: 256);
            var response = await ProbeSupport.SendAsync(context,
                ProbeSupport.User("Reply with the single word: ready"), options, token).ConfigureAwait(false);

            return Of(string.IsNullOrWhiteSpace(response.Text) && response.Messages.Count == 0
                ? AskJoobyProbeOutcome.Failed
                : AskJoobyProbeOutcome.Passed);
        }
    }
}
