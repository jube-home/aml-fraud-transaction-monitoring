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
    public class DynamicSqlPerformanceCounter
    {
        [Column]
        [PrimaryKey]
        [Identity]
        [Key(0)]
        public int Id { get; set; }

        [Column] [Nullable] [Key(1)] public string Instance { get; set; }
        [Column] [Nullable] [Key(2)] public string Consumer { get; set; }
        [Column] [Nullable] [Key(3)] public DateTime? CreatedDate { get; set; }
        [Column] [Nullable] [Key(4)] public long? Executions { get; set; }
        [Column] [Nullable] [Key(5)] public long? Failures { get; set; }
        [Column] [Nullable] [Key(6)] public long? Timeouts { get; set; }
        [Column] [Nullable] [Key(7)] public long? Cancellations { get; set; }
        [Column] [Nullable] [Key(8)] public long? RowLimitHits { get; set; }
        [Column] [Nullable] [Key(9)] public long? Rows { get; set; }
        [Column] [Nullable] [Key(10)] public long? TotalMilliseconds { get; set; }
        [Column] [Nullable] [Key(11)] public long? MaximumMilliseconds { get; set; }
    }
}
