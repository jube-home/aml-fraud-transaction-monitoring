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

using Jube.Cache.Orchestrator.Models;

namespace Jube.Cache.Orchestrator.Topology
{
    public static class ServerInfoParser
    {
        public static bool TryParse(string info, out RespServerInfo server)
        {
            var values = InfoReplyReader.Read(info);
            var parsed = new RespServerInfo
            {
                GarnetVersion = values.GetValueOrDefault("garnet_version"),
                RedisVersion = values.GetValueOrDefault("redis_version"),
                ServerName = values.GetValueOrDefault("server_name"),
                RedisMode = values.GetValueOrDefault("redis_mode")
            };

            server = string.IsNullOrEmpty(parsed.GarnetVersion) && string.IsNullOrEmpty(parsed.RedisVersion)
                ? null
                : parsed;

            return server != null;
        }
    }
}
