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

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Models;

internal sealed class SeededRegistry
{
    public required string Key { get; init; }
    public required Guid Guid { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public int Columns { get; init; }
    public int ColumnWidth { get; init; }
    public int RowHeight { get; init; }
    public int ContextKindId { get; init; }
    public int SortOrder { get; init; }
    public required string CreatedUser { get; init; }
    public int Deleted { get; init; }
    public required IReadOnlyList<SeededParameter> Parameters { get; init; }
    public required IReadOnlyList<SeededDatasource> Datasources { get; init; }

    public IEnumerable<string> Commands => Datasources.Select(d => d.Command);
}
