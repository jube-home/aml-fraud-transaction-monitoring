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
    public sealed class ChatPresentationProbe : CompatibilityProbe
    {
        public const string Prompt =
            "Answer as a short chat message about three payment rules. It must contain, in this order: a second-level markdown heading, " +
            "a bulleted list of two items, a markdown table with three columns (Rule, Hits, Share) whose Share column is right aligned and numeric, " +
            "a fenced code block in json with one small object, and one fenced block marked svg that holds a tiny valid svg diagram of three boxes joined by arrows. " +
            "Do not wrap the whole message in a markdown code fence, use no raw html outside the svg block, and include no images.";

        private const int SampleLimit = 8000;

        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.ChatPresentation;

        public override bool Blocking => false;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var options = ProbeSupport.Options(context, thinking: false);
            var reply = await ProbeSupport.StreamAsync(context, ProbeSupport.User(Prompt), options, token)
                .ConfigureAwait(false);

            var result = PresentationCheck.Check(reply.Text);
            var sample = reply.Text.Length > SampleLimit ? reply.Text[..SampleLimit] : reply.Text;

            return Of(result.Outcome, (int)result.Finding, sample: sample);
        }
    }
}
