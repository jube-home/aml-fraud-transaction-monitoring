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
        "A piece of standing guidance a tenant has added to what Ask Jooby is told, in the tenant's own words. It is appended to a prompt and never replaces or relaxes anything the platform fixes in code: the scope and write safety rules, the guard, the validator and the shape of its verdict, routing, and the JSON a triage must return. Each row is scoped to every agent, to one agent, to the case narrative or to case triage, and is rendered in Id order. Retiring or deleting a row logically deletes nothing physically; a retired row is simply not rendered, and every save is kept in AskJoobyPromptAdditionVersion. A short hash of the rows in force is recorded on every run so a change in behaviour can be traced to a change in guidance.")]
    [PrimaryKeyConstraint("PK_AskJoobyPromptAddition")]
    [ForeignKeyConstraint("FK_AskJoobyPromptAddition_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_AskJoobyPromptAddition_TenantRegistryId_Scope", ["TenantRegistryId", "Scope"])]
    [TableIndex("UX_AskJoobyPromptAddition_Guid", ["Guid"], Unique = true)]
    public class AskJoobyPromptAddition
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
            "The stable external identifier of the addition, used by the application and by Ask Jooby tools instead of the Id.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant whose agents are given this addition. An addition never applies to another tenant.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment(
            "Where the addition is rendered: All for every agent, the system name of one agent such as case-analyst for that agent only, Narrative for the case narrative the platform writes, or Triage for the case triage recommendation. A scope the platform does not know is refused when saving.")]
        [Key(3)]
        public string Scope { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(2000)")]
        [NotNull]
        [ColumnComment(
            "The guidance itself, written as plain prompt text addressed to the model, up to 2000 characters. It is screened for prompt injection and secrets when saved.")]
        [Key(4)]
        public string Body { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this addition is for and why it was added, up to 500 characters. Shown to administrators and never sent to the model. NULL when the user has not entered one.")]
        [Key(5)]
        public string Description { get; set; }

        [Column(Order = 7)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [ColumnComment(
            "True while the addition is rendered into prompts; false once it has been retired but is kept for the record.")]
        [Key(6)]
        public bool Active { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The number of the latest change made to this addition, counting every save, retirement and revert.")]
        [Key(7)]
        public int Version { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(9)]
        public string CreatedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(11)]
        public string UpdatedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the addition exists, 1 once an administrator has deleted it. The application database role has no DELETE grant, so nothing in this table is ever removed physically.")]
        [Key(12)]
        public byte Deleted { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the addition was deleted, in UTC.")]
        [Key(13)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who deleted the addition.")]
        [Key(14)]
        public string DeletedUser { get; set; }
    }
}