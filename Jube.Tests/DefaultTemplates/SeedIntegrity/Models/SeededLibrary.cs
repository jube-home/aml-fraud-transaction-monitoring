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

using System.Collections.Generic;
using System.Linq;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Models;

internal sealed class SeededLibrary
{
    public required IReadOnlyList<SeededRegistry> Registries { get; init; }
    public required string Text { get; init; }
    public required IReadOnlyList<string> Unparsed { get; init; }

    public IEnumerable<SeededDatasource> Datasources => Registries.SelectMany(r => r.Datasources);
    public IEnumerable<SeededParameter> Parameters => Registries.SelectMany(r => r.Parameters);
    public IEnumerable<SeededSeries> Series => Datasources.SelectMany(d => d.Series);

    public SeededRegistry Registry(string name)
    {
        return Registries.Single(r => r.Name == name);
    }

    public SeededDatasource Datasource(string registry, string name)
    {
        return Registry(registry).Datasources.Single(d => d.Name == name);
    }
}
