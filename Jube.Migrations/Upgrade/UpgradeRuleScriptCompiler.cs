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

using System.Collections.Generic;
using System.Linq;
using Jube.Data.Query.Models;
using Jube.Migrations.Upgrade.Models;
using Jube.Parser;
using Jube.Parser.Models;
using log4net;

namespace Jube.Migrations.Upgrade
{
    public static class UpgradeRuleScriptCompiler
    {
        private static string Describe(UpgradeRuleScript script, RuleParseResult result)
        {
            var reason = result.ErrorSpans.Select(s => s.Message).FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                         ?? result.Message ?? "does not compile";

            return $"{script.Table} \"{script.Name}\" of model {script.EntityAnalysisModelId}: {reason}";
        }

        public static IReadOnlyList<string> Failures(IEnumerable<UpgradeRuleScript> scripts,
            IReadOnlyDictionary<int, RuleParseEnvironmentDto> environments, ILog log)
        {
            var failures = new List<string>();

            foreach (var script in scripts)
            {
                if (string.IsNullOrWhiteSpace(script.Text))
                {
                    continue;
                }

                var environment = environments.TryGetValue(script.EntityAnalysisModelId, out var found)
                    ? found
                    : new RuleParseEnvironmentDto();

                var result = RuleParse.Execute(script.Text, script.RuleParseType, environment, log,
                    RuleParse.EngineReferences(script.RuleParseType), false, null, true, script.Reprocessing);

                if (!result.Compiled)
                {
                    failures.Add(Describe(script, result));
                }
            }

            return failures;
        }
    }
}
