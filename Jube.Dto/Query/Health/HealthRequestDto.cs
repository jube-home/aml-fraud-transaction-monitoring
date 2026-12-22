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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.Health
{
    [MessagePackObject]
    public class HealthRequestDto
    {
        [Description("The length of the window in minutes, ending now, from 1 to 60. Omit for the node's default.")]
        [Key(0)]
        public int? WindowMinutes { get; set; }

        [Description(
            "Only the checks of these families, by number: 1 Runtime, 2 Engine, 3 Engine nodes, 4 Http, 5 Background jobs, 6 Queues, 7 Postgres, 8 Resp, 9 Proxy and network, 10 Etcd and Patroni, 11 Docker, 12 Archiver and case creation, 13 Logs, 14 Security, 15 Process, 16 Ask Jooby. Omit for every family.")]
        [Key(1)]
        public List<int>? Family { get; set; }
    }
}