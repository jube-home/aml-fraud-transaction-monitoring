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
using Jube.Schema.Fold;
using Jube.Schema.Fold.Models;

namespace Jube.Test.Schema.Fold
{
    public static class FoldSql
    {
        public static SchemaDescription Fold(params string[] statements)
        {
            var fold = new SchemaFold();

            for (var i = 0; i < statements.Length; i++)
            {
                fold.Apply(new FoldStatement(1000 + i, "Synthetic" + i, 1, statements[i]));
            }

            return fold.Describe();
        }

        public static SchemaDescription FoldMigrations(
            params (long Version, string Name, string[] Statements)[] migrations)
        {
            var fold = new SchemaFold();

            foreach (var migration in migrations.OrderBy(m => m.Version))
            {
                var ordinal = 0;

                foreach (var statement in migration.Statements)
                {
                    ordinal++;

                    fold.Apply(new FoldStatement(migration.Version, migration.Name, ordinal, statement));
                }
            }

            return fold.Describe();
        }

        public static RelationDescription Relation(this SchemaDescription description, string name,
            string schema = "public")
        {
            return description.Relations.Single(r => r.Schema == schema && r.Name == name);
        }

        extension(RelationDescription relation)
        {
            public IReadOnlyList<string> ColumnNames()
            {
                return [.. relation.Columns.Select(c => c.Name)];
            }

            public ColumnDescription Column(string name)
            {
                return relation.Columns.Single(c => c.Name == name);
            }
        }
    }
}