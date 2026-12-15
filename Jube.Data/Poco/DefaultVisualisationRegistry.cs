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
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "A template of a dashboard the platform ships: the product copy of a VisualisationRegistry that is copied into a tenant when its administrator provisions the default dashboards. Global, so it holds no tenant, and written only when the database is migrated. Its parameters, datasources and series are in the three tables that follow. A copy into a tenant carries the Guid of its template in VisualisationRegistry.DefaultTemplateGuid.")]
    [PrimaryKeyConstraint("PK_DefaultVisualisationRegistry")]
    [TableIndex("UX_DefaultVisualisationRegistry_Guid", ["Guid"], Unique = true)]
    [TableIndex("UX_DefaultVisualisationRegistry_Key", ["Key"], Unique = true)]
    public class DefaultVisualisationRegistry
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
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The stable identity of the template, the same on every install: the md5 of the template table name and Key as a Guid, written as a literal in the seed.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment(
            "A readable dotted path that never changes, such as Cases.Registers. The stem of the localisation resource keys Key.Name and Key.Description.")]
        [Key(2)]
        public string Key { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The English name the copy takes in a tenant when no localised name applies. Unique among the live dashboards of a tenant, so a copy whose name is already taken is suffixed (default).")]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The English description the copy takes. Up to 500 characters.")]
        [Key(4)]
        public string Description { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("Where the copy is shown: 1 Directory, 2 Case. See VisualisationRegistry.ContextKindId.")]
        [Key(5)]
        public short ContextKindId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The number of columns of the dashboard grid of the copy.")]
        [Key(6)]
        public int Columns { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The width of one grid column of the copy.")]
        [Key(7)]
        public int ColumnWidth { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The height of one grid row of the copy.")]
        [Key(8)]
        public int RowHeight { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The order the templates are listed and copied in, ascending.")]
        [Key(9)]
        public int SortOrder { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the template row was written by the migration.")]
        [Key(10)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("Always Administrator: templates are product data.")]
        [Key(11)]
        public string CreatedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.")]
        [Key(12)]
        public byte Deleted { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the template was withdrawn, in UTC.")]
        [Key(13)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Who withdrew the template.")]
        [Key(14)]
        public string DeletedUser { get; set; }
    }
}