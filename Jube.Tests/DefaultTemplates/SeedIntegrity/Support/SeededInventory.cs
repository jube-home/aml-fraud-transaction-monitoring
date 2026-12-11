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
using System.Linq;
using System.Text.RegularExpressions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using System.Text;
using Jube.Data.Reporting;
using Jube.Dto.Options;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Support;

internal static class SeededInventory
{
    public const string Start = "<!-- seed-inventory:start -->";
    public const string End = "<!-- seed-inventory:end -->";

    public static string Pascal(string text)
    {
        return string.Concat(Regex.Split(text, @"[^A-Za-z0-9]+").Where(w => w.Length > 0)
            .Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
    }

    public static string RegistryKey(string name)
    {
        var parts = name.Split(": ", 2);

        return Pascal(parts[0]) + "." + Pascal(parts[1]);
    }

    public static string DatasourceKey(SeededRegistry registry, SeededDatasource datasource)
    {
        return RegistryKey(registry.Name) + "." + Pascal(datasource.Name);
    }

    public static string ParameterKey(SeededRegistry registry, SeededParameter parameter)
    {
        return RegistryKey(registry.Name) + "." + Pascal(parameter.Name);
    }

    public static int TemplateWords(SeededDatasource datasource)
    {
        if (datasource.TemplateText is null)
        {
            return 0;
        }

        var text = Regex.Replace(datasource.TemplateText, @"\[@.*?@\]", " ", RegexOptions.Singleline);
        text = Regex.Replace(text, "<[^>]+>", " ");

        return Regex.Matches(text, "[A-Za-z]+").Count;
    }

    public static string Kind(SeededDatasource datasource)
    {
        return datasource.DisplayKindId is null
            ? "grid"
            : ((DatasourceDisplayKind)datasource.DisplayKindId.Value).ToString().ToLowerInvariant();
    }

    public static string Render(SeededLibrary library)
    {
        var builder = new StringBuilder();

        builder.AppendLine("| Key | Datasource | Kind | Tables read | Template words |");
        builder.AppendLine("|---|---|---|---|---|");

        foreach (var registry in library.Registries.OrderBy(r => r.Name, StringComparer.Ordinal))
        {
            builder.AppendLine($"| `{RegistryKey(registry.Name)}` | **{registry.Name}** | | | |");

            foreach (var d in registry.Datasources.OrderBy(x => x.Priority))
            {
                var tables = d.Command.Length == 0
                    ? Enumerable.Empty<string>()
                    : PostgresSqlValidator.CollectTableReferences(SqlAnalysis.PositionalForm(d.Command)).Distinct()
                        .OrderBy(t => t, StringComparer.Ordinal);

                builder.AppendLine(
                    $"| `{DatasourceKey(registry, d)}` | {d.Name} | {Kind(d)} | {string.Join(", ", tables)} | {TemplateWords(d)} |");
            }
        }

        return builder.ToString().TrimEnd();
    }
}
