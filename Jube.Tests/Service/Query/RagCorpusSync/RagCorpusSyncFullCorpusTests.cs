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
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Reading;
using Jube.Service.Query.RagCorpusSync.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Service.Query.RagCorpusSync
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RagCorpusSyncFullCorpusTests(DatabaseFixture fx)
    {
        [FactIfFullRagCorpus]
        public async Task
            TheCommittedCorpusIsSyncedOntoAnEmptyTableAndOntoTheLegacyRowsAndASecondStartUpWritesNothingAndTheTimesAreReportedAsync()
        {
            var directory = RagCorpusDirectoryLocator.Resolve(null, AppContext.BaseDirectory);
            var report = new StringBuilder();

            report.AppendLine($"corpus directory: {directory}");

            var digestWatch = Stopwatch.StartNew();
            var digest = Jube.Rag.Building.RagCorpusDigest.Compute(directory);

            digestWatch.Stop();
            report.AppendLine(
                $"directory digest {digest[..12]} computed in {digestWatch.Elapsed.TotalMilliseconds:F0} ms (the whole cost of a start-up on a node in step)");

            await using var empty = await RagCorpusSyncScenario.CreateAsync(fx);
            await using var legacy = await RagCorpusSyncScenario.CreateAsync(fx);

            var copied = await legacy.NonQueryAsync($"""
                                                     INSERT INTO "{legacy.Schema}"."AskJoobyRagChunk"
                                                         ("Hash", "ParentHash", "CategoryId", "KindId", "SourceFile", "StartLine", "EndLine", "QualifiedName",
                                                          "Content", "Embedding", "CreatedDate")
                                                     SELECT "Hash", "ParentHash", "CategoryId", "KindId", "SourceFile", "StartLine", "EndLine",
                                                            "QualifiedName", "Content", "Embedding", "CreatedDate"
                                                     FROM "AskJoobyRagChunk" WHERE "Deleted" = 0
                                                     """);

            report.AppendLine($"legacy rows copied into the scratch table: {copied}");

            var options = new RagCorpusSyncOptions(500, 0, 120, 0.5, false, 15);

            foreach (var (name, scenario) in new[] { ("empty table", empty), ("legacy rows", legacy) })
            {
                var watch = Stopwatch.StartNew();

                var result = await scenario.Job(null, options, Environment.MachineName, directory: directory)
                    .RunAsync();

                watch.Stop();

                report.AppendLine($"{name}: {result.Outcome} {result.Failure} in {watch.Elapsed.TotalSeconds:F1} s; " +
                                  $"files {result.Counters.FileCount}, chunks {result.Counters.ChunkCount}, " +
                                  $"pending {result.Counters.PendingCount}, inserted {result.Counters.InsertedCount}, " +
                                  $"updated {result.Counters.UpdatedCount}, removed {result.Counters.RemovedCount}, " +
                                  $"unchanged {result.Counters.UnchangedCount}");

                result.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);

                var rows = await scenario.ChunksAsync();

                report.AppendLine($"{name}: live rows {rows.Values.Count(r => r.Deleted == 0)}, " +
                                  $"with a vector {rows.Values.Count(r => r.Deleted == 0 && r.Embedding != null)}, " +
                                  $"logically deleted {rows.Values.Count(r => r.Deleted == 1)}");

                rows.Values.Count(r => r.Deleted == 0).Should().Be(result.Counters.ChunkCount);

                var again = Stopwatch.StartNew();
                var second = await scenario.Job(null, options, Environment.MachineName, directory: directory)
                    .RunAsync();

                again.Stop();

                report.AppendLine(
                    $"{name}, second start-up with {result.Counters.PendingCount} chunks without a vector in the corpus: {second.Outcome} in {again.Elapsed.TotalMilliseconds:F0} ms, inserted {second.Counters.InsertedCount}, updated {second.Counters.UpdatedCount}, removed {second.Counters.RemovedCount}");

                second.Counters.InsertedCount.Should().Be(0);
                second.Counters.UpdatedCount.Should().Be(0);
                second.Counters.RemovedCount.Should().Be(0);
            }

            await File.WriteAllTextAsync(Environment.GetEnvironmentVariable(FactIfFullRagCorpusAttribute.Variable)!,
                report.ToString());
        }
    }
}