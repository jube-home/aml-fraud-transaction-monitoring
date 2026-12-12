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
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking;
using Jube.Rag.Chunking.Models;
using Jube.Test.Rag.Embedding;
using Xunit;

namespace Jube.Test.Rag.Building
{
    [Trait("Category", "Unit")]
    public sealed class RagCorpusBuilderTests
    {
        private const string CaseCode = "Jube.Case/CaseNote.cs";

        private static string Gadget(string body)
        {
            return RagCorpusSandbox.Gadget.Replace("input.Trim()", body);
        }

        private static int PendingInTheFiles(RagCorpusSandbox sandbox)
        {
            return sandbox.Rows().Values.Count(r => r.EmbeddingStateId == (byte)RagEmbeddingState.Pending);
        }

        [Fact]
        public async Task TheFirstBuildWritesOneCorpusFileForEverySourceHoldingEveryChunkOfItAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            var report = await sandbox.BuildAsync();

            var chunks = sandbox.Chunked();

            report.SourceCount.Should().Be(4);
            report.ChunkCount.Should().Be(chunks.Length);
            report.FilesWritten.Should().Be(4);
            sandbox.Files().Keys.Should().BeEquivalentTo(
                chunks.Select(c => RagCorpusPaths.FileFor(c.RelativePath)).Distinct());

            foreach (var source in chunks.GroupBy(c => c.RelativePath))
            {
                var file = sandbox.Read(source.Key);

                file.FormatVersion.Should().Be(RagCorpusCodec.FormatVersion);
                file.SourceFile.Should().Be(source.Key);
                file.Dimensions.Should().Be(8);
                file.Rows.Select(r => r.Hash).Should().BeEquivalentTo(source.Select(c => c.Hash));

                foreach (var row in file.Rows)
                {
                    Hashing.Md5Hex(row.Content!).Should().Be(row.Hash);
                    row.QualifiedName.Should().Be(source.Single(c => c.Hash == row.Hash).QualifiedName);
                }
            }
        }

        [Fact]
        public async Task EveryRowCarriesTheLinesAndParentOfItsChunkAndNoVectorAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();

            var chunks = sandbox.Chunked().ToDictionary(c => c.Hash);
            var rows = sandbox.Rows();

            rows.Keys.Should().BeEquivalentTo(chunks.Keys);

            foreach (var (hash, row) in rows)
            {
                var chunk = chunks[hash];
                row.StartLine.Should().Be(chunk.StartLine);
                row.EndLine.Should().Be(chunk.EndLine);
                row.ParentHash.Should().Be(chunk.ParentHash);
                row.Content.Should().Be(chunk.Markdown);
                row.Embedding.Should().BeNull();
            }
        }

        [Fact]
        public async Task RowsAreInStartLineOrderAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();

            foreach (var source in sandbox.Chunked().Select(c => c.RelativePath).Distinct())
            {
                sandbox.Read(source).Rows.Select(r => r.StartLine!.Value).Should().BeInAscendingOrder();
            }
        }

        [Fact]
        public async Task EveryFileNamesTheSourceHashTheRouteAndTheRoutingDomainOfItsSourceAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            sandbox.Write(CaseCode,
                "namespace Jube.Case\n{\n    public class CaseNote\n    {\n        public string Text(string input)\n" +
                "        {\n            return input;\n        }\n    }\n}\n");

            await sandbox.BuildAsync();

            var chunks = sandbox.Chunked();

            foreach (var source in chunks.GroupBy(c => c.RelativePath))
            {
                var file = sandbox.Read(source.Key);
                var expectedHash = Convert.ToHexStringLower(
                    SHA256.HashData(await File.ReadAllBytesAsync(Path.Combine(sandbox.Root, source.Key))));

                file.SourceHash.Should().Be(expectedHash, source.Key);

                foreach (var row in file.Rows)
                {
                    var chunk = source.Single(c => c.Hash == row.Hash);
                    row.RoutingDomainId.Should().Be(RagRoutingDomainRules.Resolve(source.Key), source.Key);
                    row.SourceRoute.Should().Be(string.IsNullOrWhiteSpace(chunk.Context) ? null : chunk.Context);
                }
            }

            sandbox.Read(CaseCode).Rows.Should()
                .OnlyContain(r => r.RoutingDomainId == RagChunkIds.RoutingDomains["case-analyst"]);
            sandbox.Read(RagCorpusSandbox.WidgetCode).Rows.Should().OnlyContain(r => r.RoutingDomainId == null);
            sandbox.Rows().Values.Should().Contain(r => r.SourceRoute != null);
        }

        [Fact]
        public void ARouteLongerThanTheColumnIsCutToTheColumnAndAFileGivenNoSourceHashIsGivenAStableOne()
        {
            using var sandbox = new RagCorpusSandbox(false);
            var chunk = new RenderedChunk("docs/X.md", "Doc", "Document", new string('r', 2000), "Section", "n", "q",
                Hashing.Md5Hex("body"), null, "body", 1, 2, true);

            RagCorpusBuilder.Apply([chunk], sandbox.Options());
            var first = sandbox.Read("docs/X.md");
            var again = RagCorpusBuilder.Apply([chunk], sandbox.Options());

            first.Rows.Single().SourceRoute.Should().HaveLength(1024);
            first.SourceHash.Should().MatchRegex("^[0-9a-f]{64}$");
            again.Wrote.Should().BeFalse();
        }

        [Fact]
        public async Task AMatchTargetWithNoVectorIsStateTwoAndAReadingTierChunkStateZeroAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            var report = await sandbox.BuildAsync();

            var chunks = sandbox.Chunked().ToDictionary(c => c.Hash);

            chunks.Values.Should().Contain(c => c.IsMatchTarget).And.Contain(c => !c.IsMatchTarget);

            foreach (var (hash, row) in sandbox.Rows())
            {
                row.EmbeddingStateId.Should().Be(chunks[hash].IsMatchTarget ? (byte)2 : (byte)0);
            }

            report.VectorCount.Should().Be(0);
            report.PendingCount.Should().Be(chunks.Values.Count(c => c.IsMatchTarget));
        }

        [Fact]
        public async Task NoRowCarriesAVectorUntilOneIsWrittenBackAndThenOnlyMatchTargetsDoAtHalfPrecisionAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();

            sandbox.Rows().Values.Should().OnlyContain(r => r.Embedding == null);

            sandbox.WriteBackAll().Should().Be(sandbox.Chunked().Count(c => c.IsMatchTarget));

            var rows = sandbox.Rows();

            foreach (var chunk in sandbox.Chunked())
            {
                var row = rows[chunk.Hash];

                if (chunk.IsMatchTarget)
                {
                    row.EmbeddingStateId.Should().Be((byte)RagEmbeddingState.Embedded);
                    row.Embedding.Should().HaveCount(16);
                    RagHalfVector.Decode(row.Embedding!)
                        .Should().Equal(RagTestVectors.Halved(FakeEmbeddingEngine.VectorFor(chunk.Markdown)));
                }
                else
                {
                    row.EmbeddingStateId.Should().Be((byte)RagEmbeddingState.NotAMatchTarget);
                    row.Embedding.Should().BeNull();
                }
            }
        }

        [Fact]
        public async Task AWriteBackThroughTheWriterFollowedByAGeneratorRunChangesNothingAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();
            sandbox.WriteBackAll();
            var before = sandbox.Files();

            var report = await sandbox.BuildAsync();
            var after = sandbox.Files();

            report.Wrote.Should().BeFalse();
            report.PendingCount.Should().Be(0);
            report.ReusedVectorCount.Should().Be(sandbox.Chunked().Count(c => c.IsMatchTarget));
            report.CarriedVectorCount.Should().Be(0);
            after.Keys.Order().Should().Equal(before.Keys.Order());

            foreach (var (path, content) in before)
            {
                after[path].Bytes.Should().Equal(content.Bytes, path);
                after[path].Written.Should().Be(content.Written, path);
            }
        }

        [Fact]
        public async Task AFileWrittenBackIsByteIdenticalToTheCodecWritingTheSameFileWithTheVectorsAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();

            var before = sandbox.Files();
            sandbox.WriteBackAll();
            var after = sandbox.Files();
            var chunks = sandbox.Chunked().ToDictionary(c => c.Hash);

            foreach (var path in before.Keys)
            {
                var file = RagCorpusCodec.ReadFile(before[path].Bytes);

                foreach (var row in file.Rows.Where(r => chunks[r.Hash].IsMatchTarget))
                {
                    row.Embedding = RagHalfVector.Encode(FakeEmbeddingEngine.VectorFor(chunks[row.Hash].Markdown));
                    row.EmbeddingStateId = (byte)RagEmbeddingState.Embedded;
                }

                after[path].Bytes.Should().Equal(RagCorpusCodec.WriteFile(file), path);
            }
        }

        [Fact]
        public async Task WritingBackAVectorForANonMatchTargetOrAnUnknownHashChangesNothingAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();
            var before = sandbox.Files();
            var reading = sandbox.Chunked().First(c => !c.IsMatchTarget);

            var written = RagCorpusWriteBack.Apply(sandbox.CorpusDirectory, reading.RelativePath,
                new Dictionary<string, IReadOnlyList<float>>
                {
                    [reading.Hash] = new float[8], ["ffffffffffffffffffffffffffffffff"] = new float[8]
                });

            written.Should().Be(0);
            RagCorpusWriteBack.Apply(sandbox.CorpusDirectory, "no/such/source.cs",
                new Dictionary<string, IReadOnlyList<float>>()).Should().Be(0);
            sandbox.Files().Should().HaveCount(before.Count);

            foreach (var (path, content) in sandbox.Files())
            {
                content.Written.Should().Be(before[path].Written, path);
            }
        }

        [Fact]
        public async Task AWriteBackOfAVectorOfTheWrongWidthIsSkippedAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();
            var target = sandbox.Chunked().First(c => c.IsMatchTarget);
            var before = sandbox.Files();

            RagCorpusWriteBack.Apply(sandbox.CorpusDirectory, target.RelativePath,
                new Dictionary<string, IReadOnlyList<float>> { [target.Hash] = new float[7] }).Should().Be(0);

            sandbox.Files()[RagCorpusPaths.FileFor(target.RelativePath)].Bytes
                .Should().Equal(before[RagCorpusPaths.FileFor(target.RelativePath)].Bytes);
        }

        [Fact]
        public async Task PendingRowsAreCountedInTheFilesAndShrinkAsVectorsAreWrittenBackAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();

            PendingInTheFiles(sandbox).Should().Be(sandbox.Chunked().Count(c => c.IsMatchTarget));

            sandbox.WriteBackAll();

            PendingInTheFiles(sandbox).Should().Be(0);
        }

        [Fact]
        public async Task TwoBuildsOfTheSameTreeGiveByteIdenticalDirectoriesWhateverTheParallelismAsync()
        {
            using var first = new RagCorpusSandbox();
            using var second = new RagCorpusSandbox();

            var serial = first.Options();
            var parallel = second.Options();

            await first.BuildAsync(new RagCorpusOptions
            {
                CorpusDirectory = serial.CorpusDirectory, Chunking = serial.Chunking, Dimensions = 8, MaxParallelism = 1
            });

            await second.BuildAsync(new RagCorpusOptions
            {
                CorpusDirectory = parallel.CorpusDirectory, Chunking = parallel.Chunking, Dimensions = 8,
                MaxParallelism = 8
            });

            var left = first.Files();
            var right = second.Files();

            left.Keys.Order().Should().Equal(right.Keys.Order());

            foreach (var (path, content) in left)
            {
                content.Bytes.Should().Equal(right[path].Bytes, path);
            }

            RagCorpusDigest.Compute(first.CorpusDirectory).Should().Be(RagCorpusDigest.Compute(second.CorpusDirectory));
        }

        [Fact]
        public async Task ASecondBuildOverAnUnchangedTreeWritesAndDeletesNothingAndLeavesEveryFileByteIdenticalAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();
            var before = sandbox.Files();

            var report = await sandbox.BuildAsync();

            report.Wrote.Should().BeFalse();
            report.FilesWritten.Should().Be(0);
            report.FilesDeleted.Should().Be(0);
            report.LegacyDirectoriesRemoved.Should().Be(0);

            var after = sandbox.Files();
            after.Keys.Order().Should().Equal(before.Keys.Order());

            foreach (var (path, content) in before)
            {
                after[path].Written.Should().Be(content.Written, path);
                after[path].Bytes.Should().Equal(content.Bytes, path);
            }
        }

        [Fact]
        public async Task ChangingOneSourceRewritesOnlyItsFileAndKeepsTheVectorsOfItsUnchangedChunksAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();
            sandbox.WriteBackAll();
            var before = sandbox.Files();
            var oldTexts = sandbox.Chunked().Where(c => c.IsMatchTarget).Select(c => c.Markdown).ToHashSet();
            var gadget = RagCorpusPaths.FileFor(RagCorpusSandbox.GadgetCode);

            sandbox.Write(RagCorpusSandbox.GadgetCode, Gadget("input.Trim().ToUpperInvariant()"));

            var report = await sandbox.BuildAsync();
            var after = sandbox.Files();

            after.Keys.Order().Should().Equal(before.Keys.Order());

            foreach (var (path, content) in before.Where(f => f.Key != gadget))
            {
                after[path].Written.Should().Be(content.Written, path);
            }

            after[gadget].Bytes.Should().NotEqual(before[gadget].Bytes);
            report.FilesWritten.Should().Be(1);
            report.FilesDeleted.Should().Be(0);
            report.PendingCount.Should()
                .Be(sandbox.Chunked().Count(c => c.IsMatchTarget && !oldTexts.Contains(c.Markdown)));
            report.PendingCount.Should().BeGreaterThan(0);
            report.ReusedVectorCount.Should()
                .Be(sandbox.Chunked().Count(c => c.IsMatchTarget && oldTexts.Contains(c.Markdown)));
        }

        [Fact]
        public async Task ShiftingEveryLineOfACodeFileRewritesItsFileAndKeepsEveryVectorAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();
            sandbox.WriteBackAll();
            var before = sandbox.Files();
            var widget = RagCorpusPaths.FileFor(RagCorpusSandbox.WidgetCode);

            sandbox.Write(RagCorpusSandbox.WidgetCode, "// shifted\n// shifted\n\n" + RagCorpusSandbox.Widget);

            var report = await sandbox.BuildAsync();
            var after = sandbox.Files();

            after.Keys.Order().Should().Equal(before.Keys.Order());
            report.FilesWritten.Should().Be(1);
            report.FilesDeleted.Should().Be(0);
            report.PendingCount.Should().Be(0);
            report.ReusedVectorCount.Should().Be(sandbox.Chunked().Count(c => c.IsMatchTarget));

            foreach (var (path, content) in before)
            {
                if (path == widget)
                {
                    after[path].Bytes.Should().NotEqual(content.Bytes);
                }
                else
                {
                    after[path].Written.Should().Be(content.Written, path);
                }
            }
        }

        [Fact]
        public async Task WithNoVectorsTheBuildSucceedsWarnsOfMissingVectorsAndNamesTheEmbedBuildAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            var report = await sandbox.BuildAsync();

            report.Warnings.Should().Contain(w => w.Code == RagCorpusWarningCodes.MissingVectors);
            report.Warnings.Single(w => w.Code == RagCorpusWarningCodes.MissingVectors).Message
                .Should().Contain(report.PendingCount.ToString()).And.Contain("-p:RagEmbed=true").And
                .Contain("commit Jube.App/Rag/Corpus");
            report.PendingCount.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task AFullyEmbeddedCorpusRaisesNoWarningAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();
            sandbox.WriteBackAll();

            var report = await sandbox.BuildAsync();

            report.Warnings.Should().BeEmpty();
        }

        [Fact]
        public async Task ACorruptCorpusFileIsRewrittenWholeWithItsMatchTargetsPendingAgainAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();
            sandbox.WriteBackAll();
            File.WriteAllBytes(sandbox.PathOf(RagCorpusSandbox.WidgetCode), [1, 2, 3]);

            var report = await sandbox.BuildAsync();

            report.FilesWritten.Should().Be(1);
            report.PendingCount.Should().Be(sandbox.Chunked()
                .Count(c => c is { IsMatchTarget: true, RelativePath: RagCorpusSandbox.WidgetCode }));
            report.PendingCount.Should().BeGreaterThan(0);
            sandbox.Read(RagCorpusSandbox.WidgetCode).SourceFile.Should().Be(RagCorpusSandbox.WidgetCode);
        }

        [Fact]
        public async Task CheckModeWritesNothingEvenToACorpusThatDoesNotExistAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            var report = await sandbox.BuildAsync(sandbox.Options(check: true));

            Directory.Exists(sandbox.CorpusDirectory).Should().BeFalse();
            report.IsStale.Should().BeTrue();
            report.Warnings.Should().Contain(w => w.Code == RagCorpusWarningCodes.StaleCorpus);
            report.Wrote.Should().BeFalse();
        }

        [Fact]
        public async Task CheckModeFindsACurrentCorpusCurrentAndAStaleOneStaleWithoutTouchingItAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();

            var current = await sandbox.BuildAsync(sandbox.Options(check: true));
            current.IsStale.Should().BeFalse();
            current.Warnings.Should().NotContain(w => w.Code == RagCorpusWarningCodes.StaleCorpus);
            current.Warnings.Should().Contain(w => w.Code == RagCorpusWarningCodes.MissingVectors);

            sandbox.Write(RagCorpusSandbox.OtherDocument,
                RagCorpusSandbox.Other + "\nA new paragraph about something that is now documented.\n");
            var before = sandbox.Files();

            var stale = await sandbox.BuildAsync(sandbox.Options(check: true));
            var after = sandbox.Files();

            stale.IsStale.Should().BeTrue();
            stale.StaleSourceCount.Should().Be(1);
            after.Keys.Order().Should().Equal(before.Keys.Order());

            foreach (var (path, content) in before)
            {
                after[path].Written.Should().Be(content.Written);
            }
        }

        [Fact]
        public async Task CheckModeFindsAMissingFileAndAnExtraOneStaleButPendingVectorsAloneAreNotStaleAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();

            (await sandbox.BuildAsync(sandbox.Options(check: true))).IsStale.Should().BeFalse();

            File.Delete(sandbox.PathOf(RagCorpusSandbox.OtherDocument));
            (await sandbox.BuildAsync(sandbox.Options(check: true))).IsStale.Should().BeTrue();

            await sandbox.BuildAsync();
            File.WriteAllBytes(Path.Combine(sandbox.CorpusDirectory, "docs", "Ghost.md.msgpack"), [1]);
            (await sandbox.BuildAsync(sandbox.Options(check: true))).IsStale.Should().BeTrue();
        }

        [Fact]
        public async Task EveryHashHasExactlyOneRowInTheWholeCorpusAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            sandbox.Write("docs/Dupes.md",
                "# Dupes\n\nBoilerplate that repeats.\n\n## Same\n\nThe repeated text under the same heading again and again.\n\n" +
                "## Same\n\nThe repeated text under the same heading again and again.\n");

            await sandbox.BuildAsync();

            var hashes = new List<string>();

            foreach (var file in sandbox.CorpusFiles())
            {
                var bytes = await File.ReadAllBytesAsync(Path.Combine(sandbox.CorpusDirectory, file));
                hashes.AddRange(RagCorpusCodec.ReadFile(bytes).Rows.Select(r => r.Hash));
            }

            hashes.Should().OnlyHaveUniqueItems();
            hashes.Should().BeEquivalentTo(sandbox.Chunked().Select(c => c.Hash));
        }

        [Fact]
        public async Task TheFileOfADeletedSourceIsRemovedAndEmptyParentsArePrunedAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();

            sandbox.Delete(RagCorpusSandbox.OtherDocument);
            sandbox.Delete(RagCorpusSandbox.WidgetCode);
            sandbox.Delete(RagCorpusSandbox.GadgetCode);

            var report = await sandbox.BuildAsync();

            report.FilesDeleted.Should().Be(3);
            File.Exists(sandbox.PathOf(RagCorpusSandbox.OtherDocument)).Should().BeFalse();
            Directory.Exists(Path.Combine(sandbox.CorpusDirectory, "Jube.Sample")).Should().BeFalse();
            sandbox.Files().Keys.Should().Equal(RagCorpusPaths.FileFor(RagCorpusSandbox.GuideDocument));
        }

        [Fact]
        public async Task StrayCorpusAndTemporaryFilesAreDeletedAndFilesNobodyOwnsAreLeftAloneAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();

            var directory = Path.Combine(sandbox.CorpusDirectory, "Jube.Sample");
            var stray = Path.Combine(directory, "Stray.cs.msgpack");
            var temporary = sandbox.PathOf(RagCorpusSandbox.WidgetCode) + "." + new string('b', 32) + ".tmp";
            var foreign = Path.Combine(directory, "NOTES.txt");
            var rootForeign = Path.Combine(sandbox.CorpusDirectory, "README.md");
            File.WriteAllBytes(stray, [1]);
            File.WriteAllBytes(temporary, [1]);
            await File.WriteAllTextAsync(foreign, "keep");
            await File.WriteAllTextAsync(rootForeign, "keep");

            var report = await sandbox.BuildAsync();

            File.Exists(stray).Should().BeFalse();
            File.Exists(temporary).Should().BeFalse();
            File.Exists(foreign).Should().BeTrue();
            File.Exists(rootForeign).Should().BeTrue();
            report.FilesDeleted.Should().Be(1);
            report.FilesWritten.Should().Be(0);
        }

        [Fact]
        public async Task ParentLinksSurviveTheWriteAndTheReadIncludingTheChunksOfOversizedSplitsAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            var paragraphs = string.Join("\n\n", Enumerable.Range(0, 120)
                .Select(i =>
                    $"Paragraph number {i} talks at some length about the archive and the retention of records for case {i}."));
            sandbox.Write("docs/Long.md", $"# Long\n\n## Everything\n\n{paragraphs}\n");

            await sandbox.BuildAsync();

            var chunks = sandbox.Chunked();
            var rows = sandbox.Rows();

            chunks.Should().Contain(c => c.ParentHash != null);
            rows.Should().HaveCount(chunks.Length);

            foreach (var chunk in chunks.Where(c => c.ParentHash != null))
            {
                rows[chunk.Hash].ParentHash.Should().Be(chunk.ParentHash);
            }
        }

        [Fact]
        public void AnUnknownCategoryOrKindIsWrittenAsUnknownAndNoted()
        {
            using var sandbox = new RagCorpusSandbox(false);
            var chunk = new RenderedChunk("docs/X.md", "Doc", "Imaginary", "ctx", "Imagined", "n", "q",
                Hashing.Md5Hex("body"), null, "body", 1, 2, false);

            var report = RagCorpusBuilder.Apply([chunk], sandbox.Options());

            var row = sandbox.Read("docs/X.md").Rows.Single();
            row.CategoryId.Should().Be(0);
            row.KindId.Should().Be(0);
            report.Notes.Should().HaveCount(2);
        }

        [Fact]
        public async Task ACorpusDirectoryInsideTheScannedTreeIsNotScannedItselfAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            var inTree = new RagCorpusOptions
            {
                CorpusDirectory = Path.Combine(sandbox.Root, "Jube.App", "Rag", "Corpus"),
                Chunking = new ChunkingOptions
                {
                    IncludeGenerated = true,
                    ExcludedRelativeDirectories = new HashSet<string>(["Jube.App/Rag/Corpus"], StringComparer.Ordinal)
                },
                Dimensions = 8
            };

            await RagCorpusBuilder.BuildAsync(sandbox.Root, inTree, CancellationToken.None);
            Directory.CreateDirectory(Path.Combine(inTree.CorpusDirectory, "docs", "A.md"));
            await File.WriteAllTextAsync(Path.Combine(inTree.CorpusDirectory, "docs", "A.md", "README.md"),
                "# Not a source\n\nThis must not be chunked.\n");
            Directory.CreateDirectory(Path.Combine(inTree.CorpusDirectory, "Jube.Cluster", "patroni.yml"));
            await File.WriteAllTextAsync(
                Path.Combine(inTree.CorpusDirectory, "Jube.Cluster", "patroni.yml", "index.msgpack"),
                "looks like text");

            var report = await RagCorpusBuilder.BuildAsync(sandbox.Root, inTree, CancellationToken.None);

            report.SourceCount.Should().Be(4);
            report.FilesWritten.Should().Be(0);
            report.FilesDeleted.Should().Be(0);
            report.LegacyDirectoriesRemoved.Should().Be(1);
            File.Exists(Path.Combine(inTree.CorpusDirectory, "docs", "A.md", "README.md")).Should().BeTrue();
            Directory.Exists(Path.Combine(inTree.CorpusDirectory, "Jube.Cluster")).Should().BeFalse();
        }

        [Fact]
        public async Task
            APageUnderTheSchemaDocumentsIsWrittenWithTheSchemaCategoryAndOtherPagesWithTheDocumentCategoryAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            sandbox.Write("docs/Schema/Case/Case.md",
                "# Case\n\nThe Case table holds one row for each case that has been opened by an analyst.\n");

            await sandbox.BuildAsync();

            var rows = sandbox.Rows();

            foreach (var chunk in sandbox.Chunked())
            {
                var row = rows[chunk.Hash];

                if (chunk.RelativePath == "docs/Schema/Case/Case.md")
                {
                    row.CategoryId.Should().Be(3);
                }
                else if (chunk.RelativePath.StartsWith("docs/", StringComparison.Ordinal))
                {
                    row.CategoryId.Should().Be(1);
                }
                else
                {
                    row.CategoryId.Should().Be(2);
                }
            }
        }

        [Fact]
        public async Task ThePhasesAreLoggedAsPlainTextLinesAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            var lines = new List<string>();

            await sandbox.BuildAsync(sandbox.Options(log: lines.Add));

            var matchTargets = sandbox.Chunked().Count(c => c.IsMatchTarget);

            lines.Should().Contain(l => l.StartsWith("Scanned 4 source files", StringComparison.Ordinal));
            lines.Should().Contain(l => l.StartsWith("Read the directory", StringComparison.Ordinal));
            lines.Should().Contain(l => l.StartsWith("Compared with the directory", StringComparison.Ordinal)
                                        && l.Contains($"{matchTargets} need a vector"));
            lines.Should().Contain(l => l.StartsWith("Directory settled", StringComparison.Ordinal));
            lines.Should().OnlyContain(l => !l.Contains('\r') && !l.Contains(EmbeddingKit.Key));
        }

        [Fact]
        public async Task TheReportCountsAddUpAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            var report = await sandbox.BuildAsync();

            (report.VectorCount + report.PendingCount).Should().Be(report.MatchTargetCount);
            report.FilesWritten.Should().Be(report.SourceCount);
        }
    }
}