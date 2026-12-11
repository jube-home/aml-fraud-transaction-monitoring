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

using System.Reflection;
using FluentMigrator;
using Jube.Schema.Recording.Models;

namespace Jube.Schema.Recording
{
    public static class MigrationDiscovery
    {
        public static IReadOnlyList<MigrationDescriptor> Discover(Assembly assembly)
        {
            return Discover(assembly.GetTypes());
        }

        public static IReadOnlyList<MigrationDescriptor> Discover(IEnumerable<Type> types)
        {
            var descriptors = new List<MigrationDescriptor>();

            foreach (var type in types)
            {
                if (type.IsAbstract || !typeof(IMigration).IsAssignableFrom(type))
                {
                    continue;
                }

                var attribute = type.GetCustomAttribute<MigrationAttribute>(false);

                if (attribute == null)
                {
                    continue;
                }

                descriptors.Add(new MigrationDescriptor(attribute.Version, type.Name, type,
                    attribute.TransactionBehavior));
            }

            return
            [
                ..descriptors
                    .OrderBy(d => d.Version)
                    .ThenBy(d => d.Type.FullName, StringComparer.Ordinal)
            ];
        }
    }
}
