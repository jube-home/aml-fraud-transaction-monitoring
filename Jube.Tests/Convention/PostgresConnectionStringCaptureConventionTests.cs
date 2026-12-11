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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class PostgresConnectionStringCaptureConventionTests
    {
        private static readonly Regex stringDeclaration = new(
            @"\bstring\??\s+(postgresConnectionString|connectionString|reportConnectionString)\b",
            RegexOptions.Compiled);

        private static readonly Regex stringProperty = new(
            @"\bstring\??\s+ReportConnectionString\s*\{\s*get;\s*set;\s*\}", RegexOptions.Compiled);

        private static readonly Regex constructedWithAString = new(
            """new\s+[\w.]+\(\s*[\w.]+\.AppSettings\("(Report)?ConnectionString"\)""", RegexOptions.Compiled);

        private static readonly Regex localSnapshot = new(
            """\b(var|string)\s+\w*[cC]onnectionString\w*\s*=\s*[\w.]+\.AppSettings\("(Report)?ConnectionString"\)""",
            RegexOptions.Compiled);

        private static readonly string[] holdersMustNotDeclareAString =
        [
            "Jube.Cache/CacheService.cs",
            "Jube.Cache/Resp/CachePayloadRepository.cs",
            "Jube.ResilientRespConnection/ResilientRespConnection.cs",
            "Jube.ResilientRespConnection/ResilientRespDatabase.cs",
            "Jube.Engine/BackgroundTasks/TaskStarters/Metrics/PostgresMetricSampler.cs",
            "Jube.Engine/BackgroundTasks/TaskStarters/Metrics/PostgresLogSampler.cs",
            "Jube.Service/Process/ServiceOperationStepExecutor.cs",
            "Jube.Service/Process/Tools/ToolStepExecutor.cs",
            "Jube.Service/Query/ArchiveKeyReindex/ArchiveKeyReindexJob.cs",
            "Jube.Service/Query/ArchiveKeyReindex/ArchiveKeyReindexReconciler.cs",
            "Jube.Service/Query/CaseKeyJournal/CaseKeyJournalPeerJob.cs",
            "Jube.Service/Query/CaseNarrative/CaseNarrativeJob.cs",
            "Jube.Service/Query/CaseSimilarity/CaseSimilarityJob.cs",
            "Jube.Service/Query/CaseTriage/CaseTriageJob.cs",
            "Jube.Service/Query/CaseTriage/CaseTriageReplayJob.cs",
            "Jube.Service/Query/ExhaustiveInstanceDatasetUpload/ExhaustiveInstanceDatasetUploadJob.cs",
            "Jube.Service/Query/PreservationOperation/PreservationOperationJob.cs",
            "Jube.Service/Query/FirstResponder/FirstResponderJob.cs",
            "Jube.Service/Query/Graph/Jobs/GraphArchiveKeyIndexJob.cs",
            "Jube.Service/Query/Graph/Jobs/GraphBuildJob.cs",
            "Jube.Service/Query/Graph/Jobs/GraphCommunityJob.cs",
            "Jube.Service/Query/Graph/Jobs/GraphDistanceJob.cs",
            "Jube.Service/Query/Graph/Jobs/GraphHubJob.cs",
            "Jube.Service/Query/Graph/Jobs/GraphPatternJob.cs",
            "Jube.Service/Query/Graph/Jobs/GraphRetentionJob.cs",
            "Jube.Service/Query/Graph/Resolution/GraphEntityResolutionJob.cs",
            "Jube.Service/Query/SanctionEntryImport/SanctionEntryImportJob.cs"
        ];

        private static readonly Dictionary<string, (int Allowed, string Reason)> declarationExemptions = new()
        {
            ["Jube.Cache/Resp/CachePayloadLatestRepository.cs"] =
                (1, "the string overload wraps the value in a delegate and stores nothing"),
            ["Jube.Engine/InboundQueue/InboundQueueConsumer.cs"] =
                (1, "the string overload wraps the value in a delegate and stores nothing"),
            ["Jube.Engine/Observability/OpenTelemetryExcludeCache.cs"] =
                (1, "the string overload wraps the value in a delegate and stores nothing"),
            ["Jube.Engine/Observability/LogCounterRuleCache.cs"] =
                (1, "the string overload wraps the value in a delegate and stores nothing"),
            ["Jube.Service/Repository/AskJoobySetting/AskJoobySettingOverrideStore.cs"] =
                (1, "the string overload wraps the value in a delegate and stores nothing"),
            ["Jube.Data/Reporting/Check/SqlSchemaSnapshotCache.cs"] =
                (2, "per call parameters of static methods; the cache is keyed by a hash of the string so a new database gets its own entries")
        };

        private static readonly Dictionary<string, string> constructedWithAStringExemptions = new()
        {
            ["Jube.App/Startup.cs"] =
                "HttpHeadersFromDatabase reads its rows once in its constructor and keeps no connection string",
            ["Jube.Service/Query/Graph/GraphJobs.cs"] = "each job is constructed per run inside the run method",
            ["Jube.Service/Query/CaseKeyJournal/CaseKeyJournalJobs.cs"] = "the peer job is constructed per run inside the run method",
            ["Jube.Service/Query/ExhaustiveInstanceDatasetUpload/ExhaustiveInstanceDatasetUploadJobs.cs"] = "the job is constructed per run inside the run lambda",
            ["Jube.Service/Query/PreservationOperation/PreservationOperationJobs.cs"] = "the job is constructed per run inside the run lambda"
        };

        private static readonly Dictionary<string, string> localSnapshotExemptions = new()
        {
            ["Jube.App/Code/AskJooby/AskJoobyConversationServiceFactory.cs"] =
                "the conversation service is built per turn and lives for the turn",
            ["Jube.App/Code/PlatformHoldMonitor.cs"] =
                "read once per poll inside the poll method so the read and the write of one poll use the same database and a change is noticed"
        };

        private static string Read(string relative)
        {
            return File.ReadAllText(Path.Combine(PenTestPaths.RepositoryRoot, relative));
        }

        [Fact]
        public void TheHoldersOfALongLivedPostgresConnectionStringNoLongerDeclareAStringForIt()
        {
            var offenders = holdersMustNotDeclareAString
                .Where(w => stringDeclaration.IsMatch(Read(w))).ToList();

            offenders.Should().BeEmpty(
                "these types live as long as the process and must read the connection string through a delegate or a ConnectionStringSource so a new value is used from the next connection");
        }

        [Fact]
        public void TheExemptDeclarationsAreExactlyTheCountedOnesAndNoMore()
        {
            foreach (var (file, (allowed, reason)) in declarationExemptions)
            {
                stringDeclaration.Count(Read(file)).Should().Be(allowed, $"{file}: {reason}");
            }
        }

        [Fact]
        public void TheReportConnectionStringOfTheEngineContextsIsNotAStoredString()
        {
            foreach (var file in new[]
                     {
                         "Jube.Engine/BackgroundTasks/Context/Models/Services.cs",
                         "Jube.Engine/EntityAnalysisModelManager/BackgroundTasks/Context/Models/Services.cs"
                     })
            {
                stringProperty.IsMatch(Read(file)).Should().BeFalse(file);
            }

            Read("Jube.Engine/Engine.cs").Should().NotContain("reportConnectionString");
        }

        [Fact]
        public void TheSchemaSnapshotCacheHoldsAProviderNotAString()
        {
            var text = Read("Jube.Data/Reporting/Check/SqlSchemaSnapshotCache.cs");

            text.Should().Contain("Func<string> DefaultConnectionStringProvider");
            text.Should().NotContain("static string DefaultConnectionString");
        }

        [Fact]
        public void NoBackgroundJobOrStartupPassesTheCurrentConnectionStringToALongLivedConstructor()
        {
            var files = Directory.GetFiles(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.App/Code"), "*Jobs.cs",
                    SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.App/Code/ProcessEngine"),
                    "*.cs"))
                .Concat(Directory.GetFiles(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.Service"), "*Jobs.cs",
                    SearchOption.AllDirectories))
                .Append(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.App/Startup.cs"))
                .Select(s => Path.GetRelativePath(PenTestPaths.RepositoryRoot, s).Replace('\\', '/'))
                .Distinct().ToList();

            var offenders = files.Where(w => !constructedWithAStringExemptions.ContainsKey(w))
                .Where(w => constructedWithAString.IsMatch(Read(w))).ToList();

            offenders.Should().BeEmpty(
                "a constructor given AppSettings(\"ConnectionString\") captures the value at construction; pass a delegate or a ConnectionStringSource");

            foreach (var file in constructedWithAStringExemptions.Keys)
            {
                constructedWithAString.IsMatch(Read(file)).Should().BeTrue(
                    $"{file} no longer needs its exemption: {constructedWithAStringExemptions[file]}");
            }
        }

        [Fact]
        public void NoEngineStarterOrBackgroundJobSnapshotsTheConnectionStringIntoALocalThatALoopOrClosureKeeps()
        {
            var roots = new[] { "Jube.Engine", "Jube.App/Code" };

            var offenders = new List<string>();

            var plainJobs = Directory.GetFiles(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.Service"), "*Jobs.cs",
                SearchOption.AllDirectories);

            foreach (var root in roots)
            {
                foreach (var path in Directory.GetFiles(Path.Combine(PenTestPaths.RepositoryRoot, root), "*.cs",
                             SearchOption.AllDirectories).Concat(plainJobs)
                             .Where(w => !w.Contains("/obj/") && !w.Contains("/bin/")))
                {
                    var relative = Path.GetRelativePath(PenTestPaths.RepositoryRoot, path).Replace('\\', '/');

                    if (localSnapshotExemptions.ContainsKey(relative))
                    {
                        continue;
                    }

                    if (localSnapshot.IsMatch(File.ReadAllText(path)))
                    {
                        offenders.Add(relative);
                    }
                }
            }

            offenders.Should().BeEmpty("snapshot the value inside the method that uses it, or read it through a delegate");
        }
    }
}
