/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.AskJooby.Observability;
using Jube.AskJooby.Security.Interfaces;
using Jube.AskJooby.Security.Models;

namespace Jube.AskJooby.Security
{
    public static class AskJoobyHitScreen
    {
        public static async Task<ScreenedHits<T>> ScreenAsync<T>(IReadOnlyList<T> hits, Func<T, string> textOf,
            string pipelineName, string singularNoun, string pluralNoun,
            IAgentGuardRejectionLedger? guardRejectionLedger, IReadOnlyList<AgentGuardRuleSetting>? agentGuardRules,
            CancellationToken token)
        {
            var clean = new List<T>(hits.Count);
            var withheldFindings = new List<AskJoobyGuardFinding>();

            foreach (var hit in hits)
            {
                var finding = await AskJoobyInjectionGuard.CheckToolContentAsync(textOf(hit), agentGuardRules)
                    .ConfigureAwait(false);

                if (finding is null)
                {
                    clean.Add(hit);
                }
                else
                {
                    withheldFindings.Add(finding);
                }
            }

            if (guardRejectionLedger is not null
                && AgentGuardRejection.ForWithheldContent(
                    pipelineName, singularNoun, pluralNoun, withheldFindings) is { } rejection)
            {
                await guardRejectionLedger.RecordAsync(rejection, token).ConfigureAwait(false);
            }

            return new ScreenedHits<T>(clean, withheldFindings.Count);
        }

        public static string WithheldNote(int withheld, string singularNoun, string pluralNoun)
        {
            return withheld == 0
                ? string.Empty
                : $"{withheld} {(withheld == 1 ? singularNoun : pluralNoun)} withheld: they matched " +
                  "prompt-injection screening.";
        }
    }
}
