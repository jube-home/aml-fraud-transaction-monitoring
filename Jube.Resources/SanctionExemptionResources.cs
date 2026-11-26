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
    public sealed class SanctionExemptionResources
    {
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string ScreenedNameRequired = nameof(ScreenedNameRequired);
        public const string ScreenedNameMaxLength = nameof(ScreenedNameMaxLength);
        public const string ScreenedNameNothingToMatch = nameof(ScreenedNameNothingToMatch);
        public const string SanctionEntryReferenceRequired = nameof(SanctionEntryReferenceRequired);
        public const string SanctionEntryReferenceMaxLength = nameof(SanctionEntryReferenceMaxLength);
        public const string ReasonRequired = nameof(ReasonRequired);
        public const string ReasonMaxLength = nameof(ReasonMaxLength);
        public const string ExpiryDateNotInFuture = nameof(ExpiryDateNotInFuture);
        public const string SanctionEntrySourceIdInvalid = nameof(SanctionEntrySourceIdInvalid);
        public const string ExemptionAlreadyExists = nameof(ExemptionAlreadyExists);
        public const string NoteMaxLength = nameof(NoteMaxLength);
        public const string ExemptionNotFound = nameof(ExemptionNotFound);
        public const string ExemptionAlreadyDecided = nameof(ExemptionAlreadyDecided);
        public const string DecideOwnRequestDenied = nameof(DecideOwnRequestDenied);
        public const string RetractDenied = nameof(RetractDenied);
        public const string ExemptionNotPendingOrApproved = nameof(ExemptionNotPendingOrApproved);
    }
}
