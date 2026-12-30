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
using System.Globalization;
using System.Linq;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Migrations.Upgrade.Models;

namespace Jube.Migrations.Upgrade
{
    public static class UpgradePreflightEvaluator
    {
        private static void Refuse(UpgradePreflightProbeResult probe, List<string> refusals)
        {
            if (probe.ServerVersionNum < MinimumServerVersionNum)
            {
                refusals.Add(
                    $"PostgreSQL {probe.ServerVersion ?? probe.ServerVersionNum.ToString(CultureInfo.InvariantCulture)} is below 16. The upgrade needs PostgreSQL 16 or later, because the archive key walk casts archived values with pg_input_is_valid. Upgrade PostgreSQL first.");
            }

            var available = new HashSet<string>(probe.AvailableExtensions);

            refusals.AddRange(RequiredExtensions.Where(e => !available.Contains(e))
                .Select(e =>
                    $"The extension {e} is not available on this server (it is not in pg_available_extensions). Install it on the server before the upgrade."));

            if (!probe.VersionOneDatabase)
            {
                return;
            }

            foreach (var (id, name) in probe.TakenPermissions.OrderBy(p => p.Key))
            {
                if (!ExpectedPermissions.TryGetValue(id, out var expected))
                {
                    continue;
                }

                refusals.Add(name == expected
                    ? $"PermissionSpecification {id} already holds \"{name}\", which the upgrade inserts itself. Remove the row (and its role grants) before the upgrade."
                    : $"PermissionSpecification {id} is already taken by \"{name}\"; the upgrade inserts \"{expected}\" with that id. Move the row to another id before the upgrade.");
            }
        }

        private static void Notice(UpgradePreflightProbeResult probe, List<string> notices)
        {
            notices.Add(probe.VersionOneDatabase
                ? "The database is a version 1 database: the version 2 migration has not run on it."
                : "The version 2 migration is recorded in VersionInfo, or the database is empty; the permission identifiers were not checked.");

            if (probe.RowCounts.Count > 0)
            {
                notices.Add("Rows the migration rewrites or scans, which set its duration: " +
                            string.Join(", ",
                                probe.RowCounts.Select(c =>
                                    $"{c.Key} {c.Value.ToString("N0", CultureInfo.InvariantCulture)}")) + ".");
            }

            AddCount(notices, probe.FractionalElevationRules,
                "activation rules have a fractional response elevation; the upgrade rounds each to a whole level.");
            AddCount(notices, probe.NotifyingRules,
                "activation rules send a notification (EnableNotification = 1); a rule whose notification is not carried onto the response elevation range of its level keeps sending it itself, as in version 1; the NOTICE lines of the migration log name each rule.");

            if (probe.CaseWorkflowForms.HasValue || probe.CaseWorkflowDisplays.HasValue)
            {
                notices.Add(
                    $"{probe.CaseWorkflowForms ?? 0} case workflow forms and {probe.CaseWorkflowDisplays ?? 0} case workflow displays exist; markup written for version 1 is marked as such and still renders as version 1 read it; a change saved to it must be written in the version 2 template dialect.");
            }

            AddCount(notices, probe.CaseWorkflowXPaths,
                "case workflow XPath rows exist; a row whose path names no source is shown as Source not named and is still read as version 1 read it.");
            AddIds(notices, probe.CaseWorkflowsKeyedOffArchiveKey,
                "case workflows are opened by activation rules whose case key is not a request XPath with Report Table on (an archive key); the case journal of their cases needs the key to be an archive key. Case workflow ids:");
            AddIds(notices, probe.DatasourcesNamingRenamedTables,
                "visualisation datasources name AdvancedAnalyticsInstance, AdvancedAnalyticsTrainedModel, Redis or ExportPeek tables, which version 2 renames or removes; review their SQL after the upgrade. Datasource ids:");

            if (probe.RuleScriptsNotCompiling is { Count: > 0 })
            {
                notices.Add(
                    $"{probe.RuleScriptsNotCompiling.Count.ToString(CultureInfo.InvariantCulture)} rule scripts do not compile with the version 2 rule wrapper, so the engine will not load them until they are corrected: " +
                    string.Join("; ", probe.RuleScriptsNotCompiling) + ".");
            }

            if (probe.Skipped.Count > 0)
            {
                notices.Add("Not checked, because the tables or columns are not in this database: " +
                            string.Join("; ", probe.Skipped) + ".");
            }
        }

        private static void AddCount(List<string> notices, long? count, string text)
        {
            if (count is > 0)
            {
                notices.Add($"{count.Value.ToString(CultureInfo.InvariantCulture)} {text}");
            }
        }

        private static void AddIds(List<string> notices, IReadOnlyList<int> ids, string text)
        {
            if (ids is { Count: > 0 })
            {
                notices.Add($"{ids.Count.ToString(CultureInfo.InvariantCulture)} {text} {string.Join(", ", ids)}.");
            }
        }

        public const int MinimumServerVersionNum = 160000;

        public static readonly IReadOnlyList<string> RequiredExtensions = ["pg_stat_statements", "vector", "pg_trgm"];

        public static readonly IReadOnlyDictionary<int, string> ExpectedPermissions = PermissionData.AddedPermissions
            .Append((PermissionData.TriggerPermissionId, PermissionData.TriggerName))
            .Append((PermissionData.StopPermissionId, PermissionData.StopName))
            .Append((PermissionData.ModelTestRequestPermissionId, PermissionData.ModelTestRequestName))
            .ToDictionary(p => p.Item1, p => p.Item2);

        public static UpgradePreflightReport Evaluate(UpgradePreflightProbeResult probe)
        {
            var refusals = new List<string>();
            var notices = new List<string>();

            Refuse(probe, refusals);
            Notice(probe, notices);

            return new UpgradePreflightReport(refusals, notices);
        }
    }
}