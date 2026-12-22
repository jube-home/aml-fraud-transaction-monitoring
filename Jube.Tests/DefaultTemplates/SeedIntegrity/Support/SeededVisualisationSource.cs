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
using System.Text.RegularExpressions;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Support;

internal static class SeededVisualisationSource
{
    public const string TemplateSeed = "DefaultVisualisationTemplates";

    public const string ProvisionSeed = "ProvisionDefaultVisualisations";

    private const string ResourcePrefix = "Jube.Migrations.Branches.VueVapor.Seeds.";

    private static readonly Regex statement = new(
        "INSERT INTO \"(DefaultVisualisationRegistry(?:Parameter|Datasource(?:Series)?)?)\" \\(",
        RegexOptions.Compiled);

    private static readonly Regex parentKey = new("\"Key\" = '((?:[^']|'')*)'", RegexOptions.Compiled);

    private static readonly Lazy<SeededLibrary> library = new(Parse);

    public static SeededLibrary Load()
    {
        return library.Value;
    }

    public static IReadOnlyList<string> AllSeedNames()
    {
        return
        [
            .. typeof(SeedScript).Assembly.GetManifestResourceNames()
                .Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal) &&
                            n.EndsWith(".sql", StringComparison.Ordinal))
                .Select(n => n[ResourcePrefix.Length..^4]).OrderBy(n => n, StringComparer.Ordinal)
        ];
    }

    private static SeededLibrary Parse()
    {
        var text = SeedScript.Read(TemplateSeed);
        var unparsed = new List<string>();
        var registries = new List<RegistryBuilder>();
        var byKey = new Dictionary<string, object>(StringComparer.Ordinal);

        foreach (Match match in statement.Matches(text))
        {
            var table = match.Groups[1].Value;
            var open = text.IndexOf('(', match.Index);
            var (columns, afterColumns) = SqlValueTokenizer.ReadTuple(text, open);
            var names = columns.Select(SqlValueTokenizer.Unquoted).ToList();
            var valuesAt = text.IndexOf("VALUES", afterColumns, StringComparison.Ordinal) + "VALUES".Length;

            if (table == "DefaultVisualisationRegistryDatasourceSeries")
            {
                ReadSeries(text, valuesAt, names, byKey, unparsed);
                continue;
            }

            var (values, _) = SqlValueTokenizer.ReadTuple(text, text.IndexOf('(', valuesAt));
            var row = names.Zip(values).ToDictionary(p => p.First, p => p.Second);

            switch (table)
            {
                case "DefaultVisualisationRegistry":
                    var registry = new RegistryBuilder(row);
                    registries.Add(registry);
                    byKey[registry.Key] = registry;
                    break;
                case "DefaultVisualisationRegistryParameter":
                    AddChild(row, byKey, unparsed, (registry1, r) => registry1.Parameters.Add(ParseParameter(r)),
                        "parameter");
                    break;
                default:
                    AddChild(row, byKey, unparsed, (registry1, r) =>
                    {
                        var datasource = new DatasourceBuilder(registry1.Name, r);
                        registry1.Datasources.Add(datasource);
                        byKey[datasource.Key] = datasource;
                    }, "datasource");
                    break;
            }
        }

        return new SeededLibrary
            { Registries = [.. registries.Select(r => r.Build())], Text = text, Unparsed = unparsed };
    }

    private static void AddChild(Dictionary<string, string> row, Dictionary<string, object> byKey,
        List<string> unparsed,
        Action<RegistryBuilder, Dictionary<string, string>> add, string kind)
    {
        var parent = Parent(row["DefaultVisualisationRegistryId"]);

        if (parent is not null && byKey.TryGetValue(parent, out var found) && found is RegistryBuilder registry)
        {
            add(registry, row);
        }
        else
        {
            unparsed.Add($"{kind} {row["Key"]}");
        }
    }

    private static string? Parent(string token)
    {
        var match = parentKey.Match(token);

        return match.Success ? match.Groups[1].Value.Replace("''", "'", StringComparison.Ordinal) : null;
    }

    private static SeededParameter ParseParameter(Dictionary<string, string> row)
    {
        return new SeededParameter
        {
            Key = Required(row, "Key"),
            Guid = Guid.Parse(Required(row, "Guid")),
            Name = Required(row, "Name"),
            Description = SqlValueTokenizer.Text(row["Description"]),
            DataTypeId = Number(row, "DataTypeId"),
            DefaultValue = SqlValueTokenizer.Text(row["DefaultValue"]),
            Required = Number(row, "Required"),
            CreatedUser = Required(row, "CreatedUser"),
            Deleted = Number(row, "Deleted")
        };
    }

    private static void ReadSeries(string text, int valuesAt, List<string> names, Dictionary<string, object> byKey,
        List<string> unparsed)
    {
        var index = valuesAt;

        while (true)
        {
            var tuple = text.IndexOf('(', index);
            var semicolon = text.IndexOf(';', index);

            if (tuple < 0 || (semicolon >= 0 && semicolon < tuple))
            {
                break;
            }

            var (values, next) = SqlValueTokenizer.ReadTuple(text, tuple);
            var map = names.Zip(values).ToDictionary(p => p.First, p => p.Second);
            var parent = Parent(map["DefaultVisualisationRegistryDatasourceId"]);

            if (parent is not null && byKey.TryGetValue(parent, out var found) && found is DatasourceBuilder datasource)
            {
                datasource.Series.Add(new SeededSeries
                {
                    Name = SqlValueTokenizer.Text(map["Name"])!,
                    DataTypeId = SqlValueTokenizer.Int(map["DataTypeId"]),
                    Ordinal = SqlValueTokenizer.Int(map["Ordinal"]),
                    RoleId = SqlValueTokenizer.NullableInt(map["RoleId"]),
                    RoleOrder = SqlValueTokenizer.NullableInt(map["RoleOrder"]),
                    GridHidden = map.TryGetValue("GridHidden", out var gridHidden) &&
                                 SqlValueTokenizer.NullableInt(gridHidden) == 1
                });
            }
            else
            {
                unparsed.Add("series of " + parent);
            }

            index = next;
        }
    }

    internal static string Required(Dictionary<string, string> row, string column)
    {
        return SqlValueTokenizer.Text(row[column]) ?? throw new FormatException(column + " is NULL");
    }

    internal static int Number(Dictionary<string, string> row, string column)
    {
        return SqlValueTokenizer.Int(row[column]);
    }
}