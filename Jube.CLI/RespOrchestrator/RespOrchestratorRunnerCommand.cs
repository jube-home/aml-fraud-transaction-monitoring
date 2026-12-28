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

namespace Jube.CLI.RespOrchestrator
{
    using System.Runtime.InteropServices;
    using Jube.Cache.Orchestrator;
    using Jube.Cache.Orchestrator.Models;
    using Jube.Cache.Orchestrator.Topology;
    using Jube.TaskCancellation;
    using log4net;
    using log4net.Config;
    using Models;
    using StackExchange.Redis;

    public static class RespOrchestratorRunnerCommand
    {
        private const int ReconnectBaseDelayMilliseconds = 100;
        private const int ReconnectMaximumDelayMilliseconds = 3000;
        private const int ReadyPollMilliseconds = 100;

        public static async Task<int> ExecuteAsync(RespOrchestratorRunnerOptions options)
        {
            if (string.IsNullOrWhiteSpace(options.RespConnectionString)
                || string.IsNullOrWhiteSpace(options.EtcdEndpoints))
            {
                RespOrchestratorOutput.Write("ERROR", "A RESP connection string and etcd endpoints are required.");

                return 2;
            }

            var appender = new RespOrchestratorLogAppender();
            appender.ActivateOptions();
            BasicConfigurator.Configure(LogManager.GetRepository(typeof(RespOrchestratorRunnerCommand).Assembly),
                appender);
            var log = LogManager.GetLogger(typeof(RespOrchestratorRunnerCommand));

            var cancellation = new CancellationTokenProvider();
            using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
            {
                context.Cancel = true;
                cancellation.Cancel();
            });
            using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, context =>
            {
                context.Cancel = true;
                cancellation.Cancel();
            });

            await using var multiplexer = await ConnectAsync(options.RespConnectionString).ConfigureAwait(false);

            var orchestrator = new RespOrchestrator(
                () => Settings(options),
                RespOrchestrator.CreateEtcdGateway,
                RespTopologyAdminFactory.CreateAsync,
                // ReSharper disable once AccessToDisposedClosure
                token => ReconfigureAsync(multiplexer, token),
                new RespOrchestratorSystemClock(),
                log);

            var writer = new RespOrchestratorWriterLoop(multiplexer, options.InstanceName,
                options.WriteIntervalMilliseconds);
            var publisher = new RespOrchestratorPublishLoop(multiplexer, options.InstanceName);
            var reporter = new RespOrchestratorReportLoop(orchestrator);

            using var report = PosixSignalRegistration.Create(PosixSignal.SIGHUP, context =>
            {
                context.Cancel = true;
                publisher.Report();
                _ = writer.VerifyAsync(cancellation.Token);
            });

            RespOrchestratorOutput.Write("STARTED", options.InstanceName);

            var taskCoordinator = new TaskCoordinator(cancellation, log);

            try
            {
                await Task.WhenAll(
                    orchestrator.StartAsync(taskCoordinator),
                    WriteWhenReadyAsync(orchestrator, writer, cancellation.Token),
                    publisher.RunAsync(cancellation.Token),
                    reporter.RunAsync(cancellation.Token)).ConfigureAwait(false);
            }
            // codeql[cs/empty-catch-block]
            catch (OperationCanceledException) when (cancellation.Token.IsCancellationRequested)
            {
            }

            reporter.Report();
            RespOrchestratorOutput.Write("STOPPED", options.InstanceName);

            return 0;
        }

        private static async Task WriteWhenReadyAsync(RespOrchestrator orchestrator,
            RespOrchestratorWriterLoop writer, CancellationToken token)
        {
            var immediately = bool.TryParse(Environment.GetEnvironmentVariable("WriteBeforeFormation"), out var set)
                              && set;

            while (!immediately && orchestrator.CurrentQuorum is not
                       { PrimaryEndpoint: not null, ReplicasAttached: > 0 })
            {
                await Task.Delay(ReadyPollMilliseconds, token).ConfigureAwait(false);
            }

            await writer.RunAsync(token).ConfigureAwait(false);
        }

        private static RespOrchestratorSettings Settings(RespOrchestratorRunnerOptions options)
        {
            return new RespOrchestratorSettings
            {
                Enabled = !File.Exists(options.SwitchOffFile),
                InstanceName = options.InstanceName,
                RespConnectionString = options.RespConnectionString,
                ClusterName = options.ClusterName,
                Topology = options.Topology,
                EtcdEndpoints = options.EtcdEndpoints!.Split(',',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                EtcdUsername = options.EtcdUsername,
                EtcdPassword = options.EtcdPassword
            };
        }

        private static async Task<ConnectionMultiplexer> ConnectAsync(string connectionString)
        {
            var configuration = ConfigurationOptions.Parse(connectionString);
            configuration.ReconnectRetryPolicy =
                new ExponentialRetry(ReconnectBaseDelayMilliseconds, ReconnectMaximumDelayMilliseconds);
            configuration.BacklogPolicy = BacklogPolicy.FailFast;

            var multiplexer = await ConnectionMultiplexer.ConnectAsync(configuration).ConfigureAwait(false);

            multiplexer.ConnectionFailed += (_, args) => Signal("CONNFAIL", args);
            multiplexer.ConnectionRestored += (_, args) => Signal("CONNRESTORED", args);

            return multiplexer;
        }

        private static void Signal(string kind, ConnectionFailedEventArgs args)
        {
            RespFailureSignal.Raise(args.EndPoint?.ToString(), args.ConnectionType, args.FailureType, DateTime.UtcNow);
            RespOrchestratorOutput.Write(kind, $"{args.EndPoint} {args.ConnectionType} {args.FailureType}");
        }

        private static async Task ReconfigureAsync(ConnectionMultiplexer multiplexer, CancellationToken token)
        {
            RespOrchestratorOutput.Write("RECONFIGURE", "start");
            var changed = await multiplexer.ConfigureAsync().WaitAsync(token).ConfigureAwait(false);
            RespOrchestratorOutput.Write("RECONFIGURE", $"end success={changed}");
        }
    }
}