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
    public sealed class ProcessTaskResources
    {
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string TaskNotFoundToSee = nameof(TaskNotFoundToSee);
        public const string TaskNotFoundToClaim = nameof(TaskNotFoundToClaim);
        public const string TaskNotFoundToRelease = nameof(TaskNotFoundToRelease);
        public const string TaskNotFoundToComplete = nameof(TaskNotFoundToComplete);
        public const string ReleaseNotAllowed = nameof(ReleaseNotAllowed);
        public const string HandOverRequired = nameof(HandOverRequired);
        public const string PersonNotFound = nameof(PersonNotFound);
        public const string PersonCannotComplete = nameof(PersonCannotComplete);
        public const string TaskNotOfferedToRole = nameof(TaskNotOfferedToRole);
        public const string PersonLacksPermissions = nameof(PersonLacksPermissions);
        public const string DifferentPersonRequired = nameof(DifferentPersonRequired);
        public const string TaskClaimedBy = nameof(TaskClaimedBy);
        public const string TaskJustClaimed = nameof(TaskJustClaimed);
        public const string OutcomeInvalid = nameof(OutcomeInvalid);
        public const string ReasonMaxLength = nameof(ReasonMaxLength);
        public const string OutcomeRequired = nameof(OutcomeRequired);
        public const string OutcomeNotOffered = nameof(OutcomeNotOffered);
        public const string OutcomeNeedsReason = nameof(OutcomeNeedsReason);
        public const string TaskBeingCompleted = nameof(TaskBeingCompleted);
        public const string CaseFormRequired = nameof(CaseFormRequired);
        public const string CaseFormMismatch = nameof(CaseFormMismatch);
    }
}
