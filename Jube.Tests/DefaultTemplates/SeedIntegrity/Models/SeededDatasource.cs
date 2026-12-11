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

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Models;

internal sealed class SeededDatasource
{
    public required string RegistryName { get; init; }
    public required string Name { get; init; }
    public required string Key { get; init; }
    public required Guid Guid { get; init; }
    public string? Description { get; init; }
    public required string Command { get; init; }
    public int Priority { get; init; }
    public int IncludeGrid { get; init; }
    public int ColumnSpan { get; init; }
    public int RowSpan { get; init; }
    public int? ColumnStart { get; init; }
    public int? RowStart { get; init; }
    public int? DisplayKindId { get; init; }
    public string? TemplateText { get; init; }
    public required string CreatedUser { get; init; }
    public int Deleted { get; init; }
    public required IReadOnlyList<SeededSeries> Series { get; init; }

    public string Display => $"{RegistryName} / {Name}";
}
