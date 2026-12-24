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

using System.Diagnostics;
using Jube.Rag.Building.Legacy;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking;
using Jube.Rag.Chunking.Models;

namespace Jube.Rag.Building
{
    public static class RagCorpusBuilder
    {
        public static async Task<RagCorpusReport> BuildAsync(
            string rootDirectory,
            RagCorpusOptions options,
            CancellationToken cancellationToken)
        {
            using var guard = options.Check
                ? null
                : await RagCorpusLock.AcquireAsync(options.CorpusDirectory, options.LockTimeout, cancellationToken);

            var timer = Stopwatch.StartNew();
            var pipeline = ChunkPipeline.Run(rootDirectory, options.Chunking, cancellationToken);
            var chunking = timer.Elapsed.TotalMilliseconds;

            options.Log?.Invoke(
                $"Scanned {pipeline.FileCount} source files and chunked them into {pipeline.Chunks.Count} chunks " +
                $"({pipeline.DuplicateCount} duplicates dropped, {pipeline.ContinuationPartCount} continuation parts) in {chunking / 1000:0.0} s.");

            var sourceHashes = HashSources(rootDirectory, pipeline.Chunks, options);
            var report = Apply(pipeline.Chunks, options, sourceHashes);

            report.TimingsMilliseconds["chunk"] = chunking;
            report.Notes.AddRange(pipeline.Warnings);

            return report;
        }

        public static RagCorpusReport Apply(
            IReadOnlyList<RenderedChunk> chunks,
            RagCorpusOptions options,
            IReadOnlyDictionary<string, string>? sourceHashes = null)
        {
            var report = new RagCorpusReport { Check = options.Check };
            var timer = Stopwatch.StartNew();
            var unknownIds = new List<string>();

            var snapshot = RagCorpusFiles.Snapshot(options.CorpusDirectory);
            var corpusFiles = RagCorpusFiles.CorpusFiles(snapshot);
            report.TimingsMilliseconds["snapshot"] = timer.Elapsed.TotalMilliseconds;
            options.Log?.Invoke(
                $"Read the directory: {corpusFiles.Count} corpus files, {snapshot.Sum(d => d.Value.Count)} files in all, in {timer.Elapsed.TotalMilliseconds / 1000:0.0} s.");
            timer.Restart();

            var plans = RagCorpusPlanner.Plan(chunks, sourceHashes, snapshot, corpusFiles, options, unknownIds);
            report.TimingsMilliseconds["plan"] = timer.Elapsed.TotalMilliseconds;

            options.Log?.Invoke($"Compared with the directory in {timer.Elapsed.TotalMilliseconds / 1000:0.0} s: " +
                                $"{plans.Sum(p => p.Reused)} chunks kept their vectors, {plans.Sum(p => p.Carried)} took a vector from another file, " +
                                $"{plans.Sum(p => p.Rows.Count(r => r.EmbeddingStateId == (byte)RagEmbeddingState.Pending))} need a vector, " +
                                $"{plans.Count(p => p.Changed)} corpus files to write.");
            timer.Restart();

            Settle(plans, snapshot, corpusFiles, options, report);
            report.TimingsMilliseconds["write"] = timer.Elapsed.TotalMilliseconds;
            options.Log?.Invoke(
                $"Directory settled in {timer.Elapsed.TotalMilliseconds / 1000:0.0} s: {report.FilesWritten} corpus files written, " +
                $"{report.FilesDeleted} deleted, {report.LegacyDirectoriesRemoved} directories of the per-chunk layout converted and removed.");

            report.Notes.AddRange(unknownIds.Distinct(StringComparer.Ordinal));
            Warn(report, options);

            return report;
        }

        private static Dictionary<string, string> HashSources(string rootDirectory, IReadOnlyList<RenderedChunk> chunks,
            RagCorpusOptions options)
        {
            var paths = chunks.Select(c => c.RelativePath).Distinct(StringComparer.Ordinal).ToArray();
            var hashes = new string?[paths.Length];

            Parallel.For(0, paths.Length, new ParallelOptions { MaxDegreeOfParallelism = options.MaxParallelism }, i =>
            {
                var path = Path.Join(rootDirectory, paths[i]);

                hashes[i] = File.Exists(path) ? RagCorpusPlanner.HashOfFile(path) : null;
            });

            var result = new Dictionary<string, string>(StringComparer.Ordinal);

            for (var i = 0; i < paths.Length; i++)
            {
                if (hashes[i] is { } hash)
                {
                    result[paths[i]] = hash;
                }
            }

            return result;
        }

        private static void Settle(
            List<RagCorpusSourcePlan> plans,
            IReadOnlyDictionary<string, HashSet<string>> snapshot,
            HashSet<string> corpusFiles,
            RagCorpusOptions options,
            RagCorpusReport report)
        {
            var write = !options.Check;
            var changed = plans.Where(p => p.Changed).ToList();
            var stale = write ? 0 : changed.Count;

            if (write)
            {
                Parallel.ForEach(changed, new ParallelOptions { MaxDegreeOfParallelism = options.MaxParallelism },
                    plan =>
                    {
                        var path = Path.Join(options.CorpusDirectory, plan.File);

                        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                        RagCorpusFiles.WriteAtomic(path, plan.Expected);
                    });
            }

            var planned = new HashSet<string>(plans.Select(p => p.File), StringComparer.Ordinal);
            var deleted = 0;

            foreach (var file in corpusFiles.Where(f => !planned.Contains(f)).OrderBy(f => f, StringComparer.Ordinal))
            {
                if (!write)
                {
                    stale++;
                    continue;
                }

                File.Delete(Path.Join(options.CorpusDirectory, file));
                RagCorpusFiles.PruneEmptyDirectories(options.CorpusDirectory, Path.GetDirectoryName(file) ?? "");
                deleted++;
            }

            var legacy = 0;

            foreach (var (directory, names) in snapshot.Where(d => RagLegacyCorpus.IsLegacyDirectory(d.Value))
                         .OrderBy(d => d.Key, StringComparer.Ordinal))
            {
                if (!write)
                {
                    stale++;
                    continue;
                }

                foreach (var name in RagLegacyCorpus.FileNames(names))
                {
                    File.Delete(Path.Join(options.CorpusDirectory, directory, name));
                }

                RagCorpusFiles.PruneEmptyDirectories(options.CorpusDirectory, directory);
                legacy++;
            }

            if (write)
            {
                foreach (var (directory, names) in snapshot)
                {
                    foreach (var path in names.Where(n => n.EndsWith(RagCorpusPaths.TemporaryFileExtension,
                                         StringComparison.Ordinal))
                                 .Select(name => Path.Join(options.CorpusDirectory, directory, name)))
                    {
                        if (File.Exists(path))
                        {
                            File.Delete(path);
                        }
                    }
                }
            }

            var rows = plans.SelectMany(p => p.Rows).ToList();

            report.SourceCount = plans.Count;
            report.ChunkCount = rows.Count;
            report.MatchTargetCount = rows.Count(r => r.EmbeddingStateId != (byte)RagEmbeddingState.NotAMatchTarget);
            report.VectorCount = rows.Count(r => r.EmbeddingStateId == (byte)RagEmbeddingState.Embedded);
            report.PendingCount = rows.Count(r => r.EmbeddingStateId == (byte)RagEmbeddingState.Pending);
            report.ReusedVectorCount = plans.Sum(p => p.Reused);
            report.CarriedVectorCount = plans.Sum(p => p.Carried);
            report.FilesWritten = write ? changed.Count : 0;
            report.FilesDeleted = deleted;
            report.LegacyDirectoriesRemoved = legacy;
            report.StaleSourceCount = stale;
        }

        private static void Warn(RagCorpusReport report, RagCorpusOptions options)
        {
            if (report.PendingCount > 0)
            {
                report.Warnings.Add(new RagCorpusWarning(RagCorpusWarningCodes.MissingVectors,
                    $"{report.PendingCount} chunks that are searched by meaning have no vector yet. They are searchable " +
                    "by text until the corpus is embedded: build Jube.App with -p:RagEmbed=true and commit Jube.App/Rag/Corpus."));
            }

            if (options.Check && report.IsStale)
            {
                report.Warnings.Add(new RagCorpusWarning(RagCorpusWarningCodes.StaleCorpus,
                    $"The committed corpus is not what the tree chunks to ({report.StaleSourceCount} source files " +
                    "differ). Build Jube.App, or run it with --rag-corpus, to regenerate it."));
            }
        }
    }
}