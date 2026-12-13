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

using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public static class RoleVerdicts
    {
        private static readonly AskJoobyCompatibilityProbe[] mainChat =
        [
            AskJoobyCompatibilityProbe.EndpointReachable, AskJoobyCompatibilityProbe.Streaming,
            AskJoobyCompatibilityProbe.ToolCallValidJson, AskJoobyCompatibilityProbe.ToolCallStreaming,
            AskJoobyCompatibilityProbe.ToolResultRoundTrip, AskJoobyCompatibilityProbe.ToolMarkupLeak,
            AskJoobyCompatibilityProbe.ContextWindow
        ];

        public static RoleVerdict Of(IReadOnlyDictionary<AskJoobyCompatibilityProbe, AskJoobyProbeOutcome> outcomes)
        {
            return new RoleVerdict(
                mainChat.All(Passed),
                Passed(AskJoobyCompatibilityProbe.EndpointReachable) && Exactly(AskJoobyCompatibilityProbe
                                                                         .ValidatorFormat)
                                                                     && Exactly(AskJoobyCompatibilityProbe
                                                                         .TopicBoundaryFormat)
                                                                     && NotFailed(AskJoobyCompatibilityProbe
                                                                         .TemperatureZero),
                Passed(AskJoobyCompatibilityProbe.EndpointReachable) &&
                Exactly(AskJoobyCompatibilityProbe.UtilityFormats),
                Passed(AskJoobyCompatibilityProbe.EndpointReachable) && Exactly(AskJoobyCompatibilityProbe.JsonMode));

            bool Passed(AskJoobyCompatibilityProbe probe)
            {
                return outcomes.TryGetValue(probe, out var outcome) && outcome is AskJoobyProbeOutcome.Passed
                    or AskJoobyProbeOutcome.Warning;
            }

            bool Exactly(AskJoobyCompatibilityProbe probe)
            {
                return outcomes.TryGetValue(probe, out var outcome) && outcome == AskJoobyProbeOutcome.Passed;
            }

            bool NotFailed(AskJoobyCompatibilityProbe probe)
            {
                return !outcomes.TryGetValue(probe, out var outcome)
                       || outcome is not (AskJoobyProbeOutcome.Failed or AskJoobyProbeOutcome.Errored);
            }
        }
    }
}