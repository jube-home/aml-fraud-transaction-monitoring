/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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

namespace Jube.Dto.Repository.ProcessBacktest
{
    [MessagePackObject]
    public sealed record ProcessBacktestBranchDto(
        [property: Key(0)]
        [property: Description("Identifier of the arrow in the drawing.")]
        string FlowId,
        [property: Key(1)]
        [property: Description("Label of the arrow, or its identifier when it has none.")]
        string Name,
        [property: Key(2)]
        [property: Description("Identifier of the gateway the arrow leaves.")]
        string FromElementId,
        [property: Key(3)]
        [property: Description("Label of that gateway.")]
        string FromName,
        [property: Key(4)]
        [property: Description("How many of the sampled cases took the arrow.")]
        int Count);
}