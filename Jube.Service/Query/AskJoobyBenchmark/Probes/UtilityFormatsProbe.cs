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


using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.AskJooby.Prompts;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed class UtilityFormatsProbe : CompatibilityProbe
    {
        private static readonly string[] candidates = ["case-analyst", "model-builder", "access-admin"];

        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.UtilityFormats;

        public override bool Blocking => false;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var title = await AskAsync(context, UtilityPrompts.Title("Why was the payment from account 4471 held overnight?"), token)
                .ConfigureAwait(false);

            var titleLine = (title ?? string.Empty).Trim();
            var titleOk = titleLine.Length > 0 && !titleLine.Contains('\n') && titleLine.Split(' ',
                StringSplitOptions.RemoveEmptyEntries).Length <= 6 && !titleLine.Contains('"');

            var suggestions = await AskAsync(context,
                UtilityPrompts.Suggestions("The rule fired because the amount was above the daily limit. You can raise the limit in the rule settings."),
                token).ConfigureAwait(false);

            var lines = (suggestions ?? string.Empty)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(3).ToArray();
            var suggestionsOk = lines.All(a => !a.StartsWith('-') && !a.StartsWith('*') && !char.IsDigit(a[0]));

            var options = string.Join("\n", candidates.Select(s => $"- {s}: {Describe(s)}"));
            var router = await AskAsync(context,
                UtilityPrompts.Router(options, string.Empty, string.Empty, "Open the case for the held payment"), token)
                .ConfigureAwait(false);

            var routerOk = candidates.Contains(router.Trim().Trim('.', '"').ToLowerInvariant());

            if (!routerOk)
            {
                return Of(AskJoobyProbeOutcome.Failed);
            }

            return Of(titleOk && suggestionsOk ? AskJoobyProbeOutcome.Passed : AskJoobyProbeOutcome.Warning);
        }

        private static string Describe(string name)
        {
            return name switch
            {
                "case-analyst" => "works cases: reading, assigning and closing them",
                "model-builder" => "builds and edits detection models and rules",
                _ => "manages users, roles and permissions"
            };
        }

        private static async Task<string> AskAsync(ProbeContext context, string prompt, CancellationToken token)
        {
            var options = ProbeSupport.Options(context, thinking: false, maxOutputTokens: 256, temperature: 0f);
            var response = await ProbeSupport.SendAsync(context, ProbeSupport.User(prompt), options, token)
                .ConfigureAwait(false);

            return response.Text;
        }
    }
}
