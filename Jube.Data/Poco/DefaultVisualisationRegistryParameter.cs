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
        "A parameter a template dashboard prompts for, copied into VisualisationRegistryParameter with the dashboard. Global, written only when the database is migrated.")]
    [PrimaryKeyConstraint("PK_DefaultVisualisationRegistryParameter")]
    [ForeignKeyConstraint("FK_DefaultVisualisationRegistryParameter_DefaultVisualisationRe",
        ["DefaultVisualisationRegistryId"], "DefaultVisualisationRegistry", ["Id"])]
    [TableIndex("IX_DefaultVisualisationRegistryParameter_RegistryId", ["DefaultVisualisationRegistryId"])]
    [TableIndex("UX_DefaultVisualisationRegistryParameter_Guid", ["Guid"], Unique = true)]
    [TableIndex("UX_DefaultVisualisationRegistryParameter_Key", ["Key"], Unique = true)]
    public class DefaultVisualisationRegistryParameter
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
        [ColumnComment("The stable identity of the template, the same on every install.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The template dashboard the parameter belongs to.")]
        [Key(2)]
        public int DefaultVisualisationRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment(
            "A readable dotted path that begins with the Key of the template dashboard, such as Cases.Registers.From.")]
        [Key(3)]
        public string Key { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The parameter name, which is the token the SQL of the datasources binds, such as From. Never localised, because translating it would break the SQL.")]
        [Key(4)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The English description of what the parameter is for. Up to 500 characters.")]
        [Key(5)]
        public string Description { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("The data type of the parameter. See VisualisationRegistryParameter.DataTypeId.")]
        [Key(6)]
        public short DataTypeId { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The value the parameter takes when the user supplies none. Null when it has none.")]
        [Key(7)]
        public string DefaultValue { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when the dashboard cannot run without a value, 0 when it can.")]
        [Key(8)]
        public short Required { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the template row was written by the migration.")]
        [Key(9)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("Always Administrator: templates are product data.")]
        [Key(10)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("0 while the template is shipped, 1 once it has been withdrawn.")]
        [Key(11)]
        public byte Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the template was withdrawn, in UTC.")]
        [Key(12)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Who withdrew the template.")]
        [Key(13)]
        public string DeletedUser { get; set; }
    }
}