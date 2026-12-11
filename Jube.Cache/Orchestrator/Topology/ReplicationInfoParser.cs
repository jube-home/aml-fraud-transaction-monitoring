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

using System.Globalization;
using Jube.Cache.Orchestrator.Models;

namespace Jube.Cache.Orchestrator.Topology
{
    public static class ReplicationInfoParser
    {
        public static bool TryParse(string info, out RespReplicationInfo replication)
        {
            replication = null;
            var values = InfoReplyReader.Read(info);
            var role = values.GetValueOrDefault("role");
            var isPrimary = string.Equals(role, "master", StringComparison.OrdinalIgnoreCase);

            if (!isPrimary
                && !string.Equals(role, "slave", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(role, "replica", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            replication = new RespReplicationInfo
            {
                IsPrimary = isPrimary,
                ConnectedReplicas = (int)Math.Min(ReadNumber(values, "connected_slaves") ?? 0, int.MaxValue),
                MasterReplicationOffset = ReadNumber(values, "master_repl_offset"),
                ReplicaReplicationOffset = isPrimary ? null : ReadNumber(values, "slave_repl_offset"),
                PrimaryHost = isPrimary ? null : values.GetValueOrDefault("master_host"),
                PrimaryPort = isPrimary ? null : ReadPort(values, "master_port"),
                PrimaryLinkUp = isPrimary ? null : ReadLink(values.GetValueOrDefault("master_link_status")),
                PromotionState = ReadPromotionState(values.GetValueOrDefault("master_failover_state"),
                    values.GetValueOrDefault("last_failover_state"))
            };

            return true;
        }

        private static long? ReadNumber(IReadOnlyDictionary<string, string> values, string key)
        {
            return long.TryParse(values.GetValueOrDefault(key), NumberStyles.None, CultureInfo.InvariantCulture,
                out var number)
                ? number
                : null;
        }

        private static int? ReadPort(IReadOnlyDictionary<string, string> values, string key)
        {
            return ReadNumber(values, key) is { } number and >= 1 and <= 65535 ? (int)number : null;
        }

        private static bool? ReadLink(string status)
        {
            return status?.ToLowerInvariant() switch
            {
                "up" => true,
                "down" => false,
                _ => null
            };
        }

        private static RespPromotionState ReadPromotionState(string current, string last)
        {
            if (IsInProgress(current) || IsInProgress(last))
            {
                return RespPromotionState.InProgress;
            }

            return last?.ToLowerInvariant() switch
            {
                "failover-completed" => RespPromotionState.Completed,
                "failover-aborted" => RespPromotionState.Aborted,
                _ => RespPromotionState.None
            };
        }

        private static bool IsInProgress(string state)
        {
            return state?.ToLowerInvariant() is "begin-failover" or "issuing-pause-writes" or "waiting-for-sync"
                or "failover-in-progress" or "taking-over-as-primary";
        }
    }
}
