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

namespace Jube.Migrations.Upgrade.Models
{
    public sealed class UpgradePreflightProbeResult
    {
        public int ServerVersionNum { get; init; }
        public string ServerVersion { get; init; }
        public IReadOnlyCollection<string> AvailableExtensions { get; init; } = [];
        public bool VersionOneDatabase { get; init; }
        public IReadOnlyDictionary<int, string> TakenPermissions { get; init; } = new Dictionary<int, string>();
        public IReadOnlyList<KeyValuePair<string, long>> RowCounts { get; init; } = [];
        public long? FractionalElevationRules { get; init; }
        public long? NotifyingRules { get; init; }
        public long? CaseWorkflowForms { get; init; }
        public long? CaseWorkflowDisplays { get; init; }
        public long? CaseWorkflowXPaths { get; init; }
        public IReadOnlyList<int> CaseWorkflowsKeyedOffArchiveKey { get; init; }
        public IReadOnlyList<int> DatasourcesNamingRenamedTables { get; init; }
        public IReadOnlyList<string> RuleScriptsNotCompiling { get; init; }
        public IReadOnlyList<string> Skipped { get; init; } = [];
    }
}
