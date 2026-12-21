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

namespace Jube.Dto.Query.EntityAnalysisModelTimeWindow
{
    [Description("A kind of window and the interval codes it allows.")]
    [MessagePackObject]
    public class EntityAnalysisModelTimeWindowKindDto
    {
        [Description("The window's kind.")]
        [Key(0)]
        public string Kind { get; set; } = string.Empty;

        [Description("The interval codes it allows.")]
        [Key(1)]
        public List<EntityAnalysisModelTimeWindowIntervalDto> Intervals { get; set; } = [];

        [Description("How the engine subtracts the interval for this kind.")]
        [Key(2)]
        public string Arithmetic { get; set; } = string.Empty;
    }
}