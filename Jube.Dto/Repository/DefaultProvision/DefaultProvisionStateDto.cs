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
        "Whether the tenant has been given the default content of one area, who gave it and when, and what a reset would do: how many defaults are still as shipped, how many a person has changed and how many are missing.")]
    [MessagePackObject]
    public class DefaultProvisionStateDto
    {
        [Description("The area of default content: 1 Visualisation, 2 Process, 3 Role, 4 Working calendar.")]
        [Key(0)]
        public int AreaId { get; set; }

        [Description(
            "True once the defaults of the area have been copied into the tenant. A provisioned tenant can only reset.")]
        [Key(1)]
        public bool Provisioned { get; set; }

        [Description("When the defaults were first copied into the tenant, in UTC. Null when not provisioned.")]
        [Key(2)]
        public DateTime? ProvisionedDate { get; set; }

        [Description("The user who provisioned the area. Null when not provisioned.")]
        [Key(3)]
        public string? ProvisionedUser { get; set; }

        [Description("When the defaults were last reset, in UTC. Null until the first reset.")]
        [Key(4)]
        public DateTime? ResetDate { get; set; }

        [Description("The user who last reset the defaults. Null until the first reset.")]
        [Key(5)]
        public string? ResetUser { get; set; }

        [Description("How many defaults the platform ships for the area.")]
        [Key(6)]
        public int TemplateCount { get; set; }

        [Description("How many of the tenant's defaults are still exactly as provisioned. A reset replaces these.")]
        [Key(7)]
        public int PristineCount { get; set; }

        [Description(
            "How many of the tenant's defaults a person has changed. A reset keeps each as the tenant's own renamed copy and adds a fresh default beside it, so nothing the person changed is lost.")]
        [Key(8)]
        public int EditedCount { get; set; }

        [Description(
            "How many defaults the tenant no longer has, because they were deleted or never provisioned. A reset brings them back.")]
        [Key(9)]
        public int MissingCount { get; set; }
    }
}