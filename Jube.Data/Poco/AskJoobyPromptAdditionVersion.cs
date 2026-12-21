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
        "The append only history of every change made to a prompt addition: one row per save, retirement, deletion and revert, holding the whole addition as it stood after the change, with who made it, when, and the optional note they gave. A revert writes a new row that points at the version it restored. The (addition, version) pair is unique, which is what stops two administrators saving over each other silently.")]
    [PrimaryKeyConstraint("PK_AskJoobyPromptAdditionVersion")]
    [ForeignKeyConstraint("FK_AskJoobyPromptAdditionVersion_AskJoobyPromptAdditionId_AskJo",
        ["AskJoobyPromptAdditionId"], "AskJoobyPromptAddition", ["Id"])]
    [ForeignKeyConstraint("FK_AskJoobyPromptAdditionVersion_TenantRegistryId_TenantRegistr", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_AskJoobyPromptAdditionVersion_AskJoobyPromptAdditionId_Versi",
        ["AskJoobyPromptAdditionId", "Version DESC"])]
    [TableIndex("IX_AskJoobyPromptAdditionVersion_TenantRegistryId", ["TenantRegistryId"])]
    [TableIndex("UX_AskJoobyPromptAdditionVersion_Guid_Version", ["Guid", "Version"], Unique = true)]
    public class AskJoobyPromptAdditionVersion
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
        [ColumnComment("The live addition row this change was made to.")]
        [Key(1)]
        public int? AskJoobyPromptAdditionId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The identifier of the addition, repeated here so the history of one addition can be read without the live row.")]
        [Key(2)]
        public Guid Guid { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant whose agents are given this addition. An addition never applies to another tenant.")]
        [Key(3)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment(
            "Where the addition is rendered: All for every agent, the system name of one agent such as case-analyst for that agent only, Narrative for the case narrative the platform writes, or Triage for the case triage recommendation. A scope the platform does not know is refused when saving.")]
        [Key(4)]
        public string Scope { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(2000)")]
        [Nullable]
        [ColumnComment("The guidance as it stood after this change.")]
        [Key(5)]
        public string Body { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The Description the addition carried after this change.")]
        [Key(6)]
        public string Description { get; set; }

        [Column(Order = 8)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [ColumnComment("Whether the addition was in force after this change.")]
        [Key(7)]
        public bool Active { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The number of the latest change made to this addition, counting every save, retirement and revert.")]
        [Key(8)]
        public int Version { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "1 save of a new or changed addition, 2 retirement or deletion, 3 revert to the content of an earlier version.")]
        [Key(9)]
        public short ActionId { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("For a revert, the version number whose content was restored. Null for any other action.")]
        [Key(10)]
        public int? RevertedFromVersion { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The reason the administrator gave for the change, up to 500 characters. Optional.")]
        [Key(11)]
        public string ChangeNote { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(13)]
        public string CreatedUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 always for a history row. The column exists for conformity with the rest of the schema; history is never deleted.")]
        [Key(14)]
        public byte Deleted { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the addition was deleted, in UTC.")]
        [Key(15)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who deleted the addition.")]
        [Key(16)]
        public string DeletedUser { get; set; }
    }
}