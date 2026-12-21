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

namespace Jube.Dto.Repository.Erasure
{
    [Description("One archived transaction in a subject access export.")]
    [MessagePackObject]
    public class ErasureSubjectExportTransactionDto
    {
        [Description("The transaction's entry guid.")]
        [Key(0)]
        public Guid EntryGuid { get; set; }

        [Description("The model that processed it.")]
        [Key(1)]
        public int ModelId { get; set; }

        [Description("UTC. The reference date of the transaction.")]
        [Key(2)]
        public DateTime? ReferenceDate { get; set; }

        [Description("UTC. When it was archived.")]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Description("The archived record as JSON text: the payload and everything derived from it.")]
        [Key(4)]
        public string Json { get; set; } = string.Empty;
    }
}