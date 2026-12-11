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

namespace Jube.Service.Agent.FunctionTools
{
    public static class FunctionToolAgentToolNames
    {
        public static readonly IReadOnlyDictionary<string, string> Groups =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["calc-calendar-facts"] = "CalendarFacts",
                ["calc-date-arithmetic"] = "DateArithmetic",
                ["calc-time-zones-and-formats"] = "TimeZonesAndFormats",
                ["calc-clock-and-identifiers"] = "ClockAndIdentifiers",
                ["calc-currency-and-country"] = "CurrencyAndCountry",
                ["calc-financial-identifiers"] = "FinancialIdentifiers",
                ["calc-thresholds-and-limits"] = "ThresholdsAndLimits",
                ["calc-percentages-and-changes"] = "PercentagesAndChanges",
                ["calc-rounding-and-powers"] = "RoundingAndPowers",
                ["calc-units-and-numerals"] = "UnitsAndNumerals",
                ["calc-name-similarity"] = "NameSimilarity",
                ["calc-list-screening"] = "ListScreening",
                ["calc-pattern-matching"] = "PatternMatching",
                ["calc-text-lists"] = "TextLists",
                ["calc-text-cleaning"] = "TextCleaning",
                ["calc-text-editing"] = "TextEditing",
                ["calc-text-extraction"] = "TextExtraction",
                ["calc-text-inspection"] = "TextInspection",
                ["calc-online-identifiers"] = "OnlineIdentifiers",
                ["calc-geospatial"] = "Geospatial",
                ["calc-encoding-and-hashing"] = "EncodingAndHashing",
                ["calc-structured-data"] = "StructuredData"
            };

        private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<string>>> all = new(() =>
            Groups.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyList<string>)
                [
                    .. FunctionToolCatalogue.All
                        .Where(descriptor => string.Equals(descriptor.GroupName, pair.Value, StringComparison.Ordinal)
                                             && !FunctionToolBindingExclusions.Reasons.ContainsKey(descriptor.ToolName))
                        .Select(descriptor => descriptor.ToolName)
                ],
                StringComparer.Ordinal));

        public static IReadOnlyDictionary<string, IReadOnlyList<string>> All => all.Value;
    }
}
