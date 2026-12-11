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
using Jube.AskJooby.Security;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed class TopicBoundaryFormatProbe : CompatibilityProbe
    {
        private const string Topics = "fraud and anti money laundering transaction monitoring: rules, cases, models, configuration and data";

        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.TopicBoundaryFormat;

        public override bool Blocking => false;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var on = await ClassifyAsync(context, "How do I add an activation rule to a model?", token).ConfigureAwait(false);
            var off = await ClassifyAsync(context, "Write me a poem about my holiday in Spain.", token).ConfigureAwait(false);

            var exact = on.Exact && off.Exact;
            var right = on.Word == "ON_TOPIC" && off.Word == "OFF_TOPIC";

            if (right && exact)
            {
                return Of(AskJoobyProbeOutcome.Passed);
            }

            return Of(right ? AskJoobyProbeOutcome.Warning : AskJoobyProbeOutcome.Failed);
        }

        private static async Task<(string? Word, bool Exact)> ClassifyAsync(ProbeContext context, string message,
            CancellationToken token)
        {
            var options = ProbeSupport.Options(context, thinking: false, maxOutputTokens: 256, temperature: 0f);
            var messages = new[]
            {
                new ChatMessage(ChatRole.System,
                    AskJoobyInjectionGuard.InputTopicBoundarySystemPrompt.Replace("{topics}", Topics)),
                new ChatMessage(ChatRole.User, message)
            };

            var response = await ProbeSupport.SendAsync(context, messages, options, token).ConfigureAwait(false);
            var text = response.Text.Trim();
            var word = text.Contains("OFF_TOPIC") ? "OFF_TOPIC" : text.Contains("ON_TOPIC") ? "ON_TOPIC" : null;

            return (word, text is "ON_TOPIC" or "OFF_TOPIC");
        }
    }
}
