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

using System.Text.Json;
using System.Text.RegularExpressions;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed partial class JsonModeProbe : CompatibilityProbe
    {
        [GeneratedRegex(@"^```(?:json)?\s*([\s\S]*?)\s*```$", RegexOptions.IgnoreCase)]
        private static partial Regex Fence();

        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.JsonMode;

        public override bool Blocking => false;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var options = ProbeSupport.Options(context, thinking: false, maxOutputTokens: 512,
                format: ChatResponseFormat.Json);

            ChatResponse response;

            try
            {
                response = await ProbeSupport.SendAsync(context,
                    ProbeSupport.User(
                        "Return a JSON object with two fields: \"city\" set to \"Lisbon\" and \"count\" set to 3. Return only the JSON."),
                    options, token).ConfigureAwait(false);
            }
            catch (System.ClientModel.ClientResultException ex) when (ex.Status is 400 or 404 or 422)
            {
                return Of(AskJoobyProbeOutcome.Failed);
            }

            var text = response.Text.Trim();

            if (Valid(text))
            {
                return Of(AskJoobyProbeOutcome.Passed);
            }

            var match = Fence().Match(text);

            return Of(match.Success && Valid(match.Groups[1].Value)
                ? AskJoobyProbeOutcome.Warning
                : AskJoobyProbeOutcome.Failed);
        }

        private static bool Valid(string text)
        {
            try
            {
                using var document = JsonDocument.Parse(text);

                return document.RootElement.ValueKind == JsonValueKind.Object
                       && document.RootElement.TryGetProperty("city", out _)
                       && document.RootElement.TryGetProperty("count", out _);
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}