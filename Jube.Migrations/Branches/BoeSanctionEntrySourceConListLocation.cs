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

namespace Jube.Migrations.Branches
{
    using FluentMigrator;

    /// <summary>
    ///     Repoints the seeded BOE (UK) sanctions source. OFSI closed its Consolidated List on 28 January 2026 and
    ///     https://ofsistorage.blob.core.windows.net/publishlive/ConList.csv now answers HTTP 409, so the source has
    ///     loaded nothing since. The replacement is a ConList.csv in OFSI's 2022 column layout rebuilt daily from the
    ///     official UK Sanctions List (FCDO, Open Government Licence v3.0). Names stay in columns 0 to 5 and two
    ///     lines precede the data, as before; the Group ID moved from column 28 to column 35 in the 2022 layout.
    ///     Only a row still pointing at the retired OFSI URL is changed, so an administrator's own location is kept.
    /// </summary>
    [Migration(2026121412000000)]
    public class BoeSanctionEntrySourceConListLocation : Migration
    {
        public const string RetiredHttpLocation = "https://ofsistorage.blob.core.windows.net/publishlive/ConList.csv";

        public const string HttpLocation =
            "https://github.com/Mattbusel/ofsi-conlist-compat/releases/latest/download/ConList.csv";

        public const int ReferenceIndex = 35;

        public override void Up()
        {
            Update.Table("SanctionEntrySource")
                .Set(new { HttpLocation, ReferenceIndex })
                .Where(new { HttpLocation = RetiredHttpLocation });
        }

        public override void Down()
        {
        }
    }
}
