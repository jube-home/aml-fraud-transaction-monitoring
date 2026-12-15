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
using Jube.Dto.Repository.ProcessBinding;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.EntityAnalysisModelReleaseHook
{
    [FormEndpoint("EntityAnalysisModelReleaseHook")]
    [FormApproval]
    [FormKeys(Id = nameof(Id), Parent = nameof(EntityAnalysisModelId), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormChild(typeof(ProcessBindingDto), Label = "Processes", Hub = "", Order = 900)]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Source", Order = 20)]
    [FormGroup("Release", Order = 30)]
    [FormGroup("Credential", Order = 40)]
    [FormGroup("Notification", Order = 50)]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class EntityAnalysisModelReleaseHookDto : IUpdated, IActivatable, ILockable
    {
        [Description("Identifier of the Model this release hook belongs to. Set from the parent Model context; " +
                     "not user-editable.")]
        [Key(0)]
        public int EntityAnalysisModelId { get; set; }

        [Description("Display name of the release hook, shown to whoever releases a held payment.")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "e.g. Faster payments release")]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(1)]
        public string? Name { get; set; }

        [Description(
            "Optional free-text description of what this release hook is for, entered by the user. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(21)]
        public string? Description { get; set; }

        [Description("When true, the release hook is used to release or refuse held payments on the cases of the " +
                     "Model. A change takes effect once approved.")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [ListColumn(Order = 40, Title = "Active")]
        [Key(2)]
        public bool Active { get; set; }

        [Description("When true, the release hook is locked to read-only and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [Key(3)]
        public bool Locked { get; set; }

        [Description("Optional name of a field of the payload of the held transaction that decides whether this " +
                     "release hook handles it, for example the source system. Leave blank for a hook that handles " +
                     "every transaction no more specific hook handles.")]
        [FormField(Group = "Source", Order = 10, Placeholder = "e.g. SourceSystem", Token = true)]
        [ListColumn(Order = 20, Title = "Source field")]
        [Key(4)]
        public string? SourceField { get; set; }

        [Description("The value the payload field named by SourceField must equal, ignoring case, for this " +
                     "release hook to handle the transaction. Required when SourceField is given.")]
        [FormField(Group = "Source", Order = 20, Placeholder = "e.g. FasterPayments")]
        [RequiredWhen(nameof(SourceField), Op = ConditionOp.IsNotEmpty)]
        [ListColumn(Order = 30, Title = "Source value")]
        [Key(5)]
        public string? SourceValue { get; set; }

        [Description("The URL called to release the payment; only an answer of exactly 200 counts as released. " +
                     "The scheme, host and port must be written out literally. The tokens [@Payload.FieldName@], " +
                     "[@Hold.Name@], [@Hold.Elevation@] and [@Hold.EntryGuid@] are allowed only in the path and " +
                     "query.")]
        [FormField(Group = "Release", Order = 10,
            Placeholder = "https://payments.example.com/release/[@Payload.PaymentId@]")]
        [Key(6)]
        public string? ReleaseUrl { get; set; }

        [Description("Optional URL called to refuse the payment, under the same rules as ReleaseUrl. When blank, " +
                     "a refusal is recorded without calling anything.")]
        [FormField(Group = "Release", Order = 20,
            Placeholder = "https://payments.example.com/refuse/[@Payload.PaymentId@]")]
        [Key(7)]
        public string? RefuseUrl { get; set; }

        [Description("HTTP method used for the call: 1 = POST, 2 = GET.")]
        [FormField(Group = "Release", Order = 30, Widget = "radio")]
        [Options(typeof(HttpEndpointType))]
        [NewDefault(1)]
        [Key(8)]
        public int HttpEndpointTypeId { get; set; }

        [Description("Optional body template for a POST. The tokens of the URL and [@Decision.Action@], " +
                     "[@Decision.Reason@] and [@Decision.User@] may be used and each value is escaped for JSON. " +
                     "When blank, a fixed JSON body is sent.")]
        [FormField(Group = "Release", Order = 40, Widget = "textarea", Span = 2,
            Placeholder = "{\"paymentId\": \"[@Payload.PaymentId@]\"}")]
        [Key(9)]
        public string? Body { get; set; }

        [Description("Optional name of the request header that carries the credential, for example " +
                     "Authorization or X-Api-Key. Set together with CredentialVariable.")]
        [FormField(Group = "Credential", Order = 10, Placeholder = "Authorization")]
        [RequiredWhen(nameof(CredentialVariable), Op = ConditionOp.IsNotEmpty)]
        [Key(10)]
        public string? HeaderName { get; set; }

        [Description("Optional name of the environment variable that holds the credential. It must start with " +
                     "JUBE_HOOK_T followed by the number of the tenant and an underscore. The credential itself is never stored in the configuration.")]
        [FormField(Group = "Credential", Order = 20, Placeholder = "JUBE_HOOK_T1_PAYMENTS")]
        [RequiredWhen(nameof(HeaderName), Op = ConditionOp.IsNotEmpty)]
        [Key(11)]
        public string? CredentialVariable { get; set; }

        [Description(
            "When true, a message is sent after a payment this hook handles is released or refused. Think before " +
            "telling the payer: where a payment is held on a suspicion of money laundering, telling them may " +
            "be unlawful, so leave this off or use neutral wording.")]
        [FormField(Group = "Notification", Order = 10, Widget = "switch")]
        [NewDefault(false)]
        [Key(22)]
        public bool EnableNotification { get; set; }

        [Description("Channel of the message: 1 Email, 2 SMS. Required when EnableNotification is true.")]
        [FormField(Group = "Notification", Order = 20, Widget = "radio", Span = 2)]
        [VisibleWhen(nameof(EnableNotification), true)]
        [Options(typeof(NotificationType))]
        [NewDefault(1)]
        [Key(23)]
        public int NotificationTypeId { get; set; }

        [Description(
            "Where the message is sent: email addresses or a telephone number. A token such as [@Payload.Email@] " +
            "must resolve to exactly one. Required when EnableNotification is true.")]
        [FormField(Group = "Notification", Order = 30, Placeholder = "[@Payload.Email@]")]
        [VisibleWhen(nameof(EnableNotification), true)]
        [RequiredWhen(nameof(EnableNotification), true)]
        [Key(24)]
        public string? NotificationDestination { get; set; }

        [Description("Subject of the email sent after a release.")]
        [FormField(Group = "Notification", Order = 40, Placeholder = "Your payment has been sent")]
        [VisibleWhen(nameof(EnableNotification), true)]
        [Key(25)]
        public string? ReleaseNotificationSubject { get; set; }

        [Description("Body of the message sent after a release; leave empty to send nothing on release. The tokens " +
                     "[@Payload.FieldName@], [@Hold.Name@], [@Hold.Elevation@], [@Hold.EntryGuid@] and " +
                     "[@Decision.Action@] may be used. The reason and the user who decided are never available.")]
        [FormField(Group = "Notification", Order = 50, Widget = "textarea", Span = 2,
            Placeholder = "Your payment [@Payload.PaymentId@] has been sent.")]
        [VisibleWhen(nameof(EnableNotification), true)]
        [Key(26)]
        public string? ReleaseNotificationBody { get; set; }

        [Description("Subject of the email sent after a refusal.")]
        [FormField(Group = "Notification", Order = 60, Placeholder = "About your payment")]
        [VisibleWhen(nameof(EnableNotification), true)]
        [Key(27)]
        public string? RefuseNotificationSubject { get; set; }

        [Description(
            "Body of the message sent after a refusal; leave empty to send nothing on refusal. The same tokens as " +
            "the release body may be used.")]
        [FormField(Group = "Notification", Order = 70, Widget = "textarea", Span = 2,
            Placeholder = "Your payment [@Payload.PaymentId@] was not sent. Please contact us.")]
        [VisibleWhen(nameof(EnableNotification), true)]
        [Key(28)]
        public string? RefuseNotificationBody { get; set; }

        [Description("Server-assigned globally-unique identifier of this release hook. Read-only.")]
        [Key(12)]
        public Guid Guid { get; set; }

        [Description("Server-assigned identifier. Read-only; required when updating an existing release hook.")]
        [Key(13)]
        public int Id { get; set; }

        [Description("Server-assigned creation timestamp. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [Key(14)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("Server-assigned user who created this release hook. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(15)]
        public string? CreatedUser { get; set; }

        [Description("Server-assigned user who most recently updated this release hook. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true)]
        [Key(16)]
        public string? UpdatedUser { get; set; }

        [Description("Server-assigned timestamp of the most recent update. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(17)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned version number, incremented on every update. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(18)]
        public int Version { get; set; }

        [Description("Server-assigned user who soft-deleted this release hook, if any. Read-only.")]
        [Key(19)]
        public string? DeletedUser { get; set; }

        [Description("Server-assigned timestamp this release hook was soft-deleted, if any. Read-only.")]
        [Key(20)]
        public DateTimeOffset? DeletedDate { get; set; }
    }
}