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

using System;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "A sample of the Docker host as a whole: its version and capacity, how many containers are in each state, and how much disk the images, containers and volumes occupy.")]
    [PrimaryKeyConstraint("PK_DockerHostMetric")]
    [TableIndex("IX_DockerHostMetric_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_DockerHostMetric_Instance_Trgm", ["(lower(\"Instance\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_DockerHostMetric_OperatingSystem_Trgm", ["(lower(\"OperatingSystem\")) gin_trgm_ops"],
        Method = "gin")]
    public class DockerHostMetric
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [Nullable]
        [Key(1)]
        public int? ContainersTotal { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? ContainersRunning { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? ContainersPaused { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? ContainersStopped { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? ImagesCount { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? NCpu { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? MemTotalBytes { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(8)]
        public string DockerVersion { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(9)]
        public string ApiVersion { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(10)]
        public string KernelVersion { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(11)]
        public string OperatingSystem { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(12)]
        public string OsType { get; set; }

        [Column(Order = 14)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(13)]
        public string Architecture { get; set; }

        [Column(Order = 15)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(14)]
        public long? LayersSizeBytes { get; set; }

        [Column(Order = 16)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(15)]
        public long? ImagesSizeBytes { get; set; }

        [Column(Order = 17)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(16)]
        public long? ReclaimableImagesBytes { get; set; }

        [Column(Order = 18)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(17)]
        public long? ContainersDiskBytes { get; set; }

        [Column(Order = 19)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(18)]
        public long? VolumesSizeBytes { get; set; }

        [Column(Order = 20)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(19)]
        public long? BuildCacheSizeBytes { get; set; }

        [Column(Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(20)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 22)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(21)]
        public string Instance { get; set; }
    }
}