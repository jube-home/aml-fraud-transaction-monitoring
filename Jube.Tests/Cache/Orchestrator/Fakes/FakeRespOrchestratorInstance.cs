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

using Jube.Cache.Orchestrator;
using Jube.Cache.Orchestrator.Models;
using Jube.Test.Infrastructure;

namespace Jube.Test.Cache.Orchestrator.Fakes
{
    public sealed class FakeRespOrchestratorInstance
    {
        public required string Name { get; init; }
        public required FakeEtcdPartition Etcd { get; init; }
        public required TestLog Log { get; init; }
        public RespOrchestrator Orchestrator { get; set; } = null!;
        public RespOrchestratorSettings Settings { get; set; } = null!;
        public int Reconfigured { get; set; }
        public bool Crashed { get; set; }
    }
}
