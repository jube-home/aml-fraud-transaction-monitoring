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
    public class CaseAgentReplayResult
    {
        [Column] [PrimaryKey] [Identity] [Key(0)] public long Id { get; set; }
        [Column] [Key(1)] public Guid ReplayGuid { get; set; }
        [Column] [Key(2)] public int CaseId { get; set; }
        [Column] [Key(3)] public short HumanOutcomeId { get; set; }
        [Column] [Nullable] [Key(4)] public short? RecommendedOutcomeId { get; set; }
        [Column] [Key(5)] public DateTime AsOfDate { get; set; }
        [Column] [Nullable] [Key(6)] public string Rationale { get; set; }
        [Column] [Nullable] [Key(7)] public string Evidence { get; set; }
        [Column] [Nullable] [Key(8)] public short? DispositionId { get; set; }
        [Column] [Nullable] [Key(9)] public string DispositionUser { get; set; }
        [Column] [Nullable] [Key(10)] public DateTime? DispositionDate { get; set; }
    }
}
