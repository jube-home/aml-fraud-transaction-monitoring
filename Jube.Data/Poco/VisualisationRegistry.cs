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
using System.Collections.Generic;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment("A dashboard: the grid a set of datasources are laid out on, with its column count and cell sizing.")]
    [PrimaryKeyConstraint("PK_VisualisationRegistry")]
    [ForeignKeyConstraint("FK_VisualisationRegistry_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [ForeignKeyConstraint("FK_VisualisationRegistry_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_VisualisationRegistry_Guid", ["Guid"])]
    [TableIndex("IX_VisualisationRegistry_ImportId", ["ImportId"])]
    [TableIndex("UX_VisualisationRegistry_TenantRegistryId_Name", ["TenantRegistryId", "(lower(\"Name\"))"],
        Unique = true, Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    public class VisualisationRegistry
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
        [ColumnType("text")]
        [Nullable]
        [Key(1)]
        public string Name { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string CreatedUser { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(3)]
        public byte? Active { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(4)]
        public byte? Locked { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(7)]
        public byte? Deleted { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string DeletedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string UpdatedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? Columns { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? ColumnWidth { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? RowHeight { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(16)]
        public int? Version { get; set; }

        [Association(ThisKey = "TenantRegistryId", OtherKey = "Id", CanBeNull = true)]
        [Key(17)]
        public TenantRegistry TenantRegistry { get; set; }

        [Association(ThisKey = "Id", OtherKey = "VisualisationRegistryId", CanBeNull = true)]
        [Key(18)]
        public IEnumerable<VisualisationRegistryDatasource> VisualisationRegistryDatasource { get; set; }

        [Association(ThisKey = "Id", OtherKey = "VisualisationRegistryId", CanBeNull = true)]
        [Key(19)]
        public IEnumerable<VisualisationRegistryParameter> VisualisationRegistryParameter { get; set; }

        [Column(Order = 18)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(20)]
        public Guid Guid { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(21)]
        public int? ImportId { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnDefault("1")]
        [ColumnComment(
            "Where the visualisation is shown: 1 Directory, listed and recalled by the roles it is granted to, 2 Case, embedded as the dashboard of a Case. It replaces the former Show In Directory flag: a registry that was shown in the Directory is 1 and one that was not is 2. A registry shown in a Case receives the built-in SQL parameter @Id, the id of the Case, from which anything else is traced in the SQL.")]
        [Key(22)]
        public byte? ContextKindId { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "VisualisationRegistryGuid", CanBeNull = false)]
        [Key(25)]
        public VisualisationRegistryRole VisualisationRegistryRole { get; set; }

        [Column(Order = 21)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Visualisation Registry is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(26)]
        public string Description { get; set; }

        [Column(Order = 22)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The Guid of the DefaultVisualisationRegistry template this dashboard was copied from when the default dashboards were provisioned or reset. Non-null means the dashboard is a default of the platform; NULL means a person created it, or it is a default the person edited and a reset kept as their own. Never changed by editing the dashboard and never shown in the form.")]
        [Key(27)]
        public Guid? DefaultTemplateGuid { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [IgnoreMember]
        public byte? ShowInDirectory { get; set; }
    }
}