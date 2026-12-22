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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "A search saved by one user for the Cases page: the query-builder selection and filter they composed against one Case Workflow. It is private to its owner unless shared with a role, is never versioned or put through maker-checker (unlike a Case Workflow Filter, which an administrator defines for everyone), and holds only the builder JSON: the SQL is compiled again from it on every run, so it can never reach more cases than the user and the Case Workflow roles already allow.")]
    [PrimaryKeyConstraint("PK_CaseSearchFilter")]
    [ForeignKeyConstraint("FK_CaseSearchFilter_CaseWorkflowId_CaseWorkflow_Id", ["CaseWorkflowId"], "CaseWorkflow",
        ["Id"], OnDelete = ReferentialAction.Cascade)]
    [TableIndex("IX_CaseSearchFilter_CaseWorkflowId", ["CaseWorkflowId"])]
    [TableIndex("IX_CaseSearchFilter_CreatedUser", ["CreatedUser"])]
    [TableIndex("IX_CaseSearchFilter_Guid", ["Guid"], Unique = true)]
    [TableIndex("IX_CaseSearchFilter_Owner_Workflow_Name", ["CreatedUser", "CaseWorkflowId", "(lower(\"Name\"::text))"],
        Unique = true, Predicate = "\"Deleted\" = 0")]
    public class CaseSearchFilter
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the saved search.")]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("Public identifier of the saved search, used in the address and by the agent tools.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The Case Workflow the search is composed against; the search is removed with the workflow.")]
        [Key(2)]
        public int CaseWorkflowId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(256)")]
        [NotNull]
        [ColumnComment(
            "The owner's name for the search, unique for that owner within the Case Workflow ignoring case.")]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "The query-builder condition tree, as the Case Filter Builder emits it. The SQL is compiled from this on every run and is never stored.")]
        [DataType(DataType.BinaryJson)]
        [Key(4)]
        public string FilterJson { get; set; }

        [Column(Order = 6)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "The query-builder column selection and ordering, as the Case Filter Builder emits it. This is what lets a saved search work as a report.")]
        [DataType(DataType.BinaryJson)]
        [Key(5)]
        public string SelectJson { get; set; }

        [Column(Order = 7)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "When set, every user holding that role can also run the search; only the owner can change or delete it. Null means private to the owner.")]
        [Key(6)]
        public Guid? SharedRoleRegistryGuid { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The user that owns the saved search.")]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the saved search was created (UTC).")]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The user that last changed the saved search.")]
        [Key(9)]
        public string UpdatedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the saved search was last changed (UTC).")]
        [Key(10)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("Optimistic-concurrency version, raised by one on every change.")]
        [Key(11)]
        public int Version { get; set; }

        [Association(ThisKey = "CaseWorkflowId", OtherKey = "Id", CanBeNull = false)]
        [Key(12)]
        public CaseWorkflow CaseWorkflow { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(13)]
        public byte Deleted { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(14)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the row, or the user or process that swept it.")]
        [Key(15)]
        public string DeletedUser { get; set; }
    }
}