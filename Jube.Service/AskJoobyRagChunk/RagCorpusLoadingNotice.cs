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

using Jube.AskJooby.Tools.Rag.Interfaces;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Resources;
using Jube.Service.AskJoobyRagChunk.Models;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.AskJoobyRagChunk
{
    public sealed class RagCorpusLoadingNotice(
        Func<CancellationToken, Task<RagHash?>> readLatestRunningOrApplied,
        IStringLocalizer strings,
        RagCorpusNoticeCache cache,
        ILog? log = null,
        int readTimeoutSeconds = 2) : IRagCorpusNotice
    {
        public async Task<string?> GetAsync(CancellationToken token = default)
        {
            if (!cache.TryGet(out var state))
            {
                try
                {
                    state = await ReadAsync(token).ConfigureAwait(false);
                }
                catch (Exception exception) when (!token.IsCancellationRequested)
                {
                    log?.Warn("AskJooby RAG: the state of the corpus load could not be read; the search result "
                              + "carries no notice.", exception);

                    state = new RagCorpusNoticeState(RagCorpusNoticeKind.InStep, 0, 0);
                }

                cache.Set(state);
            }

            try
            {
                return Describe(state!);
            }
            catch (Exception exception) when (!token.IsCancellationRequested)
            {
                log?.Warn("AskJooby RAG: the corpus loading notice could not be produced.", exception);

                return null;
            }
        }

        public static RagCorpusLoadingNotice? Create(DbContext dbContext, IStringLocalizerFactory? factory, ILog? log)
        {
            if (factory is null)
            {
                return null;
            }

            var runs = new RagHashRepository(dbContext);

            return new RagCorpusLoadingNotice(
                async token => await runs.GetLatestRunningOrAppliedAsync(token).ConfigureAwait(false),
                factory.Create(typeof(AskJoobyRagCorpusResources)), RagCorpusNoticeCache.Shared, log);
        }

        public static RagCorpusNoticeState Classify(RagHash? latest)
        {
            if (latest is null)
            {
                return new RagCorpusNoticeState(RagCorpusNoticeKind.NothingApplied, 0, 0);
            }

            if (latest.StatusId != (short)RagCorpusSyncStatus.Running)
            {
                return new RagCorpusNoticeState(RagCorpusNoticeKind.InStep, 0, 0);
            }

            return latest.InsertedCount < latest.InsertPlannedCount
                ? new RagCorpusNoticeState(RagCorpusNoticeKind.Loading, latest.InsertedCount, latest.InsertPlannedCount)
                : new RagCorpusNoticeState(RagCorpusNoticeKind.NothingApplied, 0, 0);
        }

        private async Task<RagCorpusNoticeState> ReadAsync(CancellationToken token)
        {
            using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(readTimeoutSeconds));
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, guard.Token);

            try
            {
                var latest = await readLatestRunningOrApplied(linked.Token).ConfigureAwait(false);

                return Classify(latest);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                throw new TimeoutException("The RagHash read exceeded its guard.");
            }
        }

        private string? Describe(RagCorpusNoticeState state)
        {
            return state.Kind switch
            {
                RagCorpusNoticeKind.NothingApplied => strings[AskJoobyRagCorpusResources.NothingApplied].Value,
                RagCorpusNoticeKind.Loading =>
                    strings[AskJoobyRagCorpusResources.Loading, state.Done, state.Planned].Value,
                _ => null
            };
        }
    }
}
