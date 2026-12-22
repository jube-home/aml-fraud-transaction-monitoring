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

using System.Globalization;
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;
using Jube.Rag.Reading;
using Jube.Rag.Reading.Exceptions;
using Jube.Rag.Reading.Models;
using Jube.Test.Service.Query.RagCorpusSync;
using Xunit;

namespace Jube.Test.Rag.Reading
{
    [Trait("Category", "Unit")]
    public sealed class RagCorpusReaderTests
    {
        [Fact]
        public void EveryFileIsReadAndTheEntriesKeepTheirFileSourceHashRouteDomainAndStateAndPendingAreCounted()
        {
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Chunks[1].RoutingDomainId = 4;
            corpus.Write();

            var snapshot = RagCorpusReader.Load(corpus.Directory);

            snapshot.Directory.Should().Be(corpus.Directory);
            snapshot.FileCount.Should().Be(3);
            snapshot.Entries.Should().HaveCount(12);
            snapshot.PendingCount.Should().Be(corpus.Chunks.Count(c => c.State == RagEmbeddingState.Pending));
            snapshot.Entries.Select(e => e.Hash).Should().BeEquivalentTo(corpus.Chunks.Select(c => c.Hash));

            foreach (var entry in snapshot.Entries)
            {
                var chunk = corpus.Chunks.Single(c => c.Hash == entry.Hash);

                entry.SourceFile.Should().Be(chunk.Source);
                entry.File.Should().Be(RagCorpusPaths.FileFor(chunk.Source));
                entry.SourceHash.Should().Be(corpus.SourceHashOf(chunk.Source));
                entry.SourceRoute.Should().Be(chunk.SourceRoute);
                entry.RoutingDomainId.Should().Be(chunk.RoutingDomainId);
                entry.ParentHash.Should().Be(chunk.Parent);
                entry.StartLine.Should().Be(chunk.Start);
                entry.EndLine.Should().Be(chunk.End);
                entry.State.Should().Be(chunk.State);
            }

            snapshot.Entries.Single(e => e.Hash == corpus.Chunks[1].Hash).RoutingDomainId.Should().Be(4);
        }

        [Fact]
        public void ProgressReportsTheTotalFirstAndEndsWithEveryFileRead()
        {
            using var corpus = SyntheticRagCorpus.Standard(5, 2);
            corpus.Write();
            var seen = new System.Collections.Concurrent.ConcurrentBag<(int Total, int Read)>();

            RagCorpusReader.Load(corpus.Directory, (total, read) => seen.Add((total, read)));

            seen.Should().Contain((5, 0));
            seen.Should().Contain((5, 5));
            seen.Select(s => s.Total).Distinct().Should().Equal(5);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AMissingOrEmptyDirectoryIsReportedAsMissing(bool exists)
        {
            using var corpus = new SyntheticRagCorpus();
            var path = exists ? corpus.Directory : Path.Combine(corpus.Directory, "nowhere");

            var act = () => RagCorpusReader.Load(path);

            act.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.Missing);
        }

        [Fact]
        public void AChunkIsReadWithItsVectorWhenEmbeddedAndWithoutOneWhenPending()
        {
            using var corpus = SyntheticRagCorpus.Standard(1);
            corpus.Write();
            var snapshot = RagCorpusReader.Load(corpus.Directory);

            foreach (var entry in snapshot.Entries)
            {
                var chunk = RagCorpusReader.ReadChunk(corpus.Directory, entry);
                var expected = corpus.Chunks.Single(c => c.Hash == entry.Hash);

                chunk.Hash.Should().Be(expected.Hash);
                chunk.Content.Should().Be(expected.Content);
                chunk.QualifiedName.Should().Be(expected.QualifiedName);
                chunk.CategoryId.Should().Be(expected.Category);
                chunk.KindId.Should().Be(expected.Kind);

                if (entry.State == RagEmbeddingState.Embedded)
                {
                    chunk.Embedding.Should().Equal(expected.Vector);
                }
                else
                {
                    chunk.Embedding.Should().BeNull();
                }
            }
        }

        [Fact]
        public void ChunksOfManyFilesAreReadBackInTheOrderTheyWereAskedFor()
        {
            using var corpus = SyntheticRagCorpus.Standard(4, 5);
            corpus.Write();
            var entries = RagCorpusReader.Load(corpus.Directory).Entries.Reverse().ToArray();

            var chunks = RagCorpusReader.ReadChunks(corpus.Directory, entries);

            chunks.Select(c => c.Hash).Should().Equal(entries.Select(e => e.Hash));
        }

        [Fact]
        public void AFileThatIsNotACorpusFileIsUnreadable()
        {
            using var corpus = SyntheticRagCorpus.Standard(2, 3);
            corpus.Write();

            File.WriteAllBytes(corpus.FilePath(corpus.Chunks[0].Source), "\t\t\t\t\t\t\t\t\t"u8);

            // ReSharper disable once AccessToDisposedClosure
            var act = () => RagCorpusReader.Load(corpus.Directory);

            act.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.FileUnreadable);
        }

        [Fact]
        public void AFileWhoseHeaderNamesAnotherSourceIsUnreadable()
        {
            using var corpus = SyntheticRagCorpus.Standard(2, 3);
            corpus.Write();

            corpus.Rewrite(corpus.Chunks[0].Source, f => f.SourceFile = "docs/Elsewhere.md");

            // ReSharper disable once AccessToDisposedClosure
            var act = () => RagCorpusReader.Load(corpus.Directory);

            act.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.FileUnreadable);
        }

        [Fact]
        public void AFileOfAnotherWidthIsUnreadable()
        {
            using var corpus = SyntheticRagCorpus.Standard(1, 3);
            corpus.Write();

            corpus.Rewrite(corpus.Chunks[0].Source, f => f.Dimensions = 768);

            // ReSharper disable once AccessToDisposedClosure
            var act = () => RagCorpusReader.Load(corpus.Directory);

            act.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.FileUnreadable);
        }

        [Fact]
        public void AChunkWhoseContentDoesNotHashToItsHashIsInvalid()
        {
            using var corpus = SyntheticRagCorpus.Standard(1, 3);
            corpus.Write();

            corpus.Rewrite(corpus.Chunks[1].Source, f => f.Rows[1].Content = "tampered text");

            // ReSharper disable once AccessToDisposedClosure
            var act = () => RagCorpusReader.Load(corpus.Directory);

            act.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.ChunkInvalid);
        }

        [Fact]
        public void AnEmbeddedChunkWithNoVectorOrAPendingOneWithAVectorIsInvalid()
        {
            using var corpus = SyntheticRagCorpus.Standard(1);
            corpus.Write();
            var embedded = corpus.Chunks.First(c => c.State == RagEmbeddingState.Embedded);
            var pending = corpus.Chunks.First(c => c.State == RagEmbeddingState.Pending);

            corpus.Rewrite(embedded.Source, f => f.Rows.Single(r => r.Hash == embedded.Hash).Embedding = null);
            // ReSharper disable once AccessToDisposedClosure
            var noVector = () => RagCorpusReader.Load(corpus.Directory);
            noVector.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.ChunkInvalid);

            corpus.Write();
            corpus.Rewrite(pending.Source, f => f.Rows.Single(r => r.Hash == pending.Hash).Embedding =
                RagHalfVector.Encode(SyntheticRagChunk.VectorFor(1)));
            // ReSharper disable once AccessToDisposedClosure
            var unexpected = () => RagCorpusReader.Load(corpus.Directory);
            unexpected.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.ChunkInvalid);
        }

        [Fact]
        public void AVectorOfTheWrongWidthOrWithAValueThatIsNotFiniteIsInvalid()
        {
            using var corpus = SyntheticRagCorpus.Standard(1);
            corpus.Write();
            var embedded = corpus.Chunks.First(c => c.State == RagEmbeddingState.Embedded);
            var infinite = SyntheticRagChunk.VectorFor(2);
            infinite[3] = float.PositiveInfinity;

            corpus.Rewrite(embedded.Source, f => f.Rows.Single(r => r.Hash == embedded.Hash).Embedding = new byte[14]);
            // ReSharper disable once AccessToDisposedClosure
            var narrow = () => RagCorpusReader.Load(corpus.Directory);
            narrow.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.ChunkInvalid);

            corpus.Write();
            corpus.Rewrite(embedded.Source, f => f.Rows.Single(r => r.Hash == embedded.Hash).Embedding =
                RagHalfVector.Encode(infinite));
            // ReSharper disable once AccessToDisposedClosure
            var notFinite = () => RagCorpusReader.Load(corpus.Directory);
            notFinite.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.ChunkInvalid);
        }

        [Fact]
        public void AHashInTwoFilesIsADuplicate()
        {
            using var corpus = SyntheticRagCorpus.Standard(2, 3);
            corpus.Write();
            var original = corpus.Chunks[1];
            var other = corpus.Chunks.First(c => c.Source != original.Source);

            // ReSharper disable once AccessToDisposedClosure
            corpus.Rewrite(other.Source, f => f.Rows.Add(corpus.Row(original)));

            // ReSharper disable once AccessToDisposedClosure
            var act = () => RagCorpusReader.Load(corpus.Directory);

            act.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.DuplicateHash);
        }

        [Fact]
        public void ReadingAChunkWhoseFileIsGoneIsUnreadableAndOneNoLongerInItsFileIsInvalid()
        {
            using var corpus = SyntheticRagCorpus.Standard(2, 3);
            corpus.Write();
            var entries = RagCorpusReader.Load(corpus.Directory).Entries;
            var first = entries.First(e => e.SourceFile == corpus.Chunks[0].Source);
            var second = entries.First(e => e.SourceFile != corpus.Chunks[0].Source);

            File.Delete(corpus.FilePath(first.SourceFile));
            corpus.Rewrite(second.SourceFile, f => f.Rows.RemoveAll(r => r.Hash == second.Hash));

            // ReSharper disable once AccessToDisposedClosure
            var gone = () => RagCorpusReader.ReadChunk(corpus.Directory, first);
            // ReSharper disable once AccessToDisposedClosure
            var missing = () => RagCorpusReader.ReadChunk(corpus.Directory, second);

            gone.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.FileUnreadable);
            missing.Should().Throw<RagCorpusException>().Which.Problem.Should().Be(RagCorpusProblem.ChunkInvalid);
        }

        [Fact]
        public void TheVectorTextIsTheInvariantFloatListWhateverTheCurrentCulture()
        {
            var original = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");

                var text = RagCorpusReader.VectorText([0.5f, -1.25f, 3f]);

                text.Should().Be("[0.5,-1.25,3]");
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        [Fact]
        public void TheVectorTextRoundTripsEveryFloatExactly()
        {
            var vector = SyntheticRagChunk.VectorFor(9);

            var parsed = RagCorpusReader.VectorText(vector).Trim('[', ']').Split(',')
                .Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();

            parsed.Should().Equal(vector);
        }

        [Fact]
        public void AConfiguredDirectoryWinsAndARelativeOneIsTakenFromTheApplicationDirectory()
        {
            using var corpus = new SyntheticRagCorpus();

            RagCorpusDirectoryLocator.Resolve(corpus.Directory, "/somewhere/else").Should().Be(corpus.Directory);

            RagCorpusDirectoryLocator.Resolve("Rag/Corpus", "/app").Should().Be("/app/Rag/Corpus");
        }

        [Fact]
        public void TheRagFolderBesideTheApplicationIsUsedWhenItExists()
        {
            using var corpus = new SyntheticRagCorpus();
            Directory.CreateDirectory(Path.Combine(corpus.Directory, "Rag", "Corpus"));

            RagCorpusDirectoryLocator.Resolve(null, corpus.Directory).Should()
                .Be(Path.Combine(corpus.Directory, "Rag", "Corpus"));
            RagCorpusDirectoryLocator.Resolve("", corpus.Directory).Should()
                .Be(Path.Combine(corpus.Directory, "Rag", "Corpus"));
        }

        [Fact]
        public void TheRepositoryCorpusIsFoundByWalkingUpFromTheApplicationFolderWithNoCopy()
        {
            using var corpus = new SyntheticRagCorpus();
            Directory.CreateDirectory(Path.Combine(corpus.Directory, "Jube.App", "Rag", "Corpus"));
            var application = Path.Combine(corpus.Directory, "Jube.App", "bin", "Debug", "net10.0");
            Directory.CreateDirectory(application);

            RagCorpusDirectoryLocator.Resolve(null, application)
                .Should().Be(Path.Combine(corpus.Directory, "Jube.App", "Rag", "Corpus"));
        }

        [Fact]
        public void WhenNothingIsFoundTheRagFolderBesideTheApplicationIsNamedSoTheFailureSaysWhere()
        {
            using var corpus = new SyntheticRagCorpus();

            RagCorpusDirectoryLocator.Resolve(null, corpus.Directory).Should()
                .Be(Path.Combine(corpus.Directory, "Rag", "Corpus"));
        }
    }
}