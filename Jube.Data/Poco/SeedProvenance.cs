/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using Jube.Data.Schema;
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The record of what each seed did on this database, written by the seed itself in the same transaction. A seed is a migration or a boot-time seeder that places demonstration content on the example model, or on the demonstration copy of it when a person has changed the example model. One row per row a seed inserted or owns, holding the content it left so a later seed can tell whether a person has changed it since; and one row per seed (table name SeedUnit) saying where that seed went. A superseded row is logically deleted, never removed. This is bookkeeping about configuration and holds no data about a data subject.")]
    [PrimaryKeyConstraint("PK_SeedProvenance")]
    [TableIndex("IX_SeedProvenance_SeedKey", ["SeedKey"])]
    [TableIndex("UX_SeedProvenance_TableName_RowGuid", ["TableName", "RowGuid"], Unique = true,
        Predicate = "\"Deleted\" = 0")]
    public class SeedProvenance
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
        [ColumnComment(
            "The tenant the seed resolved: the tenant of the live example model, else the landlord tenant, else the lowest live tenant. Null when no tenant was live.")]
        [Key(1)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment(
            "Which seed wrote the row: jube-seed:Seed:<migration or seeder name>, or one of jube-seed:Baseline (rows of the example model as first shipped), jube-seed:DemonstrationCopy (rows of the demonstration copy) and jube-seed:Target (the one decision for this database).")]
        [Key(2)]
        public string SeedKey { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("The table of the row this record describes, or SeedUnit for the one row per seed.")]
        [Key(3)]
        public string TableName { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The Guid of the row this record describes. For a SeedUnit row, the md5 of the seed key as a Guid.")]
        [Key(4)]
        public Guid? RowGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [ColumnComment(
            "md5 of the Content text. Equal to the hash of the row's meaningful columns when the row is still as the seed left it.")]
        [Key(5)]
        public string ContentHash { get; set; }

        [Column(Order = 7)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "The row's meaningful columns as the seed left them: everything except ids, Guids, tenant, version, deleted and audit columns, and the engine counters. A row is still as seeded when every column recorded here and still present holds the recorded value.")]
        [DataType(DataType.BinaryJson)]
        [Key(6)]
        public string Content { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Where the seed went: 1 the example model (or, for a seed that hangs off the tenant, the resolved tenant), 2 the demonstration copy, which is used when a person has changed the example model, 3 not applied, in which case Reason says why.")]
        [Key(7)]
        public short TargetId { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(1000)")]
        [Nullable]
        [ColumnComment("Why the target is 2 or 3, in words. Empty when the seed went to the example model.")]
        [Key(8)]
        public string Reason { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the seed recorded the row.")]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Always Administrator: seeds run as the platform.")]
        [Key(10)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When a seed last refreshed the recorded content.")]
        [Key(11)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Always Administrator: seeds run as the platform.")]
        [Key(12)]
        public string UpdatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "1 when the record has been superseded. Rows are never removed because the application role has no DELETE.")]
        [Key(13)]
        public byte Deleted { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the record was superseded.")]
        [Key(14)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Who superseded the record.")]
        [Key(15)]
        public string DeletedUser { get; set; }
    }
}