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

namespace Jube.App
{
    using System;
    using System.Runtime.InteropServices;
    using System.Threading;
    using System.Threading.Tasks;
    using Code;
    using Jube.BackgroundJobs.PlatformHold;
    using log4net;
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.Server.Kestrel.Core;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;
    using TaskCancellation;
    using TaskCancellation.Interfaces;

    public static class Program
    {
        public static async Task Main(string[] args)
        {
            Data.Context.UtcTimestampStorage.Apply();

            if (Wire.WireGeneration.Handles(args))
            {
                Environment.ExitCode = Wire.WireGeneration.Run(args, Console.WriteLine, Console.Error.WriteLine);

                return;
            }

            if (Rag.RagGeneration.Handles(args))
            {
                Environment.ExitCode = Rag.RagGeneration.Run(args, Console.WriteLine, Console.Error.WriteLine);

                return;
            }

            if (AgentHierarchy.AgentHierarchyMapGeneration.Handles(args))
            {
                Environment.ExitCode =
                    AgentHierarchy.AgentHierarchyMapGeneration.Run(args, Console.WriteLine, Console.Error.WriteLine);

                return;
            }

            if (Schema.SchemaConstitutionGeneration.Handles(args))
            {
                Environment.ExitCode =
                    Schema.SchemaConstitutionGeneration.Run(args, Console.WriteLine, Console.Error.WriteLine);

                return;
            }

            var host = CreateHostBuilder(args).Build();

            var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
            PlatformHoldShutdown.Bind(lifetime.ApplicationStopping);

            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                lifetime.StopApplication();
            };

            using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
            {
                context.Cancel = true;
                lifetime.StopApplication();
            });

            try
            {
                Startup.StartJobsNeededBeforeListening(host.Services);
                await host.Services.GetRequiredService<SvirfdStartup>()
                    .WaitForIndexAsync(lifetime.ApplicationStopping).ConfigureAwait(false);

                if (!lifetime.ApplicationStopping.IsCancellationRequested)
                {
                    await host.StartAsync().ConfigureAwait(false);
                }
            }
            catch
            {
                host.Dispose();

                throw;
            }

            await Task.Delay(Timeout.Infinite, lifetime.ApplicationStopping)
                .ConfigureAwait(ConfigureAwaitOptions.ForceYielding | ConfigureAwaitOptions.SuppressThrowing);
            await ShutDownAsync(host, CancellationToken.None).ConfigureAwait(false);
        }

        private static async Task ShutDownAsync(IHost host, CancellationToken token)
        {
            var log = host.Services.GetRequiredService<ILog>();
            var budget = Startup.ShutdownBudgetFor(
                host.Services.GetRequiredService<DynamicEnvironment.DynamicEnvironment>(), log);

            var sequence = new ShutdownSequence(host.Services.GetRequiredService<TaskCoordinator>(),
                host.Services.GetRequiredService<ICancellationTokenProvider>(), log);

            await sequence.RunAsync(budget, host.StopAsync, token).ConfigureAwait(false);
            await sequence.DisposeHostAsync(budget, host, token).ConfigureAwait(false);
        }

        public static long? ParseConnectionLimit(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || !long.TryParse(value, out var limit))
            {
                return 10000;
            }

            return limit > 0 ? limit : null;
        }

        private static IHostBuilder CreateHostBuilder(string[] args)
        {
            return Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();

                    webBuilder.ConfigureKestrel((context, options) =>
                    {
                        options.AddServerHeader = false;
                        options.Limits.MinRequestBodyDataRate = new MinDataRate(240, TimeSpan.FromSeconds(10));
                        options.Limits.MinResponseDataRate = null;
                        options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(2);
                        options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);

                        var maxConcurrentConnections =
                            ParseConnectionLimit(context.Configuration["MaxConcurrentConnections"]);

                        options.Limits.MaxConcurrentConnections = maxConcurrentConnections;
                        options.Limits.MaxConcurrentUpgradedConnections = maxConcurrentConnections;
                        options.Limits.Http2.MaxStreamsPerConnection = 100;
                        options.Limits.Http2.InitialConnectionWindowSize = 131072;
                        options.Limits.Http2.InitialStreamWindowSize = 98304;
                    });
                })
                .ConfigureLogging((_, logging) => { logging.ClearProviders(); });
        }
    }
}