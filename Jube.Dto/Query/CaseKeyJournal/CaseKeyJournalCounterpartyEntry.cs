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
    public sealed record CaseKeyJournalCounterpartyEntry(
        [property: Key(0)] string Value,
        [property: Key(1)] int Count,
        [property: Key(2)] double Share,
        [property: Key(3)] double? Amount,
        [property: Key(4)] DateTime FirstSeen,
        [property: Key(5)] DateTime LastSeen,
        [property: Key(6)] bool New);
}