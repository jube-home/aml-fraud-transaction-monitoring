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
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    public class ArchiveKey
    {
        [Column]
        [Identity]
        [Key(0)]
        [PrimaryKey]
        public long Id { get; set; }

        [Column] [Nullable] [Key(1)] public byte? ProcessingTypeId { get; set; }
        [Column] [Nullable] [Key(2)] public string Key { get; set; }
        [Column] [Nullable] [Key(3)] public string KeyValueString { get; set; }
        [Column] [Nullable] [Key(4)] public int? KeyValueInteger { get; set; }
        [Column] [Nullable] [Key(5)] public double? KeyValueFloat { get; set; }
        [Column] [Nullable] [Key(6)] public byte? KeyValueBoolean { get; set; }
        [Column] [Nullable] [Key(7)] public DateTime? KeyValueDate { get; set; }
        [Column] [Nullable] [Key(8)] public long? KeyValueLong { get; set; }
        [Column] [Nullable] [Key(9)] public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }
        [Column] [Nullable] [Key(10)] public int? Version { get; set; }
        [Column] [Nullable] [Key(11)] public int? EntityAnalysisModelsReprocessingRuleInstanceId { get; set; }
        [Column] [NotNull] [Key(12)] public byte Deleted { get; set; }
        [Column] [Nullable] [Key(13)] public DateTime? DeletedDate { get; set; }
        [Column] [Nullable] [Key(14)] public string DeletedUser { get; set; }
    }
}