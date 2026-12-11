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
    public sealed class ProcessDefinitionResources
    {
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string KindInvalid = nameof(KindInvalid);
        public const string DuplicateVersion = nameof(DuplicateVersion);
        public const string RetractOwnOnly = nameof(RetractOwnOnly);
        public const string GuardNoLongerPasses = nameof(GuardNoLongerPasses);
        public const string PurposeMissing = nameof(PurposeMissing);
        public const string InstructionMissing = nameof(InstructionMissing);
        public const string HashMismatch = nameof(HashMismatch);
        public const string RejectReasonRequired = nameof(RejectReasonRequired);
        public const string DecisionTableNotDeletable = nameof(DecisionTableNotDeletable);
        public const string NoApprovedVersionToDelete = nameof(NoApprovedVersionToDelete);
        public const string RequiredPermissionsMaxCount = nameof(RequiredPermissionsMaxCount);
        public const string RequiredPermissionsUnknown = nameof(RequiredPermissionsUnknown);
        public const string RunAsUserRequired = nameof(RunAsUserRequired);
        public const string RunAsUserInvalid = nameof(RunAsUserInvalid);
        public const string RunAsUserExceedsSubmitter = nameof(RunAsUserExceedsSubmitter);
        public const string ReferenceNotApproved = nameof(ReferenceNotApproved);
        public const string DecideOwnVersion = nameof(DecideOwnVersion);
        public const string StatusNotExpected = nameof(StatusNotExpected);
        public const string DefinitionNotFound = nameof(DefinitionNotFound);
        public const string VersionNotFound = nameof(VersionNotFound);
        public const string ProcessTypeRequired = nameof(ProcessTypeRequired);
        public const string ProcessTypeInvalid = nameof(ProcessTypeInvalid);
        public const string ProcessTypeFixed = nameof(ProcessTypeFixed);
        public const string ProcessTypeStepNotAllowed = nameof(ProcessTypeStepNotAllowed);
        public const string ProcessTypeFormNotAllowed = nameof(ProcessTypeFormNotAllowed);
        public const string ProcessTypeNameCase = nameof(ProcessTypeNameCase);
        public const string ProcessTypeNameApproval = nameof(ProcessTypeNameApproval);
        public const string ProcessTypeNameAskJooby = nameof(ProcessTypeNameAskJooby);
        public const string ProcessTypeNameTransaction = nameof(ProcessTypeNameTransaction);
    }
}
