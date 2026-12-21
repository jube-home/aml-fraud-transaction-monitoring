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
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.TenantRegistry
{
    [FormEndpoint("TenantRegistry")]
    [FormKeys(Id = nameof(Id), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("HttpAdaptation", Order = 40)]
    [FormGroup("DataProtection", Order = 50)]
    [FormGroup("Notifications", Order = 60)]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class TenantRegistryDto : IUpdated, IActivatable, ILockable
    {
        [Description(
            "Optional free-text description of what this Tenant Registry is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(0)]
        public string? Description { get; set; }

        [Description("Display name of the Tenant, shown in the tenant switcher and Administration > Security > " +
                     "Tenants. Unique across every Tenant on the installation (this table has no parent scope " +
                     "of its own to be unique within).")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "e.g. Acme Bank")]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(1)]
        public string? Name { get; set; }

        [Description("When true, the Tenant is available for use (e.g. selectable via the tenant switcher).")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [ListColumn(Order = 20, Title = "Active")]
        [Key(2)]
        public bool Active { get; set; }

        [Description("When true, the Tenant is locked to read-only and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [Key(3)]
        public bool Locked { get; set; }

        [Description("Server-assigned identifier. Read-only; required when updating an existing Tenant.")]
        [Key(4)]
        public int Id { get; set; }

        [Description("Server-assigned creation timestamp. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [Key(5)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("Server-assigned user who created this Tenant. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(6)]
        public string? CreatedUser { get; set; }

        [Description("Server-assigned user who most recently updated this Tenant. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true)]
        [Key(7)]
        public string? UpdatedUser { get; set; }

        [Description("Server-assigned timestamp of the most recent update. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(8)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned version number, incremented on every update. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(9)]
        public int Version { get; set; }

        [Description("Server-assigned user who soft-deleted this Tenant, if any. Read-only.")]
        [Key(10)]
        public string? DeletedUser { get; set; }

        [Description("Server-assigned timestamp this Tenant was soft-deleted, if any. Read-only.")]
        [Key(11)]
        public DateTimeOffset? DeletedDate { get; set; }

        [Description("Landlord-only. Base URL this Tenant's HTTP Adaptation endpoints are appended to. Leave empty " +
                     "to use the installation-wide HttpAdaptationUrl. Must be an https URL to a public host with no " +
                     "credentials, query string or fragment.")]
        [FormField(Group = "HttpAdaptation", Order = 10, Placeholder = "https://scoring.example.com")]
        [Key(12)]
        public string? HttpAdaptationUrl { get; set; }

        [Description(
            "Landlord-only. Timeout in milliseconds for this Tenant's HTTP Adaptation calls, between 100 and " +
            "30000. Zero uses the installation-wide HttpAdaptationTimeout.")]
        [FormField(Group = "HttpAdaptation", Order = 20, Widget = "number")]
        [NewDefault(0)]
        [Key(13)]
        public int HttpAdaptationTimeoutMilliseconds { get; set; }

        [Description("Landlord-only. When true the TLS certificate of this Tenant's HTTP Adaptation endpoint is " +
                     "validated. Only applies when an HttpAdaptationUrl is set for the Tenant.")]
        [FormField(Group = "HttpAdaptation", Order = 30, Widget = "switch")]
        [NewDefault(true)]
        [Key(14)]
        public bool HttpAdaptationValidateSsl { get; set; } = true;

        [Description(
            "Landlord-only data-protection switch. When true (the default) the engine may send the IP addresses " +
            "carried by this Tenant's transactions to the remote Svirfd IP intelligence service (svirfd.com) " +
            "for lookups. When false no remote Svirfd lookup is made for this Tenant: nothing leaves the " +
            "installation, while local and directory database lookups are unaffected.")]
        [FormField(Group = "DataProtection", Order = 10, Widget = "switch")]
        [NewDefault(true)]
        [Key(15)]
        public bool SvirfdRemoteLookupsEnabled { get; set; } = true;

        [Description("Landlord-only. Whether people in this Tenant are emailed when a process task is waiting for " +
                     "them or has become overdue: 0 Use the installation setting (the ProcessTaskEmail " +
                     "Environment Variable), 1 On, 2 Off. A task held by one person is emailed to that person, and " +
                     "a task offered to a role is emailed to everyone in the role. Nobody without an email address " +
                     "is emailed, and each person is emailed once about each task and once more when it is overdue.")]
        [FormField(Group = "Notifications", Order = 10, Widget = "select")]
        [NewDefault(0)]
        [Options(typeof(TenantRegistryProcessTaskEmailMode))]
        [Key(16)]
        public int ProcessTaskEmailModeId { get; set; }

        [Description("Landlord-only. The language of the process task emails sent to people in this Tenant: 0 Use " +
                     "the installation setting (the ProcessTaskEmailLanguage Environment Variable), 1 English, " +
                     "2 Polish, 3 Arabic, 4 Georgian, 5 Indonesian, 6 Swedish, 7 Urdu, 8 Hindi, 9 French, 10 Spanish. " +
                     "The language is that of the Tenant because the language a person reads the screen in is " +
                     "chosen in their browser and is not stored against the person.")]
        [FormField(Group = "Notifications", Order = 20, Widget = "select")]
        [NewDefault(0)]
        [Options(typeof(TenantRegistryProcessTaskEmailLanguage))]
        [Key(17)]
        public int ProcessTaskEmailLanguageId { get; set; }
    }
}