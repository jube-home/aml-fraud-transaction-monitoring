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
using System.Collections.Generic;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Support;

internal sealed class DatasourceBuilder(string registryName, Dictionary<string, string> row)
{
    public string Key { get; } = SeededVisualisationSource.Required(row, "Key");

    public List<SeededSeries> Series { get; } = [];

    public SeededDatasource Build()
    {
        return new SeededDatasource
        {
            RegistryName = registryName,
            Name = SeededVisualisationSource.Required(row, "Name"),
            Key = Key,
            Guid = Guid.Parse(SeededVisualisationSource.Required(row, "Guid")),
            Description = SqlValueTokenizer.Text(row["Description"]),
            Command = SeededVisualisationSource.Required(row, "Command"),
            Priority = SeededVisualisationSource.Number(row, "Priority"),
            IncludeGrid = SeededVisualisationSource.Number(row, "IncludeGrid"),
            ColumnSpan = SeededVisualisationSource.Number(row, "ColumnSpan"),
            RowSpan = SeededVisualisationSource.Number(row, "RowSpan"),
            ColumnStart = SqlValueTokenizer.NullableInt(row["ColumnStart"]),
            RowStart = SqlValueTokenizer.NullableInt(row["RowStart"]),
            DisplayKindId = SqlValueTokenizer.NullableInt(row["DisplayKindId"]),
            TemplateText = SqlValueTokenizer.Text(row["TemplateText"]),
            CreatedUser = SeededVisualisationSource.Required(row, "CreatedUser"),
            Deleted = SeededVisualisationSource.Number(row, "Deleted"),
            Series = Series
        };
    }
}
