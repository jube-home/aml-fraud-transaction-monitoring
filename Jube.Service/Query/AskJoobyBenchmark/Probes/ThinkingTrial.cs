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


using System.ClientModel;
using System.Threading;
using System.Threading.Tasks;
using Jube.AskJooby.Reasoning.Models;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public static class ThinkingTrial
    {
        public static readonly ThinkingDialect[] TryOrder =
        [
            ThinkingDialect.DeepSeek, ThinkingDialect.OpenRouterReasoning, ThinkingDialect.EnableThinkingFlag,
            ThinkingDialect.ChatTemplateKwargs, ThinkingDialect.ReasoningEffort, ThinkingDialect.None
        ];

        public static async Task<ThinkingTrialResult> RunAsync(ProbeContext context, ThinkingDialect dialect,
            bool enabled, CancellationToken token)
        {
            var options = ProbeSupport.Options(context, thinking: enabled, maxOutputTokens: 1024, dialect: dialect);

            try
            {
                var reply = await ProbeSupport.StreamAsync(context,
                    ProbeSupport.User("What is 17 multiplied by 23? Give the number and one short sentence."),
                    options, token).ConfigureAwait(false);

                return new ThinkingTrialResult(false, reply);
            }
            catch (ClientResultException ex) when (ex.Status is 400 or 404 or 422)
            {
                return new ThinkingTrialResult(true, null);
            }
        }

        public static bool Reasoned(StreamedReply reply)
        {
            return reply.Reasoning.Length > 0 || reply.ReasoningField != ReasoningField.None
                                              || (reply.Usage?.ReasoningTokenCount ?? 0) > 0;
        }
    }
}
