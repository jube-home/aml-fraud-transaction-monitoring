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

namespace Jube.Dto.Repository.ProcessOffer
{
    [MessagePackObject]
    public class ProcessOfferDto
    {
        [Description("Jube's identifier for the offer. Read-only.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("The process key offered.")]
        [Key(1)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description(
            "The display name of the process, or null when the process is no longer in the catalogue. Read-only.")]
        [Key(2)]
        public string? DefinitionName { get; set; }

        [Description("The position in the list shown to people, lowest first.")]
        [Key(3)]
        public int SortOrder { get; set; }
    }
}