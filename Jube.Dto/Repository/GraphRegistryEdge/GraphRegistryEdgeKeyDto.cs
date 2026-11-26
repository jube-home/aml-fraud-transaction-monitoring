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

namespace Jube.Dto.Repository.GraphRegistryEdge
{
    [MessagePackObject]
    public class GraphRegistryEdgeKeyDto
    {
        [Description("The report key name as written to Archive Key, such as AccountId.")]
        [Key(0)]
        public string? Key { get; set; }

        [Description("The key followed by the models it is flagged Archive Key on, for the lookup list.")]
        [Key(1)]
        public string? Label { get; set; }

        [Description("Names of the active models on which the key is flagged Archive Key.")]
        [Key(2)]
        public List<string> Models { get; set; } = [];

        [Description("Names of the active models on which the key exists but is not flagged Archive Key, so " +
                     "transactions of those models will not feed the graph through it.")]
        [Key(3)]
        public List<string> UnflaggedModels { get; set; } = [];
    }
}
