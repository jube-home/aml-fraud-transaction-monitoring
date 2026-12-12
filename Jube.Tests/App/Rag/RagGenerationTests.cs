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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Rag;
using Jube.Rag.Building;
using Jube.Rag.Chunking;
using Jube.Rag.Chunking.Models;
using Jube.Rag.Embedding.Interfaces;
using Jube.Rag.Embedding.Models;
using Jube.Rag.Reading;
using Jube.Test.Rag.Building;
using Xunit;

namespace Jube.Test.App.Rag
{
    [Trait("Category", "Unit")]
    public sealed class RagGenerationTests
    {
        private static readonly Dictionary<string, string> noEnvironment = new();

        private static (int Code, List<string> Output, List<string> Errors) Run(
            Dictionary<string, string> environment, params string[] args)
        {
            var output = new List<string>();
            var errors = new List<string>();

            var code = RagGeneration.Run(args, output.Add, errors.Add, environment.GetValueOrDefault);

            return (code, output, errors);
        }

        private static (int Code, List<string> Output, List<string> Errors) Embed(
            Dictionary<string, string> environment, IRagEmbeddingClient client, params string[] args)
        {
            var output = new List<string>();
            var errors = new List<string>();

            var code = RagGeneration.Run(args, output.Add, errors.Add, environment.GetValueOrDefault,
                _ => client);

            return (code, output, errors);
        }

        private static int PendingIn(RagCorpusSandbox sandbox)
        {
            return RagCorpusReader.Load(CorpusOf(sandbox)).PendingCount;
        }

        private static string CorpusOf(RagCorpusSandbox sandbox)
        {
            return Path.Combine(sandbox.Root, "Jube.App", "Rag", "Corpus");
        }

        [Theory]
        [InlineData("--rag-corpus", true)]
        [InlineData("--rag-check", true)]
        [InlineData("--wire-generate", false)]
        [InlineData("--urls", false)]
        public void OnlyTheTwoRagFlagsTakeTheApplicationOutOfServingMode(string flag, bool handled)
        {
            RagGeneration.Handles(["--environment", "Development", flag]).Should().Be(handled);
        }

        [Fact]
        public void ARepositoryRootThatIsNotADirectoryIsRefusedWithExitCodeTwo()
        {
            var result = Run(noEnvironment, "--rag-corpus",
                Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));

            result.Code.Should().Be(2);
            result.Errors.Should().ContainSingle().Which.Should().Contain("repository root");
        }

        [Fact]
        public void GeneratingWritesTheCorpusUnderTheRepositoryThenReportsItCurrentTheSecondTime()
        {
            using var sandbox = new RagCorpusSandbox();

            var first = Run(noEnvironment, "--rag-corpus", sandbox.Root);
            var written = Directory.EnumerateFiles(CorpusOf(sandbox), "*", SearchOption.AllDirectories).Count();
            var second = Run(noEnvironment, "--rag-corpus", sandbox.Root);

            first.Code.Should().Be(0);
            first.Output.Should().Contain(l => l.Contains("wrote") && l.Contains("4 sources"));
            written.Should().Be(4);
            second.Code.Should().Be(0);
            second.Output.Should().Contain(l => l.Contains("already current"));
            Directory.EnumerateFiles(CorpusOf(sandbox), "*", SearchOption.AllDirectories).Count().Should().Be(written);
        }

        [Fact]
        public void TheCorpusDirectoryIsNeverScannedAsSourceSoTheSecondRunSeesTheSameFourSources()
        {
            using var sandbox = new RagCorpusSandbox();

            Run(noEnvironment, "--rag-corpus", sandbox.Root);
            var second = Run(noEnvironment, "--rag-corpus", sandbox.Root);

            second.Output.Should().Contain(l => l.Contains("4 sources"));
        }

        [Fact]
        public void PendingChunksAreAWarningInTheFormatMsBuildReadsAndExitCodeZero()
        {
            using var sandbox = new RagCorpusSandbox();

            var result = Run(noEnvironment, "--rag-corpus", sandbox.Root);

            result.Code.Should().Be(0);
            result.Output.Should()
                .Contain(l => l.StartsWith("Jube.Rag : warning JUBERAG001: ", StringComparison.Ordinal));
            result.Errors.Should().BeEmpty();
        }

        [Fact]
        public void WithContinuousIntegrationSetTheGenerateFlagWritesNothingAndReportsTheCorpusStale()
        {
            using var sandbox = new RagCorpusSandbox();

            var result = Run(new Dictionary<string, string> { ["CI"] = "true" }, "--rag-corpus", sandbox.Root);

            Directory.Exists(CorpusOf(sandbox)).Should().BeFalse();
            result.Code.Should().Be(0);
            result.Output.Should()
                .Contain(l => l.StartsWith("Jube.Rag : warning JUBERAG002: ", StringComparison.Ordinal));
        }

        [Fact]
        public void CheckingNeverWritesAndSaysCurrentOnlyWhenTheCorpusMatchesTheTree()
        {
            using var sandbox = new RagCorpusSandbox();
            Run(noEnvironment, "--rag-corpus", sandbox.Root);

            var current = Run(noEnvironment, "--rag-check", sandbox.Root);
            sandbox.Write(RagCorpusSandbox.OtherDocument,
                RagCorpusSandbox.Other + "\nAnd one more paragraph on the subject of the list.\n");
            var stale = Run(noEnvironment, "--rag-check", sandbox.Root);

            current.Output.Should().Contain(l => l.Contains("is current"));
            stale.Output.Should().Contain(l => l.Contains("out of date"));
            stale.Output.Should().Contain(l => l.Contains("JUBERAG002"));
            stale.Code.Should().Be(0);
        }

        [Fact]
        public void ExcludedDirectoryNamesAreNotChunkedAtAnyDepth()
        {
            using var sandbox = new RagCorpusSandbox();
            sandbox.Write("Vendored/Deep/Library.cs",
                "namespace V { public class Library { public int Go() { return 1; } } }\n");

            var included = Run(noEnvironment, "--rag-check", sandbox.Root);
            var excluded = Run(noEnvironment, "--rag-check", sandbox.Root, "--exclude-dir", "Vendored,Other");

            included.Output.Should().Contain(l => l.Contains("5 source files differ"));
            excluded.Output.Should().Contain(l => l.Contains("4 source files differ"));
        }

        [Fact]
        public async Task TheApplicationHandlesTheFlagBeforeTheWebHostIsBuiltAndReturnsInsteadOfServingAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            var application = Path.Combine(AppContext.BaseDirectory, "Jube.App.dll");

            var start = new System.Diagnostics.ProcessStartInfo("dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            start.ArgumentList.Add(application);
            start.ArgumentList.Add("--rag-check");
            start.ArgumentList.Add(sandbox.Root);

            using var process = System.Diagnostics.Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var finished = process.WaitForExit(TimeSpan.FromSeconds(120));

            if (!finished)
            {
                process.Kill(true);
            }

            finished.Should().BeTrue("the command must return rather than start serving");
            process.ExitCode.Should().Be(0);
            (await output).Should().Contain("The RAG corpus in").And.Contain("out of date");
        }

        [Fact]
        public void PendingChunksAreAWarningNamingTheEmbedBuildByDefaultAndExitCodeZero()
        {
            using var sandbox = new RagCorpusSandbox();

            var result = Run(noEnvironment, "--rag-corpus", sandbox.Root);

            result.Code.Should().Be(0);
            result.Output.Should().Contain(l =>
                l.StartsWith("Jube.Rag : warning JUBERAG001: ", StringComparison.Ordinal)
                && l.Contains("-p:RagEmbed=true"));
            result.Output.Last().Should().Contain("RESULT: the corpus is current;")
                .And.Contain("build with -p:RagEmbed=true and commit Jube.App/Rag/Corpus");
        }

        [Fact]
        public void StrictVectorsTurnsOnlyThePendingWarningIntoAnError()
        {
            using var sandbox = new RagCorpusSandbox();

            var result = Run(noEnvironment, "--rag-corpus", sandbox.Root, "--strict-vectors");

            result.Code.Should().Be(1);
            result.Errors.Should()
                .Contain(l => l.StartsWith("Jube.Rag : error JUBERAG001: ", StringComparison.Ordinal));
        }

        [Fact]
        public void StrictCurrentLeavesPendingVectorsAWarningAndOnlyAStaleCorpusAnError()
        {
            using var sandbox = new RagCorpusSandbox();
            Run(noEnvironment, "--rag-corpus", sandbox.Root);

            var current = Run(noEnvironment, "--rag-check", sandbox.Root, "--strict-current");
            sandbox.Write(RagCorpusSandbox.OtherDocument,
                RagCorpusSandbox.Other + "\nAnd one more paragraph on the subject of the list.\n");
            var stale = Run(noEnvironment, "--rag-check", sandbox.Root, "--strict-current");

            current.Code.Should().Be(0);
            current.Output.Should().Contain(l => l.Contains("warning JUBERAG001"));
            stale.Code.Should().Be(1);
            stale.Errors.Should().Contain(l => l.Contains("error JUBERAG002"));
        }

        [Fact]
        public void WithContinuousIntegrationSetAStaleCorpusIsAWarningUnlessStrictCurrentAsksForMore()
        {
            using var sandbox = new RagCorpusSandbox();
            var environment = new Dictionary<string, string> { ["CI"] = "TRUE" };

            var warned = Run(environment, "--rag-corpus", sandbox.Root);
            var failed = Run(environment, "--rag-corpus", sandbox.Root, "--strict-current");

            warned.Code.Should().Be(0);
            failed.Code.Should().Be(1);
            Directory.Exists(CorpusOf(sandbox)).Should().BeFalse();
        }

        [Fact]
        public void WithoutEmbedTheGeneratorNeverReadsTheEmbeddingSettingsAndTheBannerSaysEmbeddingIsOff()
        {
            using var sandbox = new RagCorpusSandbox();
            var output = new List<string>();

            var code = RagGeneration.Run(["--rag-corpus", sandbox.Root], output.Add, _ => { },
                name => name.StartsWith("AskJoobyEmbedding", StringComparison.Ordinal)
                    ? throw new InvalidOperationException("The generator read " + name)
                    : null);

            code.Should().Be(0);
            output.Should().Contain(l => l.Contains("Embedding:        off; build with -p:RagEmbed=true"));
            output.Should().Contain(l => l.Contains("Corpus directory:"));
            output.Where(l => !l.StartsWith("Jube.Rag :", StringComparison.Ordinal))
                .Should().OnlyContain(l => System.Text.RegularExpressions.Regex.IsMatch(l, @"^\d\d:\d\d:\d\d "));
            output.Should().NotContain(l => l.Contains('\r'));
        }

        [Fact]
        public void ARunAfterAWriteBackOfEveryVectorChangesNothingAndSaysTheCorpusIsComplete()
        {
            using var sandbox = new RagCorpusSandbox();
            Run(noEnvironment, "--rag-corpus", sandbox.Root);
            var matchTargets = ChunkPipeline.Run(sandbox.Root,
                new ChunkingOptions { IncludeGenerated = true, ExcludedRelativeDirectories = ["Jube.App/Rag/Corpus"] },
                CancellationToken.None).Chunks.Where(c => c.IsMatchTarget).GroupBy(c => c.RelativePath);

            foreach (var group in matchTargets)
            {
                RagCorpusWriteBack.Apply(CorpusOf(sandbox), group.Key,
                    group.ToDictionary(c => c.Hash, IReadOnlyList<float> (_) => new float[1024]));
            }

            var before = Directory.EnumerateFiles(CorpusOf(sandbox), "*", SearchOption.AllDirectories)
                .ToDictionary(f => f, f => (File.GetLastWriteTimeUtc(f), File.ReadAllBytes(f).Length));

            var result = Run(noEnvironment, "--rag-corpus", sandbox.Root);

            result.Output.Should().Contain(l => l.Contains("already current"));
            result.Output.Last().Should()
                .Contain("RESULT: the corpus is current and every chunk searched by meaning has a vector.");
            result.Output.Should().NotContain(l => l.Contains("JUBERAG001"));

            foreach (var (file, state) in before)
            {
                (File.GetLastWriteTimeUtc(file), File.ReadAllBytes(file).Length).Should().Be(state);
            }
        }

        [Theory]
        [InlineData("--rag-check", "")]
        [InlineData("--rag-corpus", "true")]
        public void EmbeddingInCheckModeOrUnderContinuousIntegrationIsRefusedAndTouchesNothing(string flag, string ci)
        {
            using var sandbox = new RagCorpusSandbox();
            var client = new StubRagEmbeddingClient();

            var result = Embed(new Dictionary<string, string> { ["CI"] = ci }, client, flag, sandbox.Root, "--embed");

            result.Code.Should().Be(1);
            result.Errors.Should().ContainSingle()
                .Which.Should().StartWith("Jube.Rag : error JUBERAG003: ").And.Contain("-p:RagEmbed=true");
            client.CallCount.Should().Be(0);
            Directory.Exists(CorpusOf(sandbox)).Should().BeFalse();
        }

        [Fact]
        public void EmbeddingWithAnEngineWritesEveryVectorIntoTheCorpusAndSaysToCommitIt()
        {
            using var sandbox = new RagCorpusSandbox();
            var client = new StubRagEmbeddingClient();

            var result = Embed(noEnvironment, client, "--rag-corpus", sandbox.Root, "--embed");

            result.Code.Should().Be(0);
            result.Errors.Should().BeEmpty();
            client.CallCount.Should().BeGreaterThan(0);
            PendingIn(sandbox).Should().Be(0);
            result.Output.Should().Contain(l => l.Contains("Embedding:        on (-p:RagEmbed=true)"));
            result.Output.Should().Contain(l =>
                l.Contains("Embedding summary:") &&
                l.Contains($"{client.SentKeys.Count} of {client.SentKeys.Count} chunks embedded"));
            result.Output.Should().NotContain(l => l.Contains("JUBERAG001"));
            result.Output.Where(l => l.Contains("RESULT:")).Should().ContainSingle()
                .Which.Should().Contain("every chunk searched by meaning has a vector. Commit Jube.App/Rag/Corpus.");

            var again = Embed(noEnvironment, client, "--rag-corpus", sandbox.Root, "--embed");

            again.Code.Should().Be(0);
            client.CallCount.Should().Be(1, "a corpus with every vector sends nothing");
        }

        [Theory]
        [InlineData(RagEmbeddingWarningCode.NotConfigured)]
        [InlineData(RagEmbeddingWarningCode.RateLimited)]
        public void AnEngineThatStopsTheEmbeddingIsAnErrorThatKeepsWhatWasObtained(RagEmbeddingWarningCode code)
        {
            using var sandbox = new RagCorpusSandbox();
            var client = new StubRagEmbeddingClient((_, input) => StubRagEmbeddingClient.PendingItem(input, code));

            var result = Embed(noEnvironment, client, "--rag-corpus", sandbox.Root, "--embed");

            result.Code.Should().Be(1);
            result.Errors.Should().ContainSingle()
                .Which.Should().StartWith("Jube.Rag : error JUBERAG003: ").And.Contain(code.ToString());
            result.Output.Should().NotContain(l => l.Contains("RESULT:"));
            PendingIn(sandbox).Should().BeGreaterThan(0);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ChunksTheEngineWouldNotEmbedAreAWarningOrWithStrictVectorsAnError(bool strict)
        {
            using var sandbox = new RagCorpusSandbox();
            var client = new StubRagEmbeddingClient((_, input) =>
                new RagEmbeddingItem(input.Key, RagEmbeddingItemState.Embedded, new float[7], null));
            var args = strict
                ? new[] { "--rag-corpus", sandbox.Root, "--embed", "--strict-vectors" }
                : new[] { "--rag-corpus", sandbox.Root, "--embed" };

            var result = Embed(noEnvironment, client, args);
            var pending = PendingIn(sandbox);

            pending.Should().BeGreaterThan(0);

            if (strict)
            {
                result.Code.Should().Be(1);
                result.Errors.Should().ContainSingle()
                    .Which.Should().StartWith("Jube.Rag : error JUBERAG001: ").And.Contain($"{pending} chunks");
                result.Output.Should().NotContain(l => l.Contains("JUBERAG001"));
            }
            else
            {
                result.Code.Should().Be(0);
                result.Errors.Should().BeEmpty();
                result.Output.Where(l => l.Contains("JUBERAG001")).Should().ContainSingle()
                    .Which.Should().StartWith("Jube.Rag : warning JUBERAG001: ").And.Contain($"{pending} chunks");
                result.Output.Last().Should()
                    .Contain($"RESULT: the corpus is current; {pending} chunks are still without a vector.");
            }
        }

        [Fact]
        public void WithoutEmbedTheEngineIsNeverCreated()
        {
            using var sandbox = new RagCorpusSandbox();
            var output = new List<string>();

            var code = RagGeneration.Run(["--rag-corpus", sandbox.Root], output.Add, _ => { },
                name => noEnvironment.GetValueOrDefault(name),
                _ => throw new InvalidOperationException("The engine was created"));

            code.Should().Be(0);
            PendingIn(sandbox).Should().BeGreaterThan(0);
        }
    }
}