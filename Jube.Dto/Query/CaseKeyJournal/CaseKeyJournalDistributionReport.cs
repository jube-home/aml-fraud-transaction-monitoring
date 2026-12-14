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

using MessagePack;

namespace Jube.Dto.Query.CaseKeyJournal
{
    [MessagePackObject]
    public sealed record CaseKeyJournalDistributionReport(
        [property: Key(0)] string Field,
        [property: Key(1)] int Count,
        [property: Key(2)] double Min,
        [property: Key(3)] double Max,
        [property: Key(4)] double Mean,
        [property: Key(5)] double Median,
        [property: Key(6)] double P5,
        [property: Key(7)] double P95,
        [property: Key(8)] IReadOnlyList<CaseKeyJournalDistributionBin> Bins,
        [property: Key(9)] CaseKeyJournalBoxSummary Box,
        [property: Key(10)] double Latest,
        [property: Key(11)] double LatestPercentile);
}