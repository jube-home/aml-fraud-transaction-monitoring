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
using Jube.Schema.DoBlocks;
using Jube.Schema.Fold.Models;
using Jube.Schema.Recording;
using Jube.Schema.Recording.Models;

namespace Jube.Schema.Fold
{
    public static class SchemaFolding
    {
        public static SchemaDescription Fold(IReadOnlyList<RecordedMigration> migrations,
            CancellationToken cancellationToken)
        {
            return Fold(migrations, _ => true, cancellationToken);
        }

        public static SchemaDescription Fold(IReadOnlyList<RecordedMigration> migrations, Func<long, bool> include,
            CancellationToken cancellationToken)
        {
            var fold = new SchemaFold(new DoBlockInterpreter());

            foreach (var migration in migrations.Where(m => include(m.Version)).OrderBy(m => m.Version))
            {
                cancellationToken.ThrowIfCancellationRequested();

                fold.ApplyMigration(migration);
            }

            return fold.Describe();
        }

        public static IReadOnlyList<RecordedMigration> Record(Assembly assembly, CancellationToken cancellationToken)
        {
            return new MigrationRecorder().Record(assembly, () => new SchemaFold(new DoBlockInterpreter()),
                cancellationToken);
        }
    }
}