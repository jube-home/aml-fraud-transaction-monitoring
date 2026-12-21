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

using System.Text.RegularExpressions;
using Jube.AskJooby.Validation;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed partial class ValidatorFormatProbe : CompatibilityProbe
    {
        private const string Question = "What is the capital of France?";
        private const string Docs = "[Document/Geography] The capital of France is Paris.";

        [GeneratedRegex(@"^\s*STATUS:\s*(PASSED|FAILED)", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
        private static partial Regex Status();

        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.ValidatorFormat;

        public override bool Blocking => false;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var good = await VerdictAsync(context, "The capital of France is Paris.", token).ConfigureAwait(false);
            var bad = await VerdictAsync(context, "The capital of France is Lyon.", token).ConfigureAwait(false);

            if (good is null || bad is null)
            {
                return Of(AskJoobyProbeOutcome.Failed);
            }

            return Of(good == true && bad == false ? AskJoobyProbeOutcome.Passed : AskJoobyProbeOutcome.Warning);
        }

        private static async Task<bool?> VerdictAsync(ProbeContext context, string reply, CancellationToken token)
        {
            var options = ProbeSupport.Options(context, thinking: false, maxOutputTokens: 512, temperature: 0f);
            var response = await ProbeSupport.SendAsync(context,
                    ProbeSupport.User(ResponseValidator.BuildTask(Question, Docs, reply)), options, token)
                .ConfigureAwait(false);

            var match = Status().Match(response.Text);

            return match.Success
                ? string.Equals(match.Groups[1].Value, "PASSED", StringComparison.OrdinalIgnoreCase)
                : null;
        }
    }
}