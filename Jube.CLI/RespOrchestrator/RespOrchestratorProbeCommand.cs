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
    using System.Collections.Concurrent;
    using System.Runtime.InteropServices;
    using Models;
    using StackExchange.Redis;

    public static class RespOrchestratorProbeCommand
    {
        public static async Task<int> ExecuteAsync(RespOrchestratorRunnerOptions options)
        {
            var configuration = ConfigurationOptions.Parse(options.RespConnectionString ?? string.Empty);
            using var cancellation = new CancellationTokenSource();
            var intervals = new ConcurrentQueue<RespOrchestratorAcceptInterval>();
            var nodes = configuration.EndPoints
                .Select(endpoint => endpoint.ToString()!.Replace("Unspecified/", string.Empty))
                .Select((endpoint, index) =>
                    new RespOrchestratorNodeProbe(endpoint, index, configuration.Password, intervals))
                .ToList();

            using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
            {
                context.Cancel = true;
                // ReSharper disable once AccessToDisposedClosure
                _ = cancellation.CancelAsync();
            });
            using var report = PosixSignalRegistration.Create(PosixSignal.SIGHUP, context =>
            {
                context.Cancel = true;
                Report(intervals, nodes);
            });

            try
            {
                // ReSharper disable once AccessToDisposedClosure
                await Task.WhenAll(nodes.Select(node => node.RunAsync(cancellation.Token))).ConfigureAwait(false);
            }
            // codeql[cs/empty-catch-block]
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
            }

            return 0;
        }

        private static void Report(IEnumerable<RespOrchestratorAcceptInterval> closed,
            IEnumerable<RespOrchestratorNodeProbe> nodes)
        {
            var all = closed.Concat(nodes.Select(node => node.Open).OfType<RespOrchestratorAcceptInterval>())
                .OrderBy(interval => interval.FromMilliseconds)
                .ToList();
            var overlaps = 0;
            long longest = 0;

            for (var first = 0; first < all.Count; first++)
            {
                for (var second = first + 1; second < all.Count; second++)
                {
                    var from = Math.Max(all[first].FromMilliseconds, all[second].FromMilliseconds);
                    var to = Math.Min(all[first].ToMilliseconds, all[second].ToMilliseconds);

                    if (all[first].Node == all[second].Node || to < from)
                    {
                        continue;
                    }

                    overlaps++;
                    longest = Math.Max(longest, to - from);
                    RespOrchestratorOutput.Write("OVERLAP",
                        $"{all[first].Node} {all[second].Node} from={from} to={to} ms={to - from}");
                }
            }

            foreach (var interval in all)
            {
                RespOrchestratorOutput.Write("ACCEPTED",
                    $"{interval.Node} from={interval.FromMilliseconds} to={interval.ToMilliseconds}");
            }

            RespOrchestratorOutput.Write("OVERLAPS", $"count={overlaps} longestMs={longest}");
        }
    }
}