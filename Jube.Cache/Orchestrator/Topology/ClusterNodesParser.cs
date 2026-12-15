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
    public static class ClusterNodesParser
    {
        private const int FixedFieldCount = 8;

        public static IReadOnlyList<RespKnownNode> Parse(string reply)
        {
            var nodes = new List<RespKnownNode>();

            if (string.IsNullOrWhiteSpace(reply))
            {
                return nodes;
            }

            foreach (var line in reply.Split('\n',
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (TryParseLine(line, out var node))
                {
                    nodes.Add(node);
                }
            }

            return nodes;
        }

        private static bool TryParseLine(string line, out RespKnownNode node)
        {
            node = null;
            var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (fields.Length < FixedFieldCount
                || !fields[1].Contains(':')
                || !IsNumber(fields[4])
                || !IsNumber(fields[5])
                || !long.TryParse(fields[6], NumberStyles.None, CultureInfo.InvariantCulture, out var generation)
                || fields[7] is not ("connected" or "disconnected"))
            {
                return false;
            }

            var address = fields[1].Split(',');
            var busSeparator = address[0].IndexOf('@');
            var flags = fields[2].Split(',');

            var endpoint = RespNodeEndpoint.TryParse(
                busSeparator < 0 ? address[0] : address[0][..busSeparator], out var parsed)
                ? parsed
                : null;

            node = new RespKnownNode
            {
                NodeKey = fields[0],
                Endpoint = endpoint,
                Hostname = address.Length > 1 && address[1].Length > 0 ? address[1] : null,
                IsSelf = flags.Contains("myself"),
                IsPrimary = flags.Contains("master"),
                OwnsData = fields.Skip(FixedFieldCount).Any(IsOwnedSlotRange),
                PrimaryNodeKey = fields[3] == "-" ? null : fields[3],
                Generation = generation,
                Connected = fields[7] == "connected"
            };

            return true;
        }

        private static bool IsNumber(string value)
        {
            return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out _);
        }

        private static bool IsOwnedSlotRange(string field)
        {
            return field.Split('-').All(IsNumber);
        }
    }
}