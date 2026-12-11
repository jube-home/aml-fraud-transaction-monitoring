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
    public sealed record RespReplicationInfo
    {
        public bool IsPrimary { get; init; }

        public int ConnectedReplicas { get; init; }

        public long? MasterReplicationOffset { get; init; }

        public long? ReplicaReplicationOffset { get; init; }

        public string PrimaryHost { get; init; }

        public int? PrimaryPort { get; init; }

        public bool? PrimaryLinkUp { get; init; }

        public RespPromotionState PromotionState { get; init; }

        public long? ReplicationOffset => IsPrimary
            ? MasterReplicationOffset
            : ReplicaReplicationOffset ?? MasterReplicationOffset;

        public RespNodeEndpoint PrimaryEndpoint =>
            !string.IsNullOrWhiteSpace(PrimaryHost) && PrimaryPort is >= 1 and <= 65535
                ? new RespNodeEndpoint(PrimaryHost, PrimaryPort.Value)
                : null;
    }
}
