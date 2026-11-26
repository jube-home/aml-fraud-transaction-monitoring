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
    public sealed class CaseSupervisionResources
    {
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string NotFound = nameof(NotFound);
        public const string WorkflowNotFound = nameof(WorkflowNotFound);
        public const string CaseIdInvalid = nameof(CaseIdInvalid);
        public const string ToUserRequired = nameof(ToUserRequired);
        public const string ToUserMaxLength = nameof(ToUserMaxLength);
        public const string ReasonMaxLength = nameof(ReasonMaxLength);
        public const string AnalystNotEligible = nameof(AnalystNotEligible);
        public const string CaseNotOpen = nameof(CaseNotOpen);
        public const string CaseNotLocked = nameof(CaseNotLocked);
        public const string CaseChanged = nameof(CaseChanged);
        public const string PeriodInvalid = nameof(PeriodInvalid);
        public const string LegalHoldReasonRequired = nameof(LegalHoldReasonRequired);
        public const string TakeOverReasonRequired = nameof(TakeOverReasonRequired);
        public const string TakeOverNotOpen = nameof(TakeOverNotOpen);
        public const string TakeOverNothingToTake = nameof(TakeOverNothingToTake);
        public const string TakeOverNotEligible = nameof(TakeOverNotEligible);
        public const string TakeOverPermissionDenied = nameof(TakeOverPermissionDenied);
    }
}