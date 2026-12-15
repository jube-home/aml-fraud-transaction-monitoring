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
        "One element lifted out of the case payload for display in this workflow's case list and case page, with the conditional formatting rules that colour it.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowXPath")]
    [ForeignKeyConstraint("FK_CaseWorkflowXPath_CaseWorkflowId_CaseWorkflow_Id", ["CaseWorkflowId"], "CaseWorkflow",
        ["Id"])]
    [ForeignKeyConstraint("FK_CaseWorkflowXPath_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_CaseWorkflowXPath_CaseWorkflowId_Deleted", ["CaseWorkflowId", "Deleted"])]
    [TableIndex("IX_CaseWorkflowXPath_Guid", ["Guid"])]
    [TableIndex("IX_CaseWorkflowXPath_ImportId", ["ImportId"])]
    public class CaseWorkflowXPath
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
        [Key(1)]
        public int? CaseWorkflowId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Deprecated: the free text JSON path the extraction used before SourceKindId and SourceGuid named the field. Migrated by name, never read; rows whose XPath matched no field were deactivated.")]
        [Key(3)]
        public string XPath { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(4)]
        public byte? Active { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(5)]
        public byte? Locked { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string UpdatedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(10)]
        public byte? Deleted { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string DeletedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? InheritedId { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? Version { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(15)]
        public byte? ConditionalRegularExpressionFormatting { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string ConditionalFormatForeColor { get; set; }

        [Column(Order = 18)]
        [ColumnType("text")]
        [Nullable]
        [Key(17)]
        public string ConditionalFormatBackColor { get; set; }

        [Column(Order = 19)]
        [ColumnType("text")]
        [Nullable]
        [Key(18)]
        public string RegularExpression { get; set; }

        [Column(Order = 20)]
        [ColumnType("text")]
        [Nullable]
        [Key(19)]
        public byte? ForeRowColorScope { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [Key(20)]
        public byte? BackRowColorScope { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Deprecated: drill is no longer a flag. An extraction can be drilled exactly when its source field is flagged Archive Key.")]
        [Key(21)]
        public byte? Drill { get; set; }

        [Column(Order = 23)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public string BoldLineFormatForeColor { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [Key(23)]
        public string BoldLineFormatBackColor { get; set; }

        [Column(Order = 25)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(24)]
        public byte? BoldLineMatched { get; set; }

        [Association(ThisKey = "CaseWorkflowId", OtherKey = "Id", CanBeNull = true)]
        [Key(25)]
        public CaseWorkflow CaseWorkflow { get; set; }

        [Column(Order = 26)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(26)]
        public Guid Guid { get; set; }

        [Column(Order = 27)]
        [ColumnType("integer")]
        [Nullable]
        [Key(27)]
        public int? ImportId { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "CaseWorkflowXPathGuid", CanBeNull = false)]
        [Key(28)]
        public CaseWorkflowXPathRole CaseWorkflowXPathRole { get; set; }

        [Column(Order = 28)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "What kind of field this is to the Case Key Journal analytics and to network mapping. 0 Inferred from sampled values, 1 Measure (a number that is compared with its own history, such as an amount), 2 Category (a small set of values such as a channel), 3 Counterparty (the other party to a transaction), 4 Identifier (a key that links transactions, such as a device), 5 Time, 6 Geography. Anything other than 0 overrides the inference.")]
        [Key(29)]
        public byte RoleId { get; set; }

        [Column(Order = 29)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "When 1 the field splits the tenant peer distributions of the Case Key Journal, so that a value is compared with peers in the same segment, such as the customer tier. Null or 0 compares with all peers of the workflow.")]
        [Key(30)]
        public byte Segment { get; set; }

        [Column(Order = 30)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "The kind of model entity the extraction reads, by the EntityApprovalKind numbering: 1 the model (entry key or a model fact), 4 dictionary, 6 request XPath, 7 inline script property, 8 inline function, 10 sanction, 11 abstraction rule, 12 abstraction calculation, 13 TTL counter, 14 HTTP adaptation, 15 exhaustive adaptation, 16 activation rule, 17 tag, 20 graph member, 21 IP intelligence member, 100 threshold breach. With SourceGuid it replaces the free text XPath: the JSON path, the archive key and the data type all derive from the entity.")]
        [Key(31)]
        public byte? SourceKindId { get; set; }

        [Column(Order = 31)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The Guid of the model entity the extraction reads (the model Guid for the entry key). The extraction is drillable exactly when that entity is flagged Archive Key.")]
        [Key(32)]
        public Guid? SourceGuid { get; set; }

        [Column(Order = 35)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Case Workflow X Path is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(33)]
        public string Description { get; set; }

        [Column(Order = 32)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Which value of the source is read. 0 the value itself; for an activation rule 1 visible, 2 forced, 3 shadow; for an HTTP adaptation 4 error, 5 label; for the model itself 10 model name, 11 response elevation value, 12 response elevation name, 13 response elevation outcome, 14 prevailing activation rule, 15 activation rule count, 18 reference date, 19 created date.")]
        [Key(34)]
        public byte SourceMemberId { get; set; }

        [Column(Order = 33)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How the extraction composes its value. 0 a single source field named by SourceGuid and SourceMemberId, 1 the first of the inputs that is present, 2 the present inputs joined as text, 3 a calculation of one input through steps, 4 the label of the first case whose condition holds, 5 the number of inputs present, 6 a list of the inputs present. A composed extraction is never drillable.")]
        [Key(35)]
        public byte CompositionKindId { get; set; }

        [Column(Order = 34)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [ColumnComment(
            "The composition of a composed extraction as JSON with the keys inputs, steps, cases, otherwise and separator, naming fields by their catalogue id such as Payload.AccountId. NULL for a single source field.")]
        [Key(36)]
        public string Composition { get; set; }
    }
}