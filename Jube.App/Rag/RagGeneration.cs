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
using System.Threading;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking.Models;
using Jube.Rag.Embedding;
using Jube.Rag.Embedding.Interfaces;
using Jube.Rag.Embedding.Models;
using Jube.Service.Repository.AskJoobySetting;

namespace Jube.App.Rag
{
    public static class RagGeneration
    {
        public const string GenerateFlag = "--rag-corpus";
        public const string CheckFlag = "--rag-check";
        public const string StrictCurrentFlag = "--strict-current";
        public const string StrictVectorsFlag = "--strict-vectors";
        public const string EmbedFlag = "--embed";
        public const string ExcludeFlag = "--exclude-dir";
        public const string CorpusRelativeDirectory = "Jube.App/Rag/Corpus";
        private const string Origin = "Jube.Rag";

        public static bool Handles(string[] args)
        {
            return args.Contains(GenerateFlag) || args.Contains(CheckFlag);
        }

        public static int Run(string[] args, Action<string> output, Action<string> error)
        {
            return Run(args, output, error, Environment.GetEnvironmentVariable,
                say => CreateEngine(Environment.GetEnvironmentVariable, say));
        }

        public static int Run(string[] args, Action<string> output, Action<string> error,
            Func<string, string> environment, Func<Action<string>, IRagEmbeddingClient> engine = null)
        {
            var requested = args.Contains(CheckFlag) ? CheckFlag : GenerateFlag;
            var root = ValueOf(args, requested);

            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
            {
                error($"{requested} needs the repository root as its argument: \"{root}\" is not a directory.");

                return 2;
            }

            root = Path.GetFullPath(root);

            var total = System.Diagnostics.Stopwatch.StartNew();
            Action<string> say = line => output($"{DateTime.Now:HH:mm:ss} {line}");

            var continuousIntegration = string.Equals(environment("CI"), "true", StringComparison.OrdinalIgnoreCase);
            var check = requested == CheckFlag || continuousIntegration;
            var strictCurrent = args.Contains(StrictCurrentFlag);
            var strictVectors = args.Contains(StrictVectorsFlag);
            var embed = args.Contains(EmbedFlag);
            var corpusDirectory = Path.Combine(root, CorpusRelativeDirectory.Replace('/', Path.DirectorySeparatorChar));

            var excluded = new HashSet<string>(new ChunkingOptions().ExcludedDirectoryNames,
                StringComparer.OrdinalIgnoreCase);

            foreach (var name in (ValueOf(args, ExcludeFlag) ?? "").Split(',',
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                excluded.Add(name);
            }

            var options = new RagCorpusOptions
            {
                CorpusDirectory = corpusDirectory,
                Check = check,
                Chunking = new ChunkingOptions
                {
                    IncludeGenerated = true,
                    ExcludedDirectoryNames = excluded,
                    ExcludedRelativeDirectories = new HashSet<string>([CorpusRelativeDirectory], StringComparer.Ordinal)
                },
                Log = say
            };

            say(check ? "RAG corpus check starting." : "RAG corpus generation starting.");
            say($"  Repository root:  {root}");
            say($"  Corpus directory: {corpusDirectory}");
            if (embed && check)
            {
                error(
                    $"{Origin} : error {RagCorpusWarningCodes.EmbeddingStopped}: Embedding is refused in check mode and under CI=true; embed locally with -p:RagEmbed=true and commit the corpus.");

                return 1;
            }

            say(embed
                ? "  Embedding:        on (-p:RagEmbed=true); pending chunks are embedded after the corpus is written"
                : "  Embedding:        off; build with -p:RagEmbed=true to embed the pending chunks");

            try
            {
#pragma warning disable VSTHRD002
                var report = RagCorpusBuilder
                    .BuildAsync(root, options, CancellationToken.None)
                    .GetAwaiter().GetResult();
#pragma warning restore VSTHRD002

                var result = Report(report, corpusDirectory, check, strictCurrent, strictVectors && !embed, embed, say,
                    output, error, total.Elapsed);

                return result != 0 || !embed
                    ? result
                    : Embed(corpusDirectory, strictVectors, engine ?? (s => CreateEngine(environment, s)), say, output,
                        error);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                                  or InvalidDataException)
            {
                error($"{Origin} : error JUBERAG000: The RAG corpus could not be written: {exception.Message}");

                return 1;
            }
        }

        private static RagEmbeddingClient CreateEngine(Func<string, string> environment, Action<string> say)
        {
            var engine = AskJoobyEmbeddingEngineResolver.Resolve(key =>
            {
                var value = environment(key);

                return string.IsNullOrWhiteSpace(value) ? DynamicEnvironment.DynamicEnvironment.DefaultOf(key) : value;
            });

            var options = new RagEmbeddingOptions
            {
                Endpoint = engine.Endpoint,
                ApiKey = engine.ApiKey,
                Model = engine.Model,
                UseJitter = true
            };

            say(options.IsConfigured
                ? $"  Embedding engine: {options.EmbeddingsUri!.Host}, model {options.Model}, concurrency {options.Concurrency}, batch size {options.BatchSize}"
                : "  Embedding engine: not configured (set AskJoobyEmbeddingApiEndpoint, AskJoobyEmbeddingApiKey and AskJoobyEmbeddingModel, or AskJoobyApiKey)");

            return RagEmbeddingClient.Create(options);
        }

        private static int Embed(string corpusDirectory, bool strictVectors,
            Func<Action<string>, IRagEmbeddingClient> engine, Action<string> say, Action<string> output,
            Action<string> error)
        {
            using var cancel = new RagConsoleCancellation();

            try
            {
                var client = engine(say);

                using var embedder = new RagCorpusEmbedder(corpusDirectory, client, say);

                RagCorpusEmbedReport report;

                try
                {
#pragma warning disable VSTHRD002
                    report = embedder.RunAsync(cancel.Token).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
                }
                finally
                {
                    (client as IDisposable)?.Dispose();
                }

                say(
                    $"Embedding summary: {report.Embedded} of {report.Planned} chunks embedded and written into the corpus in {report.Elapsed:hh\\:mm\\:ss}, {report.Requests} requests; corpus digest {RagCorpusDigest.Compute(corpusDirectory)}.");

                if (report.StopReason is { } reason)
                {
                    error(
                        $"{Origin} : error {RagCorpusWarningCodes.EmbeddingStopped}: Embedding stopped because the engine answered {reason}; {report.Outstanding} chunks are still pending. Everything obtained is already in the corpus: fix the engine settings or wait, then build with -p:RagEmbed=true again to resume.");

                    return 1;
                }

                if (report.Outstanding > 0)
                {
                    var line =
                        $"{Origin} : {(strictVectors ? "error" : "warning")} {RagCorpusWarningCodes.MissingVectors}: {report.Outstanding} chunks that are searched by meaning have no vector yet; the engine would not embed them.";

                    if (strictVectors)
                    {
                        error(line);

                        return 1;
                    }

                    output(line);
                }

                say(report.Outstanding == 0
                    ? "RESULT: the corpus is current and every chunk searched by meaning has a vector. Commit Jube.App/Rag/Corpus."
                    : $"RESULT: the corpus is current; {report.Outstanding} chunks are still without a vector.");

                return 0;
            }
            catch (OperationCanceledException)
            {
                error(
                    $"{Origin} : error {RagCorpusWarningCodes.EmbeddingStopped}: Embedding was cancelled; everything obtained is already in the corpus, and building with -p:RagEmbed=true again resumes.");

                return 1;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                                  or InvalidDataException)
            {
                error($"{Origin} : error JUBERAG000: The RAG corpus could not be written: {exception.Message}");

                return 1;
            }
        }

        private static int Report(RagCorpusReport report, string corpusDirectory, bool check, bool strictCurrent,
            bool strictVectors, bool embed, Action<string> say, Action<string> output, Action<string> error,
            TimeSpan total)
        {
            if (check)
            {
                say(report.IsStale
                    ? $"The RAG corpus in {corpusDirectory} is out of date: {report.StaleSourceCount} source files differ."
                    : $"The RAG corpus in {corpusDirectory} is current ({report.SourceCount} sources, {report.ChunkCount} chunks, " +
                      $"{report.VectorCount} with vectors, {report.PendingCount} pending).");
            }
            else
            {
                say($"RAG corpus in {corpusDirectory}: {report.SourceCount} sources, {report.ChunkCount} chunks " +
                    $"({report.VectorCount} with vectors, {report.PendingCount} pending): " +
                    (report.Wrote
                        ? $"wrote {report.FilesWritten} corpus files, deleted {report.FilesDeleted}" +
                          (report.LegacyDirectoriesRemoved > 0
                              ? $", converted {report.LegacyDirectoriesRemoved} directories of the per-chunk layout."
                              : ".")
                        : "already current."));
            }

            say("Timings (ms): " + string.Join(", ", report.TimingsMilliseconds.Select(t => $"{t.Key} {t.Value:0}")) +
                ".");

            foreach (var note in report.Notes.Take(5))
            {
                say(note);
            }

            if (report.Notes.Count > 5)
            {
                say($"... and {report.Notes.Count - 5} more chunking notes.");
            }

            if (!check)
            {
                var size = Directory.Exists(corpusDirectory)
                    ? Directory.EnumerateFiles(corpusDirectory, "*", SearchOption.AllDirectories)
                        .Sum(f => new FileInfo(f).Length)
                    : 0L;

                say($"Summary: {report.ReusedVectorCount} vectors kept, {report.CarriedVectorCount} carried from " +
                    $"another file, {report.PendingCount} pending; {report.FilesWritten} corpus files written, " +
                    $"{report.FilesDeleted} deleted; corpus {size / 1048576.0:0.0} MB in {report.SourceCount} files " +
                    $"holding {report.ChunkCount} chunks; directory digest {RagCorpusDigest.Compute(corpusDirectory)}; " +
                    $"total time {total:hh\\:mm\\:ss}.");
            }

            var failed = false;

            foreach (var warning in
                     report.Warnings.Where(w => !embed || w.Code != RagCorpusWarningCodes.MissingVectors))
            {
                var fatal = (strictVectors && warning.Code == RagCorpusWarningCodes.MissingVectors)
                            || (strictCurrent && warning.Code == RagCorpusWarningCodes.StaleCorpus);
                var line = $"{Origin} : {(fatal ? "error" : "warning")} {warning.Code}: {warning.Message}";

                if (fatal)
                {
                    error(line);
                    failed = true;
                }
                else
                {
                    output(line);
                }
            }

            if (!check && !embed)
            {
                say(report.PendingCount == 0
                    ? "RESULT: the corpus is current and every chunk searched by meaning has a vector."
                    : $"RESULT: the corpus is current; {report.PendingCount} chunks have no vector yet and are found by their text " +
                      "until the corpus is embedded: build with -p:RagEmbed=true and commit Jube.App/Rag/Corpus.");
            }

            return failed ? 1 : 0;
        }

        private static string ValueOf(string[] args, string flag)
        {
            var position = Array.IndexOf(args, flag);

            return position >= 0 && position + 1 < args.Length &&
                   !args[position + 1].StartsWith("--", StringComparison.Ordinal)
                ? args[position + 1]
                : null;
        }
    }
}