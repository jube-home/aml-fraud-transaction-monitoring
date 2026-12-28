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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Jube.Cache;
using Jube.Cache.Resp.Callback;
using Jube.Engine.EntityAnalysisModelInvoke.ImplicitAsync;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel;
using Jube.Engine.Helpers;
using Jube.RespMessageQueue;
using Jube.Svirfd;
using Jube.TaskCancellation;

namespace Jube.Test.Infrastructure.ModelScaffolding
{
    public sealed class ModelEngineHost : IAsyncDisposable
    {
        private readonly CancellationTokenProvider cancellation;
        private readonly Task startTask;
        private readonly TaskCoordinator taskCoordinator;
        private RespMessageQueueConnection? respMessageQueueConnection;

        private ModelEngineHost(Jube.DynamicEnvironment.DynamicEnvironment environment, TestLog log,
            Jube.Engine.Engine engine, CancellationTokenProvider cancellation, TaskCoordinator taskCoordinator,
            CacheService cacheService, Task startTask)
        {
            Environment = environment;
            Log = log;
            Engine = engine;
            this.cancellation = cancellation;
            this.taskCoordinator = taskCoordinator;
            CacheService = cacheService;
            this.startTask = startTask;
        }

        public Jube.DynamicEnvironment.DynamicEnvironment Environment { get; }
        public TestLog Log { get; }
        public Jube.Engine.Engine Engine { get; }
        public CacheService CacheService { get; }
        public SvirfdHost? Svirfd { get; init; }

        public static string RespConnectionString { get; } =
            System.Environment.GetEnvironmentVariable("JubeTestResp")
            ?? System.Environment.GetEnvironmentVariable("JubeTestRespConnectionString")
            ?? "localhost,defaultDatabase=1";

        public async ValueTask DisposeAsync()
        {
            cancellation.Cancel();

            if (Svirfd != null)
            {
                await Svirfd.DisposeAsync().ConfigureAwait(false);
            }

            try
            {
                await startTask.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
            }
            // ReSharper disable once EmptyGeneralCatchClause
            // codeql[cs/empty-catch-block]
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
            }

            try
            {
                await taskCoordinator.WaitForAllAsync().WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
            {
                Log.Warn($"ModelEngineHost: background tasks did not stop cleanly: {ex.Message}");
            }

            respMessageQueueConnection?.Dispose();
            await CacheService.DisposeAsync().ConfigureAwait(false);
        }

        private static Dictionary<string, string> DefaultSettings()
        {
            return new Dictionary<string, string>
            {
                ["ConnectionString"] = ModelScaffold.ConnectionString,
                ["ReportConnectionString"] = ModelScaffold.ConnectionString,
                ["JWTKey"] = "an-adequately-long-unit-test-signing-key-0123456789",
                ["RespConnectionString"] = RespConnectionString,
                ["AMQP"] = "False",
                ["EnableEngine"] = "True",
                ["EnablePublicInvokeController"] = "True",
                ["EnableMigration"] = "False",
                ["EnableExhaustiveTraining"] = "False",
                ["EnableAdvancedAnalyticsTraining"] = "False",
                ["EnableReprocessing"] = "False",
                ["EnableArchiveKeyReindex"] = "False",
                ["EnableModelBenchmark"] = "False",
                ["EnableRagCorpusSync"] = "False",
                ["EnableSanctionLoader"] = "False",
                ["EnableSvirfd"] = "False",
                ["EnableCasesAutomation"] = "False",
                ["EnableTtlCounter"] = "False",
                ["EnableSearchKeyCache"] = "False",
                ["CachePruneServer"] = "False",
                ["EnableOpenTelemetry"] = "False",
                ["StreamingActivationWatcher"] = "False",
                ["ModelSynchronisationWait"] = "500",
                ["CaseCreationThreads"] = "1",
                ["LocalCache"] = "True",
                ["LocalCacheFill"] = "False",
                ["LocalCacheBytes"] = "50000000",
                ["MaxInvokeControllerRequestBytes"] = "20000",
                ["CallbackTimeout"] = "10000",
                [Jube.Case.Outbound.OutboundHostPolicy.AllowedCidrsKey] = LoopbackAllowed.Cidrs
            };
        }

        public static Jube.DynamicEnvironment.DynamicEnvironment CreateEnvironment(
            IReadOnlyDictionary<string, string>? overrides = null)
        {
            var settings = DefaultSettings();

            if (overrides == null)
            {
                return TestDynamicEnvironment.Create(settings);
            }

            foreach (var (key, value) in overrides)
            {
                settings[key] = value;
            }

            return TestDynamicEnvironment.Create(settings);
        }

        public static async Task<ModelEngineHost> StartAsync(IReadOnlyDictionary<string, string>? overrides = null,
            TimeSpan? readyTimeout = null, RabbitMQ.Client.IConnection? rabbitMqConnection = null)
        {
            var environment = CreateEnvironment(overrides);
            var log = new TestLog(false);

            var callbacks =
                new ConcurrentDictionary<Guid, TaskCompletionSource<Callback>>();

            var cancellation = new CancellationTokenProvider();
            var taskCoordinator = new TaskCoordinator(cancellation, log);

            var cacheService = new CacheService(RespConnectionString, () => environment.AppSettings("ConnectionString"),
                callbacks,
                int.Parse(environment.AppSettings("CallbackTimeout")), true, false, 50_000_000, false, false, false,
                false, TimeSpan.FromDays(1), false, log);

            cacheService.InstantiateRepositoriesTask = taskCoordinator.RunAsync("InstantiateRepositoriesAsync",
                _ => cacheService.StartAsync(taskCoordinator, static (_, _) => { }));

            var svirfdSettings = SvirfdSettings.From(environment.AppSettings);

            SvirfdHost? svirfdHost = null;

            if (svirfdSettings.Enabled)
            {
                svirfdHost = new SvirfdHost(svirfdSettings, new System.Net.Http.HttpClient(),
                    Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);

                await svirfdHost.StartAsync(System.Threading.CancellationToken.None).ConfigureAwait(false);
            }

            var respMessageQueueConnection =
                RespMessageQueueConnectionFactory.Create(cacheService, environment, log);

            var engine = new Jube.Engine.Engine(environment, log, rabbitMqConnection, cacheService,
                respMessageQueueConnection, new JsonSerializationHelper(), taskCoordinator,
                new ImplicitAsyncInvocationTracker(log),
                null, null, svirfdHost);

            var startTask = engine.StartAsync();
            var host = new ModelEngineHost(environment, log, engine, cancellation, taskCoordinator, cacheService,
                startTask) { Svirfd = svirfdHost, respMessageQueueConnection = respMessageQueueConnection };

            var deadline = DateTime.UtcNow + (readyTimeout ?? TimeSpan.FromSeconds(120));

            while (!engine.Context.Ready)
            {
                if (DateTime.UtcNow > deadline)
                {
                    await host.DisposeAsync().ConfigureAwait(false);

                    throw new TimeoutException(
                        "The engine did not report ready in time. Errors: " + host.RecentErrors());
                }

                await Task.Delay(100).ConfigureAwait(false);
            }

            return host;
        }

        public EntityAnalysisModel? FindActiveModel(
            Guid modelGuid)
        {
            return EngineModels().FirstOrDefault(m => m.Instance.Guid == modelGuid);

            IEnumerable<EntityAnalysisModel>
                EngineModels()
            {
                return Engine.Context.Tasks.EntityAnalysisModelManager.Context.EntityAnalysisModels
                    .ActiveEntityAnalysisModels.Values;
            }
        }

        public string RecentErrors(int take = 10)
        {
            return string.Join(System.Environment.NewLine,
                Log.Entries.Where(e => e.Level == "ERROR").TakeLast(take).Select(e => e.Message));
        }
    }
}