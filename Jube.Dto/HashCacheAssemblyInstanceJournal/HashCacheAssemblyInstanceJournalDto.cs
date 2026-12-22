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
using Jube.Dto.Forms;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.HashCacheAssemblyInstanceJournal
{
    [GridEndpoint("HashCacheAssemblyInstanceJournal", Title = "Hash cache assembly journal",
        DefaultSort = "createdDate")]
    [GridSearch(Label = "Instance contains")]
    [MessagePackObject]
    public sealed record HashCacheAssemblyInstanceJournalDto(
        [property: Key(0)]
        [property:
            Description(
                "Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        long Id,
        [property: Key(1)]
        [property:
            Description(
                "UTC timestamp this observation was written.")]
        [property: ListColumn(Order = 10, Title = "Created date")]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property:
            Description(
                "Hostname of the node whose hash cache assemblies these figures describe; empty if the instance row "
                + "is gone.")]
        [property: ListColumn(Order = 20, Title = "Instance")]
        string? Instance,
        [property: Key(3)]
        [property:
            Description(
                "Number of compiled hash-cache assemblies the node held at this observation.")]
        [property: ListColumn(Order = 30, Title = "Assemblies", Format = GridFormat.Integer)]
        long Count,
        [property: Key(4)]
        [property:
            Description(
                "Total size of those assemblies in bytes.")]
        [property: ListColumn(Order = 40, Title = "Size", Unit = "B", Format = GridFormat.Integer)]
        long Bytes);
}