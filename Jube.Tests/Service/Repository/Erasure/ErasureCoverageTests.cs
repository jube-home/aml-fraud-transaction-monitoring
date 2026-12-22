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
using System.Reflection;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Query.EraseSubjectProcessDataQuery;
using Jube.Data.Query.EraseSubjectQuery;
using Jube.Data.Query.Models;
using LinqToDB.Mapping;
using Xunit;

namespace Jube.Test.Service.Repository.Erasure
{
    [Trait("Category", "Convention")]
    public sealed class ErasureCoverageTests
    {
        private static string TableName(Type type) => type.GetCustomAttribute<TableAttribute>()?.Name ?? type.Name;

        private static IEnumerable<Type> FamilyTables()
        {
            return typeof(ProcessInstance).Assembly.GetTypes()
                .Where(w => w.Namespace == "Jube.Data.Poco" && w.GetCustomAttribute<TableAttribute>() != null)
                .Where(w => ErasureCoverage.FamilyPatterns.Any(a => Regex.IsMatch(TableName(w), a)));
        }

        private static string ErasureSql()
        {
            var sources = new[] { typeof(EraseSubjectQuery), typeof(EraseSubjectProcessDataQuery) };

            return string.Concat(sources.SelectMany(t => t.GetFields(BindingFlags.NonPublic | BindingFlags.Static
                    | BindingFlags.Public)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue()!)));
        }

        [Fact]
        public void EveryProcessCaseRescreenAndNotificationTableIsClassifiedAsErasedExcludedOrRetainedWithAReason()
        {
            var unclassified = FamilyTables()
                .Where(w => !ErasureCoverage.Erased.ContainsKey(w) && !ErasureCoverage.Excluded.ContainsKey(w)
                                                                   && !ErasureCoverage.Retained.ContainsKey(w))
                .Select(s => s.Name).Order(StringComparer.Ordinal).ToList();

            unclassified.Should().BeEmpty(
                "these tables belong to the process family, which can hold data about a data subject, and are neither " +
                "erased by the erasure query nor listed in ErasureCoverage.Excluded with a reason. To erase one, " +
                "extend EraseSubjectProcessDataQuery (and the jube_purge grants in Jube.Cluster/database.sh) and add it " +
                "to ErasureCoverage.Erased; if it holds no subject data, add it to ErasureCoverage.Excluded with the reason");
        }

        [Fact]
        public void TheCaseSideTablesThatHoldSubjectDataAreInTheFamilyAndEachIsClassifiedWithItsOwnReason()
        {
            var family = FamilyTables().Select(s => s.Name).ToHashSet();

            family.Should().Contain([
                "Case", "CaseWorkflowDispatch", "CaseReport", "CaseReportVersion", "CaseResearch",
                "CaseResearchCitation", "CaseSuppressionTransaction", "SanctionRescreenHit", "UserNotification"
            ]);

            ErasureCoverage.Erased.Keys.Select(k => k.Name).Should().Contain("Case");
            ErasureCoverage.Excluded.Keys.Select(k => k.Name).Should().Contain([
                "CaseWorkflowDispatch", "CaseReport",
                "CaseReportVersion", "CaseResearch", "CaseResearchCitation", "CaseSuppressionTransaction",
                "SanctionRescreenHit", "UserNotification"
            ]);

            ErasureCoverage.Excluded.Single(s => s.Key.Name == "CaseReport").Value.Should().Contain("legal obligation");
        }

        [Fact]
        public void ATableIsNeverBothErasedAndExcludedAndEveryEntryCarriesAReason()
        {
            ErasureCoverage.Erased.Keys.Intersect(ErasureCoverage.Excluded.Keys).Should().BeEmpty();
            ErasureCoverage.Erased.Keys.Intersect(ErasureCoverage.Retained.Keys).Should().BeEmpty();
            ErasureCoverage.Excluded.Keys.Intersect(ErasureCoverage.Retained.Keys).Should().BeEmpty();

            foreach (var (type, reason) in ErasureCoverage.Erased.Concat(ErasureCoverage.Excluded)
                         .Concat(ErasureCoverage.Retained))
            {
                reason.Length.Should().BeGreaterThan(30, $"{type.Name} needs a real reason");
            }

            foreach (var type in ErasureCoverage.Excluded.Keys)
            {
                FamilyTables().Should().Contain(type, $"{type.Name} is excluded but is not in the family");
            }
        }

        [Fact]
        public void AskJoobyConversationTablesAreRetainedForRegulatoryComplianceAndNeverNamedInTheErasureSql()
        {
            ErasureCoverage.Retained.Keys.Select(s => s.Name).Order(StringComparer.Ordinal).Should().Equal(
                "AskJoobyConversation", "AskJoobyDataCache", "AskJoobyMemory", "AskJoobyMessage", "AskJoobyRun",
                "AskJoobyToolCall");

            ErasureCoverage.Retained.Values.Should().OnlyContain(o =>
                o == "retained for regulatory compliance (owner, 2026-11-19)");

            var sql = ErasureSql();

            foreach (var type in ErasureCoverage.Retained.Keys)
            {
                sql.Should().NotContain("\"" + TableName(type) + "\"",
                    $"{type.Name} is retained and must not be erased");
            }
        }

        [Fact]
        public void EveryErasedTableIsNamedInTheErasureSql()
        {
            var sql = ErasureSql();

            foreach (var type in ErasureCoverage.Erased.Keys)
            {
                sql.Should().Contain("\"" + TableName(type) + "\"",
                    $"{type.Name} is listed as erased but no erasure SQL touches it");
            }
        }

        [Fact]
        public void EveryTableTheErasureSqlWritesToIsClassifiedAsErased()
        {
            var written = Regex.Matches(ErasureSql(),
                    "(?:UPDATE|DELETE FROM)\\s+\"(\\w+)\"", RegexOptions.IgnoreCase)
                .Select(s => s.Groups[1].Value).Distinct().ToList();

            var erased = ErasureCoverage.Erased.Keys.Select(TableName)
                .Concat([
                    "Case", "ArchiveKey", "ArchiveKeyVersion", "ArchiveTagVersion", "ArchiveTag",
                    "ArchiveVersion", "Archive", "GraphEdge", "GraphNode"
                ]).ToHashSet();

            written.Where(w => !erased.Contains(w)).Should().BeEmpty(
                "the erasure SQL changes a table that is not classified; add it to ErasureCoverage.Erased");
        }
    }
}