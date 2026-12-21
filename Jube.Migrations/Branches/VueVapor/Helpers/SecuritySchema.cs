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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using FluentMigrator;

    public static class SecuritySchema
    {
        public static void AlterTables(Migration migration)
        {
            AlterRoleRegistry(migration);
            AlterRoleRegistryVersion(migration);
            AlterTenantRegistry(migration);
            AlterTenantRegistryVersion(migration);
            AlterUserRegistry(migration);
        }

        private static void AlterRoleRegistry(Migration migration)
        {
            migration.Alter.Table("RoleRegistry")
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("DefaultTemplateGuid").AsGuid().Nullable();

            SchemaComment.OnColumn(migration, "RoleRegistry", "Description",
                "Optional free text the user enters to describe what this Role Registry is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "RoleRegistry", "DefaultTemplateGuid",
                "The Guid of the DefaultRoleRegistry template this role was copied from, or adopted as, when the default security roles were provisioned or reset. Non-null means the role is a default role of the platform and says which one, even after the role has been renamed; NULL means a person created it. Never changed by editing the role and never shown in the form.");
        }

        private static void AlterRoleRegistryVersion(Migration migration)
        {
            migration.Alter.Table("RoleRegistryVersion")
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("DefaultTemplateGuid").AsGuid().Nullable();

            SchemaComment.OnColumn(migration, "RoleRegistryVersion", "Description",
                "The Description the Role Registry carried at the moment this superseded version was copied out of the live row in RoleRegistry.");
            SchemaComment.OnColumn(migration, "RoleRegistryVersion", "DefaultTemplateGuid",
                "The DefaultTemplateGuid the Role Registry carried at the moment this superseded version was copied out of the live row in RoleRegistry.");
        }

        private static void AlterTenantRegistry(Migration migration)
        {
            migration.Alter.Table("TenantRegistry")
                .AddColumn("HttpAdaptationUrl").AsString(2048).Nullable()
                .AddColumn("HttpAdaptationTimeoutMilliseconds").AsInt32().Nullable()
                .AddColumn("HttpAdaptationValidateSsl").AsInt16().Nullable()
                .AddColumn("SvirfdRemoteLookupsEnabled").AsInt16().Nullable().WithDefaultValue(1)
                .AddColumn("ProcessTaskEmailModeId").AsInt16().Nullable().WithDefaultValue(0)
                .AddColumn("ProcessTaskEmailLanguageId").AsInt16().Nullable().WithDefaultValue(0)
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "TenantRegistry", "HttpAdaptationUrl",
                "Landlord-set base URL that this Tenant's HTTP Adaptation endpoints are appended to. Null falls back to the HttpAdaptationUrl environment setting. Must be https, public, and carry no credentials, query or fragment.");
            SchemaComment.OnColumn(migration, "TenantRegistry", "HttpAdaptationTimeoutMilliseconds",
                "Landlord-set timeout in milliseconds for this Tenant's HTTP Adaptation calls. Null falls back to the HttpAdaptationTimeout environment setting.");
            SchemaComment.OnColumn(migration, "TenantRegistry", "HttpAdaptationValidateSsl",
                "When 1 or null the TLS certificate of this Tenant's HTTP Adaptation endpoint is validated. 0 disables validation. Only applies when HttpAdaptationUrl is set on the Tenant.");
            SchemaComment.OnColumn(migration, "TenantRegistry", "SvirfdRemoteLookupsEnabled",
                "Landlord-set data-protection switch. When 1 or null the engine may send IP addresses from this Tenant's transactions to the remote Svirfd service. 0 means no remote Svirfd lookup is made for this Tenant (local and directory lookups are unaffected).");
            SchemaComment.OnColumn(migration, "TenantRegistry", "ProcessTaskEmailModeId",
                "Landlord-set. Enumeration (ProcessTaskEmailMode): 0 or null use the installation setting (the ProcessTaskEmail Environment Variable), 1 email people in this Tenant about process tasks waiting for them or overdue, 2 never email them.");
            SchemaComment.OnColumn(migration, "TenantRegistry", "ProcessTaskEmailLanguageId",
                "Landlord-set. Enumeration (ProcessTaskEmailLanguage): the language of the process task emails sent to people in this Tenant. 0 or null use the installation setting (the ProcessTaskEmailLanguage Environment Variable), 1 English, 2 Polish, 3 Arabic, 4 Georgian, 5 Indonesian, 6 Swedish, 7 Urdu, 8 Hindi, 9 French, 10 Spanish.");
            SchemaComment.OnColumn(migration, "TenantRegistry", "Description",
                "Optional free text the user enters to describe what this Tenant Registry is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterTenantRegistryVersion(Migration migration)
        {
            migration.Alter.Table("TenantRegistryVersion")
                .AddColumn("HttpAdaptationUrl").AsString(2048).Nullable()
                .AddColumn("HttpAdaptationTimeoutMilliseconds").AsInt32().Nullable()
                .AddColumn("HttpAdaptationValidateSsl").AsInt16().Nullable()
                .AddColumn("SvirfdRemoteLookupsEnabled").AsInt16().Nullable().WithDefaultValue(1)
                .AddColumn("ProcessTaskEmailModeId").AsInt16().Nullable().WithDefaultValue(0)
                .AddColumn("ProcessTaskEmailLanguageId").AsInt16().Nullable().WithDefaultValue(0)
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "TenantRegistryVersion", "HttpAdaptationUrl",
                "Landlord-set base URL that this Tenant's HTTP Adaptation endpoints are appended to. Null falls back to the HttpAdaptationUrl environment setting. Must be https, public, and carry no credentials, query or fragment.");
            SchemaComment.OnColumn(migration, "TenantRegistryVersion", "HttpAdaptationTimeoutMilliseconds",
                "Landlord-set timeout in milliseconds for this Tenant's HTTP Adaptation calls. Null falls back to the HttpAdaptationTimeout environment setting.");
            SchemaComment.OnColumn(migration, "TenantRegistryVersion", "HttpAdaptationValidateSsl",
                "When 1 or null the TLS certificate of this Tenant's HTTP Adaptation endpoint is validated. 0 disables validation. Only applies when HttpAdaptationUrl is set on the Tenant.");
            SchemaComment.OnColumn(migration, "TenantRegistryVersion", "SvirfdRemoteLookupsEnabled",
                "Landlord-set data-protection switch. When 1 or null the engine may send IP addresses from this Tenant's transactions to the remote Svirfd service. 0 means no remote Svirfd lookup is made for this Tenant (local and directory lookups are unaffected).");
            SchemaComment.OnColumn(migration, "TenantRegistryVersion", "ProcessTaskEmailModeId",
                "Landlord-set. Enumeration (ProcessTaskEmailMode): 0 or null use the installation setting (the ProcessTaskEmail Environment Variable), 1 email people in this Tenant about process tasks waiting for them or overdue, 2 never email them.");
            SchemaComment.OnColumn(migration, "TenantRegistryVersion", "ProcessTaskEmailLanguageId",
                "Landlord-set. Enumeration (ProcessTaskEmailLanguage): the language of the process task emails sent to people in this Tenant. 0 or null use the installation setting (the ProcessTaskEmailLanguage Environment Variable), 1 English, 2 Polish, 3 Arabic, 4 Georgian, 5 Indonesian, 6 Swedish, 7 Urdu, 8 Hindi, 9 French, 10 Spanish.");
            SchemaComment.OnColumn(migration, "TenantRegistryVersion", "Description",
                "The Description the Tenant Registry carried at the moment this superseded version was copied out of the live row in TenantRegistry.");
        }

        private static void AlterUserRegistry(Migration migration)
        {
            migration.Alter.Table("UserRegistry")
                .AddColumn("TotpSecret").AsString().Nullable()
                .AddColumn("TotpEnrolledDate").AsDateTime().Nullable()
                .AddColumn("TotpLastAcceptedStep").AsInt64().Nullable()
                .AddColumn("TotpEnrolmentCodeHash").AsString().Nullable()
                .AddColumn("TotpEnrolmentCodeIssuedDate").AsDateTime().Nullable();

            SchemaComment.OnColumn(migration, "UserRegistry", "TotpSecret",
                "The authenticator app secret for time based one time passwords (TOTP, RFC 6238), encrypted with AES-GCM under a key derived from MfaSecretEncryptionKey. Never returned by any API. Null when no authenticator has been set up. Present with a null TotpEnrolledDate while set up is pending the first valid code.");
            SchemaComment.OnColumn(migration, "UserRegistry", "TotpEnrolledDate",
                "When the user proved their authenticator by entering a valid code (UTC). Null while set up is pending or no authenticator exists.");
            SchemaComment.OnColumn(migration, "UserRegistry", "TotpLastAcceptedStep",
                "The 30 second time step of the last accepted code, so that a code can never be used twice.");
            SchemaComment.OnColumn(migration, "UserRegistry", "TotpEnrolmentCodeHash",
                "SHA-256 of the single use enrolment code an administrator issued so that this user can set up an authenticator app. Kept while the set up is pending, so that a user who did not finish can start again with the same code, and cleared in the statement that confirms the authenticator. Null when no code is outstanding, in which case set up is refused.");
            SchemaComment.OnColumn(migration, "UserRegistry", "TotpEnrolmentCodeIssuedDate",
                "When the single use enrolment code was issued. The code, and with it a pending authenticator secret, stops working once MfaTotpEnrolmentCodeLifetimeHours have passed. Cleared when the authenticator is confirmed. Null when no code is outstanding.");
        }
    }
}