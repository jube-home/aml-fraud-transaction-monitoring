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

using System.Collections.Immutable;
using System.Reflection;
using Jube.Schema.Poco.Models;
using LinqToDB.Mapping;

namespace Jube.Schema.Poco
{
    public static class PocoReader
    {
        public const string PocoNamespace = "Jube.Data.Poco";
        public const string PocoDirectory = "Jube.Data/Poco";
        private const int MaximumIdentifierLength = 63;

        public static ImmutableArray<PocoTable> Read(Assembly dataAssembly)
        {
            return Read(dataAssembly, PocoNamespace);
        }

        public static ImmutableArray<PocoTable> Read(Assembly dataAssembly, string pocoNamespace)
        {
            var types = dataAssembly.GetTypes()
                .Where(t => t.Namespace == pocoNamespace && t.IsClass &&
                            t.GetCustomAttribute<TableAttribute>(false) != null)
                .OrderBy(t => t.Name, StringComparer.Ordinal).ToList();

            var tableNames = types.ToDictionary(t => t, TableNameOf);

            return
            [
                .. types.Select(t => new PocoTable(t.Name, t.Namespace!, tableNames[t],
                    $"{PocoDirectory}/{t.Name}.cs", Associations(t, tableNames)))
            ];
        }

        public static string TableNameOf(Type type)
        {
            var declared = type.GetCustomAttribute<TableAttribute>(false)?.Name;

            return Truncate(string.IsNullOrEmpty(declared) ? type.Name : declared);
        }

        private static string Truncate(string name)
        {
            return name.Length > MaximumIdentifierLength ? name[..MaximumIdentifierLength] : name;
        }

        private static ImmutableArray<PocoAssociation> Associations(Type type, Dictionary<Type, string> tableNames)
        {
            return
            [
                .. type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .OrderBy(p => p.MetadataToken)
                    .Select(property => Association(property, tableNames))
                    .OfType<PocoAssociation>()
            ];
        }

        private static PocoAssociation? Association(PropertyInfo property, Dictionary<Type, string> tableNames)
        {
            var association = property.GetCustomAttribute<AssociationAttribute>(true);

            if (association == null)
            {
                return null;
            }

            var propertyType = property.PropertyType;

            var many = propertyType != typeof(string) && propertyType.IsGenericType &&
                       propertyType.GetGenericArguments().Length == 1 &&
                       typeof(System.Collections.IEnumerable).IsAssignableFrom(propertyType);

            var target = many ? propertyType.GetGenericArguments()[0] : propertyType;

            return new PocoAssociation(property.Name, target.Name,
                tableNames.GetValueOrDefault(target), Keys(association.ThisKey), Keys(association.OtherKey),
                many ? AssociationCardinality.ToMany : AssociationCardinality.ToOne, association.CanBeNull,
                property.GetCustomAttribute<ColumnAttribute>(true) != null);
        }

        private static ImmutableArray<string> Keys(string? keys)
        {
            return string.IsNullOrWhiteSpace(keys)
                ? []
                : [.. keys.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
        }
    }
}