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

using System.ComponentModel;
using Jube.Dto.Forms;
using Jube.Dto.Interfaces;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.CaseWorkflowXPath
{
    [FormEndpoint("CaseWorkflowXPath")]
    [FormRoles]
    [FormKeys(Id = nameof(Id), Parent = nameof(CaseWorkflowId), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Extraction", Order = 20)]
    [FormGroup("Analytics", Order = 25)]
    [FormGroup("BoldLineMatching", Order = 30, Label = "Bold Line Matching")]
    [FormGroup("ConditionalFormatting", Order = 40, Label = "Conditional Formatting")]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class CaseWorkflowXPathDto : IUpdated, IActivatable, ILockable
    {
        [Description("Identifier of the Case Workflow this XPath extraction belongs to. Set from the parent " +
                     "Case Workflow context; not user-editable.")]
        [Key(0)]
        public int CaseWorkflowId { get; set; }

        [Description("Name of the extraction, shown as the column heading in the Case Key Journal grid. Stored as a " +
                     "token, because it is the key of the field in the journal rows and the word a case search uses " +
                     "in name:value: every character other than a letter, a digit or _ becomes _, so Merchant name " +
                     "is stored as Merchant_name. Unique within the case workflow.")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "e.g. Merchant_name", Token = true)]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(1)]
        public string? Name { get; set; }

        [Description(
            "Optional free-text description of what this Case Workflow X Path is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(27)]
        public string? Description { get; set; }

        [Description("Which value of the source is read: 0 the value itself; for an activation rule 1 visible, " +
                     "2 forced, 3 shadow; for an HTTP adaptation 4 error, 5 label; for the model 10 and above " +
                     "name a model fact. Use a Guid and member pair returned by CaseWorkflowXPathFields.")]
        [FormField(Group = "Extraction", Order = 11, Widget = "companion")]
        [Key(28)]
        public int SourceMemberId { get; set; }

        [Description("How the value is composed: 0 Single (the source field named by SourceGuid and SourceMemberId), " +
                     "1 First present (the first input that has a value), 2 Join (present inputs joined as text), " +
                     "3 Calculate (one input put through steps), 4 Cases (the label of the first case whose condition " +
                     "holds, else otherwise), 5 Count (how many inputs are present and not false), 6 List (the " +
                     "present inputs, a true flag by its name). Anything other than 0 ignores SourceGuid, is read " +
                     "from Composition and can never be drilled.")]
        [FormField(Group = "Extraction", Order = 12, Widget = "companion")]
        [Key(29)]
        public int CompositionKindId { get; set; }

        [Description("JSON describing a composed value when CompositionKindId is not 0; omit for a single source. " +
                     "Shape: {\"inputs\":[{\"id\":\"Payload.Amount\"}],\"steps\":[{\"operator\":\"divide\"," +
                     "\"value\":100}],\"cases\":[{\"when\":{\"condition\":\"AND\",\"rules\":[{\"id\":" +
                     "\"Payload.Amount\",\"operator\":\"greater\",\"value\":1000}]},\"label\":\"Large\"}]," +
                     "\"otherwise\":\"Small\",\"separator\":\" \"}. Ids are the Id values returned by " +
                     "CaseWorkflowXPathFields. Calculate takes exactly one input and at least one step; First present, " +
                     "Join, Count and List take 1 to 8 inputs; Cases takes 1 to 8 cases and no inputs. Only Calculate, " +
                     "First present and Join take steps (at most 8). A step has an operator and either value or field: " +
                     "number add, subtract, multiply, divide, percent_of, min_with, max_with (value or field), absolute, " +
                     "round (digits), clamp ([low,high]), from_minor_units (digits); text upper, lower, trim, left, " +
                     "right, keep_last (length), replace ([find,replacement]), length; date start_of_day, " +
                     "start_of_month, start_of_year, hour_of_day, day_of_week, days_between, hours_between (value or " +
                     "field). Case conditions are query builder JSON with operators equal, not_equal, in, is_null, " +
                     "is_not_null, less, less_or_equal, greater, greater_or_equal, between (numbers and dates), " +
                     "contains, begins_with, ends_with (text). A missing input makes Calculate empty and a condition " +
                     "false, and is skipped otherwise.")]
        [FormField(Group = "Extraction", Order = 13, Widget = "companion")]
        [Key(30)]
        public string? Composition { get; set; }

        [Description("The version 1 JSON path of an extraction whose source was not named when it was upgraded, " +
                     "such as payload.AccountId. The case and the journal read such an extraction by this path, " +
                     "and its Drill flag is kept, until a source field is chosen. Null for an extraction with a " +
                     "source or a composition. Read-only; a submitted value is ignored.")]
        [Key(31)]
        public string? LegacyXPath { get; set; }

        [Description("When true, the extraction participates in Case Key Journal presentation.")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [ListColumn(Order = 20, Title = "Active")]
        [Key(2)]
        public bool Active { get; set; }

        [Description("When true, this extraction is locked to read-only and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [Key(3)]
        public bool Locked { get; set; }

        [Description("The model field the extraction reads, chosen from the request XPaths, inline functions, " +
                     "abstraction rules, abstraction calculations, TTL counters, HTTP adaptations and activation " +
                     "rules of the workflow's model (the model itself stands for its entry key). The JSON path, " +
                     "the archive key and the data type all derive from it, and the extraction can be drilled " +
                     "exactly when the field is flagged Archive Key.")]
        [FormField(Group = "Extraction", Order = 10, Widget = "extractionSource", Span = 2)]
        [RequiredWhen(nameof(CompositionKindId), 0)]
        [Key(4)]
        public Guid? SourceGuid { get; set; }

        [Description("Present on the API contract for backward compatibility, but not backed by any column -- " +
                     "the legacy page never bound this field to a control, the server never persists a " +
                     "submitted value, and it always returns null.")]
        [Key(5)]
        public string? DisplayName { get; set; }

        [Description("The kind of model entity the source field is, by the EntityApprovalKind numbering: 1 entry " +
                     "key, 6 request XPath, 7 inline script property, 8 inline function, 11 abstraction rule, 12 abstraction calculation, " +
                     "13 TTL counter, 14 HTTP adaptation, 16 activation rule. Set by the server from the chosen " +
                     "field; read-only.")]
        [Key(6)]
        public int SourceKindId { get; set; }

        [Description("What kind of field this is to the Case Key Journal analytics and to network mapping: " +
                     "0 = Inferred from sampled values, 1 = Measure, 2 = Category, 3 = Counterparty, " +
                     "4 = Identifier, 5 = Time, 6 = Geography. Anything other than 0 overrides the inference.")]
        [FormField(Group = "Analytics", Order = 10, Widget = "select")]
        [Options(typeof(JournalFieldRole))]
        [Key(7)]
        public int RoleId { get; set; }

        [Description("When true the field splits the tenant peer distributions, so that a value is compared with " +
                     "peers in the same segment, such as a customer tier.")]
        [FormField(Group = "Analytics", Order = 20, Widget = "switch")]
        [Key(8)]
        public bool Segment { get; set; }

        [Description("When true, the extracted value for this row is compared to the same value in the case " +
                     "creation payload; on a match the row is rendered using the Bold Line colours.")]
        [FormField(Group = "BoldLineMatching", Order = 10, Widget = "switch")]
        [RequiredWhen(nameof(BoldLineMatched), true)]
        [Key(9)]
        public bool BoldLineMatched { get; set; }

        [Description("Text colour applied to the row when Bold Line Matched is true and the value matches. " +
                     "Required when Bold Line Matched is enabled.")]
        [FormField(Group = "BoldLineMatching", Order = 20, Widget = "colour")]
        [VisibleWhen(nameof(BoldLineMatched), true)]
        [RequiredWhen(nameof(BoldLineMatched), true)]
        [Key(10)]
        public string? BoldLineFormatForeColor { get; set; }

        [Description("Background colour applied to the row when Bold Line Matched is true and the value " +
                     "matches. Required when Bold Line Matched is enabled.")]
        [FormField(Group = "BoldLineMatching", Order = 30, Widget = "colour")]
        [VisibleWhen(nameof(BoldLineMatched), true)]
        [RequiredWhen(nameof(BoldLineMatched), true)]
        [Key(11)]
        public string? BoldLineFormatBackColor { get; set; }

        [Description("When true, the extracted value is additionally matched against a regular expression to " +
                     "drive per-row or per-cell conditional formatting.")]
        [FormField(Group = "ConditionalFormatting", Order = 10, Widget = "switch")]
        [Key(12)]
        public bool ConditionalRegularExpressionFormatting { get; set; }

        [Description("The regular expression evaluated against the extracted value. Required when Conditional " +
                     "Formatting is enabled.")]
        [FormField(Group = "ConditionalFormatting", Order = 20, Placeholder = "^HIGH.*")]
        [VisibleWhen(nameof(ConditionalRegularExpressionFormatting), true)]
        [RequiredWhen(nameof(ConditionalRegularExpressionFormatting), true)]
        [Key(13)]
        public string? RegularExpression { get; set; }

        [Description("Text colour applied on a Regular Expression match. Required when Conditional Formatting " +
                     "is enabled.")]
        [FormField(Group = "ConditionalFormatting", Order = 30, Widget = "colour")]
        [VisibleWhen(nameof(ConditionalRegularExpressionFormatting), true)]
        [RequiredWhen(nameof(ConditionalRegularExpressionFormatting), true)]
        [Key(14)]
        public string? ConditionalFormatForeColor { get; set; }

        [Description("When true, the fore colour on a Regular Expression match is applied to the whole row " +
                     "rather than just the matched cell. Required when Conditional Formatting is enabled.")]
        [FormField(Group = "ConditionalFormatting", Order = 40, Widget = "switch")]
        [VisibleWhen(nameof(ConditionalRegularExpressionFormatting), true)]
        [RequiredWhen(nameof(ConditionalRegularExpressionFormatting), true)]
        [Key(15)]
        public bool ForeRowColorScope { get; set; }

        [Description("Background colour applied on a Regular Expression match. Required when Conditional " +
                     "Formatting is enabled.")]
        [FormField(Group = "ConditionalFormatting", Order = 50, Widget = "colour")]
        [VisibleWhen(nameof(ConditionalRegularExpressionFormatting), true)]
        [RequiredWhen(nameof(ConditionalRegularExpressionFormatting), true)]
        [Key(16)]
        public string? ConditionalFormatBackColor { get; set; }

        [Description("When true, the back colour on a Regular Expression match is applied to the whole row " +
                     "rather than just the matched cell. Required when Conditional Formatting is enabled.")]
        [FormField(Group = "ConditionalFormatting", Order = 60, Widget = "switch")]
        [VisibleWhen(nameof(ConditionalRegularExpressionFormatting), true)]
        [RequiredWhen(nameof(ConditionalRegularExpressionFormatting), true)]
        [Key(17)]
        public bool BackRowColorScope { get; set; }

        [Description("Server-assigned globally-unique identifier of this extraction. Read-only.")]
        [Key(18)]
        public Guid Guid { get; set; }

        [Description("Server-assigned identifier. Read-only; required when updating an existing row.")]
        [Key(19)]
        public int Id { get; set; }

        [Description("Server-assigned creation timestamp. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [Key(20)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("Server-assigned user who created this row. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(21)]
        public string? CreatedUser { get; set; }

        [Description("Server-assigned user who most recently updated this row. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true)]
        [Key(22)]
        public string? UpdatedUser { get; set; }

        [Description("Server-assigned timestamp of the most recent update. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(23)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned version number, incremented on every update. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(24)]
        public int Version { get; set; }

        [Description("Server-assigned user who soft-deleted this row, if any. Read-only.")]
        [Key(25)]
        public string? DeletedUser { get; set; }

        [Description("Server-assigned timestamp this row was soft-deleted, if any. Read-only.")]
        [Key(26)]
        public DateTimeOffset? DeletedDate { get; set; }
    }
}