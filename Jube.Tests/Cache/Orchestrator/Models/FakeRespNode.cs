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

using System.Collections.Generic;
using Jube.Cache.Orchestrator.Models;

namespace Jube.Test.Cache.Orchestrator.Models
{
    public sealed class FakeRespNode
    {
        public required RespNodeEndpoint Endpoint { get; init; }
        public required string Key { get; init; }
        public bool Killed { get; set; }
        public bool Frozen { get; set; }
        public bool IsPrimary { get; set; } = true;
        public bool Owns { get; set; }
        public string? PrimaryKey { get; set; }
        public long Generation { get; set; }
        public long Offset { get; set; }
        public RespPromotionState PromotionState { get; set; }
        public HashSet<string> Known { get; } = [];
    }
}
