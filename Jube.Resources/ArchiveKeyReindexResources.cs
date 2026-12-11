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
    public sealed class ArchiveKeyReindexResources
    {
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string LandlordOnly = nameof(LandlordOnly);
        public const string ReindexNotFound = nameof(ReindexNotFound);
        public const string ModelNotFound = nameof(ModelNotFound);
        public const string RequestNotAllowed = nameof(RequestNotAllowed);
        public const string StatusNoRecord = nameof(StatusNoRecord);
        public const string StatusAwaitingSynchronisation = nameof(StatusAwaitingSynchronisation);
        public const string StatusPending = nameof(StatusPending);
        public const string StatusRunning = nameof(StatusRunning);
        public const string StatusRunningContinuing = nameof(StatusRunningContinuing);
        public const string StatusIndexed = nameof(StatusIndexed);
        public const string StatusFailed = nameof(StatusFailed);
        public const string StatusRetired = nameof(StatusRetired);
        public const string ErrorTimeout = nameof(ErrorTimeout);
        public const string ErrorUniqueViolation = nameof(ErrorUniqueViolation);
        public const string ErrorResources = nameof(ErrorResources);
        public const string ErrorGeneric = nameof(ErrorGeneric);
        public const string SourceKindInvalid = nameof(SourceKindInvalid);
        public const string SourceGuidEmpty = nameof(SourceGuidEmpty);
    }
}
