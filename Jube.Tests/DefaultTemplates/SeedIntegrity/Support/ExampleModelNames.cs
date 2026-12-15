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
using System.Linq;
using System.Text.RegularExpressions;
using System.Text.Json;
using Jube.Data.Seeding;
using Jube.Migrations.Branches.VueVapor.Helpers;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Support;

internal static class ExampleModelNames
{
    private static readonly Lazy<IReadOnlyList<JsonElement>> entries = new(() =>
        [.. JsonDocument.Parse(ExampleModelDefinition.Json).RootElement.EnumerateArray().Select(e => e.Clone())]);

    public static IReadOnlyList<string> PayloadFields => Names("EntityAnalysisModelRequestXpath");

    public static IReadOnlyList<string> RuleNames => Names("EntityAnalysisModelActivationRule");

    public static IReadOnlyList<string> DemonstrationRuleNames
    {
        get
        {
            var text = SeedScript.Read("SeedExecutiveDemonstrationConfiguration");

            return
            [
                .. Regex.Matches(text, @"^\s+\('([A-Za-z]+)', \d, \d, \d, \d, \d, \d+, \d, 'If", RegexOptions.Multiline)
                    .Select(m => m.Groups[1].Value)
            ];
        }
    }

    private static List<string> Names(string table)
    {
        return
        [
            .. entries.Value.Where(e =>
                    string.Equals(e.GetProperty("t").GetString(), table, StringComparison.OrdinalIgnoreCase))
                .Select(e => e.GetProperty("c").GetProperty("Name").GetString()!)
        ];
    }
}