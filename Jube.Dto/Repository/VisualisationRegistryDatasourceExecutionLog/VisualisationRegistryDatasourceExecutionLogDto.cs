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

namespace Jube.Dto.Repository.VisualisationRegistryDatasourceExecutionLog
{
    [GridEndpoint("VisualisationRegistryDatasourceExecutionLog", Title = "Dashboard datasource execution log",
        DefaultSort = "createdDate")]
    [GridSearch(Label = "Datasource, dashboard or user contains")]
    [MessagePackObject]
    public sealed record VisualisationRegistryDatasourceExecutionLogDto(
        [property: Key(0)]
        [property:
            Description(
                "Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        int Id,
        [property: Key(1)]
        [property:
            Description(
                "UTC timestamp the execution was recorded.")]
        [property: ListColumn(Order = 10, Title = "Created date")]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property:
            Description(
                "Name of the dashboard datasource that was executed; empty if the datasource no longer exists.")]
        [property: ListColumn(Order = 20, Title = "Datasource")]
        string? DatasourceName,
        [property: Key(3)]
        [property:
            Description(
                "Name of the dashboard the datasource belongs to; empty if it no longer exists.")]
        [property: ListColumn(Order = 30, Title = "Dashboard")]
        string? DashboardName,
        [property: Key(4)]
        [property:
            Description(
                "User on whose behalf the datasource was executed.")]
        [property: ListColumn(Order = 40, Title = "User")]
        string? CreatedUser,
        [property: Key(5)]
        [property:
            Description(
                "Succeeded when no error was recorded, Timed out when the error is a statement or command timeout, "
                + "otherwise Failed.")]
        [property: ListColumn(Order = 50, Title = "Outcome")]
        string Outcome,
        [property: Key(6)]
        [property:
            Description(
                "Number of records the execution returned, 0 for a failure.")]
        [property: ListColumn(Order = 60, Title = "Records", Format = GridFormat.Integer)]
        long Records,
        [property: Key(7)]
        [property:
            Description(
                "How long the execution took, in milliseconds, including a failed or timed out one.")]
        [property: ListColumn(Order = 70, Title = "Duration", Unit = "ms", Format = GridFormat.Integer)]
        long ResponseTime,
        [property: Key(8)]
        [property:
            Description(
                "Category of a failed execution: Timeout when the statement timeout stopped it, RowLimit when the "
                + "result or a value was over the size limit, otherwise Failed; empty on success. The error text "
                + "is never returned here, and parameter values are never recorded.")]
        [property: ListColumn(Order = 80, Title = "Error")]
        string? Error);
}