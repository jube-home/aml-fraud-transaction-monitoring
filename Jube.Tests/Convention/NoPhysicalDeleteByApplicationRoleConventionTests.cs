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
    public sealed class NoPhysicalDeleteByApplicationRoleConventionTests
    {
        private static readonly string[] excludedProjects =
            ["Jube.Tests", "Jube.Migrations", "Jube.LoadTest", "Jube.Cluster", "Jube.Helm"];

        private static readonly Dictionary<string, string> documented = new()
        {
            ["Jube.Data/Query/EraseSubjectQuery/EraseSubjectQuery.cs"] =
                "erasure of a data subject, run by ErasureExecutor on the purge connection (jube_purge)",
            ["Jube.Data/Query/EraseSubjectProcessDataQuery/EraseSubjectProcessDataQuery.cs"] =
                "erasure of a data subject's process data and decision log, run on the purge connection (jube_purge)",
            ["Jube.Data/Query/PurgeRetentionEligibleArchiveQuery/PurgeRetentionEligibleArchiveQuery.cs"] =
                "retention purge of archive rows, run on the purge connection (jube_purge)",
            ["Jube.Data/Query/PurgeExpiredAskJoobyMemoryQuery/PurgeExpiredAskJoobyMemoryQuery.cs"] =
                "retention purge of expired conversation memory rows, run on the purge connection (jube_purge)",
            ["Jube.Data/Query/PurgeExpiredAskJoobyDataCacheQuery/PurgeExpiredAskJoobyDataCacheQuery.cs"] =
                "retention purge of expired conversation cache rows, run on the purge connection (jube_purge)",
            ["Jube.Data/Query/PurgeDeletedCacheSetHashQuery/PurgeDeletedCacheSetHashQuery.cs"] =
                "retention purge of logically deleted cache hash rows, run on the purge connection (jube_purge)",
            ["Jube.Data/Query/PurgeOrphanedTransactionInboundQueueQuery/PurgeOrphanedTransactionInboundQueueQuery.cs"] =
                "retention purge of logically closed inbound queue rows, run on the purge connection (jube_purge)",
            ["Jube.Data/Helpers/ChunkedPurge.cs"] =
                "chunked purge of infrastructure health metrics, run by InfrastructureHealthMetricsPurgeStarter on the purge connection (jube_purge)"
        };

        private static readonly Regex linqDelete = new(
            "\\.Delete(?:Async)?\\(\\s*(?:\\)|token\\b|cancellationToken\\b|CancellationToken\\.None\\b|\\w+\\s*=>)",
            RegexOptions.Compiled);

        private static readonly Regex rawDelete = new("\\bDELETE\\s+FROM\\b|\\bTRUNCATE\\s+(?:TABLE\\s+)?\"",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex
            blockComment = new("/\\*.*?\\*/", RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex lineComment = new("^\\s*//.*$", RegexOptions.Compiled | RegexOptions.Multiline);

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
            var root = SolutionRoot();

            return Directory.EnumerateDirectories(root, "Jube.*")
                .Where(d => !excludedProjects.Contains(Path.GetFileName(d)))
                .SelectMany(d => Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories))
                .Where(p => !p.Contains($"{separator}obj{separator}") && !p.Contains($"{separator}bin{separator}")
                                                                      && !p.Contains(
                                                                          $"{separator}node_modules{separator}"));
        }

        private static string Code(string path)
        {
            var text = File.ReadAllText(path).Replace("\\\"", "\"");

            return lineComment.Replace(blockComment.Replace(text, string.Empty), string.Empty);
        }

        private static string Relative(string path) => Path.GetRelativePath(SolutionRoot(), path).Replace('\\', '/');

        private static int LineOf(string text, int index) => text.Take(index).Count(c => c == '\n') + 1;

        private static bool Deletes(string text) => linqDelete.IsMatch(text) || rawDelete.IsMatch(text);

        [Fact]
        public void ApplicationCodeNeverDeletesPhysicallyOutsideTheDocumentedErasureAndRetentionCode()
        {
            var offenders = new List<string>();

            foreach (var path in Sources())
            {
                var name = Relative(path);

                if (documented.ContainsKey(name))
                {
                    continue;
                }

                var text = Code(path);

                offenders.AddRange(linqDelete.Matches(text)
                    .Select(m => $"{name}:{LineOf(text, m.Index)} {m.Value.Trim()} deletes through LINQ"));

                offenders.AddRange(rawDelete.Matches(text)
                    .Select(m => $"{name}:{LineOf(text, m.Index)} {m.Value.Trim()} is raw SQL"));
            }

            offenders.Should().BeEmpty(
                "the application database role has no DELETE grant at all, so deletion is logical (Deleted, DeletedDate, DeletedUser) and only erasure and retention under jube_purge, or a migration, remove rows");
        }

        [Fact]
        public void EveryDocumentedExemptionIsARealFileThatStillDeletesAndStatesItsReason()
        {
            foreach (var (name, reason) in documented)
            {
                var path = Path.Combine(SolutionRoot(), name);

                File.Exists(path).Should().BeTrue("{0} must still exist", name);
                reason.Should().NotBeNullOrWhiteSpace();
                Deletes(Code(path)).Should().BeTrue("{0} no longer deletes, so its exemption should be removed", name);
            }
        }

        [Fact]
        public void NeitherTheRestrictedRoleHarnessNorTheClusterScriptGrantsDeleteToTheApplicationRole()
        {
            var scripts = new[]
            {
                Path.Combine(SolutionRoot(), "Jube.Tests", "Infrastructure", "DatabaseFixture",
                    "RestrictedApplicationRole.sql"),
                Path.Combine(SolutionRoot(), "Jube.Cluster", "database.sh"),
                Path.Combine(SolutionRoot(), "docs", "GettingStarted", "CreateUsers.sql")
            };

            foreach (var path in scripts)
            {
                var grants = File.ReadAllText(path).Split('\n')
                    .Where(l => !l.TrimStart().StartsWith("--", StringComparison.Ordinal))
                    .Where(l => Regex.IsMatch(l, "GRANT\\s+[^;]*\\bDELETE\\b[^;]*\\bTO\\s+(?:jube_app|service)\\b",
                        RegexOptions.IgnoreCase)).ToList();

                grants.Should().BeEmpty("{0} must not grant DELETE to the application role", Path.GetFileName(path));
            }
        }
    }
}