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
    public sealed class EntityRiskRatingResources
    {
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string KeyNameRequired = nameof(KeyNameRequired);
        public const string KeyNameMaxLength = nameof(KeyNameMaxLength);
        public const string KeyValueRequired = nameof(KeyValueRequired);
        public const string KeyValueMaxLength = nameof(KeyValueMaxLength);
        public const string TierIdInvalid = nameof(TierIdInvalid);
        public const string ScoreInvalid = nameof(ScoreInvalid);
        public const string ReasonRequired = nameof(ReasonRequired);
        public const string ReasonMaxLength = nameof(ReasonMaxLength);
        public const string NoteRequired = nameof(NoteRequired);
        public const string NoteMaxLength = nameof(NoteMaxLength);
        public const string RatingsMaxCount = nameof(RatingsMaxCount);
        public const string RequestAlreadyPending = nameof(RequestAlreadyPending);
        public const string RequestNotFound = nameof(RequestNotFound);
        public const string CaseNotFound = nameof(CaseNotFound);
        public const string RequestNotPending = nameof(RequestNotPending);
        public const string RetractByAnotherUser = nameof(RetractByAnotherUser);
        public const string DecideOwnRequest = nameof(DecideOwnRequest);
        public const string RatingChangedSinceProposed = nameof(RatingChangedSinceProposed);
        public const string RatingChangedByAnotherUser = nameof(RatingChangedByAnotherUser);
    }
}
