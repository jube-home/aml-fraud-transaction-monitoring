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

namespace Jube.Dto.Options
{
    using System.ComponentModel;

    public enum FirstResponderFamily
    {
        [Description("Runtime")] Runtime = 1,
        [Description("Engine")] Engine = 2,
        [Description("Engine nodes")] EngineNodes = 3,
        [Description("Http")] Http = 4,
        [Description("Background jobs")] BackgroundJobs = 5,
        [Description("Queues")] Queues = 6,
        [Description("Postgres")] Postgres = 7,
        [Description("Resp")] Resp = 8,
        [Description("Proxy and network")] ProxyAndNetwork = 9,
        [Description("Etcd and Patroni")] EtcdAndPatroni = 10,
        [Description("Docker")] Docker = 11,

        [Description("Archiver and case creation")]
        ArchiverAndCaseCreation = 12,
        [Description("Logs")] Logs = 13,
        [Description("Security")] Security = 14,
        [Description("Process")] Process = 15,
        [Description("Ask Jooby")] AskJooby = 16,
        [Description("Baseline")] Baseline = 17
    }
}