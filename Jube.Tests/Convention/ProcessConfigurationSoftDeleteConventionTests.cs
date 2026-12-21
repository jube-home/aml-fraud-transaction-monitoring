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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class ProcessConfigurationSoftDeleteConventionTests
    {
        private const int SqlWindow = 900;
        private const int StatementLimit = 1500;

        private static readonly string[] roots =
        [
            "Jube.Data", "Jube.Service", "Jube.App", "Jube.Engine", "Jube.Preservation", "Jube.Process"
        ];

        private static readonly string[] tables =
        [
            "ProcessDefinitionVersion", "ProcessDefinition", "ProcessOffer", "ProcessBinding", "ProcessHook",
            "WorkingCalendarDay", "WorkingCalendarHoliday", "WorkingCalendar", "ProcessTaskClaim",
            "ProcessTaskCompletion", "EntityApproval", "ArchiveKey", "CaseLink", "CaseSearchFilter",
            "CaseSimilarityComponent", "GraphNodeTag", "AdvancedAnalyticsCache",
            "VisualisationRegistryDatasourceSeries",
            "EntityAnalysisModelEngineSnapshot", "EntityAnalysisModelSynchronisationNodeStatusEntry", "AskJoobyRagChunk"
        ];

        private static readonly Dictionary<string, string> byDesign = new()
        {
            ["Jube.Service/DynamicSql/DynamicSqlTableAccess.cs"] =
                "the user facing SQL templates scope a table to the caller's tenant and roles and, like every soft deleted table in them, leave the Deleted column visible to the query",
            ["Jube.Data/Query/EraseSubjectQuery/EraseSubjectQuery.cs"] =
                "erasure of a data subject, run on the purge connection (jube_purge), removes rows whether or not they were logically deleted",
            ["Jube.Data/Query/PurgeRetentionEligibleArchiveQuery/PurgeRetentionEligibleArchiveQuery.cs"] =
                "the retention purge, run on the purge connection (jube_purge), removes rows whether or not they were logically deleted",
            ["Jube.Data/Repository/EntityAnalysisModelSynchronisationNodeStatusEntryRepository.cs"] =
                "the upserts find a node's row whatever its Deleted state, so an instance that restarts revives its own row",
            ["Jube.Data/Query/UpsertRagCorpusChunkBatchQuery/UpsertRagCorpusChunkBatchQuery.cs"] =
                "the RAG corpus sync inserts or revives a chunk by hash whatever its Deleted state, so a chunk that returns to the corpus is revived",
            ["Jube.Data/Query/UpdateRagCorpusChunkMetadataBatchQuery/UpdateRagCorpusChunkMetadataBatchQuery.cs"] =
                "the RAG corpus sync updates the metadata of live chunks by hash and reads no chunk for any other purpose",
            ["Jube.Data/Query/RemoveRagCorpusChunkBatchQuery/RemoveRagCorpusChunkBatchQuery.cs"] =
                "the RAG corpus sync logically deletes live chunks that are in no index of the corpus",
            ["Jube.Data/Query/GetRagCorpusSyncChunksQuery/GetRagCorpusSyncChunksQuery.cs"] =
                "the RAG corpus sync compares the corpus with every chunk row, live or logically deleted, to decide which to insert, revive, update or remove",
            ["Jube.Data/Query/Models/ErasureSubjectSql.cs"] =
                "erasure must find every row of a data subject, logically deleted or not",
            ["Jube.Data/Query/ArchiveKeyLookup/ArchiveKeyLookupSql.cs"] =
                "the lookup embeds ArchiveKeyPredicate.Condition, which opens with the alias Deleted filter, so no ArchiveKey lookup can omit it",
            ["Jube.Data/Reporting/PostgresSqlValidator.cs"] =
                "the list names tables a user's SQL may not touch, it does not read them",
            ["Jube.Data/Query/GetRunningProcessInstancePoliciesByBusinessKeyQuery/GetRunningProcessInstancePoliciesByBusinessKeyQuery.cs"] =
                "a running instance keeps the policy of the hook that started it, so the join follows the instance rather than the configuration"
        };

        private static readonly string tableNames = string.Join("|", tables);

        private static readonly Regex linqRead = new("dbContext\\.(?:" + tableNames + ")\\b", RegexOptions.Compiled);

        private static readonly Regex rawTable = new("(?:FROM|JOIN|UPDATE)\\s+\"(?:" + tableNames + ")\"",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex rawDelete = new("DELETE\\s+FROM\\s+\"(?:" + tableNames + ")\"",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static string SolutionRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.App", "Jube.App.csproj")))
            {
                directory = directory.Parent;
            }

            return directory.Required().FullName;
        }

        private static IEnumerable<string> Sources()
        {
            var separator = Path.DirectorySeparatorChar;

            return roots.Select(root => Path.Combine(SolutionRoot(), root)).Where(Directory.Exists)
                .SelectMany(root => Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
                .Where(p => !p.Contains($"{separator}obj{separator}") && !p.Contains($"{separator}bin{separator}")
                                                                      && !p.Contains($"{separator}Poco{separator}"));
        }

#pragma warning disable SYSLIB1045
        private static string Normalise(string text) =>
            Regex.Replace(text.Replace("\\\"", "\""), "[ \\t]+", " ");
#pragma warning restore SYSLIB1045

        private static int LineOf(string text, int index) => text.Take(index).Count(c => c == '\n') + 1;

        private static string Statement(string text, int index)
        {
            var end = text.IndexOf(';', index);
            var length = end < 0 ? text.Length - index : end - index;

            return text.Substring(index, Math.Min(length, StatementLimit));
        }

#pragma warning disable SYSLIB1045
        private static bool FiltersDeleted(string window) =>
            Regex.IsMatch(window, "\\.\\s*\"?Deleted\\b") ||
            Regex.IsMatch(window, "\"Deleted\"\\s*(?:=|<>|!=|IS\\b)", RegexOptions.IgnoreCase);
#pragma warning restore SYSLIB1045

        private static List<string> Offenders()
        {
            var offenders = new List<string>();

            foreach (var path in Sources())
            {
                var text = Normalise(File.ReadAllText(path));
                var name = Path.GetRelativePath(SolutionRoot(), path).Replace('\\', '/');

                if (byDesign.ContainsKey(name))
                {
                    continue;
                }

                foreach (Match match in linqRead.Matches(text))
                {
                    var statement = Statement(text, match.Index);

                    if (statement.Contains("DeleteAsync(", StringComparison.Ordinal)
                        || statement.Contains(".Delete(", StringComparison.Ordinal))
                    {
                        offenders.Add($"{name}:{LineOf(text, match.Index)} {match.Value} is deleted physically");
                    }
                    else if (!statement.Contains("UpdateAsync(", StringComparison.Ordinal) &&
                             !FiltersDeleted(statement))
                    {
                        offenders.Add(
                            $"{name}:{LineOf(text, match.Index)} {match.Value} is read with no Deleted filter");
                    }
                }

                foreach (Match match in rawDelete.Matches(text))
                {
                    offenders.Add($"{name}:{LineOf(text, match.Index)} {match.Value.Trim()} is a physical delete");
                }

                foreach (Match match in rawTable.Matches(text))
                {
                    var window = text.Substring(match.Index, Math.Min(SqlWindow, text.Length - match.Index));

                    if (!FiltersDeleted(window))
                    {
                        offenders.Add(
                            $"{name}:{LineOf(text, match.Index)} raw SQL on {match.Value} with no Deleted filter");
                    }
                }
            }

            return [.. offenders.Distinct().OrderBy(o => o, StringComparer.Ordinal)];
        }

        [Fact]
        public void EveryByDesignExemptionPointsAtARealFileAndStatesItsReason()
        {
            foreach (var (name, reason) in byDesign)
            {
                File.Exists(Path.Combine(SolutionRoot(), name)).Should().BeTrue("{0} must still exist", name);
                reason.Should().NotBeNullOrWhiteSpace();
            }
        }

        [Fact]
        public void EveryTableTheConventionNamesCarriesTheSoftDeleteColumns()
        {
            foreach (var table in tables)
            {
                var text = File.ReadAllText(Path.Combine(SolutionRoot(), "Jube.Data", "Poco", table + ".cs"));

                text.Should().MatchRegex("public\\s+byte\\s+Deleted\\s*\\{", "{0} must carry Deleted", table);
                text.Should().Contain("DeletedDate", "{0} must carry DeletedDate", table);
                text.Should().Contain("DeletedUser", "{0} must carry DeletedUser", table);
            }
        }

        [Fact]
        public void LogicallyDeletedTablesAreNeverDeletedPhysicallyAndAlwaysReadWithTheDeletedFilter()
        {
            Offenders().Should().BeEmpty(
                "the application database role has no DELETE grant and a logically deleted row must not be read as live");
        }
    }
}