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
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.VisualisationRegistryDatasource
{
    [MessagePackObject]
    public class VisualisationRegistryDatasourcePreviewRequestDto
    {
        [Description(
            "Identifier of the Visualisation Registry the Datasource belongs to; its parameters bind to the SQL and it must belong to the caller's tenant.")]
        [Key(0)]
        public int VisualisationRegistryId { get; set; }

        [Description(
            "The SQL SELECT statement to run and draw. It is checked and limited exactly as on save and never stored.")]
        [Key(1)]
        public string? Command { get; set; }

        [Description("Which chart to draw, from DatasourceDisplayKind. 0 draws no chart.")]
        [Key(2)]
        public int DisplayKindId { get; set; }

        [Description("Explicit column assignments for chart roles. Roles left out take columns by position.")]
        [Key(3)]
        public List<VisualisationRegistryDatasourceMappingEntryDto> Mapping { get; set; } = [];

        [Description("The template text to render when DisplayKindId is the Template kind. Ignored for charts.")]
        [Key(4)]
        public string? TemplateText { get; set; }

        [Description("When true the rows come back as a grid. When false no row data is sent.")]
        [Key(5)]
        public bool IncludeGrid { get; set; }

        [Description("Parameters, theme, style and size, as for a saved card.")]
        [Key(6)]
        public VisualisationRegistryDatasourceCardRequestDto Card { get; set; } = new();

        [Description("Ordering within the dashboard; carried through to the card unchanged.")]
        [Key(7)]
        public int Priority { get; set; }

        [Description("Dashboard columns the card spans; carried through to the card unchanged.")]
        [Key(8)]
        public int ColumnSpan { get; set; }

        [Description("Dashboard rows the card spans; carried through to the card unchanged.")]
        [Key(9)]
        public int RowSpan { get; set; }

        [Description(
            "Names of the result columns to leave out of the grid. The grid keeps the order of the SQL; names the SQL does not return are ignored.")]
        [Key(10)]
        public List<string> GridHidden { get; set; } = [];
    }
}