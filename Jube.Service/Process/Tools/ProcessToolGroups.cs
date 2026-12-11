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

using System.Text;

namespace Jube.Service.Process.Tools
{
    public static class ProcessToolGroups
    {
        public const string Cases = "Cases";
        public const string CaseSetup = "Case setup";
        public const string Notes = "Notes";
        public const string Notifications = "Notifications";
        public const string LanguageModel = "Language model";
        public const string Approvals = "Approvals and decisions";
        public const string Models = "Models and rules";
        public const string Data = "Data and lists";
        public const string Graphs = "Graphs and entities";
        public const string Processes = "Processes";
        public const string Analytics = "Analytics";
        public const string Administration = "People and access";
        public const string Platform = "Platform and operations";

        public static readonly IReadOnlyList<string> Order =
        [
            Cases, Notes, Notifications, LanguageModel, Approvals, Processes, Models, Data, Graphs, Analytics,
            CaseSetup, Administration, Platform
        ];

        private static readonly (string Prefix, string Group)[] prefixes =
        [
            ("CaseNote", Notes),
            ("CaseDecisionRequest", Approvals),
            ("CaseSuppression", Approvals),
            ("CaseHold", Cases),
            ("CaseWorkflow", CaseSetup),
            ("Case", Cases),
            ("Process", Processes),
            ("EntityAnalysisModelDictionary", Data),
            ("EntityAnalysisModelList", Data),
            ("EntityAnalysisModelTag", Data),
            ("Archive", Data),
            ("Visualisation", Data),
            ("Datasource", Data),
            ("Sanction", Data),
            ("EntityAnalysisModel", Models),
            ("Graph", Graphs),
            ("Exhaustive", Analytics),
            ("AdvancedAnalytics", Analytics),
            ("AskJooby", Analytics),
            ("User", Administration),
            ("Role", Administration),
            ("Tenant", Administration),
            ("Permission", Administration),
            ("Session", Cases)
        ];

        public static string GroupOf(string toolName)
        {
            foreach (var (prefix, group) in prefixes)
            {
                if (toolName.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return group;
                }
            }

            return Platform;
        }

        public static string Humanise(string toolName)
        {
            var text = new StringBuilder(toolName.Length + 8);

            for (var i = 0; i < toolName.Length; i++)
            {
                var c = toolName[i];

                if (i > 0 && char.IsUpper(c) && !char.IsUpper(toolName[i - 1]))
                {
                    text.Append(' ');
                    text.Append(char.ToLowerInvariant(c));

                    continue;
                }

                text.Append(i > 0 && char.IsUpper(c) ? char.ToLowerInvariant(c) : c);
            }

            return text.ToString();
        }
    }
}
