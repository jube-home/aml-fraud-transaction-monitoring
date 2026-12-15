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
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Rag;
using Jube.AskJooby.Rag.Models;
using Jube.AskJooby.Tools.Rag;
using Jube.AskJooby.Tools.Rag.Interfaces;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Resources;
using Jube.Service.AskJoobyRagChunk;
using Jube.Test.Infrastructure;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.AskJoobyRagChunk
{
    [Trait("Category", "Unit")]
    public sealed class RagCorpusLoadingNoticeTests
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static RagHash Row(RagCorpusSyncStatus status, int inserted = 0, int insertPlanned = 0,
            int pending = 0)
        {
            return new RagHash
            {
                StatusId = (short)status, InsertedCount = inserted, InsertPlannedCount = insertPlanned,
                PendingCount = pending
            };
        }

        private static RagCorpusLoadingNotice Notice(Func<CancellationToken, Task<RagHash?>> read,
            RagCorpusNoticeCache? cache = null)
        {
            return new RagCorpusLoadingNotice(read, localizers.Create(typeof(AskJoobyRagCorpusResources)),
                cache ?? new RagCorpusNoticeCache(TimeProvider.System, TimeSpan.FromSeconds(30)));
        }

        private static Func<CancellationToken, Task<RagHash?>> Returns(RagHash? row)
        {
            return _ => Task.FromResult(row);
        }

        [Fact]
        public async Task WithNothingAppliedTheSentenceSaysABackgroundJobIsLoadingThePastureAsync()
        {
            var sentence = await Notice(Returns(null)).GetAsync();

            sentence.Should().NotBeNull();
            sentence.Should().Contain("background job").And.Contain("Pasture").And.Contain("chew the cud");
        }

        [Fact]
        public async Task WhileRunningAndInsertingTheSentenceCarriesTheLoadedFigureAsync()
        {
            var sentence =
                await Notice(Returns(Row(RagCorpusSyncStatus.Running, inserted: 3500, insertPlanned: 191471)))
                    .GetAsync();

            sentence.Should().Contain("3500 of 191471").And.Contain("chew the cud");
        }

        [Fact]
        public async Task ARunningRunPastItsInsertsCarriesTheNothingAppliedSentenceAsync()
        {
            var sentence = await Notice(Returns(Row(RagCorpusSyncStatus.Running, inserted: 10, insertPlanned: 10)))
                .GetAsync();

            sentence.Should().Be(await Notice(Returns(null)).GetAsync());
        }

        [Fact]
        public async Task WhileRunningBeforeAnythingIsPlannedTheSentenceHasNoFigureAsync()
        {
            var sentence = await Notice(Returns(Row(RagCorpusSyncStatus.Running))).GetAsync();

            sentence.Should().Be(await Notice(Returns(null)).GetAsync());
        }

        [Fact]
        public async Task AnAppliedRunWithChunksWithoutAVectorCarriesNoSentenceAsync()
        {
            (await Notice(Returns(Row(RagCorpusSyncStatus.Applied, pending: 82967))).GetAsync()).Should().BeNull();
        }

        [Fact]
        public async Task AnAppliedRunWithNothingOutstandingCarriesNoSentenceAsync()
        {
            var sentence = await Notice(Returns(Row(RagCorpusSyncStatus.Applied))).GetAsync();

            sentence.Should().BeNull();
        }

        [Fact]
        public async Task AFailedReadCarriesNoSentenceAndDoesNotThrowAsync()
        {
            var notice = Notice(_ => throw new InvalidOperationException("the table is gone"));

            var sentence = await notice.GetAsync();

            sentence.Should().BeNull();
        }

        [Fact]
        public async Task AReadThatNeverReturnsIsGivenUpOnAndCarriesNoSentenceAsync()
        {
            var notice = new RagCorpusLoadingNotice(
                async token =>
                {
                    await Task.Delay(Timeout.Infinite, token);

                    return null;
                },
                localizers.Create(typeof(AskJoobyRagCorpusResources)),
                new RagCorpusNoticeCache(TimeProvider.System, TimeSpan.FromSeconds(30)), null, 0);

            var sentence = await notice.GetAsync();

            sentence.Should().BeNull();
        }

        [Fact]
        public async Task TheStateIsReadOnceForManySearchesAndAgainWhenTheCacheExpiresAsync()
        {
            var time = new FakeTimeProvider();
            var reads = 0;
            var notice = Notice(_ =>
            {
                reads++;

                return Task.FromResult<RagHash?>(null);
            }, new RagCorpusNoticeCache(time, TimeSpan.FromSeconds(30)));

            for (var i = 0; i < 25; i++)
            {
                await notice.GetAsync();
            }

            reads.Should().Be(1);

            time.Advance(TimeSpan.FromSeconds(31));
            await notice.GetAsync();

            reads.Should().Be(2);
        }

        [Fact]
        public async Task AFailedReadIsCachedSoAnUnwellDatabaseIsNotReadOnEverySearchAsync()
        {
            var reads = 0;
            var notice = Notice(_ =>
            {
                reads++;

                throw new InvalidOperationException("down");
            });

            for (var i = 0; i < 5; i++)
            {
                (await notice.GetAsync()).Should().BeNull();
            }

            reads.Should().Be(1);
        }

        [Theory]
        [InlineData("ar")]
        [InlineData("es")]
        [InlineData("fr")]
        [InlineData("hi")]
        [InlineData("id")]
        [InlineData("ka")]
        [InlineData("pl")]
        [InlineData("sv")]
        [InlineData("ur")]
        public async Task TheSentenceIsGivenInTheCurrentUiCultureAsync(string culture)
        {
            var original = CultureInfo.CurrentUICulture;

            try
            {
                var english = await Notice(Returns(null)).GetAsync();

                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);

                var translated = await Notice(Returns(null)).GetAsync();

                translated.Should().NotBeNullOrWhiteSpace().And.NotBe(english);
            }
            finally
            {
                CultureInfo.CurrentUICulture = original;
            }
        }

        [Fact]
        public async Task TheSearchToolAddsTheSentenceAfterItsResultAndStillReturnsTheBitesAsync()
        {
            var rag = new NoticeRagClient(Notice(Returns(null)));

            var result = await new RagSearchTool(rag).SearchRag("velocity");

            result.Should().StartWith("Found 1 Bite.");
            result.Should().Contain("content a");
            result.Should().EndWith((await Notice(Returns(null)).GetAsync())!);
        }

        [Fact]
        public async Task TheSearchToolAddsTheSentenceToAnEmptyResultTooAsync()
        {
            var rag = new NoticeRagClient(Notice(Returns(null)), []);

            var result = await new RagSearchTool(rag).SearchRag("velocity");

            result.Should().StartWith("No matching Bites found.").And.Contain("background job");
        }

        [Fact]
        public async Task TheSearchToolAddsNothingWhenTheCorpusIsInStepAsync()
        {
            var rag = new NoticeRagClient(Notice(Returns(Row(RagCorpusSyncStatus.Applied))));

            var result = await new RagSearchTool(rag).SearchRag("velocity");

            result.Should().NotContain("background job").And.Contain("content a");
        }

        [Fact]
        public async Task TheSearchStillReturnsItsBitesWhenTheStateReadThrowsAsync()
        {
            var rag = new NoticeRagClient(Notice(_ => throw new InvalidOperationException("down")));

            var result = await new RagSearchTool(rag).SearchRag("velocity");

            result.Should().StartWith("Found 1 Bite.").And.Contain("content a").And.NotContain("background job");
        }

        [Fact]
        public async Task TheSearchStillReturnsItsBitesWhenAClientThrowsFromItsNoticeAsync()
        {
            var rag = new ThrowingNoticeRagClient();

            var result = await new RagSearchTool(rag).SearchRag("velocity");

            result.Should().StartWith("Found 1 Bite.").And.Contain("content a");
        }

        [Fact]
        public async Task ManySearchesInOneTurnReadTheStateOnceAsync()
        {
            var reads = 0;
            var rag = new NoticeRagClient(Notice(_ =>
            {
                reads++;

                return Task.FromResult<RagHash?>(null);
            }));

            var tool = new RagSearchTool(rag);

            for (var i = 0; i < 10; i++)
            {
                await tool.SearchRag("query " + i);
            }

            reads.Should().Be(1);
        }

        private sealed class NoticeRagClient(IRagCorpusNotice notice, IReadOnlyList<RagChunk>? hits = null) : IRagClient
        {
            private readonly IReadOnlyList<RagChunk> found =
                hits ?? [new RagChunk("h1", null, "Document", "Concept", "a.md", "A", "content a", 0.9)];

            public Task<IReadOnlyList<RagChunk>> SearchAsync(string query, int topK = RagDefaults.TopK,
                double minScore = 0, int candidates = 0, CancellationToken token = default)
            {
                return Task.FromResult(found);
            }

            public Task<string?> CorpusNoticeAsync(CancellationToken token = default)
            {
                return notice.GetAsync(token);
            }
        }

        private sealed class ThrowingNoticeRagClient : IRagClient
        {
            public Task<IReadOnlyList<RagChunk>> SearchAsync(string query, int topK = RagDefaults.TopK,
                double minScore = 0, int candidates = 0, CancellationToken token = default)
            {
                return Task.FromResult<IReadOnlyList<RagChunk>>(
                    [new RagChunk("h1", null, "Document", "Concept", "a.md", "A", "content a", 0.9)]);
            }

            public Task<string?> CorpusNoticeAsync(CancellationToken token = default)
            {
                throw new InvalidOperationException("the notice blew up");
            }
        }
    }
}