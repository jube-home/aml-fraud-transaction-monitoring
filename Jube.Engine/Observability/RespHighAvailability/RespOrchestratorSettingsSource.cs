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
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.Cache.Orchestrator.Models;
using log4net;

namespace Jube.Engine.Observability.RespHighAvailability
{
    public sealed class RespOrchestratorSettingsSource(
        Func<string, string> appSettings,
        Func<CancellationToken, Task<List<string>>> discoverEtcdEndpoints,
        ILog log,
        Func<DateTime> utcNow = null)
    {
        private const string Prefix = "Cache RESP orchestrator: ";
        private const int CacheMilliseconds = 1000;
        private const int PollMilliseconds = 1000;
        private static readonly TimeSpan emptyRetry = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan rediscovery = TimeSpan.FromMinutes(5);

        private readonly TaskCompletionSource firstResolution =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly string instanceName = Dns.GetHostName();
        private readonly Func<DateTime> now = utcNow ?? (() => DateTime.UtcNow);
        private long builtAt;
        private volatile RespOrchestratorSettings cached;
        private volatile IReadOnlyList<string> endpoints = [];
        private string discoveredFor;
        private DateTime discoveredDate;

        public Task FirstResolution => firstResolution.Task;

        public RespOrchestratorSettings Current()
        {
            var settings = cached;
            var tick = Environment.TickCount64;

            if (settings != null && tick - Interlocked.Read(ref builtAt) < CacheMilliseconds)
            {
                return settings;
            }

            settings = Build();
            cached = settings;
            Interlocked.Exchange(ref builtAt, tick);

            return settings;
        }

        public async Task StartAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await ResolveWhenDueAsync(token).ConfigureAwait(false);
                    firstResolution.TrySetResult();
                    await Task.Delay(PollMilliseconds, token).ConfigureAwait(false);
                }
            }
            // codeql[cs/empty-catch-block]
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
        }

        internal async Task ResolveWhenDueAsync(CancellationToken token)
        {
            try
            {
                if (!Flag("EnableRespOrchestrator"))
                {
                    return;
                }

                var source = string.Join('\n', appSettings("EtcdEndpoints"), appSettings("EtcdDiscoveryPrefix"),
                    appSettings("EtcdClientPort"), appSettings("EtcdPatroniDiscoveryMaxNodes"));
                var changed = source != discoveredFor;
                var age = now() - discoveredDate;

                if (!changed && age < (endpoints.Count == 0 ? emptyRetry : rediscovery))
                {
                    return;
                }

                discoveredDate = now();

                var found = await discoverEtcdEndpoints(token).ConfigureAwait(false);

                endpoints =
                [
                    .. (changed ? found : found.Concat(endpoints))
                    .Distinct(StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal)
                ];
                discoveredFor = source;
                cached = null;
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                log.Warn($"{Prefix}the etcd endpoints could not be resolved ({ex.GetType().Name}).");
            }
        }

        private RespOrchestratorSettings Build()
        {
            var defaults = new RespOrchestratorSettings();

            return new RespOrchestratorSettings
            {
                Enabled = Flag("EnableRespOrchestrator"),
                InstanceName = instanceName,
                RespConnectionString = appSettings("RespConnectionString"),
                ClusterName = appSettings("RespOrchestratorClusterName") ?? defaults.ClusterName,
                Topology = appSettings("RespOrchestratorTopology") ?? defaults.Topology,
                EtcdEndpoints = endpoints,
                EtcdUsername = appSettings("RespOrchestratorEtcdUsername"),
                EtcdPassword = appSettings("RespOrchestratorEtcdPassword"),
                ProbeIntervalMilliseconds = Number("RespOrchestratorProbeIntervalMilliseconds",
                    defaults.ProbeIntervalMilliseconds),
                ProbeTimeoutMilliseconds = Number("RespOrchestratorProbeTimeoutMilliseconds",
                    defaults.ProbeTimeoutMilliseconds),
                CommandTimeoutMilliseconds = Number("RespOrchestratorCommandTimeoutMilliseconds",
                    defaults.CommandTimeoutMilliseconds),
                LeaseSeconds = Number("RespOrchestratorLeaseSeconds", defaults.LeaseSeconds),
                HardConfirmMilliseconds = Number("RespOrchestratorHardConfirmMilliseconds",
                    defaults.HardConfirmMilliseconds),
                SilentConfirmMilliseconds = Number("RespOrchestratorSilentConfirmMilliseconds",
                    defaults.SilentConfirmMilliseconds),
                EmergencyGraceMilliseconds = Number("RespOrchestratorEmergencyGraceMilliseconds",
                    defaults.EmergencyGraceMilliseconds),
                FailoverTimeoutSeconds = Number("RespOrchestratorFailoverTimeoutSeconds",
                    defaults.FailoverTimeoutSeconds),
                FailoverCooldownSeconds = Number("RespOrchestratorFailoverCooldownSeconds",
                    defaults.FailoverCooldownSeconds),
                BootstrapMinimumNodes = Number("RespOrchestratorBootstrapMinimumNodes",
                    defaults.BootstrapMinimumNodes),
                MinimumObservers = Number("RespOrchestratorMinimumObservers", defaults.MinimumObservers),
                StrictObserverQuorum = Flag("RespOrchestratorStrictObserverQuorum"),
                RosterRetentionSeconds = Number("RespOrchestratorRosterRetentionSeconds",
                    defaults.RosterRetentionSeconds),
                QuorumSampleSeconds = Number("RespOrchestratorQuorumSampleSeconds", defaults.QuorumSampleSeconds),
                QuorumWarnRepeatSeconds = Number("RespOrchestratorQuorumWarnRepeatSeconds",
                    defaults.QuorumWarnRepeatSeconds),
                ReplicaLagWarnBytes = Number("RespOrchestratorReplicaLagWarnBytes", defaults.ReplicaLagWarnBytes),
                StatusSampleSeconds = Number("RespOrchestratorStatusSampleSeconds", defaults.StatusSampleSeconds)
            };
        }

        private bool Flag(string key)
        {
            return string.Equals(appSettings(key), "True", StringComparison.OrdinalIgnoreCase);
        }

        private int Number(string key, int fallback)
        {
            return int.TryParse(appSettings(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : fallback;
        }
    }
}