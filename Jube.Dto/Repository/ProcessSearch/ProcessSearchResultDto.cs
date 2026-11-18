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

namespace Jube.Dto.Repository.ProcessSearch
{
    [MessagePackObject]
    public class ProcessSearchResultDto
    {
        [Description("One page of instances. Read-only.")]
        [Key(0)]
        public List<ProcessSearchRowDto> Rows { get; set; } = [];

        [Description("How many instances match every filter. Read-only.")]
        [Key(1)]
        public int Total { get; set; }

        [Description("Pass as cursor to get the next page; null on the last page. Read-only.")]
        [Key(2)]
        public string? NextCursor { get; set; }

        [Description("Counts by state, ignoring the state filter. Read-only.")]
        [Key(3)]
        public List<ProcessSearchFacetDto> ByState { get; set; } = [];

        [Description("Counts by process. Read-only.")]
        [Key(4)]
        public List<ProcessSearchFacetDto> ByDefinition { get; set; } = [];

        [Description("Counts by step name. Read-only.")]
        [Key(5)]
        public List<ProcessSearchFacetDto> ByStep { get; set; } = [];
    }
}
