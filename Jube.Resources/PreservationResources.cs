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

namespace Jube.Resources
{
    public sealed class PreservationResources
    {
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string NoFileSupplied = nameof(NoFileSupplied);
        public const string InvalidPreservationFile = nameof(InvalidPreservationFile);
        public const string PasswordTooShort = nameof(PasswordTooShort);
        public const string WarningNoApprovalHistory = nameof(WarningNoApprovalHistory);
        public const string WarningNoRoles = nameof(WarningNoRoles);
        public const string WarningProductionData = nameof(WarningProductionData);
        public const string WarningOlderFormat = nameof(WarningOlderFormat);
        public const string BlockerRoleRekey = nameof(BlockerRoleRekey);
        public const string BlockerPrivilege = nameof(BlockerPrivilege);
        public const string WarningRunAsUserMissing = nameof(WarningRunAsUserMissing);
        public const string WarningProcessDefinitionSkipped = nameof(WarningProcessDefinitionSkipped);
        public const string BlockerProcessDefinitionRefused = nameof(BlockerProcessDefinitionRefused);
        public const string ProcessDefinitionRefused = nameof(ProcessDefinitionRefused);
        public const string PackageTooLarge = nameof(PackageTooLarge);
        public const string DiffNeedsSnapshot = nameof(DiffNeedsSnapshot);
        public const string DiffSameSnapshot = nameof(DiffSameSnapshot);
    }
}