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

using Jube.Data.Context;
using Jube.Data.Query.GetFirstResponderHaProxyReachabilityObservationsQuery;
using Jube.Data.Query.GetFirstResponderHaProxyServerObservationsQuery;
using Jube.Data.Query.GetFirstResponderLastSampleDateQuery;
using Jube.Data.Query.GetFirstResponderLastSampleDateQuery.Models;
using Jube.Data.Query.GetFirstResponderOverlayNetworkObservationsQuery;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder.Sources
{
    public sealed class ProxyAndNetworkCheckSource : IFirstResponderCheckSource
    {
        public const string Source = "ProxyAndNetwork";
        public const string ServerUp = "ProxyAndNetwork.ServerUp";
        public const string CheckFailures = "ProxyAndNetwork.CheckFailures";
        public const string ServerErrorShare = "ProxyAndNetwork.ServerErrorShare";
        public const string QueueCurrentMaximum = "ProxyAndNetwork.QueueCurrentMaximum";
        public const string ReachabilityFailureShare = "ProxyAndNetwork.ReachabilityFailureShare";
        public const string ConnectMillisecondsMaximum = "ProxyAndNetwork.ConnectMillisecondsMaximum";
        public const string OverlayInconsistentShare = "ProxyAndNetwork.OverlayInconsistentShare";

        public const int MinimumResponsesForErrorShare = 20;

        private static readonly IReadOnlyList<FirstResponderCheck> checks =
        [
            Alert(ServerUp, FirstResponderComparison.Below, 1, "count",
                "The load balancer has a server that is not up",
                "1 when the load balancer reported a server as up, open or unchecked at its last sample in the window, otherwise 0. A server that is not up takes no traffic."),
            Alert(CheckFailures, FirstResponderComparison.Above, 0, "count",
                "Load balancer health checks failed",
                "The number of health checks of a server the load balancer counted as failed in the window."),
            Alert(ServerErrorShare, FirstResponderComparison.Above, 5, "percent",
                "A server is answering with errors",
                "The share of the responses of a server in the window that were 5xx, of its 2xx and 5xx responses together. Evaluated only where there were at least twenty responses."),
            Alert(QueueCurrentMaximum, FirstResponderComparison.Above, 0, "count",
                "Requests queued at the load balancer",
                "The most requests the load balancer had queued for a server at a sample in the window. Any queue means the server had no free slot."),
            Alert(ReachabilityFailureShare, FirstResponderComparison.Above, 0, "percent",
                "A target could not be reached through the load balancer",
                "The share of probes through the load balancer to a target that failed in the window."),
            Alert(ConnectMillisecondsMaximum, FirstResponderComparison.Above, 100, "milliseconds",
                "Connecting through the load balancer was slow",
                "The longest a probe took to connect to a target through the load balancer in the window. On a local network a connect takes about a millisecond."),
            Alert(OverlayInconsistentShare, FirstResponderComparison.Above, 0, "percent",
                "The overlay network disagrees about a service",
                "The share of samples in the window in which the addresses the overlay network resolved for a service differed from the addresses of its running tasks. Traffic sent to an address with no task behind it hangs."),
            FirstResponderSourceChecks.Freshness(Source, FirstResponderFamily.ProxyAndNetwork,
                "load balancer statuses"),
            FirstResponderSourceChecks.Failed(Source, FirstResponderFamily.ProxyAndNetwork,
                "the load balancer and the overlay network")
        ];

        public string Name => Source;

        public IReadOnlyList<FirstResponderCheck> Checks => checks;

        public static bool IsUp(string? status)
        {
            var text = (status ?? string.Empty).Trim();

            return text.StartsWith("UP", StringComparison.OrdinalIgnoreCase)
                   || text.StartsWith("OPEN", StringComparison.OrdinalIgnoreCase)
                   || text.StartsWith("no check", StringComparison.OrdinalIgnoreCase);
        }

        public static IReadOnlyList<FirstResponderObservation> ObserveServers(
            IEnumerable<GetFirstResponderHaProxyServerObservationsQueryDto> rows)
        {
            var observations = new List<FirstResponderObservation>();

            foreach (var row in rows)
            {
                var subject = $"{row.PxName} / {row.SvName}";

                observations.Add(new FirstResponderObservation(ServerUp, subject, IsUp(row.StatusLatest) ? 1 : 0,
                    row.Samples));

                if (row.CheckFailures is not null)
                {
                    observations.Add(new FirstResponderObservation(CheckFailures, subject, row.CheckFailures.Value,
                        row.Samples));
                }

                if (row.QueueCurrentMaximum is not null)
                {
                    observations.Add(new FirstResponderObservation(QueueCurrentMaximum, subject,
                        row.QueueCurrentMaximum.Value, row.Samples));
                }

                var responses = (row.Responses2Xx ?? 0) + (row.Responses5Xx ?? 0);

                if (responses >= MinimumResponsesForErrorShare)
                {
                    observations.Add(new FirstResponderObservation(ServerErrorShare, subject,
                        (row.Responses5Xx ?? 0) / responses * 100d, row.Samples));
                }
            }

            return observations;
        }

        public static IReadOnlyList<FirstResponderObservation> ObserveReachability(
            IEnumerable<GetFirstResponderHaProxyReachabilityObservationsQueryDto> rows)
        {
            var observations = new List<FirstResponderObservation>();

            foreach (var row in rows.Where(w => w.Samples > 0))
            {
                observations.Add(new FirstResponderObservation(ReachabilityFailureShare, row.Target,
                    row.Failures * 100d / row.Samples, row.Samples));

                if (row.ConnectMicrosecondsMaximum is not null)
                {
                    observations.Add(new FirstResponderObservation(ConnectMillisecondsMaximum, row.Target,
                        row.ConnectMicrosecondsMaximum.Value / 1000d, row.Samples));
                }
            }

            return observations;
        }

        public static IReadOnlyList<FirstResponderObservation> ObserveOverlay(
            IEnumerable<GetFirstResponderOverlayNetworkObservationsQueryDto> rows)
        {
            return
            [
                .. rows.Where(w => w.Samples > 0).Select(row => new FirstResponderObservation(OverlayInconsistentShare,
                    row.ServiceName, row.Inconsistent * 100d / row.Samples, row.Samples))
            ];
        }

        public async Task<IReadOnlyList<FirstResponderObservation>> ObserveAsync(DbContext dbContext,
            FirstResponderWindow window, CancellationToken token = default)
        {
            var servers = await new GetFirstResponderHaProxyServerObservationsQuery(dbContext)
                .ExecuteAsync(window.From, window.To, token).ConfigureAwait(false);

            var reachability = await new GetFirstResponderHaProxyReachabilityObservationsQuery(dbContext)
                .ExecuteAsync(window.From, window.To, token).ConfigureAwait(false);

            var overlay = await new GetFirstResponderOverlayNetworkObservationsQuery(dbContext)
                .ExecuteAsync(window.From, window.To, token).ConfigureAwait(false);

            var last = await new GetFirstResponderLastSampleDateQuery(dbContext)
                .ExecuteAsync(FirstResponderSampledTable.HaProxyServerStatus, window.To, token).ConfigureAwait(false);

            List<FirstResponderObservation> observations =
            [
                .. ObserveServers(servers),
                .. ObserveReachability(reachability),
                .. ObserveOverlay(overlay)
            ];

            var freshness = FirstResponderSourceChecks.FreshnessObservation(Source, last.LastSampleDate, window, false);

            if (freshness is not null)
            {
                observations.Add(freshness);
            }

            return observations;
        }

        private static FirstResponderCheck Alert(string key, FirstResponderComparison comparison, double threshold,
            string unit, string title, string meaning)
        {
            return new FirstResponderCheck(key, FirstResponderFamily.ProxyAndNetwork, FirstResponderSeverity.Alert,
                comparison, threshold, unit, title, meaning);
        }
    }
}