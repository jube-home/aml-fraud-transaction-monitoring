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
        "The risk rating of an entity key (for example an account or customer id), as supplied by the institution or set by hand. Append only: each change is a new version and the highest version is the current rating, so the rating history is the table itself.")]
    [PrimaryKeyConstraint("PK_EntityRiskRating")]
    [TableIndex("IX_EntityRiskRating_ReviewByDate", ["ReviewByDate"], Predicate = "\"ReviewByDate\" IS NOT NULL")]
    [TableIndex("IX_EntityRiskRating_Version", ["TenantRegistryId", "KeyName", "KeyValue", "Version"], Unique = true)]
    public class EntityRiskRating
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
        [ColumnComment("The tenant the rating belongs to.")]
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(128)")]
        [NotNull]
        [ColumnComment("The name of the key field the rating is about, for example Account.")]
        [Key(2)]
        public string KeyName { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(256)")]
        [NotNull]
        [ColumnComment(
            "The value of the key exactly as it is stored against transactions and cases, so ciphertext for an encrypted key.")]
        [Key(3)]
        public string KeyValue { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("Starts at 1 and rises by one with each change; the highest version is current.")]
        [Key(4)]
        public int Version { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (EntityRiskTier): 1 Low, 2 Medium, 3 High.")]
        [Key(5)]
        public short TierId { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("Optional numeric score the institution supplied alongside the tier.")]
        [Key(6)]
        public double? Score { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (EntityRiskSource): 1 Imported from the institution, 2 Set by hand.")]
        [Key(7)]
        public short SourceId { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("Why the rating was set; required when set by hand.")]
        [Key(8)]
        public string Reason { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the rating is next due a review; a rating past this date is reported as due.")]
        [Key(9)]
        public DateTime? ReviewByDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [NotNull]
        [Key(10)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(11)]
        public DateTime CreatedDate { get; set; }
    }
}