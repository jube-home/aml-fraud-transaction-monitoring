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
using Jube.Dto.Validation;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.EntityRiskRating
{
    [Description("What happened to each rating in an import, in the order given.")]
    [MessagePackObject]
    public class EntityRiskRatingImportResultDto
    {
        [Description("How many were written as a new version.")]
        [Key(0)]
        public int Written { get; set; }

        [Description("How many were already the current rating and so unchanged.")]
        [Key(1)]
        public int Unchanged { get; set; }

        [Description("Why each refused rating was refused: its position in the batch (from 0) and a plain message.")]
        [Key(2)]
        public List<ValidationErrorDto> Errors { get; set; } = [];
    }
}
