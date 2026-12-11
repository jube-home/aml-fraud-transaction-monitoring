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

namespace Jube.Dto.ExhaustiveInstanceDataset
{
    [MessagePackObject]
    public class ExhaustiveInstanceDatasetUploadErrorDto
    {
        [Description("A stable code for the kind of validation failure, for example TooLarge or EmptyHeader.")]
        [Key(0)]
        public string? Code { get; set; }

        [Description("A sentence saying what was wrong with the content.")]
        [Key(1)]
        public string? Message { get; set; }

        [Description("The data row the failure was found in, when it belongs to one.")]
        [Key(2)]
        public long? Row { get; set; }

        [Description("The column the failure was found in, when it belongs to one.")]
        [Key(3)]
        public int? Column { get; set; }

        [Description("The line of the content the failure was found on, when it belongs to one.")]
        [Key(4)]
        public long? Line { get; set; }
    }
}
