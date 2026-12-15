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

using System.ComponentModel;
using Jube.Dto.Forms;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.PostgresIndexStatistics
{
    [GridEndpoint("PostgresIndexStatistics", Title = "Postgres index statistics", DefaultSort = "", Snapshot = true)]
    [MessagePackObject]
    public sealed record PostgresIndexStatisticsDto(
        [property: Key(0)]
        [property: Description("Postgres schema the index belongs to.")]
        [property: ListColumn(Order = 10, Title = "Schema")]
        string SchemaName,
        [property: Key(1)]
        [property: Description("Name of the table this index is on.")]
        [property: ListColumn(Order = 20, Title = "Table")]
        string TableName,
        [property: Key(2)]
        [property: ListColumn(Order = 30, Title = "Index")]
        [property: Description("Index name.")]
        string IndexName,
        [property: Key(3)]
        [property: Description("Cumulative scans against this index since Postgres statistics were last reset.")]
        [property: ListColumn(Order = 70, Format = GridFormat.Integer)]
        long IndexScans,
        [property: Key(4)]
        [property: Description("Cumulative index entries read since Postgres statistics were last reset.")]
        [property: ListColumn(Order = 80, Format = GridFormat.Integer)]
        long IndexTuplesRead,
        [property: Key(5)]
        [property:
            Description("Cumulative table rows fetched via this index since Postgres statistics were last reset.")]
        [property: ListColumn(Order = 90, Format = GridFormat.Integer)]
        long IndexTuplesFetched,
        [property: Key(6)]
        [property: Description("On-disk size of this index, in bytes.")]
        [property: ListColumn(Order = 100, Title = "Index Size", Unit = "B", Format = GridFormat.Integer)]
        long IndexSizeBytes,
        [property: Key(7)]
        [property: Description("Whether this index enforces uniqueness.")]
        [property: ListColumn(Order = 50, Title = "Unique")]
        bool IsUnique,
        [property: Key(8)]
        [property: Description("Whether this index backs the table's primary key.")]
        [property: ListColumn(Order = 60, Title = "Primary Key")]
        bool IsPrimary,
        [property: Key(9)]
        [property:
            Description(
                "True when IndexScans is zero -- a candidate for removal, though a unique/primary-key index still enforces a constraint even at zero scans, so check IsUnique/IsPrimary before dropping one.")]
        [property: ListColumn(Order = 40, Title = "Unused")]
        bool IsUnused);
}