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

namespace Jube.Dto.Repository.AskJoobyBenchmarkInstance
{
    [MessagePackObject]
    public class AskJoobyBenchmarkInstanceRecommendationCellDto
    {
        [Description("1 Main chat, 2 Validator, 3 Utility.")]
        [Key(0)]
        public int RoleId { get; set; }

        [Description("The memory tier.")]
        [Key(1)]
        public int MemoryTierId { get; set; }

        [Description("The smallest profile that clears the bar. Empty when none does.")]
        [Key(2)]
        public string? ProfileName { get; set; }

        [Description("0 None, 1 No baseline run to compare with, 2 No model in the tier clears the bar.")]
        [Key(3)]
        public int NoteId { get; set; }

        [Description("For the CPU only tier, the measured median ask duration in milliseconds.")]
        [Key(4)]
        public double? DurationP50Ms { get; set; }
    }
}