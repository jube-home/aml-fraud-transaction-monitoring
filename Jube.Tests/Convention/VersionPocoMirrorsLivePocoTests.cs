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
using FluentAssertions;
using Jube.Data.Poco;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Unit")]
    public sealed class VersionPocoMirrorsLivePocoTests
    {
        private static readonly HashSet<string> bookkeepingColumns = new(StringComparer.Ordinal)
        {
            "Id", "Version"
        };

        private static readonly Dictionary<string, string> columnsNeverMirrored = new(StringComparer.Ordinal)
        {
            ["ImportId"] = "provenance of a row loaded by the importer, meaningful only on the live row",
            ["UpdatedDate"] =
                "the update repositories stamp the editor and time into CreatedUser and CreatedDate of the row, so the version row already carries them",
            ["UpdatedUser"] =
                "the update repositories stamp the editor and time into CreatedUser and CreatedDate of the row, so the version row already carries them",
            ["Compiled"] =
                "runtime compile status of the live row, recomputed on every synchronisation and not configuration",
            ["CompileError"] =
                "runtime compile status of the live row, recomputed on every synchronisation and not configuration",
            ["Guid"] =
                "stable identity of the live row, which a version row reaches through the foreign key to the live Id"
        };

        private static readonly Dictionary<string, string> pairsThatAreNotSnapshots = new(StringComparer.Ordinal)
        {
            ["CaseReport"] =
                "CaseReportVersion holds the successive payloads of one report, not a copy of the superseded report row",
            ["AskJoobyAnalyticsTrainedModel"] =
                "AskJoobyAnalyticsTrainedModelVersion holds the trained model artefacts, not a copy of the superseded model row",
            ["EnvironmentSetting"] =
                "EnvironmentSettingVersion records only the changes made to the override of a setting; the running value, its source and the reported date are written by the instance on every report and are not configuration history",
            ["FirstResponderThreshold"] =
                "FirstResponderThresholdVersion records only the changes made to the override of a check, one row per set, reset and revert; a reset is its own action row, so the soft delete stamps of the live row are never copied",
            ["ProcessDefinition"] =
                "ProcessDefinitionVersion holds the successive deployed definition sources, the identity of the definition stays on the live row"
        };

        private static readonly Dictionary<string, string> knownNotMirrored = new(StringComparer.Ordinal)
        {
            ["ArchiveKey.Deleted"] =
                "archive key rows are data, not configuration, and are removed physically by retention, so the soft delete stamps are never copied",
            ["ArchiveKey.DeletedDate"] =
                "archive key rows are data, not configuration, and are removed physically by retention, so the soft delete stamps are never copied",
            ["ArchiveKey.DeletedUser"] =
                "archive key rows are data, not configuration, and are removed physically by retention, so the soft delete stamps are never copied",
            ["ArchiveTag.Deleted"] =
                "archive tag rows are data, not configuration, and are removed physically by retention, so the soft delete stamps are never copied",
            ["ArchiveTag.DeletedDate"] =
                "archive tag rows are data, not configuration, and are removed physically by retention, so the soft delete stamps are never copied",
            ["ArchiveTag.DeletedUser"] =
                "archive tag rows are data, not configuration, and are removed physically by retention, so the soft delete stamps are never copied",
            ["CaseWorkflowChecklist.CaseWorkflowId"] =
                "denormalised parent id that never changes after creation and is derived from the parent guid, which the version row does carry",
            ["CaseWorkflowChecklist.CaseWorkflowStatusId"] =
                "denormalised parent id that never changes after creation and is derived from CaseWorkflowStatusGuid, which the version row does carry",
            ["CaseWorkflowChecklistItem.CaseWorkflowId"] =
                "denormalised parent id that never changes after creation and is derived from the parent guid, which the version row does carry",
            ["CaseWorkflowFormValidator.CaseWorkflowId"] =
                "denormalised parent id that never changes after creation and is derived from the parent guid, which the version row does carry",
            ["EntityAnalysisModelActivationRule.ForcedActivationCounter"] =
                "runtime counter incremented by the engine, not configuration",
            ["UserRegistry.WirePasswordHash"] = "credential hash that is deliberately not copied into history",
            ["CaseWorkflowStatus.InheritedId"] =
                "the version table has no InheritedId column, so the inherited identity is recorded on the live row only",
            ["UserRegistry.TokensValidFrom"] =
                "session invalidation state of the live row, not configuration, and the version table has no such column",
            ["UserRegistry.TotpSecret"] =
                "authenticator secret that is deliberately not copied into history, and the version table has no such column",
            ["UserRegistry.TotpEnrolledDate"] =
                "authenticator enrolment state of the live row, not copied into history, and the version table has no such column",
            ["UserRegistry.TotpLastAcceptedStep"] =
                "authenticator replay guard of the live row, not copied into history, and the version table has no such column",
            ["UserRegistry.TotpEnrolmentCodeHash"] =
                "credential hash that is deliberately not copied into history, and the version table has no such column",
            ["UserRegistry.TotpEnrolmentCodeIssuedDate"] =
                "authenticator enrolment state of the live row, not copied into history, and the version table has no such column"
        };

        private static List<(string Live, Type LivePoco, Type VersionPoco)> Pairs()
        {
            var pocos = typeof(AskJoobyAnalyticsInstance).Assembly.GetTypes()
                .Where(w => w.Namespace == "Jube.Data.Poco")
                .ToDictionary(k => k.Name, v => v, StringComparer.Ordinal);

            return
            [
                .. pocos
                    .Where(w => w.Key.EndsWith("Version", StringComparison.Ordinal)
                                && pocos.ContainsKey(w.Key[..^7])
                                && !pairsThatAreNotSnapshots.ContainsKey(w.Key[..^7]))
                    .Select(s => (s.Key[..^7], pocos[s.Key[..^7]], s.Value))
                    .OrderBy(o => o.Item1, StringComparer.Ordinal)
            ];
        }

        [Fact]
        public void EveryColumnOfALivePocoWithAVersionPocoExistsOnTheVersionPocoOrIsNamedWithAReason()
        {
            var missing = new List<string>();

            foreach (var (live, livePoco, versionPoco) in Pairs())
            {
                var versionColumns = ConfigurableAreas.ColumnNames(versionPoco);

                missing.AddRange(ConfigurableAreas.ColumnNames(livePoco)
                    .Where(column => !versionColumns.Contains(column) && !bookkeepingColumns.Contains(column)
                                                                      && !columnsNeverMirrored.ContainsKey(column)
                                                                      && !knownNotMirrored.ContainsKey(
                                                                          $"{live}.{column}"))
                    .Select(column => $"{live}.{column}"));
            }

            missing.Should().BeEmpty("a column missing from the Version poco is silently dropped from version history");
        }

        [Fact]
        public void EveryAllowListEntryStatesAReasonAndEveryNonSnapshotPairIsARealPair()
        {
            var live = Pairs().Select(s => s.Live).ToHashSet(StringComparer.Ordinal);
            var pocos = typeof(AskJoobyAnalyticsInstance).Assembly.GetTypes()
                .Where(w => w.Namespace == "Jube.Data.Poco").Select(s => s.Name).ToHashSet(StringComparer.Ordinal);

            var bad = columnsNeverMirrored.Where(w => string.IsNullOrWhiteSpace(w.Value)).Select(s => s.Key)
                .Concat(pairsThatAreNotSnapshots
                    .Where(w => string.IsNullOrWhiteSpace(w.Value) || live.Contains(w.Key)
                                                                   || !pocos.Contains(w.Key + "Version"))
                    .Select(s => s.Key))
                .ToList();

            bad.Should().BeEmpty();
        }

        [Fact]
        public void EveryKnownNotMirroredEntryIsStillMissingFromTheVersionPocoAndStatesWhy()
        {
            var stale = new List<string>();
            var pairs = Pairs();

            foreach (var (key, reason) in knownNotMirrored)
            {
                var parts = key.Split('.');
                var pair = pairs.SingleOrDefault(w => w.Live == parts[0]);

                if (string.IsNullOrWhiteSpace(reason)
                    || pair.LivePoco == null
                    || !ConfigurableAreas.ColumnNames(pair.LivePoco).Contains(parts[1])
                    || ConfigurableAreas.ColumnNames(pair.VersionPoco).Contains(parts[1]))
                {
                    stale.Add(key);
                }
            }

            stale.Should().BeEmpty();
        }
    }
}