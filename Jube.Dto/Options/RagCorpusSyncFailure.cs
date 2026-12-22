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

namespace Jube.Dto.Options
{
    using System.ComponentModel;

    public enum RagCorpusSyncFailure
    {
        [Description("Corpus missing")] CorpusMissing = 1,

        [Description("A corpus file could not be read or does not match its path")]
        FileUnreadable = 2,

        [Description("A corpus file went missing while the run read it")]
        FileMissing = 3,

        [Description("A chunk in a corpus file is invalid or does not match its hash")]
        ChunkInvalid = 4,

        [Description("A chunk is in two corpus files")]
        DuplicateHash = 6,

        [Description("The corpus is implausibly small against the table")]
        ImplausiblySmall = 7,

        [Description("A different corpus was applied after this one")]
        Superseded = 8,

        [Description("The database refused a statement")]
        DatabaseFailure = 9,

        [Description("The run was cancelled or abandoned")]
        Cancelled = 10
    }
}