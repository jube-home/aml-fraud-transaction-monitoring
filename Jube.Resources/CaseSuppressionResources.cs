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
    public sealed class CaseSuppressionResources
    {
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string CaseNotFound = nameof(CaseNotFound);
        public const string SuppressionNotFound = nameof(SuppressionNotFound);
        public const string CaseIdRequired = nameof(CaseIdRequired);
        public const string IdRequired = nameof(IdRequired);
        public const string PathInvalid = nameof(PathInvalid);
        public const string OverrideKeyRequired = nameof(OverrideKeyRequired);
        public const string OverrideKeyMaxLength = nameof(OverrideKeyMaxLength);
        public const string OverrideKeyValueRequired = nameof(OverrideKeyValueRequired);
        public const string OverrideKeyValueMaxLength = nameof(OverrideKeyValueMaxLength);
        public const string ReasonRequired = nameof(ReasonRequired);
        public const string ReasonMaxLength = nameof(ReasonMaxLength);
        public const string ExpiryRequired = nameof(ExpiryRequired);
        public const string TargetsRequired = nameof(TargetsRequired);
        public const string TargetsTooMany = nameof(TargetsTooMany);
        public const string TargetModelRequired = nameof(TargetModelRequired);
        public const string RuleNameMaxLength = nameof(RuleNameMaxLength);
        public const string OverrideKindInvalid = nameof(OverrideKindInvalid);
        public const string ArchiveIdsTooMany = nameof(ArchiveIdsTooMany);
        public const string ArchiveIdInvalid = nameof(ArchiveIdInvalid);
        public const string MergeInvalid = nameof(MergeInvalid);
        public const string NoteMaxLength = nameof(NoteMaxLength);
        public const string KeyNotOverrideEnabled = nameof(KeyNotOverrideEnabled);
        public const string KeyNotInJournal = nameof(KeyNotInJournal);
        public const string EvidenceRequired = nameof(EvidenceRequired);
        public const string EvidenceNotInScope = nameof(EvidenceNotInScope);
        public const string CaseKeyValueTooLong = nameof(CaseKeyValueTooLong);
        public const string ForcePermissionRequired = nameof(ForcePermissionRequired);
        public const string OverridePermissionRequired = nameof(OverridePermissionRequired);
        public const string TargetInvalid = nameof(TargetInvalid);
        public const string NotPending = nameof(NotPending);
        public const string OwnRequest = nameof(OwnRequest);
        public const string AlreadyApproved = nameof(AlreadyApproved);
        public const string NotMaker = nameof(NotMaker);
        public const string NotRetractable = nameof(NotRetractable);
        public const string NotResubmittable = nameof(NotResubmittable);
        public const string ExpiryPassed = nameof(ExpiryPassed);
        public const string ExpiryTooFar = nameof(ExpiryTooFar);
        public const string RequestLapsed = nameof(RequestLapsed);
        public const string MakerNotAUser = nameof(MakerNotAUser);
        public const string MakerNotActive = nameof(MakerNotActive);
        public const string MakerInAnotherTenant = nameof(MakerInAnotherTenant);
        public const string MakerLacksPermission = nameof(MakerLacksPermission);
        public const string PermissionReadWriteSuppression = nameof(PermissionReadWriteSuppression);
        public const string PermissionApplyForceOverride = nameof(PermissionApplyForceOverride);
        public const string OverrideKindConflict = nameof(OverrideKindConflict);
        public const string ApplyFailed = nameof(ApplyFailed);
        public const string KeyNotArchiveKey = nameof(KeyNotArchiveKey);
        public const string KeyValueInvalid = nameof(KeyValueInvalid);
        public const string CaseKeyNotArchiveKey = nameof(CaseKeyNotArchiveKey);
        public const string KeyNotLookupable = nameof(KeyNotLookupable);
        public const string LaneOperatorNotAllowed = nameof(LaneOperatorNotAllowed);
    }
}
