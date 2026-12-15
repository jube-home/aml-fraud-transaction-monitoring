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

namespace Jube.Dto.Repository.DynamicSqlQueryLog
{
    [GridEndpoint("DynamicSqlQueryLog", Title = "Ask Jooby SQL query log", DefaultSort = "createdDate")]
    [GridSearch(Label = "User contains")]
    [MessagePackObject]
    public sealed record DynamicSqlQueryLogDto(
        [property: Key(0)]
        [property:
            Description(
                "Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        int Id,
        [property: Key(1)]
        [property:
            Description(
                "UTC timestamp the statement finished and its row was written.")]
        [property: ListColumn(Order = 10, Title = "Created date")]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property:
            Description(
                "User whose Ask Jooby conversation ran the statement.")]
        [property: ListColumn(Order = 20, Title = "User")]
        string? CreatedUser,
        [property: Key(3)]
        [property:
            Description(
                "Succeeded when the statement ran, Timed out when the database or the client gave up waiting, "
                + "otherwise Failed. The error text itself is not shown.")]
        [property: ListColumn(Order = 30, Title = "Outcome")]
        string Outcome,
        [property: Key(4)]
        [property:
            Description(
                "Number of rows the statement returned, 0 for a failure.")]
        [property: ListColumn(Order = 40, Title = "Rows", Format = GridFormat.Integer)]
        long RowCount,
        [property: Key(5)]
        [property:
            Description(
                "How long the statement took, in milliseconds, including a failed or timed out one.")]
        [property: ListColumn(Order = 50, Title = "Duration", Unit = "ms", Format = GridFormat.Integer)]
        long DurationMs);
}