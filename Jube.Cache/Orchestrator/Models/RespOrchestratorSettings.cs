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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Cache.Orchestrator.Models
{
    public sealed record RespOrchestratorSettings
    {
        public bool Enabled { get; init; }

        public string InstanceName { get; init; }

        public string RespConnectionString { get; init; }

        public string ClusterName { get; init; } = "default";

        public string Topology { get; init; } = "Auto";

        public IReadOnlyList<string> EtcdEndpoints { get; init; } = [];

        public string EtcdUsername { get; init; }

        public string EtcdPassword { get; init; }

        public int ProbeIntervalMilliseconds { get; init; } = 250;

        public int ProbeTimeoutMilliseconds { get; init; } = 500;

        public int CommandTimeoutMilliseconds { get; init; } = 1000;

        public int LeaseSeconds { get; init; } = 6;

        public int HardConfirmMilliseconds { get; init; } = 500;

        public int SilentConfirmMilliseconds { get; init; } = 3000;

        public int EmergencyGraceMilliseconds { get; init; } = 500;

        public int FailoverTimeoutSeconds { get; init; } = 10;

        public int FailoverCooldownSeconds { get; init; } = 30;

        public int BootstrapMinimumNodes { get; init; }

        public int MinimumObservers { get; init; } = 2;

        public bool StrictObserverQuorum { get; init; }

        public int RosterRetentionSeconds { get; init; } = 60;

        public int QuorumSampleSeconds { get; init; } = 15;

        public int QuorumWarnRepeatSeconds { get; init; } = 300;

        public int ReplicaLagWarnBytes { get; init; } = 1048576;

        public int StatusSampleSeconds { get; init; } = 30;

        public override string ToString()
        {
            return nameof(RespOrchestratorSettings);
        }
    }
}
