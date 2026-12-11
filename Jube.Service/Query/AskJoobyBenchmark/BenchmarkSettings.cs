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
using System.Collections.Generic;
using System.Globalization;
using Jube.AskJooby.Settings;
using Jube.Data.Poco;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public static class BenchmarkSettings
    {
        private static readonly string[] raisedRateLimits =
        [
            "AskJoobyMaxMessagesPerUserPerWindow", "AskJoobyMaxMessagesPerTenantPerWindow",
            "AskJoobyMaxConcurrentTurnsPerUser", "AskJoobyMaxConcurrentTurnsPerTenant"
        ];

        public static AskJoobySettingsSnapshot For(Func<string, string?> liveExplicitEnvironment,
            AskJoobyBenchmarkInstance instance, BenchmarkLimits limits)
        {
            var overrides = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["AskJoobyThinkingDialect"] = instance.ThinkingDialectId.ToString(CultureInfo.InvariantCulture),
                ["AskJoobyEnableThinking"] = instance.EnableThinking == 1 ? "True" : "False",
                ["AskJoobyThinkingEffort"] = instance.ThinkingEffort.ToString(CultureInfo.InvariantCulture),
                ["AskJoobyPlanningCallThinking"] = instance.PlanningCallThinking == 1 ? "True" : "False",
                ["AskJoobyRequireWriteApproval"] = "True",
                ["AskJoobyReadOnly"] = "False",
                ["AskJoobyEnableSuggestions"] = "True",
                ["AskJoobyTurnTokenBudget"] = limits.AskTokenBudget.ToString(CultureInfo.InvariantCulture),
                ["AskJoobyMaxModelCallsPerTurn"] = limits.AskMaxModelCalls.ToString(CultureInfo.InvariantCulture)
            };

            if (instance.Temperature is { } temperature)
            {
                overrides["AskJoobyTemperature"] = temperature.ToString("R", CultureInfo.InvariantCulture);
            }

            if (instance.MaxOutputTokens is { } maxOutput)
            {
                overrides["AskJoobyMaxOutputTokens"] = maxOutput.ToString(CultureInfo.InvariantCulture);
            }

            foreach (var definition in AskJoobySettingCatalogue.All)
            {
                if (Array.IndexOf(raisedRateLimits, definition.Key) >= 0 && definition.Max is { } max)
                {
                    overrides[definition.Key] = max.ToString("0", CultureInfo.InvariantCulture);
                }
            }

            return AskJoobySettingsSnapshot.FromEnvironment(key =>
                overrides.TryGetValue(key, out var value) ? value : liveExplicitEnvironment(key));
        }
    }
}
