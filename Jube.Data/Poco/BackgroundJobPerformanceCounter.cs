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
    public class BackgroundJobPerformanceCounter
    {
        [Column]
        [PrimaryKey]
        [Identity]
        [Key(0)]
        public int Id { get; set; }

        [Column] [Nullable] [Key(1)] public string Instance { get; set; }
        [Column] [Nullable] [Key(2)] public string Job { get; set; }
        [Column] [Nullable] [Key(3)] public DateTime? CreatedDate { get; set; }
        [Column] [Nullable] [Key(4)] public int? Alive { get; set; }
        [Column] [Nullable] [Key(5)] public int? Workers { get; set; }
        [Column] [Nullable] [Key(6)] public long? Runs { get; set; }
        [Column] [Nullable] [Key(7)] public long? Failures { get; set; }
        [Column] [Nullable] [Key(8)] public long? Skipped { get; set; }
        [Column] [Nullable] [Key(9)] public long? Items { get; set; }
        [Column] [Nullable] [Key(10)] public long? TotalMilliseconds { get; set; }
        [Column] [Nullable] [Key(11)] public long? MaximumMilliseconds { get; set; }
        [Column] [Nullable] [Key(12)] public long? RunningMilliseconds { get; set; }
        [Column] [Nullable] [Key(13)] public int? ConsecutiveFailures { get; set; }
        [Column] [Nullable] [Key(14)] public DateTime? LastStartedDate { get; set; }
        [Column] [Nullable] [Key(15)] public DateTime? LastCompletedDate { get; set; }
        [Column] [Nullable] [Key(16)] public DateTime? LastFailedDate { get; set; }
        [Column] [Nullable] [Key(17)] public string LastError { get; set; }
    }
}
