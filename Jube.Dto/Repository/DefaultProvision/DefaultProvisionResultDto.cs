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

namespace Jube.Dto.Repository.DefaultProvision
{
    [Description(
        "What provisioning or resetting the defaults of one area did: how many defaults were copied or replaced, which of the tenant's changed defaults were kept as their own, and which defaults took a different name because theirs was already in use.")]
    [MessagePackObject]
    public class DefaultProvisionResultDto
    {
        [Description("The area of default content: 1 Visualisation, 2 Process, 3 Role, 4 Working calendar.")]
        [Key(0)]
        public int AreaId { get; set; }

        [Description("How many defaults were copied into the tenant where it had none.")]
        [Key(1)]
        public int Copied { get; set; }

        [Description("How many unchanged defaults a reset replaced with a fresh copy.")]
        [Key(2)]
        public int Replaced { get; set; }

        [Description("How many changed defaults a reset kept as the tenant's own renamed copy.")]
        [Key(3)]
        public int Kept { get; set; }

        [Description("How many defaults were given a different name because theirs was already in use.")]
        [Key(4)]
        public int Renamed { get; set; }

        [Description("How many defaults were not applied.")]
        [Key(5)]
        public int Skipped { get; set; }

        [Description("The names of the changed defaults a reset kept, as they now read.")]
        [Key(6)]
        public List<string> KeptNames { get; set; } = [];

        [Description("The names the renamed defaults now carry.")]
        [Key(7)]
        public List<string> RenamedNames { get; set; } = [];

        [Description("The names of the defaults that were not applied.")]
        [Key(8)]
        public List<string> SkippedNames { get; set; } = [];
    }
}