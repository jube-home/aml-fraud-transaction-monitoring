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
        "One row per case and service level dimension that has been found in breach, so the breach is recorded and notified once however many sweeps see it.")]
    [PrimaryKeyConstraint("PK_CaseServiceLevelBreach")]
    [TableIndex("IX_CaseServiceLevelBreach_BreachedDate", ["BreachedDate"])]
    [TableIndex("IX_CaseServiceLevelBreach_CaseDimension", ["CaseId", "DimensionId"], Unique = true)]
    public class CaseServiceLevelBreach
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The case that breached, matching Case.Id.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (ServiceLevelDimension): 1 First view, 2 Ownership, 3 Resolution, 4 Status dwell.")]
        [Key(2)]
        public short DimensionId { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the sweep first found the breach (UTC).")]
        [Key(3)]
        public DateTime BreachedDate { get; set; }
    }
}