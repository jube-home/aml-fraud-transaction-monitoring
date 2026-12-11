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

namespace Jube.Service.Repository.ArchiveKeyStatistics
{
    public static class ArchiveKeyFindingCodes
    {
        public const string IndexInvalid = nameof(IndexInvalid);
        public const string UniqueIndexAbsent = nameof(UniqueIndexAbsent);
        public const string PartialPredicateMissing = nameof(PartialPredicateMissing);
        public const string LegacyRequestIndexPresent = nameof(LegacyRequestIndexPresent);
        public const string IndexNeverScanned = nameof(IndexNeverScanned);
        public const string StatisticsStale = nameof(StatisticsStale);
        public const string DeadTuplesHigh = nameof(DeadTuplesHigh);
        public const string FieldsFailed = nameof(FieldsFailed);
        public const string FieldsAwaitingSynchronisation = nameof(FieldsAwaitingSynchronisation);
    }
}
