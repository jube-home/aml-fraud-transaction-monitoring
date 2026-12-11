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
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.PreservationPackage
{
    [Description("A package held for a background job.")]
    [MessagePackObject]
    public class PreservationPackageDto
    {
        [Description("The identity of the package.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("Whether the package was uploaded or produced by an export.")]
        [Key(1)]
        public PreservationPackageSource PreservationPackageSourceId { get; set; }

        [Description("Whether the package is receiving, complete or emptied.")]
        [Key(2)]
        public PreservationPackageStatus StatusId { get; set; }

        [Description("The name of the package file.")]
        [Key(3)]
        public string? FileName { get; set; }

        [Description("The size of the whole package in bytes.")]
        [Key(4)]
        public long SizeBytes { get; set; }

        [Description("The bytes stored so far.")]
        [Key(5)]
        public long ReceivedBytes { get; set; }

        [Description("The size of every piece but the last.")]
        [Key(6)]
        public int ChunkBytes { get; set; }

        [Description("How many pieces the package is made of.")]
        [Key(7)]
        public int ChunkCount { get; set; }

        [Description("How many pieces are stored, which is the next sequence expected.")]
        [Key(8)]
        public int ReceivedChunks { get; set; }

        [Description("When the content is emptied.")]
        [Key(9)]
        public DateTime ExpiryDate { get; set; }
    }
}
