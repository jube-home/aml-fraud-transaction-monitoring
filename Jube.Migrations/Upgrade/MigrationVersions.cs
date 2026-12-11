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
using System.Reflection;
using FluentMigrator;
using FluentMigrator.Infrastructure;
using Jube.Migrations.Branches.VueVapor;

namespace Jube.Migrations.Upgrade
{
    public static class MigrationVersions
    {
        public static long VersionTwo => Declared(typeof(DatabaseMigration));

        public static long HighestDeclared()
        {
            return HighestDeclared(typeof(MigrationVersions).Assembly);
        }

        public static long HighestDeclared(Assembly assembly)
        {
            return assembly.GetTypes()
                .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IMigration).IsAssignableFrom(t))
                .Select(Declared)
                .DefaultIfEmpty(0)
                .Max();
        }

        public static long Declared(Type migration)
        {
            return migration.GetCustomAttribute<MigrationAttribute>(false)?.Version ?? 0;
        }
    }
}
