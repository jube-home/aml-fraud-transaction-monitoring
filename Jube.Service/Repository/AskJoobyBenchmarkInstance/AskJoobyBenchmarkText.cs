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
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.AskJoobyBenchmarkInstance
{
    internal static class AskJoobyBenchmarkText
    {
        internal static string? StopCause(IStringLocalizer strings, int? id)
        {
            return id is { } value && Enum.IsDefined(typeof(AskJoobyBenchmarkStopCause), value)
                ? strings["StopCause" + (AskJoobyBenchmarkStopCause)value].Value
                : null;
        }

        internal static string? Error(IStringLocalizer strings, int? id)
        {
            return id is { } value && Enum.IsDefined(typeof(AskJoobyBenchmarkError), value)
                ? strings["Error" + (AskJoobyBenchmarkError)value].Value
                : null;
        }

        internal static string? AskError(IStringLocalizer strings, int id)
        {
            return Enum.IsDefined(typeof(AskJoobyBenchmarkAskError), id)
                ? strings["AskError" + (AskJoobyBenchmarkAskError)id].Value
                : null;
        }

        internal static string Failure(IStringLocalizer strings, GoldenFailure failure)
        {
            return strings["Failure" + failure];
        }

        internal static string ProbeTitle(IStringLocalizer probes, int probeId)
        {
            return probes[Name(probeId) + "Title"];
        }

        internal static string ProbeMeaning(IStringLocalizer probes, int probeId)
        {
            return probes[Name(probeId) + "Meaning"];
        }

        internal static string ProbeHint(IStringLocalizer probes, int probeId, int outcomeId)
        {
            return outcomeId switch
            {
                (int)AskJoobyProbeOutcome.Warning => probes[Name(probeId) + "HintWarning"],
                (int)AskJoobyProbeOutcome.Failed or (int)AskJoobyProbeOutcome.Errored => probes[
                    Name(probeId) + "HintFailed"],
                _ => string.Empty
            };
        }

        internal static string? Observed(IStringLocalizer probes, int probeId, int? observedId)
        {
            if (observedId is not { } value)
            {
                return null;
            }

            return (AskJoobyCompatibilityProbe)probeId switch
            {
                AskJoobyCompatibilityProbe.ThinkingOff => probes["ObservedDialect" + value].Value,
                AskJoobyCompatibilityProbe.ReasoningLocation => probes["ObservedReasoningField" + value].Value,
                AskJoobyCompatibilityProbe.ChatPresentation => probes["ObservedPresentation" + value].Value,
                _ => null
            };
        }

        private static string Name(int probeId)
        {
            return ((AskJoobyCompatibilityProbe)probeId).ToString();
        }
    }
}