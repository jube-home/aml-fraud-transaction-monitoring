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
        "One server-side validation rule for one field of a CaseWorkflowForm, paired to the HTML element by FieldName. The rules run, in order of Id, when a form entry is submitted and only for fields the template shows for the submitted values. Joins CaseWorkflowForm by CaseWorkflowFormGuid on Guid rather than on Id so that a configuration export carries the rule with the form. A KindId of 9 holds SQL in Sql that must return exactly one row and one column that is boolean true to pass.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowFormValidator")]
    [TableIndex("IX_CaseWorkflowFormValidator_CaseWorkflowFormGuid_Deleted", ["CaseWorkflowFormGuid", "Deleted"])]
    public class CaseWorkflowFormValidator
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Guid of the Case Workflow Form whose submission the validator checks.")]
        [Key(2)]
        public Guid CaseWorkflowFormGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The name attribute of the form element the rule validates, matched ignoring case. A rule whose field is no longer in the template is ignored when the form is submitted.")]
        [Key(4)]
        public string FieldName { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "The kind of rule: 1 Required, the field must have a value; 2 Required When, the field must have a value when the field named in Argument1 equals Argument2; 3 Range, the value must be between the minimum in Argument1 and the maximum in Argument2 (numbers or ISO dates, either may be blank); 4 Length, the value must be between Argument1 and Argument2 characters (either may be blank); 5 Pattern, the value must match the regular expression in Argument1; 6 Compare, the value must stand in the relation in Argument1 (eq, ne, lt, le, gt, ge) to the field named in Argument2; 7 In List, the value must be in the model list named in Argument1; 8 In Dictionary, the value must be a key of the model dictionary named in Argument1; 9 SQL, the scalar in Sql must be boolean true.")]
        [Key(5)]
        public byte? KindId { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The first argument of the rule; its meaning depends on KindId.")]
        [Key(6)]
        public string Argument1 { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The second argument of the rule; its meaning depends on KindId.")]
        [Key(7)]
        public string Argument2 { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "For KindId 9, a single SELECT that returns one boolean. It may use the bound parameters @value, the value of the field, @CaseId, @CaseKeyValue and @ followed by the name of any other field of the form. It runs read only, against the tenant's own rows, with a short timeout; any failure counts as a failed validation.")]
        [Key(8)]
        public string Sql { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional text shown to the investigator when the rule fails, in place of the standard message for the kind.")]
        [Key(9)]
        public string Message { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(10)]
        public byte? Active { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string CreatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string UpdatedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(15)]
        public byte? Deleted { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string DeletedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(17)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(18)]
        public int? Version { get; set; }

        [Column(Order = 20)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(19)]
        public int? ImportId { get; set; }

        [Association(ThisKey = "CaseWorkflowFormGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(20)]
        public CaseWorkflowForm CaseWorkflowForm { get; set; }

        [NotColumn] [IgnoreMember] public int CaseWorkflowId { get; set; }

        [Column(Order = 21)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Case Workflow Form Validator is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(21)]
        public string Description { get; set; }
    }
}