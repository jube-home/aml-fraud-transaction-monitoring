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


using System.Net;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Cryptography;
using Jube.Data.Context;
using Jube.DynamicEnvironment;
using Jube.Service.AskJoobyRagChunk.Interfaces;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.AskJoobySetting;
using log4net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public sealed class AskJoobyBenchmarkJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs,
        IStringLocalizerFactory stringLocalizerFactory,
        IServiceChangeBus serviceChangeBus,
        IEmbeddingGenerator<string, Embedding<float>>? embedder = null,
        IRagReranker? reranker = null)
    {
        public Task StartAsync(CancellationToken token)
        {
            var claimedBy = Dns.GetHostName();
            var wait = TimeSpan.FromMilliseconds(
                DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, "WaitAskJoobyBenchmark", 2000));

            return BackgroundJobLoop.RunAsync(backgroundJobs.Register(JobWakeNames.AskJoobyBenchmark),
                TimeSpan.FromSeconds(10), wait, async (run, cancellationToken) =>
                {
                    if (!"True".Equals(AskJoobyStartupSettings.Read(dynamicEnvironment, "EnableAskJooby"),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        run.Skipped();

                        return;
                    }

                    var services = new BenchmarkRunServices(
                        new ConnectionStringSource(() => dynamicEnvironment.AppSettings("ConnectionString")), log,
                        dynamicEnvironment, stringLocalizerFactory, serviceChangeBus, embedder, reranker,
                        BenchmarkLimits.From(dynamicEnvironment, log));

                    var job = new AskJoobyBenchmarkJob(services,
                        new ModelProfileKeyStore(() => dynamicEnvironment.AppSettings("JWTKey")));

                    var ran = 0;

                    while (true)
                    {
                        await PlatformHoldGate.WaitWithinRunAsync(JobWakeNames.AskJoobyBenchmark, cancellationToken)
                            .ConfigureAwait(false);

                        if (!await job.RunNextAsync(claimedBy, cancellationToken).ConfigureAwait(false))
                        {
                            break;
                        }

                        ran++;
                    }

                    if (ran == 0)
                    {
                        run.Skipped();

                        return;
                    }

                    run.Items(ran);
                }, log, null, token);
        }
    }
}
