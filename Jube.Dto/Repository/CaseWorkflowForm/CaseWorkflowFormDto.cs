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
using Jube.Dto.Options;
using Jube.Dto.Interfaces;
using MessagePack;
using Jube.Dto.Repository.CaseWorkflowFormValidator;
using Jube.Dto.Repository.ProcessBinding;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.CaseWorkflowForm
{
    [FormChild(typeof(CaseWorkflowFormValidatorDto), Label = "Validators", Hub = "", Order = 10)]
    [FormChild(typeof(ProcessBindingDto), Label = "Processes", Hub = "", Order = 900)]
    [FormEndpoint("CaseWorkflowForm")]
    [CaseSqlEditor(Sql = nameof(Sql))]
    [CaseTemplateEditor(Html = nameof(Html))]
    [FormRoles]
    [FormKeys(Id = nameof(Id), Parent = nameof(CaseWorkflowId), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Template", Order = 20)]
    [FormGroup("HttpEndpoint", Order = 30)]
    [FormGroup("Notification", Order = 40)]
    [FormGroup("Sql", Order = 15, Label = "SQL for the case")]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class CaseWorkflowFormDto : IUpdated, IActivatable, ILockable
    {
        [Description("Identifier of the Case Workflow this Form belongs to. Set from the parent Case " +
                     "Workflow context; not user-editable.")]
        [Key(0)]
        public int CaseWorkflowId { get; set; }

        [Description("Display name of the Form, shown to investigators when choosing a Form to render on a Case.")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "e.g. Investigation notes")]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(1)]
        public string? Name { get; set; }

        [Description(
            "Optional free-text description of what this Case Workflow Form is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(2)]
        public string? Description { get; set; }

        [Description("When true, the Form is available for selection on a Case.")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [ListColumn(Order = 20, Title = "Active")]
        [Key(3)]
        public bool Active { get; set; }

        [Description("When true, the Form is locked to read-only and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [Key(4)]
        public bool Locked { get; set; }

        [Description("The HTML template rendered on the Case page. Required.")]
        [FormField(Group = "Template", Order = 10, Widget = "code",
            Placeholder = "<label>Amount <input name=\"amount\" type=\"number\"></label>")]
        [Key(5)]
        public string? Html { get; set; }

        [Description("When true, a webhook is dispatched for this Form.")]
        [FormField(Group = "HttpEndpoint", Order = 10, Widget = "switch")]
        [Key(6)]
        public bool EnableHttpEndpoint { get; set; }

        [Description("Webhook URL to call. Required when EnableHttpEndpoint is true.")]
        [FormField(Group = "HttpEndpoint", Order = 20, Placeholder = "https://example.com/hooks/case")]
        [VisibleWhen(nameof(EnableHttpEndpoint), true)]
        [RequiredWhen(nameof(EnableHttpEndpoint), true)]
        [Key(7)]
        public string? HttpEndpoint { get; set; }

        [Description("HTTP method used for the webhook call: 1 = POST, 2 = GET. Required when " +
                     "EnableHttpEndpoint is true.")]
        [FormField(Group = "HttpEndpoint", Order = 30, Widget = "radio")]
        [VisibleWhen(nameof(EnableHttpEndpoint), true)]
        [Options(typeof(HttpEndpointType))]
        [NewDefault(1)]
        [Key(8)]
        public int HttpEndpointTypeId { get; set; }

        [Description("When true, a notification is dispatched for this Form.")]
        [FormField(Group = "Notification", Order = 10, Widget = "switch")]
        [Key(9)]
        public bool EnableNotification { get; set; }

        [Description("Notification channel type. Required when EnableNotification is true.")]
        [FormField(Group = "Notification", Order = 20, Widget = "radio")]
        [VisibleWhen(nameof(EnableNotification), true)]
        [Options(typeof(NotificationType))]
        [NewDefault(1)]
        [Key(10)]
        public int NotificationTypeId { get; set; }

        [Description("Notification destination (e.g. an email address). Required when EnableNotification is " +
                     "true.")]
        [FormField(Group = "Notification", Order = 30, Placeholder = "name@example.com")]
        [VisibleWhen(nameof(EnableNotification), true)]
        [RequiredWhen(nameof(EnableNotification), true)]
        [Key(11)]
        public string? NotificationDestination { get; set; }

        [Description("Notification subject line.")]
        [FormField(Group = "Notification", Order = 40, Placeholder = "Case for [@Payload.AccountId@] needs review")]
        [VisibleWhen(nameof(EnableNotification), true)]
        [Key(12)]
        public string? NotificationSubject { get; set; }

        [Description("Notification body. Supports token substitution from the Form's Case.")]
        [FormField(Group = "Notification", Order = 50, Widget = "textarea",
            Placeholder = "Please review the case for [@Payload.AccountId@].")]
        [VisibleWhen(nameof(EnableNotification), true)]
        [Key(13)]
        public string? NotificationBody { get; set; }

        [Description("Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows " +
                     "the layout and the notification and HTTP templates are drawn from, as rows, with tokens such " +
                     "as [@rows[0].Name@]. It may use the bound parameters @Id, the id of the case, and " +
                     "@CaseKeyValue. When empty, the earlier behaviour of drawing from the case's stored payload " +
                     "applies. Authoring SQL needs its own permission.")]
        [FormField(Group = "Sql", Order = 10, Widget = "code")]
        [Key(14)]
        public string? Sql { get; set; }

        [Description("Server-assigned globally-unique identifier of this Form, referenced by Case Workflow " +
                     "Form Roles. Read-only.")]
        [Key(15)]
        public Guid Guid { get; set; }

        [Description("Server-assigned identifier. Read-only; required when updating an existing Form.")]
        [Key(16)]
        public int Id { get; set; }

        [Description("Server-assigned creation timestamp. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [Key(17)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("Server-assigned user who created this Form. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(18)]
        public string? CreatedUser { get; set; }

        [Description("Server-assigned user who most recently updated this Form. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true)]
        [Key(19)]
        public string? UpdatedUser { get; set; }

        [Description("Server-assigned timestamp of the most recent update. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(20)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned version number, incremented on every update. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(21)]
        public int Version { get; set; }

        [Description("Server-assigned user who soft-deleted this Form, if any. Read-only.")]
        [Key(22)]
        public string? DeletedUser { get; set; }

        [Description("Server-assigned timestamp this Form was soft-deleted, if any. Read-only.")]
        [Key(23)]
        public DateTimeOffset? DeletedDate { get; set; }
    }
}