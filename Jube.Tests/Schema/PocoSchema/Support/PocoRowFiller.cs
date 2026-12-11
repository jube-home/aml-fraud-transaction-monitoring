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
using System.Reflection;
using LinqToDB;
using LinqToDB.Mapping;

namespace Jube.Test.Schema.PocoSchema.Support
{
    public static class PocoRowFiller
    {
        public static void Fill(object entity)
        {
            foreach (var property in entity.GetType().GetProperties())
            {
                var column = property.GetCustomAttribute<ColumnAttribute>();

                if (column == null || property.GetCustomAttribute<IdentityAttribute>() != null
                                   || property.GetCustomAttribute<NotNullAttribute>() == null)
                {
                    continue;
                }

                var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

                object? value = null;

                if (type == typeof(string))
                {
                    value = property.GetCustomAttribute<DataTypeAttribute>()?.DataType == DataType.BinaryJson
                        ? "{}"
                        : Guid.NewGuid().ToString();
                }
                else if (type == typeof(Guid))
                {
                    value = Guid.NewGuid();
                }
                else if (type == typeof(DateTime))
                {
                    value = DateTime.UtcNow;
                }
                else if (type.IsValueType)
                {
                    value = Activator.CreateInstance(type);
                }

                property.SetValue(entity, value);
            }
        }
    }
}
