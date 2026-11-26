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

using System;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Npgsql;

namespace Jube.Test.Migrations.Models
{
    internal sealed class MigrateCaseKeyJournalIndexesToArchiveKeyScriptKeyProgress
    {
        public string KeyName { get; set; } = null!;
        public long CastFailed { get; set; }
        public long ArchiveWithKeyCount { get; set; }
        public long ArchiveKeyCount { get; set; }
        public int SampleMismatched { get; set; }
        public short StateId { get; set; }
    }
}
