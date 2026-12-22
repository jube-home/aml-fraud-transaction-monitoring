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
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.DataProvider.PostgreSQL;
using LinqToDB.Mapping;

namespace Jube.Test.Schema.PocoSchema.Mapping
{
    public static class PocoMappingSnapshot
    {
        public static IEnumerable<Type> MappedTypes()
        {
            return typeof(Jube.Data.Poco.TenantRegistry).Assembly.GetTypes()
                .Where(t => t is { Namespace: "Jube.Data.Poco", IsClass: true } &&
                            t.GetCustomAttribute<TableAttribute>(false) != null)
                .OrderBy(t => t.Name, StringComparer.Ordinal);
        }

        public static string Build()
        {
            var options = new DataOptions().UseConnectionString(PostgreSQLTools.GetDataProvider(PostgreSQLVersion.v95),
                "Host=127.0.0.1;Database=none");

            using var context = new DbContext(new DataOptions<DbContext>(options));

            var text = new StringBuilder();

            foreach (var type in MappedTypes())
            {
                var entity = context.MappingSchema.GetEntityDescriptor(type);

                text.Append(CultureInfo.InvariantCulture,
                    $"TYPE {type.Name} TABLE {entity.Name.Name} SCHEMA {entity.Name.Schema ?? "-"}\n");

                foreach (var column in entity.Columns)
                {
                    text.Append(CultureInfo.InvariantCulture,
                        $"COL {column.MemberName} column={column.ColumnName} null={column.CanBeNull} pk={column.IsPrimaryKey}/{column.PrimaryKeyOrder} identity={column.IsIdentity} skipInsert={column.SkipOnInsert} skipUpdate={column.SkipOnUpdate} dataType={column.DataType} dbType={column.DbType ?? "-"} length={column.Length?.ToString(CultureInfo.InvariantCulture) ?? "-"} precision={column.Precision?.ToString(CultureInfo.InvariantCulture) ?? "-"} scale={column.Scale?.ToString(CultureInfo.InvariantCulture) ?? "-"} clr={column.MemberType.Name}\n");
                }

                foreach (var association in entity.Associations.OrderBy(a => a.MemberInfo.Name, StringComparer.Ordinal))
                {
                    text.Append(CultureInfo.InvariantCulture,
                        $"ASSOC {association.MemberInfo.Name} this={string.Join(",", association.ThisKey)} other={string.Join(",", association.OtherKey)} null={association.CanBeNull}\n");
                }
            }

            return text.ToString();
        }

        public static string SnapshotsDirectory()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            return Path.Combine(directory!.FullName, "Jube.Tests", "Schema", "PocoSchema", "Mapping", "Snapshots");
        }
    }
}