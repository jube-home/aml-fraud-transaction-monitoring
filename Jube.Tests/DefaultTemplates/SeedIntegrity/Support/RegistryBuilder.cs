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
using System.Linq;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Support;

internal sealed class RegistryBuilder(Dictionary<string, string> row)
{
    public string Key { get; } = SeededVisualisationSource.Required(row, "Key");

    public string Name { get; } = SeededVisualisationSource.Required(row, "Name");

    public List<SeededParameter> Parameters { get; } = [];

    public List<DatasourceBuilder> Datasources { get; } = [];

    public SeededRegistry Build()
    {
        return new SeededRegistry
        {
            Key = Key,
            Guid = Guid.Parse(SeededVisualisationSource.Required(row, "Guid")),
            Name = Name,
            Description = SqlValueTokenizer.Text(row["Description"]),
            Columns = SeededVisualisationSource.Number(row, "Columns"),
            ColumnWidth = SeededVisualisationSource.Number(row, "ColumnWidth"),
            RowHeight = SeededVisualisationSource.Number(row, "RowHeight"),
            ContextKindId = SeededVisualisationSource.Number(row, "ContextKindId"),
            SortOrder = SeededVisualisationSource.Number(row, "SortOrder"),
            CreatedUser = SeededVisualisationSource.Required(row, "CreatedUser"),
            Deleted = SeededVisualisationSource.Number(row, "Deleted"),
            Parameters = Parameters,
            Datasources = [.. Datasources.Select(d => d.Build())]
        };
    }
}
