/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Diagnostics;
using Jube.AskJooby.Routing;
using Jube.BackgroundJobs.Interfaces;
using Jube.Service.Repository.AskJoobySetting;
using log4net;
using Microsoft.Extensions.AI;

namespace Jube.Service.AskJoobyRoutingWarmup
{
    public sealed class RoutingExemplarWarmupJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
        IBackgroundJobRegistry backgroundJobs)
    {
        public bool Prepare()
        {
            if (!AskJoobyStartupSettings.Flag(dynamicEnvironment, "EnableAskJooby"))
            {
                return false;
            }

            backgroundJobs.Register("RoutingExemplarWarmup:Warmup", oneShot: true);

            return true;
        }

        public async Task StartAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register("RoutingExemplarWarmup:Warmup", oneShot: true);

            using var run = job.Start();

            try
            {
                var stopwatch = Stopwatch.StartNew();

                var warmed = await AgentRouter.WarmExemplarCacheAsync(embeddingGenerator, token: token)
                    .ConfigureAwait(false);

                stopwatch.Stop();
                run.Items(warmed);

                if (log.IsInfoEnabled)
                {
                    log.Info($"AskJooby: warmed {warmed} routing exemplar embeddings in "
                             + $"{stopwatch.ElapsedMilliseconds}ms, so the first conversation of this "
                             + "process does not pay for them.");
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
            {
                run.Failed(ex);

                log.Warn("AskJooby: could not warm the routing exemplar embeddings, so the first "
                         + "conversation will fall back to the model routing stage. Check "
                         + "AskJoobyEmbeddingApiEndpoint, AskJoobyEmbeddingApiKey and "
                         + $"AskJoobyEmbeddingModel. The failure was {ex}.");
            }
        }
    }
}
